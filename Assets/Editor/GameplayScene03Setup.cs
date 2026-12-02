using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using UnityEngine.UI;

/// <summary>
/// Crea la escena 03_SubnivelesCorp con layout jugable básico.
/// Menú: Tools/Setup Gameplay Scene 03
/// </summary>
public static class GameplayScene03Setup
{
    private const string ScenePath = "Assets/Scenes/03_SubnivelesCorp.unity";

    [MenuItem("Tools/Setup Gameplay Scene 03")]
    public static void Setup()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (!scene.path.EndsWith("03_SubnivelesCorp.unity"))
        {
            if (System.IO.File.Exists(ScenePath)) scene = EditorSceneManager.OpenScene(ScenePath);
            else { scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); }
        }

        if (HasGeneratedContent(scene))
        {
            bool replace = Application.isBatchMode || EditorUtility.DisplayDialog(
                "Setup Gameplay Scene 03",
                "Se encontraron objetos con nombres/prefijos reservados de esta plantilla (por ejemplo, Player, Enemy_, Platform_ y HUDCanvas). Se reemplazarán esos objetos; guarda cualquier trabajo manual antes de continuar.",
                "Reemplazar plantilla", "Cancelar");
            if (!replace) return;
            ClearGeneratedContent(scene);
        }

        int groundLayer = EnsureLayer("Ground");

        var gridGO = new GameObject("Grid", typeof(Grid));
        Undo.RegisterCreatedObjectUndo(gridGO, "Create Grid");
        gridGO.GetComponent<Grid>().cellSize = new Vector3(1, 1, 0);
        var tilemapGO = new GameObject("Tilemap", typeof(Tilemap), typeof(TilemapRenderer));
        tilemapGO.transform.SetParent(gridGO.transform, false);
        var tilemap = tilemapGO.GetComponent<Tilemap>();
        tilemapGO.GetComponent<TilemapRenderer>().sortingOrder = 0;
        var tileSprites = LoadSprites("Assets/SpaceRunner/Tiles/RunnerTileSet.png");
        TileBase groundTile = null;
        if (tileSprites.Length > 0) { var t = ScriptableObject.CreateInstance<Tile>(); t.sprite = PickSolidTile(tileSprites); groundTile = t; }
        void PaintRect(int x0, int y0, int w, int h) { if (groundTile == null) return; for (int x=x0;x<x0+w;x++) for(int y=y0;y<y0+h;y++) tilemap.SetTile(new Vector3Int(x,y,0), groundTile); }

        var ground = new GameObject("Ground", typeof(BoxCollider2D));
        Undo.RegisterCreatedObjectUndo(ground, "Create Ground");
        ground.transform.position = new Vector3(58f, -3f, 0); ground.transform.localScale = new Vector3(148f, 1f, 1f);
        ground.layer = groundLayer; ground.GetComponent<BoxCollider2D>().size = Vector2.one;
        PaintRect(-16, -4, 148, 1);

        CreatePlatform("Platform_1", new Vector3(8f, -0.8f, 0), new Vector3(4f, 0.6f, 1f), groundLayer, PaintRect, 6, -2, 4, 1);
        CreatePlatform("Platform_2", new Vector3(16f, 0.5f, 0), new Vector3(4f, 0.6f, 1f), groundLayer, PaintRect, 14, 0, 4, 1);
        CreatePlatform("Platform_3", new Vector3(28f, 1f, 0), new Vector3(5f, 0.6f, 1f), groundLayer, PaintRect, 26, 1, 5, 1);
        CreatePlatform("Platform_4", new Vector3(40f, -0.3f, 0), new Vector3(4f, 0.6f, 1f), groundLayer, PaintRect, 38, -1, 4, 1);
        CreatePlatform("Platform_5", new Vector3(52f, 0.8f, 0), new Vector3(5f, 0.6f, 1f), groundLayer, PaintRect, 50, 0, 5, 1);
        CreatePlatform("Platform_6", new Vector3(66f, 1.2f, 0), new Vector3(4f, 0.6f, 1f), groundLayer, PaintRect, 64, 1, 4, 1);
        CreatePlatform("Platform_7", new Vector3(80f, -0.2f, 0), new Vector3(5f, 0.6f, 1f), groundLayer, PaintRect, 78, -1, 5, 1);
        CreatePlatform("Platform_8", new Vector3(95f, 0.9f, 0), new Vector3(5f, 0.6f, 1f), groundLayer, PaintRect, 93, 0, 5, 1);
        CreatePlatform("Platform_9", new Vector3(108f, 0f, 0), new Vector3(5f, 0.6f, 1f), groundLayer, PaintRect, 106, -1, 5, 1);

        CreateHazardPrefab("Hazard_1", new Vector3(33f, -2.4f, 0), new Vector3(3f, 0.4f, 1f));
        CreateHazardWarning("HazardWarning_1", new Vector3(33f, -2.08f, 0f), new Vector3(3f, 0.08f, 1f));

        CreateHazardPrefab("Hazard_2", new Vector3(68f, -2.4f, 0), new Vector3(3f, 0.4f, 1f));
        CreateHazardWarning("HazardWarning_2", new Vector3(68f, -2.08f, 0f), new Vector3(3f, 0.08f, 1f));

        CreateHazardPrefab("Hazard_3", new Vector3(96f, -2.4f, 0), new Vector3(3f, 0.4f, 1f));
        CreateHazardWarning("HazardWarning_3", new Vector3(96f, -2.08f, 0f), new Vector3(3f, 0.08f, 1f));

        var arenaDoor = CreateBox("BossArenaPlaceholder", new Vector3(117f, -0.7f, 0f), new Vector3(2f, 4f, 1f), new Color(0.2f, 0.75f, 1f, 0.8f));
        arenaDoor.GetComponent<SpriteRenderer>().sortingOrder = 4;
        arenaDoor.AddComponent<BoxCollider2D>();
        CreateArenaSign();
        CreateSparkEmitter("SparkEmitter_03_A", new Vector3(34f, 1.5f, 0f));
        CreateSparkEmitter("SparkEmitter_03_B", new Vector3(70f, 1.8f, 0f));
        CreateSparkEmitter("SparkEmitter_03_C", new Vector3(110f, 2.0f, 0f));
        var goal = CreateBox("GoalZone", new Vector3(117f, -1.5f, 0), new Vector3(2.5f, 3f, 1f), new Color(0.2f,1f,0.5f,0.3f));
        var gcol = goal.AddComponent<BoxCollider2D>(); gcol.isTrigger = true; gcol.size = Vector2.one;
        var goalComp = goal.AddComponent<GoalZone>(); var goalSo = new SerializedObject(goalComp);
        goalSo.FindProperty("sceneToLoad").stringValue = "04_BossArena";
        goalSo.FindProperty("delay").floatValue = 1.5f;
        goalSo.FindProperty("message").stringValue = "Subnivel 03 despejado. Acceso a arena del Golem autorizado.";
        goalSo.FindProperty("triggerVictory").boolValue = false;
        goalSo.ApplyModifiedPropertiesWithoutUndo();

        CreateCheckpoint("Checkpoint_1", new Vector3(13f, -1.5f, 0f));
        CreateCheckpoint("Checkpoint_2", new Vector3(58f, -1.5f, 0f));
        CreateCheckpoint("Checkpoint_3", new Vector3(100f, -1.5f, 0f));
        CreateScenePortal("ScenePortal_Return02", new Vector3(-4.5f, -1.5f, 0f), "02_SubnivelesCorp", "Regresando al subnivel 02.");

        CreateProp("Prop_Diamond_1", "Assets/SpaceRunner/Effects/Other sprites/Diamond.png", new Vector3(28f, 1.7f, 0f), 10, 0f);
        CreateProp("Prop_Energy_1", "Assets/SpaceRunner/Effects/Other sprites/EnergyPack.png", new Vector3(52f, 1.5f, 0f), 0, 20f);
        CreateProp("Prop_Diamond_2", "Assets/SpaceRunner/Effects/Other sprites/Diamond.png", new Vector3(80f, 0.5f, 0f), 15, 0f);
        CreateProp("Prop_Energy_2", "Assets/SpaceRunner/Effects/Other sprites/EnergyPack.png", new Vector3(108f, 0.8f, 0f), 0, 20f);
        CreateKeyFragment(1, "EnemyZone", new Vector3(28f, 2f, 0f));
        CreateKeyFragment(2, "SideDetour", new Vector3(66f, 2.2f, 0f));
        CreateKeyFragment(3, "Terminal", new Vector3(58f, -1.4f, 0f));

        CreateTutorial("TutorialZone_Start", new Vector3(-0.5f, -1.5f, 0f), "A/D para moverte, Espacio para saltar. El click izquierdo dispara; los cristales suman score.");
        CreateTutorial("TutorialZone_Combat", new Vector3(17f, -1.5f, 0f), "Contacto enemigo: retrocede y dispara desde una distancia segura.");
        CreateTutorial("TutorialZone_Gauntlet", new Vector3(73f, -1.5f, 0f), "Tramo final: usa las plataformas y conserva energía para la salida.");

        CreateVoiceZone("VoiceZone_Intro", new Vector3(2f, -1.5f, 0f), "LA VOZ: Señal inestable... NULL-13, mantén el pulso.", 4.5f);
        CreateVoiceZone("VoiceZone_Combat", new Vector3(20f, -1.5f, 0f), "LA VOZ: Contactos hostiles detectados. Dispara antes de que te alcancen.", 4.5f);
        CreateVoiceZone("VoiceZone_Gauntlet", new Vector3(76f, -1.5f, 0f), "LA VOZ: El corredor se estrecha. No desperdicies energía.", 4.5f);
        CreateVoiceZone("VoiceZone_Arena", new Vector3(112f, -1.5f, 0f), "LA VOZ: La arena espera. Algo grande se mueve detrás de la puerta.", 5f);

        var player = CreatePlayer(groundLayer);
        GameObject easyEnemy = CreateEnemy("Enemy_Easy_A", new Vector3(23f,-1.9f,0), new Vector3(21f,-1.9f,0), new Vector3(25f,-1.9f,0), 60f, 6f, 4f, 1.3f, 2.4f);
        GameObject mediumEnemyA = CreateEnemy("Enemy_Medium_A", new Vector3(49f,-1.9f,0), new Vector3(47f,-1.9f,0), new Vector3(51f,-1.9f,0), 80f, 8f, 4.8f, 1.5f, 2.8f);
        GameObject mediumEnemyB = CreateEnemy("Enemy_Medium_B", new Vector3(55f,-1.9f,0), new Vector3(53f,-1.9f,0), new Vector3(57f,-1.9f,0), 80f, 8f, 4.8f, 1.5f, 2.8f);
        GameObject gauntletEnemyA = CreateEnemy("Enemy_Gauntlet_A", new Vector3(80f,-1.9f,0), new Vector3(77f,-1.9f,0), new Vector3(82f,-1.9f,0), 90f, 10f, 5f, 1.6f, 3f);
        GameObject gauntletEnemyB = CreateEnemy("Enemy_Gauntlet_B", new Vector3(87f,-1.9f,0), new Vector3(84f,-1.9f,0), new Vector3(89f,-1.9f,0), 90f, 10f, 5f, 1.6f, 3f);
        GameObject gauntletEnemyC = CreateEnemy("Enemy_Gauntlet_C", new Vector3(94f,-1.9f,0), new Vector3(91f,-1.9f,0), new Vector3(96f,-1.9f,0), 100f, 10f, 5.2f, 1.7f, 3.2f);

        CreateWaveTrigger("WaveTrigger_Easy", new Vector3(18f, -1.5f, 0f), new[] { easyEnemy });
        CreateWaveTrigger("WaveTrigger_Medium", new Vector3(44f, -1.5f, 0f), new[] { mediumEnemyA, mediumEnemyB });
        CreateWaveTrigger("WaveTrigger_Gauntlet", new Vector3(74f, -1.5f, 0f), new[] { gauntletEnemyA, gauntletEnemyB, gauntletEnemyC });

        if (Object.FindAnyObjectByType<EventSystem>() == null)
            Undo.RegisterCreatedObjectUndo(new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule)), "Create EventSystem");

        CreateSimpleHUD();
        BindTutorialPrompts(scene);
        var uiManager = Object.FindAnyObjectByType<UIManager>();
        if (uiManager != null) uiManager.UpdateWeaponUI("Pulse Blaster");

        var camGO = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
        Undo.RegisterCreatedObjectUndo(camGO, "Create Camera");
        camGO.tag = "MainCamera"; camGO.transform.position = new Vector3(0, 1, -10);
        var cam = camGO.GetComponent<Camera>(); cam.orthographic = true; cam.orthographicSize = 5.5f; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.08f,0.1f,0.13f,1f);
        // ConfigureZone03 already applies ParallaxControllerMigrationSetup.ApplyController(camGO.transform, true); no duplicate call here.
        ZoneBackgroundSceneSetup.ConfigureZone03(camGO.transform);
        var follow = camGO.AddComponent<CameraFollow>(); var fSo = new SerializedObject(follow);
        fSo.FindProperty("target").objectReferenceValue = player.transform; fSo.FindProperty("offset").vector3Value = new Vector3(0,1.5f,-10);
        fSo.FindProperty("smoothTime").floatValue = 0.15f; fSo.FindProperty("useBounds").boolValue = true;
        fSo.FindProperty("minBounds").vector2Value = new Vector2(-20f,-10f); fSo.FindProperty("maxBounds").vector2Value = new Vector2(120f,40f);
        fSo.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(scene);
        if (string.IsNullOrEmpty(scene.path)) EditorSceneManager.SaveScene(scene, ScenePath); else EditorSceneManager.SaveScene(scene);
        Selection.activeGameObject = player;
        Debug.Log("[Setup] 03_SubnivelesCorp creada.");
    }

    [MenuItem("Tools/Setup Gameplay Scene 03/Polish Enemies")]
    public static void PolishEnemies()
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        Scene scene = OpenScene03();

        var enemies = CollectScene03Enemies(scene);
        int polished = 0;
        foreach (var enemy in enemies)
        {
            if (enemy == null) continue;
            PolishEnemy(enemy);
            polished++;
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log($"[Setup03] PolishEnemies complete. enemies={polished}");
    }

    [MenuItem("Tools/Setup Gameplay Scene 03/Add Medkits")]
    public static void AddMedkits()
    {
        Scene scene = OpenScene03();

        CreateMedkitIfMissing(scene, "Medkit_03_A", new Vector3(8f, 2f, 0f));
        CreateMedkitIfMissing(scene, "Medkit_03_B", new Vector3(28f, 4f, 0f));

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[Setup03] AddMedkits complete. Medkit_03_A/Medkit_03_B ensured.");
    }

    [MenuItem("Tools/Setup Gameplay Scene 03/Add Boss Key Gate")]
    public static void AddBossKeyGate()
    {
        Scene scene = OpenScene03();

        GameObject goal = FindGoalZoneToScene(scene, "04_BossArena");
        if (goal == null)
        {
            Debug.LogWarning("[Setup03] AddBossKeyGate: GoalZone to 04_BossArena not found in scene 03. Boss gate was not created; BossKey_03 will still be ensured.");
        }

        bool keyCreated = EnsureBossKey03(scene);
        bool gateCreated = EnsureBossGate03(scene, goal);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log($"[Setup03] AddBossKeyGate complete. keyCreated={keyCreated}, gateCreated={gateCreated}, goalFound={goal != null}.");
    }

    [MenuItem("Tools/Setup Gameplay Scene 03/Add Return To 02")]
    public static void AddReturnTo02()
    {
        Scene scene = OpenScene03();

        GameObject existing = FindSceneObjectByName(scene, "ReturnTo02");
        if (existing != null)
        {
            var existingGoal = existing.GetComponent<GoalZone>();
            if (existingGoal != null)
            {
                var existingSo = new SerializedObject(existingGoal);
                var spawnProp = existingSo.FindProperty("targetSpawnPointName");
                if (spawnProp != null && string.IsNullOrEmpty(spawnProp.stringValue))
                {
                    spawnProp.stringValue = "Spawn_From03";
                    existingSo.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(existingGoal);
                    EditorSceneManager.MarkSceneDirty(scene);
                    EditorSceneManager.SaveScene(scene);
                }
            }

            EnsureSpawnPointInScene("Assets/Scenes/02_SubnivelesCorp.unity", "Spawn_From03", "03_SubnivelesCorp");
            OpenScene03();
            Debug.Log("[Setup03] AddReturnTo02: ReturnTo02 already exists; ensured targetSpawnPointName/spawn point.");
            return;
        }

        var go = new GameObject("ReturnTo02");
        Undo.RegisterCreatedObjectUndo(go, "Create ReturnTo02");
        go.transform.position = new Vector3(-6f, 0f, 0f);

        var col = go.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = new Vector2(1.5f, 3f);

        var goal = go.AddComponent<GoalZone>();
        var so = new SerializedObject(goal);
        so.FindProperty("sceneToLoad").stringValue = "02_SubnivelesCorp";
        so.FindProperty("delay").floatValue = 0.5f;
        so.FindProperty("message").stringValue = "Regresando al Subnivel 02...";
        so.FindProperty("triggerVictory").boolValue = false;
        so.FindProperty("requiresSecretKey").boolValue = false;
        so.FindProperty("requiresBossKey").boolValue = false;
        so.FindProperty("targetSpawnPointName").stringValue = "Spawn_From03";
        so.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        EnsureSpawnPointInScene("Assets/Scenes/02_SubnivelesCorp.unity", "Spawn_From03", "03_SubnivelesCorp");
        OpenScene03();
        Debug.Log("[Setup03] AddReturnTo02 complete. ReturnTo02 created.");
    }

    private static void CreateMedkitIfMissing(Scene scene, string name, Vector3 position)
    {
        if (FindSceneObjectByName(scene, name) != null)
            return;

        var go = new GameObject(name);
        Undo.RegisterCreatedObjectUndo(go, "Create Medkit");
        go.transform.position = position;
        go.transform.localScale = new Vector3(0.5f, 0.5f, 1f);

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/2D_sci-fi_weapon/Sprites/green/med_green.png");
        sr.sortingOrder = 6;

        var col = go.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = new Vector2(1f, 1f);

        var pickup = go.AddComponent<Pickup>();
        var so = new SerializedObject(pickup);
        so.FindProperty("scoreValue").intValue = 0;
        so.FindProperty("healAmount").floatValue = 25f;
        so.FindProperty("destroyOnCollect").boolValue = true;
        so.ApplyModifiedPropertiesWithoutUndo();

        if (go.GetComponent<FloatBob>() == null)
            go.AddComponent<FloatBob>();
    }

    private static GameObject FindSceneObjectByName(Scene scene, string name)
    {
        var objects = Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include);
        foreach (var go in objects)
        {
            if (go != null && go.scene == scene && go.name == name)
                return go;
        }

        return null;
    }

    private static GameObject FindGoalZoneToScene(Scene scene, string targetSceneName)
    {
        var goals = Object.FindObjectsByType<GoalZone>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var goal in goals)
        {
            if (goal == null || goal.gameObject.scene != scene) continue;
            var so = new SerializedObject(goal);
            var prop = so.FindProperty("sceneToLoad");
            if (prop != null && prop.stringValue == targetSceneName)
                return goal.gameObject;
        }

        var byName = FindSceneObjectByName(scene, "GoalZone");
        if (byName != null && byName.GetComponent<GoalZone>() != null)
            return byName;

        return null;
    }

    private static void EnsureSpawnPointInScene(string scenePath, string spawnPointName, string forwardSceneName)
    {
        if (string.IsNullOrEmpty(scenePath) || string.IsNullOrEmpty(spawnPointName))
            return;

        if (!System.IO.File.Exists(scenePath))
        {
            Debug.LogWarning($"[Setup03] EnsureSpawnPointInScene: scene not found '{scenePath}'.");
            return;
        }

        Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        if (FindSceneObjectByName(scene, spawnPointName) != null)
            return;

        Vector3 spawnPos = new Vector3(0f, -1.5f, 0f);
        GameObject goal = FindGoalZoneToScene(scene, forwardSceneName);
        if (goal != null)
        {
            spawnPos = goal.transform.position + new Vector3(-5f, 0.5f, 0f);
        }
        else
        {
            Debug.LogWarning($"[Setup03] EnsureSpawnPointInScene: GoalZone to '{forwardSceneName}' not found in '{scenePath}'. Placing '{spawnPointName}' at fallback position.");
        }

        var spawn = new GameObject(spawnPointName);
        Undo.RegisterCreatedObjectUndo(spawn, "Create Spawn Point");
        spawn.transform.position = spawnPos;
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log($"[Setup03] Created spawn point '{spawnPointName}' in '{scenePath}' at {spawnPos}.");
    }

    private static bool EnsureBossKey03(Scene scene)
    {
        if (FindSceneObjectByName(scene, "BossKey_03") != null)
            return false;

        var go = new GameObject("BossKey_03");
        Undo.RegisterCreatedObjectUndo(go, "Create BossKey_03");
        go.transform.position = new Vector3(35f, 2f, 0f);
        go.transform.localScale = Vector3.one;

        var sr = go.AddComponent<SpriteRenderer>();
        Sprite keySprite = LoadSprite("Assets/2D_sci-fi_weapon/Sprites/green/med_green.png");
        if (keySprite == null)
            keySprite = LoadSprite("Assets/SpaceRunner/Effects/Other sprites/Diamond.png");
        sr.sprite = keySprite != null ? keySprite : WhiteSprite();
        sr.color = keySprite != null ? new Color(1f, 0.85f, 0.2f, 1f) : new Color(1f, 0.85f, 0.2f, 1f);
        sr.sortingOrder = 8;

        var col = go.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = new Vector2(0.9f, 0.9f);

        var pickup = go.AddComponent<BossKeyPickup>();
        var so = new SerializedObject(pickup);
        so.FindProperty("destroyOnCollect").boolValue = true;
        so.ApplyModifiedPropertiesWithoutUndo();

        if (go.GetComponent<FloatBob>() == null)
            go.AddComponent<FloatBob>();

        return true;
    }

    private static bool EnsureBossGate03(Scene scene, GameObject goal)
    {
        var existingByName = FindSceneObjectByName(scene, "BossGate_03");
        if (existingByName != null)
        {
            EnsureBossGateComponents(existingByName);
            return false;
        }

        var gates = Object.FindObjectsByType<BossGate>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var gate in gates)
        {
            if (gate != null && gate.gameObject.scene == scene)
            {
                EnsureBossGateComponents(gate.gameObject);
                Debug.Log("[Setup03] AddBossKeyGate: existing BossGate found in scene 03; keeping it.");
                return false;
            }
        }

        Vector3 goalPos = goal != null ? goal.transform.position : new Vector3(117f, -1.5f, 0f);
        Vector3 gatePos = new Vector3(goalPos.x - 2.5f, -0.7f, 0f);

        var root = new GameObject("BossGate_03");
        Undo.RegisterCreatedObjectUndo(root, "Create BossGate_03");
        root.transform.position = gatePos;

        var trigger = root.AddComponent<BoxCollider2D>();
        trigger.isTrigger = true;
        trigger.size = new Vector2(1.2f, 4f);
        trigger.offset = Vector2.zero;

        var door = new GameObject("Door");
        Undo.RegisterCreatedObjectUndo(door, "Create BossGate_03 Door");
        door.transform.SetParent(root.transform, false);
        door.transform.localPosition = Vector3.zero;
        door.transform.localScale = new Vector3(0.5f, 4f, 1f);

        var doorSr = door.AddComponent<SpriteRenderer>();
        doorSr.sprite = WhiteSprite();
        doorSr.color = new Color(1f, 0.75f, 0.15f, 0.85f);
        doorSr.sortingOrder = 4;

        var blocker = door.AddComponent<BoxCollider2D>();
        blocker.isTrigger = false;
        blocker.size = Vector2.one;

        var gateComp = root.AddComponent<BossGate>();
        var so = new SerializedObject(gateComp);
        so.FindProperty("doorVisual").objectReferenceValue = door;
        so.FindProperty("blockingCollider").objectReferenceValue = blocker;
        so.FindProperty("disableWholeObjectOnOpen").boolValue = false;
        var requiresBossKey = so.FindProperty("requiresBossKey");
        if (requiresBossKey != null) requiresBossKey.boolValue = true;
        var requiresAllKeys = so.FindProperty("requiresAllKeys");
        if (requiresAllKeys != null) requiresAllKeys.boolValue = false;
        var msgProp = so.FindProperty("lockedMessage");
        if (msgProp != null && string.IsNullOrEmpty(msgProp.stringValue))
            msgProp.stringValue = "Puerta cerrada. Necesitas la llave del jefe.";
        so.ApplyModifiedPropertiesWithoutUndo();

        return true;
    }

    private static void EnsureBossGateComponents(GameObject gateRoot)
    {
        if (gateRoot == null) return;

        var gate = gateRoot.GetComponent<BossGate>();
        if (gate == null) gate = Undo.AddComponent<BossGate>(gateRoot);

        bool hasTrigger = false;
        var colliders = gateRoot.GetComponents<BoxCollider2D>();
        foreach (var c in colliders)
        {
            if (c != null && c.isTrigger) { hasTrigger = true; break; }
        }
        if (!hasTrigger)
        {
            var trigger = Undo.AddComponent<BoxCollider2D>(gateRoot);
            trigger.isTrigger = true;
            trigger.size = new Vector2(1.2f, 4f);
        }

        Transform doorTransform = gateRoot.transform.Find("Door");
        if (doorTransform == null)
        {
            var door = new GameObject("Door");
            Undo.RegisterCreatedObjectUndo(door, "Create BossGate_03 Door");
            door.transform.SetParent(gateRoot.transform, false);
            door.transform.localPosition = Vector3.zero;
            door.transform.localScale = new Vector3(0.5f, 4f, 1f);
            var sr = door.AddComponent<SpriteRenderer>();
            sr.sprite = WhiteSprite();
            sr.color = new Color(1f, 0.75f, 0.15f, 0.85f);
            sr.sortingOrder = 4;
            var blocker = door.AddComponent<BoxCollider2D>();
            blocker.isTrigger = false;
            blocker.size = Vector2.one;
            doorTransform = door.transform;
        }

        var so = new SerializedObject(gate);
        var doorVisualProp = so.FindProperty("doorVisual");
        var blockingProp = so.FindProperty("blockingCollider");
        var requiresBossKey = so.FindProperty("requiresBossKey");
        if (requiresBossKey != null) requiresBossKey.boolValue = true;
        var requiresAllKeys = so.FindProperty("requiresAllKeys");
        if (requiresAllKeys != null) requiresAllKeys.boolValue = false;
        if (doorVisualProp != null && doorVisualProp.objectReferenceValue == null)
            doorVisualProp.objectReferenceValue = doorTransform.gameObject;
        if (blockingProp != null && blockingProp.objectReferenceValue == null)
            blockingProp.objectReferenceValue = doorTransform.GetComponent<Collider2D>();
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void CreatePlatform(string name, Vector3 pos, Vector3 scale, int layer, System.Action<int,int,int,int> paint, int x, int y, int w, int h)
    {
        var go = new GameObject(name, typeof(BoxCollider2D)); Undo.RegisterCreatedObjectUndo(go, name);
        go.transform.position = pos; go.transform.localScale = scale; go.layer = layer; go.GetComponent<BoxCollider2D>().size = Vector2.one; paint(x,y,w,h);
    }

    private static GameObject CreateBox(string name, Vector3 pos, Vector3 scale, Color color)
    {
        var go = new GameObject(name); Undo.RegisterCreatedObjectUndo(go, name);
        go.transform.position = pos; go.transform.localScale = scale;
        var sr = go.AddComponent<SpriteRenderer>(); sr.sprite = WhiteSprite(); sr.color = color; sr.sortingOrder = 2;
        return go;
    }

    private static void CreateCheckpoint(string name, Vector3 position)
    {
        var checkpoint = CreateBox(name, position, new Vector3(1.2f, 2.2f, 1f), new Color(0.2f, 1f, 0.6f, 0.3f));
        var collider = checkpoint.AddComponent<BoxCollider2D>();
        collider.isTrigger = true;
        collider.size = Vector2.one;
        checkpoint.AddComponent<Checkpoint>();
    }

    private static void CreateScenePortal(string name, Vector3 position, string sceneToLoad, string message)
    {
        var portal = CreateBox(name, position, new Vector3(1.2f, 2.5f, 1f), new Color(0.2f, 0.6f, 1f, 0.18f));
        var col = portal.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = Vector2.one;
        var component = portal.AddComponent<ScenePortal>();
        var so = new SerializedObject(component);
        so.FindProperty("sceneToLoad").stringValue = sceneToLoad;
        so.FindProperty("message").stringValue = message;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void CreateHazardWarning(string name, Vector3 position, Vector3 scale)
    {
        var warning = CreateBox(name, position, scale, new Color(1f, 0.82f, 0.08f, 1f));
        warning.GetComponent<SpriteRenderer>().sortingOrder = 3;
    }

    private static void CreateArenaSign()
    {
        var sign = new GameObject("BossArenaSign");
        Undo.RegisterCreatedObjectUndo(sign, "Create boss arena sign");
        sign.transform.position = new Vector3(117f, 2.2f, 0f);
        var text = sign.AddComponent<TextMesh>();
        text.text = "ARENA SELLADA";
        text.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        text.fontSize = 36;
        text.characterSize = 0.08f;
        text.color = Color.white;
        text.anchor = TextAnchor.MiddleCenter;
        text.alignment = TextAlignment.Center;
        var renderer = sign.GetComponent<MeshRenderer>();
        if (renderer != null) renderer.sortingOrder = 10;
    }

    private static void CreateSparkEmitter(string name, Vector3 pos)
    {
        var go = new GameObject(name);
        Undo.RegisterCreatedObjectUndo(go, name);
        go.transform.position = pos;
        var ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.loop = true;
        main.startLifetime = 0.6f;
        main.startSpeed = 1.2f;
        main.startSize = 0.045f;
        main.startColor = new Color(1f, 0.65f, 0.25f, 0.85f);
        main.maxParticles = 24;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        var emission = ps.emission; emission.rateOverTime = 6f;
        var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Cone; shape.angle = 18f; shape.radius = 0.08f;
        var colLife = ps.colorOverLifetime; colLife.enabled = true;
        var grad = new Gradient();
        grad.SetKeys(
            new[] { new GradientColorKey(new Color(1f,0.85f,0.35f), 0f), new GradientColorKey(new Color(1f,0.35f,0.1f), 1f) },
            new[] { new GradientAlphaKey(0.8f, 0f), new GradientAlphaKey(0f, 1f) });
        colLife.color = grad;
        var renderer = go.GetComponent<ParticleSystemRenderer>(); renderer.sortingOrder = 15;
        var shader = Shader.Find("Sprites/Default"); if (shader == null) shader = Shader.Find("Particles/Standard Unlit");
        if (shader != null) renderer.material = new Material(shader);
    }

    private static void CreateTutorial(string name, Vector3 position, string message)
    {
        var zone = CreateBox(name, position, new Vector3(2.7f, 2.5f, 1f), new Color(0.2f, 0.6f, 1f, 0.12f));
        var collider = zone.AddComponent<BoxCollider2D>();
        collider.isTrigger = true;
        collider.size = Vector2.one;
        var prompt = zone.AddComponent<TutorialPrompt>();
        var serializedPrompt = new SerializedObject(prompt);
        serializedPrompt.FindProperty("message").stringValue = message;
        serializedPrompt.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void CreateVoiceZone(string name, Vector3 position, string message, float duration = 4f)
    {
        var zone = CreateBox(name, position, new Vector3(2.8f, 2.5f, 1f), new Color(0.1f, 1f, 0.3f, 0.08f));
        var collider = zone.AddComponent<BoxCollider2D>();
        collider.isTrigger = true;
        collider.size = Vector2.one;
        var voice = zone.AddComponent<VoiceTrigger>();
        var so = new SerializedObject(voice);
        so.FindProperty("message").stringValue = message;
        so.FindProperty("duration").floatValue = duration;
        so.FindProperty("oneShot").boolValue = true;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void CreateWaveTrigger(string name, Vector3 position, GameObject[] targets)
    {
        var trigger = CreateBox(name, position, new Vector3(1.6f, 6f, 1f), new Color(0.2f, 0.65f, 1f, 0.08f));
        var collider = trigger.AddComponent<BoxCollider2D>();
        collider.isTrigger = true;
        collider.size = Vector2.one;
        var activator = trigger.AddComponent<ZoneActivator>();
        var serializedActivator = new SerializedObject(activator);
        var targetsProperty = serializedActivator.FindProperty("targets");
        targetsProperty.arraySize = targets.Length;
        for (int i = 0; i < targets.Length; i++)
            targetsProperty.GetArrayElementAtIndex(i).objectReferenceValue = targets[i];
        serializedActivator.FindProperty("oneShot").boolValue = true;
        serializedActivator.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void BindTutorialPrompts(Scene scene)
    {
        UIManager uiManager = null;
        var canvases = Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include);
        foreach (var candidate in canvases)
        {
            if (candidate == null || candidate.gameObject.scene != scene || candidate.name != "HUDCanvas") continue;
            uiManager = candidate.GetComponent<UIManager>();
            break;
        }
        if (uiManager == null)
        {
            Debug.LogWarning("[Setup 03] UIManager was not created; tutorial triggers will use their legacy fallback.");
            return;
        }

        var prompts = Object.FindObjectsByType<TutorialPrompt>(FindObjectsInactive.Include);
        foreach (var prompt in prompts)
        {
            if (prompt == null || prompt.gameObject.scene != scene) continue;
            var serializedPrompt = new SerializedObject(prompt);
            serializedPrompt.FindProperty("uiManager").objectReferenceValue = uiManager;
            serializedPrompt.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    private static GameObject CreatePlayer(int groundLayer)
    {
        var player = new GameObject("Player"); Undo.RegisterCreatedObjectUndo(player, "Create Player");
        player.transform.position = new Vector3(-2f, -1.5f, 0); player.tag = "Player";
        var sr = player.AddComponent<SpriteRenderer>(); var idle = LoadSprite("Assets/SpaceRunner/Astronaut/Astronaut_Idle.png");
        if (idle != null) { sr.sprite = idle; sr.color = Color.white; } else { sr.sprite = WhiteSprite(); sr.color = new Color(0.2f,0.85f,0.75f,1f); }
        sr.sortingOrder = 10;
        var rb = player.AddComponent<Rigidbody2D>(); rb.gravityScale = 3f; rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        var col = player.AddComponent<BoxCollider2D>(); col.size = new Vector2(0.72f, 1.7f); col.offset = new Vector2(0f, -0.15f);
        var playerAnimator = player.AddComponent<Animator>();
        playerAnimator.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(AstronautAnimatorSetup.ControllerPath);
        if (player.GetComponent<PlayerAnimatorBridge>() == null)
            player.AddComponent<PlayerAnimatorBridge>();
        player.AddComponent<HealthSystem>();
        var pc = player.AddComponent<PlayerController>();
        var groundCheck = new GameObject("GroundCheck"); groundCheck.transform.SetParent(player.transform); groundCheck.transform.localPosition = new Vector3(0, col.offset.y - col.size.y * 0.5f - 0.05f, 0);
        var meleeCheck = new GameObject("MeleeCheck"); meleeCheck.transform.SetParent(player.transform); meleeCheck.transform.localPosition = new Vector3(0.8f, 0, 0);
        var weaponHolder = new GameObject("WeaponHolder"); weaponHolder.transform.SetParent(player.transform);
        weaponHolder.transform.localPosition = new Vector3(0.35f, -0.15f, 0f); weaponHolder.transform.localScale = Vector3.one * 0.15f;
        var weaponSr = weaponHolder.AddComponent<SpriteRenderer>();
        var weaponSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/2D_sci-fi_weapon/Sprites/blue/gun_blue.png");
        weaponSr.sprite = weaponSprite; weaponSr.sortingOrder = 12; weaponSr.enabled = true;
        weaponHolder.SetActive(true);

        var inputAsset = AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/Settings/InputSystem_Actions.inputactions");
        var so = new SerializedObject(pc);
        so.FindProperty("moveSpeed").floatValue = 6f; so.FindProperty("jumpForce").floatValue = 12f;
        so.FindProperty("groundLayer").intValue = 1 << groundLayer;
        so.FindProperty("groundCheckPoint").objectReferenceValue = groundCheck.transform; so.FindProperty("groundCheckRadius").floatValue = 0.15f;
        so.FindProperty("meleeCheckTransform").objectReferenceValue = meleeCheck.transform; so.FindProperty("meleeCheckRadius").floatValue = 0.6f;
        so.FindProperty("hasWeapon").boolValue = true;
        so.FindProperty("equippedWeaponName").stringValue = "Pulse Blaster";
        so.FindProperty("weaponHolder").objectReferenceValue = weaponHolder.transform;
        so.FindProperty("weaponSpriteRenderer").objectReferenceValue = weaponSr;
        if (weaponSprite != null) so.FindProperty("defaultWeaponSprite").objectReferenceValue = weaponSprite;
        if (inputAsset != null) so.FindProperty("inputActions").objectReferenceValue = inputAsset;
        so.ApplyModifiedPropertiesWithoutUndo();
        return player;
    }

    private static GameObject CreateEnemy(string name, Vector3 pos, Vector3 wpA, Vector3 wpB, float maxHealth = 80f, float contactDamage = 8f, float detectionRadius = 4.5f, float patrolSpeed = 1.5f, float chaseSpeed = 2.8f)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemy_Base.prefab");
        if (prefab == null)
        {
            Debug.LogError("[Setup03] Missing Assets/Prefabs/Enemy_Base.prefab; enemy was not created.");
            return null;
        }

        var enemy = PrefabUtility.InstantiatePrefab(prefab, SceneManager.GetActiveScene()) as GameObject;
        if (enemy == null)
        {
            Debug.LogError($"[Setup03] Failed to instantiate enemy prefab for '{name}'.");
            return null;
        }

        Undo.RegisterCreatedObjectUndo(enemy, "Create " + name);
        enemy.name = name;
        enemy.transform.position = pos;
        var health = enemy.GetComponent<EnemyHealth>();
        var ai = enemy.GetComponent<EnemyAI>();
        if (health == null || ai == null)
        {
            Debug.LogError("[Setup03] Enemy_Base must include EnemyHealth and EnemyAI.");
            Undo.DestroyObjectImmediate(enemy);
            return null;
        }

        var hSo = new SerializedObject(health);
        hSo.FindProperty("maxHealth").floatValue = maxHealth;
        hSo.FindProperty("contactDamage").floatValue = contactDamage;
        hSo.FindProperty("contactCooldown").floatValue = 1.25f;
        hSo.FindProperty("spawnDelay").floatValue = 0f;
        hSo.ApplyModifiedPropertiesWithoutUndo();

        Transform waypointA = enemy.transform.Find("WP_Enemy_Base_A");
        Transform waypointB = enemy.transform.Find("WP_Enemy_Base_B");
        if (waypointA == null || waypointB == null)
        {
            Debug.LogError("[Setup03] Enemy_Base must include its two waypoint children.");
            Undo.DestroyObjectImmediate(enemy);
            return null;
        }
        waypointA.position = wpA;
        waypointB.position = wpB;

        var aiSo = new SerializedObject(ai);
        aiSo.FindProperty("detectionRadius").floatValue = detectionRadius;
        aiSo.FindProperty("patrolSpeed").floatValue = patrolSpeed;
        aiSo.FindProperty("chaseSpeed").floatValue = chaseSpeed;
        aiSo.ApplyModifiedPropertiesWithoutUndo();
        enemy.SetActive(false);
        return enemy;
    }

    private static GameObject CreateHazardPrefab(string name, Vector3 position, Vector3 scale)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Hazard_1.prefab");
        if (prefab == null)
        {
            Debug.LogError("[Setup03] Missing Assets/Prefabs/Hazard_1.prefab.");
            return null;
        }

        var hazard = PrefabUtility.InstantiatePrefab(prefab, SceneManager.GetActiveScene()) as GameObject;
        if (hazard == null)
        {
            Debug.LogError($"[Setup03] Failed to instantiate hazard '{name}'.");
            return null;
        }

        Undo.RegisterCreatedObjectUndo(hazard, "Create " + name);
        hazard.name = name;
        hazard.transform.position = position;
        hazard.transform.localScale = scale;

        var collider = hazard.GetComponent<BoxCollider2D>();
        var hazardComponent = hazard.GetComponent<Hazard>();
        if (collider == null || hazardComponent == null)
        {
            Debug.LogError("[Setup03] Hazard_1 must include BoxCollider2D and Hazard.");
            Undo.DestroyObjectImmediate(hazard);
            return null;
        }

        collider.isTrigger = true;
        collider.size = Vector2.one;
        var serializedHazard = new SerializedObject(hazardComponent);
        serializedHazard.FindProperty("damage").floatValue = 10f;
        serializedHazard.FindProperty("damageCooldown").floatValue = 1.25f;
        serializedHazard.ApplyModifiedPropertiesWithoutUndo();
        return hazard;
    }

    private static void CreateKeyFragment(int id, string location, Vector3 position)
    {
        GameObject keyPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/KeyFragment.prefab");
        if (keyPrefab != null)
        {
            GameObject instance = PrefabUtility.InstantiatePrefab(
                keyPrefab, SceneManager.GetActiveScene()) as GameObject;
            if (instance == null)
            {
                Debug.LogError($"Could not instantiate KeyFragment prefab for fragment {id}.");
                return;
            }

            Undo.RegisterCreatedObjectUndo(instance, "Create Key Fragment");
            instance.name = $"KeyFragment_{id}_{location}";
            instance.transform.position = position;
            SpriteRenderer keyRenderer = instance.GetComponent<SpriteRenderer>();
            if (keyRenderer != null)
                keyRenderer.color = new Color(1f, 0.05f, 0.72f, 1f);
            KeyFragment key = instance.GetComponent<KeyFragment>();
            if (key == null)
            {
                Debug.LogError("KeyFragment prefab is missing KeyFragment.");
                return;
            }
            var keyData = new SerializedObject(key);
            keyData.FindProperty("id").intValue = id;
            keyData.ApplyModifiedPropertiesWithoutUndo();
            return;
        }

        var go = new GameObject($"KeyFragment_{id}_{location}");
        Undo.RegisterCreatedObjectUndo(go, "Create Key Fragment");
        go.transform.position = position;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = LoadSprite("Assets/SpaceRunner/Effects/Other sprites/Diamond.png");
        if (sr.sprite == null) sr.sprite = WhiteSprite();
        sr.color = new Color(1f, 0.05f, 0.72f, 1f);
        sr.sortingOrder = 7;
        var col = go.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = new Vector2(0.8f, 0.8f);
        var fragment = go.AddComponent<KeyFragment>();
        var so = new SerializedObject(fragment);
        so.FindProperty("id").intValue = id;
        so.ApplyModifiedPropertiesWithoutUndo();
        go.AddComponent<FloatBob>();
    }

    private static void CreateProp(string name, string assetPath, Vector3 pos, int score, float heal)
    {
        if (heal > 0f && score == 0)
        {
            GameObject healthPackPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/HealthPack.prefab");
            if (healthPackPrefab != null)
            {
                GameObject medkit = PrefabUtility.InstantiatePrefab(
                    healthPackPrefab, SceneManager.GetActiveScene()) as GameObject;
                if (medkit == null)
                {
                    Debug.LogError($"Could not instantiate HealthPack prefab for {name}.");
                    return;
                }

                Undo.RegisterCreatedObjectUndo(medkit, "Create " + name);
                medkit.name = name;
                medkit.transform.position = pos;
                Pickup pickup = medkit.GetComponent<Pickup>();
                if (pickup == null)
                {
                    Debug.LogError("HealthPack prefab is missing Pickup.");
                    return;
                }

                var pickupData = new SerializedObject(pickup);
                pickupData.FindProperty("scoreValue").intValue = score;
                pickupData.FindProperty("healAmount").floatValue = heal;
                pickupData.FindProperty("persistentId").stringValue =
                    $"{SceneManager.GetActiveScene().name}/{name}";
                pickupData.ApplyModifiedPropertiesWithoutUndo();
                return;
            }
        }

        var s = LoadSprite(assetPath); if (s == null) return;
        var go = new GameObject(name); Undo.RegisterCreatedObjectUndo(go, name);
        go.transform.position = pos; var sr = go.AddComponent<SpriteRenderer>(); sr.sprite = s; sr.sortingOrder = 6;
        var col = go.AddComponent<BoxCollider2D>(); col.isTrigger = true; col.size = new Vector2(0.8f,0.8f);
        var p = go.AddComponent<Pickup>(); var so = new SerializedObject(p); so.FindProperty("scoreValue").intValue = score; so.FindProperty("healAmount").floatValue = heal; so.ApplyModifiedPropertiesWithoutUndo();
        go.AddComponent<FloatBob>();
    }

    private static void CreateSimpleHUD()
    {
        var canvasGO = new GameObject("HUDCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Undo.RegisterCreatedObjectUndo(canvasGO, "Create HUD");
        canvasGO.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGO.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1920,1080);
        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); if (font == null) font = Resources.GetBuiltinResource<Font>("Arial.ttf");

        var bg = new GameObject("HealthBarBG", typeof(RectTransform), typeof(Image)); bg.transform.SetParent(canvasGO.transform, false);
        bg.GetComponent<Image>().color = new Color(0.08f,0.1f,0.14f,0.9f);
        var bgRt = bg.GetComponent<RectTransform>(); bgRt.anchorMin = new Vector2(0,1); bgRt.anchorMax = new Vector2(0,1); bgRt.pivot = new Vector2(0,1); bgRt.anchoredPosition = new Vector2(40,-40); bgRt.sizeDelta = new Vector2(420,34);
        var fill = new GameObject("HealthBarFill", typeof(RectTransform), typeof(Image)); fill.transform.SetParent(bg.transform, false);
        var fillImg = fill.GetComponent<Image>(); fillImg.type = Image.Type.Filled; fillImg.fillMethod = Image.FillMethod.Horizontal; fillImg.fillAmount = 1f; fillImg.color = new Color(0.2f,0.9f,0.45f,1f);
        var fillRt = fill.GetComponent<RectTransform>(); fillRt.anchorMin = Vector2.zero; fillRt.anchorMax = Vector2.one; fillRt.offsetMin = new Vector2(3,3); fillRt.offsetMax = new Vector2(-3,-3);
        var hp = CreateText(bg.transform, "HealthText", font, 22, TextAnchor.MiddleCenter, Color.white, "HP 100%"); Stretch(hp.rectTransform);
        var score = CreateText(canvasGO.transform, "ScoreText", font, 30, TextAnchor.UpperRight, Color.white, "SCORE: 0");
        var scoreRt = score.rectTransform; scoreRt.anchorMin = new Vector2(1,1); scoreRt.anchorMax = new Vector2(1,1); scoreRt.pivot = new Vector2(1,1); scoreRt.anchoredPosition = new Vector2(-40,-40); scoreRt.sizeDelta = new Vector2(300,40);
        var reboots = CreateText(canvasGO.transform, "RebootsText", font, 24, TextAnchor.UpperLeft, new Color(1f,0.85f,0.35f), "REBOOTS: 3");
        var rRt = reboots.rectTransform; rRt.anchorMin = new Vector2(0,1); rRt.anchorMax = new Vector2(0,1); rRt.pivot = new Vector2(0,1); rRt.anchoredPosition = new Vector2(40,-82); rRt.sizeDelta = new Vector2(300,32);
        var weapon = CreateText(canvasGO.transform, "WeaponText", font, 22, TextAnchor.UpperLeft, new Color(0.6f,0.85f,1f), "ARMA: PULSE BLASTER");
        var wRt = weapon.rectTransform; wRt.anchorMin = new Vector2(0,1); wRt.anchorMax = new Vector2(0,1); wRt.pivot = new Vector2(0,1); wRt.anchoredPosition = new Vector2(40,-118); wRt.sizeDelta = new Vector2(360,32);
        var tut = CreateText(canvasGO.transform, "TutorialText", font, 28, TextAnchor.LowerCenter, Color.white, ""); var tutRt = tut.rectTransform;
        tutRt.anchorMin = new Vector2(0.5f,0); tutRt.anchorMax = new Vector2(0.5f,0); tutRt.pivot = new Vector2(0.5f,0); tutRt.anchoredPosition = new Vector2(0,50); tutRt.sizeDelta = new Vector2(1400,70); tut.gameObject.SetActive(false);

        var voicePanel = new GameObject("VoiceConsolePanel", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
        voicePanel.transform.SetParent(canvasGO.transform, false);
        voicePanel.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.35f);
        var voicePanelRt = voicePanel.GetComponent<RectTransform>();
        voicePanelRt.anchorMin = new Vector2(0f, 0f); voicePanelRt.anchorMax = new Vector2(0f, 0f);
        voicePanelRt.pivot = new Vector2(0f, 0f); voicePanelRt.anchoredPosition = new Vector2(40f, 40f); voicePanelRt.sizeDelta = new Vector2(760f, 110f);
        var voiceCg = voicePanel.GetComponent<CanvasGroup>(); voiceCg.alpha = 0f;
        var voice = CreateText(voicePanel.transform, "VoiceConsoleText", font, 22, TextAnchor.LowerLeft, new Color(0.2f, 1f, 0.35f, 1f), "");
        voice.horizontalOverflow = HorizontalWrapMode.Wrap; voice.verticalOverflow = VerticalWrapMode.Overflow;
        var voiceRt = voice.rectTransform; voiceRt.anchorMin = Vector2.zero; voiceRt.anchorMax = Vector2.one; voiceRt.offsetMin = new Vector2(14f, 10f); voiceRt.offsetMax = new Vector2(-14f, -10f);

        var damageVignetteGO = new GameObject("DamageVignette", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
        damageVignetteGO.transform.SetParent(canvasGO.transform, false);
        var damageVignetteImage = damageVignetteGO.GetComponent<Image>();
        damageVignetteImage.color = new Color(0.8f, 0.05f, 0.05f, 1f);
        damageVignetteImage.raycastTarget = false;
        var damageVignetteRt = damageVignetteGO.GetComponent<RectTransform>();
        damageVignetteRt.anchorMin = Vector2.zero; damageVignetteRt.anchorMax = Vector2.one; damageVignetteRt.offsetMin = Vector2.zero; damageVignetteRt.offsetMax = Vector2.zero;
        var damageVignetteGroup = damageVignetteGO.GetComponent<CanvasGroup>();
        damageVignetteGroup.alpha = 0f; damageVignetteGroup.blocksRaycasts = false; damageVignetteGroup.interactable = false;

        var reticleGO = new GameObject("Reticle", typeof(RectTransform), typeof(Image));
        reticleGO.transform.SetParent(canvasGO.transform, false);
        var reticleImage = reticleGO.GetComponent<Image>();
        reticleImage.color = new Color(0.9f, 1f, 0.95f, 0.85f);
        reticleImage.raycastTarget = false;
        var reticleRt = reticleGO.GetComponent<RectTransform>();
        reticleRt.anchorMin = new Vector2(0.5f, 0.5f); reticleRt.anchorMax = new Vector2(0.5f, 0.5f);
        reticleRt.pivot = new Vector2(0.5f, 0.5f); reticleRt.anchoredPosition = Vector2.zero; reticleRt.sizeDelta = new Vector2(24f, 24f);

        var ui = canvasGO.AddComponent<UIManager>(); var uiSo = new SerializedObject(ui);
        uiSo.FindProperty("healthBarImage").objectReferenceValue = fillImg; uiSo.FindProperty("healthBarFill").objectReferenceValue = fillImg;
        uiSo.FindProperty("healthText").objectReferenceValue = hp; uiSo.FindProperty("scoreText").objectReferenceValue = score; uiSo.FindProperty("rebootsText").objectReferenceValue = reboots; uiSo.FindProperty("weaponText").objectReferenceValue = weapon; uiSo.FindProperty("tutorialText").objectReferenceValue = tut;
        uiSo.FindProperty("voiceText").objectReferenceValue = voice; uiSo.FindProperty("voiceCanvasGroup").objectReferenceValue = voiceCg;
        uiSo.FindProperty("damageVignetteGroup").objectReferenceValue = damageVignetteGroup;
        uiSo.FindProperty("reticle").objectReferenceValue = reticleGO;
        uiSo.ApplyModifiedPropertiesWithoutUndo();
    }

    private static Text CreateText(Transform parent, string name, Font font, int size, TextAnchor anchor, Color color, string text)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Text)); go.transform.SetParent(parent, false);
        var t = go.GetComponent<Text>(); t.font = font; t.fontSize = size; t.alignment = anchor; t.color = color; t.text = text; return t;
    }

    private static void Stretch(RectTransform rt) { rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero; }

    private static Sprite _white;
    private static Sprite WhiteSprite()
    {
        if (_white != null) return _white;
        var tex = new Texture2D(1,1,TextureFormat.RGBA32,false); tex.SetPixel(0,0,Color.white); tex.Apply(); tex.name="RW";
        _white = Sprite.Create(tex, new Rect(0,0,1,1), new Vector2(0.5f,0.5f), 1f); _white.name="RWS"; return _white;
    }
    private static Sprite LoadSprite(string assetPath) => AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
    private static Sprite[] LoadSprites(string assetPath)
    {
        var assets = AssetDatabase.LoadAllAssetsAtPath(assetPath); var list = new System.Collections.Generic.List<Sprite>();
        foreach (var a in assets) if (a is Sprite s) list.Add(s); list.Sort((a,b)=>string.CompareOrdinal(a.name,b.name)); return list.ToArray();
    }
    private static Sprite PickSolidTile(Sprite[] sprites)
    {
        if (sprites == null || sprites.Length == 0) return null;
        foreach (var s in sprites) { try { var rect=s.rect; var c=s.texture.GetPixel(Mathf.RoundToInt(rect.x+rect.width*0.5f), Mathf.RoundToInt(rect.y+rect.height*0.5f)); if (c.a>0.8f) return s; } catch {} }
        return sprites[0];
    }
    private static int EnsureLayer(string layerName)
    {
        int layer = LayerMask.NameToLayer(layerName); if (layer >= 0) return layer;
        var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        var layersProp = tagManager.FindProperty("layers");
        for (int i = 8; i < layersProp.arraySize; i++) { var e = layersProp.GetArrayElementAtIndex(i); if (string.IsNullOrEmpty(e.stringValue)) { e.stringValue = layerName; tagManager.ApplyModifiedProperties(); return i; } }
        Debug.LogWarning("No free layer slot for " + layerName); return 0;
    }

    private static bool HasGeneratedContent(Scene scene)
    {
        var objects = Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include);
        foreach (var go in objects)
            if (go != null && go.scene == scene && IsGeneratedObjectName(go.name)) return true;
        return false;
    }

    private static void ClearGeneratedContent(Scene scene)
    {
        var objects = Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include);
        foreach (var go in objects)
        {
            if (go == null || go.scene != scene || !IsGeneratedObjectName(go.name)) continue;
            Undo.DestroyObjectImmediate(go);
        }
    }

    private static Scene OpenScene03()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (!scene.path.EndsWith("03_SubnivelesCorp.unity"))
        {
            if (System.IO.File.Exists(ScenePath))
                scene = EditorSceneManager.OpenScene(ScenePath);
            else
                scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }

        return scene;
    }

    private static System.Collections.Generic.List<GameObject> CollectScene03Enemies(Scene scene)
    {
        var results = new System.Collections.Generic.List<GameObject>();
        var objects = Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include);
        foreach (var go in objects)
        {
            if (go == null || go.scene != scene) continue;
            bool isEnemy = go.name.StartsWith("Enemy_") || go.GetComponent<EnemyHealth>() != null || go.GetComponent<EnemyAI>() != null;
            if (!isEnemy) continue;
            results.Add(go);
        }

        return results;
    }

    private static void PolishEnemy(GameObject enemy)
    {
        EnsureEnemyAnimator(enemy);
        ConfigureEnemyAI(enemy);
        EnsureAttackParticles(enemy);
    }

    private static void EnsureEnemyAnimator(GameObject enemy)
    {
        var animator = enemy.GetComponent<SimpleSpriteAnimator>();
        if (animator == null)
            animator = Undo.AddComponent<SimpleSpriteAnimator>(enemy);

        Sprite[] frames = ResolveEnemyFrames(enemy);
        if (frames == null || frames.Length == 0)
            return;

        var so = new SerializedObject(animator);
        var framesProp = so.FindProperty("frames");
        framesProp.arraySize = frames.Length;
        for (int i = 0; i < frames.Length; i++)
            framesProp.GetArrayElementAtIndex(i).objectReferenceValue = frames[i];

        SetFloatIfExists(so, "framesPerSecond", 8f);
        SetBoolIfExists(so, "loop", true);
        SetBoolIfExists(so, "playOnAwake", true);
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static Sprite[] ResolveEnemyFrames(GameObject enemy)
    {
        string name = enemy != null ? enemy.name : string.Empty;
        string upperName = name.ToUpperInvariant();
        var sr = enemy != null ? enemy.GetComponent<SpriteRenderer>() : null;
        string spriteName = sr != null && sr.sprite != null ? sr.sprite.name.ToUpperInvariant() : string.Empty;

        bool isB = upperName.Contains("B") || spriteName.Contains("EA6");
        bool isC = upperName.Contains("C") || spriteName.Contains("EA3");

        if (isB)
            return LoadEnemyFrames(new[] { "EA6 1.png", "EA6 2.png", "EA6 3.png", "EA6 4.png" });

        if (isC)
            return LoadEnemyFrames(new[] { "EA3.PNG", "EA3 1.PNG", "EA3 2.PNG", "EA3 3.PNG", "EA3 4.PNG" });

        if (spriteName.Contains("EA6"))
            return LoadEnemyFrames(new[] { "EA6 1.png", "EA6 2.png", "EA6 3.png", "EA6 4.png" });
        if (spriteName.Contains("EA3"))
            return LoadEnemyFrames(new[] { "EA3.PNG", "EA3 1.PNG", "EA3 2.PNG", "EA3 3.PNG", "EA3 4.PNG" });

        return System.Array.Empty<Sprite>();
    }

    private static Sprite[] LoadEnemyFrames(string[] fileNames)
    {
        var list = new System.Collections.Generic.List<Sprite>();
        foreach (string fileName in fileNames)
        {
            if (string.IsNullOrEmpty(fileName)) continue;
            string path = "Assets/Robot Shooting Game/Enemies/" + fileName;
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite != null)
                list.Add(sprite);
        }

        return list.ToArray();
    }

    private static void ConfigureEnemyAI(GameObject enemy)
    {
        var ai = enemy.GetComponent<EnemyAI>();
        if (ai == null) return;

        var so = new SerializedObject(ai);
        SetBoolIfExists(so, "canAttack", true);

        var attackRange = so.FindProperty("attackRange");
        if (attackRange != null && attackRange.floatValue < 6f)
            attackRange.floatValue = 6.5f;

        SetFloatIfExists(so, "attackCooldown", 1.8f);
        SetFloatIfExists(so, "projectileDamage", 8f);
        SetFloatIfExists(so, "projectileSpeed", 7f);

        var detectionRadius = so.FindProperty("detectionRadius");
        if (detectionRadius != null && detectionRadius.floatValue < 7f)
            detectionRadius.floatValue = 7f;

        var chaseSpeed = so.FindProperty("chaseSpeed");
        if (chaseSpeed != null && chaseSpeed.floatValue < 3.5f)
            chaseSpeed.floatValue = 3.5f;

        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void EnsureAttackParticles(GameObject enemy)
    {
        Transform existing = enemy.transform.Find("AttackParticles");
        GameObject particlesGO;
        if (existing != null)
        {
            particlesGO = existing.gameObject;
        }
        else
        {
            particlesGO = new GameObject("AttackParticles");
            Undo.RegisterCreatedObjectUndo(particlesGO, "Create AttackParticles");
            particlesGO.transform.SetParent(enemy.transform, false);
            particlesGO.transform.localPosition = Vector3.zero;
        }

        var ps = particlesGO.GetComponent<ParticleSystem>();
        if (ps == null)
            ps = Undo.AddComponent<ParticleSystem>(particlesGO);

        ConfigureAttackParticleSystem(ps);

        var damage = particlesGO.GetComponent<ParticleContactDamage>();
        if (damage == null)
            damage = Undo.AddComponent<ParticleContactDamage>(particlesGO);

        var damageSo = new SerializedObject(damage);
        SetFloatIfExists(damageSo, "damage", 8f);
        SetFloatIfExists(damageSo, "hitCooldown", 0.25f);
        damageSo.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void ConfigureAttackParticleSystem(ParticleSystem ps)
    {
        if (ps == null) return;

        var main = ps.main;
        main.loop = false;
        main.playOnAwake = false;
        main.startSpeed = 5f;
        main.startLifetime = 0.6f;
        main.startSize = 0.12f;
        main.startColor = new Color(1f, 0.45f, 0.1f, 1f);
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 32;

        var emission = ps.emission;
        emission.enabled = true;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)6) });

        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 15f;
        shape.radius = 0.05f;

        var collision = ps.collision;
        collision.enabled = true;
        collision.type = ParticleSystemCollisionType.World;
        collision.mode = ParticleSystemCollisionMode.Collision2D;
        collision.collidesWith = ~0;
        collision.sendCollisionMessages = true;
        collision.dampen = 0.5f;
        collision.bounce = 0f;
        collision.lifetimeLoss = 1f;

        var renderer = ps.GetComponent<ParticleSystemRenderer>();
        if (renderer != null)
        {
            renderer.sortingOrder = 20;
            var shader = Shader.Find("Sprites/Default");
            if (shader == null) shader = Shader.Find("Particles/Standard Unlit");
            if (shader != null && (renderer.sharedMaterial == null || renderer.sharedMaterial.shader != shader))
                renderer.material = new Material(shader);
        }

        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
    }

    private static void SetFloatIfExists(SerializedObject so, string propertyName, float value)
    {
        var prop = so.FindProperty(propertyName);
        if (prop != null)
            prop.floatValue = value;
    }

    private static void SetBoolIfExists(SerializedObject so, string propertyName, bool value)
    {
        var prop = so.FindProperty(propertyName);
        if (prop != null)
            prop.boolValue = value;
    }

    private static bool IsGeneratedObjectName(string objectName)
    {
        return objectName == "GameplayRoot" || objectName == "Player" || objectName == "Ground" ||
            objectName == "BG_Far" || objectName == "BG_Mid" || objectName == "BG_Near" || objectName == "BG_Foreground" ||
            objectName == "Main Camera" || objectName == "Grid" || objectName == "Tilemap" ||
            objectName == "EventSystem" || objectName == "HUDCanvas" || objectName == "GoalZone" ||
            objectName == "BossArenaPlaceholder" || objectName == "BossArenaSign" || objectName.StartsWith("Enemy_") ||
            objectName.StartsWith("WP_") || objectName.StartsWith("Hazard_") ||
            objectName.StartsWith("HazardWarning_") || objectName.StartsWith("Platform_") ||
            objectName.StartsWith("Prop_") || objectName.StartsWith("Checkpoint_") || objectName.StartsWith("KeyFragment_") ||
            objectName.StartsWith("TutorialZone") || objectName.StartsWith("VoiceZone_") || objectName.StartsWith("WaveTrigger_") ||
            objectName.StartsWith("ScenePortal_") || objectName.StartsWith("BossKey_") || objectName.StartsWith("BossGate_") ||
            objectName == "ReturnTo02";
    }
}
