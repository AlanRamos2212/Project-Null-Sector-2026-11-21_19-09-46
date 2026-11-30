using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// MenuManager controla la lÃ³gica del MenÃº Principal (01_MainMenu).
/// Gestiona la navegaciÃ³n entre opciones: Nueva Partida, Cargar, ConfiguraciÃ³n y Salir.
/// </summary>
public class MenuManager : MonoBehaviour
{
    [Header("Referencias UI")]
    [Tooltip("Canvas del menÃº principal")]
    [SerializeField] private Canvas mainCanvas;

    [Tooltip("BotÃ³n Nueva Partida")]
    [SerializeField] private Button newGameButton;

    [Tooltip("BotÃ³n Cargar Partida")]
    [SerializeField] private Button loadGameButton;

    [Tooltip("BotÃ³n ConfiguraciÃ³n")]
    [SerializeField] private Button settingsButton;

    [Tooltip("BotÃ³n Salir")]
    [SerializeField] private Button quitButton;

    private void Awake()
    {
        // Asegurarse de que el Canvas persista o se configura correctamente
        if (mainCanvas != null)
        {
            DontDestroyOnLoad(mainCanvas.gameObject);
        }

        // Suscribir eventos de los botones
        if (newGameButton != null)
            newGameButton.onClick.AddListener(OnNewGame);

        if (loadGameButton != null)
            loadGameButton.onClick.AddListener(OnLoadGame);

        if (settingsButton != null)
            settingsButton.onClick.AddListener(OnSettings);

        if (quitButton != null)
            quitButton.onClick.AddListener(OnQuit);

        // Inicializar estado
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
    }

    /// <summary>
    /// Iniciar una nueva partida. Carga la escena del tutorial (Zona 0).
    /// </summary>
    public void OnNewGame()
    {
        Debug.Log("[Menu] Nueva partida seleccionada.");
        // AquÃ­ se podrÃ­a pedir nombre de jugador, etc.
        // Cargar escena 02_SubnivelesCorp (tutorial/whitebox)
        SceneManager.LoadScene("02_SubnivelesCorp");
    }

    /// <summary>
    /// Cargar partida guardada. Verifica si existe archivo de guardado.
    /// </summary>
    public void OnLoadGame()
    {
        Debug.Log("[Menu] Cargar partida seleccionada.");

        // Verificar si hay save file
        // SaveSystem saveSys = FindAnyObjectByType<SaveSystem>();
        // if (saveSys.HasSaveFile())
        // {
        //     SceneManager.LoadScene(3); // Escena donde comienza el jugador cargado
        // }
        // else
        // {
        //     Debug.Log("[Menu] No hay partidas guardadas.");
        //     // Mostrar mensaje al usuario
        // }
        
        // Por mientras, cargar escena del tutorial como placeholder
        SceneManager.LoadScene("02_SubnivelesCorp");
    }

    /// <summary>
    /// Abrir configuraciÃ³n (por ahora solo salida simple).
    /// </summary>
    public void OnSettings()
    {
        Debug.Log("[Menu] ConfiguraciÃ³n seleccionada.");
        // TODO: Implementar menÃº de configuraciÃ³n (controles, audio, video)
        // SceneManager.LoadScene("SettingsMenu");
    }

    /// <summary>
    /// Salir del juego.
    /// </summary>
    public void OnQuit()
    {
        Debug.Log("[Menu] Saliendo del juego...");
        Application.Quit();

        // En el editor de Unity, detener la reproducciÃ³n
        #if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
        #endif
    }

    /// <summary>
    /// Validar referencias en Inspector al iniciar.
    /// </summary>
    private void ValidateReferences()
    {
        if (mainCanvas == null) mainCanvas = GetComponentInChildren<Canvas>();
        if (newGameButton == null) newGameButton = GetComponentInChildren<Button>();
        // ... validaciones para los demÃ¡s botones
    }
}
