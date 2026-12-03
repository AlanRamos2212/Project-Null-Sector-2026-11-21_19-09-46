using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

/// <summary>
/// Builds a minimal 3.5 skill-test arena with enemy waves.
/// Menu: Tools/Setup Gameplay Scene 03_5/Build Arena
/// </summary>
public static class GameplayScene03_5Setup
{
    private const string ScenePath = "Assets/Scenes/03_5_HabilidadArena.unity";
    private const string EnemyPrefab = "Assets/Prefabs/Enemy_Base.prefab";
    private const string BackgroundShaderPath = "Assets/Shaders/SkillArenaBackground.shader";
    private const string BackgroundMaterialPath = "Assets/Materials/SkillArena_03_5_Background.mat";

    [MenuItem("Tools/Setup Gameplay Scene 03_5/Apply Enemy Folder Sprites")]
    public static void ApplyEnemyFolderSprites()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath)
        {
            if (!System.IO.File.Exists(ScenePath))
            {
                Debug.LogError("[03_5 Setup] Scene not found: " + ScenePath);
                return;
            }
            scene = EditorSceneManager.OpenScene(ScenePath);
        }

        int count = ApplyWaveEnemySprites(scene);
        if (count <= 0) return;

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log($"[03_5 Setup] Applied animated enemy sprites from Robot Shooting Game/Enemies to {count} wave enemies.");
    }

    [MenuItem("Tools/Setup Gameplay Scene 03_5/Build Arena")]
    [MenuItem("Tools/Setup Gameplay Scene 03_5/Polish Background And Waves")]
    public static void Setup()
    {
        Scene scene = OpenScene();
        if (!scene.IsValid()) return;

        GameObject enemyPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(EnemyPrefab);
        if (enemyPrefab == null)
        {
            Debug.LogError("[03_5 Setup] Enemy prefab not found: " + EnemyPrefab);
            return;
        }

        EnsureGoalTo04(scene);
        EnsureReturnTo03(scene);
        EnsureArenaBackground(scene);
        EnsureWaveManager(scene, enemyPrefab);
        ApplyWaveEnemySprites(scene);
        WireExitsToWaveCompletion(scene);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[03_5 Setup] Arena ready. Verify in Play Mode.");
    }

    private static Scene OpenScene()
    {
        if (System.IO.File.Exists(ScenePath)) return EditorSceneManager.OpenScene(ScenePath);
        Debug.LogError("[03_5 Setup] Scene not found: " + ScenePath);
        return default;
    }

    private static void EnsureGoalTo04(Scene scene)
    {
        GameObject goal = FindByName(scene, "GoalZone_To04_BossArena");
        if (goal == null) goal = FindByName(scene, "GoalZone_Victory_05");
        if (goal == null)
        {
            goal = new GameObject("GoalZone_To04_BossArena");
            Undo.RegisterCreatedObjectUndo(goal, "Create GoalZone 3.5->04");
            goal.transform.position = new Vector3(24f, -1.5f, 0f);
            var col = goal.AddComponent<BoxCollider2D>();
            col.isTrigger = true; col.size = new Vector2(2f, 3f);
            goal.AddComponent<GoalZone>();
        }
        var gz = goal.GetComponent<GoalZone>();
        if (gz == null) gz = goal.AddComponent<GoalZone>();
        var so = new SerializedObject(gz);
        so.FindProperty("sceneToLoad").stringValue = "04_BossArena";
        so.FindProperty("delay").floatValue = 1f;
        so.FindProperty("message").stringValue = "ACCESO AUTORIZADO // Avanzando a la arena del jefe.";
        so.FindProperty("triggerVictory").boolValue = false;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void EnsureArenaBackground(Scene scene)
    {
        Shader shader = AssetDatabase.LoadAssetAtPath<Shader>(BackgroundShaderPath);
        if (shader == null) shader = Shader.Find("NullSector/SkillArenaBackground");
        if (shader == null)
        {
            Debug.LogError("[03_5 Setup] Skill arena background shader is missing: " + BackgroundShaderPath);
            return;
        }

        System.IO.Directory.CreateDirectory("Assets/Materials");
        Material material = AssetDatabase.LoadAssetAtPath<Material>(BackgroundMaterialPath);
        if (material == null)
        {
            material = new Material(shader) { name = "SkillArena_03_5_Background" };
            AssetDatabase.CreateAsset(material, BackgroundMaterialPath);
        }
        else if (material.shader != shader)
        {
            material.shader = shader;
        }

        material.SetColor("_TopColor", new Color(0.035f, 0.075f, 0.18f, 1f));
        material.SetColor("_BottomColor", new Color(0.006f, 0.014f, 0.045f, 1f));
        material.SetColor("_GlowColor", new Color(0.02f, 0.68f, 0.78f, 1f));
        material.SetColor("_RingColor", new Color(0.1f, 0.9f, 0.95f, 1f));
        material.SetColor("_AccentColor", new Color(0.95f, 0.16f, 0.58f, 1f));
        material.SetFloat("_Aspect", 4.3f);
        material.renderQueue = (int)RenderQueue.Background;
        EditorUtility.SetDirty(material);
        AssetDatabase.SaveAssets();

        GameObject background = FindByName(scene, "BG_03_5_SkillArena");
        if (background == null)
        {
            background = GameObject.CreatePrimitive(PrimitiveType.Quad);
            background.name = "BG_03_5_SkillArena";
            Undo.RegisterCreatedObjectUndo(background, "Create 03_5 Skill Arena Background");
        }

        Collider backgroundCollider = background.GetComponent<Collider>();
        if (backgroundCollider != null) Undo.DestroyObjectImmediate(backgroundCollider);
        background.transform.SetPositionAndRotation(new Vector3(35f, 2f, 80f), Quaternion.identity);
        background.transform.localScale = new Vector3(146f, 36f, 1f);

        MeshRenderer renderer = background.GetComponent<MeshRenderer>();
        if (renderer != null)
        {
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.sortingOrder = -1000;
        }

        GameObject cameraObject = FindByName(scene, "Main Camera");
        ParallaxLayer parallax = background.GetComponent<ParallaxLayer>();
        if (parallax == null) parallax = Undo.AddComponent<ParallaxLayer>(background);
        parallax.Init(cameraObject != null ? cameraObject.transform : null, new Vector2(0.16f, 0.06f));
        EditorUtility.SetDirty(background);
        EditorUtility.SetDirty(parallax);
    }

    private static void EnsureWaveManager(Scene scene, GameObject enemyPrefab)
    {
        GameObject root = FindByName(scene, "WaveManager_03_5");
        if (root == null)
        {
            root = new GameObject("WaveManager_03_5");
            Undo.RegisterCreatedObjectUndo(root, "Create WaveManager 03_5");
            root.transform.position = Vector3.zero;
            BoxCollider2D newTrigger = root.AddComponent<BoxCollider2D>();
            newTrigger.isTrigger = true;
            newTrigger.size = new Vector2(8f, 7f);
        }

        var trigger = root.GetComponent<BoxCollider2D>();
        if (trigger == null) trigger = Undo.AddComponent<BoxCollider2D>(root);
        trigger.isTrigger = true;

        // Remove only enemies generated by the previous version of this setup.
        // Those objects used OleadaN_Enemy names and would otherwise remain orphaned.
        RemoveLegacyWaveEnemies(scene);

        WaveManager wm = root.GetComponent<WaveManager>();
        if (wm == null) wm = Undo.AddComponent<WaveManager>(root);
        var so = new SerializedObject(wm);
        so.FindProperty("startOnPlayerEnter").boolValue = true;
        so.FindProperty("nextWaveDelay").floatValue = 1.6f;
        SerializedProperty completionMessage = so.FindProperty("bossIncomingMessage");
        if (completionMessage != null)
            completionMessage.stringValue = "SIMULACIÓN COMPLETA // El acceso al sector 04 está disponible.";
        SerializedProperty missingBossWarning = so.FindProperty("warnWhenBossMissing");
        if (missingBossWarning != null) missingBossWarning.boolValue = false;

        SerializedProperty waves = so.FindProperty("waves");
        if (waves == null)
        {
            Debug.LogError("[03_5 Setup] WaveManager has no serialized 'waves' property.", wm);
            return;
        }

        WavePlan[] wavePlans =
        {
            new WavePlan("Oleada 1 // Calibracion", new[]
            {
                new EnemySpawn(new Vector3(6f, -1.5f, 0f), false, 55f),
                new EnemySpawn(new Vector3(18f, 1.5f, 0f), true, 50f),
                new EnemySpawn(new Vector3(32f, -1.5f, 0f), false, 55f),
                new EnemySpawn(new Vector3(45f, 3.5f, 0f), true, 50f)
            }),
            new WavePlan("Oleada 2 // Presion", new[]
            {
                new EnemySpawn(new Vector3(10f, 3.5f, 0f), true, 60f),
                new EnemySpawn(new Vector3(24f, -1.5f, 0f), false, 65f),
                new EnemySpawn(new Vector3(40f, 1.5f, 0f), true, 60f),
                new EnemySpawn(new Vector3(56f, -1.5f, 0f), false, 65f),
                new EnemySpawn(new Vector3(72f, 3.5f, 0f), false, 65f)
            }),
            new WavePlan("Oleada 3 // Ruptura final", new[]
            {
                new EnemySpawn(new Vector3(14f, -1.5f, 0f), false, 75f),
                new EnemySpawn(new Vector3(28f, 3.5f, 0f), true, 70f),
                new EnemySpawn(new Vector3(44f, 1.5f, 0f), false, 80f),
                new EnemySpawn(new Vector3(60f, -1.5f, 0f), true, 70f),
                new EnemySpawn(new Vector3(76f, 3.5f, 0f), false, 80f),
                new EnemySpawn(new Vector3(52f, 1.5f, 0f), false, 500f, 60f, "Assets/Robot Shooting Game/Bosses/Head_Boss_01.png", new Vector3(2.5f, 2.5f, 1f))
            })
        };

        waves.arraySize = wavePlans.Length;
        for (int waveIndex = 0; waveIndex < wavePlans.Length; waveIndex++)
        {
            SerializedProperty waveProperty = waves.GetArrayElementAtIndex(waveIndex);
            waveProperty.FindPropertyRelative("label").stringValue = wavePlans[waveIndex].label;
            SerializedProperty enemies = waveProperty.FindPropertyRelative("enemies");
            enemies.arraySize = wavePlans[waveIndex].enemies.Length;

            for (int enemyIndex = 0; enemyIndex < wavePlans[waveIndex].enemies.Length; enemyIndex++)
            {
                EnemySpawn spawn = wavePlans[waveIndex].enemies[enemyIndex];
                string enemyName = !string.IsNullOrWhiteSpace(spawn.spriteAssetPath)
                    ? $"Arena35_W{waveIndex + 1}_HeadBoss_{enemyIndex + 1}"
                    : $"Arena35_W{waveIndex + 1}_Enemy_{enemyIndex + 1}";
                GameObject enemy = FindByName(scene, enemyName);
                if (enemy == null)
                {
                    enemy = PrefabUtility.InstantiatePrefab(enemyPrefab, scene) as GameObject;
                    if (enemy == null)
                    {
                        Debug.LogError("[03_5 Setup] Could not instantiate enemy: " + enemyName);
                        continue;
                    }
                    Undo.RegisterCreatedObjectUndo(enemy, "Create 03_5 wave enemy");
                }

                enemy.name = enemyName;
                enemy.transform.position = spawn.position;
                ConfigureEnemy(enemy, spawn);
                enemy.SetActive(false);
                enemies.GetArrayElementAtIndex(enemyIndex).objectReferenceValue = enemy;
            }
        }
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(wm);
    }

    private struct EnemySpawn
    {
        public readonly Vector3 position;
        public readonly bool ranged;
        public readonly float health;
        public readonly float contactDamage;
        public readonly string spriteAssetPath;
        public readonly Vector3 scale;

        public EnemySpawn(Vector3 position, bool ranged, float health, float contactDamage = -1f, string spriteAssetPath = "", Vector3? scale = null)
        {
            this.position = position;
            this.ranged = ranged;
            this.health = health;
            this.contactDamage = contactDamage;
            this.spriteAssetPath = spriteAssetPath ?? "";
            this.scale = scale ?? Vector3.one;
        }
    }

    private sealed class WavePlan
    {
        public readonly string label;
        public readonly EnemySpawn[] enemies;

        public WavePlan(string label, EnemySpawn[] enemies)
        {
            this.label = label;
            this.enemies = enemies;
        }
    }

    private static void ConfigureEnemy(GameObject enemy, EnemySpawn spawn)
    {
        if (spawn.scale != Vector3.one)
            enemy.transform.localScale = spawn.scale;

        EnemyHealth health = enemy.GetComponent<EnemyHealth>();
        if (health != null)
        {
            SerializedObject healthData = new SerializedObject(health);
            SerializedProperty maxHealth = healthData.FindProperty("maxHealth");
            if (maxHealth != null) maxHealth.floatValue = spawn.health;
            SerializedProperty contactDamage = healthData.FindProperty("contactDamage");
            if (contactDamage != null) contactDamage.floatValue = spawn.contactDamage > 0f ? spawn.contactDamage : (spawn.ranged ? 6f : 7.5f);
            SerializedProperty contactCooldown = healthData.FindProperty("contactCooldown");
            if (contactCooldown != null) contactCooldown.floatValue = 1.25f;
            SerializedProperty spawnDelay = healthData.FindProperty("spawnDelay");
            if (spawnDelay != null) spawnDelay.floatValue = 0.55f;
            healthData.ApplyModifiedPropertiesWithoutUndo();
        }

        EnemyAI ai = enemy.GetComponent<EnemyAI>();
        if (ai != null)
        {
            SerializedObject aiData = new SerializedObject(ai);
            SetBoolIfExists(aiData, "canAttack", spawn.ranged);
            SetFloatIfExists(aiData, "detectionRadius", 999f);
            SetFloatIfExists(aiData, "patrolSpeed", spawn.ranged ? 1.25f : 1.7f);
            SetFloatIfExists(aiData, "chaseSpeed", spawn.ranged ? 2.35f : 3.25f);
            SetFloatIfExists(aiData, "attackRange", 7.5f);
            SetFloatIfExists(aiData, "attackCooldown", spawn.ranged ? 2.1f : 1.5f);
            SetFloatIfExists(aiData, "projectileDamage", 5f);
            SetFloatIfExists(aiData, "projectileSpeed", 6f);
            SetColorIfExists(aiData, "projectileColor", new Color(0.15f, 0.9f, 1f, 1f));
            aiData.ApplyModifiedPropertiesWithoutUndo();
        }

        SpriteRenderer sprite = enemy.GetComponent<SpriteRenderer>();
        if (sprite != null)
        {
            bool hasCustomSprite = !string.IsNullOrWhiteSpace(spawn.spriteAssetPath);
            if (hasCustomSprite)
            {
                Sprite custom = AssetDatabase.LoadAssetAtPath<Sprite>(spawn.spriteAssetPath);
                if (custom != null)
                {
                    sprite.sprite = custom;
                    sprite.color = Color.white;
                    var anim = enemy.GetComponent<SimpleSpriteAnimator>();
                    if (anim != null)
                    {
                        SerializedObject animData = new SerializedObject(anim);
                        SerializedProperty frames = animData.FindProperty("frames");
                        if (frames != null) { frames.arraySize = 1; frames.GetArrayElementAtIndex(0).objectReferenceValue = custom; }
                        SetBoolIfExists(animData, "loop", false);
                        animData.ApplyModifiedPropertiesWithoutUndo();
                        EditorUtility.SetDirty(anim);
                    }
                }
            }
            else
            {
                sprite.color = spawn.ranged ? new Color(0.45f, 0.9f, 1f, 1f) : new Color(1f, 0.68f, 0.38f, 1f);
            }
        }
    }

    private sealed class EnemySpriteSet
    {
        public readonly string family;
        public readonly Sprite[] frames;

        public EnemySpriteSet(string family, Sprite[] frames)
        {
            this.family = family;
            this.frames = frames;
        }
    }

    private static int ApplyWaveEnemySprites(Scene scene)
    {
        GameObject managerObject = FindByName(scene, "WaveManager_03_5");
        WaveManager manager = managerObject != null ? managerObject.GetComponent<WaveManager>() : null;
        if (manager == null)
        {
            Debug.LogError("[03_5 Setup] WaveManager_03_5 was not found in the arena.");
            return 0;
        }

        EnemySpriteSet[] spriteSets = LoadEnemySpriteSets();
        if (spriteSets.Length == 0)
        {
            Debug.LogError("[03_5 Setup] No enemy sprites found in Assets/Robot Shooting Game/Enemies.");
            return 0;
        }

        SerializedObject managerData = new SerializedObject(manager);
        SerializedProperty waves = managerData.FindProperty("waves");
        if (waves == null) return 0;

        int ordinal = 0;
        int applied = 0;
        for (int waveIndex = 0; waveIndex < waves.arraySize; waveIndex++)
        {
            SerializedProperty enemies = waves.GetArrayElementAtIndex(waveIndex).FindPropertyRelative("enemies");
            if (enemies == null) continue;

            for (int enemyIndex = 0; enemyIndex < enemies.arraySize; enemyIndex++)
            {
                GameObject enemy = enemies.GetArrayElementAtIndex(enemyIndex).objectReferenceValue as GameObject;
                if (enemy == null || enemy.scene != scene || !enemy.name.StartsWith("Arena35_W")) continue;
                if (enemy.name.Contains("HeadBoss")) { ordinal++; continue; }

                EnemySpriteSet spriteSet = spriteSets[ordinal % spriteSets.Length];
                if (ApplyEnemySpriteSet(enemy, spriteSet)) applied++;
                ordinal++;
            }
        }

        if (applied > 0)
            Debug.Log($"[03_5 Setup] Assigned {applied} generated wave enemies to the five Robot Shooting Game enemy families.");
        return applied;
    }

    private static EnemySpriteSet[] LoadEnemySpriteSets()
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

        var sets = new System.Collections.Generic.List<EnemySpriteSet>();
        foreach (string[] familyFiles in families)
        {
            var frames = new System.Collections.Generic.List<Sprite>();
            foreach (string fileName in familyFiles)
            {
                Sprite frame = AssetDatabase.LoadAssetAtPath<Sprite>(folder + fileName);
                if (frame != null) frames.Add(frame);
            }

            if (frames.Count == 0) continue;
            string family = System.IO.Path.GetFileNameWithoutExtension(familyFiles[0]).Split(' ')[0];
            sets.Add(new EnemySpriteSet(family, frames.ToArray()));
        }

        return sets.ToArray();
    }

    private static bool ApplyEnemySpriteSet(GameObject enemy, EnemySpriteSet spriteSet)
    {
        if (enemy == null || spriteSet == null || spriteSet.frames == null || spriteSet.frames.Length == 0)
            return false;

        SpriteRenderer spriteRenderer = enemy.GetComponent<SpriteRenderer>();
        if (spriteRenderer == null) spriteRenderer = enemy.GetComponentInChildren<SpriteRenderer>(true);
        if (spriteRenderer == null)
        {
            Debug.LogWarning($"[03_5 Setup] {enemy.name} has no SpriteRenderer; skipped its folder sprite.", enemy);
            return false;
        }

        const float visualScale = 3f;
        Vector3 previousScale = enemy.transform.localScale;
        float previousX = Mathf.Max(0.001f, Mathf.Abs(previousScale.x));
        float previousY = Mathf.Max(0.001f, Mathf.Abs(previousScale.y));
        Vector3 targetScale = new Vector3(
            visualScale * Mathf.Sign(previousScale.x == 0f ? 1f : previousScale.x),
            visualScale * Mathf.Sign(previousScale.y == 0f ? 1f : previousScale.y),
            previousScale.z);
        if (previousScale != targetScale)
        {
            Undo.RecordObject(enemy.transform, "Scale 03_5 wave enemy visuals");
            enemy.transform.localScale = targetScale;
            PrefabUtility.RecordPrefabInstancePropertyModifications(enemy.transform);
            EditorUtility.SetDirty(enemy.transform);
        }

        // Keep the prefab's world-space hitboxes unchanged despite enlarging its tiny sprites.
        Vector2 colliderRatio = new Vector2(previousX / visualScale, previousY / visualScale);
        foreach (BoxCollider2D box in enemy.GetComponentsInChildren<BoxCollider2D>(true))
        {
            if (box == null) continue;
            Undo.RecordObject(box, "Preserve 03_5 wave enemy hitbox");
            box.size = Vector2.Scale(box.size, colliderRatio);
            PrefabUtility.RecordPrefabInstancePropertyModifications(box);
            EditorUtility.SetDirty(box);
        }

        Undo.RecordObject(spriteRenderer, "Assign 03_5 enemy folder sprite");
        spriteRenderer.sprite = spriteSet.frames[0];
        PrefabUtility.RecordPrefabInstancePropertyModifications(spriteRenderer);
        EditorUtility.SetDirty(spriteRenderer);

        SimpleSpriteAnimator animator = spriteRenderer.GetComponent<SimpleSpriteAnimator>();
        if (animator == null && spriteSet.frames.Length > 1)
            animator = Undo.AddComponent<SimpleSpriteAnimator>(spriteRenderer.gameObject);
        if (animator != null)
        {
            SerializedObject animatorData = new SerializedObject(animator);
            SerializedProperty frames = animatorData.FindProperty("frames");
            if (frames != null)
            {
                frames.arraySize = spriteSet.frames.Length;
                for (int frameIndex = 0; frameIndex < spriteSet.frames.Length; frameIndex++)
                    frames.GetArrayElementAtIndex(frameIndex).objectReferenceValue = spriteSet.frames[frameIndex];
                SetFloatIfExists(animatorData, "framesPerSecond", 8f);
                SetBoolIfExists(animatorData, "loop", true);
                SetBoolIfExists(animatorData, "playOnAwake", true);
                animatorData.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(animator);
            }
        }

        return true;
    }

    private static void RemoveLegacyWaveEnemies(Scene scene)
    {
        GameObject[] objects = scene.GetRootGameObjects();
        int removed = 0;
        foreach (GameObject candidate in objects)
        {
            if (candidate == null || candidate.scene != scene || !IsLegacyWaveEnemyName(candidate.name)) continue;
            Undo.DestroyObjectImmediate(candidate);
            removed++;
        }

        if (removed > 0)
            Debug.Log($"[03_5 Setup] Removed {removed} legacy generated wave enemies.");
    }

    private static bool IsLegacyWaveEnemyName(string objectName)
    {
        return objectName.StartsWith("Oleada1_Enemy_") ||
               objectName.StartsWith("Oleada2_Enemy_") ||
               objectName.StartsWith("Oleada3_Enemy_");
    }

    private static void SetFloatIfExists(SerializedObject serializedObject, string propertyName, float value)
    {
        SerializedProperty property = serializedObject.FindProperty(propertyName);
        if (property != null) property.floatValue = value;
    }

    private static void SetBoolIfExists(SerializedObject serializedObject, string propertyName, bool value)
    {
        SerializedProperty property = serializedObject.FindProperty(propertyName);
        if (property != null) property.boolValue = value;
    }

    private static void SetColorIfExists(SerializedObject serializedObject, string propertyName, Color value)
    {
        SerializedProperty property = serializedObject.FindProperty(propertyName);
        if (property != null) property.colorValue = value;
    }

    private static void EnsureReturnTo03(Scene scene)
    {
        GameObject go = FindByName(scene, "GoalZone_Return03");
        if (go == null)
        {
            go = new GameObject("GoalZone_Return03");
            go.transform.position = new Vector3(-8f, -1.5f, 0f);
            go.transform.localScale = new Vector3(2f, 3f, 1f);
            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            go.AddComponent<GoalZone>();
        }

        var gz = go.GetComponent<GoalZone>();
        if (gz == null) return;
        var so = new SerializedObject(gz);
        var p = so.FindProperty("sceneToLoad"); if (p != null) p.stringValue = "03_SubnivelesCorp";
        p = so.FindProperty("delay"); if (p != null) p.floatValue = 1f;
        p = so.FindProperty("message"); if (p != null) p.stringValue = "REGRESO // Volviendo a Subniveles Corp.";
        p = so.FindProperty("triggerVictory"); if (p != null) p.boolValue = false;
        p = so.FindProperty("useArrivalPosition"); if (p != null) p.boolValue = false;
        p = so.FindProperty("targetSpawnPointName"); if (p != null) p.stringValue = "";
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(gz);
    }

    private static void WireExitsToWaveCompletion(Scene scene)
    {
        GameObject wmGo = FindByName(scene, "WaveManager_03_5");
        WaveManager wm = wmGo != null ? wmGo.GetComponent<WaveManager>() : null;

        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (GoalZone gz in root.GetComponentsInChildren<GoalZone>(true))
            {
                if (gz == null) continue;
                var so = new SerializedObject(gz);
                var sceneProp = so.FindProperty("sceneToLoad");
                string target = sceneProp != null ? sceneProp.stringValue : "";
                bool isExit = !string.IsNullOrWhiteSpace(target) && target != scene.name;
                var req = so.FindProperty("requiresWavesCleared");
                var reqWm = so.FindProperty("requiredWaveManager");
                var msg = so.FindProperty("wavesLockedMessage");
                if (req != null) req.boolValue = isExit;
                if (reqWm != null) reqWm.objectReferenceValue = isExit ? wm : null;
                if (msg != null && isExit) msg.stringValue = "ACCESO BLOQUEADO // Completa las 3 oleadas para avanzar.";
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(gz);
            }

            foreach (ScenePortal sp in root.GetComponentsInChildren<ScenePortal>(true))
            {
                if (sp == null) continue;
                var so = new SerializedObject(sp);
                var sceneProp = so.FindProperty("sceneToLoad");
                string target = sceneProp != null ? sceneProp.stringValue : "";
                bool isExit = !string.IsNullOrWhiteSpace(target) && target != scene.name;
                var req = so.FindProperty("requiresWavesCleared");
                var reqWm = so.FindProperty("requiredWaveManager");
                var msg = so.FindProperty("wavesLockedMessage");
                if (req != null) req.boolValue = isExit;
                if (reqWm != null) reqWm.objectReferenceValue = isExit ? wm : null;
                if (msg != null && isExit) msg.stringValue = "ACCESO BLOQUEADO // Completa las 3 oleadas para avanzar.";
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(sp);
            }
        }
    }

    private static GameObject FindByName(Scene scene, string name)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (root.name == name) return root;
            var t = root.transform.Find(name);
            if (t != null) return t.gameObject;
        }
        return null;
    }
}
