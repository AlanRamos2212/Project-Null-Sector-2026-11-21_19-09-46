using UnityEngine;
using System;

/// <summary>
/// HealthSystem gestiona la salud del jugador y dispara eventos
/// que otros sistemas (GameManager, UI, Shader) suscriben para aplicar
/// la mecánica "Reinicio Fallido" cuando HP < 30%.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class HealthSystem : MonoBehaviour
{
    [Header("Configuración")]
    [Tooltip("HP máximo del jugador (androide NULL-13)")]
    [SerializeField] private float maxHealth = 100f;

    [Tooltip("Porcentaje de umbral crítico (<30% activa Reinicio Fallido)")]
    [SerializeField] private float criticalThreshold = 0.3f; // 30% en decimal

    [Tooltip("Reducción de velocidad al entrar en estado crítico")]
    [SerializeField] private float criticalSpeedMultiplier = 0.7f;

    // Eventos públicos para que otros sistemas se suscriban
    /// <summary>
    /// Se dispara cada vez que la salud cambia. Parámetro: porcentaje actual (0-1).
    /// </summary>
    public event Action<float> OnHealthChanged;

    /// <summary>
    /// Se dispara cuando la salud cruza el umbral crítico por primera vez (bajó de 30%).
    /// </summary>
    public event Action OnCriticalStateEnter;

    /// <summary>
    /// Se dispara cuando la salud sale del estado crítico (sube de nuevo sobre 30%).
    /// </summary>
    public event Action OnCriticalStateExit;

    /// <summary>
    /// Se dispara cuando la entidad muere (HP = 0). GameManager lo usa para respawn/GameOver.
    /// </summary>
    public event Action OnDeath;

    // Estado interno
    private float currentHealth;
    private bool isCritical = false;
    protected Rigidbody2D rb;
    private SpriteRenderer spriteRenderer;
    private Coroutine damageFlashRoutine;

    // Referencia al jugador para aplicar debuffs de velocidad (sin FindObjectOfType).
    [SerializeField] private PlayerController playerController;

    protected virtual void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        playerController = GetComponent<PlayerController>();
        currentHealth = maxHealth;

    }

    private void OnEnable()
    {
        // Suscribir a eventos de daño que puedan existir en otros scripts
        // (Esto es solo ejemplo; en la práctica el PlayerController o DamageDealer llamarán a TakeDamage)
    }

    /// <summary>
    /// Aplica daño al jugador. Recibe el amount de daño en puntos (no porcentaje).
    /// </summary>
    /// <param name "damageAmount">Cantidad de daño directo (ej. 15 significa 15 puntos).</param>
    public void TakeDamage(float damageAmount)
    {
        if (currentHealth <= 0f) return; // Ya muerto

        currentHealth = Mathf.Max(0f, currentHealth - damageAmount);
        float currentPercentage = currentHealth / maxHealth;
        TriggerDamageFlash();
        SpawnDamageParticles();
        if (GetComponent<PlayerController>() != null)
            AudioManager.Instance?.PlayPlayerHurt();

        // Disparar evento de cambio de salud
        OnHealthChanged?.Invoke(currentPercentage);

        // Verificar si cruzamos el umbral crítico (sin forzar crítico si la entidad muere).
        if (currentHealth > 0f && currentPercentage < criticalThreshold && !isCritical)
        {
            EnterCriticalState();
        }
        else if (currentHealth > 0f && currentPercentage >= criticalThreshold && isCritical)
        {
            ExitCriticalState();
        }

        // Si la salud llega a 0, morir
        if (currentHealth <= 0f)
        {
            Die();
        }
    }

    /// <summary>
    /// Establecer salud directamente (usado al cargar partida).
    /// </summary>
    /// <param name "percentage">Porcentaje de salud (0-1).</param>
    public void SetHealth(float percentage)
    {
        currentHealth = Mathf.Clamp01(percentage) * maxHealth;
        IsDead = currentHealth <= 0f;
        OnHealthChanged?.Invoke(currentHealth / maxHealth);

        // Ajustar estado crítico si necesario (sin forzar crítico si la entidad muere).
        float newPercentage = currentHealth / maxHealth;
        if (currentHealth > 0f && newPercentage < criticalThreshold && !isCritical)
        {
            EnterCriticalState();
        }
        else if (currentHealth > 0f && newPercentage >= criticalThreshold && isCritical)
        {
            ExitCriticalState();
        }
    }

    /// <summary>
    /// Recuperar salud (usado en Terminales de Guardado).
    /// </summary>
    /// <param name "amount">Cantidad de HP a recuperar.</param>
    public void Heal(float amount)
    {
        if (amount <= 0f || currentHealth <= 0f || currentHealth >= maxHealth) return;

        currentHealth = Mathf.Min(maxHealth, currentHealth + amount);
        OnHealthChanged?.Invoke(currentHealth / maxHealth);

        // Si nos recuperamos del estado crítico, salir de él
        if (isCritical && currentHealth / maxHealth >= criticalThreshold)
        {
            ExitCriticalState();
        }
    }

    /// <summary>
    /// Entra en estado crítico: activa debuffs y eventos.
    /// </summary>
    private void EnterCriticalState()
    {
        isCritical = true;
        OnCriticalStateEnter?.Invoke();

        Debug.Log("[HealthSystem] Estado CRÍTICO activado: HP < 30%. Aplicando debuffs y shader CRT.");
    }

    /// <summary>
    /// Sale del estado crítico: quita debuffs.
    /// </summary>
    private void ExitCriticalState()
    {
        isCritical = false;
        OnCriticalStateExit?.Invoke();

        Debug.Log("[HealthSystem] Estado crítico desactivado: HP >= 30%. Debuffs removidos.");
    }

    /// <summary>
    /// Lógica cuando la entidad muere (HP = 0).
    /// </summary>
    protected virtual void Die()
    {
        Debug.Log("[HealthSystem] La entidad ha muerto (HP = 0).");
        IsDead = true;
        OnDeath?.Invoke();
    }

    /// <summary>
    /// Propiedad para obtener el porcentaje actual de salud (para UI o IA).
    /// </summary>
    public float GetHealthPercentage => currentHealth / maxHealth;

    /// <summary>
    /// Obtener la salud actual en puntos.
    /// </summary>
    public float GetCurrentHealth => currentHealth;

    /// <summary>
    /// Indica si el jugador está en estado crítico actualmente.
    /// </summary>
    public bool IsCritical => isCritical;

    /// <summary>
    /// Indica si la entidad ha muerto (HP = 0).
    /// </summary>
    public bool IsDead { get; private set; }

    /// <summary>
    /// Obtener el multiplicador de velocidad actual (1.0 normal, 0.7 crítico).
    /// </summary>
    public float GetSpeedMultiplier => isCritical ? criticalSpeedMultiplier : 1f;

    // Propiedades públicas de solo lectura para validación/herramientas.
    public float MaxHealth => maxHealth;
    public float CriticalThreshold => criticalThreshold;

    /// <summary>
    /// Aplica o quita el debuff de estado crítico (velocidad reducida).
    /// Llamado por GameManager durante transiciones de estado.
    /// No dispara transiciones para evitar bucles.
    /// </summary>
    public void SetCriticalDebuff(bool active)
    {
        isCritical = active;
        if (playerController != null)
        {
            playerController.SetMoveSpeedMultiplier(active ? criticalSpeedMultiplier : 1f);
        }
    }

    private void TriggerDamageFlash()
    {
        if (spriteRenderer == null) return;
        if (damageFlashRoutine != null) StopCoroutine(damageFlashRoutine);
        damageFlashRoutine = StartCoroutine(DamageFlash());
    }

    private System.Collections.IEnumerator DamageFlash()
    {
        Color original = spriteRenderer.color;
        spriteRenderer.color = Color.white;
        yield return new WaitForSeconds(0.08f);
        if (spriteRenderer != null) spriteRenderer.color = original;
        damageFlashRoutine = null;
    }

    private void SpawnDamageParticles()
    {
        var go = new GameObject("HitFX");
        go.transform.position = transform.position;
        var ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.playOnAwake = false;
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        main.loop = false;
        main.duration = 0.2f;
        main.startLifetime = 0.25f;
        main.startSpeed = 2.5f;
        main.startSize = 0.08f;
        main.startColor = GetComponent<PlayerController>() != null ? new Color(1f, 0.4f, 0.4f, 1f) : new Color(1f, 0.7f, 0.2f, 1f);
        main.maxParticles = 12;
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        var emission = ps.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 8) });

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 0.2f;

        var col = ps.colorOverLifetime;
        col.enabled = true;
        var grad = new Gradient();
        grad.SetKeys(
            new[] { new GradientColorKey(main.startColor.color, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) }
        );
        col.color = grad;

        var renderer = go.GetComponent<ParticleSystemRenderer>();
        renderer.sortingOrder = 20;
        var shader = Shader.Find("Sprites/Default");
        if (shader == null) shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (shader == null) shader = Shader.Find("Particles/Standard Unlit");
        if (shader != null) renderer.material = new Material(shader);

        ps.Play();
        Destroy(go, 0.5f);
    }
}