using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;
using System.Collections.Generic;
using System;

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
    GameOver,          // Animación colapso androide, carga último punto de guardado (Fade)
    Victory            // Objetivo completado: fin no-bucle del prototipo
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
    [System.NonSerialized] public SaveSystem saveSystem;
    public UIManager uiManager;

    // Flag para controlar si el GameManager ya inició
    private bool hasInitialized = false;
    private int score = 0;
    public int Score => score;
    public float CurrentHealthPercentage { get; private set; } = 1f;
    public string CurrentWeaponName { get; private set; } = "";
    public bool HasWeapon => !string.IsNullOrEmpty(CurrentWeaponName);
    public bool CurrentWeaponIsBurst { get; private set; }
    public int CurrentWeaponBurstCount { get; private set; } = 3;
    public float CurrentWeaponBurstInterval { get; private set; } = 0.08f;
    public Sprite CurrentWeaponSprite { get; private set; }
    public const int KeyFragmentCount = 5;
    private readonly HashSet<int> collectedKeys = new HashSet<int>();
    private readonly HashSet<string> collectedPickups = new HashSet<string>();
    private readonly HashSet<string> deadEnemies = new HashSet<string>();
    private readonly HashSet<string> completedWaveArenas = new HashSet<string>();
    public int CollectedKeyCount => collectedKeys.Count;
    public bool HasAllKeys => collectedKeys.Count == KeyFragmentCount;
    public bool HasSecretKey { get; private set; }
    public bool HasBossKey { get; private set; }
    public bool BossDefeated { get; private set; }

    // Eventos públicos para desacoplar UI de la lógica de partida.
    public event Action<int> OnScoreChanged;
    public event Action<int> OnRebootsChanged;
    public event Action<int> OnKeysChanged;
    public event Action<bool> OnBossKeyChanged;
    public event Action<bool> OnSecretKeyChanged;
    public event Action OnGameOver;
    public event Action OnVictory;

    [Header("Reinicios (vidas/intentos)")]
    [SerializeField] private int maxReboots = 3;
    [SerializeField] private string mainMenuSceneName = "01_MainMenu";
    [SerializeField, Min(0f)] private float gameOverToMenuDelay = 3f;
    private int reboots;
    private Vector2 lastCheckpointPosition;
    private Vector2 initialSpawnPosition;
    private bool hasCheckpoint;
    private bool hasShownVoice02;
    private bool isPausedByUser;
    public bool IsPaused => isPausedByUser;
    private bool preserveRunStateOnNextLoad;
    private bool resetRunStateOnNextLoad;
    private bool respawnAtInitialPositionOnNextDeath;
    private float pendingRoomHealthPercentage = 1f;
    private bool hasPendingRoomHealth;
    private Vector2 pendingRoomSpawnPosition;
    private bool hasPendingRoomSpawnPosition;
    private SaveData pendingLoadedSaveData;
    private string nextSpawnPointName;
    public int Reboots => reboots;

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

        // Inicializar intentos disponibles
        reboots = maxReboots;

        // Inicializar en estado Playing
        TransitionToState(GameState.Playing);

        // Suscribirse a eventos críticos
        if (healthSystem != null)
        {
            healthSystem.OnCriticalStateEnter += OnCriticalStateHandler;
            healthSystem.OnHealthChanged += OnHealthChangedHandler;
            healthSystem.OnDeath += HandlePlayerDeath;
        }

        PlayMusicForScene(SceneManager.GetActiveScene());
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

    private void OnDestroy()
    {
        if (healthSystem != null)
        {
            healthSystem.OnCriticalStateEnter -= OnCriticalStateHandler;
            healthSystem.OnHealthChanged -= OnHealthChangedHandler;
            healthSystem.OnDeath -= HandlePlayerDeath;
        }
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        Time.timeScale = 1f;

        bool preserveRunState = preserveRunStateOnNextLoad;
        bool resetRunState = resetRunStateOnNextLoad;
        bool restoreRoomHealth = preserveRunState && hasPendingRoomHealth;
        float roomHealthPercentage = pendingRoomHealthPercentage;
        bool restoreRoomSpawn = hasPendingRoomSpawnPosition;
        Vector2 roomSpawnPosition = pendingRoomSpawnPosition;
        preserveRunStateOnNextLoad = false;
        resetRunStateOnNextLoad = false;
        hasPendingRoomHealth = false;
        hasPendingRoomSpawnPosition = false;
        respawnAtInitialPositionOnNextDeath = false;
        if (resetRunState)
        {
            ResetRunState();
        }
        else if (!preserveRunState)
        {
            // Fresh loads/retries start clean; room portals keep the current run.
            reboots = maxReboots;
            score = 0;
            CurrentHealthPercentage = 1f;
            hasCheckpoint = false;
            lastCheckpointPosition = Vector2.zero;
            respawnAtInitialPositionOnNextDeath = false;
            collectedKeys.Clear();
            collectedPickups.Clear();
            deadEnemies.Clear();
            completedWaveArenas.Clear();
            HasSecretKey = false;
            HasBossKey = false;
            OnBossKeyChanged?.Invoke(false);
            OnSecretKeyChanged?.Invoke(false);
            OnKeysChanged?.Invoke(collectedKeys.Count);
            CurrentWeaponName = string.Empty;
            CurrentWeaponIsBurst = false;
            CurrentWeaponBurstCount = 3;
            CurrentWeaponBurstInterval = 0.08f;
            CurrentWeaponSprite = null;
            BossDefeated = false;
        }

        // Re-vincular referencias de escena (el player/UI viven por escena).
        playerController = FindAnyObjectByType<PlayerController>();
        if (playerController != null)
        {
            if (restoreRoomSpawn)
                playerController.transform.position = roomSpawnPosition;
            initialSpawnPosition = playerController.transform.position;
        }

        GameObject playerGO = GameObject.FindWithTag("Player");
        HealthSystem newHealth = null;
        if (playerGO != null)
        {
            newHealth = playerGO.GetComponentInChildren<HealthSystem>();
            if (newHealth == null)
                newHealth = playerGO.GetComponentInParent<HealthSystem>();
        }

        if (newHealth != healthSystem)
        {
            if (healthSystem != null)
            {
                healthSystem.OnCriticalStateEnter -= OnCriticalStateHandler;
                healthSystem.OnHealthChanged -= OnHealthChangedHandler;
                healthSystem.OnDeath -= HandlePlayerDeath;
            }
            healthSystem = newHealth;
            if (healthSystem != null)
            {
                healthSystem.OnCriticalStateEnter += OnCriticalStateHandler;
                healthSystem.OnHealthChanged += OnHealthChangedHandler;
                healthSystem.OnDeath += HandlePlayerDeath;
            }
        }

        uiManager = FindAnyObjectByType<UIManager>();
        if (CurrentState != GameState.Playing && CurrentState != GameState.CriticalHardware)
            TransitionToState(GameState.Playing);

        bool appliedLoadedSave = pendingLoadedSaveData != null;
        if (pendingLoadedSaveData != null)
        {
            SaveData loadedData = pendingLoadedSaveData;
            pendingLoadedSaveData = null;
            lastCheckpointPosition = loadedData.lastCheckpointPosition;
            hasCheckpoint = true;
            HasSecretKey = loadedData.hasSecretKey;
            HasBossKey = loadedData.hasBossKey;
            if (playerController != null)
                playerController.transform.position = loadedData.lastCheckpointPosition;
            else
                Debug.LogWarning("[GameManager] Saved position could not be restored; PlayerController is missing.");

            if (healthSystem != null)
            {
                healthSystem.SetHealth(loadedData.healthPercentage);
                CurrentHealthPercentage = Mathf.Clamp01(loadedData.healthPercentage);
            }
            else
                Debug.LogWarning("[GameManager] Saved health could not be restored; HealthSystem is missing.");
            OnBossKeyChanged?.Invoke(HasBossKey);
        OnSecretKeyChanged?.Invoke(HasSecretKey);
        }
        else if (restoreRoomHealth && healthSystem != null)
        {
            healthSystem.SetHealth(roomHealthPercentage);
        }
        else if (restoreRoomHealth)
        {
            Debug.LogWarning("[GameManager] Room health could not be restored; HealthSystem is missing.");
        }
        else if (restoreRoomSpawn && playerController == null)
        {
            Debug.LogWarning("[GameManager] Room arrival position could not be restored; PlayerController is missing.");
        }

        if (!string.IsNullOrEmpty(nextSpawnPointName))
        {
            if (!appliedLoadedSave)
            {
                GameObject sp = GameObject.Find(nextSpawnPointName);
                if (sp != null && playerController != null)
                {
                    Vector3 spawnPos = sp.transform.position;
                    spawnPos.z = playerController.transform.position.z;
                    playerController.transform.position = spawnPos;
                    initialSpawnPosition = spawnPos;
                }
                else if (sp == null)
                {
                    Debug.LogWarning($"[GameManager] Spawn point '{nextSpawnPointName}' not found in scene '{scene.name}'.");
                }
            }

            nextSpawnPointName = null;
        }
        OnRebootsChanged?.Invoke(reboots);
        OnScoreChanged?.Invoke(score);
        if (healthSystem != null)
            healthSystem.SetHealth(CurrentHealthPercentage);
        RehydrateKeyFragments();
        ResetRoomEnemies();
        RestoreBossProgress(scene);
        Debug.Log($"[WeaponPersist] OnSceneLoaded {scene.name}: hasWeapon={HasWeapon} weapon='{CurrentWeaponName}' player={(playerController!=null)} ui={(uiManager!=null)}");
        if (HasWeapon)
            StartCoroutine(ReapplyWeaponNextFrame(scene.name));
        PlayMusicForScene(scene);

        if (resetRunState && scene.name == "02_SubnivelesCorp")
        {
            if (uiManager == null)
                Debug.LogError("[GameManager] Intro briefing cannot be shown; UIManager is missing.");
            else
            {
                TransitionToState(GameState.TerminalMenu);
                if (!uiManager.ShowIntroBriefing())
                    TransitionToState(GameState.Playing);
            }
        }

        if (scene.name == "02_SubnivelesCorp" && !hasShownVoice02)
        {
            hasShownVoice02 = true;
            StartCoroutine(ShowVoiceAfterDelay("LA VOZ: NULL-13... enlace establecido. Sigue avanzando. Recolecta fragmentos y sobrevive.", 2.5f, 4.5f));
        }

        Debug.Log($"[GameManager] Escena cargada: {scene.name}. Estado actual: {CurrentState}");
    }

    private IEnumerator ReapplyWeaponNextFrame(string sceneName)
    {
        yield return null; // wait one frame for Start() on scene objects
        if (!HasWeapon) yield break;

        if (playerController == null) playerController = FindAnyObjectByType<PlayerController>();
        if (uiManager == null) uiManager = FindAnyObjectByType<UIManager>();

        Debug.Log($"[WeaponPersist] ReapplyWeaponNextFrame {sceneName}: hasWeapon={HasWeapon} weapon='{CurrentWeaponName}' burst={CurrentWeaponIsBurst} player={(playerController!=null)} ui={(uiManager!=null)}");
        if (playerController != null)
        {
            playerController.EquipWeapon(CurrentWeaponName, CurrentWeaponIsBurst, CurrentWeaponBurstCount, CurrentWeaponBurstInterval, CurrentWeaponSprite);
            Debug.Log($"[WeaponPersist] Reapplied weapon '{CurrentWeaponName}' burst={CurrentWeaponIsBurst} to player in {sceneName}");
        }
        if (uiManager != null)
        {
            uiManager.UpdateWeaponUI(CurrentWeaponName);
        }
    }

    private static void PlayMusicForScene(Scene scene)
    {
        // Scene es un struct: IsValid() equivale al null-guard para escenas.
        if (!scene.IsValid() || AudioManager.Instance == null) return;

        if (scene.name.Contains("StoryIntro") || scene.name.Contains("Menu")) AudioManager.Instance.PlayMenuMusic();
        else if (scene.name.Contains("Subniveles") || scene.name.Contains("03") || scene.name.Contains("02")) AudioManager.Instance.PlayLevelMusic();
        else if (scene.name.Contains("04") || scene.name.Contains("BossArena")) AudioManager.Instance.PlayBossMusic();
        else if (scene.name.Contains("05") || scene.name.Contains("NuevaZona")) AudioManager.Instance.PlayLevelMusic();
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
            case GameState.Victory:
                Time.timeScale = 1f; // Restaurar tiempo al salir de victoria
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
                isPausedByUser = false;
                uiManager?.ShowPauseMenu(false);
                Time.timeScale = 0f;
                playerController?.EnableInput(false);
                uiManager?.ShowHUD(false);
                AudioManager.Instance?.StopMusic();
                uiManager?.ShowGameOver(true);
                Debug.Log("[GameManager] Estado: GameOver activado");
                StartCoroutine(LoadMainMenuAfterGameOverRoutine());
                break;

            case GameState.Victory:
                Time.timeScale = 0f;
                playerController?.EnableInput(false);
                uiManager?.ShowHUD(false);
                AudioManager.Instance?.StopMusic();
                uiManager?.ShowVictory(true);
                Debug.Log("[GameManager] Estado: Victory activado");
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
        CurrentHealthPercentage = Mathf.Clamp01(currentHealth);
        // El UIManager actualizará la barra de HP
        uiManager?.UpdateHealthBar(currentHealth);

        // El ingreso a CriticalHardware lo maneja OnCriticalStateHandler.
        // Aquí solo recuperamos el estado cuando la salud supera el umbral.
        if (healthSystem != null && currentHealth >= healthSystem.CriticalThreshold && CurrentState == GameState.CriticalHardware)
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

    public void AddScore(int amount)
    {
        score += amount;
        OnScoreChanged?.Invoke(score);
    }

    public void RegisterWeapon(string weaponName, bool isBurst = false, int burstCount = 3, float burstInterval = 0.08f, Sprite weaponSprite = null)
    {
        if (string.IsNullOrEmpty(weaponName)) return;
        CurrentWeaponName = weaponName;
        CurrentWeaponIsBurst = isBurst;
        CurrentWeaponBurstCount = Mathf.Max(1, burstCount);
        CurrentWeaponBurstInterval = Mathf.Max(0.01f, burstInterval);
        CurrentWeaponSprite = weaponSprite;
        Debug.Log($"[WeaponPersist] GameManager.RegisterWeapon: {CurrentWeaponName} burst={CurrentWeaponIsBurst} count={CurrentWeaponBurstCount} interval={CurrentWeaponBurstInterval}");
    }

    public bool HasKey(int id)
    {
        return id >= 0 && id < KeyFragmentCount && collectedKeys.Contains(id);
    }

    public void CollectKey(int id)
    {
        if (id < 0 || id >= KeyFragmentCount || !collectedKeys.Add(id)) return;
        OnKeysChanged?.Invoke(collectedKeys.Count);
    }

    public void CollectSecretKey()
    {
        if (HasSecretKey) return;
        HasSecretKey = true;
        OnSecretKeyChanged?.Invoke(true);
        Debug.Log("[GameManager] Secret key collected.");
    }

    public void CollectBossKey()
    {
        if (HasBossKey) return;
        HasBossKey = true;
        OnBossKeyChanged?.Invoke(true);
        Debug.Log("[GameManager] Boss key collected.");
    }

    public static string BuildPickupId(GameObject pickup)
    {
        if (pickup == null) return string.Empty;
        string objectPath = pickup.name;
        Transform parent = pickup.transform.parent;
        while (parent != null)
        {
            objectPath = parent.name + "/" + objectPath;
            parent = parent.parent;
        }

        return pickup.scene.path + "|" + objectPath;
    }

    public int CollectedPickupsCount => collectedPickups.Count;
    public bool IsPickupCollected(string id) => !string.IsNullOrEmpty(id) && collectedPickups.Contains(id);
    public bool IsEnemyDead(string id) => !string.IsNullOrEmpty(id) && deadEnemies.Contains(id);
    public void MarkEnemyDead(string id) { if (!string.IsNullOrEmpty(id)) deadEnemies.Add(id); }
    public bool IsWaveArenaCompleted(string id) => !string.IsNullOrEmpty(id) && completedWaveArenas.Contains(id);
    public void MarkWaveArenaCompleted(string id) { if (!string.IsNullOrEmpty(id)) completedWaveArenas.Add(id); }

    public void MarkPickupCollected(string id)
    {
        if (!string.IsNullOrEmpty(id)) collectedPickups.Add(id);
    }

    // Backward-compatible wrappers.
    public bool HasCollectedPickup(string pickupId) => IsPickupCollected(pickupId);

    public bool TryCollectPickup(string pickupId)
    {
        if (string.IsNullOrWhiteSpace(pickupId))
        {
            Debug.LogError("[GameManager] A pickup is missing a persistent identifier.");
            return false;
        }
        return collectedPickups.Add(pickupId);
    }

    public void RegisterBossDefeated()
    {
        BossDefeated = true;
    }

    private void RehydrateKeyFragments()
    {
        var fragments = FindObjectsByType<KeyFragment>(FindObjectsInactive.Include);
        foreach (var fragment in fragments)
        {
            if (fragment != null) fragment.SetCollected(collectedKeys.Contains(fragment.Id));
        }
        OnKeysChanged?.Invoke(collectedKeys.Count);
    }

    public void StartNewGame(string sceneName)
    {
        if (string.IsNullOrWhiteSpace(sceneName) || !Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogWarning($"[GameManager] New game scene is not available: '{sceneName}'.");
            return;
        }

        if (saveSystem == null)
            saveSystem = new SaveSystem();
        saveSystem.DeleteSave();

        pendingLoadedSaveData = null;
        hasPendingRoomHealth = false;
        hasPendingRoomSpawnPosition = false;
        preserveRunStateOnNextLoad = false;
        resetRunStateOnNextLoad = true;
        LoadScene(sceneName);
    }

    public bool LoadSavedGame()
    {
        if (saveSystem == null)
            saveSystem = new SaveSystem();
        if (!saveSystem.HasSaveFile())
        {
            Debug.LogWarning("[GameManager] No saved game is available to load.");
            return false;
        }

        SaveData data = saveSystem.Load();
        if (data == null)
        {
            Debug.LogError("[GameManager] Saved game data could not be read.");
            return false;
        }

        bool loadByName = !string.IsNullOrWhiteSpace(data.sceneName) &&
            Application.CanStreamedLevelBeLoaded(data.sceneName);
        bool loadByIndex = !loadByName &&
            data.currentZoneIndex > 0 &&
            data.currentZoneIndex < SceneManager.sceneCountInBuildSettings &&
            !string.IsNullOrEmpty(SceneUtility.GetScenePathByBuildIndex(data.currentZoneIndex));
        const string fallbackScene = "02_SubnivelesCorp";
        if (!loadByName && !loadByIndex && !Application.CanStreamedLevelBeLoaded(fallbackScene))
        {
            Debug.LogError("[GameManager] Saved scene and fallback gameplay scene are unavailable.");
            return false;
        }

        score = Mathf.Max(0, data.score);
        reboots = Mathf.Clamp(data.reboots, 0, maxReboots);
        HasSecretKey = data.hasSecretKey;
        HasBossKey = data.hasBossKey;
        collectedKeys.Clear();
        collectedPickups.Clear();
        deadEnemies.Clear();
        completedWaveArenas.Clear();
        if (data.keyFragments != null)
        {
            foreach (int keyId in data.keyFragments)
            {
                if (keyId >= 0 && keyId < KeyFragmentCount)
                    collectedKeys.Add(keyId);
            }
        }
        if (data.collectedPickups != null)
        {
            foreach (string pickupId in data.collectedPickups)
            {
                if (!string.IsNullOrWhiteSpace(pickupId))
                    collectedPickups.Add(pickupId);
            }
        }
        if (data.completedWaveArenas != null)
        {
            foreach (string arenaId in data.completedWaveArenas)
            {
                if (!string.IsNullOrWhiteSpace(arenaId))
                    completedWaveArenas.Add(arenaId);
            }
        }
        CurrentWeaponName = data.weaponName ?? string.Empty;
        CurrentWeaponIsBurst = data.weaponIsBurst;
        CurrentWeaponBurstCount = Mathf.Max(1, data.weaponBurstCount);
        CurrentWeaponBurstInterval = Mathf.Max(0.01f, data.weaponBurstInterval);
        CurrentWeaponSprite = null;
        CurrentHealthPercentage = Mathf.Clamp01(data.healthPercentage);
        BossDefeated = data.bossDefeated;

        pendingLoadedSaveData = data;
        hasPendingRoomHealth = false;
        hasPendingRoomSpawnPosition = false;
        resetRunStateOnNextLoad = false;
        preserveRunStateOnNextLoad = true;
        Time.timeScale = 1f;
        AudioManager.Instance?.StopMusic();
        if (loadByName)
            SceneManager.LoadScene(data.sceneName);
        else if (loadByIndex)
            SceneManager.LoadScene(data.currentZoneIndex);
        else
            SceneManager.LoadScene(fallbackScene);
        return true;
    }

    private void ResetRunState()
    {
        score = 0;
        reboots = maxReboots;
        collectedKeys.Clear();
        HasSecretKey = false;
        HasBossKey = false;
        OnBossKeyChanged?.Invoke(false);
        OnSecretKeyChanged?.Invoke(false);
        collectedPickups.Clear();
        deadEnemies.Clear();
        completedWaveArenas.Clear();
        CurrentWeaponName = string.Empty;
        CurrentWeaponIsBurst = false;
        CurrentWeaponBurstCount = 3;
        CurrentWeaponBurstInterval = 0.08f;
        CurrentWeaponSprite = null;
        BossDefeated = false;
        CurrentHealthPercentage = 1f;
        hasCheckpoint = false;
        lastCheckpointPosition = Vector2.zero;
        hasShownVoice02 = false;
    }

    /// <summary>
    /// Establece la cantidad de reinicios restantes (clamp 0..maxReboots).
    /// </summary>
    public void SetReboots(int value)
    {
        reboots = Mathf.Clamp(value, 0, maxReboots);
        OnRebootsChanged?.Invoke(reboots);
    }

    /// <summary>
    /// Resta un reinicio y notifica a la UI.
    /// </summary>
    public void LoseReboot()
    {
        if (reboots <= 0) return;
        reboots--;
        OnRebootsChanged?.Invoke(reboots);
    }

    /// <summary>
    /// Gestiona la muerte del jugador: respawn con intento restante o GameOver final.
    /// </summary>
    public void HandlePlayerDeath()
    {
        Vector2 respawnPosition = respawnAtInitialPositionOnNextDeath || !hasCheckpoint
            ? initialSpawnPosition
            : lastCheckpointPosition;
        respawnAtInitialPositionOnNextDeath = false;

        if (reboots > 0)
        {
            reboots--;
            OnRebootsChanged?.Invoke(reboots);
            playerController?.RespawnAt(respawnPosition);
            CurrentHealthPercentage = 1f;
            healthSystem?.SetHealth(1f);
            healthSystem?.SetCriticalDebuff(false);
            TransitionToState(GameState.Playing);
            Debug.Log($"[GameManager] Respawn con {reboots} reinicio(s) restante(s).");
        }
        else
        {
            OnGameOver?.Invoke();
            TransitionToState(GameState.GameOver);
        }
    }

    public void HandlePlayerFall()
    {
        if (CurrentState != GameState.Playing && CurrentState != GameState.CriticalHardware)
            return;

        respawnAtInitialPositionOnNextDeath = true;
        if (healthSystem != null && healthSystem.GetCurrentHealth > 0f)
            healthSystem.TakeDamage(healthSystem.MaxHealth);
        else
            HandlePlayerDeath();
    }

    /// <summary>
    /// Marca la victoria: fin no-bucle del prototipo.
    /// </summary>
    public void RequestVictory()
    {
        OnVictory?.Invoke();
        TransitionToState(GameState.Victory);
    }

    /// <summary>
    /// Registra la posición de respawn (checkpoint/terminal).
    /// </summary>
    public void SetCheckpoint(Vector2 position)
    {
        lastCheckpointPosition = position;
        hasCheckpoint = true;
    }

    public void SetNextSpawnPoint(string spawnPointName)
    {
        nextSpawnPointName = spawnPointName;
    }

    public bool LoadRoom(string sceneName)
    {
        return LoadRoomInternal(sceneName, false, Vector2.zero);
    }

    public bool LoadRoom(string sceneName, Vector2 arrivalPosition)
    {
        return LoadRoomInternal(sceneName, true, arrivalPosition);
    }

    private bool LoadRoomInternal(string sceneName, bool useArrivalPosition, Vector2 arrivalPosition)
    {
        if (CurrentState == GameState.GameOver || CurrentState == GameState.Victory) return false;
        if (string.IsNullOrWhiteSpace(sceneName) || !Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogWarning($"[GameManager] Room scene not available: '{sceneName}'.");
            return false;
        }

        pendingRoomHealthPercentage = healthSystem != null
            ? healthSystem.GetHealthPercentage
            : CurrentHealthPercentage;
        hasPendingRoomHealth = true;
        hasPendingRoomSpawnPosition = useArrivalPosition;
        pendingRoomSpawnPosition = arrivalPosition;
        SaveProgress();
        preserveRunStateOnNextLoad = true;
        SceneManager.LoadScene(sceneName);
        return true;
    }

    private void ResetRoomEnemies()
    {
        var enemies = FindObjectsByType<EnemyHealth>(FindObjectsInactive.Include);
        foreach (var enemy in enemies)
        {
            if (enemy == null) continue;
            if (!enemy.gameObject.activeInHierarchy && !enemy.IsDead)
                continue;
            if (enemy.IsDead)
            {
                enemy.ResetForRoom();
                enemy.gameObject.SetActive(true);
            }
            else
            {
                enemy.ResetForRoom();
            }
            enemy.enabled = true;
            var ai = enemy.GetComponent<EnemyAI>();
            if (ai != null) ai.enabled = true;
            var body = enemy.GetComponent<Rigidbody2D>();
            if (body != null) body.linearVelocity = Vector2.zero;
        }
    }

    private void RestoreBossProgress(Scene scene)
    {
        if (!BossDefeated) return;

        BossGolemController[] bosses = FindObjectsByType<BossGolemController>(FindObjectsInactive.Include);
        foreach (BossGolemController boss in bosses)
        {
            if (boss == null || boss.gameObject.scene != scene) continue;
            boss.RestoreDefeatedForRun();
        }

        WaveManager[] waveManagers = FindObjectsByType<WaveManager>(FindObjectsInactive.Include);
        foreach (WaveManager waveManager in waveManagers)
        {
            if (waveManager == null || waveManager.gameObject.scene != scene) continue;
            if (waveManager.HasBoss || scene.name.Contains("04_BossArena"))
                waveManager.MarkCompleted();
        }
    }

    /// <summary>
    /// Persiste el estado actual usando SaveSystem.
    /// </summary>
    public void SaveProgress()
    {
        if (saveSystem == null) saveSystem = new SaveSystem();
        if (playerController == null) playerController = FindAnyObjectByType<PlayerController>();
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

        Vector2 pos = playerController != null ? (Vector2)playerController.transform.position : lastCheckpointPosition;
        float hp = healthSystem != null ? healthSystem.GetHealthPercentage : CurrentHealthPercentage;

        Scene activeScene = SceneManager.GetActiveScene();
        SaveData data = new SaveData(
            hp,
            reboots,
            score,
            pos,
            activeScene.buildIndex,
            new List<int>(collectedKeys),
            activeScene.name,
            HasSecretKey,
            HasBossKey,
            new List<string>(collectedPickups),
            CurrentWeaponName,
            BossDefeated,
            CurrentWeaponIsBurst,
            CurrentWeaponBurstCount,
            CurrentWeaponBurstInterval,
            new List<string>(completedWaveArenas));
        saveSystem.Save(data);
    }

    public void LoadScene(string sceneName)
    {
        if (string.IsNullOrEmpty(sceneName)) return;
        Time.timeScale = 1f;
        AudioManager.Instance?.StopMusic();
        SceneManager.LoadScene(sceneName);
    }

    public void LoadSceneDelayed(string sceneName, float delay)
    {
        StartCoroutine(LoadSceneDelayedRoutine(sceneName, delay));
    }

    private IEnumerator LoadSceneDelayedRoutine(string sceneName, float delay)
    {
        if (delay > 0f)
            yield return new WaitForSecondsRealtime(delay);

        LoadScene(sceneName);
    }

    public void TogglePause()
    {
        if (CurrentState == GameState.GameOver || CurrentState == GameState.Victory) return;
        if (CurrentState == GameState.TerminalMenu || CurrentState == GameState.Cutscene) return;
        if (isPausedByUser) ResumePause(); else PauseGame();
    }

    public void PauseGame()
    {
        if (isPausedByUser) return;
        if (CurrentState != GameState.Playing && CurrentState != GameState.CriticalHardware) return;
        isPausedByUser = true;
        Time.timeScale = 0f;
        playerController?.EnableInput(false);
        if (uiManager == null) uiManager = FindAnyObjectByType<UIManager>();
        uiManager?.ShowPauseMenu(true);
    }

    public void ResumePause()
    {
        if (!isPausedByUser) return;
        isPausedByUser = false;
        if (uiManager == null) uiManager = FindAnyObjectByType<UIManager>();
        uiManager?.ShowPauseMenu(false);
        if (CurrentState == GameState.Playing || CurrentState == GameState.CriticalHardware)
        {
            Time.timeScale = 1f;
            playerController?.EnableInput(true);
        }
    }

    private IEnumerator LoadMainMenuAfterGameOverRoutine()
    {
        if (gameOverToMenuDelay > 0f)
            yield return new WaitForSecondsRealtime(gameOverToMenuDelay);

        if (CurrentState != GameState.GameOver) yield break;
        if (!string.IsNullOrWhiteSpace(mainMenuSceneName))
            LoadScene(mainMenuSceneName);
    }

    private IEnumerator ShowVoiceAfterDelay(string message, float delay, float duration)
    {
        if (delay > 0f) yield return new WaitForSecondsRealtime(delay);
        if (uiManager == null) uiManager = FindAnyObjectByType<UIManager>();
        uiManager?.ShowVoiceMessage(message, duration);
    }
}
