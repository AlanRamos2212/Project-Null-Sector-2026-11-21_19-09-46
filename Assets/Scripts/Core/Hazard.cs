using UnityEngine;

/// <summary>
/// Zona de peligro: inflige daño al jugador al entrar/mantenerse.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class Hazard : MonoBehaviour
{
    [SerializeField] private float damage = 20f;
    [SerializeField] private float damageCooldown = 1f;
    [SerializeField] private bool destroyOnHit = false;

    private float lastDamageTime;

    private void Reset()
    {
        var col = GetComponent<Collider2D>();
        if (col != null) col.isTrigger = true;
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        if (Time.time < lastDamageTime + damageCooldown) return;

        var health = other.GetComponent<HealthSystem>();
        if (health == null) return;

        health.TakeDamage(damage);
        lastDamageTime = Time.time;
        Debug.Log($"[Hazard] {name} infligió {damage} de daño al jugador.");

        if (destroyOnHit)
            gameObject.SetActive(false);
    }
}
