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
    [SerializeField] private string persistentId = "";

    private bool collected;
    private string collectionId;

    private void Reset()
    {
        var col = GetComponent<Collider2D>();
        if (col != null) col.isTrigger = true;
    }

    private void Awake()
    {
        collectionId = string.IsNullOrWhiteSpace(persistentId)
            ? GameManager.BuildPickupId(gameObject)
            : persistentId;
    }

    private void Start()
    {
        GameManager manager = GameManager.Instance;
        if (manager != null && manager.HasCollectedPickup(collectionId))
        {
            collected = true;
            gameObject.SetActive(false);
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

        HealthSystem health = other.GetComponent<HealthSystem>();
        if (healAmount > 0f && scoreValue <= 0 && (health == null || health.GetCurrentHealth >= health.MaxHealth))
            return;
        if (!gm.TryCollectPickup(collectionId)) return;

        collected = true;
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
