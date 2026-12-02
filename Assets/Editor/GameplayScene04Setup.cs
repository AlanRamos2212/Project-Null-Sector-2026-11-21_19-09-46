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
/// Crea la escena 04_BossArena - arena preparada para el Mecha-stone Golem.
/// Menú: Tools/Setup Gameplay Scene 04
/// </summary>
public static class GameplayScene04Setup
{
    private const string ScenePath = "Assets/Scenes/04_BossArena.unity";

    [MenuItem("Tools/Setup Gameplay Scene 04/Apply Enemy Folder Sprites")]
    public static void ApplyEnemyFolderSprites()
    {
        if (!System.IO.File.Exists(ScenePath))
        {
            Debug.LogError("[Setup04] Scene not found: " + ScenePath);
            return;
        }

        Scene scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath)
            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        WaveManager manager = FindSceneComponent<WaveManager>(scene);
        if (manager == null || manager.gameObject.scene != scene)
        {
            Debug.LogError("[Setup04] WaveManager was not found in 04_BossArena.");
            return;
        }

        int configured = ApplyBossArenaEnemyAppearances(manager);
        if (configured <= 0) return;

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log($"[Setup04] Applied animated enemy sprites to {configured} wave enemies in 04_BossArena.");
    }

    [MenuItem("Tools/Setup Gameplay Scene 04")]
    public static void Setup()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (!scene.path.EndsWith("04_BossArena.unity"))
        {
            if (System.IO.File.Exists(ScenePath)) scene = EditorSceneManager.OpenScene(ScenePath);
            else scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }

        if (HasGeneratedContent(scene))
        {
            bool replace = Application.isBatchMode || EditorUtility.DisplayDialog(
                "Setup Gameplay Scene 04",
                "Se encontraron objetos reservados de esta plantilla (Player, Ground, HUDCanvas, BossArena, etc.). Se reemplazarán; guarda trabajo manual antes de continuar.",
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
        ground.transform.position = new Vector3(12f, -3f, 0); ground.transform.localScale = new Vector3(40f, 1f, 1f);
        ground.layer = groundLayer; ground.GetComponent<BoxCollider2D>().size = Vector2.one;
        PaintRect(-8, -4, 40, 1);

        CreatePlatform("Platform_Arena_L", new Vector3(4f, -0.5f, 0), new Vector3(4f, 0.6f, 1f), groundLayer, PaintRect, 2, -1, 4, 1);
        CreatePlatform("Platform_Arena_R", new Vector3(20f, -0.5f, 0), new Vector3(4f, 0.6f, 1f), groundLayer, PaintRect, 18, -1, 4, 1);

        CreateWall("Wall_Left", new Vector3(-7.5f, 1.5f, 0), new Vector3(1f, 10f, 1f));
        CreateWall("Wall_Right", new Vector3(31.5f, 1.5f, 0), new Vector3(1f, 10f, 1f));
        CreateArenaDressing();

        CreateCheckpoint("Checkpoint_Arena", new Vector3(0f, -1.5f, 0f));
        CreateScenePortal("ScenePortal_Return03", new Vector3(-4.5f, -1.5f, 0f), "03_SubnivelesCorp", "Regresando al subnivel 03.");
        CreateTutorial("TutorialZone_Arena", new Vector3(2f, -1.5f, 0f), "Esquiva el aviso naranja. La línea roja marca el láser: sal de su altura antes del impacto y ataca durante la recuperación.");
        CreateKeyFragment(4, "PreBoss", new Vector3(7.5f, -1.4f, 0f));

        var player = CreatePlayer(groundLayer);
        CreateSimpleHUD();

        BossGate exitGate = CreateBossExitGate();
        var boss = CreateBoss(player.transform, exitGate);
        EnsureBossWaveFlow(scene, boss.GetComponent<BossGolemController>());
        CreateSparkEmitter("SparkEmitter_L", new Vector3(6f, 2.5f, 0f));
        CreateSparkEmitter("SparkEmitter_R", new Vector3(22f, 2.5f, 0f));
        CreateVoiceZone("VoiceZone_Boss", new Vector3(8f, -1.5f, 0f), "LA VOZ: Firma masiva detectada. El Golem no debe alcanzarte.", 5f);

        if (Object.FindAnyObjectByType<EventSystem>() == null)
            Undo.RegisterCreatedObjectUndo(new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule)), "Create EventSystem");

        BindTutorialPrompts(scene);

        var camGO = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
        Undo.RegisterCreatedObjectUndo(camGO, "Create Camera");
        camGO.tag = "MainCamera"; camGO.transform.position = new Vector3(0, 1, -10);
        var cam = camGO.GetComponent<Camera>(); cam.orthographic = true; cam.orthographicSize = 7.5f; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.05f, 0.06f, 0.08f, 1f);
        ZoneBackgroundSceneSetup.ConfigureZone04(camGO.transform);
        var follow = camGO.AddComponent<CameraFollow>(); var fSo = new SerializedObject(follow);
        fSo.FindProperty("target").objectReferenceValue = player.transform; fSo.FindProperty("offset").vector3Value = new Vector3(0,1.5f,-10);
        fSo.FindProperty("smoothTime").floatValue = 0.15f; fSo.FindProperty("useBounds").boolValue = true;
        fSo.FindProperty("minBounds").vector2Value = new Vector2(5.85f,-0.5f); fSo.FindProperty("maxBounds").vector2Value = new Vector2(18f,2.5f);
        fSo.ApplyModifiedPropertiesWithoutUndo();

        EnsureManagers(scene);
        EnsureInBuildSettings(ScenePath);

        EditorSceneManager.MarkSceneDirty(scene);
        if (string.IsNullOrEmpty(scene.path)) EditorSceneManager.SaveScene(scene, ScenePath); else EditorSceneManager.SaveScene(scene);
        Selection.activeGameObject = player;
        Debug.Log("[Setup] 04_BossArena creada.");
    }

    [MenuItem("Tools/Setup Gameplay Scene 04/Add Return To 03")]
    public static void AddReturnTo03()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (!scene.path.EndsWith("04_BossArena.unity"))
        {
            if (System.IO.File.Exists(ScenePath))
                scene = EditorSceneManager.OpenScene(ScenePath);
            else
            {
                Debug.LogWarning("[Setup04] AddReturnTo03: scene 04_BossArena not found.");
                return;
            }
        }

        GameObject existing = FindSceneObjectByName(scene, "ReturnTo03");
        if (existing != null)
        {
            var existingGoal = existing.GetComponent<GoalZone>();
            if (existingGoal != null)
            {
                var existingSo = new SerializedObject(existingGoal);
                var spawnProp = existingSo.FindProperty("targetSpawnPointName");
                if (spawnProp != null && string.IsNullOrEmpty(spawnProp.stringValue))
                {
                    spawnProp.stringValue = "Spawn_From04";
                    existingSo.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(existingGoal);
                    EditorSceneManager.MarkSceneDirty(scene);
                    EditorSceneManager.SaveScene(scene);
                }
            }

            EnsureSpawnPointInScene("Assets/Scenes/03_SubnivelesCorp.unity", "Spawn_From04", "04_BossArena");
            OpenScene04();
            Debug.Log("[Setup04] AddReturnTo03: ReturnTo03 already exists; ensured targetSpawnPointName/spawn point.");
            return;
        }

        var go = new GameObject("ReturnTo03");
        Undo.RegisterCreatedObjectUndo(go, "Create ReturnTo03");
        go.transform.position = new Vector3(-8f, -1f, 0f);

        var col = go.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = new Vector2(1.5f, 3f);

        var goal = go.AddComponent<GoalZone>();
        var so = new SerializedObject(goal);
        so.FindProperty("sceneToLoad").stringValue = "03_SubnivelesCorp";
        so.FindProperty("delay").floatValue = 0.5f;
        so.FindProperty("message").stringValue = "Regresando al Subnivel 03...";
        so.FindProperty("triggerVictory").boolValue = false;
        so.FindProperty("targetSpawnPointName").stringValue = "Spawn_From04";
        so.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        EnsureSpawnPointInScene("Assets/Scenes/03_SubnivelesCorp.unity", "Spawn_From04", "04_BossArena");
        OpenScene04();
        Debug.Log("[Setup04] AddReturnTo03 complete. ReturnTo03 created.");
    }

    [MenuItem("Tools/Setup Gameplay Scene 04/Ensure Polish")]
    public static void EnsurePolish()
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        if (!System.IO.File.Exists(ScenePath))
        {
            Debug.LogWarning("[Setup04] Scene not found: " + ScenePath);
            return;
        }

        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        EnsureManagers(scene);

        bool hasEventSystem = false;
        var eventSystems = Object.FindObjectsByType<EventSystem>(FindObjectsInactive.Include);
        foreach (var es in eventSystems)
        {
            if (es != null && es.gameObject.scene == scene)
            {
                hasEventSystem = true;
                break;
            }
        }

        if (!hasEventSystem)
        {
            var esGO = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            Undo.RegisterCreatedObjectUndo(esGO, "Create EventSystem");
            EditorUtility.SetDirty(esGO);
            Debug.Log("[Setup04] Added EventSystem.");
        }

        GameObject player = null;
        foreach (var root in scene.GetRootGameObjects())
        {
            if (root != null && root.name == "Player")
            {
                player = root;
                break;
            }
        }

        if (player != null)
        {
            var animator = player.GetComponent<Animator>();
            if (animator != null)
            {
                var controller = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/Animations/Astronaut/Astronaut.controller");
                if (controller != null && animator.runtimeAnimatorController != controller)
                {
                    animator.runtimeAnimatorController = controller;
                    EditorUtility.SetDirty(animator);
                }
            }

            if (player.GetComponent<PlayerAnimatorBridge>() == null)
            {
                Undo.AddComponent<PlayerAnimatorBridge>(player);
                EditorUtility.SetDirty(player);
            }
        }

        BossGolemController bossController = null;
        foreach (var root in scene.GetRootGameObjects())
        {
            if (root != null && root.name == "Boss_MechaGolem")
            {
                bossController = root.GetComponent<BossGolemController>();
                break;
            }
        }

        if (bossController == null)
        {
            var bosses = Object.FindObjectsByType<BossGolemController>(FindObjectsInactive.Include);
            foreach (var boss in bosses)
            {
                if (boss != null && boss.gameObject.scene == scene)
                {
                    bossController = boss;
                    break;
                }
            }
        }

        EnsureBossWaveFlow(scene, bossController);

        if (bossController != null)
        {
            var bossSo = new SerializedObject(bossController);
            bool changed = false;
            bool followChanged = false;

            var bossAnimator = bossController.GetComponent<Animator>();
            if (bossAnimator != null)
            {
                var golemController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/Animations/MechaGolem/Golem.controller");
                if (golemController != null && bossAnimator.runtimeAnimatorController != golemController)
                {
                    bossAnimator.runtimeAnimatorController = golemController;
                    EditorUtility.SetDirty(bossAnimator);
                    changed = true;
                    Debug.Log("[Setup04] Boss animator verified");
                }
            }

            var laserHitDelayProp = bossSo.FindProperty("laserHitDelay");
            if (laserHitDelayProp != null && laserHitDelayProp.floatValue < 0.25f)
            {
                laserHitDelayProp.floatValue = 0.25f;
                changed = true;
                Debug.Log("[Setup04] Boss laserHitDelay tuned");
            }

            var followPlayerProp = bossSo.FindProperty("followPlayer");
            if (followPlayerProp != null && !followPlayerProp.boolValue)
            {
                followPlayerProp.boolValue = true;
                followChanged = true;
            }

            var moveSpeedProp = bossSo.FindProperty("moveSpeed");
            if (moveSpeedProp != null && !Mathf.Approximately(moveSpeedProp.floatValue, 2.5f))
            {
                moveSpeedProp.floatValue = 4f;
                followChanged = true;
            }

            var minFollowXProp = bossSo.FindProperty("minFollowX");
            if (minFollowXProp != null && !Mathf.Approximately(minFollowXProp.floatValue, -3f))
            {
                minFollowXProp.floatValue = -3f;
                followChanged = true;
            }

            var maxFollowXProp = bossSo.FindProperty("maxFollowX");
            if (maxFollowXProp != null && !Mathf.Approximately(maxFollowXProp.floatValue, 27f))
            {
                maxFollowXProp.floatValue = 27f;
                followChanged = true;
            }

            if (followChanged)
            {
                changed = true;
                Debug.Log("[Setup04] Boss follow tuned");
            }

            bool bossCollidersChanged = false;
            Collider2D[] bossColliders = bossController.GetComponentsInChildren<Collider2D>(true);
            foreach (Collider2D bossCol in bossColliders)
            {
                if (bossCol != null && !bossCol.isTrigger)
                {
                    bossCol.isTrigger = true;
                    EditorUtility.SetDirty(bossCol);
                    bossCollidersChanged = true;
                }
            }

            if (bossCollidersChanged)
            {
                changed = true;
                Debug.Log("[Setup04] Boss colliders set to trigger");
            }

            var explosionFramesProp = bossSo.FindProperty("explosionFrames");
            if (explosionFramesProp != null && explosionFramesProp.arraySize == 0)
            {
                explosionFramesProp.arraySize = 12;
                for (int i = 0; i < 12; i++)
                {
                    string framePath = $"Assets/Robot Shooting Game/Explosion/explosion{i + 1}.png";
                    explosionFramesProp.GetArrayElementAtIndex(i).objectReferenceValue = LoadSprite(framePath);
                }
                changed = true;
                Debug.Log("[Setup04] Boss explosion frames assigned");
            }

            var idleDurationProp = bossSo.FindProperty("idleDuration");
            if (idleDurationProp != null && !Mathf.Approximately(idleDurationProp.floatValue, 2.4f))
            {
                idleDurationProp.floatValue = 1.4f;
                changed = true;
            }

            var telegraphDurationProp = bossSo.FindProperty("telegraphDuration");
            if (telegraphDurationProp != null && !Mathf.Approximately(telegraphDurationProp.floatValue, 1.0f))
            {
                telegraphDurationProp.floatValue = 0.7f;
                changed = true;
            }

            var recoverDurationProp = bossSo.FindProperty("recoverDuration");
            if (recoverDurationProp != null && !Mathf.Approximately(recoverDurationProp.floatValue, 1.8f))
            {
                recoverDurationProp.floatValue = 1.0f;
                changed = true;
            }

            var meleeAttackDurationProp = bossSo.FindProperty("meleeAttackDuration");
            if (meleeAttackDurationProp != null && !Mathf.Approximately(meleeAttackDurationProp.floatValue, 0.72f))
            {
                meleeAttackDurationProp.floatValue = 0.72f;
                changed = true;
            }

            var laserCastDurationProp = bossSo.FindProperty("laserCastDuration");
            if (laserCastDurationProp != null && !Mathf.Approximately(laserCastDurationProp.floatValue, 1.0f))
            {
                laserCastDurationProp.floatValue = 1.0f;
                changed = true;
            }

            var laserBeamDurationProp = bossSo.FindProperty("laserBeamDuration");
            if (laserBeamDurationProp != null && !Mathf.Approximately(laserBeamDurationProp.floatValue, 1.1f))
            {
                laserBeamDurationProp.floatValue = 1.1f;
                changed = true;
            }

            var phaseTwoTimingMultiplierProp = bossSo.FindProperty("phaseTwoTimingMultiplier");
            if (phaseTwoTimingMultiplierProp != null && !Mathf.Approximately(phaseTwoTimingMultiplierProp.floatValue, 0.82f))
            {
                phaseTwoTimingMultiplierProp.floatValue = 0.72f;
                changed = true;
            }

            var maxAggressionTimeProp = bossSo.FindProperty("maxAggressionTime");
            if (maxAggressionTimeProp != null && !Mathf.Approximately(maxAggressionTimeProp.floatValue, 150f))
            {
                maxAggressionTimeProp.floatValue = 150f;
                changed = true;
            }

            var maxTimeAggressionMultiplierProp = bossSo.FindProperty("maxTimeAggressionMultiplier");
            if (maxTimeAggressionMultiplierProp != null && !Mathf.Approximately(maxTimeAggressionMultiplierProp.floatValue, 0.82f))
            {
                maxTimeAggressionMultiplierProp.floatValue = 0.7f;
                changed = true;
            }

            var meleeDamageProp = bossSo.FindProperty("meleeDamage");
            if (meleeDamageProp != null && !Mathf.Approximately(meleeDamageProp.floatValue, 20f))
            {
                meleeDamageProp.floatValue = 25f;
                changed = true;
            }

            var laserDamageProp = bossSo.FindProperty("laserDamage");
            if (laserDamageProp != null && !Mathf.Approximately(laserDamageProp.floatValue, 14f))
            {
                laserDamageProp.floatValue = 18f;
                changed = true;
            }

            var bossHealthSystem = bossController.GetComponent<HealthSystem>();
            if (bossHealthSystem != null)
            {
                var bossHealthSo = new SerializedObject(bossHealthSystem);
                var maxHealthProp = bossHealthSo.FindProperty("maxHealth");
                if (maxHealthProp != null && !Mathf.Approximately(maxHealthProp.floatValue, 900f))
                {
                    maxHealthProp.floatValue = 900f;
                    bossHealthSo.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(bossHealthSystem);
                    changed = true;
                    Debug.Log("[Setup04] Boss maxHealth tuned to 900");
                }
            }

            if (changed)
            {
                bossSo.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(bossController);
            }
        }

        bool screenDimChanged = false;
        Canvas hudCanvas = null;
        var canvases = Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include);
        foreach (var c in canvases)
        {
            if (c != null && c.gameObject.scene == scene && c.name == "HUDCanvas") { hudCanvas = c; break; }
        }

        CanvasGroup screenDimGroup = null;
        Image screenDimImage = null;
        if (hudCanvas != null)
        {
            var existing = hudCanvas.transform.Find("ScreenDim");
            GameObject screenDimGO = existing != null ? existing.gameObject : null;
            if (screenDimGO == null)
            {
                screenDimGO = new GameObject("ScreenDim", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
                Undo.RegisterCreatedObjectUndo(screenDimGO, "Create ScreenDim");
                screenDimGO.transform.SetParent(hudCanvas.transform, false);
                screenDimImage = screenDimGO.GetComponent<Image>();
                screenDimImage.color = new Color(0f, 0f, 0f, 1f);
                screenDimImage.raycastTarget = false;
                var screenDimRt = screenDimGO.GetComponent<RectTransform>();
                screenDimRt.anchorMin = Vector2.zero; screenDimRt.anchorMax = Vector2.one; screenDimRt.offsetMin = Vector2.zero; screenDimRt.offsetMax = Vector2.zero;
                screenDimGroup = screenDimGO.GetComponent<CanvasGroup>();
                screenDimGroup.alpha = 0f; screenDimGroup.blocksRaycasts = false; screenDimGroup.interactable = false;
                screenDimGO.transform.SetAsLastSibling();
                screenDimChanged = true;
            }
            else
            {
                screenDimGroup = screenDimGO.GetComponent<CanvasGroup>();
                screenDimImage = screenDimGO.GetComponent<Image>();
                if (screenDimGroup != null && screenDimGroup.alpha != 0f)
                {
                    screenDimGroup.alpha = 0f;
                    EditorUtility.SetDirty(screenDimGroup);
                }
            }
        }

        var uiManager = FindSceneComponent<UIManager>(scene);
        if (uiManager != null)
        {
            var uiSo = new SerializedObject(uiManager);
            var dimGroupProp = uiSo.FindProperty("screenDimGroup");
            var dimImageProp = uiSo.FindProperty("screenDimImage");
            bool uiChanged = false;
            if (dimGroupProp != null && dimGroupProp.objectReferenceValue == null && screenDimGroup != null)
            {
                dimGroupProp.objectReferenceValue = screenDimGroup;
                uiChanged = true;
            }
            if (dimImageProp != null && dimImageProp.objectReferenceValue == null && screenDimImage != null)
            {
                dimImageProp.objectReferenceValue = screenDimImage;
                uiChanged = true;
            }
            if (uiChanged)
            {
                uiSo.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(uiManager);
                screenDimChanged = true;
            }
        }

        bool damageVignetteChanged = false;
        GameObject damageVignetteGO = null;
        CanvasGroup damageVignetteGroupRef = null;
        if (hudCanvas != null)
        {
            var dvExisting = hudCanvas.transform.Find("DamageVignette");
            if (dvExisting == null)
            {
                damageVignetteGO = new GameObject("DamageVignette", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
                Undo.RegisterCreatedObjectUndo(damageVignetteGO, "Create DamageVignette");
                damageVignetteGO.transform.SetParent(hudCanvas.transform, false);
                var dvImg = damageVignetteGO.GetComponent<Image>();
                dvImg.color = new Color(0.8f, 0.05f, 0.05f, 1f);
                dvImg.raycastTarget = false;
                var dvRt = damageVignetteGO.GetComponent<RectTransform>();
                dvRt.anchorMin = Vector2.zero; dvRt.anchorMax = Vector2.one; dvRt.offsetMin = Vector2.zero; dvRt.offsetMax = Vector2.zero;
                var dvCg = damageVignetteGO.GetComponent<CanvasGroup>();
                dvCg.alpha = 0f; dvCg.blocksRaycasts = false; dvCg.interactable = false;
                damageVignetteGroupRef = dvCg;
                // Place before ScreenDim if exists
                var sd = hudCanvas.transform.Find("ScreenDim");
                if (sd != null) damageVignetteGO.transform.SetSiblingIndex(sd.GetSiblingIndex());
                else damageVignetteGO.transform.SetAsLastSibling();
                damageVignetteChanged = true;
            }
            else
            {
                damageVignetteGO = dvExisting.gameObject;
                damageVignetteGroupRef = damageVignetteGO.GetComponent<CanvasGroup>();
            }
        }

        GameObject reticleGO = null;
        if (hudCanvas != null)
        {
            var rExisting = hudCanvas.transform.Find("Reticle");
            if (rExisting == null)
            {
                reticleGO = new GameObject("Reticle", typeof(RectTransform), typeof(Image));
                Undo.RegisterCreatedObjectUndo(reticleGO, "Create Reticle");
                reticleGO.transform.SetParent(hudCanvas.transform, false);
                var rImg = reticleGO.GetComponent<Image>();
                rImg.color = new Color(0.9f, 1f, 0.95f, 0.85f);
                rImg.raycastTarget = false;
                var rRt = reticleGO.GetComponent<RectTransform>();
                rRt.anchorMin = new Vector2(0.5f, 0.5f); rRt.anchorMax = new Vector2(0.5f, 0.5f);
                rRt.pivot = new Vector2(0.5f, 0.5f); rRt.anchoredPosition = Vector2.zero; rRt.sizeDelta = new Vector2(24f, 24f);
                damageVignetteChanged = true;
            }
            else
            {
                reticleGO = rExisting.gameObject;
            }
        }

        if (uiManager != null)
        {
            var uiSo2 = new SerializedObject(uiManager);
            var dvGroupProp = uiSo2.FindProperty("damageVignetteGroup");
            var reticleProp = uiSo2.FindProperty("reticle");
            bool uiChanged2 = false;
            if (dvGroupProp != null && dvGroupProp.objectReferenceValue == null && damageVignetteGroupRef != null)
            {
                dvGroupProp.objectReferenceValue = damageVignetteGroupRef;
                uiChanged2 = true;
            }
            if (reticleProp != null && reticleProp.objectReferenceValue == null && reticleGO != null)
            {
                reticleProp.objectReferenceValue = reticleGO;
                uiChanged2 = true;
            }
            if (uiChanged2)
            {
                uiSo2.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(uiManager);
                damageVignetteChanged = true;
            }
        }

        if (screenDimChanged)
            Debug.Log("[Setup04] Screen dim wired");
        if (damageVignetteChanged)
            Debug.Log("[Setup04] Damage vignette/reticle wired");

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[Setup04] Polish complete. managers/audio ensured, player animator verified");
    }

    private static void EnsureManagers(Scene scene)
    {
        if (FindSceneComponent<AudioManager>(scene) == null)
        {
            var go = new GameObject("AudioManager");
            Undo.RegisterCreatedObjectUndo(go, "Create AudioManager");
            go.AddComponent<AudioManager>();
            Debug.Log("[Setup04] Added AudioManager.");
        }

        if (FindSceneComponent<GameManager>(scene) == null)
        {
            var go = new GameObject("GameManager");
            Undo.RegisterCreatedObjectUndo(go, "Create GameManager");
            go.AddComponent<GameManager>();
            Debug.Log("[Setup04] Added GameManager.");
        }

        var uiManager = FindSceneComponent<UIManager>(scene);
        var gameManager = FindSceneComponent<GameManager>(scene);
        if (uiManager != null && gameManager != null && gameManager.uiManager != uiManager)
        {
            Undo.RecordObject(gameManager, "Wire UIManager");
            var so = new SerializedObject(gameManager);
            var uiProp = so.FindProperty("uiManager");
            if (uiProp != null)
            {
                uiProp.objectReferenceValue = uiManager;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            else
            {
                gameManager.uiManager = uiManager;
            }

            EditorUtility.SetDirty(gameManager);
            Debug.Log("[Setup04] Wired UIManager to GameManager.");
        }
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

    private static Scene OpenScene04()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (scene.path.EndsWith("04_BossArena.unity"))
            return scene;

        if (System.IO.File.Exists(ScenePath))
            return EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        return EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
    }

    private static GameObject FindGoalZoneToScene(Scene scene, string targetSceneName)
    {
        var goals = Object.FindObjectsByType<GoalZone>(FindObjectsInactive.Include);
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
            Debug.LogWarning($"[Setup04] EnsureSpawnPointInScene: scene not found '{scenePath}'.");
            return;
        }

        Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        if (FindSceneObjectByName(scene, spawnPointName) != null)
            return;

        Vector3 spawnPos = new Vector3(0f, -1.5f, 0f);
        GameObject goal = FindGoalZoneToScene(scene, forwardSceneName);
        if (goal != null)
        {
            spawnPos = goal.transform.position + new Vector3(-2f, 0f, 0f);
        }
        else
        {
            Debug.LogWarning($"[Setup04] EnsureSpawnPointInScene: GoalZone to '{forwardSceneName}' not found in '{scenePath}'. Placing '{spawnPointName}' at fallback position.");
        }

        var spawn = new GameObject(spawnPointName);
        Undo.RegisterCreatedObjectUndo(spawn, "Create Spawn Point");
        spawn.transform.position = spawnPos;
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log($"[Setup04] Created spawn point '{spawnPointName}' in '{scenePath}' at {spawnPos}.");
    }

    private static T FindSceneComponent<T>(Scene scene) where T : Component
    {
        var components = Object.FindObjectsByType<T>(FindObjectsInactive.Include);
        T fallback = null;
        foreach (var component in components)
        {
            if (component == null) continue;
            if (fallback == null) fallback = component;
            if (component.gameObject.scene == scene) return component;
        }

        return fallback;
    }

    private static void EnsureInBuildSettings(string scenePath)
    {
        var scenes = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        foreach (var s in scenes) if (s.path == scenePath) { s.enabled = true; EditorBuildSettings.scenes = scenes.ToArray(); return; }
        scenes.Add(new EditorBuildSettingsScene(scenePath, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }

    private static void CreatePlatform(string name, Vector3 pos, Vector3 scale, int layer, System.Action<int,int,int,int> paint, int x, int y, int w, int h)
    {
        var go = new GameObject(name, typeof(BoxCollider2D)); Undo.RegisterCreatedObjectUndo(go, name);
        go.transform.position = pos; go.transform.localScale = scale; go.layer = layer; go.GetComponent<BoxCollider2D>().size = Vector2.one; paint(x,y,w,h);
    }

    private static void CreateWall(string name, Vector3 pos, Vector3 scale)
    {
        var go = new GameObject(name, typeof(BoxCollider2D)); Undo.RegisterCreatedObjectUndo(go, name);
        go.transform.position = pos; go.transform.localScale = scale; go.GetComponent<BoxCollider2D>().size = Vector2.one;
        var sr = go.AddComponent<SpriteRenderer>(); sr.sprite = WhiteSprite(); sr.color = new Color(0.15f, 0.18f, 0.22f, 1f); sr.sortingOrder = 1;
    }

    private static void CreateArenaDressing()
    {
        var root = new GameObject("ArenaDressing_Runtime");
        Undo.RegisterCreatedObjectUndo(root, "Create arena dressing");
        Sprite sprite = WhiteSprite();
        CreateDressingPiece(root.transform, "OverheadBeam", sprite, new Vector3(12f, 4.7f, 0f), new Vector3(25f, 0.42f, 1f), new Color(0.16f, 0.2f, 0.25f), 2);
        CreateDressingPiece(root.transform, "PipeLeft", sprite, new Vector3(3f, 2.5f, 0f), new Vector3(0.42f, 4.1f, 1f), new Color(0.12f, 0.17f, 0.22f), 2);
        CreateDressingPiece(root.transform, "PipeRight", sprite, new Vector3(27f, 2.5f, 0f), new Vector3(0.42f, 4.1f, 1f), new Color(0.12f, 0.17f, 0.22f), 2);
        for (int x = -3; x <= 27; x += 6)
        {
            CreateDressingPiece(root.transform, "AlarmGlow_" + x, sprite, new Vector3(x, 4.34f, -0.02f), new Vector3(1.35f, 0.28f, 1f), new Color(1f, 0.12f, 0.035f, 0.22f), 4);
            CreateDressingPiece(root.transform, "AlarmCore_" + x, sprite, new Vector3(x, 4.34f, -0.03f), new Vector3(0.62f, 0.09f, 1f), new Color(1f, 0.25f, 0.06f, 0.95f), 5);
        }
    }

    private static void CreateDressingPiece(Transform parent, string name, Sprite sprite, Vector3 position, Vector3 scale, Color color, int sortingOrder)
    {
        var piece = new GameObject(name);
        Undo.RegisterCreatedObjectUndo(piece, "Create " + name);
        piece.transform.SetParent(parent, false);
        piece.transform.position = position;
        piece.transform.localScale = scale;
        var renderer = piece.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.color = color;
        renderer.sortingOrder = sortingOrder;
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
        var collider = checkpoint.AddComponent<BoxCollider2D>(); collider.isTrigger = true; collider.size = Vector2.one;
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

    private static void CreateTutorial(string name, Vector3 position, string message)
    {
        var zone = CreateBox(name, position, new Vector3(2.7f, 2.5f, 1f), new Color(0.2f, 0.6f, 1f, 0.12f));
        var collider = zone.AddComponent<BoxCollider2D>(); collider.isTrigger = true; collider.size = Vector2.one;
        var prompt = zone.AddComponent<TutorialPrompt>(); var so = new SerializedObject(prompt);
        so.FindProperty("message").stringValue = message; so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void CreateVoiceZone(string name, Vector3 position, string message, float duration = 4f)
    {
        var zone = CreateBox(name, position, new Vector3(2.8f, 2.5f, 1f), new Color(0.1f, 1f, 0.3f, 0.08f));
        var collider = zone.AddComponent<BoxCollider2D>(); collider.isTrigger = true; collider.size = Vector2.one;
        var voice = zone.AddComponent<VoiceTrigger>(); var so = new SerializedObject(voice);
        so.FindProperty("message").stringValue = message; so.FindProperty("duration").floatValue = duration; so.FindProperty("oneShot").boolValue = true;
        so.ApplyModifiedPropertiesWithoutUndo();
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
        playerAnimator.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/Animations/Astronaut/Astronaut.controller");
        if (player.GetComponent<PlayerAnimatorBridge>() == null) player.AddComponent<PlayerAnimatorBridge>();
        player.AddComponent<HealthSystem>();
        var pc = player.AddComponent<PlayerController>();
        var groundCheck = new GameObject("GroundCheck"); groundCheck.transform.SetParent(player.transform); groundCheck.transform.localPosition = new Vector3(0, col.offset.y - col.size.y * 0.5f - 0.05f, 0);
        var meleeCheck = new GameObject("MeleeCheck"); meleeCheck.transform.SetParent(player.transform); meleeCheck.transform.localPosition = new Vector3(0.8f, 0, 0);
        var weaponHolder = new GameObject("WeaponHolder"); weaponHolder.transform.SetParent(player.transform);
        weaponHolder.transform.localPosition = new Vector3(0.35f, -0.15f, 0f); weaponHolder.transform.localScale = Vector3.one * 0.15f;
        var weaponSr = weaponHolder.AddComponent<SpriteRenderer>();
        var weaponSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/2D_sci-fi_weapon/Sprites/blue/gun_blue.png");
        weaponSr.sprite = weaponSprite; weaponSr.sortingOrder = 12; weaponSr.enabled = true; weaponHolder.SetActive(true);

        var inputAsset = AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/Settings/InputSystem_Actions.inputactions");
        var so = new SerializedObject(pc);
        so.FindProperty("moveSpeed").floatValue = 6f; so.FindProperty("jumpForce").floatValue = 12f;
        so.FindProperty("groundLayer").intValue = 1 << groundLayer;
        so.FindProperty("groundCheckPoint").objectReferenceValue = groundCheck.transform; so.FindProperty("groundCheckRadius").floatValue = 0.15f;
        so.FindProperty("meleeCheckTransform").objectReferenceValue = meleeCheck.transform; so.FindProperty("meleeCheckRadius").floatValue = 0.6f;
        so.FindProperty("hasWeapon").boolValue = true; so.FindProperty("equippedWeaponName").stringValue = "Pulse Blaster";
        so.FindProperty("weaponHolder").objectReferenceValue = weaponHolder.transform;
        so.FindProperty("weaponSpriteRenderer").objectReferenceValue = weaponSr;
        if (weaponSprite != null) so.FindProperty("defaultWeaponSprite").objectReferenceValue = weaponSprite;
        if (inputAsset != null) so.FindProperty("inputActions").objectReferenceValue = inputAsset;
        so.ApplyModifiedPropertiesWithoutUndo();
        return player;
    }

    private static BossGate CreateBossExitGate()
    {
        var gate = CreateBox(
            "BossExitGate",
            new Vector3(28.5f, -0.75f, 0f),
            new Vector3(1.2f, 3.2f, 1f),
            new Color(1f, 0.22f, 0.08f, 0.95f));
        var collider = gate.AddComponent<BoxCollider2D>();
        var bossGate = gate.AddComponent<BossGate>();
        var so = new SerializedObject(bossGate);
        so.FindProperty("requiresAllKeys").boolValue = false;
        so.FindProperty("blockingCollider").objectReferenceValue = collider;
        so.FindProperty("gateVisual").objectReferenceValue = gate.transform;
        var lights = so.FindProperty("lockLights");
        lights.arraySize = 1;
        lights.GetArrayElementAtIndex(0).objectReferenceValue = gate.GetComponent<SpriteRenderer>();
        so.ApplyModifiedPropertiesWithoutUndo();
        return bossGate;
    }

    private static GameObject CreateBoss(Transform player, BossGate exitGate)
    {
        var boss = new GameObject("Boss_MechaGolem"); Undo.RegisterCreatedObjectUndo(boss, "Create Boss");
        boss.transform.position = new Vector3(18f, 2.5f, 0f);
        boss.transform.localScale = new Vector3(10f, 10f, 1f);
        var sr = boss.AddComponent<SpriteRenderer>(); sr.sortingOrder = 6; sr.color = Color.white;
        var idleSprite = LoadSprite("Assets/Mecha-stone Golem 0.1/PNG sheet/Character_sheet.png");
        if (idleSprite == null) idleSprite = WhiteSprite();
        sr.sprite = idleSprite;

        var rb = boss.AddComponent<Rigidbody2D>(); rb.bodyType = RigidbodyType2D.Kinematic; rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        var col = boss.AddComponent<BoxCollider2D>(); col.size = new Vector2(1f, 1f); col.offset = new Vector2(0f, 0f); col.isTrigger = true;
        var animator = boss.AddComponent<Animator>();
        var ctrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/Animations/MechaGolem/Golem.controller");
        if (ctrl != null) animator.runtimeAnimatorController = ctrl;

        var hs = boss.AddComponent<HealthSystem>();
        var hsSo = new SerializedObject(hs);
        hsSo.FindProperty("maxHealth").floatValue = 900f;
        hsSo.ApplyModifiedPropertiesWithoutUndo();

        var bc = boss.AddComponent<BossGolemController>();
        var bcSo = new SerializedObject(bc);
        bcSo.FindProperty("animator").objectReferenceValue = animator;
        bcSo.FindProperty("healthSystem").objectReferenceValue = hs;
        bcSo.FindProperty("playerTarget").objectReferenceValue = player;
        bcSo.FindProperty("exitGate").objectReferenceValue = exitGate;
        bcSo.FindProperty("scoreReward").intValue = 1000;
        var nextSceneProp = bcSo.FindProperty("nextSceneOnDefeat");
        if (nextSceneProp != null) nextSceneProp.stringValue = "05_NuevaZona";
        var idleDurationProp = bcSo.FindProperty("idleDuration");
        if (idleDurationProp != null) idleDurationProp.floatValue = 1.4f;
        var telegraphDurationProp = bcSo.FindProperty("telegraphDuration");
        if (telegraphDurationProp != null) telegraphDurationProp.floatValue = 0.7f;
        var recoverDurationProp = bcSo.FindProperty("recoverDuration");
        if (recoverDurationProp != null) recoverDurationProp.floatValue = 1.0f;
        var meleeAttackDurationProp = bcSo.FindProperty("meleeAttackDuration");
        if (meleeAttackDurationProp != null) meleeAttackDurationProp.floatValue = 0.6f;
        var laserCastDurationProp = bcSo.FindProperty("laserCastDuration");
        if (laserCastDurationProp != null) laserCastDurationProp.floatValue = 0.7f;
        var laserBeamDurationProp = bcSo.FindProperty("laserBeamDuration");
        if (laserBeamDurationProp != null) laserBeamDurationProp.floatValue = 0.9f;
        var phaseTwoTimingMultiplierProp = bcSo.FindProperty("phaseTwoTimingMultiplier");
        if (phaseTwoTimingMultiplierProp != null) phaseTwoTimingMultiplierProp.floatValue = 0.72f;
        var maxAggressionTimeProp = bcSo.FindProperty("maxAggressionTime");
        if (maxAggressionTimeProp != null) maxAggressionTimeProp.floatValue = 150f;
        var maxTimeAggressionMultiplierProp = bcSo.FindProperty("maxTimeAggressionMultiplier");
        if (maxTimeAggressionMultiplierProp != null) maxTimeAggressionMultiplierProp.floatValue = 0.7f;
        var meleeDamageProp = bcSo.FindProperty("meleeDamage");
        if (meleeDamageProp != null) meleeDamageProp.floatValue = 25f;
        var laserDamageProp = bcSo.FindProperty("laserDamage");
        if (laserDamageProp != null) laserDamageProp.floatValue = 18f;
        var explosionFramesProp = bcSo.FindProperty("explosionFrames");
        if (explosionFramesProp != null)
        {
            explosionFramesProp.arraySize = 12;
            for (int i = 0; i < 12; i++)
            {
                string framePath = $"Assets/Robot Shooting Game/Explosion/explosion{i + 1}.png";
                explosionFramesProp.GetArrayElementAtIndex(i).objectReferenceValue = LoadSprite(framePath);
            }
        }
        bcSo.ApplyModifiedPropertiesWithoutUndo();

        boss.SetActive(false); // activated by trigger
        return boss;
    }

    private static void EnsureBossWaveFlow(Scene scene, BossGolemController bossController)
    {
        if (bossController == null) return;

        BossGate exitGate = FindSceneComponent<BossGate>(scene);
        if (exitGate == null)
            exitGate = CreateBossExitGate();

        var bossSo = new SerializedObject(bossController);
        var exitGateProperty = bossSo.FindProperty("exitGate");
        if (exitGateProperty != null && exitGateProperty.objectReferenceValue != exitGate)
        {
            exitGateProperty.objectReferenceValue = exitGate;
            bossSo.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(bossController);
        }

        WaveManager waveManager = FindSceneComponent<WaveManager>(scene);
        GameObject trigger = waveManager != null ? waveManager.gameObject : null;
        foreach (var root in scene.GetRootGameObjects())
        {
            if (trigger == null && (root.name == "BossArenaTrigger" || root.name == "BossWaveTrigger"))
            {
                trigger = root;
                break;
            }
        }

        if (trigger == null)
            trigger = CreateBox("BossWaveTrigger", new Vector3(8.5f, -1.5f, 0f), new Vector3(1.6f, 4f, 1f), new Color(1f, 0.2f, 0.2f, 0.1f));

        var oldActivator = trigger.GetComponent<ZoneActivator>();
        if (oldActivator != null)
            Undo.DestroyObjectImmediate(oldActivator);

        var collider = trigger.GetComponent<Collider2D>();
        if (collider == null)
            collider = Undo.AddComponent<BoxCollider2D>(trigger);
        collider.isTrigger = true;

        if (waveManager == null)
            waveManager = Undo.AddComponent<WaveManager>(trigger);

        var waveSo = new SerializedObject(waveManager);
        var waves = waveSo.FindProperty("waves");
        var bossProperty = waveSo.FindProperty("boss");
        if (bossProperty != null && bossProperty.objectReferenceValue != bossController.gameObject)
            bossProperty.objectReferenceValue = bossController.gameObject;
        bool configureWaves = waves == null || waves.arraySize != 6;
        if (!configureWaves)
        {
            int[] expectedCounts = { 4, 3, 3, 3, 5, 5 };
            for (int i = 0; i < expectedCounts.Length; i++)
            {
                SerializedProperty enemies = waves.GetArrayElementAtIndex(i).FindPropertyRelative("enemies");
                if (enemies == null || enemies.arraySize != expectedCounts[i])
                {
                    configureWaves = true;
                    break;
                }
            }
        }

        if (configureWaves)
            ConfigureBossWaves(waveManager, bossController.gameObject, scene);
        else
            waveSo.ApplyModifiedPropertiesWithoutUndo();

        ApplyBossArenaEnemyAppearances(waveManager);
        EditorUtility.SetDirty(trigger);
    }

    private static void ConfigureBossWaves(WaveManager manager, GameObject boss, Scene scene)
    {
        var enemyPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemy_Base.prefab");
        if (enemyPrefab == null)
        {
            manager.enabled = false;
            Debug.LogError("[Setup04] Missing Assets/Prefabs/Enemy_Base.prefab; boss wave flow was disabled.");
            return;
        }

        GameObject[] oldEnemies = scene.GetRootGameObjects();
        foreach (GameObject oldEnemy in oldEnemies)
            if (oldEnemy != null && oldEnemy.name.StartsWith("BossWave_", System.StringComparison.Ordinal))
                Undo.DestroyObjectImmediate(oldEnemy);

        int[][] wavePositions =
        {
            new[] { 8, 12, 16, 20 },
            new[] { 9, 14, 19 },
            new[] { 8, 14, 20 },
            new[] { 9, 14, 19 },
            new[] { 7, 11, 15, 19, 23 },
            new[] { 7, 11, 15, 19, 23 }
        };
        GameObject[][] enemyWaves = new GameObject[wavePositions.Length][];
        bool creationFailed = false;
        for (int waveIndex = 0; waveIndex < wavePositions.Length; waveIndex++)
        {
            enemyWaves[waveIndex] = new GameObject[wavePositions[waveIndex].Length];
            for (int enemyIndex = 0; enemyIndex < wavePositions[waveIndex].Length; enemyIndex++)
            {
                string enemyName = $"BossWave_{waveIndex + 1:00}_{enemyIndex + 1:00}";
                Vector3 position = new Vector3(wavePositions[waveIndex][enemyIndex], -1.9f, 0f);
                enemyWaves[waveIndex][enemyIndex] = CreateWaveEnemy(enemyPrefab, scene, enemyName, position);
                if (enemyWaves[waveIndex][enemyIndex] == null)
                    creationFailed = true;
            }
        }

        if (creationFailed)
        {
            manager.enabled = false;
            Debug.LogError("[Setup04] Wave enemy creation failed; boss wave flow was disabled.");
            return;
        }

        var so = new SerializedObject(manager);
        var waves = so.FindProperty("waves");
        waves.arraySize = enemyWaves.Length;
        for (int i = 0; i < enemyWaves.Length; i++)
        {
            string label = i == 0 ? "Oleada 1 - 4 enemigos" :
                i < 4 ? $"Oleada {i + 1} - 3 enemigos" :
                $"Oleada {i + 1} - 5 enemigos";
            SetWave(waves.GetArrayElementAtIndex(i), label, enemyWaves[i]);
        }
        so.FindProperty("boss").objectReferenceValue = boss;
        so.FindProperty("startOnPlayerEnter").boolValue = true;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(manager);
    }

    private static GameObject CreateWaveEnemy(GameObject prefab, Scene scene, string name, Vector3 position)
    {
        var enemy = PrefabUtility.InstantiatePrefab(prefab, scene) as GameObject;
        if (enemy == null)
        {
            Debug.LogError($"[Setup04] Failed to instantiate wave enemy prefab for '{name}'.");
            return null;
        }

        Undo.RegisterCreatedObjectUndo(enemy, "Create " + name);
        enemy.name = name;
        enemy.transform.position = position;
        enemy.SetActive(false);
        return enemy;
    }

    private sealed class BossArenaEnemyVisualSet
    {
        public readonly string family;
        public readonly Sprite[] frames;

        public BossArenaEnemyVisualSet(string family, Sprite[] frames)
        {
            this.family = family;
            this.frames = frames;
        }
    }

    private static int ApplyBossArenaEnemyAppearances(WaveManager manager)
    {
        if (manager == null) return 0;

        BossArenaEnemyVisualSet[] visualSets = LoadBossArenaEnemyVisualSets();
        if (visualSets.Length == 0)
        {
            Debug.LogError("[Setup04] No animated enemy sprites found in Assets/Robot Shooting Game/Enemies.");
            return 0;
        }

        SerializedObject managerData = new SerializedObject(manager);
        SerializedProperty waves = managerData.FindProperty("waves");
        if (waves == null) return 0;

        int enemyOrdinal = 0;
        int configured = 0;
        for (int waveIndex = 0; waveIndex < waves.arraySize; waveIndex++)
        {
            SerializedProperty enemies = waves.GetArrayElementAtIndex(waveIndex)
                .FindPropertyRelative("enemies");
            if (enemies == null) continue;

            for (int enemyIndex = 0; enemyIndex < enemies.arraySize; enemyIndex++)
            {
                GameObject enemy = enemies.GetArrayElementAtIndex(enemyIndex).objectReferenceValue as GameObject;
                if (enemy == null) continue;

                BossArenaEnemyVisualSet visualSet = visualSets[enemyOrdinal % visualSets.Length];
                if (ApplyBossArenaEnemyVisual(enemy, visualSet))
                {
                    string expectedName = $"BossWave_{waveIndex + 1:00}_{enemyIndex + 1:00}_{visualSet.family}";
                    if (enemy.name != expectedName)
                    {
                        Undo.RecordObject(enemy, "Label boss wave enemy type");
                        enemy.name = expectedName;
                        PrefabUtility.RecordPrefabInstancePropertyModifications(enemy);
                        EditorUtility.SetDirty(enemy);
                    }
                    configured++;
                }
                enemyOrdinal++;
            }
        }

        if (configured > 0)
            Debug.Log($"[Setup04] Assigned animated enemy sprites from Robot Shooting Game/Enemies to {configured} boss wave enemies.");
        return configured;
    }

    private static BossArenaEnemyVisualSet[] LoadBossArenaEnemyVisualSets()
    {
        const string folder = "Assets/Robot Shooting Game/Enemies/";
        string[][] families =
        {
            new[] { "EA1.PNG" },
            new[] { "EA2.PNG", "EA2 1.png", "EA2 2.png", "EA2 3.png", "EA2 4.png" },
            new[] { "EA3.PNG", "EA3 1.PNG", "EA3 2.PNG", "EA3 3.PNG", "EA3 4.PNG" },
            new[] { "EA4.PNG", "EA4 1.png", "EA4 2.png" },
            new[] { "EA6 1.png", "EA6 2.png", "EA6 3.png", "EA6 4.png" }
        };

        var visualSets = new System.Collections.Generic.List<BossArenaEnemyVisualSet>();
        foreach (string[] familyFiles in families)
        {
            var frames = new System.Collections.Generic.List<Sprite>();
            foreach (string fileName in familyFiles)
            {
                Sprite frame = AssetDatabase.LoadAssetAtPath<Sprite>(folder + fileName);
                if (frame != null) frames.Add(frame);
            }

            if (frames.Count > 0)
            {
                string familyName = System.IO.Path.GetFileNameWithoutExtension(familyFiles[0]).Split(' ')[0];
                visualSets.Add(new BossArenaEnemyVisualSet(familyName, frames.ToArray()));
            }
        }

        return visualSets.ToArray();
    }

    private static bool ApplyBossArenaEnemyVisual(GameObject enemy, BossArenaEnemyVisualSet visualSet)
    {
        if (enemy == null || visualSet == null || visualSet.frames == null || visualSet.frames.Length == 0)
            return false;

        SpriteRenderer spriteRenderer = enemy.GetComponent<SpriteRenderer>();
        if (spriteRenderer == null) spriteRenderer = enemy.GetComponentInChildren<SpriteRenderer>(true);
        if (spriteRenderer == null)
        {
            Debug.LogWarning($"[Setup04] {enemy.name} has no SpriteRenderer; enemy sprite was not changed.", enemy);
            return false;
        }

        const float visualScale = 3f;
        Vector3 previousScale = enemy.transform.localScale;
        float previousX = Mathf.Max(0.001f, Mathf.Abs(previousScale.x));
        float previousY = Mathf.Max(0.001f, Mathf.Abs(previousScale.y));
        Vector3 targetScale = new Vector3(visualScale * Mathf.Sign(previousScale.x == 0f ? 1f : previousScale.x),
            visualScale * Mathf.Sign(previousScale.y == 0f ? 1f : previousScale.y), previousScale.z);
        if (previousScale != targetScale)
        {
            Undo.RecordObject(enemy.transform, "Scale boss wave enemy visuals");
            enemy.transform.localScale = targetScale;
            PrefabUtility.RecordPrefabInstancePropertyModifications(enemy.transform);
            EditorUtility.SetDirty(enemy.transform);
        }

        // Keep the original world hitbox size while enlarging these small source sprites.
        BoxCollider2D[] colliders = enemy.GetComponentsInChildren<BoxCollider2D>(true);
        Vector2 colliderScale = new Vector2(previousX / visualScale, previousY / visualScale);
        foreach (BoxCollider2D box in colliders)
        {
            if (box == null) continue;
            Undo.RecordObject(box, "Preserve boss wave enemy hitbox");
            box.size = Vector2.Scale(box.size, colliderScale);
            PrefabUtility.RecordPrefabInstancePropertyModifications(box);
            EditorUtility.SetDirty(box);
        }

        Undo.RecordObject(spriteRenderer, "Assign boss arena enemy sprite");
        spriteRenderer.sprite = visualSet.frames[0];
        PrefabUtility.RecordPrefabInstancePropertyModifications(spriteRenderer);
        EditorUtility.SetDirty(spriteRenderer);

        SimpleSpriteAnimator animator = spriteRenderer.GetComponent<SimpleSpriteAnimator>();
        if (animator == null && visualSet.frames.Length > 1)
            animator = Undo.AddComponent<SimpleSpriteAnimator>(spriteRenderer.gameObject);
        if (animator != null)
        {
            SerializedObject animatorData = new SerializedObject(animator);
            SerializedProperty frames = animatorData.FindProperty("frames");
            if (frames != null)
            {
                frames.arraySize = visualSet.frames.Length;
                for (int frameIndex = 0; frameIndex < visualSet.frames.Length; frameIndex++)
                    frames.GetArrayElementAtIndex(frameIndex).objectReferenceValue = visualSet.frames[frameIndex];
                SerializedProperty fps = animatorData.FindProperty("framesPerSecond");
                if (fps != null) fps.floatValue = 8f;
                SerializedProperty loop = animatorData.FindProperty("loop");
                if (loop != null) loop.boolValue = true;
                SerializedProperty playOnAwake = animatorData.FindProperty("playOnAwake");
                if (playOnAwake != null) playOnAwake.boolValue = true;
                animatorData.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(animator);
            }
        }

        return true;
    }

    private static void SetWave(SerializedProperty wave, string label, GameObject[] enemies)
    {
        wave.FindPropertyRelative("label").stringValue = label;
        var enemyList = wave.FindPropertyRelative("enemies");
        enemyList.arraySize = enemies.Length;
        for (int i = 0; i < enemies.Length; i++)
            enemyList.GetArrayElementAtIndex(i).objectReferenceValue = enemies[i];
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
        main.startSpeed = 1.5f;
        main.startSize = 0.05f;
        main.startColor = new Color(1f, 0.6f, 0.2f, 0.9f);
        main.maxParticles = 30;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        var emission = ps.emission; emission.rateOverTime = 8f;
        var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Cone; shape.angle = 20f; shape.radius = 0.1f;
        var colLife = ps.colorOverLifetime; colLife.enabled = true;
        var grad = new Gradient();
        grad.SetKeys(
            new[] { new GradientColorKey(new Color(1f,0.8f,0.3f), 0f), new GradientColorKey(new Color(1f,0.3f,0.1f), 1f) },
            new[] { new GradientAlphaKey(0.9f, 0f), new GradientAlphaKey(0f, 1f) });
        colLife.color = grad;
        var renderer = go.GetComponent<ParticleSystemRenderer>(); renderer.sortingOrder = 15;
        var shader = Shader.Find("Sprites/Default"); if (shader == null) shader = Shader.Find("Particles/Standard Unlit");
        if (shader != null) renderer.material = new Material(shader);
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

        var bossPanel = new GameObject("BossHealthPanel", typeof(RectTransform), typeof(Image));
        bossPanel.transform.SetParent(canvasGO.transform, false);
        bossPanel.GetComponent<Image>().color = new Color(0.12f, 0.08f, 0.08f, 0.85f);
        var bossPanelRt = bossPanel.GetComponent<RectTransform>();
        bossPanelRt.anchorMin = new Vector2(0.5f, 1f); bossPanelRt.anchorMax = new Vector2(0.5f, 1f);
        bossPanelRt.pivot = new Vector2(0.5f, 1f); bossPanelRt.anchoredPosition = new Vector2(0f, -36f); bossPanelRt.sizeDelta = new Vector2(620f, 48f);
        var bossFillGO = new GameObject("BossHealthFill", typeof(RectTransform), typeof(Image)); bossFillGO.transform.SetParent(bossPanel.transform, false);
        var bossFill = bossFillGO.GetComponent<Image>(); bossFill.type = Image.Type.Filled; bossFill.fillMethod = Image.FillMethod.Horizontal; bossFill.fillAmount = 1f; bossFill.color = new Color(0.85f, 0.2f, 0.2f, 1f);
        var bossFillRt = bossFillGO.GetComponent<RectTransform>(); bossFillRt.anchorMin = Vector2.zero; bossFillRt.anchorMax = new Vector2(1f,0.34f); bossFillRt.offsetMin = new Vector2(4,4); bossFillRt.offsetMax = new Vector2(-4,-2);
        var bossText = CreateText(bossPanel.transform, "BossHealthText", font, 18, TextAnchor.MiddleCenter, Color.white, "MECHA-STONE GOLEM   100%");
        bossText.fontStyle = FontStyle.Bold;
        bossText.rectTransform.anchorMin = new Vector2(0f,0.38f); bossText.rectTransform.anchorMax = Vector2.one;
        bossText.rectTransform.offsetMin = new Vector2(6f,0f); bossText.rectTransform.offsetMax = new Vector2(-6f,0f);
        bossPanel.SetActive(false);

        var gameOverPanel = CreateEndPanel(canvasGO.transform, "GameOverPanel", "SISTEMA INACTIVO\nReinicios agotados", font, new Color(0.32f, 0.06f, 0.08f, 0.9f));
        var victoryPanel = CreateEndPanel(canvasGO.transform, "VictoryPanel", "GOLEM NEUTRALIZADO\nSector asegurado", font, new Color(0.03f, 0.22f, 0.2f, 0.9f));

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

        var screenDimGO = new GameObject("ScreenDim", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
        screenDimGO.transform.SetParent(canvasGO.transform, false);
        var screenDimImage = screenDimGO.GetComponent<Image>();
        screenDimImage.color = new Color(0f, 0f, 0f, 1f);
        screenDimImage.raycastTarget = false;
        var screenDimRt = screenDimGO.GetComponent<RectTransform>();
        screenDimRt.anchorMin = Vector2.zero; screenDimRt.anchorMax = Vector2.one; screenDimRt.offsetMin = Vector2.zero; screenDimRt.offsetMax = Vector2.zero;
        var screenDimGroup = screenDimGO.GetComponent<CanvasGroup>();
        screenDimGroup.alpha = 0f; screenDimGroup.blocksRaycasts = false; screenDimGroup.interactable = false;
        screenDimGO.transform.SetAsLastSibling();

        var ui = canvasGO.AddComponent<UIManager>(); var uiSo = new SerializedObject(ui);
        uiSo.FindProperty("healthBarImage").objectReferenceValue = fillImg; uiSo.FindProperty("healthBarFill").objectReferenceValue = fillImg;
        uiSo.FindProperty("healthText").objectReferenceValue = hp; uiSo.FindProperty("scoreText").objectReferenceValue = score; uiSo.FindProperty("rebootsText").objectReferenceValue = reboots; uiSo.FindProperty("weaponText").objectReferenceValue = weapon; uiSo.FindProperty("tutorialText").objectReferenceValue = tut;
        uiSo.FindProperty("voiceText").objectReferenceValue = voice; uiSo.FindProperty("voiceCanvasGroup").objectReferenceValue = voiceCg;
        uiSo.FindProperty("bossHealthPanel").objectReferenceValue = bossPanel; uiSo.FindProperty("bossHealthFill").objectReferenceValue = bossFill; uiSo.FindProperty("bossHealthText").objectReferenceValue = bossText;
        uiSo.FindProperty("gameOverPanel").objectReferenceValue = gameOverPanel;
        uiSo.FindProperty("victoryPanel").objectReferenceValue = victoryPanel;
        uiSo.FindProperty("screenDimGroup").objectReferenceValue = screenDimGroup;
        uiSo.FindProperty("screenDimImage").objectReferenceValue = screenDimImage;
        uiSo.FindProperty("damageVignetteGroup").objectReferenceValue = damageVignetteGroup;
        uiSo.FindProperty("reticle").objectReferenceValue = reticleGO;
        uiSo.ApplyModifiedPropertiesWithoutUndo();
    }

    private static GameObject CreateEndPanel(Transform canvas, string name, string message, Font font, Color backgroundColor)
    {
        var panel = new GameObject(name, typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(canvas, false);
        panel.GetComponent<Image>().color = backgroundColor;
        Stretch(panel.GetComponent<RectTransform>());

        var label = CreateText(panel.transform, name + "Text", font, 46, TextAnchor.MiddleCenter, Color.white, message);
        label.fontStyle = FontStyle.Bold;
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

        var prompts = Object.FindObjectsByType<TutorialPrompt>(FindObjectsInactive.Include);
        foreach (var prompt in prompts)
        {
            if (prompt == null || prompt.gameObject.scene != scene) continue;
            var so = new SerializedObject(prompt);
            so.FindProperty("uiManager").objectReferenceValue = uiManager;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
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
        foreach (var go in objects) if (go != null && go.scene == scene && IsGeneratedObjectName(go.name)) return true;
        return false;
    }
    private static void ClearGeneratedContent(Scene scene)
    {
        var objects = Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include);
        foreach (var go in objects) { if (go == null || go.scene != scene || !IsGeneratedObjectName(go.name)) continue; Undo.DestroyObjectImmediate(go); }
    }
    [MenuItem("Tools/Setup Gameplay Scene 04/Add Boss Threshold Spawns")]
    public static void AddBossThresholdSpawns()
    {
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        if (!scene.IsValid()) return;
        var boss = Object.FindAnyObjectByType<BossGolemController>(FindObjectsInactive.Include);
        if (boss == null) { Debug.LogError("[Setup04] BossGolemController not found."); return; }
        var enemyPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemy_Base.prefab");
        if (enemyPrefab == null) { Debug.LogError("[Setup04] Enemy_Base.prefab not found."); return; }

        string[] guids = AssetDatabase.FindAssets("t:Sprite", new[] { "Assets/Robot Shooting Game/Enemies" });
        var sprites = new System.Collections.Generic.List<Sprite>();
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite != null) sprites.Add(sprite);
        }
        sprites.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
        if (sprites.Count == 0) { Debug.LogError("[Setup04] No sprites found in Assets/Robot Shooting Game/Enemies"); return; }

        // Distribute all sprites across 75/50/25 groups.
        var g75 = new System.Collections.Generic.List<Sprite>();
        var g50 = new System.Collections.Generic.List<Sprite>();
        var g25 = new System.Collections.Generic.List<Sprite>();
        for (int i = 0; i < sprites.Count; i++)
        {
            if (i % 3 == 0) g75.Add(sprites[i]);
            else if (i % 3 == 1) g50.Add(sprites[i]);
            else g25.Add(sprites[i]);
        }

        var spawner = boss.GetComponent<BossHealthThresholdSpawner>();
        if (spawner == null) spawner = Undo.AddComponent<BossHealthThresholdSpawner>(boss.gameObject);
        var so = new SerializedObject(spawner);
        so.FindProperty("bossHealth").objectReferenceValue = boss.GetComponent<HealthSystem>();
        SerializedProperty groups = so.FindProperty("groups");
        groups.arraySize = 3;
        SetupGroup(scene, enemyPrefab, g75.ToArray(), groups.GetArrayElementAtIndex(0), 0.75f, "BossWave_75", -12f, 12f);
        SetupGroup(scene, enemyPrefab, g50.ToArray(), groups.GetArrayElementAtIndex(1), 0.50f, "BossWave_50", -12f, 12f);
        SetupGroup(scene, enemyPrefab, g25.ToArray(), groups.GetArrayElementAtIndex(2), 0.25f, "BossWave_25", -12f, 12f);
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log($"[Setup04] Boss threshold spawns added (75/50/25) using {sprites.Count} Robot Shooting Game enemies, scale x3 y3.");
    }

    private static void SetupGroup(Scene scene, GameObject enemyPrefab, Sprite[] sprites, SerializedProperty group, float pct, string prefix, float minX, float maxX)
    {
        group.FindPropertyRelative("healthPercent").floatValue = pct;
        SerializedProperty enemies = group.FindPropertyRelative("enemies");
        enemies.arraySize = sprites.Length;
        for (int i = 0; i < sprites.Length; i++)
        {
            string name = prefix + "_E" + (i + 1);
            GameObject existing = FindSceneObjectByName(scene, name);
            if (existing == null)
            {
                existing = (GameObject)PrefabUtility.InstantiatePrefab(enemyPrefab, scene);
                existing.name = name;
                existing.SetActive(false);
                Undo.RegisterCreatedObjectUndo(existing, "Create boss threshold enemy");
            }
            float tpos = sprites.Length <= 1 ? 0.5f : (float)i / (sprites.Length - 1);
            float x = Mathf.Lerp(minX, maxX, tpos);
            existing.transform.position = new Vector3(x, -1.5f, 0f);
            existing.transform.localScale = new Vector3(3f, 3f, 1f);
            Sprite sprite = sprites[i];
            if (sprite != null)
            {
                var sr = existing.GetComponentInChildren<SpriteRenderer>(true);
                if (sr != null) sr.sprite = sprite;
            }
            enemies.GetArrayElementAtIndex(i).objectReferenceValue = existing;
        }
    }

    private static bool IsGeneratedObjectName(string objectName)
    {
        return objectName == "Player" || objectName == "Ground" || objectName == "Main Camera" || objectName == "Grid" || objectName == "Tilemap" ||
            objectName == "EventSystem" || objectName == "HUDCanvas" || objectName == "BossArenaTrigger" || objectName == "Boss_MechaGolem" ||
            objectName == "BossExitGate" || objectName == "BossWaveTrigger" ||
            objectName.StartsWith("Platform_") || objectName.StartsWith("Wall_") || objectName.StartsWith("Checkpoint_") ||
            objectName.StartsWith("TutorialZone") || objectName.StartsWith("VoiceZone_") || objectName.StartsWith("SparkEmitter_") ||
            objectName.StartsWith("KeyFragment_") || objectName.StartsWith("ScenePortal_") || objectName.StartsWith("BossWave_") ||
            objectName.StartsWith("BG_") || objectName.StartsWith("ArenaDressing_") || objectName == "ReturnTo03";
    }
}
