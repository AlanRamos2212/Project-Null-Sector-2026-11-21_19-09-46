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

    // Referencias a sistemas externos (asignadas por GameManager o FindObjectOfType)
    private HealthSystem healthSystem;
    private GameManager gameManager;

    // Estado interno
    private float lastHealthPercentage = 1f;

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
            gameManager = FindAnyObjectByType<GameManager>();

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

        // Inicializar UI desde el estado real del GameManager
        UpdateHealthUI(1f); // Empezar con HP lleno
        UpdateRebootsUI(gameManager != null ? gameManager.Reboots : 3);
        UpdateScoreUI(gameManager != null ? gameManager.Score : 0);
        UpdateWeaponUI(gameManager != null ? gameManager.CurrentWeaponName : "");
    }

    private void Start()
    {
        if (gameManager == null) gameManager = GameManager.Instance != null ? GameManager.Instance : FindAnyObjectByType<GameManager>();
        UpdateWeaponUI(gameManager != null ? gameManager.CurrentWeaponName : "");
    }

    /// <summary>
    /// Actualiza la barra de salud en la UI.
    /// </summary>
    /// <param name "percentage">Porcentaje de salud actual (0.0 a 1.0).</param>
    public void UpdateHealthUI(float percentage)
    {
        float pct = Mathf.Clamp01(percentage);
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
                rt.pivot = new Vector2(0, 1); rt.anchoredPosition = new Vector2(40, -82); rt.sizeDelta = new Vector2(420, 32);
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

    private void HideTutorialMessage()
    {
        if (tutorialText != null) tutorialText.gameObject.SetActive(false);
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
        if (gameOverPanel != null)
            gameOverPanel.SetActive(show);
    }

    /// <summary>
    /// Muestra u oculta la pantalla de victoria.
    /// </summary>
    public void ShowVictory(bool show)
    {
        if (victoryPanel != null)
            victoryPanel.SetActive(show);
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

    /// <summary>
    /// Limpieza de suscripciones al destruir el objeto.
    /// </summary>
    private void OnDestroy()
    {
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
}