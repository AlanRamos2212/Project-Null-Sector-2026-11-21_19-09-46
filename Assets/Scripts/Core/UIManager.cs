using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// UIManager centraliza la lógica de la interfaz de usuario HUD:
/// - Barra de salud (HP)
/// - Contador de rebotes (reboots/intentos de reinicio)
/// - Mostrar puntuación
/// - Mostrar/ocultar menú de terminal
/// - Efectos de shader CRT/glitch durante estado CriticalHardware
/// </summary>
public class UIManager : MonoBehaviour
{
    [Header("Referencias UI (asignar en Inspector)")]
    [Tooltip("Barra de salud UI - Image.fillAmount será modificado.")]
    [SerializeField] private Image healthBarImage;
    [SerializeField] private Image healthBarFill;
    [SerializeField] private Text healthText;

    [Tooltip("Texto que muestra la cantidad de rebotes restantes.")]
    [SerializeField] private Text rebootsText;

    [Tooltip("Texto que muestra la puntuación actual.")]
    [SerializeField] private Text scoreText;

    [Tooltip("Canvas o panel que mostrará el menú de terminal al pausar.")]
    [SerializeField] private GameObject terminalMenuPanel;

    [Tooltip("Material del Canvas que aplicará efecto glitch/CRT cuando el jugador esté crítico.")]
    [SerializeField] private Material criticalMaterial;

    [Header("Paneles de Fin de Juego")]
    [SerializeField] private GameObject gameOverPanel;
    [SerializeField] private GameObject victoryPanel;

    [Header("HUD / Lente")]
    [SerializeField] private GameObject lensOverlay;
    [SerializeField] private Text weaponText;
    [SerializeField] private Text tutorialText;

    [Header("La Voz / Consola")]
    [SerializeField] private Text voiceText;
    [SerializeField] private CanvasGroup voiceCanvasGroup;
    [SerializeField] private int voiceMaxLines = 3;
    [SerializeField] private float voiceFadeDuration = 0.35f;

    [Header("Boss")]
    [SerializeField] private GameObject bossHealthPanel;
    [SerializeField] private Image bossHealthFill;
    [SerializeField] private Text bossHealthText;
    [SerializeField, Min(0.1f)] private float bossHealthBarSpeed = 1.8f;

    [Header("FX Pantalla")]
    [SerializeField] private CanvasGroup screenDimGroup;
    [SerializeField] private Image screenDimImage;

    [Header("Damage FX")]
    [SerializeField] private CanvasGroup damageVignetteGroup;
    [SerializeField, Range(0f, 1f)] private float damageFlashAlpha = 0.35f;
    [SerializeField, Min(0f)] private float damageFlashDuration = 0.25f;

    [Header("Reticle")]
    [SerializeField] private GameObject reticle;

    // Referencias a sistemas externos (asignadas por GameManager o FindObjectOfType)
    private HealthSystem healthSystem;
    private GameManager gameManager;

    // Estado interno
    private readonly List<string> voiceLines = new List<string>();
    private Coroutine voiceRoutine;
    private BossGolemController boundBoss;
    private float bossHealthTarget = 1f;
    private Coroutine panelPresentationRoutine;
    private GameObject presentedEndPanel;
    private Coroutine screenDimRoutine;
    private Coroutine damageFlashRoutine;
    private float lastKnownHealthPct = 1f;

    // Usado por GameManager para orientar la cámara/cinemática a un waypoint.
    public Transform CinemachineTarget { get; set; }

