using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using UnityEngine.UI;

/// <summary>
/// Crea la escena 03_2_Secret_SubNivel2 - placeholder jugable con arma burst y salida a 03.
/// Menú: Tools/Setup Gameplay Scene 03.2
/// </summary>
public static class GameplayScene03_2Setup
{
    private const string ScenePath = "Assets/Scenes/03_2_Secret_SubNivel2.unity";

    [MenuItem("Tools/Setup Gameplay Scene 03.2")]
    public static void Setup()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (!scene.path.EndsWith("03_2_Secret_SubNivel2.unity"))
        {
            if (System.IO.File.Exists(ScenePath)) scene = EditorSceneManager.OpenScene(ScenePath);
            else scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }

        if (HasGeneratedContent(scene))
        {
            bool replace = Application.isBatchMode || EditorUtility.DisplayDialog(
                "Setup Gameplay Scene 03.2",
                "Se encontraron objetos reservados de esta plantilla (Player, Ground, HUDCanvas, etc.). Se reemplazarán; guarda trabajo manual antes de continuar.",
                "Reemplazar plantilla", "Cancelar");
            if (!replace) return;
            ClearGeneratedContent(scene);
        }

        int groundLayer = EnsureLayer("Ground");

        var gridGO = new GameObject("Grid", typeof(Grid));
        Undo.RegisterCreatedObjectUndo(gridGO, "Create Grid");
        gridGO.GetComponent<Grid>().cellSize = new Vector3(1, 1, 0);
        var tilemapGO = new GameObject("Tilemap", typeof(Tilemap), typeof(TilemapRenderer));
        tilemapGO.transform.SetParent(gridGO.transform, false);
        var tilemap = tilemapGO.GetComponent<Tilemap>();
        tilemapGO.GetComponent<TilemapRenderer>().sortingOrder = 0;
        var tileSprites = LoadSprites("Assets/SpaceRunner/Tiles/RunnerTileSet.png");
        TileBase groundTile = null;
        if (tileSprites.Length > 0) { var t = ScriptableObject.CreateInstance<Tile>(); t.sprite = PickSolidTile(tileSprites); groundTile = t; }
        void PaintRect(int x0, int y0, int w, int h) { if (groundTile == null) return; for (int x = x0; x < x0 + w; x++) for (int y = y0; y < y0 + h; y++) tilemap.SetTile(new Vector3Int(x, y, 0), groundTile); }

        var ground = new GameObject("Ground", typeof(BoxCollider2D));
        Undo.RegisterCreatedObjectUndo(ground, "Create Ground");
        ground.transform.position = new Vector3(0f, -3f, 0f);
        ground.transform.localScale = new Vector3(30f, 1f, 1f);
        ground.layer = groundLayer;
        ground.GetComponent<BoxCollider2D>().size = Vector2.one;
        PaintRect(-15, -4, 30, 1);

        var player = CreatePlayer(groundLayer);
        CreateSimpleHUD();
        CreateBurstWeaponPickup(new Vector3(4f, -1.8f, 0f));
        CreateGoalTo03(new Vector3(12f, -1.5f, 0f));

