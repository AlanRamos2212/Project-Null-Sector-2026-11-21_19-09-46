using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class ScenePortal : MonoBehaviour
{
    [SerializeField] private string sceneToLoad = "";
    [SerializeField, Min(0f)] private float delay = 0.5f;
    [SerializeField, TextArea] private string message = "";
    [SerializeField] private bool useArrivalPosition;
    [SerializeField] private Vector2 arrivalPosition;
    [SerializeField] private bool requiresWavesCleared = false;
    [SerializeField] private WaveManager requiredWaveManager;
    [SerializeField] private string wavesLockedMessage = "ACCESO BLOQUEADO // Completa todas las oleadas para avanzar.";

    private bool triggered;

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

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (triggered || !other.CompareTag("Player") || string.IsNullOrWhiteSpace(sceneToLoad)) return;

        if (requiresWavesCleared)
        {
            WaveManager wm = requiredWaveManager != null ? requiredWaveManager : FindAnyObjectByType<WaveManager>();
            if (wm == null || !wm.Completed)
            {
                var ui = FindAnyObjectByType<UIManager>();
                ui?.ShowTutorialMessage(wavesLockedMessage, 2f);
                return;
            }
        }

        triggered = true;

        if (!string.IsNullOrWhiteSpace(message))
        {
            var ui = FindAnyObjectByType<UIManager>();
            ui?.ShowTutorialMessage(message, Mathf.Max(0.1f, delay));
        }

        if (delay > 0f) Invoke(nameof(LoadRoom), delay);
        else LoadRoom();
    }

    private void LoadRoom()
    {
        var gm = GameManager.Instance != null ? GameManager.Instance : FindAnyObjectByType<GameManager>();
        if (gm == null)
        {
            Debug.LogWarning("[ScenePortal] GameManager not found; room state cannot be preserved.", this);
            triggered = false;
            return;
        }

        bool loaded = useArrivalPosition
            ? gm.LoadRoom(sceneToLoad, arrivalPosition)
            : gm.LoadRoom(sceneToLoad);
        if (!loaded) triggered = false;
    }
}
