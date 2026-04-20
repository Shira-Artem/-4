// ═══════════════════════════════════════════════════════════════════════════
//  Lab4SceneBuilder.cs  —  Редакторский скрипт, собирающий сцену одним кликом
//  Запуск: меню  Tools → 🎮 Собрать сцену Lab4
// ═══════════════════════════════════════════════════════════════════════════
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public static class Lab4SceneBuilder
{
    // ── Материалы (создаются в Assets/Materials) ──────────────────────────
    private static Material matNote, matHighlight, matNPC, matDoor, matFloor, matWall;

    // ── Тексты трёх записок ───────────────────────────────────────────────
    private static readonly (Vector3 pos, string title, string body)[] Notes =
    {
        (new Vector3( 3f, 0f, -6f),
         "Дневник исследователя",
         "День 1.\n\nЯ прибыл в это заброшенное место. " +
         "Здесь должна быть разгадка исчезновения экспедиции.\n\n" +
         "Буду искать улики. Начну с восточного крыла."),

        (new Vector3(-6f, 0f,  2f),
         "Предупреждение",
         "Уходи!\n\nТрое моих товарищей пропали, когда собрали все документы. " +
         "Это место не хочет, чтобы его тайны раскрывали.\n\n" +
         "Если ты всё же решишь продолжить — поговори со стариком у северной стены."),

        (new Vector3( 5f, 0f,  5f),
         "Финальная запись",
         "Я понял.\n\nСтарик знает выход. Он ждёт того, кто найдёт все три записки. " +
         "Код к сейфу: 4-8-15-16.\n\nУдачи тебе, искатель.")
    };

    // ═════════════════════════════════════════════════════════════════════
    [MenuItem("Tools/🎮 Собрать сцену Lab4")]
    public static void BuildScene()
    {
        // Новая пустая сцена
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        EnsurePlayerTag();
        CreateFolders();
        CreateMaterials();

        SetupLighting();
        CreateLevel();

        CreatePlayer();
        var noteObjects = CreateNotes();
        var npcGO      = CreateNPCBase();
        var door       = CreateExitDoor();

        UIRefs ui = CreateAllUI();

        SetupManagers(ui, noteObjects.Length, door);
        WireNPC(npcGO, ui);

        Directory.CreateDirectory("Assets/Scenes");
        EditorSceneManager.SaveScene(
            UnityEngine.SceneManagement.SceneManager.GetActiveScene(),
            "Assets/Scenes/Lab4.unity");

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log("✅ Сцена Lab4 создана! Нажмите ▶ Play.");
        EditorUtility.DisplayDialog(
            "✅ Готово!",
            "Сцена Lab4 собрана.\n\n" +
            "Управление:\n" +
            "  WASD  — движение\n" +
            "  Мышь  — обзор\n" +
            "  E     — взаимодействие / диалог\n" +
            "  I     — инвентарь\n" +
            "  Esc   — закрыть UI\n\n" +
            "Нажмите ▶ Play!",
            "OK, запускаю!");
    }

    // ════════════════════════════════════════════════════════════════════
    //  ИНИЦИАЛИЗАЦИЯ
    // ════════════════════════════════════════════════════════════════════

    static void EnsurePlayerTag()
    {
        var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
        if (assets.Length == 0) return;
        var so   = new SerializedObject(assets[0]);
        var tags = so.FindProperty("tags");
        for (int i = 0; i < tags.arraySize; i++)
            if (tags.GetArrayElementAtIndex(i).stringValue == "Player") return;
        tags.arraySize++;
        tags.GetArrayElementAtIndex(tags.arraySize - 1).stringValue = "Player";
        so.ApplyModifiedProperties();
    }

    static void CreateFolders()
    {
        Directory.CreateDirectory("Assets/Materials");
        Directory.CreateDirectory("Assets/Prefabs");
        Directory.CreateDirectory("Assets/Scenes");
    }

    // ════════════════════════════════════════════════════════════════════
    //  МАТЕРИАЛЫ
    // ════════════════════════════════════════════════════════════════════

    static void CreateMaterials()
    {
        matNote      = MakeMat("NoteMat",      new Color(0.88f, 0.78f, 0.58f));
        matHighlight = MakeMat("HighlightMat", new Color(1.00f, 0.90f, 0.20f));
        matNPC       = MakeMat("NPCMat",       new Color(0.30f, 0.50f, 0.90f));
        matDoor      = MakeMat("DoorMat",      new Color(0.80f, 0.20f, 0.20f));
        matFloor     = MakeMat("FloorMat",     new Color(0.50f, 0.50f, 0.50f));
        matWall      = MakeMat("WallMat",      new Color(0.72f, 0.72f, 0.72f));
    }

    static Material MakeMat(string name, Color color)
    {
        string path = $"Assets/Materials/{name}.mat";
        var    mat  = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat != null) { mat.color = color; return mat; }
        mat = new Material(Shader.Find("Standard")) { color = color };
        AssetDatabase.CreateAsset(mat, path);
        return mat;
    }

    // ════════════════════════════════════════════════════════════════════
    //  ОСВЕЩЕНИЕ
    // ════════════════════════════════════════════════════════════════════

    static void SetupLighting()
    {
        var go = new GameObject("Directional Light");
        go.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
        var l = go.AddComponent<Light>();
        l.type      = LightType.Directional;
        l.intensity = 1.2f;
        l.color     = new Color(1f, 0.95f, 0.88f);
        RenderSettings.ambientLight = new Color(0.25f, 0.25f, 0.30f);
    }

    // ════════════════════════════════════════════════════════════════════
    //  ГЕОМЕТРИЯ УРОВНЯ
    // ════════════════════════════════════════════════════════════════════

    static void CreateLevel()
    {
        var root = new GameObject("Level");

        // Пол
        var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
        floor.name = "Floor";
        floor.transform.SetParent(root.transform);
        floor.transform.localScale = new Vector3(2f, 1f, 2f);
        floor.GetComponent<Renderer>().material = matFloor;

        // Внешние стены (комната 20×20)
        Wall(root, "Wall_N", new Vector3( 0,  1.5f,  10), new Vector3(20f, 3f, 0.5f));
        Wall(root, "Wall_S", new Vector3( 0,  1.5f, -10), new Vector3(20f, 3f, 0.5f));
        Wall(root, "Wall_E", new Vector3( 10, 1.5f,   0), new Vector3(0.5f, 3f, 20f));
        Wall(root, "Wall_W", new Vector3(-10, 1.5f,   0), new Vector3(0.5f, 3f, 20f));

        // Внутренняя стена — делит комнату, оставляет проход у x = 2
        Wall(root, "InnerWall_A", new Vector3(-4f, 1.5f, 0), new Vector3(12f, 3f, 0.5f));
        Wall(root, "InnerWall_B", new Vector3( 8f, 1.5f, 0), new Vector3(4f,  3f, 0.5f));

        // Немного мебели для ориентиров
        Prop(root, "Table",  new Vector3(-3f, 0.5f, -5f), new Vector3(1.5f, 1f, 0.8f), matWall);
        Prop(root, "Barrel", new Vector3( 4f, 0.5f,  4f), new Vector3(0.6f, 1f, 0.6f), matWall);
        Prop(root, "Crate",  new Vector3(-5f, 0.5f,  3f), new Vector3(0.9f, 0.9f, 0.9f), matWall);
    }

    static void Wall(GameObject root, string name, Vector3 pos, Vector3 scale)
    {
        var w = GameObject.CreatePrimitive(PrimitiveType.Cube);
        w.name = name; w.transform.SetParent(root.transform);
        w.transform.localPosition = pos; w.transform.localScale = scale;
        w.GetComponent<Renderer>().material = matWall;
    }

    static void Prop(GameObject root, string name, Vector3 pos, Vector3 scale, Material mat)
    {
        var p = GameObject.CreatePrimitive(PrimitiveType.Cube);
        p.name = name; p.transform.SetParent(root.transform);
        p.transform.localPosition = pos; p.transform.localScale = scale;
        p.GetComponent<Renderer>().material = mat;
    }

    // ════════════════════════════════════════════════════════════════════
    //  ИГРОК
    // ════════════════════════════════════════════════════════════════════

    static void CreatePlayer()
    {
        var player = new GameObject("Player");
        player.tag = "Player";
        player.transform.position = new Vector3(-5f, 0.05f, -7f);

        var cc = player.AddComponent<CharacterController>();
        cc.height = 1.9f; cc.radius = 0.4f;
        cc.center = new Vector3(0, 0.95f, 0);
        player.AddComponent<PlayerController>();

        var camGO = new GameObject("Camera");
        camGO.transform.SetParent(player.transform);
        camGO.transform.localPosition = new Vector3(0, 1.65f, 0);
        var cam = camGO.AddComponent<Camera>();
        cam.nearClipPlane = 0.08f;
        cam.fieldOfView   = 75f;
        camGO.AddComponent<AudioListener>();
    }

    // ════════════════════════════════════════════════════════════════════
    //  ЗАПИСКИ
    // ════════════════════════════════════════════════════════════════════

    static GameObject[] CreateNotes()
    {
        var result = new GameObject[Notes.Length];
        for (int i = 0; i < Notes.Length; i++)
        {
            var (pos, title, body) = Notes[i];
            result[i] = MakeNote(i + 1, pos, title, body);
        }
        return result;
    }

    static GameObject MakeNote(int idx, Vector3 worldPos, string title, string body)
    {
        // Корневой объект с масштабом 1 — на нём Note.cs и SphereCollider-триггер
        var root = new GameObject($"Note_{idx}");
        root.transform.position = worldPos + new Vector3(0, 0.5f, 0);

        var trigger = root.AddComponent<SphereCollider>();
        trigger.radius    = 1.8f;
        trigger.isTrigger = true;

        // Визуальный куб-дочерний
        var visual = GameObject.CreatePrimitive(PrimitiveType.Cube);
        visual.name = "Visual";
        visual.transform.SetParent(root.transform);
        visual.transform.localPosition = Vector3.zero;
        visual.transform.localScale    = new Vector3(0.35f, 0.5f, 0.06f);
        visual.transform.localRotation = Quaternion.Euler(5f, idx * 37f % 360f, 2f);
        visual.GetComponent<Renderer>().material = matNote;
        Object.DestroyImmediate(visual.GetComponent<BoxCollider>()); // коллайдер не нужен на визуале

        // Скрипт
        var note = root.AddComponent<Note>();
        SF_Str(note, "noteTitle",   title);
        SF_Str(note, "noteContent", body);
        SF(note, "objectRenderer",    visual.GetComponent<Renderer>());
        SF(note, "highlightMaterial", matHighlight);

        return root;
    }

    // ════════════════════════════════════════════════════════════════════
    //  NPC
    // ════════════════════════════════════════════════════════════════════

    static GameObject CreateNPCBase()
    {
        var npc = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        npc.name = "NPC_Stranger";
        npc.transform.position = new Vector3(0f, 1f, 8f);
        npc.GetComponent<Renderer>().material = matNPC;

        // Добавляем триггер (в дополнение к CapsuleCollider)
        var sc = npc.AddComponent<SphereCollider>();
        sc.radius    = 2.2f;
        sc.isTrigger = true;

        // «Голова» — маленький куб
        var head = GameObject.CreatePrimitive(PrimitiveType.Cube);
        head.name = "Head";
        head.transform.SetParent(npc.transform);
        head.transform.localPosition = new Vector3(0, 1.2f, 0);
        head.transform.localScale    = new Vector3(0.55f, 0.55f, 0.55f);
        head.GetComponent<Renderer>().material = matNPC;
        Object.DestroyImmediate(head.GetComponent<BoxCollider>());

        return npc;
    }

    static void WireNPC(GameObject npcGO, UIRefs ui)
    {
        var npc = npcGO.AddComponent<NPC>();
        SF(npc, "dialoguePanel",  ui.dlgPanel);
        SF(npc, "npcNameText",    ui.npcName);
        SF(npc, "dialogueText",   ui.dlgText);
        SF(npc, "nextButton",     ui.dlgNext);
        SF(npc, "closeButton",    ui.dlgClose);
        SF(npc, "nextButtonLabel", ui.dlgNextLabel);
    }

    // ════════════════════════════════════════════════════════════════════
    //  ДВЕРЬ-ВЫХОД
    // ════════════════════════════════════════════════════════════════════

    static GameObject CreateExitDoor()
    {
        var door = GameObject.CreatePrimitive(PrimitiveType.Cube);
        door.name = "ExitDoor";
        door.transform.position   = new Vector3(2f, 1.5f, 0f);
        door.transform.localScale = new Vector3(0.4f, 3f, 2f);
        door.GetComponent<Renderer>().material = matDoor;

        // Небольшой «знак» над дверью
        var sign = GameObject.CreatePrimitive(PrimitiveType.Cube);
        sign.name = "DoorSign";
        sign.transform.SetParent(door.transform);
        sign.transform.localPosition = new Vector3(0, 0.6f, 0);
        sign.transform.localScale    = new Vector3(1f, 0.18f, 0.8f);
        var signMat = MakeMat("SignMat", new Color(0.9f, 0.7f, 0.1f));
        sign.GetComponent<Renderer>().material = signMat;
        Object.DestroyImmediate(sign.GetComponent<BoxCollider>());

        return door;
    }

    // ════════════════════════════════════════════════════════════════════
    //  UI  (Canvas + все панели)
    // ════════════════════════════════════════════════════════════════════

    private struct UIRefs
    {
        public GameObject notePanel;
        public Text       noteTitle, noteContent;
        public Button     noteClose;

        public GameObject invPanel;
        public Transform  notesContainer;
        public GameObject emptyLabel;

        public GameObject dlgPanel;
        public Text       npcName, dlgText;
        public Button     dlgNext, dlgClose;
        public Text       dlgNextLabel;

        public Text       questStatus;
        public GameObject questCompletePanel;
        public Button     questCloseBtn;

        public GameObject noteButtonPrefab;
    }

    static UIRefs CreateAllUI()
    {
        var ui   = new UIRefs();
        var font = GetFont();

        // EventSystem
        var es = new GameObject("EventSystem");
        es.AddComponent<EventSystem>();
        es.AddComponent<StandaloneInputModule>();

        // Canvas
        var canvasGO = new GameObject("Canvas");
        var canvas   = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler   = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode       = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        canvasGO.AddComponent<GraphicRaycaster>();
        var cvs = canvasGO.transform;

        // ── Quest status (верхний левый угол) ───────────────────────────
        ui.questStatus = MkText(cvs, "QuestStatus", font,
            "📋 Записки: 0/3\n💬 NPC: ✗",
            14, TextAnchor.UpperLeft, new Color(1f, 1f, 0.75f),
            new Vector2(0,1), new Vector2(0,1), new Vector2(12,-12), new Vector2(280,70));

        // ── Панель записки ───────────────────────────────────────────────
        var np = MkPanel(cvs, "NotePanel",
            new Color(0.08f, 0.06f, 0.04f, 0.95f),
            new Vector2(.5f,.5f), new Vector2(.5f,.5f),
            new Vector2(-290,-205), new Vector2(580,410));
        ui.notePanel = np;

        // рамка
        var border = MkPanel(np.transform, "Border",
            new Color(0.60f, 0.50f, 0.28f, 1f),
            Vector2.zero, Vector2.one, new Vector2(-4,-4), new Vector2(8,8));
        border.transform.SetSiblingIndex(0);

        ui.noteTitle = MkText(np.transform, "TitleText", font,
            "Заголовок", 22, TextAnchor.UpperCenter, new Color(0.95f, 0.82f, 0.50f),
            new Vector2(0,1), new Vector2(1,1), new Vector2(15,-55), new Vector2(-15,42));
        ui.noteTitle.fontStyle = FontStyle.Bold;

        MkPanel(np.transform, "Separator", new Color(.6f,.5f,.3f,.5f),
            new Vector2(0,1), new Vector2(1,1), new Vector2(15,-100), new Vector2(-15,2));

        ui.noteContent = MkText(np.transform, "ContentText", font,
            "...", 16, TextAnchor.UpperLeft, Color.white,
            new Vector2(0,1), new Vector2(1,1), new Vector2(18,-115), new Vector2(-18,235));
        ui.noteContent.horizontalOverflow = HorizontalWrapMode.Wrap;
        ui.noteContent.verticalOverflow   = VerticalWrapMode.Overflow;

        ui.noteClose = MkButton(np.transform, "CloseBtn", font, "Закрыть",
            new Vector2(.5f,0), new Vector2(.5f,0),
            new Vector2(-65,12), new Vector2(130,40), new Color(.45f,.27f,.10f));
        np.SetActive(false);

        // ── Инвентарь ────────────────────────────────────────────────────
        var ip = MkPanel(cvs, "InventoryPanel",
            new Color(0.04f, 0.04f, 0.14f, 0.96f),
            new Vector2(1,.5f), new Vector2(1,.5f),
            new Vector2(-315,-280), new Vector2(305,560));
        ui.invPanel = ip;

        MkText(ip.transform, "InvTitle", font, "📦 ИНВЕНТАРЬ",
            18, TextAnchor.UpperCenter, new Color(.7f,.8f,1f),
            new Vector2(0,1), new Vector2(1,1), new Vector2(0,-48), new Vector2(0,38));

        ui.emptyLabel = MkText(ip.transform, "EmptyLabel", font,
            "Инвентарь пуст", 14, TextAnchor.MiddleCenter, new Color(.5f,.5f,.5f),
            new Vector2(.5f,.5f), new Vector2(.5f,.5f),
            new Vector2(-100,-15), new Vector2(200,35)).gameObject;

        var cont = new GameObject("NotesContainer", typeof(RectTransform));
        cont.transform.SetParent(ip.transform, false);
        var crt = cont.GetComponent<RectTransform>();
        crt.anchorMin = Vector2.zero; crt.anchorMax = Vector2.one;
        crt.offsetMin = new Vector2(8,55); crt.offsetMax = new Vector2(-8,-55);
        var vlg = cont.AddComponent<VerticalLayoutGroup>();
        vlg.spacing              = 5;
        vlg.childAlignment       = TextAnchor.UpperCenter;
        vlg.childControlWidth    = true;
        vlg.childControlHeight   = false;
        vlg.childForceExpandWidth  = true;
        vlg.childForceExpandHeight = false;
        ui.notesContainer = cont.transform;

        MkButton(ip.transform, "InvCloseBtn", font, "Закрыть [I]",
            new Vector2(.5f,0), new Vector2(.5f,0),
            new Vector2(-70,10), new Vector2(140,40), new Color(.2f,.15f,.35f));
        ip.SetActive(false);

        ui.noteButtonPrefab = CreateNoteButtonPrefab(font);

        // ── Диалог ────────────────────────────────────────────────────────
        var dp = MkPanel(cvs, "DialoguePanel",
            new Color(0.04f, 0.04f, 0.10f, 0.96f),
            new Vector2(0,0), new Vector2(1,0),
            new Vector2(20,10), new Vector2(-20,200));
        ui.dlgPanel = dp;

        // разделитель-рамка сверху
        MkPanel(dp.transform, "TopLine", new Color(.5f,.6f,.8f,.6f),
            new Vector2(0,1), new Vector2(1,1), new Vector2(0,-2), new Vector2(0,2));

        ui.npcName = MkText(dp.transform, "NPCNameText", font,
            "Незнакомец", 19, TextAnchor.UpperLeft, new Color(.7f,.9f,1f),
            new Vector2(0,1), new Vector2(.7f,1), new Vector2(18,-48), new Vector2(-10,36));
        ui.npcName.fontStyle = FontStyle.Bold;

        ui.dlgText = MkText(dp.transform, "DialogueText", font,
            "...", 16, TextAnchor.UpperLeft, Color.white,
            new Vector2(0,1), new Vector2(1,1), new Vector2(18,-90), new Vector2(-18,84));
        ui.dlgText.horizontalOverflow = HorizontalWrapMode.Wrap;

        ui.dlgNext  = MkButton(dp.transform, "NextBtn",  font, "Далее ▶",
            new Vector2(1,0), new Vector2(1,0),
            new Vector2(-140,12), new Vector2(130,40), new Color(.2f,.4f,.7f));
        ui.dlgNextLabel = ui.dlgNext.GetComponentInChildren<Text>();

        ui.dlgClose = MkButton(dp.transform, "CloseBtn", font, "Закрыть",
            new Vector2(0,0), new Vector2(0,0),
            new Vector2(12,12), new Vector2(120,40), new Color(.3f,.15f,.10f));
        dp.SetActive(false);

        // ── Панель завершения квеста ──────────────────────────────────────
        var qp = MkPanel(cvs, "QuestCompletePanel",
            new Color(0.04f, 0.18f, 0.04f, 0.97f),
            new Vector2(.5f,.5f), new Vector2(.5f,.5f),
            new Vector2(-210,-135), new Vector2(420,270));
        ui.questCompletePanel = qp;

        MkPanel(qp.transform, "Border", new Color(.3f,.7f,.3f,.8f),
            Vector2.zero, Vector2.one, new Vector2(-4,-4), new Vector2(8,8))
            .transform.SetSiblingIndex(0);

        MkText(qp.transform, "Title", font, "✅ ЗАДАНИЕ ВЫПОЛНЕНО!",
            22, TextAnchor.UpperCenter, new Color(.5f,1f,.5f),
            new Vector2(0,1), new Vector2(1,1), new Vector2(12,-58), new Vector2(-12,48));

        MkText(qp.transform, "Body", font,
            "Вы нашли все записки и поговорили с незнакомцем.\nДверь открыта — путь свободен!",
            15, TextAnchor.MiddleCenter, Color.white,
            new Vector2(0,1), new Vector2(1,1), new Vector2(12,-120), new Vector2(-12,60));

        ui.questCloseBtn = MkButton(qp.transform, "ContinueBtn", font, "Продолжить",
            new Vector2(.5f,0), new Vector2(.5f,0),
            new Vector2(-80,14), new Vector2(160,46), new Color(.2f,.5f,.2f));
        qp.SetActive(false);

        return ui;
    }

    // ════════════════════════════════════════════════════════════════════
    //  ПРЕФАБ КНОПКИ ИНВЕНТАРЯ
    // ════════════════════════════════════════════════════════════════════

    static GameObject CreateNoteButtonPrefab(Font font)
    {
        var root = new GameObject("NoteButton", typeof(RectTransform));
        var rt   = root.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(260, 46);

        var img = root.AddComponent<Image>();
        img.color = new Color(.18f, .22f, .38f);
        var btn = root.AddComponent<Button>();
        var col = btn.colors;
        col.highlightedColor = new Color(.32f, .42f, .68f);
        col.pressedColor     = new Color(.12f, .16f, .28f);
        btn.colors = col;

        // Иконка
        var iconGO = new GameObject("Icon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
        iconGO.transform.SetParent(root.transform, false);
        var irt = iconGO.GetComponent<RectTransform>();
        irt.anchorMin = new Vector2(0,.5f); irt.anchorMax = new Vector2(0,.5f);
        irt.anchoredPosition = new Vector2(20,0); irt.sizeDelta = new Vector2(28,28);
        var it = iconGO.GetComponent<Text>();
        it.font = font; it.text = "📄"; it.fontSize = 16; it.alignment = TextAnchor.MiddleCenter;

        // Название
        var lblGO = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
        lblGO.transform.SetParent(root.transform, false);
        var lrt = lblGO.GetComponent<RectTransform>();
        lrt.anchorMin = Vector2.zero; lrt.anchorMax = Vector2.one;
        lrt.offsetMin = new Vector2(38, 0); lrt.offsetMax = new Vector2(-10, 0);
        var lt = lblGO.GetComponent<Text>();
        lt.font = font; lt.text = "Записка"; lt.fontSize = 14;
        lt.color = Color.white; lt.alignment = TextAnchor.MiddleLeft;

        var prefab = PrefabUtility.SaveAsPrefabAsset(root, "Assets/Prefabs/NoteButton.prefab");
        Object.DestroyImmediate(root);
        return prefab;
    }

    // ════════════════════════════════════════════════════════════════════
    //  МЕНЕДЖЕРЫ
    // ════════════════════════════════════════════════════════════════════

    static void SetupManagers(UIRefs ui, int noteCount, GameObject door)
    {
        var go = new GameObject("GameManagers");

        // NoteUI
        var noteUI = go.AddComponent<NoteUI>();
        SF(noteUI, "notePanel",   ui.notePanel);
        SF(noteUI, "titleText",   ui.noteTitle);
        SF(noteUI, "contentText", ui.noteContent);
        SF(noteUI, "closeButton", ui.noteClose);

        // Inventory
        var inv = go.AddComponent<Inventory>();
        SF(inv, "inventoryPanel",   ui.invPanel);
        SF(inv, "notesContainer",   ui.notesContainer);
        SF(inv, "noteButtonPrefab", ui.noteButtonPrefab);
        SF(inv, "emptyLabel",       ui.emptyLabel);

        // QuestManager
        var qm = go.AddComponent<QuestManager>();
        SF_Int(qm, "totalNotes",          noteCount);
        SF_Bool(qm, "requireNPCTalk",     true);
        SF(qm, "questStatusText",         ui.questStatus);
        SF(qm, "questCompletePanel",      ui.questCompletePanel);
        SF(qm, "closeQuestButton",        ui.questCloseBtn);
        SF(qm, "exitDoor",                door);
    }

    // ════════════════════════════════════════════════════════════════════
    //  HELPER — SerializedObject field setters
    // ════════════════════════════════════════════════════════════════════

    static void SF(Object target, string field, Object value)
    {
        var so = new SerializedObject(target);
        var p  = so.FindProperty(field);
        if (p == null) { Debug.LogWarning($"[Builder] Field '{field}' not found on {target.GetType().Name}"); return; }
        p.objectReferenceValue = value;
        so.ApplyModifiedProperties();
    }

    static void SF_Int(Object target, string field, int value)
    {
        var so = new SerializedObject(target);
        var p  = so.FindProperty(field);
        if (p == null) return;
        p.intValue = value;
        so.ApplyModifiedProperties();
    }

    static void SF_Str(Object target, string field, string value)
    {
        var so = new SerializedObject(target);
        var p  = so.FindProperty(field);
        if (p == null) { Debug.LogWarning($"[Builder] Field '{field}' not found on {target.GetType().Name}"); return; }
        p.stringValue = value;
        so.ApplyModifiedProperties();
    }

    static void SF_Bool(Object target, string field, bool value)
    {
        var so = new SerializedObject(target);
        var p  = so.FindProperty(field);
        if (p == null) return;
        p.boolValue = value;
        so.ApplyModifiedProperties();
    }

    // ════════════════════════════════════════════════════════════════════
    //  HELPER — создание UI-элементов
    // ════════════════════════════════════════════════════════════════════

    static GameObject MkPanel(Transform parent, string name, Color color,
        Vector2 ancMin, Vector2 ancMax, Vector2 offMin, Vector2 offMax)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(parent, false);
        go.GetComponent<Image>().color = color;
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = ancMin; rt.anchorMax = ancMax;
        rt.offsetMin = offMin; rt.offsetMax = offMax;
        return go;
    }

    static Text MkText(Transform parent, string name, Font font, string text,
        int size, TextAnchor align, Color color,
        Vector2 ancMin, Vector2 ancMax, Vector2 offMin, Vector2 offMax)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = ancMin; rt.anchorMax = ancMax;
        rt.offsetMin = offMin; rt.offsetMax = offMax;
        var t = go.GetComponent<Text>();
        t.font = font; t.text = text; t.fontSize = size;
        t.alignment = align; t.color = color;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        return t;
    }

    static Button MkButton(Transform parent, string name, Font font, string label,
        Vector2 ancMin, Vector2 ancMax, Vector2 offMin, Vector2 offMax, Color bg)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = ancMin; rt.anchorMax = ancMax;
        rt.offsetMin = offMin; rt.offsetMax = offMax;
        go.GetComponent<Image>().color = bg;

        var c = go.GetComponent<Button>().colors;
        c.highlightedColor = bg * 1.25f; c.pressedColor = bg * 0.75f;
        go.GetComponent<Button>().colors = c;

        var tgo = new GameObject("Text", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
        tgo.transform.SetParent(go.transform, false);
        var trt = tgo.GetComponent<RectTransform>();
        trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one;
        trt.offsetMin = Vector2.zero; trt.offsetMax = Vector2.zero;
        var t = tgo.GetComponent<Text>();
        t.font = font; t.text = label; t.fontSize = 14;
        t.color = Color.white; t.alignment = TextAnchor.MiddleCenter;
        t.fontStyle = FontStyle.Bold;

        return go.GetComponent<Button>();
    }

    // ════════════════════════════════════════════════════════════════════
    //  ШРИФТ
    // ════════════════════════════════════════════════════════════════════

    static Font GetFont()
    {
        // Unity 2022 использует LegacyRuntime.ttf, старые версии — Arial.ttf
        Font f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (f == null) f = Resources.GetBuiltinResource<Font>("Arial.ttf");
        return f;
    }
}
