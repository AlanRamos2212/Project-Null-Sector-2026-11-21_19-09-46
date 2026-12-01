using System.Collections;
using UnityEngine;

/// <summary>
/// BossGate: puerta que bloquea el paso hasta cumplir su condición de apertura.
/// - requiresAllKeys = true: se abre cuando GameManager.HasAllKeys pasa a true.
/// - requiresAllKeys = false: permanece cerrada hasta que otro sistema llame a Open()
///   (p. ej. la puerta de salida iluminada que abre el jefe al ser derrotado).
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class BossGate : MonoBehaviour
{
    [Header("Bloqueo")]
    [Tooltip("Si es true, la puerta se abre al reunir todos los fragmentos clave. Si es false, solo se abre llamando a Open().")]
    [SerializeField] private bool requiresAllKeys = true;
    [SerializeField] private Collider2D blockingCollider;
    [Tooltip("Visual que se desliza al abrir. Si está vacío, usa este transform.")]
    [SerializeField] private Transform gateVisual;

    [Header("Luces de estado")]
    [SerializeField] private SpriteRenderer[] lockLights;
    [SerializeField] private Color lockedLightColor = new Color(1f, 0.22f, 0.08f, 1f);
    [SerializeField] private Color openLightColor = new Color(0.35f, 1f, 0.55f, 1f);

    [Header("Feedback")]
    [SerializeField] private string lockedMessage = "SALIDA SELLADA.";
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
    private Coroutine flashRoutine;
    private UIManager uiManager;
    private CameraFollow cameraFollow;

    private void Awake()
    {
        if (blockingCollider == null) blockingCollider = GetComponent<Collider2D>();
        if (gateVisual == null) gateVisual = transform;
        ApplyLightColor(lockedLightColor);
    }

    private void OnEnable()
    {
        TrySubscribeKeys();
    }

    private void OnDisable()
    {
        if (subscribedToKeys && GameManager.Instance != null)
            GameManager.Instance.OnKeysChanged -= HandleKeysChanged;
        subscribedToKeys = false;
    }

    private void Start()
    {
        TrySubscribeKeys();
        // Por si las llaves ya estaban completas al cargar la escena.
        if (requiresAllKeys && GameManager.Instance != null && GameManager.Instance.HasAllKeys)
            Open();
    }

    private void Update()
    {
        // GameManager puede inicializarse después que esta puerta en la primera escena.
        if (!subscribedToKeys) TrySubscribeKeys();
    }

    private void TrySubscribeKeys()
    {
        if (subscribedToKeys || !requiresAllKeys || GameManager.Instance == null) return;
        GameManager.Instance.OnKeysChanged += HandleKeysChanged;
        subscribedToKeys = true;
    }

    private void HandleKeysChanged(int collected)
    {
        if (GameManager.Instance != null && GameManager.Instance.HasAllKeys)
            Open();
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
        var gm = GameManager.Instance;
        if (requiresAllKeys && gm != null)
            return $"ACCESO DENEGADO: fragmentos clave {gm.CollectedKeyCount}/{GameManager.KeyFragmentCount}.";
        return lockedMessage;
    }

    /// <summary>
    /// Abre la puerta: desactiva el bloqueo, ilumina en verde y reproduce FX. Idempotente.
    /// </summary>
    public void Open()
    {
        if (IsOpen) return;
        IsOpen = true;

        if (blockingCollider != null) blockingCollider.enabled = false;
        ApplyLightColor(openLightColor);
        AudioManager.Instance?.PlayCheckpoint();
        ResolveUI()?.ShowTutorialMessage(openMessage, 2.5f);
        SpawnOpenFX();
        if (openDuration > 0f && gateVisual != null)
            StartCoroutine(SlideOpenRoutine());

        OnGateOpened?.Invoke();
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
            t = 1f - (1f - t) * (1f - t); // ease-out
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
        var fx = new GameObject("GateOpenFX");
        fx.transform.position = gateVisual != null ? gateVisual.position : transform.position;
        var particles = fx.AddComponent<ParticleSystem>();
        var main = particles.main;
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
        var emission = particles.emission;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 28) });
        var shape = particles.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 0.6f;
        var fade = particles.colorOverLifetime;
        fade.enabled = true;
        var gradient = new Gradient();
        gradient.SetKeys(
            new[] { new GradientColorKey(openFxColor, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
        fade.color = gradient;
        var renderer = fx.GetComponent<ParticleSystemRenderer>();
        renderer.sortingOrder = 20;
        var shader = Shader.Find("Sprites/Default");
        if (shader != null)
        {
            var fxMaterial = new Material(shader);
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
