using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

[RequireComponent(typeof(HealthSystem), typeof(Animator))]
public sealed class BossGolemController : MonoBehaviour
{
    public enum BossState
    {
        Dormant,
        Appear,
        Idle,
        Telegraph,
        Attack,
        Recover,
        Dead
    }

    private enum AttackPattern
    {
        Melee,
        Laser,
        GroundSweep
    }

    [Header("References")]
    [SerializeField] private Animator animator;
    [SerializeField] private HealthSystem healthSystem;
    [SerializeField] private Transform playerTarget;
    [Tooltip("Puerta de salida iluminada que se abre al derrotar al jefe.")]
    [SerializeField] private BossGate exitGate;

    [Header("State timing")]
    [SerializeField, Min(0f)] private float appearFallbackDuration = 1.5f;
    [SerializeField, Min(0f)] private float idleDuration = 1.4f;
    [SerializeField, Min(0f)] private float telegraphDuration = 0.7f;
    [SerializeField, Min(0f)] private float recoverDuration = 1.0f;

    [Header("Combat")]
    [SerializeField, Min(0f)] private float meleeRange = 5.5f;
    [SerializeField, Min(0f)] private float meleeReachBeyondBody = 3.7f;
    [SerializeField, Min(0f)] private float meleeDamage = 25f;
    [SerializeField, Min(0f)] private float meleeHitTime = 0.22f;
    [SerializeField, Min(0f)] private float meleeAttackDuration = 0.6f;
    [SerializeField, Min(0f)] private float laserDamage = 18f;
    [SerializeField, Min(0f)] private float laserCastDuration = 0.7f;
    [SerializeField, Min(0f)] private float laserHitDelay = 0.15f;
    [SerializeField, Min(0f)] private float laserBeamDuration = 0.9f;
    [SerializeField, Min(1f)] private float laserRange = 25f;
    [SerializeField, Min(0.1f)] private float laserThickness = 0.75f;
    [Header("Barrido de brazo (saltable)")]
    [SerializeField, Min(0f)] private float sweepDamage = 24f;
    [SerializeField, Min(0.5f)] private float sweepRange = 14f;
    [SerializeField, Min(0.1f)] private float sweepDuration = 0.55f;
    [Tooltip("Altura máxima sobre el suelo a la que golpea el barrido; saltar por encima lo esquiva.")]
    [SerializeField, Min(0.2f)] private float sweepHeight = 1.4f;
    [SerializeField, Range(0.1f, 0.9f)] private float phaseTwoHealthThreshold = 0.6f;
    [SerializeField, Range(0.4f, 1f)] private float phaseTwoTimingMultiplier = 0.72f;

    [Header("Escalado")]
    [SerializeField] private float maxAggressionTime = 150f;
    [SerializeField, Range(0.5f, 1f)] private float maxTimeAggressionMultiplier = 0.7f;

    [Header("Colapso/Victoria")]
    [SerializeField, Min(0f)] private float collapseDelay = 0.8f;
    [SerializeField, Min(0f)] private float fallWaitTimeout = 4f;
    [SerializeField] private float fallYThreshold = -12f;

    [SerializeField, Min(0f)] private float victoryDelayAfterDeath = 1.35f;
    [SerializeField] private string nextSceneOnDefeat = "05_NuevaZona";
    [SerializeField, Min(0f)] private float attackShakeDuration = 0.18f;
    [SerializeField, Min(0f)] private float attackShakeIntensity = 0.12f;
    [SerializeField, Min(0f)] private float phaseShakeDuration = 0.3f;
    [SerializeField, Min(0f)] private float phaseShakeIntensity = 0.24f;
    [SerializeField, Min(0f)] private float victoryShakeDuration = 0.6f;
    [SerializeField, Min(0f)] private float victoryShakeIntensity = 0.3f;

    [Header("Movement")]
    [SerializeField] private bool followPlayer = true;
    [SerializeField, Min(0f)] private float moveSpeed = 4f;
    [SerializeField] private float minFollowX = -3f;
    [SerializeField] private float maxFollowX = 27f;

    [Header("Rewards")]
    [SerializeField, Min(0)] private int scoreReward = 1000;

    [Header("FX Explosion")]
    [SerializeField] private Sprite[] explosionFrames;
    [SerializeField, Min(0.01f)] private float explosionFps = 18f;

    public event Action<float> OnBossHealthChanged;
    public event Action OnBossDefeated;

    public BossState CurrentState { get; private set; } = BossState.Dormant;
    public Transform PlayerTarget => playerTarget;

