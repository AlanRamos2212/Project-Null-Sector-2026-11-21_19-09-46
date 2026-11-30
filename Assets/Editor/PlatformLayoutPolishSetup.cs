using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

/// <summary>
/// Ajusta el layout de plataformas de las zonas 02 y 03 sin regenerar las escenas.
/// Menú: Tools > Polish Zones > Adjust Platform Layout
/// </summary>
public static class PlatformLayoutPolishSetup
{
    private const string Scene02Path = "Assets/Scenes/02_SubnivelesCorp.unity";
    private const string Scene03Path = "Assets/Scenes/03_SubnivelesCorp.unity";

    private struct PlatformConfig
    {
        public string Name;
        public Vector3 Position;
        public Vector3 Scale;

        public PlatformConfig(string name, Vector3 position, Vector3 scale)
        {
            Name = name;
            Position = position;
            Scale = scale;
        }
    }

    private struct TileRect
    {
        public int X;
        public int Y;
        public int Width;
        public int Height;

        public TileRect(int x, int y, int width, int height)
        {
            X = x;
            Y = y;
            Width = width;
            Height = height;
        }
    }

    private static readonly PlatformConfig[] Scene02Platforms =
    {
        new PlatformConfig("Platform_1", new Vector3(4f, -0.9f, 0f), new Vector3(6f, 0.7f, 1f)),
        new PlatformConfig("Platform_2", new Vector3(12f, 0.4f, 0f), new Vector3(6f, 0.7f, 1f)),
        new PlatformConfig("Platform_3", new Vector3(20f, -0.4f, 0f), new Vector3(6f, 0.7f, 1f)),
        new PlatformConfig("Platform_4", new Vector3(29f, 0.8f, 0f), new Vector3(6f, 0.7f, 1f)),
        new PlatformConfig("Platform_5", new Vector3(39f, -0.2f, 0f), new Vector3(6f, 0.7f, 1f)),
        new PlatformConfig("Platform_6", new Vector3(49f, 0.6f, 0f), new Vector3(6f, 0.7f, 1f)),
        new PlatformConfig("Platform_7", new Vector3(59f, -0.3f, 0f), new Vector3(6f, 0.7f, 1f))
    };

    private static readonly PlatformConfig[] Scene03Platforms =
    {
        new PlatformConfig("Platform_1", new Vector3(9f, -0.6f, 0f), new Vector3(7f, 0.7f, 1f)),
        new PlatformConfig("Platform_2", new Vector3(23f, 0.5f, 0f), new Vector3(7f, 0.7f, 1f)),
        new PlatformConfig("Platform_3", new Vector3(37f, -0.2f, 0f), new Vector3(7f, 0.7f, 1f)),
        new PlatformConfig("Platform_4", new Vector3(51f, 0.8f, 0f), new Vector3(7f, 0.7f, 1f)),
        new PlatformConfig("Platform_5", new Vector3(65f, -0.3f, 0f), new Vector3(7f, 0.7f, 1f)),
        new PlatformConfig("Platform_6", new Vector3(79f, 0.7f, 0f), new Vector3(7f, 0.7f, 1f)),
        new PlatformConfig("Platform_7", new Vector3(93f, -0.1f, 0f), new Vector3(7f, 0.7f, 1f)),
        new PlatformConfig("Platform_8", new Vector3(108f, 0.5f, 0f), new Vector3(7f, 0.7f, 1f))
    };

    private static readonly TileRect[] Scene03OldTileRects =
    {
        new TileRect(6, -2, 4, 1),
        new TileRect(14, 0, 4, 1),
        new TileRect(26, 1, 5, 1),
        new TileRect(38, -1, 4, 1),
        new TileRect(50, 0, 5, 1),
        new TileRect(64, 1, 4, 1),
        new TileRect(78, -1, 5, 1),
        new TileRect(93, 0, 5, 1),
        new TileRect(106, -1, 5, 1),
        new TileRect(2, -2, 4, 1),
        new TileRect(18, -1, 4, 1),
        new TileRect(9, 0, 4, 1)
    };

    private static readonly TileRect[] Scene03NewTileRects =
    {
        new TileRect(5, -1, 7, 1),
        new TileRect(19, 0, 7, 1),
        new TileRect(33, -1, 7, 1),
        new TileRect(47, 0, 7, 1),
        new TileRect(61, -1, 7, 1),
        new TileRect(75, 0, 7, 1),
        new TileRect(89, -1, 7, 1),
        new TileRect(104, 0, 7, 1)
    };

