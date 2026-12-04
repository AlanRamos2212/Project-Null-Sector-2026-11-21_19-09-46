using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// WaveManager: ejecuta oleadas de enemigos en secuencia. Cada oleada se activa al estilo
/// ZoneActivator (SetActive sobre enemigos inactivos) y se considera superada cuando todos
/// sus EnemyHealth mueren (EnemyHealth.Die -> HealthSystem.OnDeath). Al completar la
/// última oleada, activa al jefe.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class WaveManager : MonoBehaviour
{
    [System.Serializable]
    private class EnemyWave
    {
        public string label = "Oleada";
        public GameObject[] enemies = new GameObject[0];
    }

    [Header("Oleadas (en orden)")]
    [SerializeField] private EnemyWave[] waves = new EnemyWave[0];

    [Header("Jefe")]
    [Tooltip("GameObject del jefe; permanece inactivo hasta completar la última oleada.")]
    [SerializeField] private GameObject boss;
    [SerializeField] private string bossIncomingMessage = "LA VOZ: Amenaza primaria entrando en la arena.";
    [SerializeField] private bool warnWhenBossMissing = true;

    [Header("Flujo")]
    [SerializeField] private bool startOnPlayerEnter = true;
    [SerializeField, Min(0f)] private float nextWaveDelay = 1.25f;
    [SerializeField] private string waveMessagePrefix = "OLEADA";

    [Header("Persistencia")]
    [SerializeField] private string arenaId = "";

    public event System.Action<int> OnWaveStarted;
    public event System.Action OnAllWavesCleared;

    public bool Completed { get; private set; }
    public bool HasBoss => boss != null;
    public bool HasWaves => waves != null && waves.Length > 0;

    private readonly List<EnemyHealth> trackedEnemies = new List<EnemyHealth>();
    private int currentWaveIndex = -1;
    private int aliveInWave;
    private bool started;
    private UIManager uiManager;

    private void Reset()
    {
        var col = GetComponent<Collider2D>();
        if (col != null) col.isTrigger = true;
    }

    private void Awake()
    {
        var col = GetComponent<Collider2D>();
        if (col != null) col.isTrigger = true;
    }

    private void Start()
    {
        // Sin oleadas (solo jefe): no restaurar progreso, el trigger siempre inicia la pelea.
        if (!HasWaves) return;

        var gm = GameManager.Instance != null ? GameManager.Instance : FindAnyObjectByType<GameManager>();
        if (gm != null && gm.IsWaveArenaCompleted(ArenaId))
            MarkCompleted();
    }

    private string ArenaId
    {
        get
        {
            if (!string.IsNullOrWhiteSpace(arenaId)) return arenaId;
            return $"{gameObject.scene.name}/{gameObject.name}";
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!startOnPlayerEnter || other == null || !other.CompareTag("Player")) return;
        Begin();
    }

    /// <summary>
    /// Inicia la secuencia de oleadas. Llamado por el trigger o por otro sistema. Idempotente.
    /// </summary>
    public void Begin()
    {
        if (started || Completed) return;
        started = true;
        StartNextWave();
    }

    public void MarkCompleted()
    {
        started = true;
        Completed = true;
        UnsubscribeWave();

        Collider2D trigger = GetComponent<Collider2D>();
        if (trigger != null)
            trigger.enabled = false;

        if (waves == null) return;
        foreach (EnemyWave wave in waves)
        {
            if (wave == null || wave.enemies == null) continue;
            foreach (GameObject enemy in wave.enemies)
            {
                if (enemy != null)
                    enemy.SetActive(false);
            }
        }
    }

    private void StartNextWave()
    {
        UnsubscribeWave();
        currentWaveIndex++;

        if (currentWaveIndex >= waves.Length)
        {
            CompleteAllWaves();
            return;
        }

        EnemyWave wave = waves[currentWaveIndex];
        aliveInWave = 0;
        if (wave != null && wave.enemies != null)
        {
            foreach (GameObject enemyObject in wave.enemies)
            {
                if (enemyObject == null) continue;
                enemyObject.SetActive(true);
                EnemyHealth health = enemyObject.GetComponent<EnemyHealth>();
                if (health == null) health = enemyObject.GetComponentInChildren<EnemyHealth>();
                if (health == null || health.IsDead) continue;
                health.OnDeath += HandleEnemyDeath;
                trackedEnemies.Add(health);
                aliveInWave++;
            }
        }

        if (aliveInWave <= 0)
        {
            // Oleada vacía o ya eliminada: pasar a la siguiente sin demora.
            StartNextWave();
            return;
        }

        ResolveUI()?.ShowTutorialMessage($"{waveMessagePrefix} {currentWaveIndex + 1}/{waves.Length}", 2f);
        AudioManager.Instance?.PlayBossWarning();
        OnWaveStarted?.Invoke(currentWaveIndex);
    }

    private void HandleEnemyDeath()
    {
        aliveInWave--;
        if (aliveInWave > 0 || Completed) return;

        UnsubscribeWave();
        if (currentWaveIndex >= waves.Length - 1)
        {
            CompleteAllWaves();
            return;
        }

        StartCoroutine(NextWaveRoutine());
    }

    private IEnumerator NextWaveRoutine()
    {
        if (nextWaveDelay > 0f)
            yield return new WaitForSeconds(nextWaveDelay);
        StartNextWave();
    }

    private void CompleteAllWaves()
    {
        if (Completed) return;
        Completed = true;
        UnsubscribeWave();

        if (HasWaves)
        {
            var gm = GameManager.Instance != null ? GameManager.Instance : FindAnyObjectByType<GameManager>();
            if (gm != null) gm.MarkWaveArenaCompleted(ArenaId);
        }

        OnAllWavesCleared?.Invoke();
        if (!string.IsNullOrEmpty(bossIncomingMessage))
            ResolveUI()?.ShowVoiceMessage(bossIncomingMessage, 3.5f);

        if (boss != null)
            boss.SetActive(true); // BossGolemController.OnEnable inicia la pelea.
        else if (warnWhenBossMissing)
            Debug.LogWarning("[WaveManager] Oleadas completadas pero no hay jefe asignado.", this);
    }

    private void UnsubscribeWave()
    {
        foreach (EnemyHealth health in trackedEnemies)
        {
            if (health != null) health.OnDeath -= HandleEnemyDeath;
        }
        trackedEnemies.Clear();
    }

    private void OnDisable()
    {
        UnsubscribeWave();
    }

    private UIManager ResolveUI()
    {
        if (uiManager == null)
        {
            uiManager = GameManager.Instance != null ? GameManager.Instance.uiManager : null;
            if (uiManager == null) uiManager = FindAnyObjectByType<UIManager>();
        }
        return uiManager;
    }
}
