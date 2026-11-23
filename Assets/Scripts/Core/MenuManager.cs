using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// MenuManager controla la lógica del Menú Principal (01_MainMenu).
/// Gestiona la navegación entre opciones: Nueva Partida, Cargar, Configuración y Salir.
/// </summary>
public class MenuManager : MonoBehaviour
{
    [Header("Referencias UI")]
    [Tooltip("Canvas del menú principal")]
    [SerializeField] private Canvas mainCanvas;

    [Tooltip("Botón Nueva Partida")]
    [SerializeField] private Button newGameButton;

    [Tooltip("Botón Cargar Partida")]
    [SerializeField] private Button loadGameButton;

    [Tooltip("Botón Configuración")]
    [SerializeField] private Button settingsButton;

    [Tooltip("Botón Salir")]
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
        // Aquí se podría pedir nombre de jugador, etc.
        // Cargar escena 02_SubnivelesCorp (tutorial/whitebox)
        SceneManager.LoadScene(2); // Asumimos que 02_SubnivelesCorp es el índice 2
    }

    /// <summary>
    /// Cargar partida guardada. Verifica si existe archivo de guardado.
    /// </summary>
    public void OnLoadGame()
    {
        Debug.Log("[Menu] Cargar partida seleccionada.");

        // Verificar si hay save file
        // SaveSystem saveSys = FindObjectOfType<SaveSystem>();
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
        SceneManager.LoadScene(2);
    }

    /// <summary>
    /// Abrir configuración (por ahora solo salida simple).
    /// </summary>
    public void OnSettings()
    {
        Debug.Log("[Menu] Configuración seleccionada.");
        // TODO: Implementar menú de configuración (controles, audio, video)
        // SceneManager.LoadScene("SettingsMenu");
    }

    /// <summary>
    /// Salir del juego.
    /// </summary>
    public void OnQuit()
    {
        Debug.Log("[Menu] Saliendo del juego...");
        Application.Quit();

        // En el editor de Unity, detener la reproducción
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
        // ... validaciones para los demás botones
    }
}