    private Collider2D[] bossColliders;
    private SpriteRenderer spriteRenderer;
    private CameraFollow cameraFollow;
    private UIManager uiManager;
    private HealthSystem playerHealth;
    private PlayerController playerController;
    private Collider2D playerCollider;
    private LineRenderer attackTelegraph;
    private Material runtimeTelegraphMaterial;
    private Material runtimeImpactMaterial;
    private ParticleSystem phaseTwoEmbers;
    private AttackPattern currentAttack;
    private Vector2 lockedTargetPosition;
    private float attackDirection = 1f;
    private float stateTimer;
    private float fightTimer;
    private bool defeated;
    private bool attackApplied;
    private bool laserBeamStarted;
    private bool phaseTwo;
    private float lastHealthPercentage = 1f;
    private Coroutine damageFlashRoutine;
    private bool sweepNextRanged;
    private static readonly int AppearState = Animator.StringToHash("Appear");
    private static readonly int IdleState = Animator.StringToHash("Idle");
    private static readonly int TelegraphState = Animator.StringToHash("Glow");
    private static readonly int DeathState = Animator.StringToHash("Death");
    private static readonly int MeleeState = Animator.StringToHash("Melee");
    private static readonly int LaserCastState = Animator.StringToHash("LaserCast");
    private static readonly int LaserBeamState = Animator.StringToHash("LaserBeam");
    private static readonly int ArmGlowState = Animator.StringToHash("ArmGlow");

    private void Awake()
    {
        if (AudioManager.Instance == null)
        {
            var audioManagerObject = new GameObject("AudioManager_ArenaFallback");
            audioManagerObject.AddComponent<AudioManager>();
        }

        if (animator == null)
            animator = GetComponent<Animator>();

        if (healthSystem == null)
            healthSystem = GetComponent<HealthSystem>();

        spriteRenderer = GetComponent<SpriteRenderer>();
        cameraFollow = UnityEngine.Object.FindAnyObjectByType<CameraFollow>();
        bossColliders = GetComponentsInChildren<Collider2D>(true);
        EnsureTelegraphLine();

        if (animator == null)
            Debug.LogError("[BossGolemController] Animator reference is missing.", this);

        if (healthSystem == null)
            Debug.LogError("[BossGolemController] HealthSystem reference is missing.", this);

        if (playerTarget == null)
        {
            GameObject player = GameObject.FindWithTag("Player");
            if (player != null)
                playerTarget = player.transform;
        }

        CachePlayerComponents();
        CacheUIManager();

        if (playerTarget == null)
            Debug.LogWarning("[BossGolemController] Player target is not assigned; attacks remain inactive.", this);
    }

    private void OnEnable()
    {
        if (healthSystem != null)
        {
            healthSystem.OnHealthChanged += HandleHealthChanged;
            healthSystem.OnDeath += HandleDeath;
            OnBossHealthChanged?.Invoke(healthSystem.GetHealthPercentage);
        }

        lastHealthPercentage = healthSystem != null ? healthSystem.GetHealthPercentage : 1f;
        SetTelegraphVisible(false);

        CacheUIManager();
        uiManager?.BindBoss(this);

        if (!defeated)
        {
            SetBossCollidersEnabled(false);
            BeginAppear();
        }
    }

    private void OnDisable()
    {
        if (healthSystem != null)
        {
            healthSystem.OnHealthChanged -= HandleHealthChanged;
            healthSystem.OnDeath -= HandleDeath;
        }

        SetTelegraphVisible(false);
    }

    private void OnDestroy()
    {
        if (runtimeTelegraphMaterial != null)
            Destroy(runtimeTelegraphMaterial);
        if (runtimeImpactMaterial != null)
            Destroy(runtimeImpactMaterial);
    }

    private void Update()
    {
        if (CurrentState == BossState.Dormant || CurrentState == BossState.Dead)
            return;

        if (phaseTwo && spriteRenderer != null)
        {
            float pulse = 0.82f + Mathf.PingPong(Time.time * 1.7f, 0.18f);
            spriteRenderer.color = new Color(1f, pulse, pulse * 0.9f, 1f);
        }

        stateTimer += Time.deltaTime;
        if (CurrentState != BossState.Appear)
            fightTimer += Time.deltaTime;

        FollowPlayer();

        switch (CurrentState)
        {
            case BossState.Appear:
                if (HasAnimationFinished(AppearState, appearFallbackDuration))
                {
                    SetBossCollidersEnabled(true);
                    EnterState(BossState.Idle, IdleState);
                }
                break;

            case BossState.Idle:
                if (stateTimer >= GetIdleDuration())
                    BeginTelegraph();
                break;

            case BossState.Telegraph:
                if (stateTimer >= GetTelegraphDuration())
                    BeginAttack();
                break;

            case BossState.Attack:
                UpdateAttack();
                break;

            case BossState.Recover:
                if (stateTimer >= recoverDuration)
                    EnterState(BossState.Idle, IdleState);
                break;
        }
    }

    private void FacePlayer()
    {
        if (playerTarget == null || spriteRenderer == null) return;
        float dir = playerTarget.position.x - transform.position.x;
        if (Mathf.Abs(dir) < 0.01f) return;
        spriteRenderer.flipX = dir < 0f;
    }

