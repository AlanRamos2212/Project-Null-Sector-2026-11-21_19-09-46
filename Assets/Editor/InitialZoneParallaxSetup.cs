using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Configura el fondo texturizado con parallax en 02_SubnivelesCorp.
/// Menú: Tools > Polish Initial Zone > Ensure Parallax Background
/// </summary>
public static class InitialZoneParallaxSetup
{
    private const string ScenePath = "Assets/Scenes/02_SubnivelesCorp.unity";
    private const string SpriteFarPath = "Assets/Backgrounds/Zone03/Zone03_Far.png";
    private const string SpriteMidPath = "Assets/Backgrounds/Zone03/Zone03_Mid.png";
    private const string SpriteNearPath = "Assets/Backgrounds/Zone03/Zone03_Near.png";

    private struct LayerConfig
    {
        public string Name;
        public Color Color;
        public int SortingOrder;
        public Vector3 Position;
        public string SpritePath;

        public LayerConfig(string name, Color color, int sortingOrder, Vector3 position, string spritePath)
        {
            Name = name;
            Color = color;
            SortingOrder = sortingOrder;
            Position = position;
            SpritePath = spritePath;
        }
    }

    private static readonly LayerConfig[] Layers =
    {
        new LayerConfig("BG_Far", new Color(1f, 1f, 1f, 0.9f), -30, new Vector3(10f, 7.14f, 0f), SpriteFarPath),
        new LayerConfig("BG_Mid", new Color(0.9f, 0.95f, 1f, 0.65f), -20, new Vector3(10f, 1f, 0f), SpriteMidPath),
        new LayerConfig("BG_Near", new Color(0.85f, 0.9f, 1f, 0.35f), -10, new Vector3(10f, -5.14f, 0f), SpriteNearPath)
    };

    [MenuItem("Tools/Polish Initial Zone/Ensure Parallax Background")]
    public static void Ensure()
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        Camera cam = Object.FindAnyObjectByType<Camera>();
        if (cam != null)
            Configure(cam.transform);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[InitialZoneParallax] Ensure complete.");
    }

    public static void Configure(Transform cam)
    {
        if (cam == null)
        {
            Debug.LogWarning("[InitialZoneParallax] Camera transform not found");
            return;
        }

        GameObject[] roots = SceneManager.GetActiveScene().GetRootGameObjects();
        foreach (LayerConfig layer in Layers)
        {
            GameObject go = roots.FirstOrDefault(root => root != null && root.name == layer.Name);
            if (go == null)
            {
                go = new GameObject(layer.Name);
                Undo.RegisterCreatedObjectUndo(go, "Create " + layer.Name);
            }

            go.transform.position = layer.Position;
            go.transform.localScale = Vector3.one;

            var sr = go.GetComponent<SpriteRenderer>();
            if (sr == null)
                sr = Undo.AddComponent<SpriteRenderer>(go);

            if (sr != null)
            {
                Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(layer.SpritePath);
                if (sprite == null)
                {
                    Debug.LogWarning("[InitialZoneParallax] " + layer.SpritePath + " sprite not found");
                }
                else
                {
                    sr.drawMode = SpriteDrawMode.Tiled;
                    sr.sprite = sprite;
                    sr.size = new Vector2(sprite.bounds.size.x * 4f, sprite.bounds.size.y * 1.2f);
                }

                sr.color = layer.Color;
                sr.sortingOrder = layer.SortingOrder;
            }

            Debug.Log("[InitialZoneParallax] " + layer.Name + " configured");
        }

        ParallaxControllerMigrationSetup.ApplyController(cam, false);
    }
}
