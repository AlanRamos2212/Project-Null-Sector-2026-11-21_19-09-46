using UnityEngine;

/// <summary>
/// Muestra un mensaje de "La Voz" en la consola verde al entrar en la zona.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class VoiceTrigger : MonoBehaviour
{
    [SerializeField, TextArea] private string message = "SISTEMA: señal detectada.";
    [SerializeField] private float duration = 4f;
    [SerializeField] private bool oneShot = true;

    private bool triggered;
    private UIManager uiManager;

    private void Reset()
    {
        var col = GetComponent<Collider2D>();
        if (col != null) col.isTrigger = true;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        if (oneShot && triggered) return;

        if (uiManager == null)
            uiManager = GameManager.Instance != null ? FindUIManager() : FindUIManager();
        if (uiManager == null) return;

        triggered = true;
        uiManager.ShowVoiceMessage(message, duration);
        Debug.Log($"[LaVoz] {message}");
    }

    private static UIManager FindUIManager()
    {
        var canvas = GameObject.Find("HUDCanvas");
        if (canvas != null)
        {
            var ui = canvas.GetComponent<UIManager>();
            if (ui != null) return ui;
        }
        return Object.FindAnyObjectByType<UIManager>();
    }
}
