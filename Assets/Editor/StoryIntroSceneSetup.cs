using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Crea/configura la escena de intro narrativa.
/// Menú: Tools/Setup Story Intro Scene
/// </summary>
public static class StoryIntroSceneSetup
{
    private const string ScenePath = "Assets/Scenes/00a_StoryIntro.unity";

    [MenuItem("Tools/Setup Story Intro Scene")]
    public static void Setup()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (!scene.path.EndsWith("00a_StoryIntro.unity"))
        {
            if (System.IO.File.Exists(ScenePath))
            {
                scene = EditorSceneManager.OpenScene(ScenePath);
            }
            else
            {
                bool create = Application.isBatchMode || EditorUtility.DisplayDialog(
                    "Setup Story Intro Scene",
                    "No existe 00a_StoryIntro.unity. ¿Crear la escena ahora?",
                    "Crear", "Cancelar");
                if (!create) return;
                scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }
        }

        var existing = GameObject.Find("StoryIntroCanvas");
        if (existing != null)
        {
            bool replace = Application.isBatchMode || EditorUtility.DisplayDialog(
                "Setup Story Intro Scene",
                "Ya existe StoryIntroCanvas. ¿Recrearlo?",
                "Recrear", "Cancelar");
            if (!replace) return;
            Undo.DestroyObjectImmediate(existing);
        }

        var camera = Object.FindAnyObjectByType<Camera>();
        if (camera == null)
        {
            var camGO = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            camGO.tag = "MainCamera";
            var cam = camGO.GetComponent<Camera>();
            if (cam != null)
            {
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = Color.black;
            }
            Undo.RegisterCreatedObjectUndo(camGO, "Create Camera");
        }
        else if (camera.gameObject != null && camera.gameObject.GetComponent<AudioListener>() == null)
        {
            Undo.AddComponent<AudioListener>(camera.gameObject);
        }

        if (Object.FindAnyObjectByType<EventSystem>() == null)
        {
            var es = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            Undo.RegisterCreatedObjectUndo(es, "Create EventSystem");
        }

        var canvasGO = new GameObject("StoryIntroCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Undo.RegisterCreatedObjectUndo(canvasGO, "Create StoryIntroCanvas");
        var canvas = canvasGO.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGO.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);

        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (font == null) font = Resources.GetBuiltinResource<Font>("Arial.ttf");

        var bg = CreateImage("Background", canvasGO.transform, new Color(0.03f, 0.04f, 0.07f, 1f));
        StretchFull(bg.rectTransform);

        var title = CreateText("TitleText", canvasGO.transform, font, 34, TextAnchor.UpperCenter, new Color(0.55f, 0.95f, 1f, 0.95f));
        title.text = "PROJECT NULL SECTOR";
        var titleRt = title.rectTransform;
        titleRt.anchorMin = new Vector2(0.5f, 1f); titleRt.anchorMax = new Vector2(0.5f, 1f);
        titleRt.pivot = new Vector2(0.5f, 1f); titleRt.anchoredPosition = new Vector2(0, -70); titleRt.sizeDelta = new Vector2(1200, 60);

        var body = CreateText("BodyText", canvasGO.transform, font, 44, TextAnchor.MiddleCenter, Color.white);
        body.text = "AÑO 2147 // SECTOR NULL\nLa corporación Heliox apagó la ciudad para ocultar sus experimentos.";
        var bodyRt = body.rectTransform;
        bodyRt.anchorMin = new Vector2(0.5f, 0.5f); bodyRt.anchorMax = new Vector2(0.5f, 0.5f);
        bodyRt.pivot = new Vector2(0.5f, 0.5f); bodyRt.anchoredPosition = new Vector2(0, 0); bodyRt.sizeDelta = new Vector2(1400, 320);

        var hint = CreateText("SkipHint", canvasGO.transform, font, 24, TextAnchor.LowerCenter, new Color(1f, 1f, 1f, 0.6f));
        hint.text = "ESPACIO / ESC / ENTER / CLICK - SALTAR";
        var hintRt = hint.rectTransform;
        hintRt.anchorMin = new Vector2(0.5f, 0f); hintRt.anchorMax = new Vector2(0.5f, 0f);
        hintRt.pivot = new Vector2(0.5f, 0f); hintRt.anchoredPosition = new Vector2(0, 40); hintRt.sizeDelta = new Vector2(1200, 40);

        var skipBtnGO = new GameObject("SkipButton", typeof(RectTransform), typeof(Image), typeof(Button));
        skipBtnGO.transform.SetParent(canvasGO.transform, false);
        var skipImg = skipBtnGO.GetComponent<Image>();
        skipImg.color = new Color(0.15f, 0.2f, 0.28f, 0.85f);
        var skipBtn = skipBtnGO.GetComponent<Button>();
        var skipRt = skipBtnGO.GetComponent<RectTransform>();
        skipRt.anchorMin = new Vector2(1f, 0f); skipRt.anchorMax = new Vector2(1f, 0f);
        skipRt.pivot = new Vector2(1f, 0f); skipRt.anchoredPosition = new Vector2(-40, 36); skipRt.sizeDelta = new Vector2(180, 52);
        var skipText = CreateText("Text", skipBtnGO.transform, font, 28, TextAnchor.MiddleCenter, Color.white);
        skipText.text = "SALTAR";
        StretchFull(skipText.rectTransform);

        var fade = CreateImage("Fade", canvasGO.transform, Color.black);
        fade.raycastTarget = false;
        StretchFull(fade.rectTransform);

        var controller = canvasGO.AddComponent<StoryIntroController>();
        var so = new SerializedObject(controller);
        so.FindProperty("fadeImage").objectReferenceValue = fade;
        so.FindProperty("backgroundImage").objectReferenceValue = bg;
        so.FindProperty("titleText").objectReferenceValue = title;
        so.FindProperty("bodyText").objectReferenceValue = body;
        so.FindProperty("skipHintText").objectReferenceValue = hint;
        so.FindProperty("skipButton").objectReferenceValue = skipBtn;
        so.FindProperty("nextSceneName").stringValue = "01_MainMenu";
        so.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(scene);
        if (string.IsNullOrEmpty(scene.path))
            EditorSceneManager.SaveScene(scene, ScenePath);
        else
            EditorSceneManager.SaveScene(scene);
        Selection.activeGameObject = canvasGO;
        Debug.Log("[Setup] 00a_StoryIntro configurada. Añádela a Build Settings entre 00_Boot y 01_MainMenu.");
    }

    private static Image CreateImage(string name, Transform parent, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>();
        img.color = color;
        return img;
    }

    private static Text CreateText(string name, Transform parent, Font font, int fontSize, TextAnchor anchor, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Text));
        go.transform.SetParent(parent, false);
        var txt = go.GetComponent<Text>();
        txt.font = font;
        txt.fontSize = fontSize;
        txt.alignment = anchor;
        txt.color = color;
        txt.horizontalOverflow = HorizontalWrapMode.Wrap;
        txt.verticalOverflow = VerticalWrapMode.Overflow;
        return txt;
    }

    private static void StretchFull(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }
}
