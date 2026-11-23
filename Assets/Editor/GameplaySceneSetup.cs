using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;

/// <summary>
/// Crea una base jugable mínima en 02_SubnivelesCorp.
/// Menú: Tools > Setup Gameplay Scene
/// </summary>
public static class GameplaySceneSetup
{
    [MenuItem("Tools/Setup Gameplay Scene")]
    public static void Setup()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (!scene.path.EndsWith("02_SubnivelesCorp.unity"))
        {
            bool open = EditorUtility.DisplayDialog(
                "Setup Gameplay Scene",
                "La escena activa no es 02_SubnivelesCorp.unity. ¿Abrirla ahora?",
                "Abrir", "Cancelar");
            if (!open) return;
            scene = EditorSceneManager.OpenScene("Assets/Scenes/02_SubnivelesCorp.unity");
        }

        if (GameObject.Find("Player") != null)
        {
            bool replace = EditorUtility.DisplayDialog(
                "Setup Gameplay Scene",
                "Ya existe un Player en la escena. ¿Recrear la base jugable?",
                "Recrear", "Cancelar");
            if (!replace) return;
            // Limpieza simple de objetos conocidos
            foreach (var name in new[] { "Player", "Ground", "Main Camera", "GameplayRoot" })
            {
                var go = GameObject.Find(name);
                if (go != null) Undo.DestroyObjectImmediate(go);
            }
        }

        var root = new GameObject("GameplayRoot");
        Undo.RegisterCreatedObjectUndo(root, "Create GameplayRoot");

