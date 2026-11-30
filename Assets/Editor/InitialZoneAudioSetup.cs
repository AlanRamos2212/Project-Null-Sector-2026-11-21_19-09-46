using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Asegura AudioListener en las cámaras de las escenas iniciales.
/// Menú: Tools > Polish Initial Zone > Ensure Audio Listeners
/// </summary>
public static class InitialZoneAudioSetup
{
    private static readonly string[] ScenePaths =
    {
        "Assets/Scenes/00_Boot.unity",
        "Assets/Scenes/00a_StoryIntro.unity"
    };

    [MenuItem("Tools/Polish Initial Zone/Ensure Audio Listeners")]
    public static void Ensure()
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        foreach (string path in ScenePaths)
        {
            Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            Camera cam = Object.FindAnyObjectByType<Camera>();
            if (cam == null)
            {
                var camGO = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
                Undo.RegisterCreatedObjectUndo(camGO, "Create Initial Zone Camera");
                camGO.tag = "MainCamera";

                var createdCam = camGO.GetComponent<Camera>();
                if (createdCam != null)
                {
                    createdCam.clearFlags = CameraClearFlags.SolidColor;
                    createdCam.backgroundColor = Color.black;
                }

                Debug.Log("[InitialZoneAudio] Created camera+listener in " + scene.path);
            }
            else
            {
                GameObject camGO = cam.gameObject;
                if (camGO != null)
                {
                    if (camGO.GetComponent<AudioListener>() == null && Object.FindAnyObjectByType<AudioListener>() == null)
                        Undo.AddComponent<AudioListener>(camGO);

                    if (string.IsNullOrEmpty(camGO.tag) || camGO.tag == "Untagged")
                        camGO.tag = "MainCamera";
                }

                if (camGO != null && camGO.GetComponent<AudioListener>() != null)
                    Debug.Log("[InitialZoneAudio] " + scene.path + ": AudioListener OK");
                else
                    Debug.Log("[InitialZoneAudio] " + scene.path + ": existing AudioListener kept");
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        Debug.Log("[InitialZoneAudio] Ensure complete.");
    }
}
