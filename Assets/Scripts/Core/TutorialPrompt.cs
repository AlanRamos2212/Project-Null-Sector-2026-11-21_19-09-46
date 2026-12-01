using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Muestra un mensaje de tutorial al entrar en la zona.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class TutorialPrompt : MonoBehaviour
{
    [SerializeField, TextArea] private string message = "Usa A/D para moverte, Espacio para saltar, Click izquierdo para atacar.";
    [SerializeField] private UIManager uiManager;
    [SerializeField] private Text uiText;
    [SerializeField, Min(0f)] private float duration = 3f;
    [SerializeField] private bool hideOnExit = true;

    private void Reset()
    {
        var col = GetComponent<Collider2D>();
        if (col != null) col.isTrigger = true;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        if (uiManager == null) uiManager = FindAnyObjectByType<UIManager>();
        if (uiManager != null)
        {
            uiManager.ShowTutorialMessage(message, duration);
            return;
        }

        Debug.Log($"[Tutorial] {message}");
        if (uiText != null)
        {
            uiText.text = message;
            uiText.gameObject.SetActive(true);
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (!hideOnExit || !other.CompareTag("Player")) return;
        if (uiManager != null)
        {
            uiManager.HideTutorialMessage();
            return;
        }
        if (uiText != null)
            uiText.gameObject.SetActive(false);
    }
}
