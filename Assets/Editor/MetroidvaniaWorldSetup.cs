using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

public static class MetroidvaniaWorldSetup
{
    private const string KeyGatePrefabPath = "Assets/Prefabs/KeyAccessGate.prefab";
    private const string HealthPackPrefabPath = "Assets/Prefabs/HealthPack.prefab";
    private const string KeyFragmentPrefabPath = "Assets/Prefabs/KeyFragment.prefab";
    private const string EnemyPrefabPath = "Assets/Prefabs/Enemy_Base.prefab";
    private const string HazardPrefabPath = "Assets/Prefabs/Hazard_1.prefab";

    private static readonly string[] PlatformPrefabPaths =
    {
        "Assets/Prefabs/Platform_XS.prefab",
        "Assets/Prefabs/Platform_S.prefab",
        "Assets/Prefabs/Platform_M.prefab",
        "Assets/Prefabs/Platform_L.prefab"
    };

    private static readonly string[] GameplayScenes =
    {
        "Assets/Scenes/02_SubnivelesCorp.unity",
        "Assets/Scenes/03_SubnivelesCorp.unity",
        "Assets/Scenes/04_BossArena.unity",
        "Assets/Scenes/05_NuevaZona.unity"
    };

    [MenuItem("Tools/Metroidvania/Build Connected Rooms")]
    public static void BuildConnectedRooms()
    {
        if (Application.isPlaying)
        {
            Debug.LogError("[MetroidvaniaSetup] Stop Play Mode before modifying scenes.");
            return;
        }

        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        GameplayPrefabSetup.EnsureGameplayPrefabs();

        GameObject healthPackPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(HealthPackPrefabPath);
        GameObject keyPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(KeyFragmentPrefabPath);
        GameObject enemyPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(EnemyPrefabPath);
        GameObject hazardPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(HazardPrefabPath);
        GameObject keyGatePrefab = EnsureKeyGatePrefab();
        GameObject[] platformPrefabs = new GameObject[PlatformPrefabPaths.Length];
        for (int i = 0; i < PlatformPrefabPaths.Length; i++)
            platformPrefabs[i] = AssetDatabase.LoadAssetAtPath<GameObject>(PlatformPrefabPaths[i]);

        if (healthPackPrefab == null || keyPrefab == null || enemyPrefab == null ||
            hazardPrefab == null || keyGatePrefab == null ||
            Array.Exists(platformPrefabs, prefab => prefab == null))
        {
            Debug.LogError("[MetroidvaniaSetup] A required prefab is missing; scenes were not redesigned.");
            return;
        }

        Scene originalActiveScene = SceneManager.GetActiveScene();
        int updatedScenes = 0;
        foreach (string scenePath in GameplayScenes)
        {
            if (ApplyScene(scenePath, healthPackPrefab, keyPrefab, enemyPrefab, hazardPrefab,
                keyGatePrefab, platformPrefabs))
                updatedScenes++;
        }

        if (originalActiveScene.IsValid() && originalActiveScene.isLoaded)
            SceneManager.SetActiveScene(originalActiveScene);

        AssetDatabase.SaveAssets();
        Debug.Log($"[MetroidvaniaSetup] Updated {updatedScenes}/{GameplayScenes.Length} gameplay scenes.");
    }

    private static bool ApplyScene(
        string scenePath,
        GameObject healthPackPrefab,
        GameObject keyPrefab,
        GameObject enemyPrefab,
        GameObject hazardPrefab,
        GameObject keyGatePrefab,
        GameObject[] platformPrefabs)
    {
        Scene scene = SceneManager.GetSceneByPath(scenePath);
        bool openedHere = !scene.isLoaded;
        if (openedHere)
            scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Additive);

        if (scene.isDirty)
        {
            Debug.LogWarning($"[MetroidvaniaSetup] Skipped {scene.name}: it has unsaved changes.");
            if (openedHere) EditorSceneManager.CloseScene(scene, true);
            return false;
        }

        GameObject previousLayout = FindGameObject(scene, "MetroidvaniaLayout");
        if (previousLayout != null)
            Undo.DestroyObjectImmediate(previousLayout);

        var layout = new GameObject("MetroidvaniaLayout");
        SceneManager.MoveGameObjectToScene(layout, scene);
        Undo.RegisterCreatedObjectUndo(layout, "Create Metroidvania Layout");

        switch (scene.name)
        {
            case "02_SubnivelesCorp":
                BuildZone02(scene, layout.transform, healthPackPrefab, keyPrefab, platformPrefabs);
                break;
            case "03_SubnivelesCorp":
                BuildZone03(scene, layout.transform, healthPackPrefab, keyPrefab, platformPrefabs);
                break;
            case "04_BossArena":
                BuildZone04(scene, layout.transform, healthPackPrefab, keyPrefab, hazardPrefab,
                    keyGatePrefab, platformPrefabs);
                break;
            case "05_NuevaZona":
                BuildZone05(scene, layout.transform, healthPackPrefab, enemyPrefab,
                    hazardPrefab, platformPrefabs);
                break;
            default:
                Debug.LogError($"[MetroidvaniaSetup] No layout is defined for {scene.name}.");
                Undo.DestroyObjectImmediate(layout);
                if (openedHere) EditorSceneManager.CloseScene(scene, true);
                return false;
        }