        if (Object.FindAnyObjectByType<EventSystem>() == null)
            Undo.RegisterCreatedObjectUndo(new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule)), "Create EventSystem");

        BindTutorialPrompts(scene);

        var camGO = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
        Undo.RegisterCreatedObjectUndo(camGO, "Create Camera");
        camGO.tag = "MainCamera";
        camGO.transform.position = new Vector3(0f, 1f, -10f);
        var cam = camGO.GetComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 7f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.04f, 0.05f, 0.07f, 1f);

        var follow = camGO.AddComponent<CameraFollow>();
        var fSo = new SerializedObject(follow);
        fSo.FindProperty("target").objectReferenceValue = player.transform;
        fSo.FindProperty("offset").vector3Value = new Vector3(0f, 1.5f, -10f);
        fSo.FindProperty("smoothTime").floatValue = 0.15f;
        fSo.FindProperty("useBounds").boolValue = true;
        fSo.FindProperty("minBounds").vector2Value = new Vector2(-10f, -2f);
        fSo.FindProperty("maxBounds").vector2Value = new Vector2(14f, 6f);
        fSo.ApplyModifiedPropertiesWithoutUndo();

        ZoneBackgroundSceneSetup.ConfigureZone03_2(camGO.transform);

        EnsureManagers(scene);
        EnsureInBuildSettings(ScenePath);

        EditorSceneManager.MarkSceneDirty(scene);
        if (string.IsNullOrEmpty(scene.path)) EditorSceneManager.SaveScene(scene, ScenePath);
        else EditorSceneManager.SaveScene(scene);
        Selection.activeGameObject = player;
        Debug.Log("[Setup] 03_2_Secret_SubNivel2 creada.");
    }

    private static void CreateBurstWeaponPickup(Vector3 position)
    {
        var go = new GameObject("WeaponPickup_Burst");
        Undo.RegisterCreatedObjectUndo(go, "Create Burst WeaponPickup");
        go.transform.position = position;

        var sr = go.AddComponent<SpriteRenderer>();
        var weaponSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/2D_sci-fi_weapon/Sprites/green/machine_gun_green.png");
        sr.sprite = weaponSprite != null ? weaponSprite : WhiteSprite();
        sr.color = weaponSprite != null ? Color.white : new Color(0.4f, 0.8f, 1f, 1f);
        sr.sortingOrder = 8;

        var col = go.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = new Vector2(1.2f, 0.8f);

        var pickup = go.AddComponent<WeaponPickup>();
        var so = new SerializedObject(pickup);
        so.FindProperty("weaponName").stringValue = "Burst Rifle";
        so.FindProperty("destroyOnCollect").boolValue = true;
        so.FindProperty("burstWeapon").boolValue = true;
        so.FindProperty("burstCount").intValue = 3;
        so.FindProperty("burstInterval").floatValue = 0.08f;
        if (weaponSprite != null) so.FindProperty("weaponSprite").objectReferenceValue = weaponSprite;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void CreateGoalTo03(Vector3 position)
    {
        var goal = new GameObject("GoalZone");
        Undo.RegisterCreatedObjectUndo(goal, "Create GoalZone");
        goal.transform.position = position;
        goal.transform.localScale = new Vector3(1.5f, 2.5f, 1f);

        var sr = goal.AddComponent<SpriteRenderer>();
        sr.sprite = WhiteSprite();
        sr.color = new Color(0.2f, 1f, 0.5f, 0.35f);
        sr.sortingOrder = 2;

        var col = goal.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = Vector2.one;

        var goalComp = goal.AddComponent<GoalZone>();
        var goalSo = new SerializedObject(goalComp);
        goalSo.FindProperty("sceneToLoad").stringValue = "03_SubnivelesCorp";
        goalSo.FindProperty("delay").floatValue = 1.0f;
        goalSo.FindProperty("message").stringValue = "Acceso secreto verificado. Regresando al Subnivel 03.";
        goalSo.FindProperty("triggerVictory").boolValue = false;
        goalSo.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void EnsureManagers(Scene scene)
    {
        if (FindSceneComponent<AudioManager>(scene) == null)
        {
            var go = new GameObject("AudioManager");
            Undo.RegisterCreatedObjectUndo(go, "Create AudioManager");
            go.AddComponent<AudioManager>();
        }

        if (FindSceneComponent<GameManager>(scene) == null)
        {
            var go = new GameObject("GameManager");
            Undo.RegisterCreatedObjectUndo(go, "Create GameManager");
            go.AddComponent<GameManager>();
        }

        var uiManager = FindSceneComponent<UIManager>(scene);
        var gameManager = FindSceneComponent<GameManager>(scene);
        if (uiManager != null && gameManager != null && gameManager.uiManager != uiManager)
        {
            Undo.RecordObject(gameManager, "Wire UIManager");
            var so = new SerializedObject(gameManager);
            var uiProp = so.FindProperty("uiManager");
            if (uiProp != null)
            {
                uiProp.objectReferenceValue = uiManager;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            else
            {
                gameManager.uiManager = uiManager;
            }
            EditorUtility.SetDirty(gameManager);
        }
    }

    private static T FindSceneComponent<T>(Scene scene) where T : Component
    {
        var components = Object.FindObjectsByType<T>(FindObjectsInactive.Include);
        T fallback = null;
        foreach (var component in components)
        {
            if (component == null) continue;
            if (fallback == null) fallback = component;
            if (component.gameObject.scene == scene) return component;
        }
        return fallback;
    }

    private static void EnsureInBuildSettings(string scenePath)
    {
        var scenes = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        foreach (var s in scenes)
        {
            if (s.path == scenePath)
            {
                s.enabled = true;
                EditorBuildSettings.scenes = scenes.ToArray();
                return;
            }
        }
        scenes.Add(new EditorBuildSettingsScene(scenePath, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }

    private static GameObject CreatePlayer(int groundLayer)
    {
        var player = new GameObject("Player");
        Undo.RegisterCreatedObjectUndo(player, "Create Player");
        player.transform.position = new Vector3(0f, 6f, 0f);
        player.tag = "Player";

        var sr = player.AddComponent<SpriteRenderer>();
        var idle = LoadSprite("Assets/SpaceRunner/Astronaut/Astronaut_Idle.png");
        if (idle != null) { sr.sprite = idle; sr.color = Color.white; }
        else { sr.sprite = WhiteSprite(); sr.color = new Color(0.2f, 0.85f, 0.75f, 1f); }
        sr.sortingOrder = 10;

        var rb = player.AddComponent<Rigidbody2D>();
        rb.gravityScale = 3f;
        rb.constraints = RigidbodyConstraints2D.FreezeRotation;

        var col = player.AddComponent<BoxCollider2D>();
        col.size = new Vector2(0.72f, 1.7f);
        col.offset = new Vector2(0f, -0.15f);

        var playerAnimator = player.AddComponent<Animator>();
        playerAnimator.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/Animations/Astronaut/Astronaut.controller");
        if (player.GetComponent<PlayerAnimatorBridge>() == null) player.AddComponent<PlayerAnimatorBridge>();
        player.AddComponent<HealthSystem>();

        var pc = player.AddComponent<PlayerController>();
        var groundCheck = new GameObject("GroundCheck");
        groundCheck.transform.SetParent(player.transform);
        groundCheck.transform.localPosition = new Vector3(0f, -0.98f, 0f);
        var meleeCheck = new GameObject("MeleeCheck");
        meleeCheck.transform.SetParent(player.transform);
        meleeCheck.transform.localPosition = new Vector3(0.8f, 0f, 0f);
        var weaponHolder = new GameObject("WeaponHolder");
        weaponHolder.transform.SetParent(player.transform);
        weaponHolder.transform.localPosition = new Vector3(0.35f, -0.15f, 0f);
        weaponHolder.transform.localScale = Vector3.one * 0.15f;
        var weaponSr = weaponHolder.AddComponent<SpriteRenderer>();
        var weaponSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/2D_sci-fi_weapon/Sprites/blue/gun_blue.png");
        weaponSr.sprite = weaponSprite;
        weaponSr.sortingOrder = 12;
        weaponSr.enabled = true;
        weaponHolder.SetActive(true);

        var inputAsset = AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/Settings/InputSystem_Actions.inputactions");
        var so = new SerializedObject(pc);
        so.FindProperty("moveSpeed").floatValue = 6f;
        so.FindProperty("jumpForce").floatValue = 12f;
        so.FindProperty("groundLayer").intValue = 1 << groundLayer;
        so.FindProperty("groundCheckPoint").objectReferenceValue = groundCheck.transform;
        so.FindProperty("groundCheckRadius").floatValue = 0.15f;
        so.FindProperty("meleeCheckTransform").objectReferenceValue = meleeCheck.transform;
        so.FindProperty("meleeCheckRadius").floatValue = 0.6f;
        so.FindProperty("hasWeapon").boolValue = true;
        so.FindProperty("equippedWeaponName").stringValue = "Pulse Blaster";
        so.FindProperty("weaponHolder").objectReferenceValue = weaponHolder.transform;
        so.FindProperty("weaponSpriteRenderer").objectReferenceValue = weaponSr;
        if (weaponSprite != null) so.FindProperty("defaultWeaponSprite").objectReferenceValue = weaponSprite;
        if (inputAsset != null) so.FindProperty("inputActions").objectReferenceValue = inputAsset;
        so.ApplyModifiedPropertiesWithoutUndo();
        return player;
    }

    private static void CreateSimpleHUD()
    {
        var canvasGO = new GameObject("HUDCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Undo.RegisterCreatedObjectUndo(canvasGO, "Create HUD");
        canvasGO.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGO.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (font == null) font = Resources.GetBuiltinResource<Font>("Arial.ttf");

        var bg = new GameObject("HealthBarBG", typeof(RectTransform), typeof(Image));
        bg.transform.SetParent(canvasGO.transform, false);
        bg.GetComponent<Image>().color = new Color(0.08f, 0.1f, 0.14f, 0.9f);
        var bgRt = bg.GetComponent<RectTransform>();
        bgRt.anchorMin = new Vector2(0, 1); bgRt.anchorMax = new Vector2(0, 1); bgRt.pivot = new Vector2(0, 1);
        bgRt.anchoredPosition = new Vector2(40, -40); bgRt.sizeDelta = new Vector2(420, 34);

        var fill = new GameObject("HealthBarFill", typeof(RectTransform), typeof(Image));
        fill.transform.SetParent(bg.transform, false);
        var fillImg = fill.GetComponent<Image>();
        fillImg.type = Image.Type.Filled;
        fillImg.fillMethod = Image.FillMethod.Horizontal;
        fillImg.fillAmount = 1f;
        fillImg.color = new Color(0.2f, 0.9f, 0.45f, 1f);
        var fillRt = fill.GetComponent<RectTransform>();
        fillRt.anchorMin = Vector2.zero; fillRt.anchorMax = Vector2.one;
        fillRt.offsetMin = new Vector2(3, 3); fillRt.offsetMax = new Vector2(-3, -3);

        var hp = CreateText(bg.transform, "HealthText", font, 22, TextAnchor.MiddleCenter, Color.white, "HP 100%");
        Stretch(hp.rectTransform);

        var score = CreateText(canvasGO.transform, "ScoreText", font, 30, TextAnchor.UpperRight, Color.white, "SCORE: 0");
        var scoreRt = score.rectTransform;
        scoreRt.anchorMin = new Vector2(1, 1); scoreRt.anchorMax = new Vector2(1, 1); scoreRt.pivot = new Vector2(1, 1);
        scoreRt.anchoredPosition = new Vector2(-40, -40); scoreRt.sizeDelta = new Vector2(300, 40);

        var reboots = CreateText(canvasGO.transform, "RebootsText", font, 24, TextAnchor.UpperLeft, new Color(1f, 0.85f, 0.35f), "REBOOTS: 3");
        var rRt = reboots.rectTransform;
        rRt.anchorMin = new Vector2(0, 1); rRt.anchorMax = new Vector2(0, 1); rRt.pivot = new Vector2(0, 1);
        rRt.anchoredPosition = new Vector2(40, -82); rRt.sizeDelta = new Vector2(300, 32);

        var weapon = CreateText(canvasGO.transform, "WeaponText", font, 22, TextAnchor.UpperLeft, new Color(0.6f, 0.85f, 1f), "ARMA: PULSE BLASTER");
        var wRt = weapon.rectTransform;
        wRt.anchorMin = new Vector2(0, 1); wRt.anchorMax = new Vector2(0, 1); wRt.pivot = new Vector2(0, 1);
        wRt.anchoredPosition = new Vector2(40, -118); wRt.sizeDelta = new Vector2(360, 32);

        var tut = CreateText(canvasGO.transform, "TutorialText", font, 28, TextAnchor.LowerCenter, Color.white, "");
        var tutRt = tut.rectTransform;
        tutRt.anchorMin = new Vector2(0.5f, 0); tutRt.anchorMax = new Vector2(0.5f, 0); tutRt.pivot = new Vector2(0.5f, 0);
        tutRt.anchoredPosition = new Vector2(0, 50); tutRt.sizeDelta = new Vector2(1400, 70);
        tut.gameObject.SetActive(false);

        var voicePanel = new GameObject("VoiceConsolePanel", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
        voicePanel.transform.SetParent(canvasGO.transform, false);
        voicePanel.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.35f);
        var voicePanelRt = voicePanel.GetComponent<RectTransform>();
        voicePanelRt.anchorMin = new Vector2(0f, 0f); voicePanelRt.anchorMax = new Vector2(0f, 0f);
        voicePanelRt.pivot = new Vector2(0f, 0f); voicePanelRt.anchoredPosition = new Vector2(40f, 40f); voicePanelRt.sizeDelta = new Vector2(760f, 110f);
        var voiceCg = voicePanel.GetComponent<CanvasGroup>();
        voiceCg.alpha = 0f;

        var voice = CreateText(voicePanel.transform, "VoiceConsoleText", font, 22, TextAnchor.LowerLeft, new Color(0.2f, 1f, 0.35f, 1f), "");
        voice.horizontalOverflow = HorizontalWrapMode.Wrap;
        voice.verticalOverflow = VerticalWrapMode.Overflow;
        var voiceRt = voice.rectTransform;
        voiceRt.anchorMin = Vector2.zero; voiceRt.anchorMax = Vector2.one;
        voiceRt.offsetMin = new Vector2(14f, 10f); voiceRt.offsetMax = new Vector2(-14f, -10f);

        var gameOverPanel = CreateEndPanel(canvasGO.transform, "GameOverPanel", "SISTEMA INACTIVO\nReinicios agotados", font, new Color(0.32f, 0.06f, 0.08f, 0.9f));
        var victoryPanel = CreateEndPanel(canvasGO.transform, "VictoryPanel", "SECTOR ASEGURADO\nAvance autorizado", font, new Color(0.03f, 0.22f, 0.2f, 0.9f));

        var ui = canvasGO.AddComponent<UIManager>();
        var uiSo = new SerializedObject(ui);
        uiSo.FindProperty("healthBarImage").objectReferenceValue = fillImg;
        uiSo.FindProperty("healthBarFill").objectReferenceValue = fillImg;
        uiSo.FindProperty("healthText").objectReferenceValue = hp;
        uiSo.FindProperty("scoreText").objectReferenceValue = score;
        uiSo.FindProperty("rebootsText").objectReferenceValue = reboots;
        uiSo.FindProperty("weaponText").objectReferenceValue = weapon;
        uiSo.FindProperty("tutorialText").objectReferenceValue = tut;
        uiSo.FindProperty("voiceText").objectReferenceValue = voice;
        uiSo.FindProperty("voiceCanvasGroup").objectReferenceValue = voiceCg;
        uiSo.FindProperty("gameOverPanel").objectReferenceValue = gameOverPanel;
        uiSo.FindProperty("victoryPanel").objectReferenceValue = victoryPanel;
        uiSo.ApplyModifiedPropertiesWithoutUndo();
    }

    private static GameObject CreateEndPanel(Transform canvas, string name, string message, Font font, Color backgroundColor)
    {
        var panel = new GameObject(name, typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(canvas, false);
        panel.GetComponent<Image>().color = backgroundColor;
        Stretch(panel.GetComponent<RectTransform>());

        var label = CreateText(panel.transform, name + "Text", font, 46, TextAnchor.MiddleCenter, Color.white, message);
        label.fontStyle = FontStyle.Bold;
        label.horizontalOverflow = HorizontalWrapMode.Wrap;
        label.verticalOverflow = VerticalWrapMode.Overflow;
        var labelRect = label.rectTransform;
        labelRect.anchorMin = new Vector2(0.1f, 0.25f);
        labelRect.anchorMax = new Vector2(0.9f, 0.75f);
        labelRect.offsetMin = Vector2.zero;
        labelRect.offsetMax = Vector2.zero;
        panel.SetActive(false);
        return panel;
    }

    private static void BindTutorialPrompts(Scene scene)
    {
        Canvas canvas = null;
        var canvases = Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include);
        foreach (var c in canvases) if (c != null && c.gameObject.scene == scene && c.name == "HUDCanvas") { canvas = c; break; }
        var tutorialText = canvas != null ? canvas.transform.Find("TutorialText")?.GetComponent<Text>() : null;
        var prompts = Object.FindObjectsByType<TutorialPrompt>(FindObjectsInactive.Include);
        foreach (var p in prompts)
        {
            if (p == null || p.gameObject.scene != scene) continue;
            var so = new SerializedObject(p);
            so.FindProperty("uiText").objectReferenceValue = tutorialText;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    private static Text CreateText(Transform parent, string name, Font font, int size, TextAnchor anchor, Color color, string text)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Text));
        go.transform.SetParent(parent, false);
        var t = go.GetComponent<Text>();
        t.font = font; t.fontSize = size; t.alignment = anchor; t.color = color; t.text = text;
        return t;
    }

    private static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
    }

    private static Sprite _white;
    private static Sprite WhiteSprite()
    {
        if (_white != null) return _white;
        var tex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        tex.SetPixel(0, 0, Color.white); tex.Apply(); tex.name = "RW";
        _white = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
        _white.name = "RWS";
        return _white;
    }

    private static Sprite LoadSprite(string assetPath) => AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
    private static Sprite[] LoadSprites(string assetPath)
    {
        var assets = AssetDatabase.LoadAllAssetsAtPath(assetPath);
        var list = new System.Collections.Generic.List<Sprite>();
        foreach (var a in assets) if (a is Sprite s) list.Add(s);
        list.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
        return list.ToArray();
    }

    private static Sprite PickSolidTile(Sprite[] sprites)
    {
        if (sprites == null || sprites.Length == 0) return null;
        foreach (var s in sprites)
        {
            try
            {
                var rect = s.rect;
                var c = s.texture.GetPixel(Mathf.RoundToInt(rect.x + rect.width * 0.5f), Mathf.RoundToInt(rect.y + rect.height * 0.5f));
                if (c.a > 0.8f) return s;
            }
            catch { }
        }
        return sprites[0];
    }

    private static int EnsureLayer(string layerName)
    {
        int layer = LayerMask.NameToLayer(layerName);
        if (layer >= 0) return layer;
        var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        var layersProp = tagManager.FindProperty("layers");
        for (int i = 8; i < layersProp.arraySize; i++)
        {
            var e = layersProp.GetArrayElementAtIndex(i);
            if (string.IsNullOrEmpty(e.stringValue)) { e.stringValue = layerName; tagManager.ApplyModifiedProperties(); return i; }
        }
        Debug.LogWarning("No free layer slot for " + layerName);
        return 0;
    }

    private static bool HasGeneratedContent(Scene scene)
    {
        var objects = Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include);
        foreach (var go in objects) if (go != null && go.scene == scene && IsGeneratedObjectName(go.name)) return true;
        return false;
    }

    private static void ClearGeneratedContent(Scene scene)
    {
        var objects = Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include);
        foreach (var go in objects)
        {
            if (go == null || go.scene != scene || !IsGeneratedObjectName(go.name)) continue;
            Undo.DestroyObjectImmediate(go);
        }
    }

    private static bool IsGeneratedObjectName(string objectName)
    {
        return objectName == "Player" || objectName == "Ground" || objectName == "Main Camera" || objectName == "Grid" || objectName == "Tilemap" ||
            objectName == "EventSystem" || objectName == "HUDCanvas" || objectName == "GoalZone" ||
            objectName.StartsWith("Platform_") || objectName.StartsWith("Wall_") || objectName.StartsWith("Checkpoint_") ||
            objectName.StartsWith("TutorialZone") || objectName.StartsWith("VoiceZone_") || objectName.StartsWith("BG_") ||
            objectName.StartsWith("WeaponPickup");
    }
}
