using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

/// <summary>
/// Asegura una única Global Light2D en 02_SubnivelesCorp.
/// Menú: Tools > Polish Initial Zone > Ensure Global Light2D
/// </summary>
public static class InitialZoneLightingSetup
{
    private const string ScenePath = "Assets/Scenes/02_SubnivelesCorp.unity";

    [MenuItem("Tools/Polish Initial Zone/Ensure Global Light2D")]
    public static void Ensure()
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        EnsureGlobalLight2D(scene);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[InitialZoneLight2D] Ensure complete.");
    }

    private static void EnsureGlobalLight2D(Scene scene)
    {
        var lights = Object.FindObjectsByType<Light2D>(FindObjectsInactive.Include);
        foreach (var light in lights)
        {
            if (light == null || light.gameObject == null || light.gameObject.scene != scene)
                continue;

            if (light.lightType != Light2D.LightType.Global)
                continue;

            light.enabled = true;
            light.intensity = 1f;
            light.color = Color.white;
            Debug.Log("[InitialZoneLight2D] Existing global light kept: " + light.gameObject.name);
            return;
        }

        var globalLightGO = new GameObject("Global Light 2D");
        Undo.RegisterCreatedObjectUndo(globalLightGO, "Create Global Light 2D");

        var light2D = globalLightGO.GetComponent<Light2D>();
        if (light2D == null)
            light2D = Undo.AddComponent<Light2D>(globalLightGO);

        if (light2D == null)
        {
            Debug.LogWarning("[InitialZoneLight2D] No se pudo añadir Light2D a Global Light 2D.");
            Undo.DestroyObjectImmediate(globalLightGO);
            return;
        }

        light2D.lightType = Light2D.LightType.Global;
        light2D.intensity = 1f;
        light2D.color = Color.white;
        Debug.Log("[InitialZoneLight2D] Created Global Light 2D");
    }
}
