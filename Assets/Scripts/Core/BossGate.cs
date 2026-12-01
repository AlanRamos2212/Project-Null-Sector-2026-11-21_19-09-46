using System.Collections;
using UnityEngine;

/// <summary>
/// Puerta de progresión que puede exigir fragmentos, la llave del jefe o abrirse por evento.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class BossGate : MonoBehaviour
{
    [Header("Requisitos")]
    [SerializeField] private bool requiresAllKeys = true;
    [SerializeField] private bool requiresBossKey;
    [SerializeField] private Collider2D blockingCollider;
    [SerializeField] private Transform gateVisual;
    [SerializeField] private GameObject doorVisual;
    [SerializeField] private bool disableWholeObjectOnOpen;

    [Header("Luces de estado")]
    [SerializeField] private SpriteRenderer[] lockLights;
    [SerializeField] private Color lockedLightColor = new Color(1f, 0.22f, 0.08f, 1f);
    [SerializeField] private Color openLightColor = new Color(0.35f, 1f, 0.55f, 1f);

    [Header("Feedback")]
    [SerializeField] private string lockedMessage = "Puerta cerrada. Necesitas la llave del jefe.";
    [SerializeField] private string openMessage = "ACCESO AUTORIZADO.";
    [SerializeField, Min(0.1f)] private float feedbackCooldown = 1.2f;

    [Header("Apertura")]
    [SerializeField, Min(0f)] private float openDuration = 0.9f;
    [SerializeField] private Vector3 openSlideOffset = new Vector3(0f, 3f, 0f);
    [SerializeField] private Color openFxColor = new Color(0.4f, 1f, 0.6f, 1f);

    public event System.Action OnGateOpened;
    public bool IsOpen { get; private set; }

    private float lastFeedbackTime = -999f;
    private bool subscribedToKeys;
    private bool subscribedToBossKey;
    private GameManager subscribedGameManager;
    private Coroutine flashRoutine;
    private UIManager uiManager;
    private CameraFollow cameraFollow;

    private void Awake()
    {
        if (blockingCollider == null) blockingCollider = GetComponent<Collider2D>();
        if (gateVisual == null)
            gateVisual = doorVisual != null ? doorVisual.transform : transform;
        ApplyLightColor(lockedLightColor);
    }

    private void OnEnable()
    {
        TrySubscribeToGameManager();
    }

    private void OnDisable()
    {
        UnsubscribeFromGameManager();
    }

    private void Start()
    {
        TrySubscribeToGameManager();
        if (CanOpen()) Open();
    }

    private void Update()
    {
        // GameManager puede inicializarse después que esta puerta al cargar la primera escena.
        if (subscribedGameManager != GameManager.Instance)
            TrySubscribeToGameManager();
    }

    private void TrySubscribeToGameManager()
    {
        GameManager manager = GameManager.Instance;
        if (manager == null) return;
        if (subscribedGameManager != manager)
        {
            UnsubscribeFromGameManager();
            subscribedGameManager = manager;
        }

        if (requiresAllKeys && !subscribedToKeys)
        {
            manager.OnKeysChanged += HandleKeysChanged;
            subscribedToKeys = true;
        }
        if (requiresBossKey && !subscribedToBossKey)
        {
            manager.OnBossKeyChanged += HandleBossKeyChanged;
            subscribedToBossKey = true;
        }
    }

    private void UnsubscribeFromGameManager()
    {
        if (subscribedGameManager != null)
        {
            if (subscribedToKeys) subscribedGameManager.OnKeysChanged -= HandleKeysChanged;
            if (subscribedToBossKey) subscribedGameManager.OnBossKeyChanged -= HandleBossKeyChanged;
        }
        subscribedToKeys = false;
        subscribedToBossKey = false;
        subscribedGameManager = null;
    }

    private void HandleKeysChanged(int collected)
    {
        if (CanOpen()) Open();
    }

    private void HandleBossKeyChanged(bool hasBossKey)
    {
        if (hasBossKey && CanOpen()) Open();
    }

    private bool CanOpen()
    {
        GameManager manager = GameManager.Instance;
        if (manager == null || (!requiresAllKeys && !requiresBossKey)) return false;
        return (!requiresAllKeys || manager.HasAllKeys) &&
               (!requiresBossKey || manager.HasBossKey);
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision != null) TryLockedFeedback(collision.collider);
    }

    private void OnCollisionStay2D(Collision2D collision)
    {
        if (collision != null) TryLockedFeedback(collision.collider);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        TryLockedFeedback(other);
    }

    private void TryLockedFeedback(Collider2D other)
    {
        if (IsOpen || other == null || !other.CompareTag("Player")) return;
        if (Time.time < lastFeedbackTime + feedbackCooldown) return;
        lastFeedbackTime = Time.time;

        ResolveUI()?.ShowTutorialMessage(GetLockedMessage(), 2.2f);
        AudioManager.Instance?.PlayBossWarning();
        ResolveCamera()?.Shake(0.15f, 0.05f);
        if (flashRoutine != null) StopCoroutine(flashRoutine);
        flashRoutine = StartCoroutine(LockedFlashRoutine());
    }

    private string GetLockedMessage()
    {
        GameManager manager = GameManager.Instance;
        if (requiresBossKey) return lockedMessage;
        if (requiresAllKeys && manager != null)
            return $"ACCESO DENEGADO: fragmentos clave {manager.CollectedKeyCount}/{GameManager.KeyFragmentCount}.";
        return lockedMessage;
    }

    /// <summary>Abre la puerta de forma idempotente; también sirve para la salida del jefe.</summary>
    public void Open()
    {
        if (IsOpen) return;
        IsOpen = true;
        OnGateOpened?.Invoke();

        if (disableWholeObjectOnOpen)
        {
            gameObject.SetActive(false);
            return;
        }

        if (blockingCollider != null) blockingCollider.enabled = false;
        ApplyLightColor(openLightColor);
        AudioManager.Instance?.PlayCheckpoint();
        ResolveUI()?.ShowTutorialMessage(openMessage, 2.5f);
        SpawnOpenFX();
        if (openDuration > 0f && gateVisual != null)
            StartCoroutine(SlideOpenRoutine());
    }

    private IEnumerator SlideOpenRoutine()
    {
        Vector3 startPos = gateVisual.position;
        Vector3 endPos = startPos + openSlideOffset;
        float elapsed = 0f;
        while (elapsed < openDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / openDuration);
            t = 1f - (1f - t) * (1f - t);
            gateVisual.position = Vector3.Lerp(startPos, endPos, t);
            yield return null;
        }
        gateVisual.position = endPos;
    }

    private IEnumerator LockedFlashRoutine()
    {
        ApplyLightColor(Color.white);
        yield return new WaitForSeconds(0.12f);
        ApplyLightColor(IsOpen ? openLightColor : lockedLightColor);
        flashRoutine = null;
    }

    private void ApplyLightColor(Color color)
    {
        if (lockLights == null) return;
        foreach (SpriteRenderer lightRenderer in lockLights)
        {
            if (lightRenderer != null) lightRenderer.color = color;
        }
    }

    private void SpawnOpenFX()
    {
        GameObject fx = new GameObject("GateOpenFX");
        fx.transform.position = gateVisual != null ? gateVisual.position : transform.position;
        ParticleSystem particles = fx.AddComponent<ParticleSystem>();
        ParticleSystem.MainModule main = particles.main;
        main.playOnAwake = false;
        particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        main.loop = false;
        main.duration = 0.3f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.6f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(2f, 6f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.22f);
        main.startColor = openFxColor;
        main.maxParticles = 40;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        ParticleSystem.EmissionModule emission = particles.emission;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 28) });
        ParticleSystem.ShapeModule shape = particles.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 0.6f;
        ParticleSystem.ColorOverLifetimeModule fade = particles.colorOverLifetime;
        fade.enabled = true;
        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new[] { new GradientColorKey(openFxColor, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
        fade.color = gradient;
        ParticleSystemRenderer renderer = fx.GetComponent<ParticleSystemRenderer>();
        renderer.sortingOrder = 20;
        Shader shader = Shader.Find("Sprites/Default");
        if (shader != null)
        {
            Material fxMaterial = new Material(shader);
            renderer.sharedMaterial = fxMaterial;
            Destroy(fxMaterial, 1.2f);
        }
        particles.Play();
        Destroy(fx, 1.2f);
    }

    private UIManager ResolveUI()
    {
        if (uiManager == null)
        {
            uiManager = GameManager.Instance != null ? GameManager.Instance.uiManager : null;
            if (uiManager == null) uiManager = FindAnyObjectByType<UIManager>();
        }
        return uiManager;
    }

    private CameraFollow ResolveCamera()
    {
        if (cameraFollow == null) cameraFollow = FindAnyObjectByType<CameraFollow>();
        return cameraFollow;
    }
}
