using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// PlayerController maneja la entrada del usuario, movimiento 2D,
/// saltos y ataque cuerpo a cuerpo. Sigue el Single Responsibility Principle:
/// la lógica de estado (salud, debuffs) está en HealthSystem; este script
/// solo recibe input y aplica fuerzas/velocidad.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Animator))]
public class PlayerController : MonoBehaviour
{
    [Header("Referencias")]
    private Rigidbody2D rb;
    private Animator animator;

    [Header("Configuración de Movimiento")]
    [Tooltip("Velocidad base de caminata del androide.")]
    [SerializeField] private float moveSpeed = 4f;

    [Tooltip("Fuerza del salto. Ajustado según gravedad de la escena.")]
    [SerializeField] private float jumpForce = 10f;

    [Tooltip("Capa del suelo, usada para la detección de salto.")]
    [SerializeField] private LayerMask groundLayer;

    [Header("Ground Check")]
    [Tooltip("Transformo desde donde se hace el raycast o collider check para suelo.")]
    [SerializeField] private Transform groundCheckPoint;

    [Tooltip("Radio del check de suelo en unidades.")]
    [SerializeField] private float groundCheckRadius = 0.2f;

    [Header("Configuración de Ataque")]
    [Tooltip("Daño que el ataque melée inflige al impacto.")]
    [SerializeField] private float meleeDamage = 20f;

    [Tooltip("Duración del ataque en segundos (tiempo en que el Hitbox está activo).")]
    [SerializeField] private float meleeCooldown = 0.5f;

    [Tooltip("Transformo donde se generará el Hitbox del ataque melée (delante del jugador).")]
    [SerializeField] private Transform meleeCheckTransform;

    [Tooltip("Radio del Hitbox melée.")]
    [SerializeField] private float meleeCheckRadius = 0.5f;

    [Tooltip("Capas que el ataque melée puede golpear.")]
    [SerializeField] private LayerMask enemyLayer = ~0;

    // Estado interno
    private float lastMeleeTime; // Para controlar cooldown
    private Vector2 moveInput;
    private bool isGrounded;
    private bool isJumping; // Flag para evitar doble salto no deseado

    // Referencias a sistemas externos (asignados por GameManager o Inspector)
    private HealthSystem healthSystem;
    // ObjectPool<T> requiere un tipo T : Component. No existe "Projectile" en el proyecto;
    // se habilitará cuando se defina el componente concreto del proyectil.
    // private ObjectPool<Projectile> projectilePool;

    // Propiedades públicas (usadas por Input Actions o UI)
    public float MoveSpeed => moveSpeed;
    public bool IsGrounded => isGrounded;
    public bool CanMove { get; set; } = true; // Para bloquear movimiento en cortes, menus, etc.
    // Expuesto para validación (ProjectValidator) sin romper el encapsulamiento.
    public InputActionAsset InputActions => inputActions;

    // Referencia al Input Action asset configurado en el proyecto.
    // Asigna este campo en el Inspector arrastrando el archivo
    // InputSystem_Actions.inputactions (se encuentra en Assets/Settings/).
    // Usamos el tipo nativo InputActionAsset para no depender de una clase
    // C# generada (Generate C# Class) que aún no existe en el proyecto.
    [SerializeField] private InputActionAsset inputActions;

    // Acciones cacheadas del mapa "Player" (Move, Jump, Attack).
    private InputAction moveAction;
    private InputAction jumpAction;
    private InputAction attackAction;

    // Flag de salto: el evento performed lo marca y FixedUpdate lo consume.
    private bool jumpPressed;

