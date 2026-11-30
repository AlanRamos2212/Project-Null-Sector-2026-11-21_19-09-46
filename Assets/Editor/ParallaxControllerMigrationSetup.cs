using System.Collections.Generic;
using System.Linq;
using NullSector.Environment;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Migrates legacy ParallaxLayer components to the serialized ParallaxController.
/// Menu: Tools > Polish Zones > Apply ParallaxController
/// </summary>
public static class ParallaxControllerMigrationSetup
{
    private const string Scene02Path = "Assets/Scenes/02_SubnivelesCorp.unity";
    private const string Scene03Path = "Assets/Scenes/03_SubnivelesCorp.unity";
    private const string ControllerObjectName = "ParallaxController";
    private const string ForegroundObjectName = "BG_Foreground";
    private const string ForegroundSpritePath = "Assets/Backgrounds/Zone03/Zone03_Near.png";

    private struct ControllerLayerConfig
    {
        public string Name;
        public float FactorX;
        public float FactorY;
        public bool InfiniteHorizontal;

        public ControllerLayerConfig(string name, float factorX, float factorY, bool infiniteHorizontal)
        {
            Name = name;
            FactorX = factorX;
            FactorY = factorY;
            InfiniteHorizontal = infiniteHorizontal;
        }
    }

    private static readonly ControllerLayerConfig[] Zone02Layers =
    {
        new ControllerLayerConfig("BG_Far", 0.9f, 0.1f, true),
        new ControllerLayerConfig("BG_Mid", 0.65f, 0.1f, true),
        new ControllerLayerConfig("BG_Near", 0.35f, 0.1f, true)
    };

    private static readonly ControllerLayerConfig[] Zone03Layers =
    {
        new ControllerLayerConfig("BG_Far", 0.9f, 0.1f, true),
        new ControllerLayerConfig("BG_Mid", 0.65f, 0.1f, true),
        new ControllerLayerConfig("BG_Near", 0.35f, 0.1f, true),
        new ControllerLayerConfig("Grid", 0f, 0f, false),
        new ControllerLayerConfig(ForegroundObjectName, -0.25f, 0.1f, true)
    };

    [MenuItem("Tools/Polish Zones/Apply ParallaxController")]
    public static void Ensure()
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        Scene scene02 = EditorSceneManager.OpenScene(Scene02Path, OpenSceneMode.Single);
        Camera cam02 = Object.FindAnyObjectByType<Camera>();
        if (cam02 != null)
        {
            InitialZoneParallaxSetup.Configure(cam02.transform);
        }
        else
        {
            Debug.LogWarning("[ParallaxMigration] 02 camera not found");
        }

        EditorSceneManager.MarkSceneDirty(scene02);
        EditorSceneManager.SaveScene(scene02);
        Debug.Log("[ParallaxMigration] 02 done");

        Scene scene03 = EditorSceneManager.OpenScene(Scene03Path, OpenSceneMode.Single);
        Camera cam03 = Object.FindAnyObjectByType<Camera>();
        if (cam03 != null)
        {
            ZoneBackgroundSceneSetup.ConfigureZone03(cam03.transform);
        }
        else
        {
            Debug.LogWarning("[ParallaxMigration] 03 camera not found");
        }

        EditorSceneManager.MarkSceneDirty(scene03);
        EditorSceneManager.SaveScene(scene03);
        Debug.Log("[ParallaxMigration] 03 done");

