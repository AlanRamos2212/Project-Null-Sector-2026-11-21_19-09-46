using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections.Generic;

/// <summary>
/// GameManager persistente con Machine de Estados para controlar el flujo del juego.
/// Sigue el Single Responsibility Principle: solo coordina estados, no maneja lógica de jugador ni combate.
/// </summary>
public enum GameState
{
    Playing,           // Habilita PlayerInput, físicas, IA responden normalmente
    CriticalHardware,  // Variante de Playing: HP < 30%, activa shader CRT, reduce speed
    TerminalMenu,      // Time.timeScale = 0, bloquea movimiento/IA, activa Canvas de Placa Base
    Cutscene,          // Bloquea PlayerInput, Cinemachine sigue Waypoints, activa DialogueManager
    GameOver           // Animación colapso androide, carga último punto de guardado (Fade)
}

public class GameManager : MonoBehaviour
{
    // Singleton
    public static GameManager Instance { get; private set; }

    // Estado actual del juego
    public GameState CurrentState { get; private set; } = GameState.Playing;

    // Referencias a sistemas principales (asignados en Inspector o encontrados al inicio)
    public PlayerController playerController;
    public HealthSystem healthSystem;
    // SaveSystem no es MonoBehaviour: se crea por código, no se asigna en Inspector.
    public SaveSystem saveSystem;
    public UIManager uiManager;

    // Flag para controlar si el GameManager ya inició
    private bool hasInitialized = false;
    private int score = 0;
    public int Score => score;

