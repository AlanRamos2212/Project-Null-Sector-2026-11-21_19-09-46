using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

public static class GameplayPrefabSetup
{
    private const string EnemyPrefabPath = "Assets/Prefabs/Enemy_Base.prefab";
    private const string FallZonePrefabPath = "Assets/Prefabs/FallDeathZone.prefab";
    private const string HazardPrefabPath = "Assets/Prefabs/Hazard_1.prefab";
    private const string HealthPackPrefabPath = "Assets/Prefabs/HealthPack.prefab";
    private const string KeyFragmentPrefabPath = "Assets/Prefabs/KeyFragment.prefab";
    private const string PlatformXsPath = "Assets/Prefabs/Platform_XS.prefab";
    private const string PlatformSPath = "Assets/Prefabs/Platform_S.prefab";
    private const string PlatformMPath = "Assets/Prefabs/Platform_M.prefab";
    private const string PlatformLPath = "Assets/Prefabs/Platform_L.prefab";

    private static readonly string[] GameplayScenes =
    {
        "Assets/Scenes/02_SubnivelesCorp.unity",
        "Assets/Scenes/03_SubnivelesCorp.unity",
        "Assets/Scenes/04_BossArena.unity",
        "Assets/Scenes/05_NuevaZona.unity"
    };

    [MenuItem("Tools/Prefab Setup/Convert Level Pieces and Add Fall Zones")]
    public static void EnsureGameplayPrefabs()
    {
        if (Application.isPlaying)
        {
            Debug.LogError("[PrefabSetup] Stop Play Mode before modifying scenes.");
            return;
        }

        GameObject enemyPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(EnemyPrefabPath);
        GameObject fallZonePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(FallZonePrefabPath);
        GameObject hazardPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(HazardPrefabPath);
        GameObject healthPackPrefab = EnsureHealthPackPrefab();
        GameObject keyFragmentPrefab = EnsureKeyFragmentPrefab();
        GameObject[] platformPrefabs =
        {
            AssetDatabase.LoadAssetAtPath<GameObject>(PlatformXsPath),
            AssetDatabase.LoadAssetAtPath<GameObject>(PlatformSPath),
            AssetDatabase.LoadAssetAtPath<GameObject>(PlatformMPath),
            AssetDatabase.LoadAssetAtPath<GameObject>(PlatformLPath)
        };

        if (enemyPrefab == null || fallZonePrefab == null || hazardPrefab == null ||
            healthPackPrefab == null || keyFragmentPrefab == null ||
            platformPrefabs[0] == null || platformPrefabs[1] == null ||
            platformPrefabs[2] == null || platformPrefabs[3] == null)
        {
            Debug.LogError("[PrefabSetup] A required prefab is missing; no scenes were changed.");
            return;
        }

        Scene originalActiveScene = SceneManager.GetActiveScene();
        int enemyCount = 0;
        int platformCount = 0;
        int hazardCount = 0;
        int healthPackCount = 0;
        int keyFragmentCount = 0;
        int fallZoneCount = 0;
        int saveFailureCount = 0;

        foreach (string scenePath in GameplayScenes)
        {
            Scene scene = SceneManager.GetSceneByPath(scenePath);
            bool openedHere = !scene.isLoaded;
            if (openedHere)
                scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Additive);

            if (scene.isDirty)
            {
                Debug.LogWarning($"[PrefabSetup] Skipped {scene.name}: it has unsaved changes.");
                if (openedHere)
                    EditorSceneManager.CloseScene(scene, true);
                continue;
            }

            int sceneEnemies = ConvertEnemies(scene, enemyPrefab);
            int scenePlatforms = ConvertPlatforms(scene, platformPrefabs);
            int sceneHazards = ConvertHazards(scene, hazardPrefab);
            int sceneHealthPacks = ConvertHealthPickups(scene, healthPackPrefab);
            int sceneKeys = ConvertKeyFragments(scene, keyFragmentPrefab);
            bool tilemapPhysicsChanged = EnsureTilemapGroundPhysics(scene);
            bool addedFallZone = AddFallDeathZone(scene, fallZonePrefab);
            bool fallZoneResized = ResizeFallDeathZone(scene);
            bool changed = sceneEnemies > 0 || scenePlatforms > 0 || sceneHazards > 0 ||
                sceneHealthPacks > 0 || sceneKeys > 0 || tilemapPhysicsChanged ||
                addedFallZone || fallZoneResized;
            bool saveFailed = false;

            if (changed)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene))
                {
                    Debug.LogError($"[PrefabSetup] Failed to save {scene.path}.");
                    saveFailed = true;
                    saveFailureCount++;
                }
            }

            enemyCount += sceneEnemies;
            platformCount += scenePlatforms;
            hazardCount += sceneHazards;
            healthPackCount += sceneHealthPacks;
            keyFragmentCount += sceneKeys;
            if (addedFallZone)
                fallZoneCount++;

            if (openedHere && !saveFailed)
                EditorSceneManager.CloseScene(scene, true);
        }

        if (originalActiveScene.IsValid() && originalActiveScene.isLoaded)
            SceneManager.SetActiveScene(originalActiveScene);

        Debug.Log($"[PrefabSetup] Converted enemies={enemyCount}, platforms={platformCount}, hazards={hazardCount}, health packs={healthPackCount}, keys={keyFragmentCount}; added fall zones={fallZoneCount}; save failures={saveFailureCount}.");
    }

    private static GameObject EnsureHealthPackPrefab()
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(HealthPackPrefabPath);
        if (prefab != null)
            return prefab;

        const string sourceScenePath = "Assets/Scenes/02_SubnivelesCorp.unity";
        Scene scene = SceneManager.GetSceneByPath(sourceScenePath);
        bool openedHere = !scene.isLoaded;
        if (openedHere)
            scene = EditorSceneManager.OpenScene(sourceScenePath, OpenSceneMode.Additive);

        if (scene.isDirty)
        {
            Debug.LogWarning("[PrefabSetup] Cannot create HealthPack.prefab: scene 02 has unsaved changes.");
            if (openedHere) EditorSceneManager.CloseScene(scene, true);
            return null;
        }

        GameObject source = null;
        GameObject[] sceneObjects = UnityEngine.Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include);
        foreach (GameObject candidate in sceneObjects)
        {
            if (candidate != null && candidate.scene == scene && candidate.name == "Prop_Energy_2")
            {
                source = candidate;
                break;
            }
        }

        if (source == null || source.GetComponent<Pickup>() == null ||
            source.GetComponent<SpriteRenderer>() == null || source.GetComponent<Collider2D>() == null)
        {
            Debug.LogError("[PrefabSetup] Prop_Energy_2 in scene 02 must have Pickup, SpriteRenderer, and Collider2D.");
            if (openedHere) EditorSceneManager.CloseScene(scene, true);
            return null;
        }

        GameObject savedPrefab = PrefabUtility.SaveAsPrefabAssetAndConnect(
            source, HealthPackPrefabPath, InteractionMode.AutomatedAction);
        if (savedPrefab == null)
        {
            Debug.LogError("[PrefabSetup] Could not create HealthPack.prefab from Prop_Energy_2.");
            return null;
        }

        EditorSceneManager.MarkSceneDirty(scene);
        bool saveFailed = !EditorSceneManager.SaveScene(scene);
        if (saveFailed)
            Debug.LogError("[PrefabSetup] HealthPack prefab was created, but scene 02 could not be saved.");
        if (openedHere && !saveFailed)
            EditorSceneManager.CloseScene(scene, true);

        AssetDatabase.Refresh();
        return AssetDatabase.LoadAssetAtPath<GameObject>(HealthPackPrefabPath);
    }

    private static GameObject EnsureKeyFragmentPrefab()
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(KeyFragmentPrefabPath);
        if (prefab != null && prefab.GetComponent<KeyFragment>() != null &&
            prefab.GetComponent<SpriteRenderer>() != null && prefab.GetComponent<Collider2D>() != null)
            return prefab;

        Sprite keySprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/SpaceRunner/Effects/Other sprites/Diamond.png");
        if (keySprite == null)
        {
            Debug.LogError("[PrefabSetup] Diamond.png could not be loaded as a Sprite for KeyFragment.prefab.");
            return null;
        }

        var source = new GameObject("KeyFragment");
        var renderer = source.AddComponent<SpriteRenderer>();
        renderer.sprite = keySprite;
        renderer.color = new Color(1f, 0.05f, 0.72f, 1f);
        renderer.sortingOrder = 7;
        var collider = source.AddComponent<BoxCollider2D>();
        collider.isTrigger = true;
        collider.size = new Vector2(0.8f, 0.8f);
        var fragment = source.AddComponent<KeyFragment>();
        var fragmentData = new SerializedObject(fragment);
        fragmentData.FindProperty("id").intValue = 0;
        fragmentData.ApplyModifiedPropertiesWithoutUndo();
        source.AddComponent<FloatBob>();

        GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(source, KeyFragmentPrefabPath);
        UnityEngine.Object.DestroyImmediate(source);
        if (savedPrefab == null)
        {
            Debug.LogError("[PrefabSetup] Could not create KeyFragment.prefab.");
            return null;
        }

        AssetDatabase.Refresh();
        return AssetDatabase.LoadAssetAtPath<GameObject>(KeyFragmentPrefabPath);
    }

    private static int ConvertEnemies(Scene scene, GameObject prefab)
    {
        EnemyHealth[] enemies = UnityEngine.Object.FindObjectsByType<EnemyHealth>(FindObjectsInactive.Include);
        int converted = 0;

        foreach (EnemyHealth oldHealth in enemies)
        {
            if (oldHealth == null || oldHealth.gameObject.scene != scene ||
                oldHealth.GetComponent<EnemyAI>() == null ||
                PrefabUtility.IsPartOfPrefabInstance(oldHealth.gameObject))
                continue;

            GameObject original = oldHealth.gameObject;
            EnemyAI oldAi = original.GetComponent<EnemyAI>();
            SpriteRenderer oldRenderer = original.GetComponent<SpriteRenderer>();
            Rigidbody2D oldBody = original.GetComponent<Rigidbody2D>();
            BoxCollider2D[] oldColliders = original.GetComponents<BoxCollider2D>();
            bool isActive = original.activeSelf;
            if (!HasOnlyComponents(original, typeof(Transform), typeof(EnemyHealth), typeof(EnemyAI),
                typeof(SpriteRenderer), typeof(Rigidbody2D), typeof(BoxCollider2D)))
                continue;

            GameObject replacement = ReplaceWithPrefab(original, prefab, scene, instance =>
            {
                EnemyHealth newHealth = instance.GetComponent<EnemyHealth>();
                EnemyAI newAi = instance.GetComponent<EnemyAI>();
                if (newHealth == null || newAi == null)
                {
                    Debug.LogError($"[PrefabSetup] Enemy_Base is missing EnemyHealth or EnemyAI: {original.name}.");
                    return false;
                }

                EditorUtility.CopySerialized(oldHealth, newHealth);
                EditorUtility.CopySerialized(oldAi, newAi);
                if (!CopyEnemyWaypoints(oldAi, newAi, instance.transform))
                {
                    Debug.LogError($"[PrefabSetup] Could not map the two waypoints for {original.name}; skipped conversion.");
                    return false;
                }
                CopySpriteRenderer(oldRenderer, instance.GetComponent<SpriteRenderer>());
                CopyRigidbody(oldBody, instance.GetComponent<Rigidbody2D>());
                CopyColliders(oldColliders, instance);
                instance.SetActive(isActive);
                return true;
            });

            if (replacement != null)
                converted++;
        }

        return converted;
    }

    private static int ConvertPlatforms(Scene scene, GameObject[] prefabs)
    {
        BoxCollider2D[] colliders = UnityEngine.Object.FindObjectsByType<BoxCollider2D>(FindObjectsInactive.Include);
        int converted = 0;

        foreach (BoxCollider2D oldCollider in colliders)
        {
            if (oldCollider == null || oldCollider.gameObject.scene != scene ||
                !oldCollider.gameObject.name.StartsWith("Platform_", StringComparison.Ordinal) ||
                oldCollider.isTrigger || oldCollider.GetComponent<SpriteRenderer>() != null ||
                PrefabUtility.IsPartOfPrefabInstance(oldCollider.gameObject) ||
                oldCollider.gameObject.GetComponents<BoxCollider2D>().Length != 1 ||
                !HasOnlyComponents(oldCollider.gameObject, typeof(Transform), typeof(BoxCollider2D)))
                continue;

            GameObject original = oldCollider.gameObject;
            bool isActive = original.activeSelf;
            Transform oldTransform = original.transform;
            Transform oldParent = oldTransform.parent;
            Vector3 oldWorldScale = oldTransform.lossyScale;
            Vector3 parentWorldScale = oldParent != null ? oldParent.lossyScale : Vector3.one;
            Vector2 size = new Vector2(
                oldCollider.size.x * oldWorldScale.x / parentWorldScale.x,
                oldCollider.size.y * oldWorldScale.y / parentWorldScale.y);
            Vector2 offset = new Vector2(
                oldCollider.offset.x * oldWorldScale.x / parentWorldScale.x,
                oldCollider.offset.y * oldWorldScale.y / parentWorldScale.y);
            GameObject prefab = SelectPlatformPrefab(oldCollider.bounds.size.x, prefabs);

            GameObject replacement = ReplaceWithPrefab(original, prefab, scene, instance =>
            {
                instance.transform.localScale = Vector3.one;
                BoxCollider2D newCollider = instance.GetComponent<BoxCollider2D>();
                SpriteRenderer renderer = instance.GetComponent<SpriteRenderer>();
                if (newCollider == null || renderer == null)
                {
                    Debug.LogError($"[PrefabSetup] Platform prefab is missing its collider or renderer: {original.name}.");
                    return false;
                }

                EditorUtility.CopySerialized(oldCollider, newCollider);
                newCollider.size = size;
                newCollider.offset = offset;
                renderer.size = size;
                instance.SetActive(isActive);
                return true;
            });

            if (replacement != null)
                converted++;
        }

        return converted;
    }

    private static int ConvertHazards(Scene scene, GameObject prefab)
    {
        Hazard[] hazards = UnityEngine.Object.FindObjectsByType<Hazard>(FindObjectsInactive.Include);
        int converted = 0;

        foreach (Hazard oldHazard in hazards)
        {
            if (oldHazard == null || oldHazard.gameObject.scene != scene ||
                PrefabUtility.IsPartOfPrefabInstance(oldHazard.gameObject))
                continue;

            GameObject original = oldHazard.gameObject;
            SpriteRenderer oldRenderer = original.GetComponent<SpriteRenderer>();
            BoxCollider2D[] oldColliders = original.GetComponents<BoxCollider2D>();
            bool isActive = original.activeSelf;
            if (!HasOnlyComponents(original, typeof(Transform), typeof(Hazard), typeof(SpriteRenderer),
                typeof(BoxCollider2D)))
                continue;

            GameObject replacement = ReplaceWithPrefab(original, prefab, scene, instance =>
            {
                Hazard newHazard = instance.GetComponent<Hazard>();
                if (newHazard == null)
                {
                    Debug.LogError($"[PrefabSetup] Hazard_1 is missing Hazard: {original.name}.");
                    return false;
                }

                EditorUtility.CopySerialized(oldHazard, newHazard);
                CopySpriteRenderer(oldRenderer, instance.GetComponent<SpriteRenderer>());
                CopyColliders(oldColliders, instance);
                instance.SetActive(isActive);
                return true;
            });

            if (replacement != null)
                converted++;
        }

        return converted;
    }

    private static int ConvertHealthPickups(Scene scene, GameObject prefab)
    {
        Pickup[] pickups = UnityEngine.Object.FindObjectsByType<Pickup>(FindObjectsInactive.Include);
        int converted = 0;

        foreach (Pickup oldPickup in pickups)
        {
            if (oldPickup == null || oldPickup.gameObject.scene != scene ||
                oldPickup.GetComponent<HealthSystem>() != null ||
                PrefabUtility.IsPartOfPrefabInstance(oldPickup.gameObject))
                continue;

            var oldPickupObject = new SerializedObject(oldPickup);
            SerializedProperty healProperty = oldPickupObject.FindProperty("healAmount");
            if (healProperty == null || healProperty.floatValue <= 0f)
                continue;

            GameObject original = oldPickup.gameObject;
            if (!HasOnlyComponents(original, typeof(Transform), typeof(Pickup),
                typeof(SpriteRenderer), typeof(BoxCollider2D), typeof(FloatBob)))
                continue;

            SpriteRenderer oldRenderer = original.GetComponent<SpriteRenderer>();
            BoxCollider2D[] oldColliders = original.GetComponents<BoxCollider2D>();
            FloatBob oldBob = original.GetComponent<FloatBob>();
            bool isActive = original.activeSelf;

            GameObject replacement = ReplaceWithPrefab(original, prefab, scene, instance =>
            {
                Pickup newPickup = instance.GetComponent<Pickup>();
                if (newPickup == null)
                {
                    Debug.LogError($"[PrefabSetup] HealthPack prefab is missing Pickup: {original.name}.");
                    return false;
                }

                EditorUtility.CopySerialized(oldPickup, newPickup);
                CopySpriteRenderer(oldRenderer, instance.GetComponent<SpriteRenderer>());
                CopyColliders(oldColliders, instance);
                FloatBob newBob = instance.GetComponent<FloatBob>();
                if (oldBob != null && newBob != null)
                    EditorUtility.CopySerialized(oldBob, newBob);
                instance.SetActive(isActive);
                return true;
            });

            if (replacement != null)
                converted++;
        }

        return converted;
    }

    private static int ConvertKeyFragments(Scene scene, GameObject prefab)
    {
        KeyFragment[] fragments = UnityEngine.Object.FindObjectsByType<KeyFragment>(FindObjectsInactive.Include);
        int converted = 0;

        foreach (KeyFragment oldFragment in fragments)
        {
            if (oldFragment == null || oldFragment.gameObject.scene != scene ||
                PrefabUtility.IsPartOfPrefabInstance(oldFragment.gameObject))
                continue;

            GameObject original = oldFragment.gameObject;
            if (!HasOnlyComponents(original, typeof(Transform), typeof(KeyFragment),
                typeof(SpriteRenderer), typeof(BoxCollider2D), typeof(FloatBob)))
                continue;

            SpriteRenderer oldRenderer = original.GetComponent<SpriteRenderer>();
            BoxCollider2D[] oldColliders = original.GetComponents<BoxCollider2D>();
            FloatBob oldBob = original.GetComponent<FloatBob>();
            bool isActive = original.activeSelf;

            GameObject replacement = ReplaceWithPrefab(original, prefab, scene, instance =>
            {
                KeyFragment newFragment = instance.GetComponent<KeyFragment>();
                if (newFragment == null)
                {
                    Debug.LogError($"[PrefabSetup] KeyFragment prefab is missing KeyFragment: {original.name}.");
                    return false;
                }

                EditorUtility.CopySerialized(oldFragment, newFragment);
                CopySpriteRenderer(oldRenderer, instance.GetComponent<SpriteRenderer>());
                SpriteRenderer newRenderer = instance.GetComponent<SpriteRenderer>();
                if (newRenderer != null)
                    newRenderer.color = new Color(1f, 0.05f, 0.72f, 1f);
                CopyColliders(oldColliders, instance);
                FloatBob newBob = instance.GetComponent<FloatBob>();
                if (oldBob != null && newBob != null)
                    EditorUtility.CopySerialized(oldBob, newBob);
                instance.SetActive(isActive);
                return true;
            });

            if (replacement != null)
                converted++;
        }

        return converted;
    }

    private static bool AddFallDeathZone(Scene scene, GameObject prefab)
    {
        FallDeathZone[] existing = UnityEngine.Object.FindObjectsByType<FallDeathZone>(FindObjectsInactive.Include);
        foreach (FallDeathZone zone in existing)
            if (zone != null && zone.gameObject.scene == scene)
                return false;

        if (!TryGetFloorBounds(scene, out Bounds floorBounds))
        {
            Debug.LogError($"[PrefabSetup] Cannot place a fall zone in {scene.name}: floor bounds were not found.");
            return false;
        }

        GameObject zoneObject = PrefabUtility.InstantiatePrefab(prefab, scene) as GameObject;
        if (zoneObject == null)
        {
            Debug.LogError($"[PrefabSetup] Failed to instantiate a fall zone in {scene.name}.");
            return false;
        }

        Undo.RegisterCreatedObjectUndo(zoneObject, "Create Fall Death Zone");
        zoneObject.name = "FallDeathZone";
        PositionFallDeathZone(zoneObject, floorBounds);

        BoxCollider2D zoneCollider = zoneObject.GetComponent<BoxCollider2D>();
        if (zoneCollider == null)
        {
            Debug.LogError($"[PrefabSetup] FallDeathZone prefab has no BoxCollider2D in {scene.name}.");
            Undo.DestroyObjectImmediate(zoneObject);
            return false;
        }

        zoneCollider.isTrigger = true;
        EditorUtility.SetDirty(zoneObject);
        return true;
    }

    private static bool EnsureTilemapGroundPhysics(Scene scene)
    {
        Tilemap[] tilemaps = UnityEngine.Object.FindObjectsByType<Tilemap>(FindObjectsInactive.Include);
        Tilemap tilemap = null;
        foreach (Tilemap candidate in tilemaps)
        {
            if (candidate != null && candidate.gameObject.scene == scene &&
                (tilemap == null || candidate.cellBounds.size.x * candidate.cellBounds.size.y >
                    tilemap.cellBounds.size.x * tilemap.cellBounds.size.y))
                tilemap = candidate;
        }

        if (tilemap == null)
        {
            Debug.LogWarning($"[PrefabSetup] No Tilemap exists in {scene.name}; leaving its platform colliders unchanged.");
            return false;
        }

        int groundLayer = LayerMask.NameToLayer("Ground");
        if (groundLayer < 0)
        {
            Debug.LogError("[PrefabSetup] Ground layer is missing; Tilemap collision cannot be assigned.");
            return false;
        }

        bool changed = false;
        if (tilemap.gameObject.layer != groundLayer)
        {
            tilemap.gameObject.layer = groundLayer;
            changed = true;
        }

        TilemapCollider2D tilemapCollider = tilemap.GetComponent<TilemapCollider2D>();
        if (tilemapCollider == null)
        {
            tilemapCollider = Undo.AddComponent<TilemapCollider2D>(tilemap.gameObject);
            changed = true;
        }

        Rigidbody2D body = tilemap.GetComponent<Rigidbody2D>();
        if (body == null)
        {
            body = Undo.AddComponent<Rigidbody2D>(tilemap.gameObject);
            changed = true;
        }
        if (body.bodyType != RigidbodyType2D.Static)
        {
            body.bodyType = RigidbodyType2D.Static;
            changed = true;
        }
        if (Mathf.Abs(body.gravityScale) > 0.001f)
        {
            body.gravityScale = 0f;
            changed = true;
        }

        CompositeCollider2D composite = tilemap.GetComponent<CompositeCollider2D>();
        if (composite == null)
        {
            composite = Undo.AddComponent<CompositeCollider2D>(tilemap.gameObject);
            changed = true;
        }
        if (composite.geometryType != CompositeCollider2D.GeometryType.Outlines)
        {
            composite.geometryType = CompositeCollider2D.GeometryType.Outlines;
            changed = true;
        }
        if (tilemapCollider.compositeOperation != Collider2D.CompositeOperation.Merge)
        {
            tilemapCollider.compositeOperation = Collider2D.CompositeOperation.Merge;
            changed = true;
        }

        BoundsInt cells = tilemap.cellBounds;
        int floorY = int.MaxValue;
        TileBase floorTile = null;
        foreach (Vector3Int cell in cells.allPositionsWithin)
        {
            TileBase tile = tilemap.GetTile(cell);
            if (tile != null && cell.y < floorY)
            {
                floorY = cell.y;
                floorTile = tile;
            }
        }

        if (floorTile == null)
        {
            Debug.LogError($"[PrefabSetup] Tilemap in {scene.name} contains no tiles.");
            return changed;
        }

        BoxCollider2D ground = FindGroundCollider(scene);
        Bounds groundBounds = ground != null ? GetColliderBounds(ground) : default;
        Vector3 mapMin = tilemap.CellToWorld(new Vector3Int(cells.xMin, floorY, 0));
        Vector3 mapMax = tilemap.CellToWorld(new Vector3Int(cells.xMax, floorY + 1, 0));
        float minX = ground != null ? Mathf.Min(groundBounds.min.x, mapMin.x) : mapMin.x;
        float maxX = ground != null ? Mathf.Max(groundBounds.max.x, mapMax.x) : mapMax.x;

        BoxCollider2D[] platformColliders = UnityEngine.Object.FindObjectsByType<BoxCollider2D>(FindObjectsInactive.Include);
        foreach (BoxCollider2D platform in platformColliders)
        {
            if (platform == null || platform.gameObject.scene != scene || platform.isTrigger ||
                !platform.gameObject.name.StartsWith("Platform_", StringComparison.Ordinal))
                continue;

            Bounds bounds = GetColliderBounds(platform);
            minX = Mathf.Min(minX, bounds.min.x);
            maxX = Mathf.Max(maxX, bounds.max.x);
            if (IsCoveredByTilemap(tilemap, bounds))
            {
                platform.enabled = false;
                EditorUtility.SetDirty(platform);
                changed = true;
            }
        }

        int firstX = tilemap.WorldToCell(new Vector3(minX + 0.001f, mapMin.y, 0f)).x;
        int lastX = tilemap.WorldToCell(new Vector3(maxX - 0.001f, mapMin.y, 0f)).x;
        for (int x = firstX; x <= lastX; x++)
        {
            Vector3Int floorCell = new Vector3Int(x, floorY, 0);
            if (tilemap.GetTile(floorCell) == null)
            {
                tilemap.SetTile(floorCell, floorTile);
                changed = true;
            }
        }

        if (ground != null)
        {
            Transform groundTransform = ground.transform;
            Vector3 position = groundTransform.position;
            Vector3 scale = groundTransform.localScale;
            float width = maxX - minX;
            if (Mathf.Abs(position.x - (minX + maxX) * 0.5f) > 0.001f ||
                Mathf.Abs(scale.x - width) > 0.001f)
            {
                position.x = (minX + maxX) * 0.5f;
                scale.x = width;
                groundTransform.position = position;
                groundTransform.localScale = scale;
                changed = true;
            }
            if (ground.enabled)
            {
                ground.enabled = false;
                changed = true;
            }
            EditorUtility.SetDirty(ground);
        }

        if (changed)
        {
            EditorUtility.SetDirty(tilemap);
            EditorUtility.SetDirty(tilemapCollider);
            EditorUtility.SetDirty(composite);
            EditorUtility.SetDirty(body);
            Debug.Log($"[PrefabSetup] Tilemap collision and continuous floor configured in {scene.name}.");
        }
        return changed;
    }

    private static bool IsCoveredByTilemap(Tilemap tilemap, Bounds bounds)
    {
        if (bounds.size.y > tilemap.layoutGrid.cellSize.y + 0.05f)
            return false;

        Vector3 sample = new Vector3(bounds.center.x, bounds.center.y, 0f);
        int y = tilemap.WorldToCell(sample).y;
        int firstX = tilemap.WorldToCell(new Vector3(bounds.min.x + 0.01f, bounds.center.y, 0f)).x;
        int lastX = tilemap.WorldToCell(new Vector3(bounds.max.x - 0.01f, bounds.center.y, 0f)).x;
        for (int x = firstX; x <= lastX; x++)
            if (!tilemap.HasTile(new Vector3Int(x, y, 0)))
                return false;
        return true;
    }

    private static bool ResizeFallDeathZone(Scene scene)
    {
        FallDeathZone[] zones = UnityEngine.Object.FindObjectsByType<FallDeathZone>(FindObjectsInactive.Include);
        foreach (FallDeathZone zone in zones)
        {
            if (zone == null || zone.gameObject.scene != scene)
                continue;
            if (!TryGetFloorBounds(scene, out Bounds floorBounds))
                return false;

            Vector3 oldPosition = zone.transform.position;
            Vector3 oldScale = zone.transform.localScale;
            PositionFallDeathZone(zone.gameObject, floorBounds);
            bool changed = oldPosition != zone.transform.position || oldScale != zone.transform.localScale;
            BoxCollider2D collider = zone.GetComponent<BoxCollider2D>();
            if (collider != null && !collider.isTrigger)
            {
                collider.isTrigger = true;
                changed = true;
            }
            if (changed)
                EditorUtility.SetDirty(zone.gameObject);
            return changed;
        }
        return false;
    }

    private static void PositionFallDeathZone(GameObject zone, Bounds floorBounds)
    {
        const float zoneHeight = 2f;
        zone.transform.position = new Vector3(
            floorBounds.center.x,
            floorBounds.min.y - 0.1f - zoneHeight * 0.5f,
            floorBounds.center.z);
        zone.transform.localScale = new Vector3(Mathf.Max(floorBounds.size.x + 20f, 60f), zoneHeight, 1f);
    }

    private static bool TryGetFloorBounds(Scene scene, out Bounds bounds)
    {
        Tilemap[] tilemaps = UnityEngine.Object.FindObjectsByType<Tilemap>(FindObjectsInactive.Include);
        foreach (Tilemap tilemap in tilemaps)
        {
            if (tilemap == null || tilemap.gameObject.scene != scene || tilemap.cellBounds.size.x == 0)
                continue;

            BoundsInt cells = tilemap.cellBounds;
            int floorY = int.MaxValue;
            foreach (Vector3Int cell in cells.allPositionsWithin)
                if (tilemap.HasTile(cell) && cell.y < floorY)
                    floorY = cell.y;
            if (floorY == int.MaxValue)
                continue;

            Vector3 min = tilemap.CellToWorld(new Vector3Int(cells.xMin, floorY, 0));
            Vector3 max = tilemap.CellToWorld(new Vector3Int(cells.xMax, floorY + 1, 0));
            bounds = new Bounds((min + max) * 0.5f, max - min);
            return true;
        }

        BoxCollider2D ground = FindGroundCollider(scene);
        if (ground != null)
        {
            bounds = GetColliderBounds(ground);
            return true;
        }

        bounds = default;
        return false;
    }

    private static BoxCollider2D FindGroundCollider(Scene scene)
    {
        BoxCollider2D[] colliders = UnityEngine.Object.FindObjectsByType<BoxCollider2D>(FindObjectsInactive.Include);
        BoxCollider2D ground = null;
        foreach (BoxCollider2D collider in colliders)
        {
            if (collider == null || collider.gameObject.scene != scene ||
                collider.gameObject.name != "Ground" || collider.isTrigger)
                continue;
            if (ground == null || GetColliderBounds(collider).size.x > GetColliderBounds(ground).size.x)
                ground = collider;
        }
        return ground;
    }

    private static Bounds GetColliderBounds(BoxCollider2D collider)
    {
        Vector3 center = collider.transform.TransformPoint(collider.offset);
        Vector3 size = Vector3.Scale(collider.size, collider.transform.lossyScale);
        return new Bounds(center, new Vector3(Mathf.Abs(size.x), Mathf.Abs(size.y), Mathf.Abs(size.z)));
    }

    private static GameObject ReplaceWithPrefab(GameObject original, GameObject prefab, Scene scene, Func<GameObject, bool> configure)
    {
        GameObject replacement = PrefabUtility.InstantiatePrefab(prefab, scene) as GameObject;
        if (replacement == null)
        {
            Debug.LogError($"[PrefabSetup] Failed to instantiate {prefab.name} for {original.name}.");
            return null;
        }

        Undo.RegisterCreatedObjectUndo(replacement, "Replace " + original.name + " with prefab");
        Transform oldTransform = original.transform;
        replacement.transform.SetParent(oldTransform.parent, false);
        replacement.transform.localPosition = oldTransform.localPosition;
        replacement.transform.localRotation = oldTransform.localRotation;
        replacement.transform.localScale = oldTransform.localScale;
        replacement.name = original.name;
        replacement.layer = original.layer;
        replacement.tag = original.tag;

        if (!configure(replacement))
        {
            Undo.DestroyObjectImmediate(replacement);
            return null;
        }

        Dictionary<UnityEngine.Object, UnityEngine.Object> objectMap = BuildObjectMap(original, replacement);
        RemapSceneReferences(scene, original, objectMap);

        while (oldTransform.childCount > 0)
        {
            Transform child = oldTransform.GetChild(0);
            if (objectMap.ContainsKey(child))
                Undo.DestroyObjectImmediate(child.gameObject);
            else
                child.SetParent(replacement.transform, true);
        }

        EditorUtility.SetDirty(replacement);
        Undo.DestroyObjectImmediate(original);
        return replacement;
    }

    private static Dictionary<UnityEngine.Object, UnityEngine.Object> BuildObjectMap(GameObject source, GameObject target)
    {
        var objectMap = new Dictionary<UnityEngine.Object, UnityEngine.Object>
        {
            { source, target },
            { source.transform, target.transform }
        };
        var indices = new Dictionary<Type, int>();

        foreach (Component sourceComponent in source.GetComponents<Component>())
        {
            if (sourceComponent == null || sourceComponent is Transform)
                continue;

            Type componentType = sourceComponent.GetType();
            int index;
            indices.TryGetValue(componentType, out index);
            indices[componentType] = index + 1;
            Component[] targetComponents = target.GetComponents(componentType);
            if (index < targetComponents.Length && targetComponents[index] != null)
                objectMap[sourceComponent] = targetComponents[index];
        }

        Transform[] sourceChildren = source.GetComponentsInChildren<Transform>(true);
        Transform[] targetChildren = target.GetComponentsInChildren<Transform>(true);
        foreach (Transform sourceChild in sourceChildren)
        {
            if (sourceChild == source.transform ||
                !sourceChild.name.StartsWith("WP_", StringComparison.Ordinal) ||
                sourceChild.gameObject.GetComponents<Component>().Length != 1)
                continue;

            int suffixStart = sourceChild.name.LastIndexOf('_');
            if (suffixStart < 0)
                continue;
            string suffix = sourceChild.name.Substring(suffixStart);
            foreach (Transform targetChild in targetChildren)
            {
                if (targetChild != target.transform &&
                    targetChild.name.StartsWith("WP_", StringComparison.Ordinal) &&
                    targetChild.name.EndsWith(suffix, StringComparison.Ordinal))
                {
                    objectMap[sourceChild] = targetChild;
                    break;
                }
            }
        }

        return objectMap;
    }

    private static bool CopyEnemyWaypoints(EnemyAI source, EnemyAI target, Transform targetRoot)
    {
        Transform waypointA = targetRoot.Find("WP_Enemy_Base_A");
        Transform waypointB = targetRoot.Find("WP_Enemy_Base_B");
        if (waypointA == null || waypointB == null)
            return false;

        var sourceSerialized = new SerializedObject(source);
        SerializedProperty sourceWaypoints = sourceSerialized.FindProperty("waypoints");
        if (sourceWaypoints == null || sourceWaypoints.arraySize != 2)
            return false;

        Transform sourceA = sourceWaypoints.GetArrayElementAtIndex(0).objectReferenceValue as Transform;
        Transform sourceB = sourceWaypoints.GetArrayElementAtIndex(1).objectReferenceValue as Transform;
        if (sourceA == null || sourceB == null)
            return false;

        waypointA.position = sourceA.position;
        waypointB.position = sourceB.position;

        var targetSerialized = new SerializedObject(target);
        SerializedProperty targetWaypoints = targetSerialized.FindProperty("waypoints");
        if (targetWaypoints == null)
            return false;
        targetWaypoints.arraySize = 2;
        targetWaypoints.GetArrayElementAtIndex(0).objectReferenceValue = waypointA;
        targetWaypoints.GetArrayElementAtIndex(1).objectReferenceValue = waypointB;
        targetSerialized.ApplyModifiedPropertiesWithoutUndo();
        return true;
    }

    private static bool HasOnlyComponents(GameObject gameObject, params Type[] allowedTypes)
    {
        foreach (Component component in gameObject.GetComponents<Component>())
        {
            if (component == null)
                continue;

            Type componentType = component.GetType();
            bool allowed = false;
            foreach (Type allowedType in allowedTypes)
            {
                if (componentType == allowedType)
                {
                    allowed = true;
                    break;
                }
            }

            if (!allowed)
            {
                Debug.LogWarning($"[PrefabSetup] Skipped {gameObject.name}: unsupported component {componentType.Name} would be lost.");
                return false;
            }
        }

        return true;
    }

    private static void RemapSceneReferences(Scene scene, GameObject oldObject, Dictionary<UnityEngine.Object, UnityEngine.Object> objectMap)
    {
        GameObject[] sceneObjects = UnityEngine.Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include);
        foreach (GameObject sceneObject in sceneObjects)
        {
            if (sceneObject == null || sceneObject.scene != scene || sceneObject == oldObject)
                continue;

            foreach (Component component in sceneObject.GetComponents<Component>())
            {
                if (component == null)
                    continue;

                var serializedObject = new SerializedObject(component);
                SerializedProperty property = serializedObject.GetIterator();
                bool changed = false;
                while (property.NextVisible(true))
                {
                    if (property.propertyType != SerializedPropertyType.ObjectReference)
                        continue;

                    UnityEngine.Object reference = property.objectReferenceValue;
                    if (reference == null || !objectMap.TryGetValue(reference, out UnityEngine.Object replacement))
                        continue;
                    property.objectReferenceValue = replacement;
                    changed = true;
                }

                if (changed)
                    serializedObject.ApplyModifiedPropertiesWithoutUndo();
            }
        }
    }

    private static void CopySpriteRenderer(SpriteRenderer source, SpriteRenderer target)
    {
        if (source == null || target == null)
            return;

        EditorUtility.CopySerialized(source, target);
    }

    private static void CopyRigidbody(Rigidbody2D source, Rigidbody2D target)
    {
        if (source == null || target == null)
            return;

        EditorUtility.CopySerialized(source, target);
        target.linearVelocity = Vector2.zero;
        target.angularVelocity = 0f;
    }

    private static void CopyColliders(BoxCollider2D[] source, GameObject target)
    {
        BoxCollider2D[] destination = target.GetComponents<BoxCollider2D>();
        for (int i = 0; i < source.Length; i++)
        {
            BoxCollider2D targetCollider;
            if (i < destination.Length)
                targetCollider = destination[i];
            else
                targetCollider = Undo.AddComponent<BoxCollider2D>(target);

            EditorUtility.CopySerialized(source[i], targetCollider);
        }
    }

    private static GameObject SelectPlatformPrefab(float width, GameObject[] prefabs)
    {
        if (width <= 3.25f) return prefabs[0];
        if (width <= 4.75f) return prefabs[1];
        if (width <= 6.5f) return prefabs[2];
        return prefabs[3];
    }
}
