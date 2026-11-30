using UnityEngine;
using UnityEngine.Events;

[RequireComponent(typeof(Collider2D))]
public class Checkpoint : MonoBehaviour
{
    [Header("Message")]
    [Tooltip("Optional message broadcast when the checkpoint is reached.")]
    [SerializeField] private string checkpointMessage = "Punto de control guardado.";

    [Tooltip("Event invoked with the checkpoint message when reached.")]
    [SerializeField] private UnityEvent<string> onCheckpointReached;
    [SerializeField] private UIManager uiManager;

    private Collider2D col;
    private GameManager gameManager;
    private bool triggered;

    private void Awake()
    {
        col = GetComponent<Collider2D>();
        if (col != null && !col.isTrigger)
            col.isTrigger = true;

        gameManager = GameManager.Instance != null ? GameManager.Instance : FindAnyObjectByType<GameManager>();
        if (uiManager == null)
            uiManager = FindAnyObjectByType<UIManager>();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        if (triggered) return;

        if (gameManager == null)
        {
            gameManager = GameManager.Instance != null ? GameManager.Instance : FindAnyObjectByType<GameManager>();
            if (gameManager == null)
            {
                Debug.LogWarning("[Checkpoint] GameManager not found; cannot save progress.");
                return;
            }
        }

        gameManager.SetCheckpoint(transform.position);
        gameManager.SaveProgress();
        triggered = true;
        AudioManager.Instance?.PlayCheckpoint();
        onCheckpointReached?.Invoke(checkpointMessage);

        if (uiManager == null)
            uiManager = FindAnyObjectByType<UIManager>();
        uiManager?.ShowTutorialMessage(checkpointMessage, 2.5f);
    }

    private void Reset()
    {
        col = GetComponent<Collider2D>();
        if (col == null)
            col = gameObject.AddComponent<BoxCollider2D>();

        col.isTrigger = true;
    }
}
