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

    [Header("Configuración de Spawn")]
    [Tooltip("Tiempo en segundos hasta que el enemigo se activa.")]
    [SerializeField] private float spawnDelay = 6f;

    [Tooltip("Tipo de cuerpo antes de activarse.")]
    [SerializeField] private RigidbodyType2D initialBodyType = RigidbodyType2D.Kinematic;

    [Header("Persistencia")]
    [SerializeField] private string enemyId = "";

    private float lastContactTime;
    private bool isPlayerInContact = false;
    private bool isActive = true;
    private bool playerCollisionIgnored = false;
    private bool deadPersistent;
    private bool persistent = true;
    private HealthSystem playerHealthSystem;
    public bool IsActive => isActive;

    /// <summary>
    /// Para enemigos instanciados en runtime (oleadas): no leer ni guardar su muerte en GameManager,
    /// ya que los clones comparten nombre y se desactivarían entre sí. Llamar justo tras Instantiate.
    /// </summary>
    public void DisablePersistence() => persistent = false;
    private string EnemyId
    {
        get
        {
            if (!string.IsNullOrEmpty(enemyId)) return enemyId;
            return $"{gameObject.scene.name}/{gameObject.name}";
        }
    }

    protected override void Awake()
    {
        base.Awake();
        rb = GetComponent<Rigidbody2D>();

        if (spawnDelay > 0f)
        {
            isActive = false;
            if (rb != null)
            {
                rb.bodyType = initialBodyType;
                rb.gravityScale = 0f;
                rb.linearVelocity = Vector2.zero;
                rb.constraints = RigidbodyConstraints2D.FreezeRotation;
            }
            Invoke(nameof(ActivateEnemy), spawnDelay);
        }

        IgnorePlayerCollision();
        Debug.Log("[EnemyHealth] Componente HealthSystem heredado activado.");
    }

    private void Start()
    {
        var gm = GameManager.Instance != null ? GameManager.Instance : FindAnyObjectByType<GameManager>();
        if (persistent && gm != null && gm.IsEnemyDead(EnemyId))
        {
            deadPersistent = true;
            CancelInvoke(nameof(ActivateEnemy));
            SetHealth(0f);
            gameObject.SetActive(false);
            return;
        }
        IgnorePlayerCollision();
    }

    private void OnEnable()
    {
        if (deadPersistent)
        {
            gameObject.SetActive(false);
        }
    }

    private void IgnorePlayerCollision()
    {
        if (playerCollisionIgnored) return;

        GameObject player = null;
        try
        {
            player = GameObject.FindGameObjectWithTag("Player");
        }
        catch
        {
            player = null;
        }

        if (player == null)
        {
            var pc = FindAnyObjectByType<PlayerController>();
            player = pc != null ? pc.gameObject : null;
        }

        if (player == null) return;

        Collider2D[] enemyColliders = GetComponents<Collider2D>();
        Collider2D[] playerColliders = player.GetComponentsInChildren<Collider2D>();

        for (int i = 0; i < enemyColliders.Length; i++)
        {
            Collider2D enemyCol = enemyColliders[i];
            if (enemyCol == null || enemyCol.isTrigger) continue;

            for (int j = 0; j < playerColliders.Length; j++)
            {
                Collider2D playerCol = playerColliders[j];
                if (playerCol == null || playerCol.isTrigger) continue;
                Physics2D.IgnoreCollision(enemyCol, playerCol, true);
            }
        }

        playerCollisionIgnored = true;
    }

    private void ActivateEnemy()
    {
        isActive = true;
        if (rb != null)
        {
            rb.bodyType = RigidbodyType2D.Dynamic;
            bool flying = TryGetComponent<EnemyAI>(out var ai) && ai.IsFlying;
            rb.gravityScale = flying ? 0f : 3f;
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        }
        Debug.Log("[EnemyHealth] Enemy activado después de " + spawnDelay + " segundos.");
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!isActive) return;
        // Detectar cuando el jugador toca al enemigo
        if (other.CompareTag("Player"))
        {
            IgnorePlayerCollision();
            isPlayerInContact = true;
            lastContactTime = Time.time;
            playerHealthSystem = other.GetComponent<HealthSystem>();
            if (playerHealthSystem == null)
                playerHealthSystem = other.GetComponentInParent<HealthSystem>();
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
        if (!isActive) return;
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
        if (deadPersistent) return;
        deadPersistent = true;
        var gm = GameManager.Instance != null ? GameManager.Instance : FindAnyObjectByType<GameManager>();
        if (persistent && gm != null) gm.MarkEnemyDead(EnemyId);
        base.Die();
        Debug.Log("[EnemyHealth] Enemigo derrotado.");
        AudioManager.Instance?.PlayEnemyDeath();
        gameObject.SetActive(false);
    }

    public void ResetForRoom()
    {
        var gm = GameManager.Instance != null ? GameManager.Instance : FindAnyObjectByType<GameManager>();
        if (deadPersistent || (gm != null && gm.IsEnemyDead(EnemyId))) { gameObject.SetActive(false); return; }
        CancelInvoke(nameof(ActivateEnemy));
        if (rb == null)
            rb = GetComponent<Rigidbody2D>();

        isActive = true;
        isPlayerInContact = false;
        playerHealthSystem = null;
        lastContactTime = 0f;
        SetHealth(1f);

        if (rb != null)
        {
            rb.bodyType = RigidbodyType2D.Dynamic;
            bool flying = TryGetComponent<EnemyAI>(out var ai2) && ai2.IsFlying;
            rb.gravityScale = flying ? 0f : 3f;
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;
            rb.linearVelocity = Vector2.zero;
            rb.angularVelocity = 0f;
        }
    }

    // Draw gizmos para visualizar el radio de daño en el editor
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, 0.5f);
    }
}