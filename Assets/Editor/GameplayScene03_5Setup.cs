using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Builds a minimal 3.5 skill-test arena with enemy waves.
/// Menu: Tools/Setup Gameplay Scene 03_5/Build Arena
/// </summary>
public static class GameplayScene03_5Setup
{
    private const string ScenePath = "Assets/Scenes/03_5_HabilidadArena.unity";
    private const string EnemyPrefab = "Assets/Prefabs/Enemy_Base.prefab";

    [MenuItem("Tools/Setup Gameplay Scene 03_5/Build Arena")]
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
        EnsureWaveManager(scene, enemyPrefab);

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

    private static void EnsureWaveManager(Scene scene, GameObject enemyPrefab)
    {
        if (FindByName(scene, "WaveManager_03_5") != null) return;

        var root = new GameObject("WaveManager_03_5");
        Undo.RegisterCreatedObjectUndo(root, "Create WaveManager 03_5");
        root.transform.position = new Vector3(0f, 0f, 0f);
        var trigger = root.AddComponent<BoxCollider2D>();
        trigger.isTrigger = true;
        trigger.size = new Vector2(6f, 6f);

        var wm = root.AddComponent<WaveManager>();
        var so = new SerializedObject(wm);
        so.FindProperty("startOnPlayerEnter").boolValue = true;
        so.FindProperty("nextWaveDelay").floatValue = 1.2f;

        SerializedProperty waves = so.FindProperty("waves");
        waves.arraySize = 3;
        CreateWave(scene, root.transform, enemyPrefab, waves.GetArrayElementAtIndex(0), "Oleada 1", new[] { new Vector3(6f, -1.5f, 0f), new Vector3(10f, -1.5f, 0f) });
        CreateWave(scene, root.transform, enemyPrefab, waves.GetArrayElementAtIndex(1), "Oleada 2", new[] { new Vector3(8f, -1.5f, 0f), new Vector3(12f, -1.5f, 0f), new Vector3(16f, -1.5f, 0f) });
        CreateWave(scene, root.transform, enemyPrefab, waves.GetArrayElementAtIndex(2), "Oleada 3", new[] { new Vector3(7f, -1.5f, 0f), new Vector3(11f, -1.5f, 0f), new Vector3(15f, -1.5f, 0f), new Vector3(19f, -1.5f, 0f) });
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void CreateWave(Scene scene, Transform parent, GameObject enemyPrefab, SerializedProperty waveProp, string label, Vector3[] positions)
    {
        waveProp.FindPropertyRelative("label").stringValue = label;
        SerializedProperty enemies = waveProp.FindPropertyRelative("enemies");
        enemies.arraySize = positions.Length;
        for (int i = 0; i < positions.Length; i++)
        {
            GameObject enemy = (GameObject)PrefabUtility.InstantiatePrefab(enemyPrefab, scene);
            enemy.name = label.Replace(" ", "") + "_Enemy_" + (i + 1);
            enemy.transform.position = positions[i];
            enemy.SetActive(false);
            Undo.RegisterCreatedObjectUndo(enemy, "Create 03_5 enemy");
            enemies.GetArrayElementAtIndex(i).objectReferenceValue = enemy;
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