    [MenuItem("Tools/Polish Zones/Adjust Platform Layout")]
    public static void Ensure()
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        ProcessScene(Scene02Path, Scene02Platforms, false);
        ProcessScene(Scene03Path, Scene03Platforms, true);

        Debug.Log("[PlatformLayout] Ensure complete.");
    }

    private static void ProcessScene(string path, PlatformConfig[] layout, bool retile)
    {
        Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);

        var desired = new Dictionary<string, PlatformConfig>(layout.Length);
        foreach (PlatformConfig config in layout)
            desired[config.Name] = config;

        var existing = new Dictionary<string, GameObject>(layout.Length);
        int removed = 0;

        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (root == null || !root.name.StartsWith("Platform_", StringComparison.Ordinal))
                continue;

            if (!desired.ContainsKey(root.name) || existing.ContainsKey(root.name))
            {
                Undo.DestroyObjectImmediate(root);
                removed++;
                continue;
            }

            existing[root.name] = root;
        }

        int layer = LayerMask.NameToLayer("Ground");

        foreach (PlatformConfig config in layout)
        {
            GameObject go;
            if (!existing.TryGetValue(config.Name, out go) || go == null)
            {
                go = new GameObject(config.Name, typeof(BoxCollider2D));
                Undo.RegisterCreatedObjectUndo(go, "Create " + config.Name);
                existing[config.Name] = go;
            }

            go.transform.position = config.Position;
            go.transform.localScale = config.Scale;

            BoxCollider2D box = go.GetComponent<BoxCollider2D>();
            if (box == null)
                box = Undo.AddComponent<BoxCollider2D>(go);

            if (box != null)
                box.size = Vector2.one;

            if (layer >= 0)
                go.layer = layer;
        }

        SyncPlayerGroundLayer(scene, layer);

        if (retile)
            RetileScene03();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log($"[PlatformLayout] {scene.name} platforms={existing.Count} removed={removed}");
    }

    private static void SyncPlayerGroundLayer(Scene scene, int groundLayer)
    {
        if (groundLayer < 0)
            return;

        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (root == null || root.name != "Player")
                continue;

            PlayerController controller = root.GetComponent<PlayerController>();
            if (controller == null)
                continue;

            var so = new SerializedObject(controller);
            so.FindProperty("groundLayer").intValue = 1 << groundLayer;
            so.ApplyModifiedProperties();
            break;
        }

        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (root == null || root.name != "Ground" || root.layer == groundLayer)
                continue;

            Undo.RecordObject(root, "Sync Ground Layer");
            root.layer = groundLayer;
            EditorUtility.SetDirty(root);
            Debug.Log($"[PlatformLayout] {scene.name} Ground layer synced");
        }
    }

    private static void RetileScene03()
    {
        Tilemap tilemap = null;

        foreach (GameObject root in SceneManager.GetActiveScene().GetRootGameObjects())
        {
            if (root == null || root.name != "Grid")
                continue;

            Tilemap[] tilemaps = root.GetComponentsInChildren<Tilemap>(true);
            if (tilemaps != null && tilemaps.Length > 0)
            {
                tilemap = tilemaps[0];
                break;
            }
        }

        if (tilemap == null)
            tilemap = UnityEngine.Object.FindAnyObjectByType<Tilemap>();

        if (tilemap == null)
        {
            Debug.LogWarning("[PlatformLayout] 03 Tilemap not found; skipping tile changes.");
            return;
        }

        TileBase referenceTile = FindReferenceTile(tilemap);
        if (referenceTile == null)
        {
            Debug.LogWarning("[PlatformLayout] 03 reference tile not found; skipping tile changes.");
            return;
        }

        ClearTiles(tilemap, Scene03OldTileRects);
        PaintTiles(tilemap, Scene03NewTileRects, referenceTile);

        EditorUtility.SetDirty(tilemap);
    }

    private static TileBase FindReferenceTile(Tilemap tilemap)
    {
        var rects = new List<TileRect>(Scene03OldTileRects.Length + Scene03NewTileRects.Length);
        rects.AddRange(Scene03OldTileRects);
        rects.AddRange(Scene03NewTileRects);

        foreach (TileRect rect in rects)
        {
            for (int y = rect.Y; y < rect.Y + rect.Height; y++)
            {
                for (int x = rect.X; x < rect.X + rect.Width; x++)
                {
                    TileBase tile = tilemap.GetTile(new Vector3Int(x, y, 0));
                    if (tile != null)
                        return tile;
                }
            }
        }

        BoundsInt bounds = tilemap.cellBounds;
        for (int y = bounds.yMin; y < bounds.yMax; y++)
        {
            for (int x = bounds.xMin; x < bounds.xMax; x++)
            {
                TileBase tile = tilemap.GetTile(new Vector3Int(x, y, 0));
                if (tile != null)
                    return tile;
            }
        }

        return null;
    }

    private static void ClearTiles(Tilemap tilemap, TileRect[] rects)
    {
        foreach (TileRect rect in rects)
        {
            for (int y = rect.Y; y < rect.Y + rect.Height; y++)
            {
                for (int x = rect.X; x < rect.X + rect.Width; x++)
                    tilemap.SetTile(new Vector3Int(x, y, 0), null);
            }
        }
    }

    private static void PaintTiles(Tilemap tilemap, TileRect[] rects, TileBase tile)
    {
        foreach (TileRect rect in rects)
        {
            for (int y = rect.Y; y < rect.Y + rect.Height; y++)
            {
                for (int x = rect.X; x < rect.X + rect.Width; x++)
                    tilemap.SetTile(new Vector3Int(x, y, 0), tile);
            }
        }
    }

    [MenuItem("Tools/Polish Zones/Validate Ground Check")]
    public static void ValidateGroundCheck()
    {
        string[] scenePaths = { Scene02Path, Scene03Path };

        foreach (string path in scenePaths)
        {
            string sceneName = System.IO.Path.GetFileNameWithoutExtension(path);
            try
            {
                Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);

                GameObject player = null;
                foreach (GameObject root in scene.GetRootGameObjects())
                {
                    if (root != null && root.name == "Player")
                    {
                        player = root;
                        break;
                    }
                }

                if (player == null)
                {
                    Debug.LogError($"[GroundCheck] FAIL {sceneName}: Player root not found.");
                    continue;
                }

                PlayerController controller = player.GetComponent<PlayerController>();
                if (controller == null)
                {
                    Debug.LogError($"[GroundCheck] FAIL {sceneName}: PlayerController not found on Player.");
                    continue;
                }

                SerializedObject so = new SerializedObject(controller);
                SerializedProperty groundCheckPointProp = so.FindProperty("groundCheckPoint");
                SerializedProperty groundCheckRadiusProp = so.FindProperty("groundCheckRadius");
                SerializedProperty groundLayerProp = so.FindProperty("groundLayer");

                if (groundCheckPointProp == null || groundCheckRadiusProp == null || groundLayerProp == null)
                {
                    Debug.LogError($"[GroundCheck] FAIL {sceneName}: Missing SerializedProperty (groundCheckPoint/groundCheckRadius/groundLayer).");
                    continue;
                }

                Transform groundCheckPoint = groundCheckPointProp.objectReferenceValue as Transform;
                float radius = groundCheckRadiusProp.floatValue;
                int mask = groundLayerProp.intValue;

                if (groundCheckPoint == null)
                {
                    Debug.LogError($"[GroundCheck] FAIL {sceneName}: groundCheckPoint is null.");
                    continue;
                }

                Rigidbody2D rb = player.GetComponent<Rigidbody2D>();
                Collider2D[] rawHits = Physics2D.OverlapCircleAll(groundCheckPoint.position, radius, mask);
                int hits = 0;
                if (rawHits != null)
                {
                    foreach (Collider2D hit in rawHits)
                    {
                        if (hit == null)
                            continue;
                        if (hit.transform.root == player.transform.root)
                            continue;
                        if (rb != null && hit.attachedRigidbody == rb)
                            continue;
                        hits++;
                    }
                }

                bool grounded = hits > 0;
                Vector3 p = groundCheckPoint.position;
                Debug.Log($"[GroundCheck] {sceneName} grounded={grounded.ToString().ToLower()} hits={hits} point={p.x},{p.y} mask={mask}");
            }
            catch (Exception ex)
            {
                Debug.LogError($"[GroundCheck] FAIL {sceneName}: {ex.Message}");
            }
        }

        Debug.Log("[GroundCheck] Validate complete.");
    }
}
