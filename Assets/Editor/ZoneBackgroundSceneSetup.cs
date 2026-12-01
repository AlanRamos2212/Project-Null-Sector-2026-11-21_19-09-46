using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Aplica los fondos parallax a las escenas 02 y 03.
/// Menú: Tools > Polish Zones > Apply Backgrounds To Scenes
/// </summary>
public static class ZoneBackgroundSceneSetup
{
    private const string Scene02Path = "Assets/Scenes/02_SubnivelesCorp.unity";
    private const string Scene03Path = "Assets/Scenes/03_SubnivelesCorp.unity";
    private const string Scene04Path = "Assets/Scenes/04_BossArena.unity";

    // Multiplier se conserva solo como ajuste visual heredado; el parallax lo define ParallaxController.
    private struct LayerConfig
    {
        public string Name;
        public string SpritePath;
        public Color Color;
        public int SortingOrder;
        public Vector2 Multiplier;
        public Vector3 Scale;
        public Vector3 Position;
        public Vector2 TiledSize;

        public LayerConfig(string name, string spritePath, Color color, int sortingOrder, Vector2 multiplier, Vector3 scale, Vector3 position, Vector2 tiledSize = default(Vector2))
        {
            Name = name;
            SpritePath = spritePath;
            Color = color;
            SortingOrder = sortingOrder;
            Multiplier = multiplier;
            Scale = scale;
            Position = position;
            TiledSize = tiledSize;
        }
    }

    private static readonly LayerConfig[] Zone03Layers =
    {
        new LayerConfig("BG_Far", "Assets/Backgrounds/Zone03/Zone03_Far.png", new Color(1f, 1f, 1f, 0.9f), -30, new Vector2(0.1f, 0.05f), new Vector3(4f, 1f, 1f), new Vector3(10f, 5.12f, 0f)),
        new LayerConfig("BG_Mid", "Assets/Backgrounds/Zone03/Zone03_Mid.png", new Color(0.9f, 0.95f, 1f, 0.65f), -20, new Vector2(0.25f, 0.1f), new Vector3(4f, 1f, 1f), new Vector3(10f, 0f, 0f)),
        new LayerConfig("BG_Near", "Assets/Backgrounds/Zone03/Zone03_Near.png", new Color(0.85f, 0.9f, 1f, 0.35f), -10, new Vector2(0.45f, 0.15f), new Vector3(4f, 1f, 1f), new Vector3(10f, -5.12f, 0f))
    };

    private static readonly LayerConfig[] Zone04Layers =
    {
        new LayerConfig("BG_Far", "Assets/Backgrounds/Zone03/Zone03_Far.png", new Color(0.45f, 0.35f, 0.4f, 0.95f), -30, new Vector2(0.1f, 0.05f), new Vector3(4f, 1f, 1f), new Vector3(12f, 5.12f, 0f)),
        new LayerConfig("BG_Mid", "Assets/Backgrounds/Zone03/Zone03_Mid.png", new Color(0.7f, 0.45f, 0.35f, 0.55f), -20, new Vector2(0.25f, 0.1f), new Vector3(4f, 1f, 1f), new Vector3(12f, 0f, 0f)),
        new LayerConfig("BG_Near", "Assets/Backgrounds/Zone03/Zone03_Near.png", new Color(1f, 0.7f, 0.35f, 0.22f), -10, new Vector2(0.45f, 0.15f), new Vector3(4f, 1f, 1f), new Vector3(12f, -5.12f, 0f))
    };

    [MenuItem("Tools/Polish Zones/Apply Backgrounds To Scenes")]
    public static void Ensure()
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        Scene scene02 = EditorSceneManager.OpenScene(Scene02Path, OpenSceneMode.Single);
        Camera cam02 = Object.FindAnyObjectByType<Camera>();
        if (cam02 != null)
            InitialZoneParallaxSetup.Configure(cam02.transform);
        else
            Debug.LogWarning("[ZoneBackgroundScene] 02 camera not found");

        EditorSceneManager.MarkSceneDirty(scene02);
        EditorSceneManager.SaveScene(scene02);
        Debug.Log("[ZoneBackgroundScene] 02 done");