    private void FollowPlayer()
    {
        if (!followPlayer || playerTarget == null || CurrentState == BossState.Dormant || CurrentState == BossState.Appear || CurrentState == BossState.Telegraph || CurrentState == BossState.Attack || CurrentState == BossState.Dead) return;
        if (CurrentState != BossState.Idle && CurrentState != BossState.Recover) return;
        FacePlayer();
        float targetX = Mathf.Clamp(playerTarget.position.x, minFollowX, maxFollowX);
        Vector3 pos = transform.position;
        float dx = targetX - pos.x;
        if (Mathf.Abs(dx) < 1.6f) return;
        pos.x = Mathf.MoveTowards(pos.x, targetX, moveSpeed * (phaseTwo ? 1.15f : 1f) * Time.deltaTime);
        transform.position = pos;
    }

    private void BeginAppear()
    {
        fightTimer = 0f;
        AudioManager.Instance?.PlayBossMusic();
        AudioManager.Instance?.PlayBossRoar();
        uiManager?.ShowVoiceMessage("LA VOZ: Firma masiva detectada. Protocolo de contención activo.", 4.5f);
        cameraFollow?.Shake(0.45f, 0.18f);
        cameraFollow?.FocusOn(transform, 0.85f);
        EnterState(BossState.Appear, AppearState);
    }

    private void BeginTelegraph()
    {
        if (playerTarget == null)
        {
            EnterState(BossState.Idle, IdleState);
            return;
        }

        lockedTargetPosition = playerTarget.position;
        AudioManager.Instance?.PlayBossWarning();
        float distanceX = Mathf.Abs(lockedTargetPosition.x - transform.position.x);
        if (distanceX <= GetMeleeAttackRange())
        {
            currentAttack = AttackPattern.Melee;
        }
        else
        {
            // A distancia alterna láser y barrido de brazo (saltable).
            currentAttack = sweepNextRanged ? AttackPattern.GroundSweep : AttackPattern.Laser;
            sweepNextRanged = !sweepNextRanged;
        }
        attackDirection = Mathf.Sign(lockedTargetPosition.x - transform.position.x);
        if (Mathf.Approximately(attackDirection, 0f)) attackDirection = 1f;
        if (spriteRenderer != null) spriteRenderer.flipX = attackDirection < 0f;

        EnterState(BossState.Telegraph, TelegraphState);
        UpdateTelegraphLine(false);
        SetTelegraphVisible(true);
    }

    private void BeginAttack()
    {
        attackApplied = false;
        laserBeamStarted = false;
        stateTimer = 0f;
        CurrentState = BossState.Attack;

        if (currentAttack == AttackPattern.Melee)
        {
            attackTelegraph.startColor = new Color(1f, 0.85f, 0.2f, 1f);
            attackTelegraph.endColor = new Color(1f, 0.28f, 0.05f, 1f);
            if (animator != null) animator.Play(MeleeState, 0, 0f);
            AudioManager.Instance?.PlayHit();
        }
        else if (currentAttack == AttackPattern.GroundSweep)
        {
            if (animator != null) animator.Play(ArmGlowState, 0, 0f);
        }
        else if (animator != null)
        {
            animator.Play(LaserCastState, 0, 0f);
            AudioManager.Instance?.PlayBossWarning();
        }
    }

    private void UpdateAttack()
    {
        if (currentAttack == AttackPattern.Melee)
        {
            if (!attackApplied && stateTimer >= meleeHitTime)
            {
                ApplyMeleeAttack();
                attackApplied = true;
                SetTelegraphVisible(false);
            }

            if (stateTimer >= meleeAttackDuration)
                EnterState(BossState.Recover, IdleState);
            return;
        }

        if (currentAttack == AttackPattern.GroundSweep)
        {
            UpdateGroundSweep();
            return;
        }

        if (!laserBeamStarted && stateTimer >= laserCastDuration)
        {
            laserBeamStarted = true;
            if (animator != null) animator.Play(LaserBeamState, 0, 0f);
            AudioManager.Instance?.PlayBossLaser();
            SpawnLaserMuzzle(new Vector3(GetAttackOriginX(), lockedTargetPosition.y, transform.position.z - 0.1f), attackDirection);
            UpdateTelegraphLine(true);
            SetTelegraphVisible(true);
            cameraFollow?.Shake(0.12f, 0.08f);
        }

        if (laserBeamStarted && !attackApplied && stateTimer >= laserCastDuration + laserHitDelay)
        {
            ApplyLaserAttack();
            attackApplied = true;
        }

        if (stateTimer >= laserCastDuration + laserBeamDuration)
        {
            SetTelegraphVisible(false);
            EnterState(BossState.Recover, IdleState);
        }
    }

    private void ApplyMeleeAttack()
    {
        if (playerTarget == null) return;

        Vector2 playerPosition = playerTarget.position;
        float signedDistance = (playerPosition.x - transform.position.x) * attackDirection;
        float playerFeetY = playerCollider != null ? playerCollider.bounds.min.y : playerPosition.y - 0.85f;
        float bossFeetY = spriteRenderer != null ? spriteRenderer.bounds.min.y : transform.position.y - 1.75f;
        if (signedDistance <= 0.5f || signedDistance > GetMeleeAttackRange() || Mathf.Abs(playerFeetY - bossFeetY) > 2.6f)
            return;

        SpawnImpact(playerPosition, new Color(1f, 0.45f, 0.08f, 1f), 0.85f);
        AudioManager.Instance?.PlayHit();
        AudioManager.Instance?.PlayPlayerHurt();
        cameraFollow?.Shake(attackShakeDuration, attackShakeIntensity);
        float damageScale = (phaseTwo ? 1.2f : 1f) * Mathf.Lerp(1f, 1.15f, Mathf.Clamp01(fightTimer / Mathf.Max(0.01f, maxAggressionTime)));
        DamagePlayer(meleeDamage * damageScale);
        SpawnSpriteExplosion(playerTarget != null ? playerTarget.position : transform.position, 1.2f);
    }

