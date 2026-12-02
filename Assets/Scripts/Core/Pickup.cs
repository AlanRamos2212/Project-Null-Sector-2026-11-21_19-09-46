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
    [SerializeField] private string pickupId = "";
    [SerializeField] private string persistentId = ""; // Legacy override; pickupId takes precedence.

    private bool collected;
    private string PickupId
    {
        get
        {
            if (!string.IsNullOrEmpty(pickupId)) return pickupId;
            if (!string.IsNullOrEmpty(persistentId)) return persistentId;
            return $"{gameObject.scene.name}/{gameObject.name}";
        }
    }

    private void Reset()
    {
        var col = GetComponent<Collider2D>();
        if (col != null) col.isTrigger = true;
    }

    private void Start()
    {
        var gm = GameManager.Instance != null ? GameManager.Instance : FindAnyObjectByType<GameManager>();
        if (gm != null && gm.IsPickupCollected(PickupId))
        {
            collected = true;
            if (destroyOnCollect) Destroy(gameObject);
            else gameObject.SetActive(false);
            return;
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (collected || !other.CompareTag("Player")) return;

        var gm = GameManager.Instance != null ? GameManager.Instance : FindAnyObjectByType<GameManager>();
        if (gm == null)
        {
            Debug.LogError("[Pickup] GameManager is required to persist collected items.", this);
            return;
        }
        if (gm.IsPickupCollected(PickupId)) { collected = true; if (destroyOnCollect) Destroy(gameObject); else gameObject.SetActive(false); return; }

        HealthSystem health = other.GetComponent<HealthSystem>();
        if (healAmount > 0f && scoreValue <= 0 && (health == null || health.GetCurrentHealth >= health.MaxHealth))
            return;

        collected = true;
        gm.MarkPickupCollected(PickupId);
        AudioManager.Instance?.PlayPickup();
        gm.AddScore(scoreValue);

        if (healAmount > 0f)
        {
            health?.Heal(healAmount);
        }

        if (destroyOnCollect) Destroy(gameObject);
        else gameObject.SetActive(false);
    }
}
