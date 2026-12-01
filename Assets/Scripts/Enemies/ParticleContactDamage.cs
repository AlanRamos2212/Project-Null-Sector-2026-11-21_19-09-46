using UnityEngine;

[RequireComponent(typeof(ParticleSystem))]
public class ParticleContactDamage : MonoBehaviour
{
    [SerializeField, Min(0f)] private float damage = 10f;
    [SerializeField, Min(0f)] private float hitCooldown = 0.25f;

    private float lastHitTime = -999f;

    private void OnParticleCollision(GameObject other)
    {
        if (other == null) return;
        if (Time.time < lastHitTime + hitCooldown) return;

        bool isPlayer = other.CompareTag("Player") || other.GetComponentInParent<PlayerController>() != null;
        HealthSystem health = other.GetComponent<HealthSystem>();
        if (health == null)
            health = other.GetComponentInParent<HealthSystem>();

        if (!isPlayer && health == null)
            return;

        if (!isPlayer)
        {
            // Avoid damaging enemies or non-player entities that happen to have HealthSystem.
            if (health.GetComponent<PlayerController>() == null && !health.CompareTag("Player"))
                return;
        }

        if (health == null)
            return;

        health.TakeDamage(damage);
        AudioManager.Instance?.PlayPlayerHurt();
        lastHitTime = Time.time;
    }
}
