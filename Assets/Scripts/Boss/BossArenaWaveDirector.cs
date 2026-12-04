using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Director de la batalla final: al entrar el jugador en el trigger, instancia oleadas de
/// enemigos (prefabs) en puntos de aparición. Cuando todas las oleadas mueren, activa al jefe.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public sealed class BossArenaWaveDirector : MonoBehaviour
{
    [Serializable]
    private class SpawnEntry
    {
        public GameObject prefab;
        public Transform spawnPoint;
    }

    [Serializable]
    private class Wave
    {
        public string title = "Oleada";
        public SpawnEntry[] spawns = new SpawnEntry[0];
        [Min(0f)] public float spawnInterval = 0.35f;
    }

    [Header("Oleadas")]
    [SerializeField] private Wave[] waves = new Wave[0];
    [SerializeField, Min(0f)] private float startDelay = 1f;
    [SerializeField, Min(0f)] private float delayBetweenWaves = 2f;
    [SerializeField, Min(0f)] private float corpseCleanupDelay = 0.25f;

    [Header("Jefe")]
    [SerializeField] private GameObject boss;
    [SerializeField, Min(0f)] private float bossDelay = 1.5f;

    [Header("Mensajes")]
    [SerializeField] private string startMessage = "LA VOZ: Defensas automáticas activadas.";
    [SerializeField] private string wavePrefix = "OLEADA";
    [SerializeField] private string bossMessage = "LA VOZ: Amenaza primaria entrando en la arena.";

    public event Action<int, int> OnWaveStarted;   // índice, total
    public event Action<int> OnWaveCleared;         // índice
    public event Action OnAllWavesCleared;
    public event Action OnBossReleased;

    public bool Running { get; private set; }
    public bool Finished { get; private set; }
    public int CurrentWave { get; private set; } = -1;
    public int AliveCount => alive.Count;

    private readonly HashSet<EnemyHealth> alive = new HashSet<EnemyHealth>();
    private Collider2D trigger;
    private UIManager ui;

    private void Reset()
    {
        var col = GetComponent<Collider2D>();
        if (col != null) col.isTrigger = true;
    }

    private void Awake()
    {
        trigger = GetComponent<Collider2D>();
        if (trigger != null) trigger.isTrigger = true;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other == null || !other.CompareTag("Player")) return;
        Begin();
    }

    /// <summary>Inicia la secuencia. Idempotente.</summary>
    public void Begin()
    {
        if (Running || Finished) return;

        GameManager gm = GameManager.Instance;
        if (gm != null && gm.BossDefeated)
        {
            Finished = true;
            if (trigger != null) trigger.enabled = false;
            return;
        }

        Running = true;
        if (trigger != null) trigger.enabled = false;
        StartCoroutine(RunSequence());
    }

    private IEnumerator RunSequence()
    {
        ShowVoice(startMessage, 2.5f);
        if (startDelay > 0f) yield return new WaitForSeconds(startDelay);

        int total = waves != null ? waves.Length : 0;
        for (int i = 0; i < total; i++)
        {
            Wave wave = waves[i];
            if (wave == null || wave.spawns == null || wave.spawns.Length == 0) continue;

            CurrentWave = i;
            ResolveUI()?.ShowTutorialMessage($"{wavePrefix} {i + 1}/{total}", 2f);
            AudioManager.Instance?.PlayBossWarning();
            OnWaveStarted?.Invoke(i, total);

            yield return SpawnWave(wave);
            while (alive.Count > 0) yield return null;

            OnWaveCleared?.Invoke(i);
            if (i < total - 1 && delayBetweenWaves > 0f)
                yield return new WaitForSeconds(delayBetweenWaves);
        }

        OnAllWavesCleared?.Invoke();
        ShowVoice(bossMessage, 3.5f);
        if (bossDelay > 0f) yield return new WaitForSeconds(bossDelay);
        ReleaseBoss();
    }

    private IEnumerator SpawnWave(Wave wave)
    {
        for (int s = 0; s < wave.spawns.Length; s++)
        {
            SpawnEntry entry = wave.spawns[s];
            if (entry == null || entry.prefab == null) continue;

            Vector3 pos = entry.spawnPoint != null ? entry.spawnPoint.position : transform.position;
            GameObject go = Instantiate(entry.prefab, pos, Quaternion.identity);
            go.name = $"{entry.prefab.name}_W{CurrentWave + 1}_{s}";

            if (go.GetComponent<Collider2D>() == null)
                Debug.LogWarning($"[BossArenaWaveDirector] '{entry.prefab.name}' no tiene Collider2D.", go);

            EnemyHealth health = go.GetComponent<EnemyHealth>();
            if (health == null)
            {
                Debug.LogWarning($"[BossArenaWaveDirector] '{entry.prefab.name}' no tiene EnemyHealth; no cuenta para la oleada.", go);
            }
            else
            {
                health.DisablePersistence();
                alive.Add(health);
                health.OnDeath += () => HandleEnemyDeath(health);
            }

            if (wave.spawnInterval > 0f) yield return new WaitForSeconds(wave.spawnInterval);
        }
    }

    private void HandleEnemyDeath(EnemyHealth health)
    {
        if (health == null || !alive.Remove(health)) return;
        Destroy(health.gameObject, corpseCleanupDelay);
    }

    private void ReleaseBoss()
    {
        Running = false;
        Finished = true;
        if (boss != null)
            boss.SetActive(true); // BossGolemController.OnEnable inicia la pelea.
        else
            Debug.LogWarning("[BossArenaWaveDirector] No hay jefe asignado.", this);
        OnBossReleased?.Invoke();
    }

    private void Update()
    {
        // Limpia enemigos destruidos/desactivados por otros sistemas para no bloquear la oleada.
        if (!Running || alive.Count == 0) return;
        alive.RemoveWhere(e => e == null || e.IsDead || !e.gameObject.activeInHierarchy);
    }

    private void ShowVoice(string msg, float duration)
    {
        if (!string.IsNullOrEmpty(msg)) ResolveUI()?.ShowVoiceMessage(msg, duration);
    }

    private UIManager ResolveUI()
    {
        if (ui == null)
        {
            ui = GameManager.Instance != null ? GameManager.Instance.uiManager : null;
            if (ui == null) ui = FindAnyObjectByType<UIManager>();
        }
        return ui;
    }

    private void OnDrawGizmos()
    {
        if (waves == null) return;
        Color[] colors = { Color.yellow, new Color(1f, 0.5f, 0f), Color.red };
        for (int i = 0; i < waves.Length; i++)
        {
            if (waves[i]?.spawns == null) continue;
            Gizmos.color = colors[i % colors.Length];
            foreach (SpawnEntry e in waves[i].spawns)
                if (e?.spawnPoint != null) Gizmos.DrawWireSphere(e.spawnPoint.position, 0.4f + 0.1f * i);
        }
    }
}