    private void Awake()
    {
        // Buscar referencias si no fueron asignadas en Inspector
        if (healthBarImage == null)
            healthBarImage = GetComponentInChildren<Image>();

        if (rebootsText == null)
            rebootsText = transform.Find("RebootsText")?.GetComponent<Text>();

        if (scoreText == null)
            scoreText = transform.Find("ScoreText")?.GetComponent<Text>();

        if (terminalMenuPanel == null)
            terminalMenuPanel = GameObject.Find("TerminalMenuPanel");

        if (criticalMaterial == null)
            criticalMaterial = Resources.Load<Material>("Materials/CriticalGlitch");

        // Buscar sistemas si no hay referencias directas
        if (healthSystem == null)
        {
            GameObject playerGO = GameObject.FindWithTag("Player");
            if (playerGO != null)
            {
                healthSystem = playerGO.GetComponentInChildren<HealthSystem>();
                if (healthSystem == null)
                    healthSystem = playerGO.GetComponentInParent<HealthSystem>();
            }
        }

        if (gameManager == null)
            gameManager = GameManager.Instance != null ? GameManager.Instance : FindAnyObjectByType<GameManager>();

        // Suscribirse a eventos si los sistemas existen
        if (healthSystem != null)
        {
            healthSystem.OnHealthChanged += UpdateHealthUI;
        }

        if (gameManager != null)
        {
            gameManager.OnScoreChanged += UpdateScoreUI;
            gameManager.OnRebootsChanged += UpdateRebootsUI;
            gameManager.OnGameOver += OnGameOverHandler;
            gameManager.OnVictory += OnVictoryHandler;
        }

        EnsureEndPanels();

        // Inicializar UI desde el estado real del GameManager
        UpdateHealthUI(1f); // Empezar con HP lleno
        UpdateRebootsUI(gameManager != null ? gameManager.Reboots : 3);
        UpdateScoreUI(gameManager != null ? gameManager.Score : 0);
        UpdateWeaponUI(gameManager != null ? gameManager.CurrentWeaponName : "");

        if (screenDimGroup != null)
        {
            screenDimGroup.alpha = 0f;
            screenDimGroup.blocksRaycasts = false;
            screenDimGroup.gameObject.SetActive(true);
        }

        if (damageVignetteGroup != null)
        {
            damageVignetteGroup.alpha = 0f;
            damageVignetteGroup.blocksRaycasts = false;
        }
    }

    private void Start()
    {
        var gm = GameManager.Instance != null ? GameManager.Instance : FindAnyObjectByType<GameManager>();
        if (gm != gameManager)
        {
            if (gameManager != null)
            {
                gameManager.OnScoreChanged -= UpdateScoreUI;
                gameManager.OnRebootsChanged -= UpdateRebootsUI;
                gameManager.OnGameOver -= OnGameOverHandler;
                gameManager.OnVictory -= OnVictoryHandler;
            }
            gameManager = gm;
            if (gameManager != null)
            {
                gameManager.OnScoreChanged += UpdateScoreUI;
                gameManager.OnRebootsChanged += UpdateRebootsUI;
                gameManager.OnGameOver += OnGameOverHandler;
                gameManager.OnVictory += OnVictoryHandler;
            }
        }
        UpdateWeaponUI(gameManager != null ? gameManager.CurrentWeaponName : "");
        UpdateScoreUI(gameManager != null ? gameManager.Score : 0);
        UpdateRebootsUI(gameManager != null ? gameManager.Reboots : 3);
        TryBindBoss();
    }

    private void Update()
    {
        if (bossHealthFill == null || !bossHealthFill.gameObject.activeInHierarchy) return;
        bossHealthFill.fillAmount = Mathf.MoveTowards(bossHealthFill.fillAmount, bossHealthTarget,
            bossHealthBarSpeed * Time.unscaledDeltaTime);
        if (bossHealthFill.fillAmount <= 0.5f)
            bossHealthFill.color = Color.Lerp(new Color(0.86f, 0.16f, 0.08f), new Color(1f, 0.42f, 0.06f), Mathf.PingPong(Time.unscaledTime * 0.7f, 1f));
        else
            bossHealthFill.color = new Color(0.86f, 0.16f, 0.08f);
    }

