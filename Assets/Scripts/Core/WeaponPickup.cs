using UnityEngine;

/// <summary>
/// Pickup que otorga el arma inicial al jugador.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class WeaponPickup : MonoBehaviour
{
    [SerializeField] private string weaponName = "Pulse Blaster";
    [SerializeField] private bool destroyOnCollect = true;
    [SerializeField] private bool burstWeapon = false;
    [SerializeField, Min(1)] private int burstCount = 3;
    [SerializeField, Min(0.01f)] private float burstInterval = 0.08f;
    [SerializeField] private Sprite weaponSprite;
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
        var pc = other.GetComponent<PlayerController>();
        if (pc == null) return;

        var gm = GameManager.Instance != null ? GameManager.Instance : FindAnyObjectByType<GameManager>();
        if (gm == null)
        {
            Debug.LogError("[WeaponPickup] GameManager is required to persist collected weapons.", this);
            return;
        }
        if (gm.IsPickupCollected(PickupId)) { collected = true; if (destroyOnCollect) Destroy(gameObject); else gameObject.SetActive(false); return; }

        collected = true;
        pc.EquipWeapon(weaponName, burstWeapon, burstCount, burstInterval, weaponSprite);
        gm.MarkPickupCollected(PickupId);
        AudioManager.Instance?.PlayPickup();
        var ui = FindAnyObjectByType<UIManager>();
        if (ui != null)
        {
            ui.UpdateWeaponUI(weaponName);
            string msg = burstWeapon
                ? "Arma obtenida: " + weaponName + ". Click izquierdo para disparar ráfaga (" + burstCount + ")."
                : "Arma obtenida: " + weaponName + ". Click izquierdo para disparar.";
            ui.ShowTutorialMessage(msg, 4f);
        }
        if (destroyOnCollect) Destroy(gameObject);
        else gameObject.SetActive(false);
    }
}