    private void Awake()
    {
        // Singleton pattern
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void Start()
    {
        if (hasInitialized) return;
        hasInitialized = true;

        // Asegurarse de que no haya múltiples GameManagers en escenas reload
        // (El DontDestroyOnLoad asegura que haya uno solo persistente)

        // Asegurar que el sistema de guardado exista (no es MonoBehaviour, no va en Inspector)
        if (saveSystem == null)
            saveSystem = new SaveSystem();

        // Inicializar en estado Playing
        TransitionToState(GameState.Playing);

        // Suscribirse a eventos críticos
        if (healthSystem != null)
        {
            healthSystem.OnCriticalStateEnter += OnCriticalStateHandler;
            healthSystem.OnHealthChanged += OnHealthChangedHandler;
        }
    }

    private void OnEnable()
    {
        // Suscribir a cargas de escena para re-inicializar si es necesario
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // Re-vincular referencias de escena (el player/UI viven por escena).
        playerController = FindAnyObjectByType<PlayerController>();

        var newHealth = FindAnyObjectByType<HealthSystem>();
        if (newHealth != healthSystem)
        {
            if (healthSystem != null)
            {
                healthSystem.OnCriticalStateEnter -= OnCriticalStateHandler;
                healthSystem.OnHealthChanged -= OnHealthChangedHandler;
            }
            healthSystem = newHealth;
            if (healthSystem != null)
            {
                healthSystem.OnCriticalStateEnter += OnCriticalStateHandler;
                healthSystem.OnHealthChanged += OnHealthChangedHandler;
            }
        }

        uiManager = FindAnyObjectByType<UIManager>();
        Debug.Log($"[GameManager] Escena cargada: {scene.name}. Estado actual: {CurrentState}");
    }

    /// <summary>
    /// Transiciona a un nuevo estado del juego, desactivando el anterior y activando el nuevo.
    /// </summary>
    /// <param name="newState">El nuevo estado al que transitar.</param>
    public void TransitionToState(GameState newState)
    {
        // Desactivar características del estado anterior
        switch (CurrentState)
        {
            case GameState.TerminalMenu:
                Time.timeScale = 1f; // Reanudar el tiempo al salir del menú
                break;
            case GameState.Cutscene:
                // Restablecer control al jugador al final de la cinemática
                if (playerController != null)
                    playerController.enabled = true;
                break;
        }

        // Activar características del nuevo estado
        CurrentState = newState;

        switch (CurrentState)
        {
            case GameState.Playing:
                Time.timeScale = 1f;
                playerController?.EnableInput(true);
                healthSystem?.SetCriticalDebuff(false);
                uiManager?.ShowHUD(true);
                Debug.Log("[GameManager] Estado: Playing activado");
                break;

            case GameState.CriticalHardware:
                Time.timeScale = 1f;
                playerController?.EnableInput(true); // Aún pueden moverse, pero con debuff
                healthSystem?.SetCriticalDebuff(true); // Aplicar reducción de velocidad, shader CRT
                uiManager?.ShowHUD(true); // HP sigue visible, pero con efecto glitch
                Debug.Log("[GameManager] Estado: CriticalHardware activado (HP < 30%, speed ×0.7, shader CRT)");
                break;

            case GameState.TerminalMenu:
                Time.timeScale = 0f; // Pausar el juego
                playerController?.EnableInput(false);
                uiManager?.ShowHUD(false); // Ocultar HUD normal, mostrar menú de terminal
                uiManager?.ShowTerminalMenu(true);
                Debug.Log("[GameManager] Estado: TerminalMenu activado (juego pausado)");
                break;

            case GameState.Cutscene:
                Time.timeScale = 1f;
                playerController?.EnableInput(false); // Bloquear control del jugador
                uiManager?.ShowHUD(false);
                Debug.Log("[GameManager] Estado: Cutscene activado (control bloqueado)");
                break;

            case GameState.GameOver:
                Time.timeScale = 0f;
                uiManager?.ShowGameOver(true);
                Debug.Log("[GameManager] Estado: GameOver activado");
                // Aquí cargaría la última terminal guardada después de un delay
                // Invoke("LoadLastSave", 3f);
                break;
        }
    }

    /// <summary>
    /// Callback cuando la salud entra en estado crítico (<30%).
    /// </summary>
    private void OnCriticalStateHandler()
    {
        Debug.Log("[GameManager] Salud crítica detectada (<30% HP). Transición a CriticalHardware.");
        TransitionToState(GameState.CriticalHardware);
    }

    /// <summary>
    /// Callback cuando la salud cambia (para UI updates).
    /// </summary>
    /// <param name currentHealth">Porcentaje actual de salud (0-1).</param>
    private void OnHealthChangedHandler(float currentHealth)
    {
        // El UIManager actualizará la barra de HP
        uiManager?.UpdateHealthBar(currentHealth);

        // Si cruzamos el umbral del 30% hacia abajo, entrar a CriticalHardware
        if (currentHealth < 0.3f)
        {
            TransitionToState(GameState.CriticalHardware);
        }
        // Si sube por encima del 30% otra vez, volver a Playing
        else if (currentHealth >= 0.3f && CurrentState == GameState.CriticalHardware)
        {
            TransitionToState(GameState.Playing);
        }
    }

    /// <summary>
    /// Solicitar transición a TerminalMenu (usado cuando el jugador interactúa con una terminal).
    /// </summary>
    public void RequestTerminalMenu()
    {
        TransitionToState(GameState.TerminalMenu);
    }

    /// <summary>
    /// Solicitar transición a Cutscene (usado por triggers narrativos).
    /// </summary>
    /// <param name="waypoint">Waypoint al que debe seguir la cámara (opcional).</param>
    public void RequestCutscene(Transform waypoint = null)
    {
        if (waypoint != null && uiManager != null)
            uiManager.CinemachineTarget = waypoint; // Le decimos a la UI/Cinemachine a dónde mirar
        TransitionToState(GameState.Cutscene);
    }

    /// <summary>
    /// Solicitar GameOver (usado cuando HP llega a 0).
    /// </summary>
    public void AddScore(int amount)
    {
        score += amount;
        if (uiManager == null) uiManager = FindAnyObjectByType<UIManager>();
        uiManager?.UpdateScoreUI(score);
    }

    public void RequestGameOver()
    {
        TransitionToState(GameState.GameOver);
        // Después de la animación de colapso, cargar el último guardado
        Invoke("LoadLastSave", 3f);
    }

    /// <summary>
    /// Carga la última partida guardada.
    /// </summary>
    private void LoadLastSave()
    {
        if (saveSystem != null)
        {
            SaveData data = saveSystem.Load();
            if (data != null)
            {
                // Restaurar posición, HP, chips, etc.
                playerController?.RespawnAt(data.lastCheckpointPosition);
                healthSystem?.SetHealth(data.healthPercentage);
                // Recargar escena o continuar desde donde se guardó
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            }
        }
        else
        {
            // Si no hay sistema de guardado, reiniciar desde el principio
            Debug.LogWarning("[GameManager] No hay SaveSystem para cargar la partida. Reiniciando escena.");
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }
}