using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class EnemyAI : MonoBehaviour
{
    [Header("Waypoints")]
    [Tooltip("Patrol waypoints. Needs at least 2 entries for left/right patrol.")]
    [SerializeField] private Transform[] waypoints;

    [Tooltip("Optional left waypoint if the array is not used.")]
    [SerializeField] private Transform leftWaypoint;

    [Tooltip("Optional right waypoint if the array is not used.")]
    [SerializeField] private Transform rightWaypoint;

    [Header("Player Detection")]
    [Tooltip("Manual player reference fallback. If empty, searches by 'Player' tag.")]
    [SerializeField] private Transform playerReference;

    [Tooltip("Distance at which the enemy starts chasing the player.")]
    [SerializeField] private float detectionRadius = 999f;

    [Header("Movement")]
    [SerializeField] private float patrolSpeed = 2f;
    [SerializeField] private float chaseSpeed = 4f;
    [SerializeField] private float waypointReachedDistance = 0.2f;
    [SerializeField] private bool flying = false;
    [SerializeField, Min(0f)] private float flyingMinHeight = 1.2f;

    [Header("Ranged Attack")]
    [SerializeField] private bool canAttack = true;
    [SerializeField, Min(0f)] private float attackRange = 6f;
    [SerializeField, Min(0.1f)] private float attackCooldown = 1.5f;
    [SerializeField, Min(0f)] private float projectileDamage = 8f;
    [SerializeField, Min(0f)] private float projectileSpeed = 7f;
    [SerializeField] private Color projectileColor = new Color(1f, 0.45f, 0.1f, 1f);
    [SerializeField] private Vector2 projectileSpawnOffset = new Vector2(0.4f, 0.2f);

    private Rigidbody2D rb;
    private SpriteRenderer spriteRenderer;
    private Transform player;
    private int currentWaypointIndex;
    private float playerResolveInterval = 0.5f;
    private float lastPlayerResolveTime;
    private float lastAttackTime;

    public bool IsFlying => flying;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();

        ResolveWaypoints();
        ResolvePlayer();

        if (waypoints != null && waypoints.Length > 0 && waypoints[0] != null)
            currentWaypointIndex = 0;
        if (flying && rb != null) rb.gravityScale = 0f;
    }

    private void FixedUpdate()
    {
        if (rb == null) return;
        if (TryGetComponent<EnemyHealth>(out var enemyHealth) && !enemyHealth.IsActive)
        {
            rb.linearVelocity = flying ? Vector2.zero : new Vector2(0f, rb.linearVelocity.y);
            return;
        }

        if (player == null && Time.time >= lastPlayerResolveTime + playerResolveInterval)
        {
            ResolvePlayer();
            lastPlayerResolveTime = Time.time;
        }

        bool chasing = CanChasePlayer();
        float distanceToPlayer = player != null ? Vector2.Distance(transform.position, player.position) : float.PositiveInfinity;
        bool inAttackRange = canAttack && player != null && distanceToPlayer <= attackRange;
        if (inAttackRange)
            TryAttack();

        Vector2 targetPosition;
        float speed;

        if (chasing && player != null)
        {
            targetPosition = player.position;
            speed = chaseSpeed;
        }
        else
        {
            if (waypoints == null || waypoints.Length == 0 || waypoints[currentWaypointIndex] == null)
            {
                rb.linearVelocity = flying ? Vector2.zero : new Vector2(0f, rb.linearVelocity.y);
                if (inAttackRange && player != null)
                    UpdateFacing(player.position.x - transform.position.x);
                return;
            }

            targetPosition = waypoints[currentWaypointIndex].position;
            speed = patrolSpeed;

            if (Vector2.Distance(transform.position, targetPosition) <= waypointReachedDistance)
            {
                currentWaypointIndex = (currentWaypointIndex + 1) % waypoints.Length;
                if (waypoints[currentWaypointIndex] == null)
                {
                    rb.linearVelocity = flying ? Vector2.zero : new Vector2(0f, rb.linearVelocity.y);
                    if (inAttackRange && player != null)
                        UpdateFacing(player.position.x - transform.position.x);
                    return;
                }
                targetPosition = waypoints[currentWaypointIndex].position;
            }
        }

        Vector2 direction = ((Vector2)targetPosition - (Vector2)transform.position);
        if (direction.sqrMagnitude > 0.0001f) direction.Normalize();
        if (!flying && !chasing) direction.y = 0f;

        if (flying)
        {
            float minY = GetFlyingMinY();
            if (transform.position.y < minY && direction.y < 0f) direction.y = 0f;
            rb.gravityScale = 0f;
            rb.linearVelocity = direction * speed;
            if (transform.position.y < minY)
                rb.linearVelocity = new Vector2(rb.linearVelocity.x, Mathf.Max(rb.linearVelocity.y, 1f));
        }
        else
        {
            rb.linearVelocity = new Vector2(direction.x * speed, rb.linearVelocity.y);
        }

        if (inAttackRange && player != null)
            UpdateFacing(player.position.x - transform.position.x);
        else
            UpdateFacing(rb.linearVelocity.x);
    }

    private bool CanChasePlayer()
    {
        if (player == null) return false;
        return detectionRadius <= 0f || Vector2.Distance(transform.position, player.position) <= detectionRadius;
    }

    private void UpdateFacing(float moveX)
    {
        if (spriteRenderer == null) return;
        if (Mathf.Abs(moveX) > 0.01f)
            spriteRenderer.flipX = moveX < 0f;
    }

    private void ResolveWaypoints()
    {
        if (waypoints != null && waypoints.Length > 0) return;

        if (leftWaypoint != null && rightWaypoint != null)
            waypoints = new Transform[] { leftWaypoint, rightWaypoint };
        else
            waypoints = System.Array.Empty<Transform>();
    }

    private void ResolvePlayer()
    {
        if (playerReference != null)
        {
            player = playerReference;
            return;
        }

        GameObject playerGO = GameObject.FindWithTag("Player");
        if (playerGO != null)
            player = playerGO.transform;
    }

    private void TryAttack()
    {
        if (!canAttack || player == null) return;
        if (Time.time < lastAttackTime + attackCooldown) return;
        if (Vector2.Distance(transform.position, player.position) > attackRange) return;

        SpawnProjectile();
        lastAttackTime = Time.time;
    }

    private void SpawnProjectile()
    {
        if (player == null) return;

        Vector2 facingDir = player.position.x < transform.position.x ? Vector2.left : Vector2.right;
        Vector2 spawnOffset = projectileSpawnOffset;
        spawnOffset.x = Mathf.Abs(spawnOffset.x) * facingDir.x;
        Vector3 spawnPos = transform.position + (Vector3)spawnOffset;

        Vector2 dir = ((Vector2)player.position - (Vector2)spawnPos);
        if (dir.sqrMagnitude <= 0.0001f)
            dir = facingDir;
        dir.Normalize();

        GameObject go = new GameObject("EnemyProjectile");
        go.transform.position = spawnPos;
        go.transform.rotation = Quaternion.identity;

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = GetProjectileSprite();
        sr.color = projectileColor;
        sr.sortingOrder = 20;

        CircleCollider2D col = go.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = 0.12f;

        Rigidbody2D projectileRb = go.AddComponent<Rigidbody2D>();
        projectileRb.bodyType = RigidbodyType2D.Kinematic;
        projectileRb.gravityScale = 0f;
        projectileRb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        projectileRb.interpolation = RigidbodyInterpolation2D.Interpolate;

        EnemyProjectile projectile = go.AddComponent<EnemyProjectile>();
        projectile.Init(dir, projectileDamage, projectileSpeed, projectileColor);
    }

    private static Sprite projectileSprite;

    private static Sprite GetProjectileSprite()
    {
        if (projectileSprite != null) return projectileSprite;

        Texture2D tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        Color32 white = new Color32(255, 255, 255, 255);
        Color32[] pixels = new Color32[16];
        for (int i = 0; i < pixels.Length; i++)
            pixels[i] = white;
        tex.SetPixels32(pixels);
        tex.Apply();
        projectileSprite = Sprite.Create(tex, new Rect(0f, 0f, 4f, 4f), new Vector2(0.5f, 0.5f), 16f);
        projectileSprite.name = "EnemyProjectile_RuntimeSprite";
        return projectileSprite;
    }

    private float GetFlyingMinY()
    {
        if (waypoints != null)
        {
            for (int i = 0; i < waypoints.Length; i++)
            {
                if (waypoints[i] != null) return waypoints[i].position.y - 0.5f;
            }
        }
        return transform.position.y - flyingMinHeight;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, detectionRadius);

        if (waypoints == null) return;

        Gizmos.color = Color.cyan;
        for (int i = 0; i < waypoints.Length; i++)
        {
            if (waypoints[i] == null) continue;
            Gizmos.DrawWireSphere(waypoints[i].position, 0.2f);
            if (i + 1 < waypoints.Length && waypoints[i + 1] != null)
                Gizmos.DrawLine(waypoints[i].position, waypoints[i + 1].position);
        }

        if (waypoints.Length > 1 && waypoints[0] != null && waypoints[waypoints.Length - 1] != null)
            Gizmos.DrawLine(waypoints[waypoints.Length - 1].position, waypoints[0].position);
    }
}
