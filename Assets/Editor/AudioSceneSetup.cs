using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Asegura AudioManager y GameManager en escenas objetivo.
/// Menú: Tools > Polish Zones > Ensure Audio In Scenes
/// </summary>
public static class AudioSceneSetup
{
    private static readonly string[] ScenePaths =
    {
        "Assets/Scenes/00_Boot.unity",
        "Assets/Scenes/00a_StoryIntro.unity",
        "Assets/Scenes/01_MainMenu.unity",
        "Assets/Scenes/02_SubnivelesCorp.unity",
        "Assets/Scenes/03_SubnivelesCorp.unity",
        "Assets/Scenes/03_2_Secret_SubNivel2.unity",
        "Assets/Scenes/03_5_HabilidadArena.unity",
        "Assets/Scenes/04_BossArena.unity",
        "Assets/Scenes/05_NuevaZona.unity"
    };

    [MenuItem("Tools/Polish Zones/Ensure Audio In Scenes")]
    public static void Ensure()
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        foreach (string path in ScenePaths)
        {
            Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            string audioStatus = "kept";
            string gameManagerStatus = "kept";

            AudioManager audioManager = Object.FindAnyObjectByType<AudioManager>();
            if (audioManager == null)
            {
                GameObject go = new GameObject("AudioManager");
                Undo.RegisterCreatedObjectUndo(go, "Create AudioManager");
                Undo.AddComponent<AudioManager>(go);
                audioStatus = "added";
            }

            GameManager gameManager = Object.FindAnyObjectByType<GameManager>();
            if (gameManager == null)
            {
                GameObject go = new GameObject("GameManager");
                Undo.RegisterCreatedObjectUndo(go, "Create GameManager");
                Undo.AddComponent<GameManager>(go);
                gameManagerStatus = "added";
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[AudioScene] " + scene.name + " AudioManager=" + audioStatus + " GameManager=" + gameManagerStatus);
        }

        Debug.Log("[AudioScene] Ensure complete.");
    }
}
