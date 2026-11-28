using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Configura la escena 00_Boot con el Bootstrapper.
/// Menú: Tools > Setup Boot Scene
/// </summary>
public static class BootSceneSetup
{
    [MenuItem("Tools/Setup Boot Scene")]
    public static void Setup()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (!scene.path.EndsWith("00_Boot.unity"))
        {
            bool open = EditorUtility.DisplayDialog(
                "Setup Boot Scene",
                "La escena activa no es 00_Boot.unity. ¿Abrirla ahora?",
                "Abrir", "Cancelar");
            if (!open) return;
            scene = EditorSceneManager.OpenScene("Assets/Scenes/00_Boot.unity");
        }

        var existing = GameObject.Find("Bootstrapper");
        if (existing != null)
        {
            bool replace = EditorUtility.DisplayDialog(
                "Setup Boot Scene",
                "Ya existe un Bootstrapper en la escena. ¿Recrearlo?",
                "Recrear", "Cancelar");
            if (!replace) return;
            Undo.DestroyObjectImmediate(existing);
        }

        var go = new GameObject("Bootstrapper");
        Undo.RegisterCreatedObjectUndo(go, "Create Bootstrapper");
        go.AddComponent<Bootstrapper>();

        // Cámara simple para evitar "No cameras rendering" durante el boot
        if (Object.FindAnyObjectByType<Camera>() == null)
        {
            var camGO = new GameObject("Main Camera", typeof(Camera));
            camGO.tag = "MainCamera";
            var cam = camGO.GetComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            Undo.RegisterCreatedObjectUndo(camGO, "Create Boot Camera");
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Selection.activeGameObject = go;
        Debug.Log("[Setup] 00_Boot configurada. Flujo: 00_Boot -> 00a_StoryIntro -> 01_MainMenu.");
    }
}
