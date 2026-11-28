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
/// Crea la escena 03_SubnivelesCorp con layout jugable básico.
/// Menú: Tools/Setup Gameplay Scene 03
/// </summary>
public static class GameplayScene03Setup
{
    private const string ScenePath = "Assets/Scenes/03_SubnivelesCorp.unity";

    [MenuItem("Tools/Setup Gameplay Scene 03")]
    public static void Setup()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (!scene.path.EndsWith("03_SubnivelesCorp.unity"))
        {
            if (System.IO.File.Exists(ScenePath)) scene = EditorSceneManager.OpenScene(ScenePath);
            else { scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); }
        }

        if (GameObject.Find("Player") != null)
        {
            bool replace = EditorUtility.DisplayDialog("Setup Gameplay Scene 03", "Ya existe un Player. ¿Recrear?", "Recrear", "Cancelar");
            if (!replace) return;
            foreach (var name in new[] { "Player","Ground","Main Camera","GameplayRoot","Grid","Tilemap","Enemy_A","Enemy_B","Enemy_C","GoalZone","Checkpoint_1","EventSystem","HUDCanvas","BG_Far","BG_Mid","BG_Near","WP_Enemy_A_A","WP_Enemy_A_B","WP_Enemy_B_A","WP_Enemy_B_B","WP_Enemy_C_A","WP_Enemy_C_B","Platform_1","Platform_2","Platform_3","Hazard_1","Prop_1","Prop_2","Prop_3" })
            {
                int safety = 0; GameObject go;
                while ((go = GameObject.Find(name)) != null && safety++ < 20) Undo.DestroyObjectImmediate(go);
            }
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
        void PaintRect(int x0, int y0, int w, int h) { if (groundTile == null) return; for (int x=x0;x<x0+w;x++) for(int y=y0;y<y0+h;y++) tilemap.SetTile(new Vector3Int(x,y,0), groundTile); }

        var ground = new GameObject("Ground", typeof(BoxCollider2D));
        Undo.RegisterCreatedObjectUndo(ground, "Create Ground");
        ground.transform.position = new Vector3(14f, -3f, 0); ground.transform.localScale = new Vector3(50f, 1f, 1f);
        ground.layer = groundLayer; ground.GetComponent<BoxCollider2D>().size = Vector2.one;
        PaintRect(-10, -4, 50, 1);

        CreatePlatform("Platform_1", new Vector3(4f, -1f, 0), new Vector3(4f, 0.6f, 1f), groundLayer, PaintRect, 2, -2, 4, 1);
        CreatePlatform("Platform_2", new Vector3(11f, 0.2f, 0), new Vector3(4f, 0.6f, 1f), groundLayer, PaintRect, 9, 0, 4, 1);
        CreatePlatform("Platform_3", new Vector3(20f, -0.5f, 0), new Vector3(4f, 0.6f, 1f), groundLayer, PaintRect, 18, -1, 4, 1);

        var hazard = CreateBox("Hazard_1", new Vector3(15.5f, -2.4f, 0), new Vector3(3f, 0.4f, 1f), new Color(1f,0.35f,0.1f,0.9f));
        var hzCol = hazard.AddComponent<BoxCollider2D>(); hzCol.isTrigger = true; hzCol.size = Vector2.one;
        var hz = hazard.AddComponent<Hazard>(); var hzSo = new SerializedObject(hz); hzSo.FindProperty("damage").floatValue = 20f; hzSo.FindProperty("damageCooldown").floatValue = 1f; hzSo.ApplyModifiedPropertiesWithoutUndo();

        var goal = CreateBox("GoalZone", new Vector3(30f, -1.5f, 0), new Vector3(1.5f, 2.5f, 1f), new Color(0.2f,1f,0.5f,0.25f));
        var gcol = goal.AddComponent<BoxCollider2D>(); gcol.isTrigger = true; gcol.size = Vector2.one;
        var goalComp = goal.AddComponent<GoalZone>(); var goalSo = new SerializedObject(goalComp);
        goalSo.FindProperty("sceneToLoad").stringValue = "01_MainMenu";
        goalSo.FindProperty("message").stringValue = "Subnivel completado.";
        goalSo.FindProperty("triggerVictory").boolValue = true;
        goalSo.ApplyModifiedPropertiesWithoutUndo();

        var checkpoint = CreateBox("Checkpoint_1", new Vector3(17f, -1.5f, 0f), new Vector3(1.2f, 2.2f, 1f), new Color(0.2f,1f,0.6f,0.18f));
        var cpCol = checkpoint.AddComponent<BoxCollider2D>(); cpCol.isTrigger = true; cpCol.size = Vector2.one; checkpoint.AddComponent<Checkpoint>();

        CreateProp("Prop_1", "Assets/SpaceRunner/Other sprites/Diamond.png", new Vector3(4f, 0.1f, 0f), 10, 0f);
        CreateProp("Prop_2", "Assets/SpaceRunner/Other sprites/EnergyPack.png", new Vector3(11f, 1.2f, 0f), 0, 25f);
        CreateProp("Prop_3", "Assets/SpaceRunner/Other sprites/Diamond.png", new Vector3(20f, 0.6f, 0f), 10, 0f);

        var player = CreatePlayer(groundLayer);
        CreateEnemy("Enemy_A", new Vector3(6f,-1.9f,0), new Vector3(5f,-1.9f,0), new Vector3(7.5f,-1.9f,0));
        CreateEnemy("Enemy_B", new Vector3(13f,-1.9f,0), new Vector3(12f,-1.9f,0), new Vector3(14.5f,-1.9f,0));
        CreateEnemy("Enemy_C", new Vector3(24f,-1.9f,0), new Vector3(22.5f,-1.9f,0), new Vector3(25.5f,-1.9f,0));

        if (Object.FindAnyObjectByType<EventSystem>() == null)
            Undo.RegisterCreatedObjectUndo(new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule)), "Create EventSystem");

        CreateSimpleHUD();

        var camGO = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
        Undo.RegisterCreatedObjectUndo(camGO, "Create Camera");
        camGO.tag = "MainCamera"; camGO.transform.position = new Vector3(0, 1, -10);
        var cam = camGO.GetComponent<Camera>(); cam.orthographic = true; cam.orthographicSize = 5.5f; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.08f,0.1f,0.13f,1f);
        var follow = camGO.AddComponent<CameraFollow>(); var fSo = new SerializedObject(follow);
        fSo.FindProperty("target").objectReferenceValue = player.transform; fSo.FindProperty("offset").vector3Value = new Vector3(0,1.5f,-10);
        fSo.FindProperty("smoothTime").floatValue = 0.15f; fSo.FindProperty("useBounds").boolValue = true;
        fSo.FindProperty("minBounds").vector2Value = new Vector2(-5f,-2f); fSo.FindProperty("maxBounds").vector2Value = new Vector2(34f,6f);
        fSo.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(scene);
        if (string.IsNullOrEmpty(scene.path)) EditorSceneManager.SaveScene(scene, ScenePath); else EditorSceneManager.SaveScene(scene);
        Selection.activeGameObject = player;
        Debug.Log("[Setup] 03_SubnivelesCorp creada.");
    }

    private static void CreatePlatform(string name, Vector3 pos, Vector3 scale, int layer, System.Action<int,int,int,int> paint, int x, int y, int w, int h)
    {
        var go = new GameObject(name, typeof(BoxCollider2D)); Undo.RegisterCreatedObjectUndo(go, name);
        go.transform.position = pos; go.transform.localScale = scale; go.layer = layer; go.GetComponent<BoxCollider2D>().size = Vector2.one; paint(x,y,w,h);
    }

    private static GameObject CreateBox(string name, Vector3 pos, Vector3 scale, Color color)
    {
        var go = new GameObject(name); Undo.RegisterCreatedObjectUndo(go, name);
        go.transform.position = pos; go.transform.localScale = scale;
        var sr = go.AddComponent<SpriteRenderer>(); sr.sprite = WhiteSprite(); sr.color = color; sr.sortingOrder = 2;
        return go;
    }

    private static GameObject CreatePlayer(int groundLayer)
    {
        var player = new GameObject("Player"); Undo.RegisterCreatedObjectUndo(player, "Create Player");
        player.transform.position = new Vector3(-2f, -1.5f, 0); player.tag = "Player";
        var sr = player.AddComponent<SpriteRenderer>(); var idle = LoadSprite("Assets/SpaceRunner/Astronaut/Astronaut_Idle.png");
        if (idle != null) { sr.sprite = idle; sr.color = Color.white; } else { sr.sprite = WhiteSprite(); sr.color = new Color(0.2f,0.85f,0.75f,1f); }
        sr.sortingOrder = 10;
        var rb = player.AddComponent<Rigidbody2D>(); rb.gravityScale = 3f; rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        var col = player.AddComponent<BoxCollider2D>(); col.size = new Vector2(0.72f, 1.7f); col.offset = new Vector2(0f, -0.15f);
        player.AddComponent<Animator>(); player.AddComponent<HealthSystem>();
        var pc = player.AddComponent<PlayerController>();
        var groundCheck = new GameObject("GroundCheck"); groundCheck.transform.SetParent(player.transform); groundCheck.transform.localPosition = new Vector3(0, -0.98f, 0);
        var meleeCheck = new GameObject("MeleeCheck"); meleeCheck.transform.SetParent(player.transform); meleeCheck.transform.localPosition = new Vector3(0.8f, 0, 0);
        var inputAsset = AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/Settings/InputSystem_Actions.inputactions");
        var so = new SerializedObject(pc);
        so.FindProperty("moveSpeed").floatValue = 6f; so.FindProperty("jumpForce").floatValue = 12f;
        so.FindProperty("groundLayer").intValue = 1 << groundLayer;
        so.FindProperty("groundCheckPoint").objectReferenceValue = groundCheck.transform; so.FindProperty("groundCheckRadius").floatValue = 0.15f;
        so.FindProperty("meleeCheckTransform").objectReferenceValue = meleeCheck.transform; so.FindProperty("meleeCheckRadius").floatValue = 0.6f;
        if (inputAsset != null) so.FindProperty("inputActions").objectReferenceValue = inputAsset;
        so.ApplyModifiedPropertiesWithoutUndo();
        return player;
    }

    private static void CreateEnemy(string name, Vector3 pos, Vector3 wpA, Vector3 wpB)
    {
        var enemy = new GameObject(name); Undo.RegisterCreatedObjectUndo(enemy, name);
        enemy.transform.position = pos;
        var sr = enemy.AddComponent<SpriteRenderer>(); var alien = LoadSprite("Assets/SpaceRunner/Alien/Alien_idle.png");
        if (alien != null) { sr.sprite = alien; sr.color = Color.white; } else { sr.sprite = WhiteSprite(); sr.color = Color.red; }
        sr.sortingOrder = 5;
        var rb = enemy.AddComponent<Rigidbody2D>(); rb.gravityScale = 3f; rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        var trig = enemy.AddComponent<BoxCollider2D>(); trig.size = new Vector2(1f,1.6f); trig.isTrigger = true;
        var phys = enemy.AddComponent<BoxCollider2D>(); phys.size = new Vector2(0.9f,1.55f); phys.isTrigger = false;
        var health = enemy.AddComponent<EnemyHealth>(); var hSo = new SerializedObject(health); hSo.FindProperty("spawnDelay").floatValue = 0f; hSo.ApplyModifiedPropertiesWithoutUndo();
        var ai = enemy.AddComponent<EnemyAI>();
        var a = new GameObject("WP_" + name + "_A"); a.transform.position = wpA; var b = new GameObject("WP_" + name + "_B"); b.transform.position = wpB;
        Undo.RegisterCreatedObjectUndo(a, "WP"); Undo.RegisterCreatedObjectUndo(b, "WP");
        var aiSo = new SerializedObject(ai); var wps = aiSo.FindProperty("waypoints"); wps.arraySize = 2;
        wps.GetArrayElementAtIndex(0).objectReferenceValue = a.transform; wps.GetArrayElementAtIndex(1).objectReferenceValue = b.transform; aiSo.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void CreateProp(string name, string assetPath, Vector3 pos, int score, float heal)
    {
        var s = LoadSprite(assetPath); if (s == null) return;
        var go = new GameObject(name); Undo.RegisterCreatedObjectUndo(go, name);
        go.transform.position = pos; var sr = go.AddComponent<SpriteRenderer>(); sr.sprite = s; sr.sortingOrder = 6;
        var col = go.AddComponent<BoxCollider2D>(); col.isTrigger = true; col.size = new Vector2(0.8f,0.8f);
        var p = go.AddComponent<Pickup>(); var so = new SerializedObject(p); so.FindProperty("scoreValue").intValue = score; so.FindProperty("healAmount").floatValue = heal; so.ApplyModifiedPropertiesWithoutUndo();
        go.AddComponent<FloatBob>();
    }

    private static void CreateSimpleHUD()
    {
        var canvasGO = new GameObject("HUDCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Undo.RegisterCreatedObjectUndo(canvasGO, "Create HUD");
        canvasGO.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGO.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1920,1080);
        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); if (font == null) font = Resources.GetBuiltinResource<Font>("Arial.ttf");

        var bg = new GameObject("HealthBarBG", typeof(RectTransform), typeof(Image)); bg.transform.SetParent(canvasGO.transform, false);
        bg.GetComponent<Image>().color = new Color(0.08f,0.1f,0.14f,0.9f);
        var bgRt = bg.GetComponent<RectTransform>(); bgRt.anchorMin = new Vector2(0,1); bgRt.anchorMax = new Vector2(0,1); bgRt.pivot = new Vector2(0,1); bgRt.anchoredPosition = new Vector2(40,-40); bgRt.sizeDelta = new Vector2(420,34);
        var fill = new GameObject("HealthBarFill", typeof(RectTransform), typeof(Image)); fill.transform.SetParent(bg.transform, false);
        var fillImg = fill.GetComponent<Image>(); fillImg.type = Image.Type.Filled; fillImg.fillMethod = Image.FillMethod.Horizontal; fillImg.fillAmount = 1f; fillImg.color = new Color(0.2f,0.9f,0.45f,1f);
        var fillRt = fill.GetComponent<RectTransform>(); fillRt.anchorMin = Vector2.zero; fillRt.anchorMax = Vector2.one; fillRt.offsetMin = new Vector2(3,3); fillRt.offsetMax = new Vector2(-3,-3);
        var hp = CreateText(bg.transform, "HealthText", font, 22, TextAnchor.MiddleCenter, Color.white, "HP 100%"); Stretch(hp.rectTransform);
        var score = CreateText(canvasGO.transform, "ScoreText", font, 30, TextAnchor.UpperRight, Color.white, "SCORE: 0");
        var scoreRt = score.rectTransform; scoreRt.anchorMin = new Vector2(1,1); scoreRt.anchorMax = new Vector2(1,1); scoreRt.pivot = new Vector2(1,1); scoreRt.anchoredPosition = new Vector2(-40,-40); scoreRt.sizeDelta = new Vector2(300,40);
        var reboots = CreateText(canvasGO.transform, "RebootsText", font, 24, TextAnchor.UpperLeft, new Color(1f,0.85f,0.35f), "REBOOTS: 3");
        var rRt = reboots.rectTransform; rRt.anchorMin = new Vector2(0,1); rRt.anchorMax = new Vector2(0,1); rRt.pivot = new Vector2(0,1); rRt.anchoredPosition = new Vector2(40,-82); rRt.sizeDelta = new Vector2(300,32);
        var tut = CreateText(canvasGO.transform, "TutorialText", font, 28, TextAnchor.LowerCenter, Color.white, ""); var tutRt = tut.rectTransform;
        tutRt.anchorMin = new Vector2(0.5f,0); tutRt.anchorMax = new Vector2(0.5f,0); tutRt.pivot = new Vector2(0.5f,0); tutRt.anchoredPosition = new Vector2(0,50); tutRt.sizeDelta = new Vector2(1400,70); tut.gameObject.SetActive(false);

        var ui = canvasGO.AddComponent<UIManager>(); var uiSo = new SerializedObject(ui);
        uiSo.FindProperty("healthBarImage").objectReferenceValue = fillImg; uiSo.FindProperty("healthBarFill").objectReferenceValue = fillImg;
        uiSo.FindProperty("healthText").objectReferenceValue = hp; uiSo.FindProperty("scoreText").objectReferenceValue = score; uiSo.FindProperty("rebootsText").objectReferenceValue = reboots; uiSo.FindProperty("tutorialText").objectReferenceValue = tut;
        uiSo.ApplyModifiedPropertiesWithoutUndo();
    }

    private static Text CreateText(Transform parent, string name, Font font, int size, TextAnchor anchor, Color color, string text)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Text)); go.transform.SetParent(parent, false);
        var t = go.GetComponent<Text>(); t.font = font; t.fontSize = size; t.alignment = anchor; t.color = color; t.text = text; return t;
    }

    private static void Stretch(RectTransform rt) { rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero; }

    private static Sprite _white;
    private static Sprite WhiteSprite()
    {
        if (_white != null) return _white;
        var tex = new Texture2D(1,1,TextureFormat.RGBA32,false); tex.SetPixel(0,0,Color.white); tex.Apply(); tex.name="RW";
        _white = Sprite.Create(tex, new Rect(0,0,1,1), new Vector2(0.5f,0.5f), 1f); _white.name="RWS"; return _white;
    }
    private static Sprite LoadSprite(string assetPath) => AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
    private static Sprite[] LoadSprites(string assetPath)
    {
        var assets = AssetDatabase.LoadAllAssetsAtPath(assetPath); var list = new System.Collections.Generic.List<Sprite>();
        foreach (var a in assets) if (a is Sprite s) list.Add(s); list.Sort((a,b)=>string.CompareOrdinal(a.name,b.name)); return list.ToArray();
    }
    private static Sprite PickSolidTile(Sprite[] sprites)
    {
        if (sprites == null || sprites.Length == 0) return null;
        foreach (var s in sprites) { try { var rect=s.rect; var c=s.texture.GetPixel(Mathf.RoundToInt(rect.x+rect.width*0.5f), Mathf.RoundToInt(rect.y+rect.height*0.5f)); if (c.a>0.8f) return s; } catch {} }
        return sprites[0];
    }
    private static int EnsureLayer(string layerName)
    {
        int layer = LayerMask.NameToLayer(layerName); if (layer >= 0) return layer;
        var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        var layersProp = tagManager.FindProperty("layers");
        for (int i = 8; i < layersProp.arraySize; i++) { var e = layersProp.GetArrayElementAtIndex(i); if (string.IsNullOrEmpty(e.stringValue)) { e.stringValue = layerName; tagManager.ApplyModifiedProperties(); return i; } }
        Debug.LogWarning("No free layer slot for " + layerName); return 0;
    }
}
