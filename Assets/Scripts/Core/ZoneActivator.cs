using UnityEngine;

/// <summary>
/// Activa objetos (enemigos, props, etc.) cuando el jugador entra en la zona.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class ZoneActivator : MonoBehaviour
{
    [SerializeField] private GameObject[] targets;
    [SerializeField] private bool oneShot = true;
    [SerializeField] private string tutorialMessage = "";
    [SerializeField] private float messageDuration = 2.5f;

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
        if (triggered && oneShot) return;
        if (!other.CompareTag("Player")) return;

        triggered = true;
        for (int i = 0; i < targets.Length; i++)
        {
            if (targets[i] != null) targets[i].SetActive(true);
        }

        if (!string.IsNullOrEmpty(tutorialMessage))
        {
            var ui = FindAnyObjectByType<UIManager>();
            ui?.ShowTutorialMessage(tutorialMessage, messageDuration);
        }
    }
}
