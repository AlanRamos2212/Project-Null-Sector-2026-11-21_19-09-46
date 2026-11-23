using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Configura la escena 01_MainMenu con el Canvas y el wiring de MenuUI.
/// Ejecutar desde el menú: Tools > Setup Main Menu Scene
/// </summary>
public static class MainMenuSceneSetup
{
    [MenuItem("Tools/Setup Main Menu Scene")]
    public static void Setup()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (!scene.path.EndsWith("01_MainMenu.unity"))
        {
            bool open = EditorUtility.DisplayDialog(
                "Setup Main Menu Scene",
                "La escena activa no es 01_MainMenu.unity. ¿Abrirla ahora?",
                "Abrir", "Cancelar");
            if (!open) return;
            scene = EditorSceneManager.OpenScene("Assets/Scenes/01_MainMenu.unity");
        }

        // EventSystem (necesario para UI). El proyecto usa el Input System package,
        // así que debe usarse InputSystemUIInputModule en lugar de StandaloneInputModule.
        EventSystem existingES = Object.FindAnyObjectByType<EventSystem>();
        if (existingES == null)
        {
            var es = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            Undo.RegisterCreatedObjectUndo(es, "Create EventSystem");
        }
        else
        {
            var standalone = existingES.GetComponent<StandaloneInputModule>();
            if (standalone != null)
            {
                Undo.DestroyObjectImmediate(standalone);
                Undo.AddComponent<InputSystemUIInputModule>(existingES.gameObject);
                Debug.Log("[Setup] StandaloneInputModule reemplazado por InputSystemUIInputModule.");
            }
        }

        // Cámara (evita el aviso "Display 1 No cameras rendering" en la vista Game)
        if (Object.FindAnyObjectByType<Camera>() == null)
        {
            var camGO = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            camGO.tag = "MainCamera";
            var cam = camGO.GetComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.transform.position = new Vector3(0, 0, -10);
            Undo.RegisterCreatedObjectUndo(camGO, "Create Main Camera");
        }

