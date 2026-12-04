using UnityEngine;

/// <summary>
/// Proyectil simple disparado por el jugador.
/// </summary>
[RequireComponent(typeof(Collider2D), typeof(Rigidbody2D))]
public class Bullet : MonoBehaviour
{
    [SerializeField] private float speed = 12f;
    [SerializeField] private float damage = 15f;
    [SerializeField] private float lifetime = 2f;

    private Vector2 direction = Vector2.right;
    private GameObject owner;
    private Rigidbody2D rb;
    private Collider2D bulletCollider;
    private readonly RaycastHit2D[] castHits = new RaycastHit2D[16];
    private ContactFilter2D hitFilter;
    private bool hasHit;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        bulletCollider = GetComponent<Collider2D>();
        if (rb == null || bulletCollider == null)
        {
            Debug.LogError("[Bullet] A Collider2D and Rigidbody2D are required for projectile movement and hits.", this);
            enabled = false;
            return;
        }

        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.gravityScale = 0f;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        bulletCollider.isTrigger = true;

        hitFilter.SetLayerMask(Physics2D.AllLayers);
        hitFilter.useTriggers = true;
    }

    public void Init(Vector2 dir, GameObject ownerObj, float dmg = 15f)
    {
        direction = dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector2.right;
        owner = ownerObj;
        damage = dmg;
        Destroy(gameObject, lifetime);
    }

    private void FixedUpdate()
    {
        if (rb == null || bulletCollider == null || hasHit) return;

        float distance = speed * Time.fixedDeltaTime;
        int hitCount = bulletCollider.Cast(direction, hitFilter, castHits, distance);
        for (int i = 0; i < hitCount; i++)
        {
            if (TryHit(castHits[i].collider))
                return;
        }

        rb.MovePosition(rb.position + direction * distance);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        TryHit(other);
    }

    private bool TryHit(Collider2D other)
    {
        if (other == null || hasHit) return false;
        if (owner != null && (other.transform == owner.transform || other.transform.IsChildOf(owner.transform))) return false;
        if (other.CompareTag("Player")) return false;

        HealthSystem hs = other.GetComponentInParent<HealthSystem>();
        if (hs == null && other.attachedRigidbody != null)
            hs = other.attachedRigidbody.GetComponentInParent<HealthSystem>();

        if (hs != null)
        {
            hasHit = true;
            hs.TakeDamage(damage);
            AudioManager.Instance?.PlayHit();
            Destroy(gameObject);
            return true;
        }

        if (!other.isTrigger)
        {
            hasHit = true;
            Destroy(gameObject);
            return true;
        }

        return false;
    }
}
