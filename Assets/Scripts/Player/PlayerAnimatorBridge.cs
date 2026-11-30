using UnityEngine;

/// <summary>
/// Reproduce la animación de muerte del Player al recibir HealthSystem.OnDeath.
/// Solo puente visual: no aplica daño ni altera el gameplay.
/// </summary>
[RequireComponent(typeof(Animator), typeof(HealthSystem))]
public sealed class PlayerAnimatorBridge : MonoBehaviour
{
    [SerializeField] private Animator animator;
    [SerializeField] private HealthSystem healthSystem;

    private void Awake()
    {
        ResolveReferences();
    }

    private void OnEnable()
    {
        ResolveReferences();
        if (healthSystem == null) return;

        healthSystem.OnDeath -= HandleDeath;
        healthSystem.OnDeath += HandleDeath;

        if (healthSystem != null && healthSystem.IsDead) HandleDeath();
    }

    private void OnDisable()
    {
        if (healthSystem == null) return;
        healthSystem.OnDeath -= HandleDeath;
    }

    private void ResolveReferences()
    {
        if (animator == null)
            animator = GetComponent<Animator>();
        if (healthSystem == null)
            healthSystem = GetComponent<HealthSystem>();
    }

    private void HandleDeath()
    {
        if (animator == null) return;

        animator.ResetTrigger("Die");
        animator.SetTrigger("Die");
    }
}
