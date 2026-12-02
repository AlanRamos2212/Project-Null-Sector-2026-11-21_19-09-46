using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Zona de meta: al entrar el jugador, completa el nivel/prototipo.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class GoalZone : MonoBehaviour
{
    [SerializeField] private string sceneToLoad = "01_MainMenu";
    [SerializeField] private float delay = 1.5f;
    [SerializeField] private string message = "Zona completada. Volviendo al menú...";
    [SerializeField] private bool triggerVictory = true;
    [SerializeField] private bool requiresSecretKey = false;
    [SerializeField] private bool requiresBossKey = false;
    [SerializeField] private bool requiresWavesCleared = false;
    [SerializeField] private WaveManager requiredWaveManager;
    [SerializeField] private string lockedMessage = "Acceso bloqueado. Necesitas la llave.";
    [SerializeField] private string wavesLockedMessage = "Acceso bloqueado. Elimina todas las oleadas.";
    [SerializeField] private bool useArrivalPosition;
    [SerializeField] private Vector2 arrivalPosition;
    [SerializeField] private string targetSpawnPointName = "";

    private bool triggered;

    private void Reset()
    {
        var col = GetComponent<Collider2D>();
        if (col != null) col.isTrigger = true;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (triggered || !other.CompareTag("Player")) return;

        var gm = GameManager.Instance != null ? GameManager.Instance : FindAnyObjectByType<GameManager>();
        var ui = FindAnyObjectByType<UIManager>();

        if (requiresSecretKey && (gm == null || !gm.HasSecretKey))
        {
            ui?.ShowTutorialMessage(lockedMessage, 2f);
            return;
        }

        if (requiresBossKey && (gm == null || !gm.HasBossKey))
        {
            ui?.ShowTutorialMessage(lockedMessage, 2f);
            return;
        }

        if (requiresWavesCleared)
        {
            WaveManager wm = requiredWaveManager != null ? requiredWaveManager : FindAnyObjectByType<WaveManager>();
            if (wm == null || !wm.Completed)
            {
                ui?.ShowTutorialMessage(wavesLockedMessage, 2f);
                return;
            }
        }

        triggered = true;
        Debug.Log($"[GoalZone] {message}");
        ui?.ShowTutorialMessage(message, delay);

        if (triggerVictory)
        {
            if (gm == null)
            {
                Debug.LogError("[GoalZone] GameManager not found; cannot complete victory.", this);
                return;
            }

            Invoke(nameof(RequestVictory), Mathf.Max(0f, delay));
            return;
        }

        if (!string.IsNullOrEmpty(sceneToLoad))
            Invoke(nameof(LoadScene), delay);
    }

    private void LoadScene()
    {
        var gm = GameManager.Instance != null ? GameManager.Instance : FindAnyObjectByType<GameManager>();
        if (gm != null)
        {
            if (!string.IsNullOrEmpty(targetSpawnPointName))
                gm.SetNextSpawnPoint(targetSpawnPointName);

            bool loaded = useArrivalPosition
                ? gm.LoadRoom(sceneToLoad, arrivalPosition)
                : gm.LoadRoom(sceneToLoad);
            if (!loaded) triggered = false;
            return;
        }

        if (Application.CanStreamedLevelBeLoaded(sceneToLoad))
            SceneManager.LoadScene(sceneToLoad);
        else
        {
            triggered = false;
            Debug.LogWarning($"[GoalZone] Escena '{sceneToLoad}' no encontrada en Build Settings.");
        }
    }

    private void RequestVictory()
    {
        var gm = GameManager.Instance != null ? GameManager.Instance : FindAnyObjectByType<GameManager>();
        if (gm != null)
            gm.RequestVictory();
        else
            Debug.LogError("[GoalZone] GameManager not found; cannot complete victory.", this);
    }
}
