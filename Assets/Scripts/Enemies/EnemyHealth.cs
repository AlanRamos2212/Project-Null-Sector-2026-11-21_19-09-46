using UnityEngine;

/// <summary>
/// EnemyHealth es una configuración mínima de HealthSystem para enemigos.
/// El PlayerController ya sabe cómo llamar a TakeDamage() en cualquier objeto
/// que tenga HealthSystem, así que este script es esencialmente el mismo
/// pero configurado para ser añadido a prefabs de enemigos.
/// </summary>
[RequireComponent(typeof(Collider2D))]
[RequireComponent(typeof(Rigidbody2D))]
public class EnemyHealth : HealthSystem
{
    [Header("Configuración de Enemigo")]
    [Tooltip("Cantidad de daño que este enemigo inflige al jugador al contacto.")]
    [SerializeField] private float contactDamage = 10f;

    [Tooltip("Tiempo en segundos que el enemigo permanece 'atacando' al contacto.")]
    [SerializeField] private float contactCooldown = 1f;

    private float lastContactTime;
    private bool isPlayerInContact = false;
    private HealthSystem playerHealthSystem;

    protected override void Awake()
    {
        base.Awake();
        Debug.Log("[EnemyHealth] Componente HealthSystem heredado activado.");
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        // Detectar cuando el jugador toca al enemigo
        if (other.CompareTag("Player"))
        {
            isPlayerInContact = true;
            lastContactTime = Time.time;
            playerHealthSystem = other.GetComponent<HealthSystem>();
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            isPlayerInContact = false;
            playerHealthSystem = null;
        }
    }

    private void Update()
    {
        // Infligir daño continuo al jugador si está en contacto y hay cooldown
        if (isPlayerInContact && Time.time >= lastContactTime + contactCooldown)
        {
            if (playerHealthSystem != null)
            {
                playerHealthSystem.TakeDamage(contactDamage);
                lastContactTime = Time.time; // Resetear cooldown
            }
        }
    }

    protected override void Die()
    {
        Debug.Log("[EnemyHealth] Enemigo derrotado.");
        gameObject.SetActive(false);
    }

    // Draw gizmos para visualizar el radio de daño en el editor
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, 0.5f);
    }
}