        Debug.Log("[ParallaxMigration] Ensure complete.");
    }

    public static void ApplyController(Transform cam, bool zone03)
    {
        if (cam == null)
        {
            Debug.LogWarning("[ParallaxMigration] Camera transform not found");
            return;
        }

        GameObject controllerRoot = GetOrCreateRootObject(ControllerObjectName);
        ParallaxController controller = controllerRoot.GetComponent<ParallaxController>();
        if (controller == null)
            controller = Undo.AddComponent<ParallaxController>(controllerRoot);

        ControllerLayerConfig[] configs = zone03 ? Zone03Layers : Zone02Layers;
        bool createForegroundVisual = zone03 && FindRootObject(ForegroundObjectName) == null;

        var layerObjects = new List<GameObject>(configs.Length);
        foreach (ControllerLayerConfig config in configs)
        {
            GameObject go = GetOrCreateRootObject(config.Name);
            if (createForegroundVisual && config.Name == ForegroundObjectName)
                ConfigureForegroundVisual(go);
            layerObjects.Add(go);
        }

        if (zone03)
        {
            GameObject grid = FindRootObject("Grid");
            if (grid != null)
                layerObjects.Add(grid);
        }

        RemoveLegacyParallaxLayers(layerObjects);
        ApplyTiledBounds(layerObjects, configs.Length);

        SerializedObject so = new SerializedObject(controller);
        so.FindProperty("cameraTransform").objectReferenceValue = cam;

        SerializedProperty layersProperty = so.FindProperty("layers");
        layersProperty.arraySize = configs.Length;

        for (int i = 0; i < configs.Length; i++)
        {
            SerializedProperty layer = layersProperty.GetArrayElementAtIndex(i);
            layer.FindPropertyRelative("layerName").stringValue = configs[i].Name;
            layer.FindPropertyRelative("layerTransform").objectReferenceValue = layerObjects[i] != null ? layerObjects[i].transform : null;
            layer.FindPropertyRelative("parallaxFactorX").floatValue = configs[i].FactorX;
            layer.FindPropertyRelative("parallaxFactorY").floatValue = configs[i].FactorY;
            layer.FindPropertyRelative("infiniteHorizontal").boolValue = configs[i].InfiniteHorizontal;
            layer.FindPropertyRelative("spriteUnitSizeX").floatValue = 0f;
            layer.FindPropertyRelative("startPosition").vector3Value = Vector3.zero;
        }

        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(controller);

        Debug.Log("[ParallaxMigration] zone03=" + (zone03 ? "true" : "false") + ": " + configs.Length + " layers, ParallaxLayer removed");
    }

    private static GameObject FindRootObject(string name)
    {
        return SceneManager.GetActiveScene().GetRootGameObjects()
            .FirstOrDefault(root => root != null && root.name == name);
    }

    private static GameObject GetOrCreateRootObject(string name)
    {
        GameObject go = FindRootObject(name);
        if (go != null)
            return go;

        go = new GameObject(name);
        Undo.RegisterCreatedObjectUndo(go, "Create " + name);
        return go;
    }

    private static void ConfigureForegroundVisual(GameObject go)
    {
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(ForegroundSpritePath);

        SpriteRenderer sr = go.GetComponent<SpriteRenderer>();
        if (sr == null)
            sr = Undo.AddComponent<SpriteRenderer>(go);

        if (sr != null)
        {
            sr.sprite = sprite;
            sr.color = new Color(0.05f, 0.07f, 0.10f, 0.55f);
            sr.sortingOrder = 20;
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = new Vector2(110f, 6.14f);
        }

        go.transform.localScale = Vector3.one;
        go.transform.position = new Vector3(10f, -5.14f, 0f);
    }

    private static void RemoveLegacyParallaxLayers(List<GameObject> layerObjects)
    {
        foreach (GameObject go in layerObjects)
        {
            if (go == null) continue;

            global::ParallaxLayer[] legacyLayers = go.GetComponents<global::ParallaxLayer>();
            for (int i = legacyLayers.Length - 1; i >= 0; i--)
                Undo.DestroyObjectImmediate(legacyLayers[i]);
        }
    }

    private static void ApplyTiledBounds(List<GameObject> layerObjects, int layerCount)
    {
        for (int i = 0; i < layerCount; i++)
        {
            GameObject go = layerObjects[i];
            if (go == null) continue;

            SpriteRenderer sr = go.GetComponent<SpriteRenderer>();
            if (sr == null || sr.sprite == null) continue;

            Vector2 oldBounds = sr.bounds.size;
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = oldBounds;
            go.transform.localScale = Vector3.one;
        }
    }
}
