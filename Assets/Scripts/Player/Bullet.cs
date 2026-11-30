using UnityEngine;

/// <summary>
/// Proyectil simple disparado por el jugador.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class Bullet : MonoBehaviour
{
    [SerializeField] private float speed = 12f;
    [SerializeField] private float damage = 15f;
    [SerializeField] private float lifetime = 2f;

    private Vector2 direction = Vector2.right;
    private GameObject owner;

    public void Init(Vector2 dir, GameObject ownerObj, float dmg = 15f)
    {
        direction = dir.normalized;
        owner = ownerObj;
        damage = dmg;
        Destroy(gameObject, lifetime);
    }

    private void Update()
    {
        transform.Translate(direction * speed * Time.deltaTime, Space.World);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.gameObject == owner) return;
        if (other.CompareTag("Player")) return;

        var hs = other.GetComponent<HealthSystem>();
        if (hs != null)
        {
            hs.TakeDamage(damage);
            AudioManager.Instance?.PlayHit();
        }

        // Ignorar triggers de tutorial/pickups visuales sin salud
        if (hs != null || !other.isTrigger)
            Destroy(gameObject);
    }
}