        Scene scene03 = EditorSceneManager.OpenScene(Scene03Path, OpenSceneMode.Single);
        Camera cam03 = Object.FindAnyObjectByType<Camera>();
        if (cam03 != null)
            ConfigureZone03(cam03.transform);
        else
            Debug.LogWarning("[ZoneBackgroundScene] 03 camera not found");

        EditorSceneManager.MarkSceneDirty(scene03);
        EditorSceneManager.SaveScene(scene03);
        Debug.Log("[ZoneBackgroundScene] 03 done");

        Debug.Log("[ZoneBackgroundScene] Ensure complete.");
    }

    public static void ConfigureZone03(Transform cam)
    {
        ConfigureZone03Internal(cam, "Zone03", Zone03Layers, true);
    }

    public static void ConfigureZone03_2(Transform cam)
    {
        ConfigureZone03Internal(cam, "Zone03_2", Zone03Layers, true);
    }

    private static void ConfigureZone03Internal(Transform cam, string zoneLabel, LayerConfig[] layers, bool useZone03Parallax)
    {
        if (cam == null)
        {
            Debug.LogWarning("[ZoneBackgroundScene] Camera transform not found");
            return;
        }

        GameObject[] roots = SceneManager.GetActiveScene().GetRootGameObjects();
        foreach (LayerConfig layer in layers)
        {
            GameObject go = roots.FirstOrDefault(root => root != null && root.name == layer.Name);
            if (go == null)
            {
                go = new GameObject(layer.Name);
                Undo.RegisterCreatedObjectUndo(go, "Create " + layer.Name);
            }

            var sr = go.GetComponent<SpriteRenderer>();
            go.transform.position = layer.Position;
            go.transform.localScale = Vector3.one;

            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(layer.SpritePath);
            if (sprite == null)
                Debug.LogWarning("[ZoneBackgroundScene] " + layer.SpritePath + " sprite not found");

            if (sr == null)
                sr = Undo.AddComponent<SpriteRenderer>(go);

            if (sr != null)
            {
                sr.sprite = sprite;
                sr.color = layer.Color;
                sr.sortingOrder = layer.SortingOrder;

                if (sprite != null)
                {
                    sr.drawMode = SpriteDrawMode.Tiled;
                    sr.size = layer.TiledSize != Vector2.zero
                        ? layer.TiledSize
                        : new Vector2(sprite.bounds.size.x * layer.Scale.x, sprite.bounds.size.y * layer.Scale.y);
                }
            }

            Debug.Log("[ZoneBackgroundScene] " + zoneLabel + "_" + layer.Name + " configured");
        }

        ParallaxControllerMigrationSetup.ApplyController(cam, useZone03Parallax);
    }

    public static void ConfigureZone04(Transform cam)
    {
        if (cam == null)
        {
            Debug.LogWarning("[ZoneBackgroundScene] Camera transform not found");
            return;
        }

        GameObject[] roots = SceneManager.GetActiveScene().GetRootGameObjects();
        foreach (LayerConfig layer in Zone04Layers)
        {
            GameObject go = roots.FirstOrDefault(root => root != null && root.name == layer.Name);
            if (go == null)
            {
                go = new GameObject(layer.Name);
                Undo.RegisterCreatedObjectUndo(go, "Create " + layer.Name);
            }

            var sr = go.GetComponent<SpriteRenderer>();
            go.transform.position = layer.Position;
            go.transform.localScale = Vector3.one;

            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(layer.SpritePath);
            if (sprite == null)
                Debug.LogWarning("[ZoneBackgroundScene] " + layer.SpritePath + " sprite not found");

            if (sr == null)
                sr = Undo.AddComponent<SpriteRenderer>(go);

            if (sr != null)
            {
                sr.sprite = sprite;
                sr.color = layer.Color;
                sr.sortingOrder = layer.SortingOrder;
                if (sprite != null)
                {
                    sr.drawMode = SpriteDrawMode.Tiled;
                    sr.size = layer.TiledSize != Vector2.zero
                        ? layer.TiledSize
                        : new Vector2(sprite.bounds.size.x * layer.Scale.x, sprite.bounds.size.y * layer.Scale.y);
                }
            }

            Debug.Log("[ZoneBackgroundScene] Zone04_" + layer.Name + " configured");
        }

        ParallaxControllerMigrationSetup.ApplyController(cam, true);
    }
}