    /// <summary>
    /// Actualiza la barra de salud en la UI.
    /// </summary>
    /// <param name "percentage">Porcentaje de salud actual (0.0 a 1.0).</param>
    public void UpdateHealthUI(float percentage)
    {
        float pct = Mathf.Clamp01(percentage);
        if (pct < lastKnownHealthPct - 0.0001f)
            PlayDamageFlash();
        lastKnownHealthPct = pct;

        Image fill = healthBarFill != null ? healthBarFill : healthBarImage;
        if (fill != null)
        {
            fill.fillAmount = pct;
            fill.color = pct < 0.3f ? new Color(1f, 0.25f, 0.25f) : new Color(0.2f, 0.9f, 0.45f);
        }
        if (healthText != null)
            healthText.text = $"HP {Mathf.RoundToInt(pct * 100f)}%";

        // Lógica adicional: activar material glitch si el sistema de shaders está activo
        if (criticalMaterial != null && percentage < 0.3f)
        {
            // Aplicar material al canvas o al panel principal
            // Esto dependerá de cómo tengas tu post-processing setup
            // Debug.Log("[UI] Aplicando efecto CRT por salud crítica.");
        }
    }

    /// <summary>
    /// Actualiza el texto de rebounds (reboots) en la UI.
    /// </summary>
    /// <param name "reboots">Cantidad de rebotes restantes.</param>
    public void UpdateRebootsUI(int reboots)
    {
        if (rebootsText != null)
        {
            rebootsText.text = "REBOOTS: " + reboots;
        }
    }

    /// <summary>
    /// Actualiza el texto de puntuación en la UI.
    /// </summary>
    /// <param name "score">Puntuación actual.</param>
    public void UpdateScoreUI(int score)
    {
        if (scoreText != null)
        {
            scoreText.text = "SCORE: " + score;
        }
    }

    public void UpdateWeaponUI(string weaponName)
    {
        if (weaponText == null)
        {
            var go = GameObject.Find("WeaponText");
            if (go != null) weaponText = go.GetComponent<Text>();
        }

        if (weaponText == null)
        {
            var canvas = GetComponentInParent<Canvas>();
            if (canvas != null)
            {
                var textGO = new GameObject("WeaponText", typeof(RectTransform), typeof(Text));
                textGO.transform.SetParent(canvas.transform, false);
                weaponText = textGO.GetComponent<Text>();
                weaponText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                if (weaponText.font == null) weaponText.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
                weaponText.fontSize = 24;
                weaponText.alignment = TextAnchor.UpperLeft;
                weaponText.color = new Color(0.8f, 0.95f, 1f);
                var rt = textGO.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0, 1); rt.anchorMax = new Vector2(0, 1);
                rt.pivot = new Vector2(0, 1);
                float y = -118f;
                if (rebootsText != null)
                {
                    var rrt = rebootsText.rectTransform;
                    y = rrt.anchoredPosition.y - 34f;
                }
                rt.anchoredPosition = new Vector2(40, y);
                rt.sizeDelta = new Vector2(420, 32);
            }
        }

