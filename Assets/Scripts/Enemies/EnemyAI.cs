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
    [SerializeField] private float detectionRadius = 5f;

    [Header("Movement")]
    [SerializeField] private float patrolSpeed = 2f;
    [SerializeField] private float chaseSpeed = 4f;
    [SerializeField] private float waypointReachedDistance = 0.2f;

    private Rigidbody2D rb;
    private SpriteRenderer spriteRenderer;
    private Transform player;
    private int currentWaypointIndex;
    private float playerResolveInterval = 0.5f;
    private float lastPlayerResolveTime;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();

        ResolveWaypoints();
        ResolvePlayer();

        if (waypoints != null && waypoints.Length > 0 && waypoints[0] != null)
            currentWaypointIndex = 0;
    }

    private void FixedUpdate()
    {
        if (rb == null) return;
        if (TryGetComponent<EnemyHealth>(out var enemyHealth) && !enemyHealth.IsActive)
        {
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            return;
        }

        if (player == null && Time.time >= lastPlayerResolveTime + playerResolveInterval)
        {
            ResolvePlayer();
            lastPlayerResolveTime = Time.time;
        }

        bool chasing = CanChasePlayer();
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
                rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
                return;
            }

            targetPosition = waypoints[currentWaypointIndex].position;
            speed = patrolSpeed;

            if (Vector2.Distance(transform.position, targetPosition) <= waypointReachedDistance)
            {
                currentWaypointIndex = (currentWaypointIndex + 1) % waypoints.Length;
                if (waypoints[currentWaypointIndex] == null)
                {
                    rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
                    return;
                }
                targetPosition = waypoints[currentWaypointIndex].position;
            }
        }

        Vector2 direction = ((Vector2)targetPosition - (Vector2)transform.position).normalized;
        if (!chasing)
            direction.y = 0f;

        rb.linearVelocity = new Vector2(direction.x * speed, rb.linearVelocity.y);
        UpdateFacing(rb.linearVelocity.x);
    }

    private bool CanChasePlayer()
    {
        if (player == null) return false;
        return Vector2.Distance(transform.position, player.position) <= detectionRadius;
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