    private void Awake()
    {
        // Obtener componentes
        rb = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>();

        // El inputActions se asigna mediante el Inspector (arrastrar InputSystem_Actions.asset).
        // Ya no intentamos Resources.Load para evitar errores de ruta.
        if (inputActions == null)
        {
            Debug.LogWarning("[PlayerController] Input Actions no asignado en Inspector.");
            Debug.Log("   - Abre el proyecto en Unity.");
            Debug.Log("   - Selecciona el GameObject con PlayerController.");
            Debug.Log("   - En el Inspector, encuentra el campo 'Input Actions'.");
            Debug.Log("   - Arrastra el archivo: Assets/Settings/InputSystem_Actions.asset");
        }

        // Resolver las acciones del mapa "Player" del asset y suscribir eventos.
        if (inputActions != null)
        {
            moveAction = inputActions.FindAction("Player/Move");
            jumpAction = inputActions.FindAction("Player/Jump");
            // El asset usa "Attack" para el ataque melée (no existe "Melee").
            attackAction = inputActions.FindAction("Player/Attack");

            if (moveAction != null)
            {
                moveAction.performed += OnMovePerformed;
                moveAction.canceled += OnMoveCanceled;
            }
            if (jumpAction != null)
                jumpAction.performed += OnJumpPerformed;
            if (attackAction != null)
                attackAction.performed += OnMeleePerformed;
        }
        else
        {
            Debug.LogWarning("[PlayerController] No se pudieron resolver las acciones: el Input Action Asset está sin asignar.");
        }

        // Buscar HealthSystem en la escena
        healthSystem = FindObjectOfType<HealthSystem>();
        if (healthSystem == null)
        {
            Debug.LogError("[PlayerController] No se encontró HealthSystem en la escena.");
        }
    }

    private void OnEnable()
    {
        // Asegurar que el rigidbody no duerma permanentemente
        if (rb != null)
            rb.WakeUp();

        // El asset no se habilita automáticamente al usar FindAction manual.
        if (inputActions != null)
        {
            InputActionMap playerMap = inputActions.FindActionMap("Player");
            if (playerMap != null && !playerMap.enabled)
                playerMap.Enable();
        }
    }

    private void OnDisable()
    {
        if (inputActions != null)
        {
            InputActionMap playerMap = inputActions.FindActionMap("Player");
            if (playerMap != null && playerMap.enabled)
                playerMap.Disable();
        }
    }

    private void Update()
    {
        // Verificar si está en suelo (usando el Transform y Radio configurados)
        if (groundCheckPoint != null)
        {
            isGrounded = Physics2D.OverlapCircle(groundCheckPoint.position, groundCheckRadius, groundLayer);
        }
        else
        {
            // Fallback: simple raycast hacia abajo
            isGrounded = Physics2D.Raycast(transform.position, Vector2.down, 0.1f + GetComponent<Collider2D>().bounds.extents.y, groundLayer);
        }

        // Resetear flag de salto cuando volvemos a tocar el suelo.
        if (isGrounded && rb.linearVelocity.y <= 0.01f)
            isJumping = false;

        // Actualizar animador con parámetros básicos
        if (animator != null)
        {
            animator.SetBool("IsGrounded", isGrounded);
            animator.SetFloat("MoveX", moveInput.x);
            animator.SetFloat("MoveY", moveInput.y);
        }
    }

