using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Limpia duplicados de objetos conocidos en la escena activa.
/// Menú: Tools/Cleanup Scene Duplicates
/// </summary>
public static class SceneDuplicateCleanup
{
    [MenuItem("Tools/Cleanup Scene Duplicates")]
    public static void Cleanup()
    {
        var scene = SceneManager.GetActiveScene();
        string[] names =
        {
            "Player", "Ground", "Main Camera", "GameplayRoot", "Grid", "Tilemap",
            "Enemy_Dummy", "Enemy_Target", "Enemy_Guard", "Hazard_Pit", "Hazard_Pit_2", "GoalZone",
            "TutorialZone", "TutorialZone_Combat", "TutorialZone_Weapon", "WeaponPickup_1",
            "Checkpoint_1", "Checkpoint_2", "ZoneActivator_Combat", "ZoneActivator_Target", "ZoneActivator_Guard",
            "WP_A", "WP_B", "WP_Target_A", "WP_Target_B", "WP_Guard_A", "WP_Guard_B",
            "Platform_1", "Platform_2", "Platform_3", "Platform_4", "Platform_5", "Platform_6", "Platform_7",
            "Prop_Diamond_1", "Prop_Energy_1", "Prop_Diamond_2", "Prop_Shards_1", "Prop_Shards_2",
            "Prop_Diamond_3", "Prop_Energy_2", "Prop_Diamond_4", "Prop_Shards_3",
            "EventSystem", "HUDCanvas", "BG_Far", "BG_Mid", "BG_Near"
        };

        int removed = 0;
        foreach (var name in names)
        {
            var all = FindAllByName(name);
            for (int i = 1; i < all.Count; i++)
            {
                if (all[i] == null) continue;
                Undo.DestroyObjectImmediate(all[i]);
                removed++;
            }
        }

        if (removed > 0)
        {
            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log($"[Cleanup] Duplicados eliminados: {removed}. Guarda la escena.");
        }
        else
        {
            Debug.Log("[Cleanup] No se encontraron duplicados.");
        }
    }

    private static List<GameObject> FindAllByName(string name)
    {
        var list = new List<GameObject>();
        var all = Resources.FindObjectsOfTypeAll<GameObject>();
        foreach (var go in all)
        {
            if (go == null) continue;
            if (go.name != name) continue;
            if (!go.scene.IsValid()) continue; // skip prefabs/assets
            if (EditorUtility.IsPersistent(go)) continue;
            list.Add(go);
        }
        return list;
    }
}