        // Cámara
        var camGO = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
        camGO.tag = "MainCamera";
        camGO.transform.position = new Vector3(0, 1, -10);
        var cam = camGO.GetComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 5;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.05f, 0.07f, 0.1f, 1f);
        Undo.RegisterCreatedObjectUndo(camGO, "Create Camera");

        // Suelo
        int groundLayer = LayerMask.NameToLayer("Ground");
        if (groundLayer < 0)
        {
            groundLayer = 0; // Default
            Debug.LogWarning("[Setup] La capa 'Ground' no existe. Asigna la capa Ground al objeto Ground y al groundLayer del Player en el Inspector.");
        }

        var ground = CreateSpriteBox("Ground", new Vector3(8f, -3f, 0), new Vector3(40f, 1f, 1f), new Color(0.18f, 0.2f, 0.24f, 1f));
        ground.layer = groundLayer;
        var groundCol = ground.AddComponent<BoxCollider2D>();
        groundCol.size = Vector2.one;

        // Plataforma adicional
        // Plataformas
        CreatePlatform("Platform_1", new Vector3(3.5f, -1f, 0), new Vector3(4f, 0.6f, 1f), groundLayer);
        CreatePlatform("Platform_2", new Vector3(8.5f, 0.5f, 0), new Vector3(3f, 0.6f, 1f), groundLayer);
        CreatePlatform("Platform_3", new Vector3(13f, -0.5f, 0), new Vector3(4f, 0.6f, 1f), groundLayer);
        CreatePlatform("Platform_4", new Vector3(18f, 1f, 0), new Vector3(3f, 0.6f, 1f), groundLayer);

        // Hazard (zona de daño)
        var hazard = CreateSpriteBox("Hazard_Pit", new Vector3(10.5f, -2.4f, 0), new Vector3(2.5f, 0.4f, 1f), new Color(1f, 0.35f, 0.1f, 0.9f));
        var hazardCol = hazard.AddComponent<BoxCollider2D>();
        hazardCol.isTrigger = true;
        hazardCol.size = Vector2.one;
        var hazardComp = hazard.AddComponent<Hazard>();
        var hazardSo = new SerializedObject(hazardComp);
        hazardSo.FindProperty("damage").floatValue = 20f;
        hazardSo.FindProperty("damageCooldown").floatValue = 1f;
        hazardSo.ApplyModifiedPropertiesWithoutUndo();

        // Zona de meta
        var goal = CreateSpriteBox("GoalZone", new Vector3(22f, -1.5f, 0), new Vector3(1.5f, 2.5f, 1f), new Color(0.2f, 1f, 0.5f, 0.25f));
        var goalCol = goal.AddComponent<BoxCollider2D>();
        goalCol.isTrigger = true;
        goalCol.size = Vector2.one;
        var goalComp = goal.AddComponent<GoalZone>();
        var goalSo = new SerializedObject(goalComp);
        goalSo.FindProperty("sceneToLoad").stringValue = "01_MainMenu";
        goalSo.FindProperty("message").stringValue = "Zona completada. Volviendo al menú...";
        goalSo.ApplyModifiedPropertiesWithoutUndo();

        // Tutorial prompt (inicio)
        var tutorialZone = CreateSpriteBox("TutorialZone", new Vector3(-2f, -1.5f, 0), new Vector3(3f, 2f, 1f), new Color(0.2f, 0.6f, 1f, 0.15f));
        var tutCol = tutorialZone.AddComponent<BoxCollider2D>();
        tutCol.isTrigger = true;
        tutCol.size = Vector2.one;
        var tutComp = tutorialZone.AddComponent<TutorialPrompt>();
        var tutSo = new SerializedObject(tutComp);
        tutSo.FindProperty("message").stringValue = "A/D mover | Espacio saltar | Click izq/J atacar | Llega a la zona verde";
        tutSo.ApplyModifiedPropertiesWithoutUndo();

        // Player
        var player = CreateSpriteBox("Player", new Vector3(-2f, -1.5f, 0), new Vector3(1f, 1.5f, 1f), new Color(0.2f, 0.85f, 0.75f, 1f));
        player.tag = "Player";
        var rb = player.AddComponent<Rigidbody2D>();
        rb.gravityScale = 3f;
        rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        var col = player.AddComponent<BoxCollider2D>();
        col.size = Vector2.one;

        // Animator (requerido por PlayerController/HealthSystem indirectamente)
        player.AddComponent<Animator>();

        // HealthSystem y PlayerController
        // Si el Bootstrapper creó un HealthSystem suelto (DontDestroyOnLoad), lo reemplazamos
        // por uno en el Player para que la referencia sea clara en la escena de juego.
        var existingHealth = Object.FindAnyObjectByType<HealthSystem>();
        if (existingHealth != null && existingHealth.gameObject != player)
        {
            Undo.DestroyObjectImmediate(existingHealth.gameObject);
        }
        var health = player.GetComponent<HealthSystem>();
        if (health == null) health = player.AddComponent<HealthSystem>();
        var controller = player.AddComponent<PlayerController>();

        // GroundCheck / MeleeCheck
        var groundCheck = new GameObject("GroundCheck");
        groundCheck.transform.SetParent(player.transform);
        groundCheck.transform.localPosition = new Vector3(0, -0.55f, 0);

        var meleeCheck = new GameObject("MeleeCheck");
        meleeCheck.transform.SetParent(player.transform);
        meleeCheck.transform.localPosition = new Vector3(0.8f, 0, 0);

        // Input Actions asset
        var inputAsset = AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/Settings/InputSystem_Actions.inputactions");

        // Wire PlayerController
        var so = new SerializedObject(controller);
        so.FindProperty("moveSpeed").floatValue = 6f;
        so.FindProperty("jumpForce").floatValue = 12f;
        so.FindProperty("groundLayer").intValue = 1 << groundLayer;
        so.FindProperty("groundCheckPoint").objectReferenceValue = groundCheck.transform;
        so.FindProperty("groundCheckRadius").floatValue = 0.2f;
        so.FindProperty("meleeCheckTransform").objectReferenceValue = meleeCheck.transform;
        so.FindProperty("meleeCheckRadius").floatValue = 0.6f;
        if (inputAsset != null)
            so.FindProperty("inputActions").objectReferenceValue = inputAsset;
        else
            Debug.LogWarning("[Setup] No se encontró Assets/Settings/InputSystem_Actions.inputactions. Asígnalo al PlayerController.");
        so.ApplyModifiedPropertiesWithoutUndo();

        // EventSystem para UI
        if (Object.FindAnyObjectByType<EventSystem>() == null)
        {
            var es = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            Undo.RegisterCreatedObjectUndo(es, "Create EventSystem");
        }

        // Camera follow
        var follow = camGO.AddComponent<CameraFollow>();
        var followSo = new SerializedObject(follow);
        followSo.FindProperty("target").objectReferenceValue = player.transform;
        followSo.FindProperty("offset").vector3Value = new Vector3(0f, 1.5f, -10f);
        followSo.FindProperty("smoothTime").floatValue = 0.15f;
        followSo.ApplyModifiedPropertiesWithoutUndo();

        // Enemigo placeholder (prueba daño/contacto)
        var enemy = CreateSpriteBox("Enemy_Dummy", new Vector3(4f, -1.9f, 0), new Vector3(1f, 1.2f, 1f), new Color(0.9f, 0.25f, 0.25f, 1f));
        var enemyRb = enemy.AddComponent<Rigidbody2D>();
        enemyRb.gravityScale = 3f;
        enemyRb.constraints = RigidbodyConstraints2D.FreezeRotation;
        var enemyCol = enemy.AddComponent<BoxCollider2D>();
        enemyCol.size = Vector2.one;
        enemyCol.isTrigger = true; // contacto por trigger
        enemy.AddComponent<EnemyHealth>();

        // EventSystem para UI
        if (Object.FindAnyObjectByType<UnityEngine.EventSystems.EventSystem>() == null)
        {
            var es = new GameObject("EventSystem", typeof(UnityEngine.EventSystems.EventSystem), typeof(UnityEngine.InputSystem.UI.InputSystemUIInputModule));
            Undo.RegisterCreatedObjectUndo(es, "Create EventSystem");
        }

        // UI mínima de HUD (canvas simple) - opcional, para que GameManager/health se vean
        CreateSimpleHUD();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Selection.activeGameObject = player;
        Debug.Log("[Setup] 02_SubnivelesCorp base jugable creada. Asigna capa 'Ground' si no existe y verifica el Input Action Asset en el Player.");
    }

    private static GameObject CreateSpriteBox(string name, Vector3 pos, Vector3 scale, Color color)
    {
        var go = new GameObject(name);
        Undo.RegisterCreatedObjectUndo(go, "Create " + name);
        go.transform.position = pos;
        go.transform.localScale = scale;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = CreateWhiteSprite();
        sr.color = color;
        return go;
    }

    private static void CreatePlatform(string name, Vector3 pos, Vector3 scale, int layer)
    {
        var p = CreateSpriteBox(name, pos, scale, new Color(0.22f, 0.26f, 0.30f, 1f));
        p.layer = layer;
        var c = p.AddComponent<BoxCollider2D>();
        c.size = Vector2.one;
    }

    private static Sprite _whiteSprite;
    private static Sprite CreateWhiteSprite()
    {
        if (_whiteSprite != null) return _whiteSprite;
        var tex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        tex.SetPixel(0, 0, Color.white);
        tex.Apply();
        tex.name = "RuntimeWhite";
        _whiteSprite = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
        _whiteSprite.name = "RuntimeWhiteSprite";
        return _whiteSprite;
    }

    private static void CreateSimpleHUD()
    {
        if (Object.FindAnyObjectByType<Canvas>() != null) return;
        var canvasGO = new GameObject("HUDCanvas", typeof(Canvas), typeof(UnityEngine.UI.CanvasScaler), typeof(UnityEngine.UI.GraphicRaycaster));
        Undo.RegisterCreatedObjectUndo(canvasGO, "Create HUD");
        var canvas = canvasGO.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGO.GetComponent<UnityEngine.UI.CanvasScaler>();
        scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);

        // Health bar simple
        var bg = new GameObject("HealthBarBG", typeof(RectTransform), typeof(UnityEngine.UI.Image));
        bg.transform.SetParent(canvasGO.transform, false);
        var bgImg = bg.GetComponent<UnityEngine.UI.Image>();
        bgImg.color = new Color(0.15f, 0.15f, 0.15f, 0.8f);
        var bgRt = bg.GetComponent<RectTransform>();
        bgRt.anchorMin = new Vector2(0, 1); bgRt.anchorMax = new Vector2(0, 1);
        bgRt.pivot = new Vector2(0, 1);
        bgRt.anchoredPosition = new Vector2(30, -30);
        bgRt.sizeDelta = new Vector2(320, 28);

        var fill = new GameObject("HealthBarFill", typeof(RectTransform), typeof(UnityEngine.UI.Image));
        fill.transform.SetParent(bg.transform, false);
        var fillImg = fill.GetComponent<UnityEngine.UI.Image>();
        fillImg.color = new Color(0.2f, 0.85f, 0.45f, 1f);
        fillImg.type = UnityEngine.UI.Image.Type.Filled;
        fillImg.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;
        fillImg.fillAmount = 1f;
        var fillRt = fill.GetComponent<RectTransform>();
        fillRt.anchorMin = Vector2.zero; fillRt.anchorMax = Vector2.one;
        fillRt.offsetMin = Vector2.zero; fillRt.offsetMax = Vector2.zero;

        // UIManager hookup
        var ui = canvasGO.AddComponent<UIManager>();
        var uiSo = new SerializedObject(ui);
        uiSo.FindProperty("healthBarImage").objectReferenceValue = fillImg;
        uiSo.ApplyModifiedPropertiesWithoutUndo();

        // Tutorial text
        var tutGO = new GameObject("TutorialText", typeof(RectTransform), typeof(UnityEngine.UI.Text));
        tutGO.transform.SetParent(canvasGO.transform, false);
        var tutText = tutGO.GetComponent<UnityEngine.UI.Text>();
        tutText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (tutText.font == null) tutText.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        tutText.fontSize = 28;
        tutText.alignment = TextAnchor.LowerCenter;
        tutText.color = Color.white;
        tutText.text = "";
        var tutRt = tutGO.GetComponent<RectTransform>();
        tutRt.anchorMin = new Vector2(0.5f, 0); tutRt.anchorMax = new Vector2(0.5f, 0);
        tutRt.pivot = new Vector2(0.5f, 0);
        tutRt.anchoredPosition = new Vector2(0, 40);
        tutRt.sizeDelta = new Vector2(1200, 60);
        tutGO.SetActive(false);

        var prompt = Object.FindAnyObjectByType<TutorialPrompt>();
        if (prompt != null)
        {
            var pSo = new SerializedObject(prompt);
            pSo.FindProperty("uiText").objectReferenceValue = tutText;
            pSo.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
