using UnityEngine;

/// <summary>
/// Pickup que otorga el arma inicial al jugador.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class WeaponPickup : MonoBehaviour
{
    [SerializeField] private string weaponName = "Pulse Blaster";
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
        var pc = other.GetComponent<PlayerController>();
        if (pc == null) return;

        collected = true;
        pc.EquipWeapon(weaponName);
        AudioManager.Instance?.PlayPickup();
        var ui = FindAnyObjectByType<UIManager>();
        if (ui != null)
        {
            ui.UpdateWeaponUI(weaponName);
            ui.ShowTutorialMessage("Arma obtenida: " + weaponName + ". Click izquierdo para disparar.", 4f);
        }
        if (destroyOnCollect) Destroy(gameObject);
        else gameObject.SetActive(false);
    }
}
