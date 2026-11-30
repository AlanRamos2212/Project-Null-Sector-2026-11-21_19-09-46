using UnityEngine;

/// <summary>
/// Pickup simple: suma puntaje y opcionalmente cura.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class Pickup : MonoBehaviour
{
    [SerializeField] private int scoreValue = 10;
    [SerializeField] private float healAmount = 0f;
    [SerializeField] private bool destroyOnCollect = true;

    private bool collected;

    private void Reset()
    {
        var col = GetComponent<Collider2D>();
        if (col != null) col.isTrigger = true;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (collected || !other.CompareTag("Player")) return;
        collected = true;
        AudioManager.Instance?.PlayPickup();

        var gm = GameManager.Instance != null ? GameManager.Instance : FindAnyObjectByType<GameManager>();
        if (gm != null) gm.AddScore(scoreValue);

        if (healAmount > 0f)
        {
            var hs = other.GetComponent<HealthSystem>();
            if (hs != null) hs.Heal(healAmount);
        }

        if (destroyOnCollect) Destroy(gameObject);
        else gameObject.SetActive(false);
    }
}
