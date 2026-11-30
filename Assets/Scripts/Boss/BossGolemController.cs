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
        Recover,
        Dead
    }

    [Header("References")]
    [SerializeField] private Animator animator;
    [SerializeField] private HealthSystem healthSystem;
    [SerializeField] private Transform playerTarget;

    [Header("Placeholder cycle")]
    [SerializeField, Min(0f)] private float appearFallbackDuration = 1.5f;
    [SerializeField, Min(0f)] private float idleDuration = 2f;
    [SerializeField, Min(0f)] private float telegraphDuration = 0.8f;
    [SerializeField, Min(0f)] private float recoverDuration = 1.2f;

    [Header("Rewards")]
    [SerializeField, Min(0)] private int scoreReward = 1000;

    public event Action<float> OnBossHealthChanged;
    public event Action OnBossDefeated;

    public BossState CurrentState { get; private set; } = BossState.Dormant;
    public Transform PlayerTarget => playerTarget;

    private Collider2D[] bossColliders;
    private float stateTimer;
    private bool defeated;
    private static readonly int AppearState = Animator.StringToHash("Appear");
    private static readonly int IdleState = Animator.StringToHash("Idle");
    private static readonly int TelegraphState = Animator.StringToHash("Glow");
    private static readonly int DeathState = Animator.StringToHash("Death");

    private void Awake()
    {
        if (animator == null)
            animator = GetComponent<Animator>();

        if (healthSystem == null)
            healthSystem = GetComponent<HealthSystem>();

        bossColliders = GetComponentsInChildren<Collider2D>(true);

        if (animator == null)
            Debug.LogError("[BossGolemController] Animator reference is missing.", this);

        if (healthSystem == null)
            Debug.LogError("[BossGolemController] HealthSystem reference is missing.", this);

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
    }

    private void Update()
    {
        if (CurrentState == BossState.Dormant || CurrentState == BossState.Dead)
            return;

        stateTimer += Time.deltaTime;

        switch (CurrentState)
        {
            case BossState.Appear:
                if (HasAnimationFinished(AppearState, appearFallbackDuration))
                    EnterState(BossState.Idle, IdleState);
                break;

            case BossState.Idle:
                if (stateTimer >= idleDuration)
                    EnterState(BossState.Telegraph, TelegraphState);
                break;

            case BossState.Telegraph:
                if (stateTimer >= telegraphDuration)
                    EnterState(BossState.Recover, IdleState);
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
        EnterState(BossState.Appear, AppearState);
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

        OnBossDefeated?.Invoke();
        AudioManager.Instance?.PlayEnemyDeath();

        if (GameManager.Instance == null)
        {
            Debug.LogError("[BossGolemController] Boss defeated, but GameManager.Instance is missing; victory and score could not be reported.", this);
            return;
        }

        GameManager.Instance.AddScore(scoreReward);
        GameManager.Instance.RequestVictory();
    }
}
