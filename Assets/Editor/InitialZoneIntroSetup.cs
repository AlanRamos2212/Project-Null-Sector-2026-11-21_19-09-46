using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Ajusta el UI de la intro narrativa en 00a_StoryIntro:
/// Fade no bloquea raycasts y BodyText muestra el primer slide.
/// Menú: Tools > Polish Initial Zone > Fix Story Intro UI
/// </summary>
public static class InitialZoneIntroSetup
{
    private const string ScenePath = "Assets/Scenes/00a_StoryIntro.unity";
    private const string SlideZeroText = "AÑO 2147 // SECTOR NULL\nLa corporación Heliox apagó la ciudad para ocultar sus experimentos.";

    [MenuItem("Tools/Polish Initial Zone/Fix Story Intro UI")]
    public static void Ensure()
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        GameObject canvasRoot = scene.GetRootGameObjects()
            .FirstOrDefault(root => root != null && root.name == "StoryIntroCanvas");
        if (canvasRoot == null)
        {
            Debug.LogWarning("[InitialZoneIntro] StoryIntroCanvas not found");
        }
        else
        {
            Image fade = canvasRoot.GetComponentsInChildren<Image>(true)
                .FirstOrDefault(img => img != null && img.name == "Fade");
            if (fade != null)
            {
                fade.raycastTarget = false;
                Debug.Log("[InitialZoneIntro] Fade raycastTarget disabled");
            }
            else
            {
                Debug.LogWarning("[InitialZoneIntro] Fade not found");
            }

            Text body = canvasRoot.GetComponentsInChildren<Text>(true)
                .FirstOrDefault(txt => txt != null && txt.name == "BodyText");
            if (body != null)
            {
                if (string.IsNullOrEmpty(body.text) || !body.text.Contains("AÑO 2147"))
                {
                    body.text = SlideZeroText;
                    Debug.Log("[InitialZoneIntro] BodyText initialized");
                }
            }
            else
            {
                Debug.LogWarning("[InitialZoneIntro] BodyText not found");
            }
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[InitialZoneIntro] Ensure complete.");
    }
}
