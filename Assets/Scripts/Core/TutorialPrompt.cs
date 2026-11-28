using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Muestra un mensaje de tutorial al entrar en la zona.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class TutorialPrompt : MonoBehaviour
{
    [SerializeField, TextArea] private string message = "Usa A/D para moverte, Espacio para saltar, Click izq para atacar.";
    [SerializeField] private Text uiText;
    [SerializeField] private bool hideOnExit = true;

    private void Reset()
    {
        var col = GetComponent<Collider2D>();
        if (col != null) col.isTrigger = true;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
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
        if (uiText != null)
            uiText.gameObject.SetActive(false);
    }
}
