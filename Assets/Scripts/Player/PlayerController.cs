using System.Collections;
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
    private Collider2D col2D;

    [Header("Configuración de Movimiento")]
    [Tooltip("Velocidad base de caminata del androide.")]
    [SerializeField] private float moveSpeed = 4f;

    [Tooltip("Velocidad base sin multiplicadores de estado.")]
    [SerializeField] private float baseMoveSpeed = 4f;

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

    [Header("Arma / Disparo")]
    [SerializeField] private bool hasWeapon = false;
    [SerializeField] private string equippedWeaponName = "";
    [SerializeField] private bool weaponIsBurst = false;
    [SerializeField, Min(1)] private int burstCount = 3;
    [SerializeField, Min(0.01f)] private float burstInterval = 0.08f;
    [SerializeField] private Transform firePoint;
    [SerializeField] private float shootCooldown = 0.15f;
    [SerializeField] private float bulletDamage = 20f;
    [SerializeField] private GameObject bulletPrefab;
    [SerializeField] private Transform weaponHolder;
    [SerializeField] private SpriteRenderer weaponSpriteRenderer;
    [SerializeField] private Sprite defaultWeaponSprite;
    private Sprite equippedWeaponSprite;
    [SerializeField] private float weaponRecoilDistance = 0.08f;
    [SerializeField] private float weaponRecoilDuration = 0.06f;
    private float lastShootTime;
    private float lastShotInputTime = -999f;
    private Coroutine recoilRoutine;
    private Coroutine burstRoutine;
    private Vector3 weaponHolderBaseLocalPos;
    private GameObject runtimeBulletPrefab;
    private Sprite runtimeBulletSprite;

    // Estado interno
    private float lastMeleeTime; // Para controlar cooldown
    private Vector2 moveInput;
    private bool isGrounded;
    private bool wasGrounded;
    private int jumpsUsed; // Número de saltos realizados (salto desde suelo + doble salto)
    private float coyoteTimeCounter;
    private float jumpBufferCounter;
    [SerializeField] private float coyoteTime = 0.1f;
    [SerializeField] private float jumpBufferTime = 0.1f;
    [SerializeField] private int maxJumps = 2;

    // Referencias a sistemas externos (asignados por GameManager o Inspector)
    private HealthSystem healthSystem;
    private SpriteRenderer spriteRenderer;
    // ObjectPool<T> requiere un tipo T : Component. No existe "Projectile" en el proyecto;
    // se habilitará cuando se defina el componente concreto del proyectil.
    // private ObjectPool<Projectile> projectilePool;

    // Propiedades públicas (usadas por Input Actions o UI)
    public float MoveSpeed => moveSpeed;
    public bool IsGrounded => isGrounded;
    public bool CanMove { get; set; } = true; // Para bloquear movimiento en cortes, menus, etc.
    public bool HasWeapon => hasWeapon;
    public string EquippedWeaponName => equippedWeaponName;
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
        spriteRenderer = GetComponent<SpriteRenderer>();
        col2D = GetComponent<Collider2D>();
        if (col2D == null)
            col2D = GetComponentInChildren<Collider2D>();
        baseMoveSpeed = moveSpeed;
        if ((int)groundLayer == 0)
            groundLayer = LayerMask.GetMask("Ground");
        EnsureWeaponVisual();
        UpdateWeaponVisual();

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

        // Resolver HealthSystem propio (este objeto, hijo o padre).
        healthSystem = GetComponent<HealthSystem>();
        if (healthSystem == null)
            healthSystem = GetComponentInChildren<HealthSystem>();
        if (healthSystem == null)
            healthSystem = GetComponentInParent<HealthSystem>();

        if (healthSystem == null)
        {
            Debug.LogError("[PlayerController] No se encontró HealthSystem en este GameObject.");
        }
    }

    private void Start()
    {
        var gm = GameManager.Instance != null ? GameManager.Instance : FindAnyObjectByType<GameManager>();
        if (gm != null && gm.HasWeapon && !hasWeapon)
        {
            EquipWeapon(gm.CurrentWeaponName, gm.CurrentWeaponIsBurst, gm.CurrentWeaponBurstCount, gm.CurrentWeaponBurstInterval, gm.CurrentWeaponSprite);
            var ui = FindAnyObjectByType<UIManager>();
            ui?.UpdateWeaponUI(gm.CurrentWeaponName);
            Debug.Log($"[WeaponPersist] PlayerController.Start reapplied '{gm.CurrentWeaponName}' burst={gm.CurrentWeaponIsBurst}");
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
        if (burstRoutine != null)
        {
            StopCoroutine(burstRoutine);
            burstRoutine = null;
        }

        if (inputActions != null)
        {
            InputActionMap playerMap = inputActions.FindActionMap("Player");
            if (playerMap != null && playerMap.enabled)
                playerMap.Disable();
        }
    }

    private void Update()
    {
        if (rb == null) return;

        // Verificar si está en suelo, ignorando los colliders del propio Player
        isGrounded = CheckGrounded();

        // Coyote time / jump buffer / landing
        if (isGrounded && rb.linearVelocity.y <= 0.01f)
        {
            coyoteTimeCounter = coyoteTime;
            jumpsUsed = 0;
        }
        else
        {
            coyoteTimeCounter -= Time.deltaTime;
        }

        if (jumpPressed)
        {
            jumpBufferCounter = jumpBufferTime;
            jumpPressed = false;
        }
        else
        {
            jumpBufferCounter -= Time.deltaTime;
        }

        if (!wasGrounded && isGrounded)
            SpawnLandingDust();
        wasGrounded = isGrounded;

        // Actualizar animador con parámetros básicos
        if (animator != null && animator.runtimeAnimatorController != null)
        {
            animator.SetBool("IsGrounded", isGrounded);
            animator.SetFloat("MoveX", moveInput.x);
            animator.SetFloat("MoveY", moveInput.y);
        }
    }

    private bool CheckGrounded()
    {
        if (groundCheckPoint != null)
        {
            Collider2D[] overlaps = Physics2D.OverlapCircleAll(groundCheckPoint.position, groundCheckRadius, groundLayer);
            foreach (Collider2D hit in overlaps)
            {
                if (hit == null) continue;
                if (hit.transform.root == transform.root) continue;
                if (rb != null && hit.attachedRigidbody == rb) continue;
                return true;
            }
            return false;
        }

        // Fallback: raycast hacia abajo, ignorando los hits del propio Player
        float extentsY = col2D != null ? col2D.bounds.extents.y : 0.5f;
        RaycastHit2D[] hits = Physics2D.RaycastAll(transform.position, Vector2.down, 0.1f + extentsY, groundLayer);
        foreach (RaycastHit2D hit in hits)
        {
            if (hit.collider == null) continue;
            if (hit.collider.transform.root == transform.root) continue;
            if (rb != null && hit.collider.attachedRigidbody == rb) continue;
            return true;
        }
        return false;
    }

    private void FixedUpdate()
    {
        if (!CanMove || rb == null) return;

        // Aplicar movimiento horizontal (velocidad en unidades/segundo)
        rb.linearVelocity = new Vector2(moveInput.x * moveSpeed, rb.linearVelocity.y);
        if (spriteRenderer != null && Mathf.Abs(moveInput.x) > 0.01f)
            spriteRenderer.flipX = moveInput.x < 0;
        UpdateWeaponFacing();

        // Salto con coyote time + jump buffer
        if (jumpBufferCounter > 0f && jumpsUsed < maxJumps && (coyoteTimeCounter > 0f || jumpsUsed > 0))
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
            jumpsUsed++;
            jumpBufferCounter = 0f;
            coyoteTimeCounter = 0f;
            AudioManager.Instance?.PlayJump();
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
        if (!CanMove) return;
        if (!context.started && !context.performed) return;
        if (Time.unscaledTime - lastShotInputTime < 0.03f) return;
        lastShotInputTime = Time.unscaledTime;
        if (hasWeapon)
        {
            if (Time.time >= lastShootTime + Mathf.Min(shootCooldown, 0.2f))
            {
                bool aimingUp = moveInput.y > 0.5f ||
                    (Keyboard.current != null && Keyboard.current.wKey.isPressed);
                Vector2 shotDirection = aimingUp
                    ? Vector2.up
                    : spriteRenderer != null && spriteRenderer.flipX ? Vector2.left : Vector2.right;
                if (weaponIsBurst)
                {
                    if (burstRoutine != null) StopCoroutine(burstRoutine);
                    burstRoutine = StartCoroutine(BurstFireRoutine(shotDirection));
                    lastShootTime = Time.time;
                }
                else
                {
                    PerformShoot(shotDirection);
                    lastShootTime = Time.time;
                }
            }
            return;
        }

        if (Time.time >= lastMeleeTime + meleeCooldown)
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
            if (enemyHealth != null)
            {
                // Aplicar daño
                enemyHealth.TakeDamage(meleeDamage);
                AudioManager.Instance?.PlayHit();
                Debug.Log($"[PlayerController] Enemigo golpeado. Daño: {meleeDamage}. HP restante: {enemyHealth.GetHealthPercentage}");
            }

            // Efecto visual: partículas, spark, etc.
            // Aquí llamarías a ObjectPool para spawn particulitas de impacto
        }

        // Notificar al Animator para la animación de ataque
        if (animator != null && animator.runtimeAnimatorController != null)
            animator.SetTrigger("PerformMelee");
    }

    public void EquipWeapon(string weaponName, bool isBurst = false, int burstCount = 3, float burstInterval = 0.08f, Sprite weaponSprite = null)
    {
        if (burstRoutine != null)
        {
            StopCoroutine(burstRoutine);
            burstRoutine = null;
        }

        hasWeapon = true;
        equippedWeaponName = weaponName;
        weaponIsBurst = isBurst;
        this.burstCount = Mathf.Max(1, burstCount);
        this.burstInterval = Mathf.Max(0.01f, burstInterval);
        if (weaponSprite != null)
        {
            equippedWeaponSprite = weaponSprite;
            if (weaponSpriteRenderer != null)
                weaponSpriteRenderer.sprite = weaponSprite;
        }
        UpdateWeaponVisual();
        GameManager.Instance?.RegisterWeapon(weaponName, weaponIsBurst, this.burstCount, this.burstInterval, equippedWeaponSprite);
        Debug.Log($"[WeaponPersist] PlayerController.EquipWeapon: {weaponName} burst={weaponIsBurst} count={this.burstCount} interval={this.burstInterval} (GM={(GameManager.Instance!=null)})");
    }

    private void EnsureWeaponVisual()
    {
        if (defaultWeaponSprite == null)
            defaultWeaponSprite = Resources.Load<Sprite>("Weapons/gun_blue");

        if (weaponHolder == null)
        {
            var existing = transform.Find("WeaponHolder");
            if (existing != null) weaponHolder = existing;
            else
            {
                var go = new GameObject("WeaponHolder");
                go.transform.SetParent(transform);
                go.transform.localPosition = new Vector3(0.35f, -0.15f, 0f);
                go.transform.localScale = Vector3.one * 0.1f;
                weaponHolder = go.transform;
            }
        }

        if (weaponHolder != null)
        {
            weaponHolderBaseLocalPos = weaponHolder.localPosition;
            Vector3 ws = weaponHolder.localScale;
            float sign = ws.x < 0f ? -1f : 1f;
            weaponHolder.localScale = new Vector3(0.1f * sign, 0.1f, 1f);
            if (weaponSpriteRenderer == null)
                weaponSpriteRenderer = weaponHolder.GetComponent<SpriteRenderer>();
            if (weaponSpriteRenderer == null)
                weaponSpriteRenderer = weaponHolder.gameObject.AddComponent<SpriteRenderer>();
            if (equippedWeaponSprite != null)
                weaponSpriteRenderer.sprite = equippedWeaponSprite;
            else if (defaultWeaponSprite != null && (weaponSpriteRenderer.sprite == null || hasWeapon))
                weaponSpriteRenderer.sprite = defaultWeaponSprite;
            weaponSpriteRenderer.sortingOrder = 12;
        }
    }

    private void UpdateWeaponVisual()
    {
        if (weaponHolder != null)
            weaponHolder.gameObject.SetActive(hasWeapon);
        if (weaponSpriteRenderer != null)
        {
            weaponSpriteRenderer.enabled = hasWeapon;
            if (hasWeapon)
                weaponSpriteRenderer.sprite = equippedWeaponSprite != null ? equippedWeaponSprite : defaultWeaponSprite;
        }
        UpdateWeaponFacing();
    }

    private void UpdateWeaponFacing()
    {
        if (weaponHolder == null) return;
        bool facingLeft = spriteRenderer != null && spriteRenderer.flipX;
        Vector3 lp = weaponHolderBaseLocalPos;
        lp.x = facingLeft ? -Mathf.Abs(weaponHolderBaseLocalPos.x) : Mathf.Abs(weaponHolderBaseLocalPos.x);
        weaponHolder.localPosition = lp;
        Vector3 ls = weaponHolder.localScale;
        ls.x = facingLeft ? -0.1f : 0.1f;
        ls.y = 0.1f;
        weaponHolder.localScale = ls;
    }

    private IEnumerator WeaponRecoilRoutine()
    {
        if (weaponHolder == null) yield break;
        bool facingLeft = spriteRenderer != null && spriteRenderer.flipX;
        float dir = facingLeft ? 1f : -1f;
        Vector3 basePos = weaponHolder.localPosition;
        Vector3 recoilPos = basePos + new Vector3(dir * weaponRecoilDistance, 0f, 0f);
        float t = 0f;
        while (t < weaponRecoilDuration)
        {
            t += Time.deltaTime;
            weaponHolder.localPosition = Vector3.Lerp(basePos, recoilPos, t / weaponRecoilDuration);
            yield return null;
        }
        t = 0f;
        while (t < weaponRecoilDuration)
        {
            t += Time.deltaTime;
            weaponHolder.localPosition = Vector3.Lerp(recoilPos, basePos, t / weaponRecoilDuration);
            yield return null;
        }
        weaponHolder.localPosition = basePos;
    }

    public void PerformShoot()
    {
        Vector2 dir = spriteRenderer != null && spriteRenderer.flipX ? Vector2.left : Vector2.right;
        PerformShoot(dir);
    }

    private void PerformShoot(Vector2 dir)
    {
        dir = dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector2.right;
        Vector3 spawnPos = dir == Vector2.up
            ? transform.position + Vector3.up * 0.8f
            : firePoint != null ? firePoint.position : transform.position + (Vector3)(dir * 0.8f);
        GameObject prefab = GetBulletPrefab();
        if (prefab == null)
        {
            Debug.LogWarning("[PlayerController] No bullet prefab available.", this);
            return;
        }

        GameObject bulletGO = Instantiate(prefab, spawnPos, Quaternion.identity);
        if (bulletGO == null) return;
        bulletGO.transform.SetParent(null, true);
        bulletGO.SetActive(true);

        var b = bulletGO.GetComponent<Bullet>();
        if (b == null) b = bulletGO.AddComponent<Bullet>();
        if (b == null)
        {
            Destroy(bulletGO);
            return;
        }

        b.Init(dir, gameObject, bulletDamage);
        AudioManager.Instance?.PlayShoot();
        if (recoilRoutine != null) StopCoroutine(recoilRoutine);
        recoilRoutine = StartCoroutine(WeaponRecoilRoutine());
        if (animator != null && animator.runtimeAnimatorController != null)
            animator.SetTrigger("Shoot");
    }

    private IEnumerator BurstFireRoutine(Vector2 direction)
    {
        int shots = Mathf.Max(1, burstCount);
        for (int i = 0; i < shots; i++)
        {
            if (this == null || !hasWeapon) break;

            PerformShoot(direction);

            if (i < shots - 1)
                yield return new WaitForSeconds(burstInterval);
        }

        burstRoutine = null;
    }

    private GameObject GetBulletPrefab()
    {
        if (bulletPrefab != null) return bulletPrefab;
        if (runtimeBulletPrefab != null) return runtimeBulletPrefab;

        runtimeBulletPrefab = new GameObject("Bullet_RuntimePrefab");
        runtimeBulletPrefab.transform.SetParent(transform, false);
        runtimeBulletPrefab.transform.localScale = Vector3.one * 0.2f;
        runtimeBulletPrefab.SetActive(false);

        var sr = runtimeBulletPrefab.AddComponent<SpriteRenderer>();
        sr.color = Color.yellow;
        sr.sortingOrder = 20;
        var tex = Texture2D.whiteTexture;
        if (tex != null)
        {
            runtimeBulletSprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), tex.width);
            sr.sprite = runtimeBulletSprite;
        }

        var bulletCollider = runtimeBulletPrefab.AddComponent<CircleCollider2D>();
        bulletCollider.isTrigger = true;
        bulletCollider.radius = 0.5f;
        runtimeBulletPrefab.AddComponent<Bullet>();
        return runtimeBulletPrefab;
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
        if (rb == null) return;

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

        if (rb == null) return;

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

        if (animator == null) animator = GetComponent<Animator>();
        if (animator != null)
        {
            animator.ResetTrigger("Die");
            animator.ResetTrigger("PerformMelee");
            animator.ResetTrigger("Shoot");
            animator.Rebind();
            animator.Update(0f);
            animator.Play("Idle", 0, 0f);
        }
    }

    /// <summary>
    /// Llamar este método desde HealthSystem cuando el estado crítico cambie la velocidad.
    /// Ajusta el moveSpeed global según el multiplicador del HealthSystem.
    /// </summary>
    /// <param "multiplier">Multiplicador de velocidad (1.0 normal, 0.7 crítico).</param>
    public void SetMoveSpeedMultiplier(float multiplier)
    {
        moveSpeed = multiplier * baseMoveSpeed; // El speed base lo recuperamos cuando sale del crítico
        // Nota: esto es sencillo; en una versión completa podrías tener un speedBase separado.
        // Por ahora, el GameManager será el que llame a esto al transitar estados.
        Debug.Log($"[PlayerController] Velocidad ajustada a x{multiplier} (moveSpeed actual: {moveSpeed})");
    }

    private void SpawnLandingDust()
    {
        // Feedback simple de aterrizaje
        var dust = new GameObject("DustFX");
        dust.transform.position = transform.position + Vector3.down * 0.6f;
        var sr = dust.AddComponent<SpriteRenderer>();
        sr.color = new Color(1f, 1f, 1f, 0.6f);
        sr.sortingOrder = 9;
        Destroy(dust, 0.2f);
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
        {
            attackAction.started -= OnMeleePerformed;
            attackAction.performed -= OnMeleePerformed;
        }
        if (runtimeBulletSprite != null)
            Destroy(runtimeBulletSprite);
    }
}