    private void FixedUpdate()
    {
        if (!CanMove) return;

        // Aplicar movimiento horizontal (velocidad en unidades/segundo)
        rb.linearVelocity = new Vector2(moveInput.x * moveSpeed, rb.linearVelocity.y);

        // Verificar si saltar (solo si está en suelo). Usamos el flag marcado
        // por OnJumpPerformed en lugar de WasPressedThisFrame (que no es válido aquí).
        if (isGrounded && jumpPressed && !isJumping)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
            isJumping = true;
            jumpPressed = false;
        }
        // Si no está en suelo, descartamos el flag para evitar saltos "guardados".
        else if (!isGrounded)
        {
            jumpPressed = false;
        }
    }

    // --- Callbacks de Input Actions ---

    private void OnMovePerformed(InputAction.CallbackContext context)
    {
        moveInput = context.ReadValue<Vector2>();
    }

    private void OnMoveCanceled(InputAction.CallbackContext context)
    {
        moveInput = Vector2.zero;
    }

    private void OnJumpPerformed(InputAction.CallbackContext context)
    {
        // Solo registramos la intención; el salto real se aplica en FixedUpdate.
        if (context.performed)
            jumpPressed = true;
    }

    private void OnMeleePerformed(InputAction.CallbackContext context)
    {
        // Llamar al método de ataque melée
        if (CanMove && Time.time >= lastMeleeTime + meleeCooldown)
        {
            PerformMeleeAttack();
            lastMeleeTime = Time.time;
        }
    }

    // --- Lógica de ataque melée ---

    /// <summary>
    /// Ejecuta el ataque melée: activa un Hitbox por un breve período.
    /// </summary>
    public void PerformMeleeAttack()
    {
        if (meleeCheckTransform == null) return;

        // Detectar objetivos golpeables (enemigos/objetos con HealthSystem).
        Collider2D[] hitEnemies = Physics2D.OverlapCircleAll(meleeCheckTransform.position, meleeCheckRadius, enemyLayer);

        foreach (var hit in hitEnemies)
        {
            if (hit.gameObject == gameObject) continue;

            // Intentar obtener el HealthSystem del enemigo golpeado
            HealthSystem enemyHealth = hit.GetComponent<HealthSystem>();
            if (enemyHealth != null && enemyHealth != GetComponent<HealthSystem>())
            {
                // Aplicar daño
                enemyHealth.TakeDamage(meleeDamage);
                Debug.Log($"[PlayerController] Enemigo golpeado. Daño: {meleeDamage}. HP restante: {enemyHealth.GetHealthPercentage}");
            }

            // Efecto visual: partículas, spark, etc.
            // Aquí llamarías a ObjectPool para spawn particulitas de impacto
        }

        // Notificar al Animator para la animación de ataque
        animator?.SetTrigger("PerformMelee");
    }

    // Dibujar el radio del ataque en el Editor para visualización
    private void OnDrawGizmosSelected()
    {
        if (meleeCheckTransform == null) return;

        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(meleeCheckTransform.position, meleeCheckRadius);

        if (groundCheckPoint != null)
        {
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(groundCheckPoint.position, groundCheckRadius);
        }
    }

    // --- Métodos públicos para ser llamados desde otros scripts ---

    /// <summary>
    /// Solicitar al player moverse a una posición específica (usado por IA o triggers).
    /// </summary>
    /// <param "targetPosition">Posición objetivo en world space.</param>
    public void MoveTo(Vector2 targetPosition)
    {
        // Movimiento hacia un objetivo (puede ser usado por IA o auto-run segments)
        // Para este prototipo, solo apuntamos la velocidad directa
        rb.linearVelocity = (targetPosition - (Vector2)transform.position).normalized * moveSpeed;
    }

    /// <summary>
    /// Fuerza al jugador a dejar de moverse (usado en CriticalHardware, TerminalMenu, Cutscene).
    /// </summary>
    public void StopMovement()
    {
        CanMove = false;
        rb.linearVelocity = Vector2.zero;
    }

    /// <summary>
    /// Reanuda el movimiento del jugador (usado al salir de CriticalHardware o TerminalMenu).
    /// </summary>
    public void ResumeMovement()
    {
        CanMove = true;
    }

    /// <summary>
    /// Habilita o deshabilita el input/movimiento del jugador.
    /// Usado por GameManager al cambiar de estado.
    /// </summary>
    public void EnableInput(bool enabled)
    {
        CanMove = enabled;
        if (!enabled && rb != null)
            rb.linearVelocity = Vector2.zero;
    }

    /// <summary>
    /// Reposiciona al jugador en un checkpoint (carga de partida / respawn).
    /// </summary>
    public void RespawnAt(Vector2 position)
    {
        transform.position = position;
        if (rb != null)
            rb.linearVelocity = Vector2.zero;
        CanMove = true;
    }

    /// <summary>
    /// Llamar este método desde HealthSystem cuando el estado crítico cambie la velocidad.
    /// Ajusta el moveSpeed global según el multiplicador del HealthSystem.
    /// </summary>
    /// <param "multiplier">Multiplicador de velocidad (1.0 normal, 0.7 crítico).</param>
    public void SetMoveSpeedMultiplier(float multiplier)
    {
        moveSpeed = multiplier * 4f; // El speed base 4f lo recuperamos cuando sale del crítico
        // Nota: esto es sencillo; en una versión completa podrías tener un speedBase separado.
        // Por ahora, el GameManager será el que llame a esto al transitar estados.
        Debug.Log($"[PlayerController] Velocidad ajustada a x{multiplier} (moveSpeed actual: {moveSpeed})");
    }

    // --- Cleanup ---

    private void OnDestroy()
    {
        // Desuscribir Input Actions para evitar fugas de memoria
        if (moveAction != null)
        {
            moveAction.performed -= OnMovePerformed;
            moveAction.canceled -= OnMoveCanceled;
        }
        if (jumpAction != null)
            jumpAction.performed -= OnJumpPerformed;
        if (attackAction != null)
            attackAction.performed -= OnMeleePerformed;
    }
}