    private void UpdateGroundSweep()
    {
        float duration = GetSweepDuration();
        float progress = Mathf.Clamp01(stateTimer / duration);
        float originX = GetAttackOriginX();
        float frontX = originX + attackDirection * sweepRange * progress;
        UpdateSweepProgressLine(originX, frontX);

        if (!attackApplied && playerTarget != null)
        {
            float playerX = playerTarget.position.x;
            bool withinSweep = attackDirection > 0f
                ? playerX >= originX - 0.25f && playerX <= frontX + 0.25f
                : playerX <= originX + 0.25f && playerX >= frontX - 0.25f;
            float playerFeetY = playerCollider != null ? playerCollider.bounds.min.y : playerTarget.position.y - 0.85f;
            bool jumpableMiss = playerFeetY > GetSweepFloorY() + sweepHeight;

            if (withinSweep && !jumpableMiss)
            {
                ApplyGroundSweepHit();
                attackApplied = true;
            }
        }

        if (stateTimer >= duration)
        {
            SetTelegraphVisible(false);
            EnterState(BossState.Recover, IdleState);
        }
    }

    private void ApplyGroundSweepHit()
    {
        if (playerTarget == null) return;

        SpawnImpact(playerTarget.position, new Color(1f, 0.55f, 0.1f, 1f), 1f);
        AudioManager.Instance?.PlayHit();
        AudioManager.Instance?.PlayPlayerHurt();
        cameraFollow?.Shake(attackShakeDuration, attackShakeIntensity);
        DamagePlayer(sweepDamage * (phaseTwo ? 1.2f : 1f));
    }

    private void UpdateSweepProgressLine(float originX, float frontX)
    {
        if (attackTelegraph == null) return;

        float laneY = GetSweepFloorY() + 0.3f;
        attackTelegraph.startWidth = 0.9f;
        attackTelegraph.endWidth = 0.9f;
        attackTelegraph.startColor = new Color(1f, 0.35f, 0.06f, 0.95f);
        attackTelegraph.endColor = new Color(1f, 0.8f, 0.2f, 0.95f);
        attackTelegraph.SetPosition(0, new Vector3(originX, laneY, transform.position.z - 0.1f));
        attackTelegraph.SetPosition(1, new Vector3(frontX, laneY + 0.4f, transform.position.z - 0.1f));
    }

    private float GetSweepDuration()
    {
        return sweepDuration * (phaseTwo ? phaseTwoTimingMultiplier : 1f);
    }

    private float GetSweepFloorY()
    {
        return spriteRenderer != null ? spriteRenderer.bounds.min.y : transform.position.y - 1.75f;
    }

    private void ApplyLaserAttack()
    {
        if (playerTarget == null) return;

        float originX = GetAttackOriginX();
        float endX = originX + attackDirection * laserRange;
        float playerX = playerTarget.position.x;
        bool withinBeamX = attackDirection > 0f
            ? playerX >= originX && playerX <= endX
            : playerX <= originX && playerX >= endX;
        bool withinBeamY = Mathf.Abs(playerTarget.position.y - lockedTargetPosition.y) <= laserThickness;

        if (withinBeamX && withinBeamY)
        {
            SpawnImpact(playerTarget.position, new Color(1f, 0.12f, 0.04f, 1f), 1.1f);
            AudioManager.Instance?.PlayHit();
            AudioManager.Instance?.PlayPlayerHurt();
            cameraFollow?.Shake(attackShakeDuration, attackShakeIntensity);
            float damageScale = (phaseTwo ? 1.2f : 1f) * Mathf.Lerp(1f, 1.15f, Mathf.Clamp01(fightTimer / Mathf.Max(0.01f, maxAggressionTime)));
            DamagePlayer(laserDamage * damageScale);
            SpawnSpriteExplosion(playerTarget != null ? playerTarget.position : transform.position, 1.4f);
        }
    }

    private void DamagePlayer(float damage)
    {
        if (playerTarget == null || !playerTarget.gameObject.CompareTag("Player")) return;

        if (playerHealth == null) CachePlayerComponents();
        if (playerHealth != null && !playerHealth.IsDead)
            playerHealth.TakeDamage(damage);
    }

    private void CachePlayerComponents()
    {
        if (playerTarget == null) return;
        playerHealth = playerTarget.GetComponent<HealthSystem>();
        if (playerHealth == null) playerHealth = playerTarget.GetComponentInChildren<HealthSystem>();
        if (playerHealth == null) playerHealth = playerTarget.GetComponentInParent<HealthSystem>();
        playerController = playerTarget.GetComponent<PlayerController>();
        if (playerController == null) playerController = playerTarget.GetComponentInChildren<PlayerController>();
        playerCollider = playerTarget.GetComponent<Collider2D>();
        if (playerCollider == null) playerCollider = playerTarget.GetComponentInChildren<Collider2D>();
    }