        if (weaponText != null)
        {
            weaponText.text = string.IsNullOrEmpty(weaponName) ? "ARMA: ---" : "ARMA: " + weaponName;
            Debug.Log($"[WeaponPersist] UIManager.UpdateWeaponUI: '{weaponText.text}' (weaponText={(weaponText!=null)})");
        }
        else
        {
            Debug.LogWarning("[WeaponPersist] UIManager.UpdateWeaponUI: weaponText missing and could not be created.");
        }
    }

    public void ShowTutorialMessage(string message, float duration = 3f)
    {
        if (tutorialText == null)
        {
            Debug.Log("[UIManager] " + message);
            return;
        }
        tutorialText.gameObject.SetActive(true);
        tutorialText.text = message;
        CancelInvoke(nameof(HideTutorialMessage));
        if (duration > 0f) Invoke(nameof(HideTutorialMessage), duration);
    }

    public void HideTutorialMessage()
    {
        if (tutorialText != null) tutorialText.gameObject.SetActive(false);
    }

    public void ShowVoiceMessage(string message, float duration = 4f)
    {
        if (string.IsNullOrWhiteSpace(message)) return;
        EnsureVoiceUI();
        if (voiceText == null)
        {
            Debug.Log("[LA VOZ] " + message);
            return;
        }

        voiceLines.Add("> " + message);
        while (voiceLines.Count > Mathf.Max(1, voiceMaxLines))
            voiceLines.RemoveAt(0);

        voiceText.text = string.Join("\n", voiceLines);
        if (voiceCanvasGroup != null) voiceCanvasGroup.alpha = 1f;
        else
        {
            var c = voiceText.color;
            c.a = 1f;
            voiceText.color = c;
        }

        if (voiceRoutine != null) StopCoroutine(voiceRoutine);
        voiceRoutine = StartCoroutine(VoiceFadeRoutine(duration));
    }

    private void EnsureVoiceUI()
    {
        if (voiceText != null) return;

        var existing = GameObject.Find("VoiceConsoleText");
        if (existing != null)
        {
            voiceText = existing.GetComponent<Text>();
            voiceCanvasGroup = existing.GetComponent<CanvasGroup>();
        }

        if (voiceText == null)
        {
            var canvas = GetComponentInParent<Canvas>();
            if (canvas == null) return;

            var panel = new GameObject("VoiceConsolePanel", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
            panel.transform.SetParent(canvas.transform, false);
            var img = panel.GetComponent<Image>();
            img.color = new Color(0f, 0f, 0f, 0.35f);
            var panelRt = panel.GetComponent<RectTransform>();
            panelRt.anchorMin = new Vector2(0f, 0f);
            panelRt.anchorMax = new Vector2(0f, 0f);
            panelRt.pivot = new Vector2(0f, 0f);
            panelRt.anchoredPosition = new Vector2(40f, 40f);
            panelRt.sizeDelta = new Vector2(760f, 110f);
            voiceCanvasGroup = panel.GetComponent<CanvasGroup>();
            voiceCanvasGroup.alpha = 1f;

            var textGO = new GameObject("VoiceConsoleText", typeof(RectTransform), typeof(Text));
            textGO.transform.SetParent(panel.transform, false);
            voiceText = textGO.GetComponent<Text>();
            voiceText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (voiceText.font == null) voiceText.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            voiceText.fontSize = 22;
            voiceText.alignment = TextAnchor.LowerLeft;
            voiceText.color = new Color(0.2f, 1f, 0.35f, 1f);
            voiceText.horizontalOverflow = HorizontalWrapMode.Wrap;
            voiceText.verticalOverflow = VerticalWrapMode.Overflow;
            var textRt = textGO.GetComponent<RectTransform>();
            textRt.anchorMin = Vector2.zero;
            textRt.anchorMax = Vector2.one;
            textRt.offsetMin = new Vector2(14f, 10f);
            textRt.offsetMax = new Vector2(-14f, -10f);
        }

        if (voiceText != null && voiceCanvasGroup == null)
            voiceCanvasGroup = voiceText.GetComponentInParent<CanvasGroup>();
    }

    private IEnumerator VoiceFadeRoutine(float duration)
    {
        float hold = Mathf.Max(0f, duration);
        if (hold > 0f)
            yield return new WaitForSecondsRealtime(hold);

        float t = 0f;
        float fade = Mathf.Max(0.01f, voiceFadeDuration);
        while (t < fade)
        {
            t += Time.unscaledDeltaTime;
            float a = Mathf.Lerp(1f, 0f, t / fade);
            if (voiceCanvasGroup != null) voiceCanvasGroup.alpha = a;
            else if (voiceText != null)
            {
                var c = voiceText.color; c.a = a; voiceText.color = c;
            }
            yield return null;
        }

        voiceLines.Clear();
        if (voiceText != null) voiceText.text = "";
        if (voiceCanvasGroup != null) voiceCanvasGroup.alpha = 0f;
        voiceRoutine = null;
    }

    /// <summary>
    /// Muestra u oculta el HUD principal.
    /// </summary>
    /// <param name "show">True para mostrar, false para ocultar.</param>
    public void ShowHUD(bool show)
    {
        // Esta método será llamado por GameManager.TransitionToState()
        // Para el prototipo, simplemente activamos/desactivamos el Canvas o los elementos.
        // Implementación simplificada:
        if (this != null && gameObject.activeInHierarchy)
        {
            // En un proyecto completo, aquí activaríamos/ocultaría el Canvas principal
            // o los elementos específicos del HUD.
            // Debug.Log($"[UIManager] HUD {(show ? "mostrado" : "oculto")}");
        }
    }

    /// <summary>
    /// Alias usado por GameManager. Actualiza la barra de salud.
    /// </summary>
    public void UpdateHealthBar(float percentage)
    {
        UpdateHealthUI(percentage);
    }

    public void ShowGameOver(bool show)
    {
        EnsureEndPanels();
        PresentEndPanel(gameOverPanel, show);
    }

    /// <summary>
    /// Muestra u oculta la pantalla de victoria.
    /// </summary>
    public void ShowVictory(bool show)
    {
        EnsureEndPanels();
        PresentEndPanel(victoryPanel, show);
    }

    private void PresentEndPanel(GameObject panel, bool show)
    {
        if (panel == null) return;
        if (!show)
        {
            panel.SetActive(false);
            return;
        }

        if (panel.activeSelf && presentedEndPanel == panel && panelPresentationRoutine != null)
            return;
        panel.SetActive(true);
        var group = panel.GetComponent<CanvasGroup>();
        if (group == null) group = panel.AddComponent<CanvasGroup>();
        if (panelPresentationRoutine != null) StopCoroutine(panelPresentationRoutine);
        presentedEndPanel = panel;
        panelPresentationRoutine = StartCoroutine(FadeEndPanel(group, panel.transform));
    }

    private IEnumerator FadeEndPanel(CanvasGroup group, Transform panelTransform)
    {
        group.alpha = 0f;
        panelTransform.localScale = Vector3.one * 0.94f;
        const float duration = 0.32f;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            group.alpha = t;
            panelTransform.localScale = Vector3.one * Mathf.Lerp(0.94f, 1f, t);
            yield return null;
        }
        group.alpha = 1f;
        panelTransform.localScale = Vector3.one;
        panelPresentationRoutine = null;
    }

    private void EnsureEndPanels()
    {
        if (gameOverPanel == null)
            gameOverPanel = FindOrCreateEndPanel("GameOverPanel", "SISTEMA INACTIVO\nReinicios agotados");
        if (victoryPanel == null)
            victoryPanel = FindOrCreateEndPanel("VictoryPanel", "GOLEM NEUTRALIZADO\nSector asegurado");
    }

    private GameObject FindOrCreateEndPanel(string panelName, string panelMessage)
    {
        Transform existing = transform.Find(panelName);
        if (existing != null)
            return existing.gameObject;

        var panel = new GameObject(panelName, typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(transform, false);
        var background = panel.GetComponent<Image>();
        background.color = new Color(0.015f, 0.025f, 0.04f, 0.88f);
        background.raycastTarget = true;

        var panelRect = panel.GetComponent<RectTransform>();
        panelRect.anchorMin = Vector2.zero;
        panelRect.anchorMax = Vector2.one;
        panelRect.offsetMin = Vector2.zero;
        panelRect.offsetMax = Vector2.zero;

        var labelObject = new GameObject(panelName + "Text", typeof(RectTransform), typeof(Text));
        labelObject.transform.SetParent(panel.transform, false);
        var label = labelObject.GetComponent<Text>();
        label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (label.font == null) label.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        label.fontSize = 46;
        label.fontStyle = FontStyle.Bold;
        label.alignment = TextAnchor.MiddleCenter;
        label.color = Color.white;
        label.text = panelMessage;
        label.horizontalOverflow = HorizontalWrapMode.Wrap;
        label.verticalOverflow = VerticalWrapMode.Overflow;

        var labelRect = label.rectTransform;
        labelRect.anchorMin = new Vector2(0.1f, 0.25f);
        labelRect.anchorMax = new Vector2(0.9f, 0.75f);
        labelRect.offsetMin = Vector2.zero;
        labelRect.offsetMax = Vector2.zero;

        panel.SetActive(false);
        return panel;
    }

    private void OnGameOverHandler()
    {
        AudioManager.Instance?.PlayGameOver();
        ShowGameOver(true);
    }

    private void OnVictoryHandler()
    {
        AudioManager.Instance?.PlayVictory();
        ShowVictory(true);
    }

    /// <summary>
    /// Muestra u oculta el menú de terminal (pausa el juego).
    /// </summary>
    /// <param name "show">True para mostrar menú, false para ocultarlo.</param>
    public void ShowTerminalMenu(bool show)
    {
        if (terminalMenuPanel != null)
        {
            terminalMenuPanel.SetActive(show);
            // Cuando se muestra el menú, el tiempo del juego debería pausarse
            // en el GameManager: Time.timeScale = 0;
        }
    }

    /// <summary>
    /// Actualiza el material del shader CRT basado en el estado crítico.
    /// </summary>
    /// <param name "isCritical">True si el jugador está en estado crítico (<30% HP).</param>
    public void UpdateCRTMaterial(bool isCritical)
    {
        if (criticalMaterial != null)
        {
            // Aplicar o quitar el material que produce el efecto glitch/CRT
            // Ejemplo: GetComponent<Canvas>().material = isCritical ? criticalMaterial : null;
            // Por ahora, solo registramos en consola.
            // Debug.Log($"[UIManager] Efecto CRT {(isCritical ? "activado" : "desactivado")}");
        }
    }

    public void PlayDamageFlash()
    {
        if (damageVignetteGroup == null) return;
        if (damageFlashRoutine != null)
        {
            StopCoroutine(damageFlashRoutine);
            damageFlashRoutine = null;
        }

        if (!isActiveAndEnabled)
        {
            damageVignetteGroup.alpha = 0f;
            damageVignetteGroup.blocksRaycasts = false;
            return;
        }

        damageVignetteGroup.blocksRaycasts = false;
        damageFlashRoutine = StartCoroutine(DamageFlashRoutine());
    }

    public void SetReticleVisible(bool visible)
    {
        if (reticle != null)
            reticle.SetActive(visible);
    }

    private IEnumerator DamageFlashRoutine()
    {
        float duration = Mathf.Max(0f, damageFlashDuration);
        damageVignetteGroup.alpha = Mathf.Clamp01(damageFlashAlpha);

        if (duration <= 0f)
        {
            damageVignetteGroup.alpha = 0f;
            damageFlashRoutine = null;
            yield break;
        }

        float t = 0f;
        float startAlpha = damageVignetteGroup.alpha;
        while (t < duration)
        {
            if (damageVignetteGroup == null)
            {
                damageFlashRoutine = null;
                yield break;
            }

            t += Time.unscaledDeltaTime;
            damageVignetteGroup.alpha = Mathf.Lerp(startAlpha, 0f, Mathf.Clamp01(t / duration));
            yield return null;
        }

        if (damageVignetteGroup != null)
            damageVignetteGroup.alpha = 0f;

        damageFlashRoutine = null;
    }

    public void SetScreenDim(float alpha)
    {
        if (screenDimGroup == null) return;
        if (screenDimRoutine != null)
        {
            StopCoroutine(screenDimRoutine);
            screenDimRoutine = null;
        }

        screenDimGroup.gameObject.SetActive(true);
        screenDimGroup.alpha = Mathf.Clamp01(alpha);
        screenDimGroup.blocksRaycasts = screenDimGroup.alpha > 0f;
    }

    public void DimScreen(float targetAlpha, float duration)
    {
        if (screenDimGroup == null) return;
        if (screenDimRoutine != null)
        {
            StopCoroutine(screenDimRoutine);
            screenDimRoutine = null;
        }

        screenDimGroup.gameObject.SetActive(true);
        screenDimRoutine = StartCoroutine(DimScreenRoutine(Mathf.Clamp01(targetAlpha), Mathf.Max(0f, duration)));
    }

    public Coroutine DimScreenPulse(float targetAlpha = 0.75f, float fadeIn = 0.25f, float hold = 2f, float fadeOut = 0.35f)
    {
        if (screenDimGroup == null) return null;
        if (screenDimRoutine != null)
        {
            StopCoroutine(screenDimRoutine);
            screenDimRoutine = null;
        }

        screenDimGroup.gameObject.SetActive(true);
        screenDimRoutine = StartCoroutine(DimScreenPulseRoutine(
            Mathf.Clamp01(targetAlpha),
            Mathf.Max(0f, fadeIn),
            Mathf.Max(0f, hold),
            Mathf.Max(0f, fadeOut)));
        return screenDimRoutine;
    }

    private IEnumerator DimScreenRoutine(float targetAlpha, float duration)
    {
        float start = screenDimGroup.alpha;
        if (duration <= 0f)
        {
            screenDimGroup.alpha = targetAlpha;
            screenDimGroup.blocksRaycasts = targetAlpha > 0f;
            screenDimRoutine = null;
            yield break;
        }

        float t = 0f;
        while (t < duration)
        {
            if (screenDimGroup == null)
            {
                screenDimRoutine = null;
                yield break;
            }

            t += Time.unscaledDeltaTime;
            screenDimGroup.alpha = Mathf.Lerp(start, targetAlpha, Mathf.Clamp01(t / duration));
            screenDimGroup.blocksRaycasts = screenDimGroup.alpha > 0f;
            yield return null;
        }

        if (screenDimGroup != null)
        {
            screenDimGroup.alpha = targetAlpha;
            screenDimGroup.blocksRaycasts = targetAlpha > 0f;
        }
        screenDimRoutine = null;
    }

    private IEnumerator DimScreenPulseRoutine(float targetAlpha, float fadeIn, float hold, float fadeOut)
    {
        yield return DimScreenLerpRoutine(targetAlpha, fadeIn);
        if (screenDimGroup == null)
        {
            screenDimRoutine = null;
            yield break;
        }

        if (hold > 0f)
            yield return new WaitForSecondsRealtime(hold);

        if (screenDimGroup == null)
        {
            screenDimRoutine = null;
            yield break;
        }

        yield return DimScreenLerpRoutine(0f, fadeOut);
        screenDimRoutine = null;
    }

    private IEnumerator DimScreenLerpRoutine(float targetAlpha, float duration)
    {
        if (screenDimGroup == null) yield break;

        float start = screenDimGroup.alpha;
        if (duration <= 0f)
        {
            screenDimGroup.alpha = targetAlpha;
            screenDimGroup.blocksRaycasts = targetAlpha > 0f;
            yield break;
        }

        float t = 0f;
        while (t < duration)
        {
            if (screenDimGroup == null) yield break;
            t += Time.unscaledDeltaTime;
            screenDimGroup.alpha = Mathf.Lerp(start, targetAlpha, Mathf.Clamp01(t / duration));
            screenDimGroup.blocksRaycasts = screenDimGroup.alpha > 0f;
            yield return null;
        }

        if (screenDimGroup != null)
        {
            screenDimGroup.alpha = targetAlpha;
            screenDimGroup.blocksRaycasts = targetAlpha > 0f;
        }
    }

    /// <summary>
    /// Limpieza de suscripciones al destruir el objeto.
    /// </summary>
    private void OnDestroy()
    {
        UnbindBoss();
        if (healthSystem != null)
        {
            healthSystem.OnHealthChanged -= UpdateHealthUI;
        }
        if (gameManager != null)
        {
            gameManager.OnScoreChanged -= UpdateScoreUI;
            gameManager.OnRebootsChanged -= UpdateRebootsUI;
            gameManager.OnGameOver -= OnGameOverHandler;
            gameManager.OnVictory -= OnVictoryHandler;
        }
    }

    public void TryBindBoss()
    {
        if (boundBoss != null) return;
        var boss = Object.FindAnyObjectByType<BossGolemController>();
        if (boss != null) BindBoss(boss);
    }

    public void BindBoss(BossGolemController boss)
    {
        if (boss == null) return;
        if (boundBoss == boss) return;
        UnbindBoss();
        EnsureBossHealthPanel();
        boundBoss = boss;
        boundBoss.OnBossHealthChanged += UpdateBossHealthUI;
        boundBoss.OnBossDefeated += HandleBossDefeated;
        if (bossHealthPanel != null) bossHealthPanel.SetActive(true);
        UpdateBossHealthUI(1f);
    }

    private void UnbindBoss()
    {
        if (boundBoss == null) return;
        boundBoss.OnBossHealthChanged -= UpdateBossHealthUI;
        boundBoss.OnBossDefeated -= HandleBossDefeated;
        boundBoss = null;
    }

    private void UpdateBossHealthUI(float pct)
    {
        bossHealthTarget = Mathf.Clamp01(pct);
        if (bossHealthText != null) bossHealthText.text = $"MECHA-STONE GOLEM   {Mathf.RoundToInt(bossHealthTarget * 100f)}%";
        if (bossHealthPanel != null) bossHealthPanel.SetActive(true);
    }

    private void HandleBossDefeated()
    {
        if (bossHealthPanel != null) bossHealthPanel.SetActive(false);
    }

    private void EnsureBossHealthPanel()
    {
        if (bossHealthPanel != null && bossHealthFill != null && bossHealthText != null) return;
        Transform existing = transform.Find("BossHealthPanel");
        if (existing != null)
        {
            bossHealthPanel = existing.gameObject;
            bossHealthFill = existing.Find("BossHealthFill")?.GetComponent<Image>();
            bossHealthText = existing.Find("BossHealthText")?.GetComponent<Text>();
        }
        if (bossHealthPanel == null)
        {
            bossHealthPanel = new GameObject("BossHealthPanel", typeof(RectTransform), typeof(Image));
            bossHealthPanel.transform.SetParent(transform, false);
            var panelRect = bossHealthPanel.GetComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0.5f, 1f);
            panelRect.anchorMax = new Vector2(0.5f, 1f);
            panelRect.pivot = new Vector2(0.5f, 1f);
            panelRect.anchoredPosition = new Vector2(0f, -36f);
            panelRect.sizeDelta = new Vector2(620f, 48f);
            bossHealthPanel.GetComponent<Image>().color = new Color(0.025f, 0.035f, 0.05f, 0.9f);

            var fillObject = new GameObject("BossHealthFill", typeof(RectTransform), typeof(Image));
            fillObject.transform.SetParent(bossHealthPanel.transform, false);
            bossHealthFill = fillObject.GetComponent<Image>();
            bossHealthFill.type = Image.Type.Filled;
            bossHealthFill.fillMethod = Image.FillMethod.Horizontal;
            bossHealthFill.fillAmount = 1f;
            bossHealthFill.color = new Color(0.86f, 0.16f, 0.08f);
            var fillRect = fillObject.GetComponent<RectTransform>();
            fillRect.anchorMin = new Vector2(0f, 0f);
            fillRect.anchorMax = new Vector2(1f, 0.34f);
            fillRect.offsetMin = new Vector2(4f, 4f);
            fillRect.offsetMax = new Vector2(-4f, -2f);

            var textObject = new GameObject("BossHealthText", typeof(RectTransform), typeof(Text));
            textObject.transform.SetParent(bossHealthPanel.transform, false);
            bossHealthText = textObject.GetComponent<Text>();
            bossHealthText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (bossHealthText.font == null) bossHealthText.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            bossHealthText.fontSize = 18;
            bossHealthText.fontStyle = FontStyle.Bold;
            bossHealthText.alignment = TextAnchor.MiddleCenter;
            bossHealthText.color = Color.white;
            bossHealthText.text = "MECHA-STONE GOLEM   100%";
            var textRect = textObject.GetComponent<RectTransform>();
            textRect.anchorMin = new Vector2(0f, 0.38f);
            textRect.anchorMax = new Vector2(1f, 1f);
            textRect.offsetMin = new Vector2(6f, 0f);
            textRect.offsetMax = new Vector2(-6f, 0f);
        }
        bossHealthPanel.SetActive(false);
    }
}
