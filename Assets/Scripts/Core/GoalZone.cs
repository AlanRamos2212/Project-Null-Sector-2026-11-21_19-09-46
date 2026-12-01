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

    private bool triggered;

    private void Reset()
    {
        var col = GetComponent<Collider2D>();
        if (col != null) col.isTrigger = true;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (triggered || !other.CompareTag("Player")) return;
        triggered = true;
        Debug.Log($"[GoalZone] {message}");
        var ui = FindAnyObjectByType<UIManager>();
        ui?.ShowTutorialMessage(message, delay);

        var gm = GameManager.Instance != null ? GameManager.Instance : FindAnyObjectByType<GameManager>();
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
            if (!gm.LoadRoom(sceneToLoad)) triggered = false;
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
