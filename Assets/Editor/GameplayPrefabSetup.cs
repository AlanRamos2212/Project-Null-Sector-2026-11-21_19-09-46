using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class GameplayPrefabSetup
{
    private const string EnemyPrefabPath = "Assets/Prefabs/Enemy_Base.prefab";
    private const string FallZonePrefabPath = "Assets/Prefabs/FallDeathZone.prefab";
    private const string HazardPrefabPath = "Assets/Prefabs/Hazard_1.prefab";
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
        GameObject[] platformPrefabs =
        {
            AssetDatabase.LoadAssetAtPath<GameObject>(PlatformXsPath),
            AssetDatabase.LoadAssetAtPath<GameObject>(PlatformSPath),
            AssetDatabase.LoadAssetAtPath<GameObject>(PlatformMPath),
            AssetDatabase.LoadAssetAtPath<GameObject>(PlatformLPath)
        };

        if (enemyPrefab == null || fallZonePrefab == null || hazardPrefab == null ||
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
            bool addedFallZone = AddFallDeathZone(scene, fallZonePrefab);
            bool changed = sceneEnemies > 0 || scenePlatforms > 0 || sceneHazards > 0 || addedFallZone;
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
            if (addedFallZone)
                fallZoneCount++;

            if (openedHere && !saveFailed)
                EditorSceneManager.CloseScene(scene, true);
        }

        if (originalActiveScene.IsValid() && originalActiveScene.isLoaded)
            SceneManager.SetActiveScene(originalActiveScene);

        Debug.Log($"[PrefabSetup] Converted enemies={enemyCount}, platforms={platformCount}, hazards={hazardCount}; added fall zones={fallZoneCount}; save failures={saveFailureCount}.");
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

    private static bool AddFallDeathZone(Scene scene, GameObject prefab)
    {
        FallDeathZone[] existing = UnityEngine.Object.FindObjectsByType<FallDeathZone>(FindObjectsInactive.Include);
        foreach (FallDeathZone zone in existing)
            if (zone != null && zone.gameObject.scene == scene)
                return false;

        BoxCollider2D[] groundColliders = UnityEngine.Object.FindObjectsByType<BoxCollider2D>(FindObjectsInactive.Include);
        BoxCollider2D ground = null;
        foreach (BoxCollider2D collider in groundColliders)
        {
            if (collider == null || collider.gameObject.scene != scene ||
                collider.gameObject.name != "Ground" || collider.isTrigger)
                continue;
            if (ground == null || collider.bounds.size.x > ground.bounds.size.x)
                ground = collider;
        }

        if (ground == null)
        {
            Debug.LogError($"[PrefabSetup] Cannot place a fall zone in {scene.name}: Ground collider not found.");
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
        zoneObject.transform.position = new Vector3(
            ground.bounds.center.x,
            ground.bounds.min.y - 1.5f,
            ground.bounds.center.z);
        zoneObject.transform.localScale = new Vector3(
            Mathf.Max(ground.bounds.size.x + 20f, 60f),
            1.5f,
            1f);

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
