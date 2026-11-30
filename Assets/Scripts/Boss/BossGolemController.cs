using System;
using UnityEngine;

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
        Laser
    }

    [Header("References")]
    [SerializeField] private Animator animator;
    [SerializeField] private HealthSystem healthSystem;
    [SerializeField] private Transform playerTarget;

    [Header("State timing")]
    [SerializeField, Min(0f)] private float appearFallbackDuration = 1.5f;
    [SerializeField, Min(0f)] private float idleDuration = 2f;
    [SerializeField, Min(0f)] private float telegraphDuration = 0.8f;
    [SerializeField, Min(0f)] private float recoverDuration = 1.2f;

    [Header("Combat")]
    [SerializeField, Min(0f)] private float meleeRange = 5f;
    [SerializeField, Min(0f)] private float meleeReachBeyondBody = 3.7f;
    [SerializeField, Min(0f)] private float meleeDamage = 24f;
    [SerializeField, Min(0f)] private float meleeHitTime = 0.28f;
    [SerializeField, Min(0f)] private float meleeAttackDuration = 0.58f;
    [SerializeField, Min(0f)] private float laserDamage = 18f;
    [SerializeField, Min(0f)] private float laserCastDuration = 0.8f;
    [SerializeField, Min(0f)] private float laserHitDelay = 0.12f;
    [SerializeField, Min(0f)] private float laserBeamDuration = 0.9f;
    [SerializeField, Min(1f)] private float laserRange = 25f;
    [SerializeField, Min(0.1f)] private float laserThickness = 0.75f;
    [SerializeField, Range(0.1f, 0.9f)] private float phaseTwoHealthThreshold = 0.5f;
    [SerializeField, Range(0.4f, 1f)] private float phaseTwoTimingMultiplier = 0.75f;
    [SerializeField, Min(0f)] private float victoryDelayAfterDeath = 1.35f;
    [SerializeField, Min(0f)] private float attackShakeDuration = 0.18f;
    [SerializeField, Min(0f)] private float attackShakeIntensity = 0.12f;
    [SerializeField, Min(0f)] private float phaseShakeDuration = 0.3f;
    [SerializeField, Min(0f)] private float phaseShakeIntensity = 0.24f;
    [SerializeField, Min(0f)] private float victoryShakeDuration = 0.6f;
    [SerializeField, Min(0f)] private float victoryShakeIntensity = 0.3f;

    [Header("Rewards")]
    [SerializeField, Min(0)] private int scoreReward = 1000;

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
    private bool defeated;
    private bool attackApplied;
    private bool laserBeamStarted;
    private bool phaseTwo;
    private static readonly int AppearState = Animator.StringToHash("Appear");
    private static readonly int IdleState = Animator.StringToHash("Idle");
    private static readonly int TelegraphState = Animator.StringToHash("Glow");
    private static readonly int DeathState = Animator.StringToHash("Death");
    private static readonly int MeleeState = Animator.StringToHash("Melee");
    private static readonly int LaserCastState = Animator.StringToHash("LaserCast");
    private static readonly int LaserBeamState = Animator.StringToHash("LaserBeam");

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

        SetTelegraphVisible(false);

        CacheUIManager();
        uiManager?.BindBoss(this);

        if (!defeated)
            BeginAppear();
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

        switch (CurrentState)
        {
            case BossState.Appear:
                if (HasAnimationFinished(AppearState, appearFallbackDuration))
                    EnterState(BossState.Idle, IdleState);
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

    private void BeginAppear()
    {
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
        currentAttack = distanceX <= GetMeleeAttackRange() ? AttackPattern.Melee : AttackPattern.Laser;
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
        }
        else if (animator != null)
        {
            animator.Play(LaserCastState, 0, 0f);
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

        if (!laserBeamStarted && stateTimer >= laserCastDuration)
        {
            laserBeamStarted = true;
            if (animator != null) animator.Play(LaserBeamState, 0, 0f);
            AudioManager.Instance?.PlayShoot();
            UpdateTelegraphLine(true);
            SetTelegraphVisible(true);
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
        DamagePlayer(meleeDamage * (phaseTwo ? 1.2f : 1f));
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
            DamagePlayer(laserDamage * (phaseTwo ? 1.2f : 1f));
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

    private float GetIdleDuration()
    {
        return idleDuration * (phaseTwo ? phaseTwoTimingMultiplier : 1f);
    }

    private float GetTelegraphDuration()
    {
        return telegraphDuration * (phaseTwo ? phaseTwoTimingMultiplier : 1f);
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
        else
        {
            float beamY = lockedTargetPosition.y;
            start = new Vector3(originX, beamY, transform.position.z - 0.1f);
            end = new Vector3(originX + attackDirection * laserRange, beamY, transform.position.z - 0.1f);
            float width = laserActive ? 0.45f : 0.18f;
            attackTelegraph.startWidth = width;
            attackTelegraph.endWidth = width;
            attackTelegraph.startColor = laserActive ? new Color(1f, 0.08f, 0.05f, 1f) : new Color(1f, 0.45f, 0.12f, 0.85f);
            attackTelegraph.endColor = attackTelegraph.startColor;
        }

        attackTelegraph.SetPosition(0, start);
        attackTelegraph.SetPosition(1, end);
    }

    private void SetTelegraphVisible(bool visible)
    {
        if (attackTelegraph != null)
            attackTelegraph.enabled = visible;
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

        if (!phaseTwo && healthPercentage > 0f && healthPercentage <= phaseTwoHealthThreshold)
        {
            phaseTwo = true;
            if (spriteRenderer != null) spriteRenderer.color = new Color(1f, 0.82f, 0.74f, 1f);
            CreatePhaseTwoEmbers();
            cameraFollow?.SetAlarmPhaseTwo(true);
            AudioManager.Instance?.PlayBossRoar();
            cameraFollow?.Shake(phaseShakeDuration, phaseShakeIntensity);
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

        SetTelegraphVisible(false);

        OnBossDefeated?.Invoke();
        AudioManager.Instance?.PlayEnemyDeath();
        SpawnImpact(transform.position, new Color(1f, 0.52f, 0.12f, 1f), 2.2f);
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
        {
            gameManager.AddScore(scoreReward);
            gameManager.RequestVictory();
            yield break;
        }

        CacheUIManager();

        AudioManager.Instance?.PlayVictory();
        uiManager?.ShowHUD(false);
        uiManager?.ShowVictory(true);
        Time.timeScale = 0f;
        Debug.LogWarning("[BossGolemController] GameManager missing; showing local arena victory without score persistence.", this);
    }
}
