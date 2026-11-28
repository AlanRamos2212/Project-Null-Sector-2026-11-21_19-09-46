using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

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
            foreach (var name in new[] { "Player", "Ground", "Main Camera", "GameplayRoot", "Grid", "Tilemap", "Enemy_Dummy", "Enemy_Target", "Enemy_Guard", "Hazard_Pit", "Hazard_Pit_2", "GoalZone", "TutorialZone", "TutorialZone_Combat", "TutorialZone_Weapon", "WeaponPickup_1", "Checkpoint_1", "Checkpoint_2", "ZoneActivator_Combat", "ZoneActivator_Target", "ZoneActivator_Guard", "WP_A", "WP_B", "WP_Target_A", "WP_Target_B", "WP_Guard_A", "WP_Guard_B", "Platform_1", "Platform_2", "Platform_3", "Platform_4", "Platform_5", "Platform_6", "Platform_7", "Prop_Diamond_1", "Prop_Energy_1", "Prop_Diamond_2", "Prop_Shards_1", "Prop_Shards_2", "Prop_Diamond_3", "Prop_Energy_2", "Prop_Diamond_4", "Prop_Shards_3", "EventSystem", "HUDCanvas", "BG_Far", "BG_Mid", "BG_Near" })
            {
                int safety = 0;
                GameObject go;
                while ((go = GameObject.Find(name)) != null && safety++ < 20)
                    Undo.DestroyObjectImmediate(go);
            }
            foreach (var p in Object.FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include))
            {
                if (p != null && p.gameObject.name.StartsWith("Prop_"))
                    Undo.DestroyObjectImmediate(p.gameObject);
            }
            foreach (var p in Object.FindObjectsByType<BoxCollider2D>(FindObjectsInactive.Include))
            {
                if (p != null && p.gameObject.name.StartsWith("Platform_"))
                    Undo.DestroyObjectImmediate(p.gameObject);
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

        // Fondo / Parallax
        CreateParallaxBackground(camGO.transform);

        // Suelo
        int groundLayer = LayerMask.NameToLayer("Ground");
        if (groundLayer < 0)
        {
            groundLayer = 0; // Default
            Debug.LogWarning("[Setup] La capa 'Ground' no existe. Asigna la capa Ground al objeto Ground y al groundLayer del Player en el Inspector.");
        }

        // Tilemap visual (RunnerTileSet)
        var gridGO = new GameObject("Grid", typeof(Grid));
        Undo.RegisterCreatedObjectUndo(gridGO, "Create Grid");
        gridGO.GetComponent<Grid>().cellSize = new Vector3(1, 1, 0);
        var tilemapGO = new GameObject("Tilemap", typeof(Tilemap), typeof(TilemapRenderer));
        tilemapGO.transform.SetParent(gridGO.transform, false);
        Undo.RegisterCreatedObjectUndo(tilemapGO, "Create Tilemap");
        var tilemap = tilemapGO.GetComponent<Tilemap>();
        var tilemapRenderer = tilemapGO.GetComponent<TilemapRenderer>();
        tilemapRenderer.sortingOrder = 0;

        Sprite[] tileSprites = LoadSprites("Assets/SpaceRunner/Tiles/RunnerTileSet.png");
        TileBase groundTile = null;
        if (tileSprites.Length > 0)
        {
            Sprite chosen = PickSolidTile(tileSprites);
            var t = ScriptableObject.CreateInstance<Tile>();
            t.sprite = chosen;
            groundTile = t;
        }

        void PaintRect(int x0, int y0, int w, int h)
        {
            if (groundTile == null) return;
            for (int x = x0; x < x0 + w; x++)
                for (int y = y0; y < y0 + h; y++)
                    tilemap.SetTile(new Vector3Int(x, y, 0), groundTile);
        }

        // Suelo y plataformas (colliders físicos invisibles + tiles visuales)
        var ground = new GameObject("Ground", typeof(BoxCollider2D));
        Undo.RegisterCreatedObjectUndo(ground, "Create Ground");
        ground.transform.position = new Vector3(18f, -3f, 0);
        ground.transform.localScale = new Vector3(60f, 1f, 1f);
        ground.layer = groundLayer;
        ground.GetComponent<BoxCollider2D>().size = Vector2.one;
        PaintRect(-12, -4, 60, 1);

        CreatePlatformCollider("Platform_1", new Vector3(3.5f, -1f, 0), new Vector3(4f, 0.6f, 1f), groundLayer);
        PaintRect(2, -2, 4, 1);
        CreatePlatformCollider("Platform_2", new Vector3(8.5f, 0.5f, 0), new Vector3(3f, 0.6f, 1f), groundLayer);
        PaintRect(7, 0, 3, 1);
        CreatePlatformCollider("Platform_3", new Vector3(13f, -0.5f, 0), new Vector3(4f, 0.6f, 1f), groundLayer);
        PaintRect(11, -1, 4, 1);
        CreatePlatformCollider("Platform_4", new Vector3(18f, 1f, 0), new Vector3(3f, 0.6f, 1f), groundLayer);
        PaintRect(17, 1, 3, 1);
        CreatePlatformCollider("Platform_5", new Vector3(24f, -0.2f, 0), new Vector3(4f, 0.6f, 1f), groundLayer);
        PaintRect(22, -1, 4, 1);
        CreatePlatformCollider("Platform_6", new Vector3(30f, 0.8f, 0), new Vector3(3f, 0.6f, 1f), groundLayer);
        PaintRect(29, 0, 3, 1);
        CreatePlatformCollider("Platform_7", new Vector3(35f, -0.5f, 0), new Vector3(4f, 0.6f, 1f), groundLayer);
        PaintRect(33, -1, 4, 1);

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

        var hazard2 = CreateSpriteBox("Hazard_Pit_2", new Vector3(27f, -2.4f, 0), new Vector3(3f, 0.4f, 1f), new Color(1f, 0.35f, 0.1f, 0.9f));
        var hazard2Col = hazard2.AddComponent<BoxCollider2D>();
        hazard2Col.isTrigger = true; hazard2Col.size = Vector2.one;
        var hazard2Comp = hazard2.AddComponent<Hazard>();
        var hazard2So = new SerializedObject(hazard2Comp);
        hazard2So.FindProperty("damage").floatValue = 20f;
        hazard2So.FindProperty("damageCooldown").floatValue = 1f;
        hazard2So.ApplyModifiedPropertiesWithoutUndo();

        // Zona de meta
        var goal = CreateSpriteBox("GoalZone", new Vector3(45f, -1.5f, 0), new Vector3(1.5f, 2.5f, 1f), new Color(0.2f, 1f, 0.5f, 0.25f));
        var goalCol = goal.AddComponent<BoxCollider2D>();
        goalCol.isTrigger = true;
        goalCol.size = Vector2.one;
        var goalComp = goal.AddComponent<GoalZone>();
        var goalSo = new SerializedObject(goalComp);
        goalSo.FindProperty("sceneToLoad").stringValue = "03_SubnivelesCorp";
        goalSo.FindProperty("message").stringValue = "Zona completada. Avanzando al siguiente subnivel...";
        goalSo.FindProperty("triggerVictory").boolValue = false;
        goalSo.ApplyModifiedPropertiesWithoutUndo();

        // Tutorial prompt (inicio)
        var tutorialZone = CreateSpriteBox("TutorialZone", new Vector3(-2f, -1.5f, 0), new Vector3(3f, 2f, 1f), new Color(0.2f, 0.6f, 1f, 0.15f));
        var tutCol = tutorialZone.AddComponent<BoxCollider2D>();
        tutCol.isTrigger = true;
        tutCol.size = Vector2.one;
        var tutComp = tutorialZone.AddComponent<TutorialPrompt>();
        var tutSo = new SerializedObject(tutComp);
        tutSo.FindProperty("message").stringValue = "NULL-13 despertando... A/D mover, Espacio saltar. Avanza hacia la derecha.";
        tutSo.ApplyModifiedPropertiesWithoutUndo();

        // Tutorial combate
        var combatTut = CreateSpriteBox("TutorialZone_Combat", new Vector3(2.5f, -1.5f, 0), new Vector3(2.5f, 2f, 1f), new Color(0.2f, 0.6f, 1f, 0.12f));
        var combatTutCol = combatTut.AddComponent<BoxCollider2D>();
        combatTutCol.isTrigger = true; combatTutCol.size = Vector2.one;
        var combatTutComp = combatTut.AddComponent<TutorialPrompt>();
        var combatTutSo = new SerializedObject(combatTutComp);
        combatTutSo.FindProperty("message").stringValue = "Enemigo detectado. Usa Click izq para ataque melée.";
        combatTutSo.ApplyModifiedPropertiesWithoutUndo();

        // Decoración / props
        CreateProp("Prop_Diamond_1", "Assets/SpaceRunner/Other sprites/Diamond.png", new Vector3(3.5f, 0.0f, 0f), 6, 10, 0f, true);
        CreateProp("Prop_Energy_1", "Assets/SpaceRunner/Other sprites/EnergyPack.png", new Vector3(8.5f, 1.5f, 0f), 6, 0, 25f, true);
        CreateProp("Prop_Diamond_2", "Assets/SpaceRunner/Other sprites/Diamond.png", new Vector3(13f, 0.5f, 0f), 6, 10, 0f, true);
        CreateProp("Prop_Shards_1", "Assets/SpaceRunner/Other sprites/RockShards.png", new Vector3(6f, -2.4f, 0f), 1);
        CreateProp("Prop_Shards_2", "Assets/SpaceRunner/Other sprites/GlassShards.png", new Vector3(15.5f, -2.4f, 0f), 1);
        CreateProp("Prop_Diamond_3", "Assets/SpaceRunner/Other sprites/Diamond.png", new Vector3(24f, 0.8f, 0f), 6, 10, 0f, true);
        CreateProp("Prop_Energy_2", "Assets/SpaceRunner/Other sprites/EnergyPack.png", new Vector3(30f, 1.8f, 0f), 6, 0, 25f, true);
        CreateProp("Prop_Diamond_4", "Assets/SpaceRunner/Other sprites/Diamond.png", new Vector3(35f, 0.5f, 0f), 6, 10, 0f, true);
        CreateProp("Prop_Shards_3", "Assets/SpaceRunner/Other sprites/RockShards.png", new Vector3(32f, -2.4f, 0f), 1);

        // Player (SpaceRunner Astronaut)
        var player = new GameObject("Player");
        Undo.RegisterCreatedObjectUndo(player, "Create Player");
        player.transform.position = new Vector3(-2f, -1.5f, 0);
        player.tag = "Player";
        var playerSr = player.AddComponent<SpriteRenderer>();
        var astronautIdle = LoadSprite("Assets/SpaceRunner/Astronaut/Astronaut_Idle.png");
        if (astronautIdle != null) { playerSr.sprite = astronautIdle; playerSr.color = Color.white; }
        else { playerSr.sprite = CreateWhiteSprite(); playerSr.color = new Color(0.2f, 0.85f, 0.75f, 1f); }
        playerSr.sortingOrder = 10;
        var rb = player.AddComponent<Rigidbody2D>();
        rb.gravityScale = 3f;
        rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        var col = player.AddComponent<BoxCollider2D>();
        col.size = new Vector2(0.72f, 1.7f);
        col.offset = new Vector2(0f, -0.15f);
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
        groundCheck.transform.localPosition = new Vector3(0, -0.98f, 0);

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
        so.FindProperty("groundCheckRadius").floatValue = 0.15f;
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
        followSo.FindProperty("useBounds").boolValue = true;
        followSo.FindProperty("minBounds").vector2Value = new Vector2(-5f, -2f);
        followSo.FindProperty("maxBounds").vector2Value = new Vector2(48f, 6f);
        followSo.ApplyModifiedPropertiesWithoutUndo();

        // (sin enemigos en 02; se agregan en el siguiente subnivel)

        // Arma inicial
        var weapon = CreateSpriteBox("WeaponPickup_1", new Vector3(7.2f, -2.0f, 0), new Vector3(0.8f, 0.5f, 1f), new Color(1f, 0.9f, 0.2f, 1f));
        var weaponCol = weapon.AddComponent<BoxCollider2D>();
        weaponCol.isTrigger = true; weaponCol.size = Vector2.one;
        weapon.AddComponent<WeaponPickup>();
        weapon.AddComponent<FloatBob>();

        var weaponTut = CreateSpriteBox("TutorialZone_Weapon", new Vector3(7.2f, -1.5f, 0), new Vector3(2.5f, 2f, 1f), new Color(0.2f, 0.6f, 1f, 0.12f));
        var weaponTutCol = weaponTut.AddComponent<BoxCollider2D>();
        weaponTutCol.isTrigger = true; weaponTutCol.size = Vector2.one;
        var weaponTutComp = weaponTut.AddComponent<TutorialPrompt>();
        var weaponTutSo = new SerializedObject(weaponTutComp);
        weaponTutSo.FindProperty("message").stringValue = "Recoge el arma. Luego usa Click izq para disparar al objetivo.";
        weaponTutSo.ApplyModifiedPropertiesWithoutUndo();

        // (sin enemigos en 02; se agregan en el siguiente subnivel)

        // Checkpoint intermedio
        var checkpoint = CreateSpriteBox("Checkpoint_1", new Vector3(14.5f, -1.5f, 0f), new Vector3(1.2f, 2.2f, 1f), new Color(0.2f, 1f, 0.6f, 0.18f));
        var cpCol = checkpoint.AddComponent<BoxCollider2D>();
        cpCol.isTrigger = true; cpCol.size = Vector2.one;
        checkpoint.AddComponent<Checkpoint>();

        // (sin enemigos en 02; se agregan en el siguiente subnivel)

        var checkpoint2 = CreateSpriteBox("Checkpoint_2", new Vector3(28.5f, -1.5f, 0f), new Vector3(1.2f, 2.2f, 1f), new Color(0.2f, 1f, 0.6f, 0.18f));
        var cp2Col = checkpoint2.AddComponent<BoxCollider2D>();
        cp2Col.isTrigger = true; cp2Col.size = Vector2.one;
        checkpoint2.AddComponent<Checkpoint>();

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

    private static void CreateProp(string name, string assetPath, Vector3 pos, int sortingOrder, int score = 0, float heal = 0f, bool collectible = false)
    {
        var s = LoadSprite(assetPath);
        if (s == null) return;
        var go = new GameObject(name);
        Undo.RegisterCreatedObjectUndo(go, "Create " + name);
        go.transform.position = pos;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = s;
        sr.sortingOrder = sortingOrder;

        if (collectible)
        {
            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(0.8f, 0.8f);
            var p = go.AddComponent<Pickup>();
            var so = new SerializedObject(p);
            so.FindProperty("scoreValue").intValue = score;
            so.FindProperty("healAmount").floatValue = heal;
            so.ApplyModifiedPropertiesWithoutUndo();
            go.AddComponent<FloatBob>();
        }
    }

    private static void CreatePlatformCollider(string name, Vector3 pos, Vector3 scale, int layer)
    {
        var go = new GameObject(name, typeof(BoxCollider2D));
        Undo.RegisterCreatedObjectUndo(go, "Create " + name);
        go.transform.position = pos;
        go.transform.localScale = scale;
        go.layer = layer;
        go.GetComponent<BoxCollider2D>().size = Vector2.one;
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

        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (font == null) font = Resources.GetBuiltinResource<Font>("Arial.ttf");

        // Lens overlay (marco HUD) - sutil para no tapar la vista
        var lens = new GameObject("LensOverlay", typeof(RectTransform));
        lens.transform.SetParent(canvasGO.transform, false);
        StretchFull(lens.GetComponent<RectTransform>());
        var lensFrame = new GameObject("LensFrame", typeof(RectTransform), typeof(UnityEngine.UI.Image));
        lensFrame.transform.SetParent(lens.transform, false);
        var lensFrameImg = lensFrame.GetComponent<UnityEngine.UI.Image>();
        lensFrameImg.color = new Color(0.2f, 0.9f, 1f, 0.06f);
        StretchFull(lensFrame.GetComponent<RectTransform>());
        lens.SetActive(false); // activar solo si se quiere efecto de lente

        // Health bar
        var bg = new GameObject("HealthBarBG", typeof(RectTransform), typeof(UnityEngine.UI.Image));
        bg.transform.SetParent(canvasGO.transform, false);
        var bgImg = bg.GetComponent<UnityEngine.UI.Image>();
        bgImg.color = new Color(0.08f, 0.1f, 0.14f, 0.9f);
        var bgRt = bg.GetComponent<RectTransform>();
        bgRt.anchorMin = new Vector2(0, 1); bgRt.anchorMax = new Vector2(0, 1);
        bgRt.pivot = new Vector2(0, 1);
        bgRt.anchoredPosition = new Vector2(40, -40);
        bgRt.sizeDelta = new Vector2(420, 34);

        var fill = new GameObject("HealthBarFill", typeof(RectTransform), typeof(UnityEngine.UI.Image));
        fill.transform.SetParent(bg.transform, false);
        var fillImg = fill.GetComponent<UnityEngine.UI.Image>();
        fillImg.color = new Color(0.2f, 0.9f, 0.45f, 1f);
        fillImg.type = UnityEngine.UI.Image.Type.Filled;
        fillImg.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;
        fillImg.fillAmount = 1f;
        var fillRt = fill.GetComponent<RectTransform>();
        fillRt.anchorMin = Vector2.zero; fillRt.anchorMax = Vector2.one;
        fillRt.offsetMin = new Vector2(3, 3); fillRt.offsetMax = new Vector2(-3, -3);

        var hpTextGO = new GameObject("HealthText", typeof(RectTransform), typeof(UnityEngine.UI.Text));
        hpTextGO.transform.SetParent(bg.transform, false);
        var hpText = hpTextGO.GetComponent<UnityEngine.UI.Text>();
        hpText.font = font; hpText.fontSize = 22; hpText.alignment = TextAnchor.MiddleCenter;
        hpText.color = Color.white; hpText.text = "HP 100%";
        StretchFull(hpTextGO.GetComponent<RectTransform>());

        // Score
        var scoreGO = new GameObject("ScoreText", typeof(RectTransform), typeof(UnityEngine.UI.Text));
        scoreGO.transform.SetParent(canvasGO.transform, false);
        var scoreText = scoreGO.GetComponent<UnityEngine.UI.Text>();
        scoreText.font = font; scoreText.fontSize = 30; scoreText.alignment = TextAnchor.UpperRight;
        scoreText.color = Color.white; scoreText.text = "SCORE: 0";
        var scoreRt = scoreGO.GetComponent<RectTransform>();
        scoreRt.anchorMin = new Vector2(1, 1); scoreRt.anchorMax = new Vector2(1, 1);
        scoreRt.pivot = new Vector2(1, 1); scoreRt.anchoredPosition = new Vector2(-40, -40); scoreRt.sizeDelta = new Vector2(300, 40);

        // Weapon
        var weaponGO = new GameObject("WeaponText", typeof(RectTransform), typeof(UnityEngine.UI.Text));
        weaponGO.transform.SetParent(canvasGO.transform, false);
        var weaponText = weaponGO.GetComponent<UnityEngine.UI.Text>();
        weaponText.font = font; weaponText.fontSize = 24; weaponText.alignment = TextAnchor.UpperLeft;
        weaponText.color = new Color(0.8f, 0.95f, 1f); weaponText.text = "ARMA: ---";
        var weaponRt = weaponGO.GetComponent<RectTransform>();
        weaponRt.anchorMin = new Vector2(0, 1); weaponRt.anchorMax = new Vector2(0, 1);
        weaponRt.pivot = new Vector2(0, 1); weaponRt.anchoredPosition = new Vector2(40, -82); weaponRt.sizeDelta = new Vector2(420, 32);

        // Reboots
        var rebootsGO = new GameObject("RebootsText", typeof(RectTransform), typeof(UnityEngine.UI.Text));
        rebootsGO.transform.SetParent(canvasGO.transform, false);
        var rebootsText = rebootsGO.GetComponent<UnityEngine.UI.Text>();
        rebootsText.font = font; rebootsText.fontSize = 24; rebootsText.alignment = TextAnchor.UpperLeft;
        rebootsText.color = new Color(1f, 0.85f, 0.35f); rebootsText.text = "REBOOTS: 3";
        var rebootsRt = rebootsGO.GetComponent<RectTransform>();
        rebootsRt.anchorMin = new Vector2(0, 1); rebootsRt.anchorMax = new Vector2(0, 1);
        rebootsRt.pivot = new Vector2(0, 1); rebootsRt.anchoredPosition = new Vector2(40, -116); rebootsRt.sizeDelta = new Vector2(420, 32);

        // Tutorial text
        var tutGO = new GameObject("TutorialText", typeof(RectTransform), typeof(UnityEngine.UI.Text));
        tutGO.transform.SetParent(canvasGO.transform, false);
        var tutText = tutGO.GetComponent<UnityEngine.UI.Text>();
        tutText.font = font; tutText.fontSize = 30; tutText.alignment = TextAnchor.LowerCenter;
        tutText.color = Color.white; tutText.text = "";
        var tutRt = tutGO.GetComponent<RectTransform>();
        tutRt.anchorMin = new Vector2(0.5f, 0); tutRt.anchorMax = new Vector2(0.5f, 0);
        tutRt.pivot = new Vector2(0.5f, 0); tutRt.anchoredPosition = new Vector2(0, 50); tutRt.sizeDelta = new Vector2(1400, 70);
        tutGO.SetActive(false);

        // Game Over / Victory panels
        var gameOverPanel = CreateEndPanel(canvasGO.transform, "GameOverPanel", "SYSTEM FAILURE\nREINICIOS AGOTADOS", new Color(0.7f, 0.1f, 0.1f, 0.72f), font);
        var victoryPanel = CreateEndPanel(canvasGO.transform, "VictoryPanel", "ZONA ASEGURADA\nPROTOTIPO COMPLETADO", new Color(0.1f, 0.45f, 0.2f, 0.72f), font);

        // Intro overlay
        var introFade = new GameObject("IntroFade", typeof(RectTransform), typeof(UnityEngine.UI.Image));
        introFade.transform.SetParent(canvasGO.transform, false);
        var introFadeImg = introFade.GetComponent<UnityEngine.UI.Image>();
        introFadeImg.color = Color.black;
        StretchFull(introFade.GetComponent<RectTransform>());
        var introTextGO = new GameObject("IntroText", typeof(RectTransform), typeof(UnityEngine.UI.Text));
        introTextGO.transform.SetParent(canvasGO.transform, false);
        var introText = introTextGO.GetComponent<UnityEngine.UI.Text>();
        introText.font = font; introText.fontSize = 42; introText.alignment = TextAnchor.MiddleCenter;
        introText.color = new Color(0.7f, 1f, 1f); introText.text = "";
        StretchFull(introTextGO.GetComponent<RectTransform>());

        // UIManager hookup
        var ui = canvasGO.AddComponent<UIManager>();
        var uiSo = new SerializedObject(ui);
        uiSo.FindProperty("healthBarImage").objectReferenceValue = fillImg;
        uiSo.FindProperty("healthBarFill").objectReferenceValue = fillImg;
        uiSo.FindProperty("healthText").objectReferenceValue = hpText;
        uiSo.FindProperty("scoreText").objectReferenceValue = scoreText;
        uiSo.FindProperty("rebootsText").objectReferenceValue = rebootsText;
        uiSo.FindProperty("weaponText").objectReferenceValue = weaponText;
        uiSo.FindProperty("tutorialText").objectReferenceValue = tutText;
        uiSo.FindProperty("lensOverlay").objectReferenceValue = lens;
        uiSo.FindProperty("gameOverPanel").objectReferenceValue = gameOverPanel;
        uiSo.FindProperty("victoryPanel").objectReferenceValue = victoryPanel;
        uiSo.ApplyModifiedPropertiesWithoutUndo();

        var intro = canvasGO.AddComponent<IntroSequence>();
        var introSo = new SerializedObject(intro);
        introSo.FindProperty("fadeImage").objectReferenceValue = introFadeImg;
        introSo.FindProperty("introText").objectReferenceValue = introText;
        introSo.ApplyModifiedPropertiesWithoutUndo();

        var prompt = Object.FindAnyObjectByType<TutorialPrompt>();
        if (prompt != null)
        {
            var pSo = new SerializedObject(prompt);
            pSo.FindProperty("uiText").objectReferenceValue = tutText;
            pSo.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    private static void CreateParallaxBackground(Transform cam)
    {
        void MakeLayer(string name, Color color, int sortingOrder, Vector2 multiplier, Vector3 scale, float y)
        {
            var go = new GameObject(name);
            Undo.RegisterCreatedObjectUndo(go, "Create " + name);
            go.transform.position = new Vector3(8f, y, 0f);
            go.transform.localScale = scale;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = CreateWhiteSprite();
            sr.color = color;
            sr.sortingOrder = sortingOrder;
            var p = go.AddComponent<ParallaxLayer>();
            p.Init(cam, multiplier, false, 0f);
        }

        MakeLayer("BG_Far", new Color(0.07f, 0.10f, 0.16f, 1f), -30, new Vector2(0.1f, 0.05f), new Vector3(80f, 20f, 1f), 2f);
        MakeLayer("BG_Mid", new Color(0.10f, 0.14f, 0.20f, 1f), -20, new Vector2(0.25f, 0.1f), new Vector3(70f, 12f, 1f), 0f);
        MakeLayer("BG_Near", new Color(0.13f, 0.18f, 0.24f, 1f), -10, new Vector2(0.45f, 0.15f), new Vector3(60f, 8f, 1f), -1f);
    }

    private static Sprite PickSolidTile(Sprite[] sprites)
    {
        if (sprites == null || sprites.Length == 0) return null;
        // Intenta encontrar un tile mayormente opaco
        foreach (var s in sprites)
        {
            try
            {
                var tex = s.texture;
                var rect = s.rect;
                int cx = Mathf.RoundToInt(rect.x + rect.width * 0.5f);
                int cy = Mathf.RoundToInt(rect.y + rect.height * 0.5f);
                Color c = tex.GetPixel(cx, cy);
                if (c.a > 0.8f) return s;
            }
            catch { /* textura no legible, ignorar */ }
        }
        return sprites[0];
    }

    private static Sprite LoadSprite(string assetPath, string spriteName = null)
    {
        var assets = AssetDatabase.LoadAllAssetsAtPath(assetPath);
        foreach (var a in assets)
        {
            if (a is Sprite s && (spriteName == null || s.name == spriteName))
                return s;
        }
        return null;
    }

    private static void StretchFull(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    private static GameObject CreateEndPanel(Transform parent, string name, string message, Color bg, Font font)
    {
        var panel = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.Image));
        panel.transform.SetParent(parent, false);
        StretchFull(panel.GetComponent<RectTransform>());
        panel.GetComponent<UnityEngine.UI.Image>().color = bg;

        var textGO = new GameObject("Text", typeof(RectTransform), typeof(UnityEngine.UI.Text));
        textGO.transform.SetParent(panel.transform, false);
        var txt = textGO.GetComponent<UnityEngine.UI.Text>();
        txt.font = font;
        txt.fontSize = 52;
        txt.alignment = TextAnchor.MiddleCenter;
        txt.color = Color.white;
        txt.text = message;
        StretchFull(textGO.GetComponent<RectTransform>());
        panel.SetActive(false);
        return panel;
    }

    private static Sprite[] LoadSprites(string assetPath)
    {
        var assets = AssetDatabase.LoadAllAssetsAtPath(assetPath);
        var list = new System.Collections.Generic.List<Sprite>();
        foreach (var a in assets)
            if (a is Sprite s) list.Add(s);
        list.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
        return list.ToArray();
    }
}
