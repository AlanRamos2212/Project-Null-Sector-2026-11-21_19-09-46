using UnityEngine;
using UnityEngine.Events;

[RequireComponent(typeof(Collider2D))]
public class Checkpoint : MonoBehaviour
{
    [Header("Message")]
    [Tooltip("Optional message broadcast when the checkpoint is reached.")]
    [SerializeField] private string checkpointMessage = "Checkpoint reached";

    [Tooltip("Event invoked with the checkpoint message when reached.")]
    [SerializeField] private UnityEvent<string> onCheckpointReached;

    private Collider2D col;
    private GameManager gameManager;
    private bool triggered;

    private void Awake()
    {
        col = GetComponent<Collider2D>();
        if (col != null && !col.isTrigger)
            col.isTrigger = true;

        gameManager = GameManager.Instance != null ? GameManager.Instance : FindAnyObjectByType<GameManager>();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        if (triggered) return;
        triggered = true;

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
        onCheckpointReached?.Invoke(checkpointMessage);
    }

    private void Reset()
    {
        col = GetComponent<Collider2D>();
        if (col == null)
            col = gameObject.AddComponent<BoxCollider2D>();

        col.isTrigger = true;
    }
}
