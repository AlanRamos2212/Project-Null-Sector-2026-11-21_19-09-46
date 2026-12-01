using UnityEngine;

public class EnemyProjectile : MonoBehaviour
{
    [SerializeField] private float speed = 7f;
    [SerializeField] private float damage = 8f;
    [SerializeField] private float lifetime = 3f;

    private Vector2 direction;
    private bool initialized;

    public void Init(Vector2 dir, float dmg, float spd, Color color)
    {
        direction = dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector2.right;
        damage = dmg;
        speed = spd;
        initialized = true;

        SpriteRenderer sr = GetComponent<SpriteRenderer>();
        if (sr == null)
            sr = GetComponentInChildren<SpriteRenderer>();
        if (sr != null)
            sr.color = color;

        if (lifetime > 0f)
            Destroy(gameObject, lifetime);
    }

    private void Update()
    {
        if (!initialized) return;
        transform.Translate(direction * speed * Time.deltaTime, Space.World);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!initialized || other == null) return;

        if (other.GetComponentInParent<EnemyAI>() != null || other.GetComponentInParent<EnemyHealth>() != null)
            return;

        HealthSystem health = other.GetComponent<HealthSystem>();
        if (health == null)
            health = other.GetComponentInParent<HealthSystem>();

        bool isPlayer = other.GetComponentInParent<PlayerController>() != null;
        if (!isPlayer)
        {
            try { isPlayer = other.CompareTag("Player"); }
            catch { isPlayer = false; }
        }
        if (isPlayer && health != null)
        {
            health.TakeDamage(damage);
            AudioManager.Instance?.PlayPlayerHurt();
            Destroy(gameObject);
            return;
        }

        if (!other.isTrigger)
            Destroy(gameObject);
    }
}