        // Evitar duplicados si ya existe
        if (GameObject.Find("MainMenuCanvas") != null)
        {
            bool replace = EditorUtility.DisplayDialog(
                "Setup Main Menu Scene",
                "Ya existe MainMenuCanvas en la escena. ¿Eliminarlo y recrearlo?\n\n(EventSystem/Cámara ya fueron verificados.)",
                "Recrear", "Solo conservar");
            if (!replace)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                Debug.Log("[Setup] Se conservaron los objetos existentes. EventSystem/Cámara verificados.");
                return;
            }
            Undo.DestroyObjectImmediate(GameObject.Find("MainMenuCanvas"));
        }

        Font font = GetBuiltinFont();

        // Paleta (sci-fi oscuro)
        Color bgColor = new Color(0.04f, 0.06f, 0.08f, 1f);
        Color panelColor = new Color(0.08f, 0.10f, 0.14f, 0.95f);
        Color accent = new Color(0.20f, 0.85f, 0.75f, 1f);
        Color textColor = new Color(0.92f, 0.95f, 1f, 1f);
        Color subText = new Color(0.65f, 0.72f, 0.78f, 1f);

        // Canvas
        var canvasGO = new GameObject("MainMenuCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Undo.RegisterCreatedObjectUndo(canvasGO, "Create MainMenuCanvas");
        var canvas = canvasGO.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGO.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        // Fondo full screen
        var bg = CreateUIObject("Background", canvasGO.transform);
        var bgImg = bg.AddComponent<Image>();
        bgImg.color = bgColor;
        StretchFull(bg.GetComponent<RectTransform>());

        // MainMenuPanel
        var panelGO = CreateUIObject("MainMenuPanel", canvasGO.transform);
        var panelImage = panelGO.AddComponent<Image>();
        panelImage.color = panelColor;
        SetRect(panelGO.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 0), new Vector2(900, 620));

        // Acento superior
        var accentBar = CreateUIObject("AccentBar", panelGO.transform);
        var accentImg = accentBar.AddComponent<Image>();
        accentImg.color = accent;
        SetRect(accentBar.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -2), new Vector2(900, 4));

        // Título
        var titleGO = CreateUIObject("TxtTitle", panelGO.transform);
        var titleText = titleGO.AddComponent<Text>();
        titleText.text = "PROJECT: NULL-SECTOR";
        titleText.font = font;
        titleText.fontSize = 56;
        titleText.fontStyle = FontStyle.Bold;
        titleText.alignment = TextAnchor.MiddleCenter;
        titleText.color = accent;
        SetRect(titleGO.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -90), new Vector2(800, 90));

        var subtitleGO = CreateUIObject("TxtSubtitle", panelGO.transform);
        var subtitle = subtitleGO.AddComponent<Text>();
        subtitle.text = "REBOOT SEQUENCE // MAIN TERMINAL";
        subtitle.font = font;
        subtitle.fontSize = 22;
        subtitle.alignment = TextAnchor.MiddleCenter;
        subtitle.color = subText;
        SetRect(subtitleGO.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -145), new Vector2(700, 40));

        // Botones menú principal
        float startY = 60f;
        float step = -85f;
        Button btnNewGame = CreateButton("BtnNewGame", "NUEVA PARTIDA", panelGO.transform, font, new Vector2(0, startY + step * 0), accent, textColor);
        Button btnLoadGame = CreateButton("BtnLoadGame", "CARGAR", panelGO.transform, font, new Vector2(0, startY + step * 1), accent, textColor);
        Button btnSettings = CreateButton("BtnSettings", "CONFIGURACIÓN", panelGO.transform, font, new Vector2(0, startY + step * 2), accent, textColor);
        Button btnQuit = CreateButton("BtnQuit", "SALIR", panelGO.transform, font, new Vector2(0, startY + step * 3), accent, textColor);

        // LoadPanel
        var loadPanel = CreatePanel("LoadPanel", canvasGO.transform, panelColor, accent);
        CreatePanelTitle("CARGAR PARTIDA", loadPanel.transform, font, accent);
        CreatePanelBodyText("No hay partidas guardadas.\n\nInicia una nueva partida para crear un punto de guardado.", loadPanel.transform, font, subText);
        Button btnBackFromLoad = CreateButton("BtnBack", "VOLVER", loadPanel.transform, font, new Vector2(0, -220), accent, textColor);
        loadPanel.SetActive(false);

        // SettingsPanel
        var settingsPanel = CreatePanel("SettingsPanel", canvasGO.transform, panelColor, accent);
        CreatePanelTitle("CONFIGURACIÓN", settingsPanel.transform, font, accent);
        CreatePanelBodyText("Audio: [placeholder]\nVídeo: [placeholder]\nControles: [placeholder]\n\n(Panel preparado para opciones futuras.)", settingsPanel.transform, font, subText);
        Button btnBackFromSettings = CreateButton("BtnBack", "VOLVER", settingsPanel.transform, font, new Vector2(0, -220), accent, textColor);
        settingsPanel.SetActive(false);

        // MenuUI component + wiring
        var menuUI = canvasGO.AddComponent<MenuUI>();
        var so = new SerializedObject(menuUI);
        so.FindProperty("mainMenuPanel").objectReferenceValue = panelGO;
        so.FindProperty("loadPanel").objectReferenceValue = loadPanel;
        so.FindProperty("settingsPanel").objectReferenceValue = settingsPanel;
        so.FindProperty("btnNewGame").objectReferenceValue = btnNewGame;
        so.FindProperty("btnLoadGame").objectReferenceValue = btnLoadGame;
        so.FindProperty("btnSettings").objectReferenceValue = btnSettings;
        so.FindProperty("btnQuit").objectReferenceValue = btnQuit;
        so.FindProperty("btnBackFromLoad").objectReferenceValue = btnBackFromLoad;
        so.FindProperty("btnBackFromSettings").objectReferenceValue = btnBackFromSettings;
        so.FindProperty("txtTitle").objectReferenceValue = titleText;
        so.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        Selection.activeGameObject = canvasGO;
        Debug.Log("[Setup] 01_MainMenu configurada correctamente (estilo, paneles y flujo).");
    }

    private static GameObject CreateUIObject(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go;
    }

    private static Button CreateButton(string name, string label, Transform parent, Font font, Vector2 anchoredPos, Color accent, Color textColor)
    {
        var go = CreateUIObject(name, parent);
        var img = go.AddComponent<Image>();
        img.color = new Color(0.12f, 0.16f, 0.20f, 1f);
        var btn = go.AddComponent<Button>();
        var colors = btn.colors;
        colors.normalColor = new Color(0.12f, 0.16f, 0.20f, 1f);
        colors.highlightedColor = new Color(0.18f, 0.26f, 0.32f, 1f);
        colors.pressedColor = new Color(0.10f, 0.40f, 0.36f, 1f);
        colors.selectedColor = colors.highlightedColor;
        colors.disabledColor = new Color(0.2f, 0.2f, 0.2f, 0.5f);
        colors.colorMultiplier = 1f;
        colors.fadeDuration = 0.08f;
        btn.colors = colors;
        SetRect(go.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), anchoredPos, new Vector2(360, 64));

        // Borde/acento izquierdo
        var border = CreateUIObject("Accent", go.transform);
        var borderImg = border.AddComponent<Image>();
        borderImg.color = accent;
        var borderRt = border.GetComponent<RectTransform>();
        borderRt.anchorMin = new Vector2(0, 0);
        borderRt.anchorMax = new Vector2(0, 1);
        borderRt.pivot = new Vector2(0, 0.5f);
        borderRt.anchoredPosition = Vector2.zero;
        borderRt.sizeDelta = new Vector2(4, 0);

        var textGO = CreateUIObject("Text", go.transform);
        var txt = textGO.AddComponent<Text>();
        txt.text = label;
        txt.font = font;
        txt.fontSize = 28;
        txt.fontStyle = FontStyle.Bold;
        txt.alignment = TextAnchor.MiddleCenter;
        txt.color = textColor;
        StretchFull(textGO.GetComponent<RectTransform>());
        return btn;
    }

    private static GameObject CreatePanel(string name, Transform parent, Color panelColor, Color accent)
    {
        var panel = CreateUIObject(name, parent);
        var img = panel.AddComponent<Image>();
        img.color = panelColor;
        SetRect(panel.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(900, 620));

        var bar = CreateUIObject("AccentBar", panel.transform);
        var barImg = bar.AddComponent<Image>();
        barImg.color = accent;
        SetRect(bar.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -2), new Vector2(900, 4));
        return panel;
    }

    private static void CreatePanelTitle(string text, Transform parent, Font font, Color accent)
    {
        var go = CreateUIObject("Title", parent);
        var t = go.AddComponent<Text>();
        t.text = text;
        t.font = font;
        t.fontSize = 44;
        t.fontStyle = FontStyle.Bold;
        t.alignment = TextAnchor.MiddleCenter;
        t.color = accent;
        SetRect(go.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -90), new Vector2(800, 80));
    }

    private static void CreatePanelBodyText(string text, Transform parent, Font font, Color color)
    {
        var go = CreateUIObject("Body", parent);
        var t = go.AddComponent<Text>();
        t.text = text;
        t.font = font;
        t.fontSize = 28;
        t.alignment = TextAnchor.MiddleCenter;
        t.color = color;
        SetRect(go.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 20), new Vector2(760, 260));
    }

    private static void SetRect(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 sizeDelta)
    {
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = sizeDelta;
    }

    private static void StretchFull(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    private static Font GetBuiltinFont()
    {
        // Unity 6+ usa LegacyRuntime.ttf; versiones anteriores usan Arial.ttf
        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (font == null) font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        return font;
    }
}
