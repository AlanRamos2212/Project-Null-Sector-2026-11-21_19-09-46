using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

/// <summary>
/// MenuUI configura y gestiona la interfaz del Menú Principal (01_MainMenu).
/// Este script debe agregarse a un GameObject Canvas en la escena 01_MainMenu.
/// </summary>
public class MenuUI : MonoBehaviour
{
    [Header("Paneles y Elementos")]
    [Tooltip("Panel principal del menú")]
    [SerializeField] private GameObject mainMenuPanel;

    [Tooltip("Panel de carga (placeholder)")]
    [SerializeField] private GameObject loadPanel;

    [Tooltip("Panel de configuración (placeholder)")]
    [SerializeField] private GameObject settingsPanel;

    [Header("Botones")]
    [Tooltip("Botón Nueva Partida")]
    [SerializeField] private Button btnNewGame;

    [Tooltip("Botón Cargar")]
    [SerializeField] private Button btnLoadGame;

    [Tooltip("Botón Configuración")]
    [SerializeField] private Button btnSettings;

    [Tooltip("Botón Salir")]
    [SerializeField] private Button btnQuit;

    [Tooltip("Botón Volver desde Cargar")]
    [SerializeField] private Button btnBackFromLoad;

    [Tooltip("Botón Volver desde Configuración")]
    [SerializeField] private Button btnBackFromSettings;

    [Header("Flujo")]
    [Tooltip("Nombre de la escena a cargar al iniciar nueva partida")]
    [SerializeField] private string gameplaySceneName = "02_SubnivelesCorp";

    [Header("Texto del Título")]
    [Tooltip("Texto del título del juego")]
    [SerializeField] private Text txtTitle;

    private void Awake()
    {
        // Asegurarse de que el Canvas no se destruya al cambiar de escena
        // (El Bootstrapper ya maneja el GameManager, este es solo UI)
        Canvas canvas = GetComponent<Canvas>();
        if (canvas != null)
        {
            canvas.worldCamera = Camera.main;
        }

        // Configurar estado inicial
        if (mainMenuPanel != null)
            mainMenuPanel.SetActive(true);

        if (loadPanel != null)
            loadPanel.SetActive(false);

        if (settingsPanel != null)
            settingsPanel.SetActive(false);

        // Configurar puntero del mouse
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;

        // Suscribir eventos de los botones
        SetupButtonEvents();
    }

    private void SetupButtonEvents()
    {
        BindButton(btnNewGame, OnNewGameClicked);
        BindButton(btnLoadGame, OnLoadGameClicked);
        BindButton(btnSettings, OnSettingsClicked);
        BindButton(btnQuit, OnQuitClicked);
        BindButton(btnBackFromLoad, ShowMainMenu);
        BindButton(btnBackFromSettings, ShowMainMenu);
    }

    private void BindButton(Button button, UnityEngine.Events.UnityAction action)
    {
        if (button == null) return;

        button.onClick.RemoveAllListeners();
        button.onClick.AddListener(() => { AudioManager.Instance?.PlayUIClick(); action?.Invoke(); });
    }

    /// <summary>
    /// Vuelve al panel principal del menú.
    /// </summary>
    public void ShowMainMenu()
    {
        if (mainMenuPanel != null) mainMenuPanel.SetActive(true);
        if (loadPanel != null) loadPanel.SetActive(false);
        if (settingsPanel != null) settingsPanel.SetActive(false);
    }

    /// <summary>
    /// Se ejecuta cuando se hace clic en "Nueva Partida".
    /// </summary>
    private void OnNewGameClicked()
    {
        Debug.Log($"[Menú] Nueva partida seleccionada. Cargando escena: {gameplaySceneName}");
        GameManager gameManager = GameManager.Instance;
        if (gameManager == null)
        {
            Debug.LogError("[MenuUI] GameManager is missing; a new game cannot be initialized.");
            return;
        }

        if (!Application.CanStreamedLevelBeLoaded(gameplaySceneName))
        {
            Debug.LogWarning($"[MenuUI] La escena '{gameplaySceneName}' no está en Build Settings o no existe. Añádela en File > Build Settings.");
            return;
        }

        gameManager.StartNewGame(gameplaySceneName);
    }

    /// <summary>
    /// Se ejecuta cuando se hace clic en "Cargar Partida".
    /// </summary>
    private void OnLoadGameClicked()
    {
        Debug.Log("[Menú] Cargar partida seleccionada.");
        if (mainMenuPanel != null) mainMenuPanel.SetActive(false);
        if (loadPanel != null) loadPanel.SetActive(true);
        if (settingsPanel != null) settingsPanel.SetActive(false);
    }

    /// <summary>
    /// Se ejecuta cuando se hace clic en "Configuración".
    /// </summary>
    private void OnSettingsClicked()
    {
        Debug.Log("[Menú] Configuración seleccionada.");

        // Ocultar menú principal
        if (mainMenuPanel != null)
            mainMenuPanel.SetActive(false);

        // Mostrar panel de configuración
        if (settingsPanel != null)
            settingsPanel.SetActive(true);
    }

    /// <summary>
    /// Se ejecuta cuando se hace clic en "Salir".
    /// </summary>
    private void OnQuitClicked()
    {
        Debug.Log("[Menú] Saliendo del juego...");

        // En build final
        Application.Quit();

        // En editor de Unity
        #if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
        #endif
    }

    /// <summary>
    /// Validar que las referencias no sean nulas.
    /// </summary>
    private void ValidateReferences()
    {
        if (mainMenuPanel == null) Debug.LogWarning("[MenuUI] Falta referencia a mainMenuPanel");
        if (loadPanel == null) Debug.LogWarning("[MenuUI] Falta referencia a loadPanel");
        if (settingsPanel == null) Debug.LogWarning("[MenuUI] Falta referencia a settingsPanel");
        if (btnNewGame == null) Debug.LogWarning("[MenuUI] Falta referencia a btnNewGame");
        if (btnLoadGame == null) Debug.LogWarning("[MenuUI] Falta referencia a btnLoadGame");
        if (btnSettings == null) Debug.LogWarning("[MenuUI] Falta referencia a btnSettings");
        if (btnQuit == null) Debug.LogWarning("[MenuUI] Falta referencia a btnQuit");
        if (btnBackFromLoad == null) Debug.LogWarning("[MenuUI] Falta referencia a btnBackFromLoad");
        if (btnBackFromSettings == null) Debug.LogWarning("[MenuUI] Falta referencia a btnBackFromSettings");
        if (txtTitle == null) Debug.LogWarning("[MenuUI] Falta referencia a txtTitle");
    }
}