    private float GetBossHalfWidth()
    {
        return spriteRenderer != null ? spriteRenderer.bounds.extents.x : 0.5f;
    }

    private float GetAttackOriginX()
    {
        return transform.position.x + attackDirection * Mathf.Max(1.3f, GetBossHalfWidth() * 0.92f);
    }

    private float GetMeleeAttackRange()
    {
        return Mathf.Max(meleeRange, GetBossHalfWidth() + meleeReachBeyondBody);
    }

    private void CacheUIManager()
    {
        if (uiManager != null) return;
        uiManager = GameManager.Instance != null ? GameManager.Instance.uiManager : null;
        if (uiManager == null)
            uiManager = UnityEngine.Object.FindAnyObjectByType<UIManager>(FindObjectsInactive.Include);
    }

    private static void SpawnImpact(Vector3 position, Color color, float size)
    {
        var impact = new GameObject("BossImpactBurst");
        impact.transform.position = position;
        var particles = impact.AddComponent<ParticleSystem>();
        var main = particles.main;
        main.playOnAwake = false;
        particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        main.loop = false;
        main.duration = 0.18f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.12f, 0.28f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(2f, 5f);
        main.startSize = new ParticleSystem.MinMaxCurve(size * 0.08f, size * 0.2f);
        main.startColor = color;
        main.maxParticles = 24;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        var emission = particles.emission;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 16) });
        var shape = particles.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = size * 0.15f;
        var fade = particles.colorOverLifetime;
        fade.enabled = true;
        var gradient = new Gradient();
        gradient.SetKeys(
            new[] { new GradientColorKey(color, 0f), new GradientColorKey(new Color(1f, 0.8f, 0.4f), 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
        fade.color = gradient;
        var renderer = impact.GetComponent<ParticleSystemRenderer>();
        renderer.sortingOrder = 30;
        var shader = Shader.Find("Sprites/Default");
        if (shader != null)
        {
            var impactMaterial = new Material(shader);
            renderer.sharedMaterial = impactMaterial;
            UnityEngine.Object.Destroy(impactMaterial, 1.1f);
        }
        particles.Play();
        UnityEngine.Object.Destroy(impact, 1f);
    }

    private static void SpawnLaserMuzzle(Vector3 position, float direction)
    {
        var muzzle = new GameObject("BossLaserMuzzle");
        muzzle.transform.position = position;
        var particles = muzzle.AddComponent<ParticleSystem>();
        var main = particles.main;
        main.playOnAwake = false;
        particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        main.loop = false;
        main.duration = 0.08f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.05f, 0.12f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 4f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.12f);
        main.startColor = new Color(1f, 0.35f, 0.08f, 1f);
        main.maxParticles = 12;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        var emission = particles.emission;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 10) });
        var shape = particles.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 0.08f;
        float angle = direction >= 0f ? 0f : 180f;
        var velocity = particles.velocityOverLifetime;
        velocity.enabled = true;
        velocity.space = ParticleSystemSimulationSpace.World;
        velocity.x = Mathf.Cos(angle * Mathf.Deg2Rad) * 1.5f;
        velocity.y = 0f;
        var fade = particles.colorOverLifetime;
        fade.enabled = true;
        var gradient = new Gradient();
        gradient.SetKeys(
            new[] { new GradientColorKey(new Color(1f, 0.55f, 0.1f), 0f), new GradientColorKey(new Color(1f, 0.15f, 0.02f), 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
        fade.color = gradient;
        var renderer = muzzle.GetComponent<ParticleSystemRenderer>();
        renderer.sortingOrder = 30;
        var shader = Shader.Find("Sprites/Default");
        if (shader != null)
        {
            var muzzleMaterial = new Material(shader);
            renderer.sharedMaterial = muzzleMaterial;
            UnityEngine.Object.Destroy(muzzleMaterial, 0.6f);
        }
        particles.Play();
        UnityEngine.Object.Destroy(muzzle, 0.5f);
    }

    private void SpawnSpriteExplosion(Vector3 position, float scale = 1f)
    {
        if (explosionFrames == null || explosionFrames.Length == 0)
            return;

        var fx = new GameObject("BossExplosionFX");
        fx.transform.position = position;
        fx.transform.localScale = Vector3.one * scale;

        var sr = fx.AddComponent<SpriteRenderer>();
        sr.sortingOrder = 40;
        sr.sprite = explosionFrames[0];

        var animatorFx = fx.AddComponent<SimpleSpriteFx>();
        animatorFx.Init(explosionFrames, explosionFps);
    }

    private float GetTimeAggressionMultiplier()
    {
        return Mathf.Lerp(1f, maxTimeAggressionMultiplier, Mathf.Clamp01(fightTimer / Mathf.Max(0.01f, maxAggressionTime)));
    }

    private float GetIdleDuration()
    {
        return idleDuration * (phaseTwo ? phaseTwoTimingMultiplier : 1f) * GetTimeAggressionMultiplier();
    }

    private float GetTelegraphDuration()
    {
        return telegraphDuration * (phaseTwo ? phaseTwoTimingMultiplier : 1f) * GetTimeAggressionMultiplier();
    }

    private void EnsureTelegraphLine()
    {
        if (attackTelegraph != null) return;

        Transform existing = transform.Find("BossAttackTelegraph");
        GameObject lineObject = existing != null ? existing.gameObject : new GameObject("BossAttackTelegraph");
        lineObject.transform.SetParent(transform, false);
        float inverseScaleX = Mathf.Approximately(transform.lossyScale.x, 0f) ? 1f : 1f / transform.lossyScale.x;
        float inverseScaleY = Mathf.Approximately(transform.lossyScale.y, 0f) ? 1f : 1f / transform.lossyScale.y;
        lineObject.transform.localScale = new Vector3(inverseScaleX, inverseScaleY, 1f);
        attackTelegraph = lineObject.GetComponent<LineRenderer>();
        if (attackTelegraph == null) attackTelegraph = lineObject.AddComponent<LineRenderer>();

        attackTelegraph.useWorldSpace = true;
        attackTelegraph.positionCount = 2;
        attackTelegraph.numCapVertices = 4;
        attackTelegraph.sortingOrder = 25;
        attackTelegraph.startWidth = 0.75f;
        attackTelegraph.endWidth = 0.75f;

        Shader shader = Shader.Find("Sprites/Default");
        if (shader == null) shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
        if (shader == null) shader = Shader.Find("Unlit/Color");
        if (shader != null)
        {
            runtimeTelegraphMaterial = new Material(shader);
            attackTelegraph.material = runtimeTelegraphMaterial;
        }

        SetTelegraphVisible(false);
    }

    private void UpdateTelegraphLine(bool laserActive)
    {
        if (attackTelegraph == null) return;

        float originX = GetAttackOriginX();
        Vector3 start;
        Vector3 end;
        if (currentAttack == AttackPattern.Melee)
        {
            float floorY = lockedTargetPosition.y - 0.65f;
            start = new Vector3(originX, floorY, transform.position.z - 0.1f);
            end = new Vector3(transform.position.x + attackDirection * GetMeleeAttackRange(), floorY, transform.position.z - 0.1f);
            attackTelegraph.startWidth = 1.15f;
            attackTelegraph.endWidth = 1.15f;
            attackTelegraph.startColor = new Color(1f, 0.68f, 0.12f, 0.75f);
            attackTelegraph.endColor = new Color(1f, 0.18f, 0.08f, 0.9f);
        }
        else if (currentAttack == AttackPattern.GroundSweep)
        {
            float laneY = GetSweepFloorY() + 0.3f;
            start = new Vector3(originX, laneY, transform.position.z - 0.1f);
            end = new Vector3(originX + attackDirection * sweepRange, laneY, transform.position.z - 0.1f);
            attackTelegraph.startWidth = 0.55f;
            attackTelegraph.endWidth = 0.55f;
            attackTelegraph.startColor = new Color(1f, 0.62f, 0.1f, 0.8f);
            attackTelegraph.endColor = new Color(1f, 0.25f, 0.05f, 0.9f);
        }
        else
        {
            float beamY = lockedTargetPosition.y;
            start = new Vector3(originX, beamY, transform.position.z - 0.1f);
            end = new Vector3(originX + attackDirection * laserRange, beamY, transform.position.z - 0.1f);
            float width = laserActive ? laserThickness * 2f : Mathf.Max(0.2f, laserThickness * 1.6f);
            attackTelegraph.startWidth = width;
            attackTelegraph.endWidth = width;
            if (laserActive)
            {
                attackTelegraph.startColor = new Color(1f, 0.12f, 0.06f, 0.95f);
                attackTelegraph.endColor = attackTelegraph.startColor;
            }
            else
            {
                float pulse = 0.25f + Mathf.PingPong(Time.time * 3f, 0.2f);
                var warningColor = new Color(1f, 0.45f, 0.12f, pulse);
                attackTelegraph.startColor = warningColor;
                attackTelegraph.endColor = warningColor;
            }
        }

        attackTelegraph.SetPosition(0, start);
        attackTelegraph.SetPosition(1, end);
    }

    private void SetTelegraphVisible(bool visible)
    {
        if (attackTelegraph != null)
            attackTelegraph.enabled = visible;
    }

    private void SetBossCollidersEnabled(bool enabled)
    {
        if (bossColliders == null) return;
        foreach (Collider2D bossCollider in bossColliders)
        {
            if (bossCollider != null)
                bossCollider.enabled = enabled;
        }
    }

    private void EnterState(BossState newState, int animatorState)
    {
        CurrentState = newState;
        stateTimer = 0f;

        if (animator != null)
            animator.Play(animatorState, 0, 0f);
    }

    private bool HasAnimationFinished(int stateHash, float fallbackDuration)
    {
        if (animator == null || !animator.isActiveAndEnabled)
            return stateTimer >= fallbackDuration;

        AnimatorStateInfo stateInfo = animator.GetCurrentAnimatorStateInfo(0);
        if (stateInfo.shortNameHash == stateHash)
            return stateInfo.normalizedTime >= 1f;

        return stateTimer >= fallbackDuration;
    }

    private void HandleHealthChanged(float healthPercentage)
    {
        OnBossHealthChanged?.Invoke(healthPercentage);

        bool damaged = healthPercentage < lastHealthPercentage - 0.0001f;
        lastHealthPercentage = healthPercentage;
        if (damaged && !defeated && spriteRenderer != null)
        {
            if (damageFlashRoutine != null) StopCoroutine(damageFlashRoutine);
            damageFlashRoutine = StartCoroutine(DamageFlashRoutine());
        }

        if (!phaseTwo && healthPercentage > 0f && healthPercentage <= phaseTwoHealthThreshold)
        {
            phaseTwo = true;
            if (spriteRenderer != null) spriteRenderer.color = new Color(1f, 0.82f, 0.74f, 1f);
            CreatePhaseTwoEmbers();
            SpawnImpact(transform.position, new Color(1f, 0.35f, 0.08f, 1f), 1.8f);
            SpawnSpriteExplosion(transform.position + Vector3.up * 0.8f, 2.2f);
            cameraFollow?.SetAlarmPhaseTwo(true);
            AudioManager.Instance?.PlayBossRoar();
            cameraFollow?.Shake(phaseShakeDuration, phaseShakeIntensity);
            if (uiManager == null) CacheUIManager();
            uiManager?.DimScreenPulse(0.55f, 0.2f, 1.2f, 0.4f);
            uiManager?.ShowVoiceMessage("LA VOZ: Sobrecarga detectada. Prioriza evitar la línea de fuego.", 4f);
        }
    }

    private void CreatePhaseTwoEmbers()
    {
        if (phaseTwoEmbers != null) return;
        var emberObject = new GameObject("Golem_OverheatEmbers");
        emberObject.transform.SetParent(transform, false);
        float inverseBossScale = Mathf.Approximately(transform.lossyScale.x, 0f) ? 1f : 1f / transform.lossyScale.x;
        emberObject.transform.localScale = Vector3.one * inverseBossScale;
        emberObject.transform.localPosition = new Vector3(0f, 0.01f, -0.015f);
        phaseTwoEmbers = emberObject.AddComponent<ParticleSystem>();
        var main = phaseTwoEmbers.main;
        main.loop = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.65f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 8f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.5f, 1.4f);
        main.startColor = new Color(1f, 0.22f, 0.04f, 0.95f);
        main.maxParticles = 40;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        var emission = phaseTwoEmbers.emission;
        emission.rateOverTime = 18f;
        var shape = phaseTwoEmbers.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 1.1f;
        var renderer = emberObject.GetComponent<ParticleSystemRenderer>();
        renderer.sortingOrder = 8;
        Shader shader = Shader.Find("Sprites/Default");
        if (shader != null)
        {
            runtimeImpactMaterial = new Material(shader);
            renderer.sharedMaterial = runtimeImpactMaterial;
        }
        phaseTwoEmbers.Play();
    }

    private void HandleDeath()
    {
        if (defeated)
            return;

        defeated = true;
        if (GameManager.Instance != null)
            GameManager.Instance.RegisterBossDefeated();
        else
            Debug.LogError("[BossGolemController] GameManager is missing; boss completion will not persist.", this);
        CurrentState = BossState.Dead;
        stateTimer = 0f;

        if (bossColliders != null)
        {
            foreach (Collider2D bossCollider in bossColliders)
            {
                if (bossCollider != null)
                    bossCollider.enabled = false;
            }
        }

        if (animator != null)
        {
            animator.updateMode = AnimatorUpdateMode.UnscaledTime;
            animator.Play(DeathState, 0, 0f);
        }

        if (damageFlashRoutine != null)
        {
            StopCoroutine(damageFlashRoutine);
            damageFlashRoutine = null;
        }

        SetTelegraphVisible(false);

        exitGate?.Open();
        OnBossDefeated?.Invoke();
        AudioManager.Instance?.PlayBossRoar();
        AudioManager.Instance?.PlayEnemyDeath();
        SpawnImpact(transform.position, new Color(1f, 0.52f, 0.12f, 1f), 2.2f);
        SpawnImpact(transform.position + Vector3.up * 0.5f, new Color(1f, 0.6f, 0.1f, 1f), 1.4f);
        SpawnSpriteExplosion(transform.position, 4f);
        SpawnSpriteExplosion(transform.position + Vector3.up * 0.5f, 2.5f);
        cameraFollow?.Shake(victoryShakeDuration, victoryShakeIntensity);
        if (playerController == null) CachePlayerComponents();
        playerController?.EnableInput(false);

        StartCoroutine(FinishVictoryAfterDeath());
    }

    private System.Collections.IEnumerator FinishVictoryAfterDeath()
    {
        yield return new WaitForSecondsRealtime(victoryDelayAfterDeath);

        GameManager gameManager = GameManager.Instance;
        if (gameManager != null)
            gameManager.AddScore(scoreReward);

        CacheUIManager();
        uiManager?.ShowVoiceMessage("LA VOZ: Núcleo colapsando. No mires abajo.", 2.5f);
        AudioManager.Instance?.PlayVictory();
        cameraFollow?.Shake(0.8f, 0.25f);
        uiManager?.DimScreenPulse(0.35f, 0.2f, 0.8f, 0.2f);

        yield return new WaitForSecondsRealtime(collapseDelay);

        if (gameManager != null)
            gameManager.TransitionToState(GameState.Cutscene);

        CollapseArenaFloor();
        if (cameraFollow != null)
            cameraFollow.SetBounds(new Vector2(-999f, -999f), new Vector2(999f, 999f));
        if (playerController == null) CachePlayerComponents();
        playerController?.EnableInput(false);

        float t = 0f;
        while (t < fallWaitTimeout)
        {
            t += Time.unscaledDeltaTime;
            if (playerTarget != null && playerTarget.position.y < fallYThreshold)
                break;
            yield return null;
        }

        uiManager?.DimScreen(1f, 0.6f);
        yield return new WaitForSecondsRealtime(0.7f);

        if (GameManager.Instance == null)
        {
            Debug.LogError("[BossGolemController] GameManager is missing; cannot continue to next zone.", this);
            yield break;
        }

        if (!string.IsNullOrWhiteSpace(nextSceneOnDefeat))
        {
            GameManager.Instance.SetNextSpawnPoint(string.Empty);
            GameManager.Instance.LoadRoom(nextSceneOnDefeat);
            yield break;
        }

        GameManager.Instance.RequestVictory();
        uiManager?.DimScreen(0f, 0.6f);
    }

    public void RestoreDefeatedForRun()
    {
        defeated = true;
        CurrentState = BossState.Dead;
        Collider2D[] colliders = bossColliders != null ? bossColliders : GetComponentsInChildren<Collider2D>(true);
        foreach (Collider2D bossCollider in colliders)
        {
            if (bossCollider != null)
                bossCollider.enabled = false;
        }

        if (exitGate == null)
        {
            BossGate[] gates = FindObjectsByType<BossGate>(FindObjectsInactive.Include);
            foreach (BossGate gate in gates)
            {
                if (gate != null && gate.gameObject.scene == gameObject.scene &&
                    gate.gameObject.name == "BossExitGate")
                {
                    exitGate = gate;
                    break;
                }
            }
        }
        if (exitGate != null)
            exitGate.Open();
        else
            Debug.LogError("[BossGolemController] Boss was previously defeated, but its exit gate is missing.", this);

        gameObject.SetActive(false);
    }

    private void CollapseArenaFloor()
    {
        void CollapseRoot(GameObject root)
        {
            if (root == null) return;
            Collider2D[] cols = root.GetComponentsInChildren<Collider2D>(true);
            foreach (Collider2D col in cols)
            {
                if (col != null) col.enabled = false;
            }
            Renderer[] rends = root.GetComponentsInChildren<Renderer>(true);
            foreach (Renderer rend in rends)
            {
                if (rend != null) rend.enabled = false;
            }
        }

        string[] collapseNames = { "Ground", "MetroidvaniaLayout", "Platforms", "Arena", "Floor" };
        foreach (string name in collapseNames)
        {
            GameObject root = GameObject.Find(name);
            if (root != null) CollapseRoot(root);
        }

        Tilemap tilemap = UnityEngine.Object.FindAnyObjectByType<Tilemap>();
        if (tilemap != null)
        {
            tilemap.ClearAllTiles();
            TilemapRenderer tilemapRenderer = tilemap.GetComponent<TilemapRenderer>();
            if (tilemapRenderer != null)
                tilemapRenderer.enabled = false;
        }

        GameObject[] rootObjects = SceneManager.GetActiveScene().GetRootGameObjects();
        foreach (GameObject rootObject in rootObjects)
        {
            if (rootObject == null) continue;
            string n = rootObject.name;
            bool shouldCollapse = n.StartsWith("Platform_", StringComparison.Ordinal)
                || n.IndexOf("Platform", StringComparison.OrdinalIgnoreCase) >= 0
                || n.IndexOf("MetroidvaniaLayout", StringComparison.OrdinalIgnoreCase) >= 0
                || n.Equals("Ground", StringComparison.OrdinalIgnoreCase)
                || n.Equals("Floor", StringComparison.OrdinalIgnoreCase);
            if (!shouldCollapse) continue;
            CollapseRoot(rootObject);
        }
    }

    private System.Collections.IEnumerator DamageFlashRoutine()
    {
        if (spriteRenderer == null) yield break;
        Color baseColor = phaseTwo ? new Color(1f, 0.82f, 0.74f, 1f) : Color.white;
        spriteRenderer.color = Color.white;
        yield return new WaitForSecondsRealtime(0.06f);
        if (spriteRenderer != null)
            spriteRenderer.color = baseColor;
    }
}
