using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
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
    [SerializeField] private Text keysText;
    private GameObject gameplayHudPanel;

    [Tooltip("Canvas o panel que mostrará el menú de terminal al pausar.")]
    [SerializeField] private GameObject terminalMenuPanel;
    private GameObject pauseMenuPanel;
    private Button pauseButton;

    [Tooltip("Material del Canvas que aplicará efecto glitch/CRT cuando el jugador esté crítico.")]
    [SerializeField] private Material criticalMaterial;

    [Header("Paneles de Fin de Juego")]
    [SerializeField] private GameObject gameOverPanel;
    [SerializeField] private GameObject victoryPanel;

    [Header("HUD / Lente")]
    [SerializeField] private GameObject lensOverlay;
    [SerializeField] private Text weaponText;
    [SerializeField] private Text tutorialText;
    [SerializeField] private GameObject terminalMessagePanel;
    [SerializeField] private Text terminalMessageText;

    [Header("La Voz / Consola")]
    [SerializeField] private Text voiceText;
    [SerializeField] private CanvasGroup voiceCanvasGroup;
    [SerializeField] private int voiceMaxLines = 3;
    [SerializeField] private float voiceFadeDuration = 0.35f;
    [SerializeField, Min(0.001f)] private float voiceCharacterInterval = 0.014f;
    [SerializeField, Min(1)] private int voiceTypingSoundEveryCharacters = 4;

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
    private Coroutine voiceTypingRoutine;
    private Text voiceHeaderText;
    private Text voiceStatusText;
    private Image voiceSignalLed;
    private BossGolemController boundBoss;
    private float bossHealthTarget = 1f;
    private Coroutine panelPresentationRoutine;
    private GameObject presentedEndPanel;
    private Coroutine screenDimRoutine;
    private Coroutine damageFlashRoutine;
    private Coroutine healthBarFlashRoutine;
    private float lastKnownHealthPct = 1f;
    private CanvasGroup terminalMessageGroup;
    private GameObject introBriefingPanel;
    private Image introBriefingArtwork;
    private Text introBriefingTitle;
    private Text introBriefingBody;
    private Text introBriefingProgress;
    private Text introBriefingArtworkLabel;
    private Button introBriefingPreviousButton;
    private Button introBriefingContinueButton;
    private int introBriefingPage;
    private bool introBriefingActive;

    private static readonly string[] IntroBriefingTitles =
    {
        "PROTOCOLO DE ACCESO",
        "CONTROLES Y EQUIPO",
        "AMENAZAS Y OLEADAS",
        "INTEGRIDAD Y REINICIO"
    };

    private static readonly string[] IntroBriefingBodies =
    {
        "Explora las salas y reúne los cinco fragmentos fucsia. Algunas puertas requieren una llave concreta; revisa los mensajes de terminal y el contador de acceso.",
        "Muévete con A/D o flechas y salta con Espacio. Ataca con clic izquierdo o Enter. Con arma equipada, mantén W y dispara para lanzar hacia arriba.",
        "Los enemigos patrullan y te dañan al contacto. Usa disparos o combate cercano, esquiva sus ataques y supera todas las oleadas antes de acercarte al jefe.",
        "Los botiquines recuperan salud. El daño se conserva al cambiar de sala; caer al vacío provoca un reinicio en el inicio o checkpoint y consume un intento."
    };

    private static readonly string[] IntroBriefingArtworkNames =
    {
        "KeyFragment",
        "WeaponHolder",
        "Enemy",
        "Medkit"
    };

    private static readonly string[] IntroBriefingArtworkLabels =
    {
        "FRAGMENTO DE ACCESO",
        "EQUIPO DE COMBATE",
        "ENEMIGO HOSTIL",
        "BOTIQUÍN"
    };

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
            gameManager.OnKeysChanged += UpdateKeysUI;
            gameManager.OnBossKeyChanged += HandleBossKeyChangedUI;
            gameManager.OnSecretKeyChanged += HandleSecretKeyChangedUI;
            gameManager.OnGameOver += OnGameOverHandler;
            gameManager.OnVictory += OnVictoryHandler;
        }

        EnsureEndPanels();
        EnsureTerminalMessageUI();
        EnsureGameplayHUD();

        // Inicializar UI desde el estado real del GameManager
        UpdateHealthUI(1f); // Empezar con HP lleno
        UpdateRebootsUI(gameManager != null ? gameManager.Reboots : 3);
        UpdateScoreUI(gameManager != null ? gameManager.Score : 0);
        UpdateKeysUI(gameManager != null ? gameManager.CollectedKeyCount : 0);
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

        EnsureVoiceUI();
        EnsureVoiceConsoleVisuals();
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
                gameManager.OnKeysChanged -= UpdateKeysUI;
                gameManager.OnBossKeyChanged -= HandleBossKeyChangedUI;
                gameManager.OnSecretKeyChanged -= HandleSecretKeyChangedUI;
                gameManager.OnGameOver -= OnGameOverHandler;
                gameManager.OnVictory -= OnVictoryHandler;
            }
            gameManager = gm;
            if (gameManager != null)
            {
                gameManager.OnScoreChanged += UpdateScoreUI;
                gameManager.OnRebootsChanged += UpdateRebootsUI;
                gameManager.OnKeysChanged += UpdateKeysUI;
                gameManager.OnBossKeyChanged += HandleBossKeyChangedUI;
                gameManager.OnSecretKeyChanged += HandleSecretKeyChangedUI;
                gameManager.OnGameOver += OnGameOverHandler;
                gameManager.OnVictory += OnVictoryHandler;
            }
        }
        if (healthSystem == null)
        {
            var pgo = GameObject.FindWithTag("Player");
            if (pgo != null)
            {
                healthSystem = pgo.GetComponentInChildren<HealthSystem>();
                if (healthSystem == null) healthSystem = pgo.GetComponentInParent<HealthSystem>();
            }
        }
        if (healthSystem != null)
        {
            healthSystem.OnHealthChanged -= UpdateHealthUI;
            healthSystem.OnHealthChanged += UpdateHealthUI;
            UpdateHealthUI(healthSystem.GetHealthPercentage);
        }
        EnsureGameplayHUD();
        EnsurePauseUI();
        UpdateWeaponUI(gameManager != null ? gameManager.CurrentWeaponName : "");
        UpdateScoreUI(gameManager != null ? gameManager.Score : 0);
        UpdateRebootsUI(gameManager != null ? gameManager.Reboots : 3);
        UpdateKeysUI(gameManager != null ? gameManager.CollectedKeyCount : 0);
        TryBindBoss();
    }

    private void Update()
    {
        if (introBriefingActive)
        {
            if (Keyboard.current != null &&
                (Keyboard.current.enterKey.wasPressedThisFrame || Keyboard.current.spaceKey.wasPressedThisFrame))
                AdvanceIntroBriefing();
            return;
        }

        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            var gm = GameManager.Instance != null ? GameManager.Instance : gameManager;
            gm?.TogglePause();
        }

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
            if (fill.type != Image.Type.Filled)
            {
                fill.type = Image.Type.Filled;
                fill.fillMethod = Image.FillMethod.Horizontal;
                fill.fillOrigin = (int)Image.OriginHorizontal.Left;
            }
            fill.fillAmount = pct;
            if (pct <= 0.45f) fill.color = new Color(1f, 0.2f, 0.2f, 1f);
            else if (pct <= 0.70f) fill.color = new Color(1f, 0.62f, 0.12f, 1f);
            else fill.color = new Color(0.2f, 0.9f, 0.45f, 1f);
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
        if (!this) return;
        EnsureGameplayHUD();
        if (scoreText != null) scoreText.text = "SCORE: " + score;
        UpdateKeysUI(GameManager.Instance != null ? GameManager.Instance.CollectedKeyCount : 0);
    }

    public void UpdateKeysUI(int keyFragments)
    {
        if (!this) return;
        EnsureGameplayHUD();
        if (keysText == null) return;
        var gm = GameManager.Instance != null ? GameManager.Instance : FindAnyObjectByType<GameManager>();
        bool secret = gm != null && gm.HasSecretKey;
        bool boss = gm != null && gm.HasBossKey;
        int items = gm != null ? gm.CollectedPickupsCount : 0;
        keysText.text = $"LLAVES: {keyFragments}/{GameManager.KeyFragmentCount}  SECRETA:{(secret ? "OK" : "--")} BOSS:{(boss ? "OK" : "--")}  ITEMS:{items}";
    }

    private void HandleBossKeyChangedUI(bool _) { UpdateKeysUI(GameManager.Instance != null ? GameManager.Instance.CollectedKeyCount : 0); }
    private void HandleSecretKeyChangedUI(bool _) { UpdateKeysUI(GameManager.Instance != null ? GameManager.Instance.CollectedKeyCount : 0); }

    private void EnsureGameplayHUD()
    {
        if (!this) return;
        var canvas = GetComponentInParent<Canvas>();
        if (canvas == null) return;
        if (gameplayHudPanel == null)
        {
            var existing = canvas.transform.Find("GameplayHUDPanel");
            if (existing != null) gameplayHudPanel = existing.gameObject;
        }
        if (gameplayHudPanel != null)
        {
            var bg0 = gameplayHudPanel.GetComponent<Image>();
            if (bg0 != null) { bg0.color = new Color(0f, 0f, 0f, 0f); bg0.raycastTarget = false; }
            var ol0 = gameplayHudPanel.GetComponent<Outline>();
            if (ol0 != null) ol0.enabled = false;
        }
        if (gameplayHudPanel == null)
        {
            gameplayHudPanel = new GameObject("GameplayHUDPanel", typeof(RectTransform), typeof(Image), typeof(Outline));
            gameplayHudPanel.transform.SetParent(canvas.transform, false);
            var bg = gameplayHudPanel.GetComponent<Image>();
            bg.color = new Color(0f, 0f, 0f, 0f);
            bg.raycastTarget = false;
            var outline = gameplayHudPanel.GetComponent<Outline>();
            if (outline != null) outline.enabled = false;
            var rt = gameplayHudPanel.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f); rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(24f, -130f);
            rt.sizeDelta = new Vector2(520f, 108f);
        }

        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (font == null) font = Resources.GetBuiltinResource<Font>("Arial.ttf");

        if (scoreText == null)
        {
            var go = new GameObject("ScoreTextHUD", typeof(RectTransform), typeof(Text));
            go.transform.SetParent(gameplayHudPanel.transform, false);
            scoreText = go.GetComponent<Text>();
            var rt = scoreText.rectTransform;
            rt.anchorMin = new Vector2(0f, 1f); rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(14f, -10f);
            rt.sizeDelta = new Vector2(-28f, 28f);
        }
        StyleHudText(scoreText, font, 24, FontStyle.Bold, new Color(0.85f, 0.98f, 1f, 1f));

        if (keysText == null)
        {
            var go = new GameObject("KeysTextHUD", typeof(RectTransform), typeof(Text));
            go.transform.SetParent(gameplayHudPanel.transform, false);
            keysText = go.GetComponent<Text>();
            var rt = keysText.rectTransform;
            rt.anchorMin = new Vector2(0f, 1f); rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(14f, -40f);
            rt.sizeDelta = new Vector2(-28f, 24f);
        }
        StyleHudText(keysText, font, 18, FontStyle.Normal, new Color(0.75f, 0.95f, 1f, 1f));

        if (rebootsText != null) { StyleHudText(rebootsText, font, 20, FontStyle.Normal, new Color(0.85f, 0.95f, 1f, 1f)); }
        if (healthText != null) { StyleHudText(healthText, font, 20, FontStyle.Normal, new Color(0.85f, 1f, 0.9f, 1f)); }
        if (weaponText != null) { StyleHudText(weaponText, font, 20, FontStyle.Normal, new Color(0.8f, 0.95f, 1f, 1f)); }
    }

    private static void StyleHudText(Text t, Font font, int size, FontStyle style, Color color)
    {
        if (t == null) return;
        if (font != null) t.font = font;
        t.fontSize = size;
        t.fontStyle = style;
        t.color = color;
        t.raycastTarget = false;
        t.alignment = TextAnchor.UpperLeft;
        if (t.GetComponent<Outline>() == null)
        {
            var o = t.gameObject.AddComponent<Outline>();
            o.effectColor = new Color(0f, 0f, 0f, 0.7f);
            o.effectDistance = new Vector2(1f, -1f);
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
        EnsureTerminalMessageUI();
        if (terminalMessageText != null && terminalMessagePanel != null)
        {
            terminalMessagePanel.SetActive(true);
            terminalMessageText.text = "> " + message;
            if (terminalMessageGroup != null)
                terminalMessageGroup.alpha = 1f;
            CancelInvoke(nameof(HideTutorialMessage));
            if (duration > 0f) Invoke(nameof(HideTutorialMessage), duration);
            return;
        }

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
        if (terminalMessagePanel != null)
            terminalMessagePanel.SetActive(false);
    }

    private void EnsureTerminalMessageUI()
    {
        if (terminalMessageText != null)
        {
            if (terminalMessageGroup == null && terminalMessagePanel != null)
                terminalMessageGroup = terminalMessagePanel.GetComponent<CanvasGroup>();
            ApplyTerminalMessageStyle();
            return;
        }

        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas == null) return;

        terminalMessagePanel = new GameObject("TerminalMessagePanel", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
        terminalMessagePanel.transform.SetParent(canvas.transform, false);
        Image background = terminalMessagePanel.GetComponent<Image>();
        background.color = new Color(0.015f, 0.035f, 0.03f, 0.92f);
        background.raycastTarget = false;

        RectTransform panelRect = terminalMessagePanel.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0f, 1f);
        panelRect.anchorMax = new Vector2(0f, 1f);
        panelRect.pivot = new Vector2(0f, 1f);
        panelRect.anchoredPosition = new Vector2(32f, -260f);
        panelRect.sizeDelta = new Vector2(620f, 112f);

        terminalMessageGroup = terminalMessagePanel.GetComponent<CanvasGroup>();
        terminalMessageGroup.alpha = 0f;
        terminalMessageGroup.interactable = false;
        terminalMessageGroup.blocksRaycasts = false;

        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (font == null) font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        var headerObject = new GameObject("TerminalHeader", typeof(RectTransform), typeof(Text));
        headerObject.transform.SetParent(terminalMessagePanel.transform, false);
        Text header = headerObject.GetComponent<Text>();
        header.font = font;
        header.fontSize = 14;
        header.fontStyle = FontStyle.Bold;
        header.color = new Color(0.85f, 0.92f, 0.96f, 1f);
        header.text = "NULL-13 // REGISTRO DEL SISTEMA";
        header.raycastTarget = false;
        RectTransform headerRect = header.rectTransform;
        headerRect.anchorMin = new Vector2(0f, 1f);
        headerRect.anchorMax = new Vector2(1f, 1f);
        headerRect.pivot = new Vector2(0f, 1f);
        headerRect.offsetMin = new Vector2(12f, -26f);
        headerRect.offsetMax = new Vector2(-12f, -8f);

        var messageObject = new GameObject("TerminalMessage", typeof(RectTransform), typeof(Text));
        messageObject.transform.SetParent(terminalMessagePanel.transform, false);
        terminalMessageText = messageObject.GetComponent<Text>();
        terminalMessageText.font = font;
        terminalMessageText.fontSize = 20;
        terminalMessageText.color = new Color(0.95f, 0.97f, 1f, 1f);
        terminalMessageText.alignment = TextAnchor.UpperLeft;
        terminalMessageText.horizontalOverflow = HorizontalWrapMode.Wrap;
        terminalMessageText.verticalOverflow = VerticalWrapMode.Overflow;
        terminalMessageText.raycastTarget = false;
        RectTransform messageRect = terminalMessageText.rectTransform;
        messageRect.anchorMin = Vector2.zero;
        messageRect.anchorMax = Vector2.one;
        messageRect.offsetMin = new Vector2(12f, 10f);
        messageRect.offsetMax = new Vector2(-12f, -30f);
        terminalMessagePanel.SetActive(false);
        ApplyTerminalMessageStyle();
    }

    private void ApplyTerminalMessageStyle()
    {
        if (terminalMessagePanel != null)
        {
            var bg = terminalMessagePanel.GetComponent<Image>();
            if (bg != null) bg.color = new Color(0.02f, 0.04f, 0.06f, 0.88f);
        }
        if (terminalMessageText != null)
            terminalMessageText.color = new Color(0.95f, 0.97f, 1f, 1f);
        if (terminalMessagePanel != null)
        {
            var header = terminalMessagePanel.transform.Find("TerminalHeader");
            var ht = header != null ? header.GetComponent<Text>() : null;
            if (ht != null) ht.color = new Color(0.85f, 0.92f, 0.96f, 1f);
        }
    }

    public bool ShowIntroBriefing()
    {
        if (!EnsureIntroBriefingUI())
        {
            Debug.LogError("[UIManager] Cannot show the intro briefing because no Canvas is available.", this);
            return false;
        }

        introBriefingPage = 0;
        introBriefingActive = true;
        introBriefingPanel.SetActive(true);
        introBriefingPanel.transform.SetAsLastSibling();
        RefreshIntroBriefingPage();
        Time.timeScale = 0f;
        return true;
    }

    private bool EnsureIntroBriefingUI()
    {
        if (introBriefingPanel != null)
            return true;

        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas == null)
            canvas = FindAnyObjectByType<Canvas>();
        if (canvas == null)
            return false;

        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (font == null)
            font = Resources.GetBuiltinResource<Font>("Arial.ttf");

        introBriefingPanel = new GameObject("IntroBriefingModal", typeof(RectTransform), typeof(Image));
        introBriefingPanel.transform.SetParent(canvas.transform, false);
        Image overlay = introBriefingPanel.GetComponent<Image>();
        overlay.color = new Color(0.005f, 0.012f, 0.02f, 0.9f);
        overlay.raycastTarget = true;
        StretchToParent(introBriefingPanel.GetComponent<RectTransform>());

        GameObject card = new GameObject("BriefingCard", typeof(RectTransform), typeof(Image));
        card.transform.SetParent(introBriefingPanel.transform, false);
        card.GetComponent<Image>().color = new Color(0.025f, 0.055f, 0.075f, 0.98f);
        RectTransform cardRect = card.GetComponent<RectTransform>();
        cardRect.anchorMin = cardRect.anchorMax = new Vector2(0.5f, 0.5f);
        cardRect.sizeDelta = new Vector2(900f, 560f);

        introBriefingTitle = CreateBriefingText(card.transform, "Title", font, 30, FontStyle.Bold,
            new Color(0.3f, 0.95f, 1f), TextAnchor.MiddleCenter);
        SetBriefingRect(introBriefingTitle.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f),
            new Vector2(0f, 1f), new Vector2(30f, -72f), new Vector2(-30f, -20f));

        introBriefingArtwork = new GameObject("Artwork", typeof(RectTransform), typeof(Image))
            .GetComponent<Image>();
        introBriefingArtwork.transform.SetParent(card.transform, false);
        introBriefingArtwork.preserveAspect = true;
        introBriefingArtwork.raycastTarget = false;
        RectTransform artworkRect = introBriefingArtwork.rectTransform;
        artworkRect.anchorMin = artworkRect.anchorMax = new Vector2(0.5f, 0.5f);
        artworkRect.anchoredPosition = new Vector2(0f, 56f);
        artworkRect.sizeDelta = new Vector2(150f, 150f);

        introBriefingArtworkLabel = CreateBriefingText(card.transform, "ArtworkLabel", font, 15, FontStyle.Bold,
            new Color(1f, 0.35f, 0.8f), TextAnchor.MiddleCenter);
        SetBriefingRect(introBriefingArtworkLabel.rectTransform, new Vector2(0.1f, 0.5f),
            new Vector2(0.9f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -40f), new Vector2(0f, -4f));

        introBriefingBody = CreateBriefingText(card.transform, "Body", font, 20, FontStyle.Normal,
            Color.white, TextAnchor.MiddleCenter);
        introBriefingBody.horizontalOverflow = HorizontalWrapMode.Wrap;
        introBriefingBody.verticalOverflow = VerticalWrapMode.Overflow;
        SetBriefingRect(introBriefingBody.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0.5f),
            new Vector2(0f, 0f), new Vector2(40f, 108f), new Vector2(-40f, -66f));

        introBriefingProgress = CreateBriefingText(card.transform, "Progress", font, 15, FontStyle.Normal,
            new Color(0.55f, 0.75f, 0.8f), TextAnchor.MiddleCenter);
        SetBriefingRect(introBriefingProgress.rectTransform, new Vector2(0.35f, 0f),
            new Vector2(0.65f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 68f), new Vector2(0f, 96f));

        introBriefingPreviousButton = CreateBriefingButton(card.transform, "Previous", "ANTERIOR", font);
        SetBriefingRect(introBriefingPreviousButton.GetComponent<RectTransform>(),
            new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f),
            new Vector2(32f, 24f), new Vector2(196f, 72f));
        introBriefingPreviousButton.onClick.AddListener(PreviousIntroBriefingPage);

        introBriefingContinueButton = CreateBriefingButton(card.transform, "Continue", "CONTINUAR [ENTER]", font);
        SetBriefingRect(introBriefingContinueButton.GetComponent<RectTransform>(),
            new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f),
            new Vector2(-272f, 24f), new Vector2(-32f, 72f));
        introBriefingContinueButton.onClick.AddListener(AdvanceIntroBriefing);

        introBriefingPanel.SetActive(false);
        return true;
    }

    private static Text CreateBriefingText(
        Transform parent,
        string objectName,
        Font font,
        int fontSize,
        FontStyle style,
        Color color,
        TextAnchor alignment)
    {
        GameObject textObject = new GameObject(objectName, typeof(RectTransform), typeof(Text));
        textObject.transform.SetParent(parent, false);
        Text text = textObject.GetComponent<Text>();
        text.font = font;
        text.fontSize = fontSize;
        text.fontStyle = style;
        text.color = color;
        text.alignment = alignment;
        text.raycastTarget = false;
        return text;
    }

    private static Button CreateBriefingButton(Transform parent, string objectName, string label, Font font)
    {
        GameObject buttonObject = new GameObject(objectName, typeof(RectTransform), typeof(Image), typeof(Button));
        buttonObject.transform.SetParent(parent, false);
        Image buttonImage = buttonObject.GetComponent<Image>();
        buttonImage.color = new Color(0.08f, 0.3f, 0.36f, 1f);
        Button button = buttonObject.GetComponent<Button>();
        button.targetGraphic = buttonImage;

        Text labelText = CreateBriefingText(buttonObject.transform, "Label", font, 17, FontStyle.Bold,
            Color.white, TextAnchor.MiddleCenter);
        StretchToParent(labelText.rectTransform);
        labelText.text = label;
        return button;
    }

    private void RefreshIntroBriefingPage()
    {
        introBriefingTitle.text = IntroBriefingTitles[introBriefingPage];
        introBriefingBody.text = IntroBriefingBodies[introBriefingPage];
        introBriefingProgress.text = $"{introBriefingPage + 1} / {IntroBriefingTitles.Length}";
        introBriefingArtworkLabel.text = IntroBriefingArtworkLabels[introBriefingPage];
        introBriefingArtwork.sprite = FindBriefingArtwork(IntroBriefingArtworkNames[introBriefingPage]);
        introBriefingArtwork.color = introBriefingArtwork.sprite == null
            ? new[] { new Color(1f, 0.05f, 0.72f), new Color(0.2f, 0.85f, 1f),
                new Color(1f, 0.35f, 0.15f), new Color(0.25f, 1f, 0.55f) }[introBriefingPage]
            : Color.white;
        introBriefingPreviousButton.interactable = introBriefingPage > 0;
        introBriefingContinueButton.GetComponentInChildren<Text>().text =
            introBriefingPage == IntroBriefingTitles.Length - 1 ? "INICIAR [ENTER]" : "CONTINUAR [ENTER]";
    }

    private static Sprite FindBriefingArtwork(string objectNamePrefix)
    {
        SpriteRenderer[] renderers = FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include);
        foreach (SpriteRenderer renderer in renderers)
        {
            if (renderer == null || renderer.sprite == null)
                continue;
            string objectName = renderer.gameObject.name;
            bool matches = objectNamePrefix == "KeyFragment"
                ? objectName.Contains("KeyFragment") || objectName.Contains("BossKey")
                : objectNamePrefix == "Enemy"
                    ? objectName.Contains("Enemy") || renderer.GetComponentInParent<EnemyAI>() != null
                    : objectNamePrefix == "Medkit"
                        ? objectName.Contains("Medkit") || objectName.Contains("HealthPack") ||
                            objectName.Contains("Prop_Energy")
                        : objectName.Contains("WeaponHolder");
            if (matches)
                return renderer.sprite;
        }
        return null;
    }

    private void PreviousIntroBriefingPage()
    {
        if (introBriefingPage <= 0) return;
        introBriefingPage--;
        RefreshIntroBriefingPage();
    }

    private void AdvanceIntroBriefing()
    {
        if (!introBriefingActive) return;
        if (introBriefingPage < IntroBriefingTitles.Length - 1)
        {
            introBriefingPage++;
            RefreshIntroBriefingPage();
            return;
        }

        introBriefingActive = false;
        introBriefingPanel.SetActive(false);
        if (gameManager == null)
            gameManager = GameManager.Instance;
        if (gameManager != null)
            gameManager.TransitionToState(GameState.Playing);
        else
            Debug.LogError("[UIManager] GameManager is missing; the intro briefing cannot resume gameplay.", this);
    }

    private static void StretchToParent(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private static void SetBriefingRect(
        RectTransform rect,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Vector2 pivot,
        Vector2 offsetMin,
        Vector2 offsetMax)
    {
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = pivot;
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;
    }

    public void ShowVoiceMessage(string message, float duration = 4f)
    {
        if (string.IsNullOrWhiteSpace(message)) return;
        EnsureVoiceUI();
        EnsureVoiceConsoleVisuals();
        if (voiceText == null)
        {
            Debug.Log("[LA VOZ] " + message);
            return;
        }

        voiceLines.Add(">> " + message);
        while (voiceLines.Count > Mathf.Max(1, voiceMaxLines))
            voiceLines.RemoveAt(0);

        string history = voiceLines.Count > 1
            ? string.Join("\n", voiceLines.GetRange(0, voiceLines.Count - 1)) + "\n"
            : string.Empty;
        string linePrefix = ">> ";
        voiceText.text = history + linePrefix;
        if (voiceCanvasGroup != null) voiceCanvasGroup.alpha = 1f;
        else
        {
            var c = voiceText.color;
            c.a = 1f;
            voiceText.color = c;
        }

        if (voiceStatusText != null) voiceStatusText.text = "RECIBIENDO";
        if (voiceSignalLed != null) voiceSignalLed.color = new Color(0.45f, 1f, 0.52f, 1f);
        AudioManager.Instance?.PlayVoiceTerminalReceive();

        if (voiceTypingRoutine != null) StopCoroutine(voiceTypingRoutine);
        voiceTypingRoutine = StartCoroutine(VoiceTypeRoutine(history + linePrefix, message));

        if (voiceRoutine != null) StopCoroutine(voiceRoutine);
        float typeDuration = message.Length * Mathf.Max(0.001f, voiceCharacterInterval);
        voiceRoutine = StartCoroutine(VoiceFadeRoutine(duration + typeDuration));
    }

    private void EnsureVoiceUI()
    {
        if (voiceText == null)
        {
            var existing = GameObject.Find("VoiceConsoleText");
            if (existing != null)
            {
                voiceText = existing.GetComponent<Text>();
                voiceCanvasGroup = existing.GetComponent<CanvasGroup>();
            }
        }

        if (voiceText == null)
        {
            var canvas = GetComponentInParent<Canvas>();
            if (canvas == null) return;

            var panel = new GameObject("VoiceConsolePanel", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
            panel.transform.SetParent(canvas.transform, false);
            var img = panel.GetComponent<Image>();
            img.color = new Color(0.008f, 0.02f, 0.014f, 0.94f);
            img.raycastTarget = false;
            var panelRt = panel.GetComponent<RectTransform>();
            panelRt.anchorMin = new Vector2(0f, 0f);
            panelRt.anchorMax = new Vector2(0f, 0f);
            panelRt.pivot = new Vector2(0f, 0f);
            panelRt.anchoredPosition = new Vector2(40f, 40f);
            panelRt.sizeDelta = new Vector2(900f, 150f);
            voiceCanvasGroup = panel.GetComponent<CanvasGroup>();
            voiceCanvasGroup.alpha = 0f;
            voiceCanvasGroup.blocksRaycasts = false;
            voiceCanvasGroup.interactable = false;

            var textGO = new GameObject("VoiceConsoleText", typeof(RectTransform), typeof(Text));
            textGO.transform.SetParent(panel.transform, false);
            voiceText = textGO.GetComponent<Text>();
            voiceText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (voiceText.font == null) voiceText.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            voiceText.fontSize = 24;
            voiceText.alignment = TextAnchor.LowerLeft;
            voiceText.color = new Color(0.2f, 1f, 0.35f, 1f);
            voiceText.raycastTarget = false;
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

    private void EnsureVoiceConsoleVisuals()
    {
        if (voiceText == null) return;

        if (voiceCanvasGroup == null)
            voiceCanvasGroup = voiceText.GetComponentInParent<CanvasGroup>();

        Transform panel = voiceCanvasGroup != null ? voiceCanvasGroup.transform : voiceText.transform.parent;
        if (panel == null) return;

        if (voiceCanvasGroup != null)
        {
            voiceCanvasGroup.blocksRaycasts = false;
            voiceCanvasGroup.interactable = false;
        }

        var panelImage = panel.GetComponent<Image>();
        if (panelImage != null)
        {
            panelImage.color = new Color(0.004f, 0.022f, 0.012f, 0.96f);
            panelImage.raycastTarget = false;
            var outline = panelImage.GetComponent<Outline>();
            if (outline == null) outline = panelImage.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.25f, 1f, 0.45f, 1f);
            outline.effectDistance = new Vector2(2f, -2f);
            outline.useGraphicAlpha = true;
        }

        var header = GetOrCreateVoiceChild(panel, "VoiceHeader", typeof(RectTransform), typeof(Image));
        var headerImage = header.GetComponent<Image>();
        headerImage.color = new Color(0.01f, 0.12f, 0.05f, 0.98f);
        headerImage.raycastTarget = false;
        var headerRect = header.GetComponent<RectTransform>();
        headerRect.anchorMin = new Vector2(0f, 1f);
        headerRect.anchorMax = new Vector2(1f, 1f);
        headerRect.pivot = new Vector2(0.5f, 1f);
        headerRect.anchoredPosition = Vector2.zero;
        headerRect.sizeDelta = new Vector2(0f, 32f);

        var titleObject = GetOrCreateVoiceChild(header.transform, "VoiceHeaderTitle", typeof(RectTransform), typeof(Text));
        voiceHeaderText = titleObject.GetComponent<Text>();
        ConfigureVoiceLabel(voiceHeaderText, "LA VOZ  //  ENLACE DE TERMINAL", 15, FontStyle.Bold, TextAnchor.MiddleLeft, new Color(0.55f, 1f, 0.62f, 1f));
        var titleRect = voiceHeaderText.rectTransform;
        titleRect.anchorMin = Vector2.zero;
        titleRect.anchorMax = Vector2.one;
        titleRect.offsetMin = new Vector2(12f, 0f);
        titleRect.offsetMax = new Vector2(-104f, 0f);

        var statusObject = GetOrCreateVoiceChild(header.transform, "VoiceStatus", typeof(RectTransform), typeof(Text));
        voiceStatusText = statusObject.GetComponent<Text>();
        ConfigureVoiceLabel(voiceStatusText, "EN LÍNEA", 10, FontStyle.Bold, TextAnchor.MiddleRight, new Color(0.5f, 1f, 0.55f, 1f));
        var statusRect = voiceStatusText.rectTransform;
        statusRect.anchorMin = new Vector2(1f, 0f);
        statusRect.anchorMax = new Vector2(1f, 1f);
        statusRect.pivot = new Vector2(1f, 0.5f);
        statusRect.anchoredPosition = new Vector2(-20f, 0f);
        statusRect.sizeDelta = new Vector2(70f, 0f);

        var ledObject = GetOrCreateVoiceChild(header.transform, "VoiceSignalLED", typeof(RectTransform), typeof(Image));
        voiceSignalLed = ledObject.GetComponent<Image>();
        voiceSignalLed.color = new Color(0.2f, 0.9f, 0.32f, 1f);
        voiceSignalLed.raycastTarget = false;
        var ledRect = voiceSignalLed.rectTransform;
        ledRect.anchorMin = new Vector2(1f, 0.5f);
        ledRect.anchorMax = new Vector2(1f, 0.5f);
        ledRect.pivot = new Vector2(0.5f, 0.5f);
        ledRect.anchoredPosition = new Vector2(-98f, 0f);
        ledRect.sizeDelta = new Vector2(7f, 7f);

        var scanlineObject = GetOrCreateVoiceChild(panel, "VoiceScanline", typeof(RectTransform), typeof(Image));
        var scanlineImage = scanlineObject.GetComponent<Image>();
        scanlineImage.color = new Color(0.22f, 1f, 0.45f, 0.24f);
        scanlineImage.raycastTarget = false;
        var scanlineRect = scanlineImage.rectTransform;
        scanlineRect.anchorMin = new Vector2(0f, 1f);
        scanlineRect.anchorMax = new Vector2(1f, 1f);
        scanlineRect.pivot = new Vector2(0.5f, 1f);
        scanlineRect.anchoredPosition = new Vector2(0f, -34f);
        scanlineRect.sizeDelta = new Vector2(0f, 1f);

        voiceText.fontSize = Mathf.Clamp(voiceText.fontSize, 20, 26);
        voiceText.fontStyle = FontStyle.Normal;
        voiceText.alignment = TextAnchor.UpperLeft;
        voiceText.color = new Color(0.55f, 1f, 0.65f, 1f);
        voiceText.raycastTarget = false;
        voiceText.supportRichText = false;
        voiceText.horizontalOverflow = HorizontalWrapMode.Wrap;
        voiceText.verticalOverflow = VerticalWrapMode.Overflow;
        var bodyRect = voiceText.rectTransform;
        bodyRect.anchorMin = Vector2.zero;
        bodyRect.anchorMax = Vector2.one;
        bodyRect.offsetMin = new Vector2(14f, 9f);
        bodyRect.offsetMax = new Vector2(-14f, -38f);
        voiceText.transform.SetAsLastSibling();
    }

    private static GameObject GetOrCreateVoiceChild(Transform parent, string childName, params System.Type[] components)
    {
        Transform existing = parent.Find(childName);
        if (existing != null) return existing.gameObject;

        var child = new GameObject(childName, components);
        child.transform.SetParent(parent, false);
        return child;
    }

    private static void ConfigureVoiceLabel(Text label, string text, int fontSize, FontStyle fontStyle, TextAnchor alignment, Color color)
    {
        if (label == null) return;
        if (label.font == null)
        {
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (label.font == null) label.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        }

        label.text = text;
        label.fontSize = fontSize;
        label.fontStyle = fontStyle;
        label.alignment = alignment;
        label.color = color;
        label.raycastTarget = false;
        label.horizontalOverflow = HorizontalWrapMode.Overflow;
        label.verticalOverflow = VerticalWrapMode.Overflow;
    }

    private IEnumerator VoiceTypeRoutine(string prefix, string message)
    {
        var visible = new StringBuilder(prefix);
        voiceText.text = prefix + "▌";
        int soundEvery = Mathf.Max(1, voiceTypingSoundEveryCharacters);
        float characterDelay = Mathf.Max(0.001f, voiceCharacterInterval);

        for (int i = 0; i < message.Length; i++)
        {
            if (voiceText == null) break;
            visible.Append(message[i]);
            voiceText.text = visible.ToString() + (i < message.Length - 1 ? "▌" : string.Empty);

            if (i > 0 && i % soundEvery == 0)
                AudioManager.Instance?.PlayVoiceTerminalTick();

            if (i < message.Length - 1)
                yield return new WaitForSecondsRealtime(characterDelay);
        }

        if (voiceText != null) voiceText.text = visible.ToString();
        if (voiceStatusText != null) voiceStatusText.text = "EN LÍNEA";
        voiceTypingRoutine = null;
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
        if (show) { EnsureGameplayHUD(); EnsurePauseUI(); }
        if (gameplayHudPanel != null) gameplayHudPanel.SetActive(show);
        if (healthBarImage != null && healthBarImage.transform != null) healthBarImage.gameObject.SetActive(show);
        if (healthText != null) healthText.gameObject.SetActive(show);
        if (rebootsText != null) rebootsText.gameObject.SetActive(show);
        if (scoreText != null) scoreText.gameObject.SetActive(show);
        if (keysText != null) keysText.gameObject.SetActive(show);
        if (weaponText != null) weaponText.gameObject.SetActive(show);
        if (pauseButton != null) pauseButton.gameObject.SetActive(show);
        if (!show && pauseMenuPanel != null) pauseMenuPanel.SetActive(false);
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
    public void ShowPauseMenu(bool show)
    {
        EnsurePauseUI();
        if (pauseMenuPanel != null) pauseMenuPanel.SetActive(show);
        if (pauseButton != null)
        {
            var txt = pauseButton.GetComponentInChildren<Text>();
            if (txt != null) txt.text = show ? "PLAY" : "PAUSA";
        }
    }

    private void EnsurePauseUI()
    {
        var canvas = GetComponentInParent<Canvas>();
        if (canvas == null) return;
        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (font == null) font = Resources.GetBuiltinResource<Font>("Arial.ttf");

        if (pauseButton == null)
        {
            var existingBtn = canvas.transform.Find("PauseButton");
            if (existingBtn != null) pauseButton = existingBtn.GetComponent<Button>();
        }
        if (pauseButton == null)
        {
            var btnGo = new GameObject("PauseButton", typeof(RectTransform), typeof(Image), typeof(Button));
            btnGo.transform.SetParent(canvas.transform, false);
            var img = btnGo.GetComponent<Image>();
            img.color = new Color(0.08f, 0.16f, 0.22f, 0.9f);
            pauseButton = btnGo.GetComponent<Button>();
            pauseButton.targetGraphic = img;
            var rt = btnGo.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(1f, 1f); rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(1f, 1f);
            rt.anchoredPosition = new Vector2(-24f, -24f);
            rt.sizeDelta = new Vector2(120f, 44f);
            var txtGo = new GameObject("Text", typeof(RectTransform), typeof(Text));
            txtGo.transform.SetParent(btnGo.transform, false);
            var txt = txtGo.GetComponent<Text>();
            txt.font = font; txt.fontSize = 20; txt.fontStyle = FontStyle.Bold;
            txt.alignment = TextAnchor.MiddleCenter; txt.color = Color.white; txt.text = "PAUSA";
            var trt = txt.rectTransform; trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one; trt.offsetMin = Vector2.zero; trt.offsetMax = Vector2.zero;
            pauseButton.onClick.AddListener(() => {
                var gm = GameManager.Instance != null ? GameManager.Instance : gameManager;
                gm?.TogglePause();
            });
        }

        if (pauseMenuPanel == null)
        {
            var existing = canvas.transform.Find("PauseMenuPanel");
            if (existing != null) pauseMenuPanel = existing.gameObject;
        }
        if (pauseMenuPanel == null)
        {
            pauseMenuPanel = new GameObject("PauseMenuPanel", typeof(RectTransform), typeof(Image));
            pauseMenuPanel.transform.SetParent(canvas.transform, false);
            var bg = pauseMenuPanel.GetComponent<Image>();
            bg.color = new Color(0f, 0f, 0f, 0.55f);
            bg.raycastTarget = true;
            var rt = pauseMenuPanel.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;

            var labelGo = new GameObject("PauseLabel", typeof(RectTransform), typeof(Text));
            labelGo.transform.SetParent(pauseMenuPanel.transform, false);
            var label = labelGo.GetComponent<Text>();
            label.font = font; label.fontSize = 42; label.fontStyle = FontStyle.Bold;
            label.alignment = TextAnchor.MiddleCenter; label.color = Color.white; label.text = "PAUSA";
            var lrt = label.rectTransform;
            lrt.anchorMin = new Vector2(0.3f, 0.55f); lrt.anchorMax = new Vector2(0.7f, 0.7f); lrt.offsetMin = Vector2.zero; lrt.offsetMax = Vector2.zero;

            var resumeGo = new GameObject("ResumeButton", typeof(RectTransform), typeof(Image), typeof(Button));
            resumeGo.transform.SetParent(pauseMenuPanel.transform, false);
            var rimg = resumeGo.GetComponent<Image>(); rimg.color = new Color(0.12f, 0.35f, 0.45f, 0.95f);
            var rbtn = resumeGo.GetComponent<Button>(); rbtn.targetGraphic = rimg;
            var rrt = resumeGo.GetComponent<RectTransform>();
            rrt.anchorMin = new Vector2(0.5f, 0.42f); rrt.anchorMax = new Vector2(0.5f, 0.42f); rrt.pivot = new Vector2(0.5f, 0.5f);
            rrt.sizeDelta = new Vector2(220f, 52f);
            var rtxtGo = new GameObject("Text", typeof(RectTransform), typeof(Text));
            rtxtGo.transform.SetParent(resumeGo.transform, false);
            var rtxt = rtxtGo.GetComponent<Text>(); rtxt.font = font; rtxt.fontSize = 24; rtxt.fontStyle = FontStyle.Bold;
            rtxt.alignment = TextAnchor.MiddleCenter; rtxt.color = Color.white; rtxt.text = "PLAY";
            var rtrt = rtxtGo.GetComponent<RectTransform>(); rtrt.anchorMin = Vector2.zero; rtrt.anchorMax = Vector2.one; rtrt.offsetMin = Vector2.zero; rtrt.offsetMax = Vector2.zero;
            rbtn.onClick.AddListener(() => { var gm = GameManager.Instance != null ? GameManager.Instance : gameManager; gm?.ResumePause(); });
            pauseMenuPanel.SetActive(false);
        }
    }

    public void ShowTerminalMenu(bool show)
    {
        if (terminalMenuPanel != null)
        {
            terminalMenuPanel.SetActive(show);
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
        if (damageVignetteGroup != null)
        {
            if (damageFlashRoutine != null)
            {
                StopCoroutine(damageFlashRoutine);
                damageFlashRoutine = null;
            }

            if (!isActiveAndEnabled)
            {
                damageVignetteGroup.alpha = 0f;
                damageVignetteGroup.blocksRaycasts = false;
            }
            else
            {
                damageVignetteGroup.blocksRaycasts = false;
                damageFlashRoutine = StartCoroutine(DamageFlashRoutine());
            }
        }

        if (healthBarFlashRoutine != null)
        {
            StopCoroutine(healthBarFlashRoutine);
            healthBarFlashRoutine = null;
        }
        if (isActiveAndEnabled)
            healthBarFlashRoutine = StartCoroutine(HealthBarFlashRoutine());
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

    private IEnumerator HealthBarFlashRoutine()
    {
        Image fill = healthBarFill != null ? healthBarFill : healthBarImage;
        if (fill == null) { healthBarFlashRoutine = null; yield break; }
        fill.color = Color.white;
        yield return new WaitForSecondsRealtime(0.08f);
        fill.color = new Color(1f, 0.15f, 0.15f, 1f);
        yield return new WaitForSecondsRealtime(0.12f);
        UpdateHealthUI(lastKnownHealthPct);
        healthBarFlashRoutine = null;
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
            gameManager.OnKeysChanged -= UpdateKeysUI;
            gameManager.OnBossKeyChanged -= HandleBossKeyChangedUI;
            gameManager.OnSecretKeyChanged -= HandleSecretKeyChangedUI;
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