        TintKeyFragments(scene);
        ResizeFallDeathZone(scene);
        BindTerminalPrompts(scene);
        EditorSceneManager.MarkSceneDirty(scene);
        bool saveFailed = !EditorSceneManager.SaveScene(scene);
        if (saveFailed)
            Debug.LogError($"[MetroidvaniaSetup] Failed to save {scene.path}; scene left open.");
        if (openedHere && !saveFailed)
            EditorSceneManager.CloseScene(scene, true);
        return !saveFailed;
    }

    private static void BuildZone02(
        Scene scene,
        Transform layout,
        GameObject healthPackPrefab,
        GameObject keyPrefab,
        GameObject[] platforms)
    {
        SetGroundSpan(scene, -15f, 72f);
        AddPlatforms(scene, layout, platforms, new[]
        {
            new Vector3(20f, 2.2f, 0f), new Vector3(24f, 3.35f, 0f),
            new Vector3(28.5f, 4.5f, 0f), new Vector3(33f, 5.65f, 0f),
            new Vector3(38f, 4.45f, 0f), new Vector3(43f, 5.6f, 0f),
            new Vector3(48f, 4.4f, 0f), new Vector3(53f, 5.55f, 0f),
            new Vector3(58f, 4.3f, 0f), new Vector3(62f, 3.1f, 0f)
        }, 3.5f, 0.65f, "Route02_Upper");

        EnsureKeyFragment(scene, layout, keyPrefab, 0, "UpperRoute", new Vector3(18f, 2.1f, 0f));
        SpawnHealthPack(scene, layout, healthPackPrefab, "Medkit_02_Entry",
            new Vector3(13f, -1.5f, 0f), "02_SubnivelesCorp/Medkit_02_Entry");
        CreateTerminal(scene, layout, "Terminal02_Controls", new Vector3(0f, -1.5f, 0f),
            "CONTROLES // A-D mover | Espacio saltar | Clic izq. disparar. Las plataformas altas esconden rutas y recursos.");
        CreateTerminal(scene, layout, "Terminal02_Parkour", new Vector3(20f, 3.4f, 0f),
            "RUTA VERTICAL // Encadena saltos cortos. El fragmento fucsia registra acceso permanente.");
        SetCameraBounds(scene, new Vector2(-5f, -3f), new Vector2(70f, 9f));
        SetGoal(scene, "GoalZone", "03_SubnivelesCorp", new Vector2(-2f, -1.5f),
            "ACCESO // Subnivel 03.");
    }

    private static void BuildZone03(
        Scene scene,
        Transform layout,
        GameObject healthPackPrefab,
        GameObject keyPrefab,
        GameObject[] platforms)
    {
        SetGroundSpan(scene, -15f, 126f);
        AddPlatforms(scene, layout, platforms, new[]
        {
            new Vector3(22f, 0.65f, 0f), new Vector3(31f, 2.15f, 0f),
            new Vector3(35f, 3.35f, 0f), new Vector3(39.5f, 4.5f, 0f),
            new Vector3(44f, 3.25f, 0f), new Vector3(49f, 4.45f, 0f),
            new Vector3(54f, 5.6f, 0f), new Vector3(59f, 4.4f, 0f),
            new Vector3(64f, 3.25f, 0f), new Vector3(69f, 4.45f, 0f),
            new Vector3(74f, 5.6f, 0f), new Vector3(79f, 4.4f, 0f),
            new Vector3(84f, 3.25f, 0f), new Vector3(89f, 4.45f, 0f),
            new Vector3(94f, 5.6f, 0f), new Vector3(99f, 4.4f, 0f),
            new Vector3(104f, 3.25f, 0f), new Vector3(109f, 2.1f, 0f)
        }, 3.7f, 0.65f, "Route03_Upper");

        EnsureKeyFragment(scene, layout, keyPrefab, 1, "EnemyZone", new Vector3(28f, 2f, 0f));
        EnsureKeyFragment(scene, layout, keyPrefab, 2, "SideDetour", new Vector3(64f, 5.35f, 0f));
        EnsureKeyFragment(scene, layout, keyPrefab, 3, "Terminal", new Vector3(58f, -1.4f, 0f));
        CreateTerminal(scene, layout, "Terminal03_Combat", new Vector3(17f, -1.5f, 0f),
            "CONTACTO HOSTIL // Dispara a distancia y evita quedarte atrapado entre patrullas.");
        CreateTerminal(scene, layout, "Terminal03_SideRoute", new Vector3(48f, 5.5f, 0f),
            "RUTA LATERAL // El recorrido elevado evita parte del combate y conduce a un fragmento.");
        CreateTerminal(scene, layout, "Terminal03_Keys", new Vector3(104f, 1.8f, 0f),
            "REGISTRO DE ACCESO // Revisa el contador de fragmentos antes de entrar a la arena.");

        SetPortal(scene, "ScenePortal_Return02", "02_SubnivelesCorp",
            new Vector2(58f, -1.5f), new Vector3(-4.5f, -1.5f, 0f));
        SetGoal(scene, "GoalZone", "04_BossArena", new Vector2(0f, -1.5f),
            "ACCESO // Arena del Golem.");
        SetCameraBounds(scene, new Vector2(-6f, -3f), new Vector2(126f, 9f));
    }

    private static void BuildZone04(
        Scene scene,
        Transform layout,
        GameObject healthPackPrefab,
        GameObject keyPrefab,
        GameObject hazardPrefab,
        GameObject keyGatePrefab,
        GameObject[] platforms)
    {
        SetGroundSpan(scene, -15f, 41f);
        SetWall(scene, "Wall_Left", -14.5f);
        SetWall(scene, "Wall_Right", 40.5f);
        SetCameraBounds(scene, new Vector2(-16f, -3f), new Vector2(42f, 9f));

        AddPlatforms(scene, layout, platforms, new[]
        {
            new Vector3(2f, 0.35f, 0f), new Vector3(6f, 1.55f, 0f),
            new Vector3(12f, 2.7f, 0f), new Vector3(15f, 4f, 0f),
            new Vector3(20f, 5.3f, 0f), new Vector3(25f, 4f, 0f),
            new Vector3(30f, 2.7f, 0f), new Vector3(35f, 1.45f, 0f),
            new Vector3(20f, 0.6f, 0f), new Vector3(28f, 0.25f, 0f)
        }, 3.6f, 0.7f, "BossArena_Ledge");

        EnsureKeyFragment(scene, layout, keyPrefab, 4, "PreBoss", new Vector3(7.5f, -1.4f, 0f));
        CreateKeyGate(scene, layout, keyGatePrefab);
        CreateHazard(scene, layout, hazardPrefab, "BossHazard_Left",
            new Vector3(14f, -2.55f, 0f), new Vector3(2.2f, 0.3f, 1f));
        CreateHazard(scene, layout, hazardPrefab, "BossHazard_Right",
            new Vector3(31f, -2.55f, 0f), new Vector3(2.2f, 0.3f, 1f));
        SpawnHealthPack(scene, layout, healthPackPrefab, "Medkit_Arena_Entry",
            new Vector3(3.2f, 1.15f, 0f), "04_BossArena/Medkit_Arena_Entry");

        CreateTerminal(scene, layout, "Terminal04_Keys", new Vector3(5.5f, -1.5f, 0f),
            "PUERTA DE ACCESO // Reúne los 5 fragmentos fucsia. La puerta abre al completar el registro.");
        CreateTerminal(scene, layout, "Terminal04_Boss", new Vector3(13f, 4.2f, 0f),
            "AMENAZA // Supera las oleadas; esquiva los avisos y ataca al Golem cuando se recupere.");

        SetPortal(scene, "ScenePortal_Return03", "03_SubnivelesCorp",
            new Vector2(110f, -1.5f), new Vector3(-11f, -1.5f, 0f));
        MoveWaveTrigger(scene, new Vector3(13f, -1.5f, 0f));
        SetBossBounds(scene, -13f, 38f);
        GameObject player = FindGameObject(scene, "Player");
        if (player != null)
            player.transform.position = new Vector3(0f, -1.5f, 0f);
    }

    private static void BuildZone05(
        Scene scene,
        Transform layout,
        GameObject healthPackPrefab,
        GameObject enemyPrefab,
        GameObject hazardPrefab,
        GameObject[] platforms)
    {
        SetGroundSpan(scene, -15f, 85f);
        SetCameraBounds(scene, new Vector2(-18f, -3f), new Vector2(88f, 10f));

        AddPlatforms(scene, layout, platforms, new[]
        {
            new Vector3(8f, -0.8f, 0f), new Vector3(13f, 0.45f, 0f),
            new Vector3(18f, 1.7f, 0f), new Vector3(23f, 2.95f, 0f),
            new Vector3(28f, 4.2f, 0f), new Vector3(34f, 3f, 0f),
            new Vector3(40f, 4.25f, 0f), new Vector3(46f, 5.5f, 0f),
            new Vector3(52f, 4.2f, 0f), new Vector3(58f, 2.95f, 0f),
            new Vector3(64f, 4.2f, 0f), new Vector3(70f, 5.45f, 0f),
            new Vector3(76f, 4.2f, 0f)
        }, 3.8f, 0.7f, "Route05_Climb");

        CreateHazard(scene, layout, hazardPrefab, "Zone05Hazard_A",
            new Vector3(32f, -2.55f, 0f), new Vector3(2.4f, 0.3f, 1f));
        CreateHazard(scene, layout, hazardPrefab, "Zone05Hazard_B",
            new Vector3(60f, -2.55f, 0f), new Vector3(2.4f, 0.3f, 1f));
        SpawnHealthPack(scene, layout, healthPackPrefab, "Medkit_05_Climb",
            new Vector3(46f, 6.35f, 0f), "05_NuevaZona/Medkit_05_Climb");
        SpawnEnemy(scene, layout, enemyPrefab, "Enemy_Base_05_A",
            new Vector3(27f, -1.9f, 0f), new Vector3(25f, -1.9f, 0f),
            new Vector3(29f, -1.9f, 0f));
        SpawnEnemy(scene, layout, enemyPrefab, "Enemy_Base_05_B",
            new Vector3(57f, -1.9f, 0f), new Vector3(55f, -1.9f, 0f),
            new Vector3(59f, -1.9f, 0f));

        CreateTerminal(scene, layout, "Terminal05_Intro", new Vector3(1f, -1.5f, 0f),
            "SECTOR POST-BOSS // La integridad conserva el daño recibido. Busca el botiquín si necesitas recuperar HP.");
        CreateTerminal(scene, layout, "Terminal05_Parkour", new Vector3(28f, 4f, 0f),
            "RUTA DE ASCENSO // Salta entre repisas; el paso inferior contiene peligros y patrullas.");
        CreateTerminal(scene, layout, "Terminal05_Return", new Vector3(70f, 4.5f, 0f),
            "SALIDA // Avanza al marcador verde para cerrar el sector.");

        CreatePortal(scene, layout, "ScenePortal_Return04", new Vector3(-10f, -1.5f, 0f),
            "04_BossArena", new Vector2(0f, -1.5f),
            "RETORNO // Regresando a la arena. El Golem ya no está activo.");
        CreateVictoryGoal(scene, layout, new Vector3(82f, -1.5f, 0f));
        CreateCheckpoint(scene, layout, "Checkpoint_05_Mid", new Vector3(42f, -1.5f, 0f));
        GameObject player = FindGameObject(scene, "Player");
        if (player != null)
            player.transform.position = new Vector3(0f, -1.5f, 0f);
    }

    private static void AddPlatforms(
        Scene scene,
        Transform parent,
        GameObject[] prefabs,
        Vector3[] positions,
        float width,
        float height,
        string prefix)
    {
        for (int i = 0; i < positions.Length; i++)
        {
            float adjustedWidth = width + (i % 3 == 0 ? 0.5f : 0f);
            GameObject prefab = SelectPlatformPrefab(adjustedWidth, prefabs);
            GameObject platform = PrefabUtility.InstantiatePrefab(prefab, scene) as GameObject;
            if (platform == null)
            {
                Debug.LogError($"[MetroidvaniaSetup] Could not instantiate platform {prefix}_{i + 1}.");
                continue;
            }

            Undo.RegisterCreatedObjectUndo(platform, "Create " + prefix + " Platform");
            platform.name = $"{prefix}_{i + 1:00}";
            platform.transform.SetParent(parent, false);
            platform.transform.position = positions[i];
            platform.transform.localScale = Vector3.one;
            platform.layer = LayerMask.NameToLayer("Ground");

            BoxCollider2D collider = platform.GetComponent<BoxCollider2D>();
            SpriteRenderer renderer = platform.GetComponent<SpriteRenderer>();
            if (collider == null || renderer == null)
            {
                Debug.LogError($"[MetroidvaniaSetup] Platform prefab {prefab.name} needs a BoxCollider2D and SpriteRenderer.");
                continue;
            }

            collider.size = new Vector2(adjustedWidth, height);
            renderer.size = new Vector2(adjustedWidth, height);
        }
    }

    private static void CreateHazard(
        Scene scene,
        Transform parent,
        GameObject prefab,
        string name,
        Vector3 position,
        Vector3 scale)
    {
        GameObject hazard = PrefabUtility.InstantiatePrefab(prefab, scene) as GameObject;
        if (hazard == null)
        {
            Debug.LogError($"[MetroidvaniaSetup] Could not instantiate hazard '{name}'.");
            return;
        }

        Undo.RegisterCreatedObjectUndo(hazard, "Create " + name);
        hazard.name = name;
        hazard.transform.SetParent(parent, false);
        hazard.transform.position = position;
        hazard.transform.localScale = scale;

        BoxCollider2D collider = hazard.GetComponent<BoxCollider2D>();
        Hazard hazardComponent = hazard.GetComponent<Hazard>();
        if (collider == null || hazardComponent == null)
        {
            Debug.LogError($"[MetroidvaniaSetup] Hazard prefab is incomplete: {name}.");
            return;
        }

        collider.isTrigger = true;
        collider.size = Vector2.one;
        var serializedHazard = new SerializedObject(hazardComponent);
        serializedHazard.FindProperty("damage").floatValue = 15f;
        serializedHazard.FindProperty("damageCooldown").floatValue = 1f;
        serializedHazard.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SpawnHealthPack(
        Scene scene,
        Transform parent,
        GameObject prefab,
        string name,
        Vector3 position,
        string persistentId)
    {
        GameObject medkit = PrefabUtility.InstantiatePrefab(prefab, scene) as GameObject;
        if (medkit == null)
        {
            Debug.LogError($"[MetroidvaniaSetup] Could not instantiate health pack '{name}'.");
            return;
        }

        Undo.RegisterCreatedObjectUndo(medkit, "Create " + name);
        medkit.name = name;
        medkit.transform.SetParent(parent, false);
        medkit.transform.position = position;
        Pickup pickup = medkit.GetComponent<Pickup>();
        if (pickup == null)
        {
            Debug.LogError("[MetroidvaniaSetup] HealthPack prefab has no Pickup component.");
            return;
        }

        var serializedPickup = new SerializedObject(pickup);
        SerializedProperty id = serializedPickup.FindProperty("persistentId");
        if (id != null)
            id.stringValue = persistentId;
        serializedPickup.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SpawnEnemy(
        Scene scene,
        Transform parent,
        GameObject prefab,
        string name,
        Vector3 position,
        Vector3 waypointA,
        Vector3 waypointB)
    {
        GameObject enemy = PrefabUtility.InstantiatePrefab(prefab, scene) as GameObject;
        if (enemy == null)
        {
            Debug.LogError($"[MetroidvaniaSetup] Could not instantiate enemy '{name}'.");
            return;
        }

        Undo.RegisterCreatedObjectUndo(enemy, "Create " + name);
        enemy.name = name;
        enemy.transform.SetParent(parent, false);
        enemy.transform.position = position;
        enemy.SetActive(true);

        Transform waypointLeft = enemy.transform.Find("WP_Enemy_Base_A");
        Transform waypointRight = enemy.transform.Find("WP_Enemy_Base_B");
        if (waypointLeft == null || waypointRight == null)
        {
            Debug.LogError($"[MetroidvaniaSetup] Enemy_Base prefab has no waypoints: {name}.");
            return;
        }

        waypointLeft.position = waypointA;
        waypointRight.position = waypointB;
        EnemyHealth health = enemy.GetComponent<EnemyHealth>();
        EnemyAI ai = enemy.GetComponent<EnemyAI>();
        if (health == null || ai == null)
        {
            Debug.LogError($"[MetroidvaniaSetup] Enemy_Base prefab is incomplete: {name}.");
            return;
        }

        var healthData = new SerializedObject(health);
        healthData.FindProperty("maxHealth").floatValue = 85f;
        healthData.FindProperty("contactDamage").floatValue = 9f;
        healthData.FindProperty("spawnDelay").floatValue = 0f;
        healthData.ApplyModifiedPropertiesWithoutUndo();
        var aiData = new SerializedObject(ai);
        aiData.FindProperty("patrolSpeed").floatValue = 1.5f;
        aiData.FindProperty("chaseSpeed").floatValue = 2.6f;
        aiData.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void CreateKeyGate(Scene scene, Transform parent, GameObject prefab)
    {
        GameObject gate = PrefabUtility.InstantiatePrefab(prefab, scene) as GameObject;
        if (gate == null)
        {
            Debug.LogError("[MetroidvaniaSetup] Could not instantiate the key access gate.");
            return;
        }

        Undo.RegisterCreatedObjectUndo(gate, "Create Key Access Gate");
        gate.name = "KeyAccessGate_Entrance";
        gate.transform.SetParent(parent, false);
        gate.transform.position = new Vector3(9.5f, -0.75f, 0f);
        gate.transform.localScale = new Vector3(1.25f, 3.4f, 1f);
        gate.layer = LayerMask.NameToLayer("Default");
    }

    private static GameObject EnsureKeyGatePrefab()
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(KeyGatePrefabPath);
        if (prefab != null)
            return prefab;

        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Prefabs/PlatformSolid.png");
        if (sprite == null)
        {
            Debug.LogError("[MetroidvaniaSetup] PlatformSolid.png could not be loaded as a Sprite for the key gate.");
            return null;
        }

        var gate = new GameObject("KeyAccessGate");
        var renderer = gate.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.color = new Color(1f, 0.05f, 0.72f, 1f);
        renderer.sortingOrder = 8;
        var collider = gate.AddComponent<BoxCollider2D>();
        collider.isTrigger = false;
        var bossGate = gate.AddComponent<BossGate>();

        var serializedGate = new SerializedObject(bossGate);
        serializedGate.FindProperty("requiresAllKeys").boolValue = true;
        serializedGate.FindProperty("blockingCollider").objectReferenceValue = collider;
        serializedGate.FindProperty("gateVisual").objectReferenceValue = gate.transform;
        serializedGate.FindProperty("lockedMessage").stringValue = "ACCESO SELLADO: faltan fragmentos.";
        serializedGate.FindProperty("openMessage").stringValue = "ACCESO AUTORIZADO // ARENA DEL GOLEM.";
        serializedGate.FindProperty("lockedLightColor").colorValue = new Color(1f, 0.05f, 0.72f, 1f);
        serializedGate.FindProperty("openLightColor").colorValue = new Color(0.3f, 1f, 0.55f, 1f);
        serializedGate.FindProperty("openFxColor").colorValue = new Color(1f, 0.1f, 0.78f, 1f);
        SerializedProperty lights = serializedGate.FindProperty("lockLights");
        lights.arraySize = 1;
        lights.GetArrayElementAtIndex(0).objectReferenceValue = renderer;
        serializedGate.ApplyModifiedPropertiesWithoutUndo();

        prefab = PrefabUtility.SaveAsPrefabAsset(gate, KeyGatePrefabPath);
        UnityEngine.Object.DestroyImmediate(gate);
        AssetDatabase.SaveAssets();
        return prefab;
    }

    private static void CreateTerminal(Scene scene, Transform parent, string name, Vector3 position, string message)
    {
        GameObject terminal = new GameObject(name, typeof(BoxCollider2D), typeof(TutorialPrompt));
        SceneManager.MoveGameObjectToScene(terminal, scene);
        Undo.RegisterCreatedObjectUndo(terminal, "Create " + name);
        terminal.transform.SetParent(parent, false);
        terminal.transform.position = position;

        BoxCollider2D collider = terminal.GetComponent<BoxCollider2D>();
        collider.isTrigger = true;
        collider.size = new Vector2(4.5f, 2.2f);
        var serializedPrompt = new SerializedObject(terminal.GetComponent<TutorialPrompt>());
        serializedPrompt.FindProperty("message").stringValue = message;
        serializedPrompt.FindProperty("duration").floatValue = 5f;
        serializedPrompt.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void CreatePortal(
        Scene scene,
        Transform parent,
        string name,
        Vector3 position,
        string targetScene,
        Vector2 arrivalPosition,
        string message)
    {
        GameObject portal = CreateSpriteTrigger(scene, parent, name, position,
            new Vector3(1.2f, 2.6f, 1f), new Color(0.2f, 0.9f, 1f, 0.65f));
        var serializedPortal = new SerializedObject(portal.AddComponent<ScenePortal>());
        serializedPortal.FindProperty("sceneToLoad").stringValue = targetScene;
        serializedPortal.FindProperty("message").stringValue = message;
        serializedPortal.FindProperty("useArrivalPosition").boolValue = true;
        serializedPortal.FindProperty("arrivalPosition").vector2Value = arrivalPosition;
        serializedPortal.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void CreateVictoryGoal(Scene scene, Transform parent, Vector3 position)
    {
        GameObject goal = CreateSpriteTrigger(scene, parent, "GoalZone_Victory_05", position,
            new Vector3(2.5f, 3.2f, 1f), new Color(0.2f, 1f, 0.45f, 0.55f));
        var serializedGoal = new SerializedObject(goal.AddComponent<GoalZone>());
        serializedGoal.FindProperty("sceneToLoad").stringValue = "";
        serializedGoal.FindProperty("delay").floatValue = 1.5f;
        serializedGoal.FindProperty("message").stringValue = "SECTOR ASEGURADO // Protocolo de victoria completado.";
        serializedGoal.FindProperty("triggerVictory").boolValue = true;
        serializedGoal.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void CreateCheckpoint(Scene scene, Transform parent, string name, Vector3 position)
    {
        GameObject checkpoint = CreateSpriteTrigger(scene, parent, name, position,
            new Vector3(1.2f, 2.2f, 1f), new Color(0.2f, 1f, 0.6f, 0.25f));
        checkpoint.AddComponent<Checkpoint>();
    }

    private static GameObject CreateSpriteTrigger(
        Scene scene,
        Transform parent,
        string name,
        Vector3 position,
        Vector3 scale,
        Color color)
    {
        var trigger = new GameObject(name, typeof(SpriteRenderer), typeof(BoxCollider2D));
        SceneManager.MoveGameObjectToScene(trigger, scene);
        Undo.RegisterCreatedObjectUndo(trigger, "Create " + name);
        trigger.transform.SetParent(parent, false);
        trigger.transform.position = position;
        trigger.transform.localScale = scale;
        SpriteRenderer renderer = trigger.GetComponent<SpriteRenderer>();
        renderer.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Prefabs/PlatformSolid.png");
        renderer.color = color;
        renderer.sortingOrder = 5;
        BoxCollider2D collider = trigger.GetComponent<BoxCollider2D>();
        collider.isTrigger = true;
        collider.size = Vector2.one;
        return trigger;
    }

    private static void SetPortal(Scene scene, string name, string targetScene, Vector2 arrival, Vector3 position)
    {
        GameObject portalObject = FindGameObject(scene, name);
        if (portalObject == null)
        {
            var layout = FindGameObject(scene, "MetroidvaniaLayout");
            if (layout == null) return;
            CreatePortal(scene, layout.transform, name, position, targetScene, arrival,
                $"RETORNO // Regresando a {targetScene}.");
            return;
        }

        ScenePortal portal = portalObject.GetComponent<ScenePortal>();
        if (portal == null)
        {
            Debug.LogError($"[MetroidvaniaSetup] {name} has no ScenePortal component.");
            return;
        }

        Undo.RecordObject(portalObject.transform, "Configure " + name);
        portalObject.transform.position = position;
        var serializedPortal = new SerializedObject(portal);
        serializedPortal.FindProperty("sceneToLoad").stringValue = targetScene;
        serializedPortal.FindProperty("useArrivalPosition").boolValue = true;
        serializedPortal.FindProperty("arrivalPosition").vector2Value = arrival;
        serializedPortal.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetGoal(Scene scene, string name, string targetScene, Vector2 arrival, string message)
    {
        GameObject goalObject = FindGameObject(scene, name);
        GoalZone goal = goalObject != null ? goalObject.GetComponent<GoalZone>() : null;
        if (goal == null)
        {
            Debug.LogError($"[MetroidvaniaSetup] {name} or its GoalZone component is missing in {scene.name}.");
            return;
        }

        var serializedGoal = new SerializedObject(goal);
        serializedGoal.FindProperty("sceneToLoad").stringValue = targetScene;
        serializedGoal.FindProperty("triggerVictory").boolValue = false;
        serializedGoal.FindProperty("useArrivalPosition").boolValue = true;
        serializedGoal.FindProperty("arrivalPosition").vector2Value = arrival;
        serializedGoal.FindProperty("message").stringValue = message;
        serializedGoal.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void EnsureKeyFragment(
        Scene scene,
        Transform parent,
        GameObject prefab,
        int id,
        string location,
        Vector3 position)
    {
        KeyFragment[] fragments = UnityEngine.Object.FindObjectsByType<KeyFragment>(FindObjectsInactive.Include);
        foreach (KeyFragment fragment in fragments)
        {
            if (fragment == null || fragment.gameObject.scene != scene || fragment.Id != id) continue;
            Undo.RecordObject(fragment.transform, "Move Key Fragment");
            fragment.transform.position = position;
            SpriteRenderer existingRenderer = fragment.GetComponent<SpriteRenderer>();
            if (existingRenderer != null)
            {
                existingRenderer.color = new Color(1f, 0.05f, 0.72f, 1f);
                EditorUtility.SetDirty(existingRenderer);
            }
            return;
        }

        GameObject keyObject = PrefabUtility.InstantiatePrefab(prefab, scene) as GameObject;
        if (keyObject == null)
        {
            Debug.LogError($"[MetroidvaniaSetup] Could not instantiate key fragment {id} in {scene.name}.");
            return;
        }

        Undo.RegisterCreatedObjectUndo(keyObject, "Create Key Fragment");
        keyObject.name = $"KeyFragment_{id}_{location}";
        keyObject.transform.SetParent(parent, false);
        keyObject.transform.position = position;
        SpriteRenderer keyRenderer = keyObject.GetComponent<SpriteRenderer>();
        if (keyRenderer != null)
            keyRenderer.color = new Color(1f, 0.05f, 0.72f, 1f);
        KeyFragment key = keyObject.GetComponent<KeyFragment>();
        if (key == null)
        {
            Debug.LogError("[MetroidvaniaSetup] KeyFragment prefab is missing KeyFragment.");
            return;
        }
        var serializedKey = new SerializedObject(key);
        serializedKey.FindProperty("id").intValue = id;
        serializedKey.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void TintKeyFragments(Scene scene)
    {
        KeyFragment[] fragments = UnityEngine.Object.FindObjectsByType<KeyFragment>(FindObjectsInactive.Include);
        foreach (KeyFragment fragment in fragments)
        {
            if (fragment == null || fragment.gameObject.scene != scene) continue;
            SpriteRenderer renderer = fragment.GetComponent<SpriteRenderer>();
            if (renderer != null)
            {
                renderer.color = new Color(1f, 0.05f, 0.72f, 1f);
                EditorUtility.SetDirty(renderer);
            }
        }
    }

    private static void SetGroundSpan(Scene scene, float left, float right)
    {
        GameObject ground = FindGameObject(scene, "Ground");
        if (ground == null)
        {
            Debug.LogError($"[MetroidvaniaSetup] Ground is missing in {scene.name}.");
            return;
        }

        BoxCollider2D collider = ground.GetComponent<BoxCollider2D>();
        if (collider == null || Mathf.Approximately(collider.size.x, 0f))
        {
            Debug.LogError($"[MetroidvaniaSetup] Ground collider is invalid in {scene.name}.");
            return;
        }

        Undo.RecordObject(ground.transform, "Extend " + scene.name + " Ground");
        float width = right - left;
        Vector3 position = ground.transform.position;
        position.x = (left + right) * 0.5f;
        ground.transform.position = position;
        Vector3 scale = ground.transform.localScale;
        scale.x = width / collider.size.x;
        ground.transform.localScale = scale;

        Tilemap tilemap = FindComponent<Tilemap>(scene);
        if (tilemap == null)
        {
            Debug.LogWarning($"[MetroidvaniaSetup] Tilemap is missing in {scene.name}; ground collider was extended without painting tiles.");
            return;
        }

        TileBase floorTile = tilemap.GetTile(new Vector3Int(-15, -4, 0));
        if (floorTile == null)
        {
            foreach (Vector3Int cell in tilemap.cellBounds.allPositionsWithin)
            {
                floorTile = tilemap.GetTile(cell);
                if (floorTile != null) break;
            }
        }
        if (floorTile == null)
        {
            Debug.LogWarning($"[MetroidvaniaSetup] No source floor tile was found in {scene.name}.");
            return;
        }

        int firstCell = Mathf.FloorToInt(left);
        int lastCell = Mathf.CeilToInt(right);
        for (int x = firstCell; x < lastCell; x++)
            tilemap.SetTile(new Vector3Int(x, -4, 0), floorTile);
        EditorUtility.SetDirty(tilemap);
    }

    private static void SetWall(Scene scene, string name, float x)
    {
        GameObject wall = FindGameObject(scene, name);
        if (wall == null) return;
        Undo.RecordObject(wall.transform, "Move " + name);
        Vector3 position = wall.transform.position;
        position.x = x;
        wall.transform.position = position;
    }

    private static void ResizeFallDeathZone(Scene scene)
    {
        BoxCollider2D ground = FindComponent<BoxCollider2D>(scene, "Ground");
        FallDeathZone fallZone = FindComponent<FallDeathZone>(scene);
        if (ground == null || fallZone == null)
        {
            Debug.LogError($"[MetroidvaniaSetup] Ground or FallDeathZone is missing in {scene.name}.");
            return;
        }

        Transform zone = fallZone.transform;
        Undo.RecordObject(zone, "Resize Fall Death Zone");
        zone.position = new Vector3(ground.bounds.center.x, ground.bounds.min.y - 1.5f, ground.bounds.center.z);
        zone.localScale = new Vector3(Mathf.Max(ground.bounds.size.x + 20f, 60f), 1.5f, 1f);
        BoxCollider2D collider = fallZone.GetComponent<BoxCollider2D>();
        if (collider != null)
        {
            collider.isTrigger = true;
            collider.size = Vector2.one;
        }
    }

    private static void MoveWaveTrigger(Scene scene, Vector3 position)
    {
        WaveManager manager = FindComponent<WaveManager>(scene);
        if (manager == null)
        {
            Debug.LogError("[MetroidvaniaSetup] WaveManager is missing in the boss arena.");
            return;
        }

        Undo.RecordObject(manager.transform, "Move Boss Wave Trigger");
        manager.transform.position = position;
        manager.transform.localScale = new Vector3(2f, 6f, 1f);
        Collider2D collider = manager.GetComponent<Collider2D>();
        if (collider != null)
            collider.isTrigger = true;
    }

    private static void SetBossBounds(Scene scene, float minX, float maxX)
    {
        BossGolemController boss = FindComponent<BossGolemController>(scene);
        if (boss == null) return;
        var serializedBoss = new SerializedObject(boss);
        serializedBoss.FindProperty("minFollowX").floatValue = minX;
        serializedBoss.FindProperty("maxFollowX").floatValue = maxX;
        serializedBoss.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetCameraBounds(Scene scene, Vector2 min, Vector2 max)
    {
        CameraFollow camera = FindComponent<CameraFollow>(scene);
        if (camera == null) return;
        var serializedCamera = new SerializedObject(camera);
        SerializedProperty useBounds = serializedCamera.FindProperty("useBounds");
        SerializedProperty minBounds = serializedCamera.FindProperty("minBounds");
        SerializedProperty maxBounds = serializedCamera.FindProperty("maxBounds");
        if (useBounds != null) useBounds.boolValue = true;
        if (minBounds != null) minBounds.vector2Value = min;
        if (maxBounds != null) maxBounds.vector2Value = max;
        serializedCamera.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void BindTerminalPrompts(Scene scene)
    {
        UIManager ui = FindComponent<UIManager>(scene);
        if (ui == null) return;
        TutorialPrompt[] prompts = UnityEngine.Object.FindObjectsByType<TutorialPrompt>(FindObjectsInactive.Include);
        foreach (TutorialPrompt prompt in prompts)
        {
            if (prompt == null || prompt.gameObject.scene != scene) continue;
            var serializedPrompt = new SerializedObject(prompt);
            SerializedProperty uiManager = serializedPrompt.FindProperty("uiManager");
            if (uiManager != null)
                uiManager.objectReferenceValue = ui;
            serializedPrompt.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    private static GameObject SelectPlatformPrefab(float width, GameObject[] prefabs)
    {
        if (width <= 3.25f) return prefabs[0];
        if (width <= 4.75f) return prefabs[1];
        if (width <= 6.5f) return prefabs[2];
        return prefabs[3];
    }

    private static GameObject FindGameObject(Scene scene, string name)
    {
        GameObject[] objects = UnityEngine.Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include);
        foreach (GameObject gameObject in objects)
        {
            if (gameObject != null && gameObject.scene == scene && gameObject.name == name)
                return gameObject;
        }
        return null;
    }

    private static T FindComponent<T>(Scene scene, string gameObjectName = null) where T : Component
    {
        T[] components = UnityEngine.Object.FindObjectsByType<T>(FindObjectsInactive.Include);
        foreach (T component in components)
        {
            if (component == null || component.gameObject.scene != scene)
                continue;
            if (gameObjectName == null || component.gameObject.name == gameObjectName)
                return component;
        }
        return null;
    }
}
