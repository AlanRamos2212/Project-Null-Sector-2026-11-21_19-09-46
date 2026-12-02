using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Adds the 02 -> 03_2 secret route without destroying manual scene layout.
/// Menu: Tools/Setup Gameplay Scene 02/Add Secret Route
/// </summary>
public static class GameplayScene02SecretSetup
{
    private const string ScenePath = "Assets/Scenes/02_SubnivelesCorp.unity";
    private const string SecretSceneName = "03_2_Secret_SubNivel2";

    [MenuItem("Tools/Setup Gameplay Scene 02/Add Secret Route")]
    public static void Setup()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (!scene.IsValid() || !scene.path.EndsWith("02_SubnivelesCorp.unity"))
        {
            if (System.IO.File.Exists(ScenePath))
            {
                scene = EditorSceneManager.OpenScene(ScenePath);
            }
            else
            {
                Debug.LogError("[02 Secret Setup] Scene not found: " + ScenePath);
                return;
            }
        }

        var added = new List<string>();
        var kept = new List<string>();

        EnsureSecretDoor(scene, added, kept);
        EnsureSecretTransition(scene, added, kept);
        EnsureKeySecret(scene, added, kept);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        Debug.Log("[02 Secret Setup] Secret route setup complete. Added: " +
                  (added.Count > 0 ? string.Join(", ", added) : "none") +
                  " | Kept: " + (kept.Count > 0 ? string.Join(", ", kept) : "none"));
    }

    private static void EnsureSecretDoor(Scene scene, List<string> added, List<string> kept)
    {
        GameObject door = FindSceneObjectByName(scene, "SecretDoor_02");
        if (door == null)
        {
            door = new GameObject("SecretDoor_02");
            Undo.RegisterCreatedObjectUndo(door, "Create SecretDoor_02");
            door.transform.position = new Vector3(18f, 6f, 0f);
            added.Add("SecretDoor_02");
        }
        else
        {
            kept.Add("SecretDoor_02");
        }

        var interactionCollider = door.GetComponent<BoxCollider2D>();
        if (interactionCollider == null)
        {
            interactionCollider = Undo.AddComponent<BoxCollider2D>(door);
            added.Add("SecretDoor_02.BoxCollider2D(trigger)");
        }
        else
        {
            Undo.RecordObject(interactionCollider, "Configure SecretDoor_02 trigger");
            kept.Add("SecretDoor_02.BoxCollider2D(trigger)");
        }

        interactionCollider.isTrigger = true;
        interactionCollider.size = new Vector2(2f, 3f);
        interactionCollider.offset = Vector2.zero;

        GameObject blocker = FindChildByName(door.transform, "DoorBlocker");
        if (blocker == null)
        {
            blocker = new GameObject("DoorBlocker");
            Undo.RegisterCreatedObjectUndo(blocker, "Create DoorBlocker");
            blocker.transform.SetParent(door.transform, false);
            blocker.transform.localPosition = Vector3.zero;
            added.Add("SecretDoor_02/DoorBlocker");
        }
        else
        {
            kept.Add("SecretDoor_02/DoorBlocker");
        }

        var blockingCollider = blocker.GetComponent<BoxCollider2D>();
        if (blockingCollider == null)
        {
            blockingCollider = Undo.AddComponent<BoxCollider2D>(blocker);
            added.Add("DoorBlocker.BoxCollider2D(blocking)");
        }
        else
        {
            Undo.RecordObject(blockingCollider, "Configure DoorBlocker collider");
            kept.Add("DoorBlocker.BoxCollider2D(blocking)");
        }

        blockingCollider.isTrigger = false;
        blockingCollider.size = new Vector2(1f, 3f);
        blockingCollider.offset = Vector2.zero;

        GameObject visual = FindChildByName(door.transform, "DoorVisual");
        if (visual == null)
        {
            visual = new GameObject("DoorVisual");
            Undo.RegisterCreatedObjectUndo(visual, "Create DoorVisual");
            visual.transform.SetParent(door.transform, false);
            visual.transform.localPosition = Vector3.zero;
            visual.transform.localScale = new Vector3(1f, 3f, 1f);
            added.Add("SecretDoor_02/DoorVisual");
        }
        else
        {
            kept.Add("SecretDoor_02/DoorVisual");
        }

        var sr = visual.GetComponent<SpriteRenderer>();
        if (sr == null)
        {
            sr = Undo.AddComponent<SpriteRenderer>(visual);
            added.Add("DoorVisual.SpriteRenderer");
        }
        else
        {
            Undo.RecordObject(sr, "Configure DoorVisual");
            kept.Add("DoorVisual.SpriteRenderer");
        }

        sr.sprite = GetWhiteSprite();
        sr.color = new Color(0.35f, 0.7f, 1f, 0.85f);
        sr.sortingOrder = 5;

        var secretDoor = door.GetComponent<SecretDoor>();
        if (secretDoor == null)
        {
            secretDoor = Undo.AddComponent<SecretDoor>(door);
            added.Add("SecretDoor_02.SecretDoor");
        }
        else
        {
            kept.Add("SecretDoor_02.SecretDoor");
        }

        var so = new SerializedObject(secretDoor);
        so.FindProperty("doorVisual").objectReferenceValue = visual;
        so.FindProperty("blockingCollider").objectReferenceValue = blockingCollider;
        so.FindProperty("disableWholeObjectOnOpen").boolValue = false;
        so.FindProperty("lockedMessage").stringValue = "Puerta cerrada. Necesitas la llave secreta.";
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(secretDoor);
    }

    private static void EnsureSecretTransition(Scene scene, List<string> added, List<string> kept)
    {
        GameObject transition = FindSceneObjectByName(scene, "SecretTransition_03_2");
        if (transition == null)
        {
            transition = new GameObject("SecretTransition_03_2");
            Undo.RegisterCreatedObjectUndo(transition, "Create SecretTransition_03_2");
            transition.transform.position = new Vector3(21f, 6f, 0f);
            added.Add("SecretTransition_03_2");
        }
        else
        {
            kept.Add("SecretTransition_03_2");
        }

        var col = transition.GetComponent<BoxCollider2D>();
        if (col == null)
        {
            col = Undo.AddComponent<BoxCollider2D>(transition);
            added.Add("SecretTransition_03_2.BoxCollider2D(trigger)");
        }
        else
        {
            Undo.RecordObject(col, "Configure SecretTransition_03_2 trigger");
            kept.Add("SecretTransition_03_2.BoxCollider2D(trigger)");
        }

        col.isTrigger = true;
        col.size = new Vector2(1.5f, 2.5f);
        col.offset = Vector2.zero;

        var goal = transition.GetComponent<GoalZone>();
        if (goal == null)
        {
            goal = Undo.AddComponent<GoalZone>(transition);
            added.Add("SecretTransition_03_2.GoalZone");
        }
        else
        {
            kept.Add("SecretTransition_03_2.GoalZone");
        }

        var so = new SerializedObject(goal);
        so.FindProperty("sceneToLoad").stringValue = SecretSceneName;
        so.FindProperty("delay").floatValue = 0.75f;
        so.FindProperty("message").stringValue = "Entrando al subnivel secreto...";
        so.FindProperty("triggerVictory").boolValue = false;
        so.FindProperty("requiresSecretKey").boolValue = true;
        so.FindProperty("lockedMessage").stringValue = "Puerta cerrada. Necesitas la llave secreta.";
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(goal);
    }

    private static void EnsureKeySecret(Scene scene, List<string> added, List<string> kept)
    {
        GameObject key = FindSceneObjectByName(scene, "KeySecret");
        if (key == null)
        {
            key = new GameObject("KeySecret");
            Undo.RegisterCreatedObjectUndo(key, "Create KeySecret");
            key.transform.position = new Vector3(10f, 2f, 0f);
            added.Add("KeySecret");

            var sr = Undo.AddComponent<SpriteRenderer>(key);
            sr.sprite = LoadKeySecretSprite();
            sr.color = new Color(1f, 0.85f, 0.2f, 1f);
            sr.sortingOrder = 6;
            added.Add("KeySecret.SpriteRenderer");

            var box = Undo.AddComponent<BoxCollider2D>(key);
            box.isTrigger = true;
            box.size = new Vector2(0.8f, 0.8f);
            added.Add("KeySecret.BoxCollider2D(trigger)");

            var pickup = Undo.AddComponent<SecretKeyPickup>(key);
            var pickupSo = new SerializedObject(pickup);
            var destroyProp = pickupSo.FindProperty("destroyOnCollect");
            if (destroyProp != null) destroyProp.boolValue = true;
            pickupSo.ApplyModifiedPropertiesWithoutUndo();
            added.Add("KeySecret.SecretKeyPickup");

            var floatBob = Undo.AddComponent<FloatBob>(key);
            if (floatBob != null)
            {
                added.Add("KeySecret.FloatBob");
            }

            return;
        }

        kept.Add("KeySecret");

        var existingPickup = key.GetComponent<SecretKeyPickup>();
        if (existingPickup == null)
        {
            Undo.AddComponent<SecretKeyPickup>(key);
            added.Add("KeySecret.SecretKeyPickup");
        }
        else
        {
            kept.Add("KeySecret.SecretKeyPickup");
        }

        // Ensure collider exists/is trigger-friendly for pickup, but don't remove other components.
        var col = key.GetComponent<Collider2D>();
        if (col == null)
        {
            var box = Undo.AddComponent<BoxCollider2D>(key);
            box.isTrigger = true;
            added.Add("KeySecret.BoxCollider2D(trigger)");
        }
        else if (!col.isTrigger)
        {
            Undo.RecordObject(col, "Set KeySecret collider trigger");
            col.isTrigger = true;
            added.Add("KeySecret.Collider2D.isTrigger=true");
        }
        else
        {
            kept.Add("KeySecret.Collider2D(trigger)");
        }
    }

    private static GameObject FindSceneObjectByName(Scene scene, string name)
    {
        var objects = Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < objects.Length; i++)
        {
            var go = objects[i];
            if (go != null && go.scene == scene && go.name == name)
            {
                return go;
            }
        }

        return null;
    }

    private static GameObject FindChildByName(Transform parent, string name)
    {
        var child = parent.Find(name);
        return child != null ? child.gameObject : null;
    }

    private static Sprite LoadKeySecretSprite()
    {
        string[] candidates =
        {
            "Assets/2D_sci-fi_weapon/Sprites/green/med_green.png",
            "Assets/SpaceRunner/Effects/Other sprites/Diamond.png"
        };

        for (int i = 0; i < candidates.Length; i++)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(candidates[i]);
            if (sprite != null) return sprite;

            var sprites = AssetDatabase.LoadAllAssetRepresentationsAtPath(candidates[i]);
            for (int j = 0; j < sprites.Length; j++)
            {
                if (sprites[j] is Sprite s) return s;
            }
        }

        return GetWhiteSprite();
    }

    private static Sprite _whiteSprite;
    private static Sprite GetWhiteSprite()
    {
        if (_whiteSprite != null) return _whiteSprite;

        var tex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        tex.SetPixel(0, 0, Color.white);
        tex.Apply();
        tex.name = "GameplayScene02SecretSetup_White";

        _whiteSprite = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
        _whiteSprite.name = "GameplayScene02SecretSetup_WhiteSprite";
        return _whiteSprite;
    }
}
