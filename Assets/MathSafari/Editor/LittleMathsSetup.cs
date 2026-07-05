#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;
using System.IO;

public static class LittleMathsSetup {
    private const string SCENES_PATH  = "Assets/MathSafari/Scenes";
    private const string PREFABS_CORE = "Assets/MathSafari/Prefabs";
    private const string PREFABS_TPL  = "Assets/MathSafari/Resources/Prefabs/Templates";
    private const string PREFABS_SCREENS = "Assets/MathSafari/Resources/Prefabs/Screens";

    // Shared colors used across all templates
    static readonly Color BG_COLOR   = new Color(0.12f, 0.14f, 0.22f);
    static readonly Color PANEL_CLR  = new Color(0.18f, 0.20f, 0.30f);
    static readonly Color BTN_COLOR  = new Color(0.20f, 0.60f, 1.00f);
    static readonly Color ZONE_COLOR = new Color(0.15f, 0.30f, 0.20f, 0.70f);

    // ─── Menu: Setup ─────────────────────────────────────────────────

    [MenuItem("Little Math Stars/Setup/1. Build All (Single Scene)")]
    public static void BuildAll() {
        EnsureFolders();
        BuildTemplatePrefabs(false);
        BuildAllScreenPrefabs();
        CreateAppScene();
        AddScenesToBuildSettings();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[LittleMathsSetup] Single-scene app built: templates + screens + Main.unity.");
    }

    // ─── Folder utilities ─────────────────────────────────────────────

    static void EnsureFolders() {
        string[] dirs = {
            SCENES_PATH, PREFABS_CORE, PREFABS_CORE + "/UI",
            PREFABS_TPL, PREFABS_SCREENS
        };
        foreach (var d in dirs) {
            if (!AssetDatabase.IsValidFolder(d)) {
                var parent = Path.GetDirectoryName(d).Replace("\\", "/");
                var child  = Path.GetFileName(d);
                AssetDatabase.CreateFolder(parent, child);
            }
        }
    }

    // ─── Scene-level UI helpers ───────────────────────────────────────

    static Canvas CreateUICanvas(string name, GameObject root) {
        var go     = new GameObject(name); go.transform.SetParent(root.transform);
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode         = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution  = new Vector2(1920, 1080);   // landscape app
        scaler.screenMatchMode      = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight   = 0.5f;
        go.AddComponent<GraphicRaycaster>();
        return canvas;
    }

    static void AddEventSystem(GameObject root) {
        var es = new GameObject("EventSystem"); es.transform.SetParent(root.transform);
        es.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
        es.AddComponent<StandaloneInputModule>();
#endif
    }

    static GameObject MakePanel(Transform parent, string name, Color color) {
        var go  = new GameObject(name); go.transform.SetParent(parent, false);
        var rt  = go.AddComponent<RectTransform>();
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        go.AddComponent<Image>().color = color;
        return go;
    }

    static Button MakeButton(Transform parent, string label, Vector2 size, Vector2 pos) {
        var go  = new GameObject(label); go.transform.SetParent(parent, false);
        var rt  = go.AddComponent<RectTransform>();
        rt.sizeDelta = size; rt.anchoredPosition = pos;
        go.AddComponent<Image>().color = new Color(0.2f, 0.6f, 1f);
        var btn = go.AddComponent<Button>();
        var tGO = new GameObject("Label"); tGO.transform.SetParent(go.transform, false);
        var tRT = tGO.AddComponent<RectTransform>();
        tRT.anchorMin = Vector2.zero; tRT.anchorMax = Vector2.one;
        tRT.offsetMin = tRT.offsetMax = Vector2.zero;
        var txt = tGO.AddComponent<TextMeshProUGUI>();
        txt.text = label; txt.alignment = TextAlignmentOptions.Center;
        txt.fontSize = 36; txt.color = Color.white;
        return btn;
    }

    static TextMeshProUGUI MakeText(Transform parent, string text, int fontSize, Vector2 pos, Vector2 size) {
        var go = new GameObject(text); go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.sizeDelta = size; rt.anchoredPosition = pos;
        var tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.text = text; tmp.fontSize = fontSize; tmp.alignment = TextAlignmentOptions.Center;
        return tmp;
    }

    // ─── Template-level layout helpers ───────────────────────────────

    static RectTransform MakeAnchorRect(Transform parent, string name,
            Vector2 amin, Vector2 amax, Vector2 omin = default, Vector2 omax = default) {
        var go = new GameObject(name); go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = amin; rt.anchorMax = amax;
        rt.offsetMin = omin; rt.offsetMax = omax;
        return rt;
    }

    static TextMeshProUGUI MakeTMPRect(Transform parent, string name, string text,
            int size, Vector2 amin, Vector2 amax,
            TextAlignmentOptions align = TextAlignmentOptions.Center) {
        var rt  = MakeAnchorRect(parent, name, amin, amax);
        var tmp = rt.gameObject.AddComponent<TextMeshProUGUI>();
        tmp.text = text; tmp.fontSize = size; tmp.color = Color.white; tmp.alignment = align;
        return tmp;
    }

    static Image MakeImageRect(Transform parent, string name, Color color, Vector2 amin, Vector2 amax) {
        var rt  = MakeAnchorRect(parent, name, amin, amax);
        var img = rt.gameObject.AddComponent<Image>(); img.color = color;
        return img;
    }

    static Button MakeBtnRect(Transform parent, string name, string label,
            Vector2 amin, Vector2 amax, Color? color = null) {
        var rt  = MakeAnchorRect(parent, name, amin, amax);
        var img = rt.gameObject.AddComponent<Image>(); img.color = color ?? BTN_COLOR;
        var btn = rt.gameObject.AddComponent<Button>();
        var lGO = new GameObject("Label"); lGO.transform.SetParent(rt, false);
        var lRT = lGO.AddComponent<RectTransform>();
        lRT.anchorMin = Vector2.zero; lRT.anchorMax = Vector2.one;
        lRT.offsetMin = lRT.offsetMax = Vector2.zero;
        var txt = lGO.AddComponent<TextMeshProUGUI>();
        txt.text = label; txt.fontSize = 36; txt.color = Color.white;
        txt.alignment = TextAlignmentOptions.Center;
        return btn;
    }

    static GameObject MakeDisabled(Transform parent, string name, Vector2 size) {
        var go = new GameObject(name); go.transform.SetParent(parent, false);
        go.AddComponent<RectTransform>().sizeDelta = size;
        // SetActive(false) is called by the caller AFTER all components and references are set,
        // so components are always serialized with enabled=true.
        return go;
    }

    // ─── App Scene + Screen Prefabs (single-scene mode) ──────────────
    // One scene (Main.unity) holds the camera, GameManager and a Canvas.
    // Every screen is a prefab under Resources/Prefabs/Screens/, instantiated
    // by ScreenManager and destroyed when the next screen shows.

    [MenuItem("Little Math Stars/Setup/2. Create App Scene (Main)")]
    public static void CreateAppScene() {
        EnsureFolders();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var camGO = new GameObject("Main Camera");
        camGO.AddComponent<Camera>().clearFlags = CameraClearFlags.SolidColor;
        camGO.GetComponent<Camera>().backgroundColor = new Color(0.06f, 0.05f, 0.18f);
        camGO.tag = "MainCamera";

        // GameManager + child managers (GameManager.GetOrAdd fills gaps at runtime)
        var gmGO = new GameObject("GameManager");
        AddChild<CurriculumManager>(gmGO,   "CurriculumManager");
        AddChild<ProgressManager>(gmGO,     "ProgressManager");
        AddChild<ActivityLoader>(gmGO,      "ActivityLoader");
        AddChild<TopicManager>(gmGO,        "TopicManager");
        AddChild<LearningPathManager>(gmGO, "LearningPath");
        var smGO = AddChild<ScreenManager>(gmGO, "ScreenManager");
        var sm   = smGO.GetComponent<ScreenManager>();
        var amGO = AddChild<AudioManager>(gmGO, "AudioManager");
        AddAudioSource(amGO, "MusicSource", true);
        AddAudioSource(amGO, "SFXSource",   false);
        AddAudioSource(amGO, "VoiceSource", false);
        gmGO.AddComponent<GameManager>();

        // Canvas → SafeArea → ScreenRoot
        var uiGO   = new GameObject("UI");
        var canvas = CreateUICanvas("Canvas", uiGO);

        var safeGO = new GameObject("SafeArea"); safeGO.transform.SetParent(canvas.transform, false);
        var safeRT = safeGO.AddComponent<RectTransform>();
        safeRT.anchorMin = Vector2.zero; safeRT.anchorMax = Vector2.one;
        safeRT.offsetMin = safeRT.offsetMax = Vector2.zero;
        safeGO.AddComponent<SafeAreaPanel>();

        var screenRootGO = new GameObject("ScreenRoot"); screenRootGO.transform.SetParent(safeGO.transform, false);
        var screenRootRT = screenRootGO.AddComponent<RectTransform>();
        screenRootRT.anchorMin = Vector2.zero; screenRootRT.anchorMax = Vector2.one;
        screenRootRT.offsetMin = screenRootRT.offsetMax = Vector2.zero;

        // Loading overlay (active at boot; AppBootstrap hides it when ready)
        var loadGO = new GameObject("LoadingOverlay"); loadGO.transform.SetParent(canvas.transform, false);
        var loadRT = loadGO.AddComponent<RectTransform>();
        loadRT.anchorMin = Vector2.zero; loadRT.anchorMax = Vector2.one;
        loadRT.offsetMin = loadRT.offsetMax = Vector2.zero;
        loadGO.AddComponent<Image>().color = new Color(0.06f, 0.05f, 0.18f);
        var loadTxt = MakeText(loadGO.transform, "Loading...", 44, Vector2.zero, new Vector2(600, 100));
        loadTxt.color = new Color(1f, 0.88f, 0.15f);

        var bootGO = new GameObject("AppBootstrap");
        var boot   = bootGO.AddComponent<AppBootstrap>();

        var smSO = new SerializedObject(sm);
        smSO.FindProperty("_screenRoot").objectReferenceValue = screenRootRT;
        smSO.ApplyModifiedProperties();
        var bootSO = new SerializedObject(boot);
        bootSO.FindProperty("_loadingOverlay").objectReferenceValue = loadGO;
        bootSO.ApplyModifiedProperties();

        AddEventSystem(uiGO);
        EditorSceneManager.SaveScene(scene, SCENES_PATH + "/Main.unity");
        Debug.Log("[LittleMathsSetup] Main.unity created (single-scene mode).");
    }

    [MenuItem("Little Math Stars/Setup/3. Build Screen Prefabs")]
    public static void BuildAllScreenPrefabs() {
        EnsureFolders();
        BuildScreen("MainMenu", BuildMainMenuScreen);
        BuildScreen("Topics",   BuildTopicsScreen);
        BuildScreen("UnitMap",  BuildUnitMapScreen);
        BuildScreen("Game",     BuildGameScreen);
    }

    static void BuildScreen(string name, System.Action<GameObject> builder) {
        string path = PREFABS_SCREENS + "/Screen_" + name + ".prefab";
        if (AssetDatabase.LoadAssetAtPath<GameObject>(path) != null)
            AssetDatabase.DeleteAsset(path);
        var root = new GameObject("Screen_" + name);
        var rt = root.AddComponent<RectTransform>();
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        builder(root);
        PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
        Debug.Log("[LittleMathsSetup] Built screen prefab: Screen_" + name);
    }

    // ─── GameManager Prefab (optional, for custom scenes) ────────────

    [MenuItem("Little Math Stars/Setup/2b. Create GameManager Prefab")]
    public static void CreateGameManagerPrefab() {
        string path = PREFABS_CORE + "/GameManager.prefab";
        var root = new GameObject("GameManager");
        AddChild<CurriculumManager>(root,   "CurriculumManager");
        AddChild<ActivityLoader>(root,      "ActivityLoader");
        AddChild<ProgressManager>(root,     "ProgressManager");
        AddChild<ScreenManager>(root,       "ScreenManager");
        AddChild<TopicManager>(root,        "TopicManager");
        AddChild<LearningPathManager>(root, "LearningPath");
        var audioGO = AddChild<AudioManager>(root, "AudioManager");
        AddAudioSource(audioGO, "MusicSource", true);
        AddAudioSource(audioGO, "SFXSource",   false);
        AddAudioSource(audioGO, "VoiceSource", false);
        root.AddComponent<GameManager>();
        SavePrefab(root, path);
    }

    static GameObject AddChild<T>(GameObject parent, string name) where T : Component {
        var go = new GameObject(name); go.transform.SetParent(parent.transform);
        go.AddComponent<T>(); return go;
    }

    static void AddAudioSource(GameObject parent, string name, bool loop) {
        var go  = new GameObject(name); go.transform.SetParent(parent.transform);
        var src = go.AddComponent<AudioSource>();
        src.loop = loop; src.playOnAwake = false;
    }

    // ─── Screen: MainMenu ─────────────────────────────────────────────

    static void BuildMainMenuScreen(GameObject root) {
        var ctrl = root.AddComponent<MainMenuController>();
        MakePanel(root.transform, "Background", new Color(0.08f, 0.12f, 0.28f));
        var logo = MakeText(root.transform, "Little Math Stars", 72, new Vector2(0, 380), new Vector2(1100, 120));
        logo.color = new Color(1f, 0.85f, 0.2f);

        var progressTxt = MakeText(root.transform, "Start your adventure!", 34, new Vector2(0, 270), new Vector2(900, 70));
        progressTxt.color = new Color(0.8f, 0.85f, 1f);

        var playBtn   = MakeButton(root.transform, "Continue!",    new Vector2(460, 130), new Vector2(0, 130));
        var topicsBtn = MakeButton(root.transform, "Pick a Topic", new Vector2(460, 110), new Vector2(0, -15));
        topicsBtn.GetComponent<Image>().color = new Color(0.25f, 0.55f, 0.85f);
        var worldsBtn = MakeButton(root.transform, "Worlds Map",   new Vector2(460, 110), new Vector2(0, -150));
        worldsBtn.GetComponent<Image>().color = new Color(0.5f, 0.35f, 0.75f);
        var settBtn   = MakeButton(root.transform, "Settings",     new Vector2(300, 80),  new Vector2(0, -285));
        settBtn.GetComponent<Image>().color = new Color(0.4f, 0.4f, 0.5f);

        var so = new SerializedObject(ctrl);
        so.FindProperty("_playButton").objectReferenceValue       = playBtn;
        so.FindProperty("_topicsButton").objectReferenceValue     = topicsBtn;
        so.FindProperty("_worldsButton").objectReferenceValue     = worldsBtn;
        so.FindProperty("_settingsButton").objectReferenceValue   = settBtn;
        so.FindProperty("_pathProgressText").objectReferenceValue = progressTxt;
        so.ApplyModifiedProperties();
    }

    // ─── Screen: Topics ───────────────────────────────────────────────

    static void BuildTopicsScreen(GameObject root) {
        var ctrl = root.AddComponent<TopicListController>();
        MakePanel(root.transform, "Background", new Color(0.07f, 0.13f, 0.24f));

        var title = MakeText(root.transform, "Pick a Topic!", 52, Vector2.zero, new Vector2(800, 100));
        title.color = Color.white;
        var titleRT = title.rectTransform;
        titleRT.anchorMin = titleRT.anchorMax = new Vector2(0.5f, 1f);
        titleRT.anchoredPosition = new Vector2(0, -70);

        var backBtn = MakeButton(root.transform, "< Back", new Vector2(200, 80), Vector2.zero);
        backBtn.GetComponent<Image>().color = new Color(0.35f, 0.35f, 0.45f);
        var backRT = (RectTransform)backBtn.transform;
        backRT.anchorMin = backRT.anchorMax = new Vector2(0f, 1f);
        backRT.anchoredPosition = new Vector2(130, -70);

        // Grade tab bar
        var tabBarGO = new GameObject("GradeTabBar"); tabBarGO.transform.SetParent(root.transform, false);
        var tabBarRT = tabBarGO.AddComponent<RectTransform>();
        tabBarRT.anchorMin = new Vector2(0.03f, 0.82f); tabBarRT.anchorMax = new Vector2(0.97f, 0.88f);
        tabBarRT.offsetMin = tabBarRT.offsetMax = Vector2.zero;
        var tabHLG = tabBarGO.AddComponent<HorizontalLayoutGroup>();
        tabHLG.spacing = 14; tabHLG.childAlignment = TextAnchor.MiddleCenter;
        tabHLG.childForceExpandWidth = true; tabHLG.childForceExpandHeight = true;

        var tabPrefab = MakeDisabled(root.transform, "GradeTabPrefab", new Vector2(300, 90));
        tabPrefab.AddComponent<Image>().color = new Color(0.2f, 0.35f, 0.6f);
        tabPrefab.AddComponent<Button>();
        var tabLbl = new GameObject("Label"); tabLbl.transform.SetParent(tabPrefab.transform, false);
        var tabLblRT = tabLbl.AddComponent<RectTransform>();
        tabLblRT.anchorMin = Vector2.zero; tabLblRT.anchorMax = Vector2.one;
        tabLblRT.offsetMin = tabLblRT.offsetMax = Vector2.zero;
        var tabTMP = tabLbl.AddComponent<TextMeshProUGUI>();
        tabTMP.text = "Grade"; tabTMP.fontSize = 32;
        tabTMP.alignment = TextAlignmentOptions.Center; tabTMP.color = Color.white;

        // Scrollable topic grid
        var scrollGO = new GameObject("TopicScroll"); scrollGO.transform.SetParent(root.transform, false);
        var scrollRT = scrollGO.AddComponent<RectTransform>();
        scrollRT.anchorMin = new Vector2(0.03f, 0.02f); scrollRT.anchorMax = new Vector2(0.97f, 0.8f);
        scrollRT.offsetMin = scrollRT.offsetMax = Vector2.zero;
        scrollGO.AddComponent<Image>().color = new Color(0, 0, 0, 0.2f);
        var sr = scrollGO.AddComponent<ScrollRect>();
        sr.horizontal = false; sr.vertical = true;

        var vpGO = new GameObject("Viewport"); vpGO.transform.SetParent(scrollGO.transform, false);
        var vpRT = vpGO.AddComponent<RectTransform>();
        vpRT.anchorMin = Vector2.zero; vpRT.anchorMax = Vector2.one;
        vpRT.offsetMin = vpRT.offsetMax = Vector2.zero;
        // RectMask2D instead of Mask+Image: a zero-alpha mask graphic gets its
        // mesh culled (cullTransparentMesh), which clips all children to nothing.
        vpGO.AddComponent<RectMask2D>();

        var gridGO = new GameObject("TopicGrid"); gridGO.transform.SetParent(vpGO.transform, false);
        var gridRT = gridGO.AddComponent<RectTransform>();
        gridRT.anchorMin = new Vector2(0, 1); gridRT.anchorMax = new Vector2(1, 1);
        gridRT.pivot = new Vector2(0.5f, 1); gridRT.offsetMin = gridRT.offsetMax = Vector2.zero;
        var glg = gridGO.AddComponent<GridLayoutGroup>();
        glg.cellSize = new Vector2(560, 255); glg.spacing = new Vector2(28, 28);
        glg.padding = new RectOffset(20, 20, 20, 20);
        glg.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        glg.constraintCount = 3; glg.childAlignment = TextAnchor.UpperCenter;   // landscape: 3 columns
        gridGO.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        sr.content = gridRT; sr.viewport = vpRT;

        // Topic card prefab — illustrated background (mascot + border art loaded at
        // runtime, no baked text); TMP renders title/desc/progress on the right side.
        var cardPrefab = MakeDisabled(root.transform, "TopicCardPrefab", new Vector2(560, 255));
        var cardImg = cardPrefab.AddComponent<Image>();
        cardImg.color = new Color(0.98f, 0.96f, 0.9f);   // cream until the art loads
        var cardComp = cardPrefab.AddComponent<TopicCard>();
        var cardBtn  = cardPrefab.AddComponent<Button>();
        cardBtn.targetGraphic = cardImg;

        TMP_Text MakeCardText(string name, string text, int size, Vector2 aMin, Vector2 aMax,
                              TextAlignmentOptions align, bool bold) {
            var go = new GameObject(name); go.transform.SetParent(cardPrefab.transform, false);
            var crt = go.AddComponent<RectTransform>();
            crt.anchorMin = aMin; crt.anchorMax = aMax;
            crt.offsetMin = crt.offsetMax = Vector2.zero;
            var tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text = text; tmp.fontSize = size;
            tmp.alignment = align;
            if (bold) tmp.fontStyle = FontStyles.Bold;
            return tmp;
        }
        var titleTMP = MakeCardText("Title", "Topic",       34, new Vector2(0.37f, 0.58f), new Vector2(0.95f, 0.88f),
                                    TextAlignmentOptions.BottomLeft, true);
        var descTMP  = MakeCardText("Desc",  "Description", 23, new Vector2(0.37f, 0.28f), new Vector2(0.95f, 0.56f),
                                    TextAlignmentOptions.TopLeft, false);
        var progTMP  = MakeCardText("Prog",  "0/0",         26, new Vector2(0.78f, 0.09f), new Vector2(0.95f, 0.27f),
                                    TextAlignmentOptions.MidlineRight, true);

        // Progress bar: light track + rounded green fill, like the reference cards.
        var barBG = new GameObject("BarBG"); barBG.transform.SetParent(cardPrefab.transform, false);
        var barBGRT = barBG.AddComponent<RectTransform>();
        barBGRT.anchorMin = new Vector2(0.37f, 0.12f); barBGRT.anchorMax = new Vector2(0.76f, 0.24f);
        barBGRT.offsetMin = barBGRT.offsetMax = Vector2.zero;
        barBG.AddComponent<Image>().color = new Color(0.85f, 0.83f, 0.78f);
        var barFill = new GameObject("BarFill"); barFill.transform.SetParent(barBG.transform, false);
        var barFillRT = barFill.AddComponent<RectTransform>();
        barFillRT.anchorMin = Vector2.zero; barFillRT.anchorMax = Vector2.one;
        barFillRT.offsetMin = new Vector2(3, 3); barFillRT.offsetMax = new Vector2(-3, -3);
        var fillImg = barFill.AddComponent<Image>();
        fillImg.color = new Color(0.36f, 0.76f, 0.25f);
        fillImg.type = Image.Type.Filled;
        fillImg.fillMethod = Image.FillMethod.Horizontal;
        fillImg.fillAmount = 0f;

        var cardSO = new SerializedObject(cardComp);
        cardSO.FindProperty("_background").objectReferenceValue      = cardImg;
        cardSO.FindProperty("_titleText").objectReferenceValue       = titleTMP;
        cardSO.FindProperty("_descriptionText").objectReferenceValue = descTMP;
        cardSO.FindProperty("_progressText").objectReferenceValue    = progTMP;
        cardSO.FindProperty("_progressFill").objectReferenceValue    = fillImg;
        cardSO.FindProperty("_playButton").objectReferenceValue      = cardBtn;
        cardSO.ApplyModifiedProperties();

        var so = new SerializedObject(ctrl);
        so.FindProperty("_gradeTabBar").objectReferenceValue     = tabBarRT;
        so.FindProperty("_gradeTabPrefab").objectReferenceValue  = tabPrefab;
        so.FindProperty("_topicGrid").objectReferenceValue       = gridRT;
        so.FindProperty("_topicCardPrefab").objectReferenceValue = cardPrefab;
        so.FindProperty("_backButton").objectReferenceValue      = backBtn;
        so.ApplyModifiedProperties();

        tabPrefab.SetActive(false);
        cardPrefab.SetActive(false);
    }

    // ─── Screen: UnitMap ──────────────────────────────────────────────

    static void BuildUnitMapScreen(GameObject root) {
        var ctrl = root.AddComponent<UnitMapController>();
        MakePanel(root.transform, "Background", new Color(0.05f, 0.1f, 0.2f));

        // Header anchored to the top edge so it survives any aspect ratio.
        var headerTMP = MakeText(root.transform, "Choose a World!", 52, Vector2.zero, new Vector2(800, 100));
        headerTMP.color = Color.white;
        var headerRT = headerTMP.rectTransform;
        headerRT.anchorMin = headerRT.anchorMax = new Vector2(0.5f, 1f);
        headerRT.anchoredPosition = new Vector2(0, -70);

        var backBtn = MakeButton(root.transform, "< Back", new Vector2(200, 80), Vector2.zero);
        backBtn.GetComponent<Image>().color = new Color(0.35f, 0.35f, 0.45f);
        var backRT = (RectTransform)backBtn.transform;
        backRT.anchorMin = backRT.anchorMax = new Vector2(0f, 1f);
        backRT.anchoredPosition = new Vector2(130, -70);

        var scrollGO = new GameObject("ScrollView"); scrollGO.transform.SetParent(root.transform, false);
        var scrollRT = scrollGO.AddComponent<RectTransform>();
        scrollRT.anchorMin = new Vector2(0.05f, 0.05f); scrollRT.anchorMax = new Vector2(0.95f, 0.88f);
        scrollRT.offsetMin = scrollRT.offsetMax = Vector2.zero;
        scrollGO.AddComponent<Image>().color = new Color(0, 0, 0, 0);
        var sr = scrollGO.AddComponent<ScrollRect>(); sr.horizontal = false;

        var vpGO = new GameObject("Viewport"); vpGO.transform.SetParent(scrollGO.transform, false);
        var vpRT = vpGO.AddComponent<RectTransform>();
        vpRT.anchorMin = Vector2.zero; vpRT.anchorMax = Vector2.one;
        vpRT.offsetMin = vpRT.offsetMax = Vector2.zero;
        // RectMask2D instead of Mask+Image: a zero-alpha mask graphic gets its
        // mesh culled (cullTransparentMesh), which clips all children to nothing.
        vpGO.AddComponent<RectMask2D>();

        var cGO = new GameObject("Content"); cGO.transform.SetParent(vpGO.transform, false);
        var cRT = cGO.AddComponent<RectTransform>();
        cRT.anchorMin = new Vector2(0, 1); cRT.anchorMax = new Vector2(1, 1);
        cRT.pivot = new Vector2(0.5f, 1); cRT.offsetMin = cRT.offsetMax = Vector2.zero;
        var vlg = cGO.AddComponent<VerticalLayoutGroup>();
        vlg.spacing = 20; vlg.padding = new RectOffset(20, 20, 20, 20);
        vlg.childAlignment = TextAnchor.UpperCenter;
        // Explicit: the list controls card widths (full-width rows), cards own their height.
        vlg.childControlWidth = true;  vlg.childControlHeight = false;
        vlg.childForceExpandWidth = true; vlg.childForceExpandHeight = false;
        cGO.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        sr.content = cRT; sr.viewport = vpRT;

        // Unit card prefab — non-zero fallback size + flexible width for the layout.
        var cardPrefab = MakeDisabled(root.transform, "UnitCardPrefab", new Vector2(900, 150));
        var cardLE  = cardPrefab.AddComponent<LayoutElement>();
        cardLE.minHeight = 150; cardLE.preferredHeight = 150;
        cardLE.flexibleWidth = 1;
        var cardImg = cardPrefab.AddComponent<Image>(); cardImg.color = Color.white;
        var cardComp = cardPrefab.AddComponent<UnitCard>();
        var cardBtn  = cardPrefab.AddComponent<Button>(); cardBtn.targetGraphic = cardImg;

        var titleGO = new GameObject("Title"); titleGO.transform.SetParent(cardPrefab.transform, false);
        var titleRT = titleGO.AddComponent<RectTransform>();
        titleRT.anchorMin = new Vector2(0.04f, 0.5f); titleRT.anchorMax = new Vector2(0.75f, 0.95f);
        titleRT.offsetMin = titleRT.offsetMax = Vector2.zero;
        var titleTMP = titleGO.AddComponent<TextMeshProUGUI>();
        titleTMP.text = "Unit"; titleTMP.fontSize = 40; titleTMP.fontStyle = FontStyles.Bold;
        titleTMP.alignment = TextAlignmentOptions.MidlineLeft; titleTMP.color = new Color(0.1f, 0.12f, 0.2f);

        var starsGO = new GameObject("Stars"); starsGO.transform.SetParent(cardPrefab.transform, false);
        var starsRT = starsGO.AddComponent<RectTransform>();
        starsRT.anchorMin = new Vector2(0.04f, 0.08f); starsRT.anchorMax = new Vector2(0.6f, 0.48f);
        starsRT.offsetMin = starsRT.offsetMax = Vector2.zero;
        var starsTMP = starsGO.AddComponent<TextMeshProUGUI>();
        starsTMP.text = "Stars: 0"; starsTMP.fontSize = 30;
        starsTMP.alignment = TextAlignmentOptions.MidlineLeft; starsTMP.color = new Color(0.55f, 0.42f, 0.05f);

        var lockGO = new GameObject("LockIcon"); lockGO.transform.SetParent(cardPrefab.transform, false);
        var lockRT = lockGO.AddComponent<RectTransform>();
        lockRT.anchorMin = new Vector2(0.85f, 0.3f); lockRT.anchorMax = new Vector2(0.96f, 0.7f);
        lockRT.offsetMin = lockRT.offsetMax = Vector2.zero;
        var lockImg = lockGO.AddComponent<Image>(); lockImg.color = new Color(0.35f, 0.35f, 0.35f);

        var cardSO = new SerializedObject(cardComp);
        cardSO.FindProperty("_titleText").objectReferenceValue  = titleTMP;
        cardSO.FindProperty("_starsText").objectReferenceValue  = starsTMP;
        cardSO.FindProperty("_lockIcon").objectReferenceValue   = lockImg;
        cardSO.FindProperty("_button").objectReferenceValue     = cardBtn;
        cardSO.FindProperty("_background").objectReferenceValue = cardImg;
        cardSO.ApplyModifiedProperties();

        // Activity list overlay
        var panelGO = new GameObject("ActivityListPanel"); panelGO.transform.SetParent(root.transform, false);
        var panelComp = panelGO.AddComponent<ActivityListPanel>();
        var panelRT = panelGO.AddComponent<RectTransform>();
        panelRT.anchorMin = Vector2.zero; panelRT.anchorMax = Vector2.one;
        panelRT.offsetMin = panelRT.offsetMax = Vector2.zero;
        panelGO.AddComponent<Image>().color = new Color(0, 0, 0, 0.85f);

        var unitTitleTMP = MakeText(panelGO.transform, "Unit", 48, Vector2.zero, new Vector2(800, 90));
        unitTitleTMP.color = Color.white;
        var unitTitleRT = unitTitleTMP.rectTransform;
        unitTitleRT.anchorMin = unitTitleRT.anchorMax = new Vector2(0.5f, 1f);
        unitTitleRT.anchoredPosition = new Vector2(0, -80);
        var closeBtn = MakeButton(panelGO.transform, "X", new Vector2(90, 90), Vector2.zero);
        closeBtn.GetComponent<Image>().color = new Color(0.7f, 0.25f, 0.25f);
        var closeRT = (RectTransform)closeBtn.transform;
        closeRT.anchorMin = closeRT.anchorMax = new Vector2(1f, 1f);
        closeRT.anchoredPosition = new Vector2(-80, -80);

        var aScrollGO = new GameObject("ActivityScroll"); aScrollGO.transform.SetParent(panelGO.transform, false);
        var aScrollRT = aScrollGO.AddComponent<RectTransform>();
        aScrollRT.anchorMin = new Vector2(0.05f, 0.04f); aScrollRT.anchorMax = new Vector2(0.95f, 0.82f);
        aScrollRT.offsetMin = aScrollRT.offsetMax = Vector2.zero;
        aScrollGO.AddComponent<Image>().color = new Color(0, 0, 0, 0);
        var aSR = aScrollGO.AddComponent<ScrollRect>(); aSR.horizontal = false;

        var aVpGO = new GameObject("Viewport"); aVpGO.transform.SetParent(aScrollGO.transform, false);
        var aVpRT = aVpGO.AddComponent<RectTransform>();
        aVpRT.anchorMin = Vector2.zero; aVpRT.anchorMax = Vector2.one;
        aVpRT.offsetMin = aVpRT.offsetMax = Vector2.zero;
        aVpGO.AddComponent<RectMask2D>();

        var aGridGO = new GameObject("ActivityGrid"); aGridGO.transform.SetParent(aVpGO.transform, false);
        var aGridRT = aGridGO.AddComponent<RectTransform>();
        aGridRT.anchorMin = new Vector2(0, 1); aGridRT.anchorMax = new Vector2(1, 1);
        aGridRT.pivot = new Vector2(0.5f, 1); aGridRT.offsetMin = aGridRT.offsetMax = Vector2.zero;
        var aGLG = aGridGO.AddComponent<GridLayoutGroup>();
        aGLG.cellSize = new Vector2(470, 130); aGLG.spacing = new Vector2(20, 20);
        aGLG.padding = new RectOffset(10, 10, 10, 10);
        aGLG.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        aGLG.constraintCount = 2; aGLG.childAlignment = TextAnchor.UpperCenter;
        aGridGO.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        aSR.content = aGridRT; aSR.viewport = aVpRT;

        // Activity button prefab (has a "StarsText" child — looked up by name)
        var actPrefab = MakeDisabled(root.transform, "ActivityButtonPrefab", new Vector2(470, 130));
        actPrefab.AddComponent<Image>().color = new Color(0.2f, 0.3f, 0.5f);
        actPrefab.AddComponent<Button>();
        var actLblGO = new GameObject("Label"); actLblGO.transform.SetParent(actPrefab.transform, false);
        var actLblRT = actLblGO.AddComponent<RectTransform>();
        actLblRT.anchorMin = new Vector2(0.04f, 0.4f); actLblRT.anchorMax = new Vector2(0.96f, 0.95f);
        actLblRT.offsetMin = actLblRT.offsetMax = Vector2.zero;
        var actLblTMP = actLblGO.AddComponent<TextMeshProUGUI>();
        actLblTMP.text = "Activity"; actLblTMP.fontSize = 28;
        actLblTMP.alignment = TextAlignmentOptions.Center; actLblTMP.color = Color.white;
        var actStarsGO = new GameObject("StarsText"); actStarsGO.transform.SetParent(actPrefab.transform, false);
        var actStarsRT = actStarsGO.AddComponent<RectTransform>();
        actStarsRT.anchorMin = new Vector2(0.04f, 0.05f); actStarsRT.anchorMax = new Vector2(0.96f, 0.38f);
        actStarsRT.offsetMin = actStarsRT.offsetMax = Vector2.zero;
        var actStarsTMP = actStarsGO.AddComponent<TextMeshProUGUI>();
        actStarsTMP.text = "0/3 stars"; actStarsTMP.fontSize = 22;
        actStarsTMP.alignment = TextAlignmentOptions.Center; actStarsTMP.color = new Color(1f, 0.85f, 0.2f);

        var pSO = new SerializedObject(panelComp);
        pSO.FindProperty("_panel").objectReferenceValue                = panelGO;
        pSO.FindProperty("_activityGrid").objectReferenceValue         = aGridRT;
        pSO.FindProperty("_activityButtonPrefab").objectReferenceValue = actPrefab;
        pSO.FindProperty("_unitTitleText").objectReferenceValue        = unitTitleTMP;
        pSO.FindProperty("_closeButton").objectReferenceValue          = closeBtn;
        pSO.ApplyModifiedProperties();

        var so = new SerializedObject(ctrl);
        so.FindProperty("_unitListContainer").objectReferenceValue = cRT;
        so.FindProperty("_unitCardPrefab").objectReferenceValue    = cardPrefab;
        so.FindProperty("_backButton").objectReferenceValue        = backBtn;
        so.ApplyModifiedProperties();

        cardPrefab.SetActive(false);
        actPrefab.SetActive(false);
        panelGO.SetActive(false);
    }

    // ─── Screen: Game ─────────────────────────────────────────────────

    static void BuildGameScreen(GameObject root) {
        var ctrl = root.AddComponent<GameScreenController>();
        MakePanel(root.transform, "Background", new Color(0.1f, 0.1f, 0.15f));

        var tplGO = new GameObject("TemplateParent"); tplGO.transform.SetParent(root.transform, false);
        var tplRT = tplGO.AddComponent<RectTransform>();
        tplRT.anchorMin = Vector2.zero; tplRT.anchorMax = Vector2.one;
        tplRT.offsetMin = tplRT.offsetMax = Vector2.zero;

        var hudGO = new GameObject("HUD"); hudGO.transform.SetParent(root.transform, false);
        var hud   = hudGO.AddComponent<HUD>();
        var hudRT = hudGO.AddComponent<RectTransform>();
        hudRT.anchorMin = new Vector2(0, 0.88f); hudRT.anchorMax = Vector2.one;
        hudRT.offsetMin = hudRT.offsetMax = Vector2.zero;
        hudGO.AddComponent<Image>().color = new Color(0, 0, 0, 0.5f);
        var unitNameTxt = MakeText(hudGO.transform, "Unit Name", 32, new Vector2(-300, 0), new Vector2(400, 60));
        var progressSlider = new GameObject("ProgressBar"); progressSlider.transform.SetParent(hudGO.transform, false);
        var sliderRT = progressSlider.AddComponent<RectTransform>();
        sliderRT.anchoredPosition = Vector2.zero; sliderRT.sizeDelta = new Vector2(300, 20);
        progressSlider.AddComponent<Slider>();
        var homeBtn  = MakeButton(hudGO.transform, "Home", new Vector2(100, 60), new Vector2(480, 0));
        var starsTxt = MakeText(hudGO.transform, "* 0", 28, new Vector2(300, 0), new Vector2(150, 60));
        var hudSO = new SerializedObject(hud);
        hudSO.FindProperty("_unitNameText").objectReferenceValue  = unitNameTxt;
        hudSO.FindProperty("_progressBar").objectReferenceValue   = progressSlider.GetComponent<Slider>();
        hudSO.FindProperty("_homeButton").objectReferenceValue    = homeBtn;
        hudSO.FindProperty("_starCountText").objectReferenceValue = starsTxt;
        hudSO.ApplyModifiedProperties();

        var rewardGO = new GameObject("StarRewardUI"); rewardGO.transform.SetParent(root.transform, false);
        var rewardUI = rewardGO.AddComponent<StarRewardUI>();
        var rewardRT = rewardGO.AddComponent<RectTransform>();
        rewardRT.anchorMin = Vector2.zero; rewardRT.anchorMax = Vector2.one;
        rewardRT.offsetMin = rewardRT.offsetMax = Vector2.zero;
        rewardGO.AddComponent<Image>().color = new Color(0, 0, 0, 0.7f);
        var congratsGO = new GameObject("CongratsText"); congratsGO.transform.SetParent(rewardGO.transform, false);
        var congratsRT = congratsGO.AddComponent<RectTransform>();
        congratsRT.anchoredPosition = new Vector2(0, 350); congratsRT.sizeDelta = new Vector2(800, 140);
        var congratsTMP = congratsGO.AddComponent<TextMeshProUGUI>();
        congratsTMP.text = "Great job!"; congratsTMP.fontSize = 80;
        congratsTMP.alignment = TextAlignmentOptions.Center; congratsTMP.color = Color.white;

        var starImages = new Image[3];
        for (int i = 0; i < 3; i++) {
            var sGO = new GameObject($"Star_{i}"); sGO.transform.SetParent(rewardGO.transform, false);
            var sRT = sGO.AddComponent<RectTransform>();
            sRT.anchoredPosition = new Vector2((i - 1) * 160f, 150); sRT.sizeDelta = new Vector2(140, 140);
            starImages[i] = sGO.AddComponent<Image>(); starImages[i].color = new Color(0.35f, 0.35f, 0.35f);
        }

        var nextBtn  = MakeButton(rewardGO.transform, "Next!", new Vector2(360, 110), new Vector2(0, -80));
        var rewardSO = new SerializedObject(rewardUI);
        rewardSO.FindProperty("_panel").objectReferenceValue        = rewardGO;
        rewardSO.FindProperty("_nextButton").objectReferenceValue   = nextBtn;
        rewardSO.FindProperty("_congratsText").objectReferenceValue = congratsTMP;
        var starsProp = rewardSO.FindProperty("_stars");
        starsProp.arraySize = 3;
        for (int i = 0; i < 3; i++)
            starsProp.GetArrayElementAtIndex(i).objectReferenceValue = starImages[i];
        rewardSO.ApplyModifiedProperties();

        var so = new SerializedObject(ctrl);
        so.FindProperty("_templateParent").objectReferenceValue = tplRT;
        so.ApplyModifiedProperties();

        rewardGO.SetActive(false);
    }

    // ─── Build Settings ───────────────────────────────────────────────

    [MenuItem("Little Math Stars/Setup/7. Add Scenes to Build Settings")]
    public static void AddScenesToBuildSettings() {
        EditorBuildSettings.scenes = new[] {
            new EditorBuildSettingsScene(SCENES_PATH + "/Main.unity", true),
        };

        // Landscape-only app.
        PlayerSettings.defaultInterfaceOrientation      = UIOrientation.LandscapeLeft;
        PlayerSettings.allowedAutorotateToLandscapeLeft  = true;
        PlayerSettings.allowedAutorotateToLandscapeRight = true;
        PlayerSettings.allowedAutorotateToPortrait           = false;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;

        Debug.Log("[LittleMathsSetup] Build settings: Main.unity, landscape-only orientation.");
    }

    // ─── Template Prefab Menu ─────────────────────────────────────────

    [MenuItem("Little Math Stars/Setup/8. Create Template Prefabs")]
    public static void CreateTemplatePrefabs() => BuildTemplatePrefabs(false);

    [MenuItem("Little Math Stars/Setup/8b. Force Rebuild All Template Prefabs")]
    public static void ForceRebuildTemplatePrefabs() => BuildTemplatePrefabs(true);

    static void BuildTemplatePrefabs(bool force) {
        EnsureFolders();
        DoBuildTemplate("NUMBER_INTRO",          typeof(NumberIntroTemplate),        BuildNumberIntro,        force);
        DoBuildTemplate("COUNT_AND_TAP",         typeof(CountAndTapTemplate),        BuildCountAndTap,        force);
        DoBuildTemplate("MATCH_NUMBER_TO_GROUP", typeof(MatchNumberToGroupTemplate), BuildMatchNumberToGroup, force);
        DoBuildTemplate("COMPARE_GROUPS",        typeof(CompareGroupsTemplate),      BuildCompareGroups,      force);
        DoBuildTemplate("QUIZ_MULTIPLE_CHOICE",  typeof(QuizMultipleChoiceTemplate), BuildQuizMultipleChoice, force);
        DoBuildTemplate("DRAG_TO_COUNT",         typeof(DragToCountTemplate),        BuildDragToCount,        force);
        DoBuildTemplate("NUMBER_ORDER",          typeof(NumberOrderTemplate),        BuildNumberOrder,        force);
        DoBuildTemplate("FILL_IN_THE_BLANK",     typeof(FillInTheBlankTemplate),     BuildFillInTheBlank,     force);
        DoBuildTemplate("SHAPE_INTRO",           typeof(ShapeIntroTemplate),         BuildShapeIntro,         force);
        DoBuildTemplate("IDENTIFY_SHAPE",        typeof(IdentifyShapeTemplate),      BuildIdentifyShape,      force);
        DoBuildTemplate("SORT_AND_CLASSIFY",     typeof(SortAndClassifyTemplate),    BuildSortAndClassify,    force);
        DoBuildTemplate("ADDITION_VISUAL",       typeof(AdditionVisualTemplate),     BuildAdditionVisual,     force);
        DoBuildTemplate("NUMBER_LINE",           typeof(NumberLineTemplate),         BuildNumberLine,         force);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[LittleMathsSetup] All 14 template prefabs built.");
    }

    static void DoBuildTemplate(string name, System.Type scriptType,
                                System.Action<GameObject> builder, bool force) {
        string path     = PREFABS_TPL + "/Template_" + name + ".prefab";
        var    existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (!force && existing != null
                   && existing.GetComponent(scriptType) != null
                   && existing.transform.childCount > 0) {
            Debug.Log($"[LittleMathsSetup] Skip {name} — already configured. Use '8b' to force rebuild.");
            return;
        }
        if (existing != null) { AssetDatabase.DeleteAsset(path); AssetDatabase.Refresh(); }
        var root = new GameObject("Template_" + name);
        var rt   = root.AddComponent<RectTransform>();
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        builder(root);
        PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
        Debug.Log($"[LittleMathsSetup] Built: Template_{name}");
    }

    // ─── Template Builders ────────────────────────────────────────────

    static void BuildNumberIntro(GameObject root) {
        root.AddComponent<Image>().color = BG_COLOR;
        var s = root.AddComponent<NumberIntroTemplate>();

        var numTxt = MakeTMPRect(root.transform, "NumberText", "0", 120,
                                 new Vector2(0.1f, 0.72f), new Vector2(0.9f, 0.88f));
        numTxt.color = new Color(1f, 0.85f, 0.2f);

        var wordTxt = MakeTMPRect(root.transform, "WordText", "zero", 52,
                                  new Vector2(0.1f, 0.62f), new Vector2(0.9f, 0.72f));

        var charImg = MakeImageRect(root.transform, "CharacterImage", new Color(1, 1, 1, 0),
                                    new Vector2(0.25f, 0.38f), new Vector2(0.75f, 0.62f));
        charImg.preserveAspect = true;

        var objRT = MakeAnchorRect(root.transform, "ObjectsContainer",
                                   new Vector2(0.05f, 0.22f), new Vector2(0.95f, 0.38f));
        var hlg = objRT.gameObject.AddComponent<HorizontalLayoutGroup>();
        hlg.spacing = 20; hlg.childAlignment = TextAnchor.MiddleCenter;
        hlg.childForceExpandWidth = false; hlg.childForceExpandHeight = false;

        var objItem = MakeDisabled(root.transform, "ObjectPrefab", new Vector2(80, 80));
        objItem.AddComponent<Image>().color = Color.white;

        var funTxt = MakeTMPRect(root.transform, "FunFactText", "Fun fact!", 30,
                                 new Vector2(0.05f, 0.1f), new Vector2(0.95f, 0.22f));
        funTxt.color = new Color(0.8f, 0.8f, 1f);

        var contBtn = MakeBtnRect(root.transform, "ContinueButton", "Continue!",
                                  new Vector2(0.2f, 0.01f), new Vector2(0.8f, 0.1f));

        var so = new SerializedObject(s);
        so.FindProperty("_numberText").objectReferenceValue       = numTxt;
        so.FindProperty("_wordText").objectReferenceValue         = wordTxt;
        so.FindProperty("_funFactText").objectReferenceValue      = funTxt;
        so.FindProperty("_characterImage").objectReferenceValue   = charImg;
        so.FindProperty("_objectsContainer").objectReferenceValue = objRT;
        so.FindProperty("_objectPrefab").objectReferenceValue     = objItem;
        so.FindProperty("_continueButton").objectReferenceValue   = contBtn;
        so.ApplyModifiedProperties();
        objItem.SetActive(false);
    }

    static void BuildCountAndTap(GameObject root) {
        root.AddComponent<Image>().color = BG_COLOR;
        var s = root.AddComponent<CountAndTapTemplate>();

        var qTxt = MakeTMPRect(root.transform, "QuestionText", "Tap the correct items!", 46,
                               new Vector2(0.05f, 0.88f), new Vector2(0.95f, 0.98f));

        var gridRT = MakeAnchorRect(root.transform, "Grid",
                                    new Vector2(0.03f, 0.25f), new Vector2(0.97f, 0.88f));
        var glg = gridRT.gameObject.AddComponent<GridLayoutGroup>();
        glg.cellSize = new Vector2(160, 160); glg.spacing = new Vector2(20, 20);
        glg.childAlignment = TextAnchor.MiddleCenter;
        glg.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        glg.constraintCount = 3;

        var tapItem = MakeDisabled(root.transform, "TapCardPrefab", new Vector2(160, 160));
        tapItem.AddComponent<Image>().color = PANEL_CLR;
        tapItem.AddComponent<TapCard>();
        var glowGO = new GameObject("GlowRing"); glowGO.transform.SetParent(tapItem.transform, false);
        var glowRT = glowGO.AddComponent<RectTransform>();
        glowRT.anchorMin = Vector2.zero; glowRT.anchorMax = Vector2.one;
        glowRT.offsetMin = glowRT.offsetMax = Vector2.zero;
        glowGO.AddComponent<Image>().color = new Color(1f, 1f, 0f, 0f);

        var feedTxt = MakeTMPRect(root.transform, "FeedbackText", "", 38,
                                  new Vector2(0.05f, 0.14f), new Vector2(0.95f, 0.24f));
        feedTxt.color = new Color(1f, 0.9f, 0.3f);

        var checkBtn = MakeBtnRect(root.transform, "CheckButton", "Check!",
                                   new Vector2(0.2f, 0.02f), new Vector2(0.8f, 0.13f));

        var so = new SerializedObject(s);
        so.FindProperty("_questionText").objectReferenceValue  = qTxt;
        so.FindProperty("_grid").objectReferenceValue          = glg;
        so.FindProperty("_tapCardPrefab").objectReferenceValue = tapItem;
        so.FindProperty("_checkButton").objectReferenceValue   = checkBtn;
        so.FindProperty("_feedbackText").objectReferenceValue  = feedTxt;
        so.ApplyModifiedProperties();
        tapItem.SetActive(false);
    }

    static void BuildMatchNumberToGroup(GameObject root) {
        root.AddComponent<Image>().color = BG_COLOR;
        var s = root.AddComponent<MatchNumberToGroupTemplate>();

        var qTxt = MakeTMPRect(root.transform, "QuestionText", "Match each number to its group", 42,
                               new Vector2(0.05f, 0.88f), new Vector2(0.95f, 0.98f));

        var numColRT = MakeAnchorRect(root.transform, "NumbersColumn",
                                      new Vector2(0.03f, 0.15f), new Vector2(0.45f, 0.88f));
        numColRT.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0);
        var numVLG = numColRT.gameObject.AddComponent<VerticalLayoutGroup>();
        numVLG.spacing = 15; numVLG.childAlignment = TextAnchor.UpperCenter;
        numVLG.childForceExpandWidth = true; numVLG.childForceExpandHeight = false;

        var grpColRT = MakeAnchorRect(root.transform, "GroupsColumn",
                                      new Vector2(0.55f, 0.15f), new Vector2(0.97f, 0.88f));
        grpColRT.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0);
        var grpVLG = grpColRT.gameObject.AddComponent<VerticalLayoutGroup>();
        grpVLG.spacing = 15; grpVLG.childAlignment = TextAnchor.UpperCenter;
        grpVLG.childForceExpandWidth = true; grpVLG.childForceExpandHeight = false;

        // Draggable number prefab
        var dragNum = MakeDisabled(root.transform, "DraggableNumberPrefab", new Vector2(140, 100));
        dragNum.AddComponent<Image>().color = BTN_COLOR;
        dragNum.AddComponent<CanvasGroup>();
        var dLbl = new GameObject("Label"); dLbl.transform.SetParent(dragNum.transform, false);
        var dRT  = dLbl.AddComponent<RectTransform>();
        dRT.anchorMin = Vector2.zero; dRT.anchorMax = Vector2.one;
        dRT.offsetMin = dRT.offsetMax = Vector2.zero;
        var dTMP = dLbl.AddComponent<TextMeshProUGUI>();
        dTMP.text = "0"; dTMP.fontSize = 56; dTMP.color = Color.white;
        dTMP.alignment = TextAlignmentOptions.Center;

        // Group drop zone prefab
        var dropZone = MakeDisabled(root.transform, "GroupDropZonePrefab", new Vector2(200, 120));
        dropZone.AddComponent<Image>().color = ZONE_COLOR;
        var dzGLG = dropZone.AddComponent<GridLayoutGroup>();
        dzGLG.cellSize = new Vector2(55, 55); dzGLG.spacing = new Vector2(5, 5);
        dzGLG.childAlignment = TextAnchor.MiddleCenter;

        var so = new SerializedObject(s);
        so.FindProperty("_questionText").objectReferenceValue          = qTxt;
        so.FindProperty("_numbersColumn").objectReferenceValue         = numColRT;
        so.FindProperty("_groupsColumn").objectReferenceValue          = grpColRT;
        so.FindProperty("_draggableNumberPrefab").objectReferenceValue = dragNum;
        so.FindProperty("_groupDropZonePrefab").objectReferenceValue   = dropZone;
        so.ApplyModifiedProperties();
        dragNum.SetActive(false);
        dropZone.SetActive(false);
    }

    static void BuildCompareGroups(GameObject root) {
        root.AddComponent<Image>().color = BG_COLOR;
        var s = root.AddComponent<CompareGroupsTemplate>();

        var qTxt = MakeTMPRect(root.transform, "QuestionText", "Which group has more?", 46,
                               new Vector2(0.05f, 0.88f), new Vector2(0.95f, 0.98f));

        var aRT = MakeAnchorRect(root.transform, "PanelA",
                                 new Vector2(0.02f, 0.25f), new Vector2(0.47f, 0.87f));
        var panelA = SetupGroupPanel(aRT.gameObject);

        var bRT = MakeAnchorRect(root.transform, "PanelB",
                                 new Vector2(0.53f, 0.25f), new Vector2(0.98f, 0.87f));
        var panelB = SetupGroupPanel(bRT.gameObject);

        var so = new SerializedObject(s);
        so.FindProperty("_questionText").objectReferenceValue = qTxt;
        so.FindProperty("_panelA").objectReferenceValue       = panelA;
        so.FindProperty("_panelB").objectReferenceValue       = panelB;
        so.ApplyModifiedProperties();
    }

    static GroupPanel SetupGroupPanel(GameObject go) {
        go.AddComponent<Image>().color = PANEL_CLR;
        var panel = go.AddComponent<GroupPanel>();

        var gridRT = MakeAnchorRect(go.transform, "Grid",
                                    new Vector2(0.05f, 0.3f), new Vector2(0.95f, 0.95f));
        var glg = gridRT.gameObject.AddComponent<GridLayoutGroup>();
        glg.cellSize = new Vector2(70, 70); glg.spacing = new Vector2(8, 8);
        glg.childAlignment = TextAnchor.MiddleCenter;

        var itemGO = MakeDisabled(go.transform, "ItemPrefab", new Vector2(70, 70));
        itemGO.AddComponent<Image>().color = Color.white;

        var cntRT  = MakeAnchorRect(go.transform, "CountLabel",
                                    new Vector2(0.1f, 0.02f), new Vector2(0.9f, 0.3f));
        var cntTMP = cntRT.gameObject.AddComponent<TextMeshProUGUI>();
        cntTMP.text = "0"; cntTMP.fontSize = 56;
        cntTMP.alignment = TextAlignmentOptions.Center; cntTMP.color = Color.white;

        var btnRT  = MakeAnchorRect(go.transform, "TapButton", Vector2.zero, Vector2.one);
        var btnImg = btnRT.gameObject.AddComponent<Image>(); btnImg.color = new Color(0, 0, 0, 0);
        var btn    = btnRT.gameObject.AddComponent<Button>(); btn.targetGraphic = btnImg;

        var pSO = new SerializedObject(panel);
        pSO.FindProperty("_grid").objectReferenceValue       = glg;
        pSO.FindProperty("_itemPrefab").objectReferenceValue = itemGO;
        pSO.FindProperty("_countLabel").objectReferenceValue = cntTMP;
        pSO.FindProperty("_tapButton").objectReferenceValue  = btn;
        pSO.ApplyModifiedProperties();
        itemGO.SetActive(false);
        return panel;
    }

    static void BuildQuizMultipleChoice(GameObject root) {
        root.AddComponent<Image>().color = BG_COLOR;
        var s = root.AddComponent<QuizMultipleChoiceTemplate>();

        var qTxt = MakeTMPRect(root.transform, "QuestionText", "Question", 46,
                               new Vector2(0.05f, 0.82f), new Vector2(0.95f, 0.98f));

        var spRT = MakeAnchorRect(root.transform, "SpritesRow",
                                  new Vector2(0.1f, 0.62f), new Vector2(0.9f, 0.82f));
        spRT.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0);
        var spHLG = spRT.gameObject.AddComponent<HorizontalLayoutGroup>();
        spHLG.spacing = 20; spHLG.childAlignment = TextAnchor.MiddleCenter;
        spHLG.childForceExpandWidth = false; spHLG.childForceExpandHeight = false;
        var spItem = MakeDisabled(root.transform, "SpriteItemPrefab", new Vector2(120, 120));
        spItem.AddComponent<Image>().color = Color.white;

        var optRT = MakeAnchorRect(root.transform, "OptionsGrid",
                                   new Vector2(0.05f, 0.22f), new Vector2(0.95f, 0.62f));
        var optGLG = optRT.gameObject.AddComponent<GridLayoutGroup>();
        optGLG.cellSize = new Vector2(460, 130); optGLG.spacing = new Vector2(20, 20);
        optGLG.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        optGLG.constraintCount = 2; optGLG.childAlignment = TextAnchor.MiddleCenter;

        var optBtns = new Button[4];
        var optTxts = new TextMeshProUGUI[4];
        for (int i = 0; i < 4; i++) {
            var bGO = new GameObject($"Option{i}"); bGO.transform.SetParent(optRT, false);
            bGO.AddComponent<RectTransform>();
            var bImg = bGO.AddComponent<Image>(); bImg.color = PANEL_CLR;
            optBtns[i] = bGO.AddComponent<Button>();
            var lGO = new GameObject("Label"); lGO.transform.SetParent(bGO.transform, false);
            var lRT = lGO.AddComponent<RectTransform>();
            lRT.anchorMin = Vector2.zero; lRT.anchorMax = Vector2.one;
            lRT.offsetMin = lRT.offsetMax = Vector2.zero;
            optTxts[i] = lGO.AddComponent<TextMeshProUGUI>();
            optTxts[i].text = $"Option {i}"; optTxts[i].fontSize = 40;
            optTxts[i].alignment = TextAlignmentOptions.Center; optTxts[i].color = Color.white;
        }

        var dotsRT  = MakeAnchorRect(root.transform, "ProgressDots",
                                     new Vector2(0.2f, 0.14f), new Vector2(0.8f, 0.21f));
        var dotsHLG = dotsRT.gameObject.AddComponent<HorizontalLayoutGroup>();
        dotsHLG.spacing = 12; dotsHLG.childAlignment = TextAnchor.MiddleCenter;
        dotsHLG.childForceExpandWidth = false; dotsHLG.childForceExpandHeight = false;
        var dots = new GameObject[5];
        for (int i = 0; i < 5; i++) {
            var dGO = new GameObject($"Dot{i}"); dGO.transform.SetParent(dotsRT, false);
            var dRT = dGO.AddComponent<RectTransform>(); dRT.sizeDelta = new Vector2(24, 24);
            dGO.AddComponent<Image>().color = new Color(0.6f, 0.6f, 0.6f);
            dots[i] = dGO;
        }

        var so = new SerializedObject(s);
        so.FindProperty("_questionText").objectReferenceValue   = qTxt;
        so.FindProperty("_spritesRow").objectReferenceValue     = spRT;
        so.FindProperty("_spriteItemPrefab").objectReferenceValue  = spItem;
        var bp = so.FindProperty("_optionButtons"); bp.arraySize = 4;
        var tp = so.FindProperty("_optionTexts");  tp.arraySize = 4;
        var dp = so.FindProperty("_progressDots"); dp.arraySize = 5;
        for (int i = 0; i < 4; i++) {
            bp.GetArrayElementAtIndex(i).objectReferenceValue = optBtns[i];
            tp.GetArrayElementAtIndex(i).objectReferenceValue = optTxts[i];
        }
        for (int i = 0; i < 5; i++)
            dp.GetArrayElementAtIndex(i).objectReferenceValue = dots[i];
        so.ApplyModifiedProperties();
        spItem.SetActive(false);
    }

    static void BuildDragToCount(GameObject root) {
        root.AddComponent<Image>().color = BG_COLOR;
        var s = root.AddComponent<DragToCountTemplate>();

        var qTxt = MakeTMPRect(root.transform, "QuestionText", "Drag items into the box!", 46,
                               new Vector2(0.05f, 0.88f), new Vector2(0.95f, 0.98f));

        var cntTxt = MakeTMPRect(root.transform, "CounterText", "0 / ?", 38,
                                 new Vector2(0.2f, 0.8f), new Vector2(0.8f, 0.88f));
        cntTxt.color = new Color(1f, 0.85f, 0.2f);

        var poolRT = MakeAnchorRect(root.transform, "ItemPool",
                                    new Vector2(0.03f, 0.48f), new Vector2(0.97f, 0.8f));
        poolRT.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0);
        var poolGLG = poolRT.gameObject.AddComponent<GridLayoutGroup>();
        poolGLG.cellSize = new Vector2(120, 120); poolGLG.spacing = new Vector2(15, 15);
        poolGLG.childAlignment = TextAnchor.MiddleCenter;

        var dragItem = MakeDisabled(root.transform, "DraggablePrefab", new Vector2(120, 120));
        dragItem.AddComponent<Image>().color = Color.white;
        dragItem.AddComponent<CanvasGroup>();

        var zoneRT = MakeAnchorRect(root.transform, "TargetZone",
                                    new Vector2(0.1f, 0.22f), new Vector2(0.9f, 0.48f));
        zoneRT.gameObject.AddComponent<Image>().color = ZONE_COLOR;

        var feedTxt = MakeTMPRect(root.transform, "FeedbackText", "", 38,
                                  new Vector2(0.05f, 0.12f), new Vector2(0.95f, 0.22f));
        feedTxt.color = new Color(1f, 0.9f, 0.3f);

        var checkBtn = MakeBtnRect(root.transform, "CheckButton", "Check!",
                                   new Vector2(0.2f, 0.01f), new Vector2(0.8f, 0.12f));

        var so = new SerializedObject(s);
        so.FindProperty("_questionText").objectReferenceValue   = qTxt;
        so.FindProperty("_counterText").objectReferenceValue    = cntTxt;
        so.FindProperty("_itemPool").objectReferenceValue       = poolRT;
        so.FindProperty("_targetZone").objectReferenceValue     = zoneRT;
        so.FindProperty("_draggablePrefab").objectReferenceValue = dragItem;
        so.FindProperty("_feedbackText").objectReferenceValue   = feedTxt;
        so.FindProperty("_checkButton").objectReferenceValue    = checkBtn;
        so.ApplyModifiedProperties();
        dragItem.SetActive(false);
    }

    static void BuildNumberOrder(GameObject root) {
        root.AddComponent<Image>().color = BG_COLOR;
        var s = root.AddComponent<NumberOrderTemplate>();

        var qTxt = MakeTMPRect(root.transform, "QuestionText", "Put them in order!", 46,
                               new Vector2(0.05f, 0.88f), new Vector2(0.95f, 0.98f));

        var stripRT = MakeAnchorRect(root.transform, "OrderStrip",
                                     new Vector2(0.05f, 0.55f), new Vector2(0.95f, 0.75f));
        stripRT.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0);
        var sHLG = stripRT.gameObject.AddComponent<HorizontalLayoutGroup>();
        sHLG.spacing = 20; sHLG.childAlignment = TextAnchor.MiddleCenter;
        sHLG.childForceExpandWidth = false; sHLG.childForceExpandHeight = false;

        var slotItem = MakeDisabled(root.transform, "SlotPrefab", new Vector2(130, 130));
        slotItem.AddComponent<Image>().color = new Color(0.25f, 0.28f, 0.4f);
        var slotLbl = new GameObject("Label"); slotLbl.transform.SetParent(slotItem.transform, false);
        var slotLblRT = slotLbl.AddComponent<RectTransform>();
        slotLblRT.anchorMin = Vector2.zero; slotLblRT.anchorMax = Vector2.one;
        slotLblRT.offsetMin = slotLblRT.offsetMax = Vector2.zero;
        var slotTMP = slotLbl.AddComponent<TextMeshProUGUI>();
        slotTMP.text = "?"; slotTMP.fontSize = 56;
        slotTMP.alignment = TextAlignmentOptions.Center; slotTMP.color = Color.white;

        var poolRT = MakeAnchorRect(root.transform, "CardPool",
                                    new Vector2(0.05f, 0.28f), new Vector2(0.95f, 0.52f));
        poolRT.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0);
        var pHLG = poolRT.gameObject.AddComponent<HorizontalLayoutGroup>();
        pHLG.spacing = 20; pHLG.childAlignment = TextAnchor.MiddleCenter;
        pHLG.childForceExpandWidth = false; pHLG.childForceExpandHeight = false;

        var cardItem = MakeDisabled(root.transform, "NumberCardPrefab", new Vector2(130, 130));
        cardItem.AddComponent<Image>().color = BTN_COLOR;
        cardItem.AddComponent<Button>();
        var cardLbl = new GameObject("Label"); cardLbl.transform.SetParent(cardItem.transform, false);
        var cardLblRT = cardLbl.AddComponent<RectTransform>();
        cardLblRT.anchorMin = Vector2.zero; cardLblRT.anchorMax = Vector2.one;
        cardLblRT.offsetMin = cardLblRT.offsetMax = Vector2.zero;
        var cardTMP = cardLbl.AddComponent<TextMeshProUGUI>();
        cardTMP.text = "0"; cardTMP.fontSize = 56;
        cardTMP.alignment = TextAlignmentOptions.Center; cardTMP.color = Color.white;

        var feedTxt = MakeTMPRect(root.transform, "FeedbackText", "", 36,
                                  new Vector2(0.05f, 0.18f), new Vector2(0.95f, 0.28f));
        feedTxt.color = new Color(1f, 0.9f, 0.3f);

        var so = new SerializedObject(s);
        so.FindProperty("_questionText").objectReferenceValue     = qTxt;
        so.FindProperty("_cardPool").objectReferenceValue         = poolRT;
        so.FindProperty("_orderStrip").objectReferenceValue       = stripRT;
        so.FindProperty("_numberCardPrefab").objectReferenceValue = cardItem;
        so.FindProperty("_slotPrefab").objectReferenceValue       = slotItem;
        so.FindProperty("_feedbackText").objectReferenceValue     = feedTxt;
        so.ApplyModifiedProperties();
        slotItem.SetActive(false);
        cardItem.SetActive(false);
    }

    static void BuildFillInTheBlank(GameObject root) {
        root.AddComponent<Image>().color = BG_COLOR;
        var s = root.AddComponent<FillInTheBlankTemplate>();

        var seqRT = MakeAnchorRect(root.transform, "SequenceRow",
                                   new Vector2(0.03f, 0.68f), new Vector2(0.97f, 0.88f));
        seqRT.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0);
        var seqHLG = seqRT.gameObject.AddComponent<HorizontalLayoutGroup>();
        seqHLG.spacing = 16; seqHLG.childAlignment = TextAnchor.MiddleCenter;
        seqHLG.childForceExpandWidth = false; seqHLG.childForceExpandHeight = false;

        // Filled card prefab
        var filledCard = MakeDisabled(root.transform, "FilledCardPrefab", new Vector2(120, 120));
        filledCard.AddComponent<Image>().color = PANEL_CLR;
        var fLbl = new GameObject("Label"); fLbl.transform.SetParent(filledCard.transform, false);
        var fRT  = fLbl.AddComponent<RectTransform>();
        fRT.anchorMin = Vector2.zero; fRT.anchorMax = Vector2.one;
        fRT.offsetMin = fRT.offsetMax = Vector2.zero;
        var fTMP = fLbl.AddComponent<TextMeshProUGUI>();
        fTMP.text = "0"; fTMP.fontSize = 52; fTMP.color = Color.white;
        fTMP.alignment = TextAlignmentOptions.Center;

        // Blank card prefab
        var blankCard = MakeDisabled(root.transform, "BlankCardPrefab", new Vector2(120, 120));
        blankCard.AddComponent<Image>().color = new Color(0.35f, 0.18f, 0.5f);
        var bLbl = new GameObject("Label"); bLbl.transform.SetParent(blankCard.transform, false);
        var bRT  = bLbl.AddComponent<RectTransform>();
        bRT.anchorMin = Vector2.zero; bRT.anchorMax = Vector2.one;
        bRT.offsetMin = bRT.offsetMax = Vector2.zero;
        var bTMP = bLbl.AddComponent<TextMeshProUGUI>();
        bTMP.text = "?"; bTMP.fontSize = 52; bTMP.color = Color.white;
        bTMP.alignment = TextAlignmentOptions.Center;

        // 2x2 option buttons
        var optRT = MakeAnchorRect(root.transform, "OptionsGrid",
                                   new Vector2(0.05f, 0.22f), new Vector2(0.95f, 0.65f));
        var optGLG = optRT.gameObject.AddComponent<GridLayoutGroup>();
        optGLG.cellSize = new Vector2(460, 140); optGLG.spacing = new Vector2(20, 20);
        optGLG.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        optGLG.constraintCount = 2; optGLG.childAlignment = TextAnchor.MiddleCenter;

        var optBtns = new Button[4];
        var optTxts = new TextMeshProUGUI[4];
        for (int i = 0; i < 4; i++) {
            var bGO = new GameObject($"Opt{i}"); bGO.transform.SetParent(optRT, false);
            bGO.AddComponent<RectTransform>();
            bGO.AddComponent<Image>().color = PANEL_CLR;
            optBtns[i] = bGO.AddComponent<Button>();
            var lGO = new GameObject("Label"); lGO.transform.SetParent(bGO.transform, false);
            var lRT = lGO.AddComponent<RectTransform>();
            lRT.anchorMin = Vector2.zero; lRT.anchorMax = Vector2.one;
            lRT.offsetMin = lRT.offsetMax = Vector2.zero;
            optTxts[i] = lGO.AddComponent<TextMeshProUGUI>();
            optTxts[i].text = (i + 1).ToString(); optTxts[i].fontSize = 52;
            optTxts[i].alignment = TextAlignmentOptions.Center; optTxts[i].color = Color.white;
        }

        var feedTxt = MakeTMPRect(root.transform, "FeedbackText", "", 38,
                                  new Vector2(0.05f, 0.08f), new Vector2(0.95f, 0.2f));
        feedTxt.color = new Color(1f, 0.9f, 0.3f);

        var so = new SerializedObject(s);
        so.FindProperty("_sequenceRow").objectReferenceValue    = seqRT;
        so.FindProperty("_filledCardPrefab").objectReferenceValue  = filledCard;
        so.FindProperty("_blankCardPrefab").objectReferenceValue   = blankCard;
        so.FindProperty("_feedbackText").objectReferenceValue    = feedTxt;
        var bp = so.FindProperty("_optionButtons"); bp.arraySize = 4;
        var tp = so.FindProperty("_optionTexts");  tp.arraySize = 4;
        for (int i = 0; i < 4; i++) {
            bp.GetArrayElementAtIndex(i).objectReferenceValue = optBtns[i];
            tp.GetArrayElementAtIndex(i).objectReferenceValue = optTxts[i];
        }
        so.ApplyModifiedProperties();
        filledCard.SetActive(false);
        blankCard.SetActive(false);
    }

    static void BuildShapeIntro(GameObject root) {
        root.AddComponent<Image>().color = BG_COLOR;
        var s = root.AddComponent<ShapeIntroTemplate>();

        // Central card — large shape image + label strip, centered on screen
        var cardRT = MakeAnchorRect(root.transform, "ShapeCard",
                                    new Vector2(0.1f, 0.18f), new Vector2(0.9f, 0.92f));
        var cardVLG = cardRT.gameObject.AddComponent<VerticalLayoutGroup>();
        cardVLG.spacing = 24;
        cardVLG.padding = new RectOffset(40, 40, 40, 20);
        cardVLG.childAlignment       = TextAnchor.MiddleCenter;
        cardVLG.childForceExpandWidth  = true;
        cardVLG.childForceExpandHeight = false;

        // Shape image — fills the upper ~60% of the card
        var shapeImgGO = new GameObject("ShapeImage"); shapeImgGO.transform.SetParent(cardRT, false);
        var shapeImgRT = shapeImgGO.AddComponent<RectTransform>();
        shapeImgRT.sizeDelta = new Vector2(480, 480);
        var shapeLE = shapeImgGO.AddComponent<LayoutElement>();
        shapeLE.minWidth = 480; shapeLE.minHeight = 480;
        shapeLE.preferredWidth = 480; shapeLE.preferredHeight = 480;
        shapeImgGO.AddComponent<Image>().color = Color.white;

        // Shape name — big, bold, centered
        var nameGO = new GameObject("NameText"); nameGO.transform.SetParent(cardRT, false);
        nameGO.AddComponent<RectTransform>().sizeDelta = new Vector2(0, 100);
        var nameLE = nameGO.AddComponent<LayoutElement>(); nameLE.minHeight = 100; nameLE.preferredHeight = 100;
        var nameTMP = nameGO.AddComponent<TextMeshProUGUI>();
        nameTMP.text = "Shape"; nameTMP.fontSize = 72; nameTMP.fontStyle = FontStyles.Bold;
        nameTMP.enableWordWrapping = false; nameTMP.overflowMode = TextOverflowModes.Overflow;
        nameTMP.alignment = TextAlignmentOptions.Center; nameTMP.color = Color.white;

        // Sides label
        var sidesGO = new GameObject("SidesText"); sidesGO.transform.SetParent(cardRT, false);
        sidesGO.AddComponent<RectTransform>().sizeDelta = new Vector2(0, 56);
        var sidesLE = sidesGO.AddComponent<LayoutElement>(); sidesLE.minHeight = 56; sidesLE.preferredHeight = 56;
        var sidesTMP = sidesGO.AddComponent<TextMeshProUGUI>();
        sidesTMP.text = "0 sides"; sidesTMP.fontSize = 44;
        sidesTMP.enableWordWrapping = false; sidesTMP.overflowMode = TextOverflowModes.Overflow;
        sidesTMP.alignment = TextAlignmentOptions.Center; sidesTMP.color = new Color(0.75f, 0.85f, 1f);

        // Description
        var descGO = new GameObject("DescText"); descGO.transform.SetParent(cardRT, false);
        descGO.AddComponent<RectTransform>().sizeDelta = new Vector2(0, 80);
        var descLE = descGO.AddComponent<LayoutElement>(); descLE.minHeight = 60; descLE.preferredHeight = 80;
        var descTMP = descGO.AddComponent<TextMeshProUGUI>();
        descTMP.text = "Description"; descTMP.fontSize = 34;
        descTMP.enableWordWrapping = true;
        descTMP.alignment = TextAlignmentOptions.Center; descTMP.color = new Color(0.85f, 0.85f, 0.92f);

        // Page indicator — bottom left
        var pageIndTxt = MakeTMPRect(root.transform, "PageIndicator", "1 / 1", 36,
                                     new Vector2(0.05f, 0.09f), new Vector2(0.45f, 0.17f));
        pageIndTxt.color = new Color(0.75f, 0.75f, 0.75f);

        // Next / Done button
        var nextBtn = MakeBtnRect(root.transform, "NextButton", "Next →",
                                  new Vector2(0.25f, 0.01f), new Vector2(0.75f, 0.14f));
        var nextBtnLabel = nextBtn.GetComponentInChildren<TMP_Text>();

        var so = new SerializedObject(s);
        so.FindProperty("_shapeImage").objectReferenceValue    = shapeImgGO.GetComponent<Image>();
        so.FindProperty("_nameText").objectReferenceValue      = nameTMP;
        so.FindProperty("_sidesText").objectReferenceValue     = sidesTMP;
        so.FindProperty("_descText").objectReferenceValue      = descTMP;
        so.FindProperty("_pageIndicator").objectReferenceValue = pageIndTxt;
        so.FindProperty("_nextButton").objectReferenceValue    = nextBtn;
        so.FindProperty("_nextButtonLabel").objectReferenceValue = nextBtnLabel;
        so.ApplyModifiedProperties();
    }

    static void BuildIdentifyShape(GameObject root) {
        root.AddComponent<Image>().color = BG_COLOR;
        var s = root.AddComponent<IdentifyShapeTemplate>();

        var qTxt = MakeTMPRect(root.transform, "QuestionText", "Tap all the triangles!", 46,
                               new Vector2(0.05f, 0.88f), new Vector2(0.95f, 0.98f));

        var gridRT = MakeAnchorRect(root.transform, "Grid",
                                    new Vector2(0.03f, 0.25f), new Vector2(0.97f, 0.88f));
        var glg = gridRT.gameObject.AddComponent<GridLayoutGroup>();
        glg.cellSize = new Vector2(200, 200); glg.spacing = new Vector2(20, 20);
        glg.childAlignment = TextAnchor.MiddleCenter;
        glg.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        glg.constraintCount = 3;

        var tapItem = MakeDisabled(root.transform, "TapCardPrefab", new Vector2(200, 200));
        tapItem.AddComponent<Image>().color = PANEL_CLR;
        tapItem.AddComponent<TapCard>();
        var glowGO = new GameObject("GlowRing"); glowGO.transform.SetParent(tapItem.transform, false);
        var glowRT = glowGO.AddComponent<RectTransform>();
        glowRT.anchorMin = Vector2.zero; glowRT.anchorMax = Vector2.one;
        glowRT.offsetMin = glowRT.offsetMax = Vector2.zero;
        glowGO.AddComponent<Image>().color = new Color(1f, 1f, 0f, 0f);

        var feedTxt = MakeTMPRect(root.transform, "FeedbackText", "", 38,
                                  new Vector2(0.05f, 0.14f), new Vector2(0.95f, 0.24f));
        feedTxt.color = new Color(1f, 0.9f, 0.3f);

        var checkBtn = MakeBtnRect(root.transform, "CheckButton", "Check!",
                                   new Vector2(0.2f, 0.02f), new Vector2(0.8f, 0.13f));

        var so = new SerializedObject(s);
        so.FindProperty("_questionText").objectReferenceValue  = qTxt;
        so.FindProperty("_grid").objectReferenceValue          = glg;
        so.FindProperty("_tapCardPrefab").objectReferenceValue = tapItem;
        so.FindProperty("_checkButton").objectReferenceValue   = checkBtn;
        so.FindProperty("_feedbackText").objectReferenceValue  = feedTxt;
        so.ApplyModifiedProperties();
        tapItem.SetActive(false);
    }

    static void BuildSortAndClassify(GameObject root) {
        root.AddComponent<Image>().color = BG_COLOR;
        var s = root.AddComponent<SortAndClassifyTemplate>();

        var qTxt = MakeTMPRect(root.transform, "QuestionText", "Sort the items!", 46,
                               new Vector2(0.05f, 0.88f), new Vector2(0.95f, 0.98f));

        var bankRT = MakeAnchorRect(root.transform, "ItemBank",
                                    new Vector2(0.03f, 0.5f), new Vector2(0.97f, 0.88f));
        bankRT.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0);
        var bankHLG = bankRT.gameObject.AddComponent<HorizontalLayoutGroup>();
        bankHLG.spacing = 20; bankHLG.childAlignment = TextAnchor.MiddleCenter;
        bankHLG.childForceExpandWidth = false; bankHLG.childForceExpandHeight = false;

        var dragSortItem = MakeDisabled(root.transform, "DraggableItemPrefab", new Vector2(140, 140));
        dragSortItem.AddComponent<Image>().color = Color.white;
        dragSortItem.AddComponent<CanvasGroup>();

        var buckRT = MakeAnchorRect(root.transform, "BucketsContainer",
                                    new Vector2(0.03f, 0.08f), new Vector2(0.97f, 0.48f));
        buckRT.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0);
        var buckHLG = buckRT.gameObject.AddComponent<HorizontalLayoutGroup>();
        buckHLG.spacing = 30; buckHLG.childAlignment = TextAnchor.MiddleCenter;
        buckHLG.childForceExpandWidth = false; buckHLG.childForceExpandHeight = false;

        var bucketItem = MakeDisabled(root.transform, "BucketPrefab", new Vector2(220, 260));
        bucketItem.AddComponent<Image>().color = ZONE_COLOR;
        var bLbl = new GameObject("Label"); bLbl.transform.SetParent(bucketItem.transform, false);
        var bRT  = bLbl.AddComponent<RectTransform>();
        bRT.anchorMin = new Vector2(0, 0); bRT.anchorMax = new Vector2(1, 0.25f);
        bRT.offsetMin = bRT.offsetMax = Vector2.zero;
        var bTMP = bLbl.AddComponent<TextMeshProUGUI>();
        bTMP.text = "Bucket"; bTMP.fontSize = 32;
        bTMP.alignment = TextAlignmentOptions.Center; bTMP.color = Color.white;

        var so = new SerializedObject(s);
        so.FindProperty("_questionText").objectReferenceValue     = qTxt;
        so.FindProperty("_itemBank").objectReferenceValue         = bankRT;
        so.FindProperty("_bucketsContainer").objectReferenceValue = buckRT;
        so.FindProperty("_draggableItemPrefab").objectReferenceValue = dragSortItem;
        so.FindProperty("_bucketPrefab").objectReferenceValue        = bucketItem;
        so.ApplyModifiedProperties();
        dragSortItem.SetActive(false);
        bucketItem.SetActive(false);
    }

    static void BuildAdditionVisual(GameObject root) {
        root.AddComponent<Image>().color = BG_COLOR;
        var s = root.AddComponent<AdditionVisualTemplate>();

        var eqTxt = MakeTMPRect(root.transform, "EquationText", "? + ? = ?", 56,
                                 new Vector2(0.05f, 0.88f), new Vector2(0.95f, 0.98f));
        eqTxt.color = new Color(1f, 0.85f, 0.2f);

        var groupART = MakeAnchorRect(root.transform, "GroupA",
                                      new Vector2(0.03f, 0.62f), new Vector2(0.47f, 0.88f));
        groupART.gameObject.AddComponent<Image>().color = PANEL_CLR;
        var aGLG = groupART.gameObject.AddComponent<GridLayoutGroup>();
        aGLG.cellSize = new Vector2(100, 100); aGLG.spacing = new Vector2(10, 10);
        aGLG.childAlignment = TextAnchor.MiddleCenter;

        var groupBRT = MakeAnchorRect(root.transform, "GroupB",
                                      new Vector2(0.53f, 0.62f), new Vector2(0.97f, 0.88f));
        groupBRT.gameObject.AddComponent<Image>().color = PANEL_CLR;
        var bGLG = groupBRT.gameObject.AddComponent<GridLayoutGroup>();
        bGLG.cellSize = new Vector2(100, 100); bGLG.spacing = new Vector2(10, 10);
        bGLG.childAlignment = TextAnchor.MiddleCenter;

        var mergeRT = MakeAnchorRect(root.transform, "MergeTarget",
                                     new Vector2(0.3f, 0.55f), new Vector2(0.7f, 0.62f));
        mergeRT.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0);

        var objItem = MakeDisabled(root.transform, "ObjectItemPrefab", new Vector2(100, 100));
        objItem.AddComponent<Image>().color = Color.white;

        var optRT = MakeAnchorRect(root.transform, "OptionsGrid",
                                   new Vector2(0.05f, 0.2f), new Vector2(0.95f, 0.58f));
        var optGLG = optRT.gameObject.AddComponent<GridLayoutGroup>();
        optGLG.cellSize = new Vector2(460, 140); optGLG.spacing = new Vector2(20, 20);
        optGLG.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        optGLG.constraintCount = 2; optGLG.childAlignment = TextAnchor.MiddleCenter;

        var optBtns = new Button[4];
        var optTxts = new TextMeshProUGUI[4];
        for (int i = 0; i < 4; i++) {
            var bGO = new GameObject($"Ans{i}"); bGO.transform.SetParent(optRT, false);
            bGO.AddComponent<RectTransform>();
            bGO.AddComponent<Image>().color = PANEL_CLR;
            optBtns[i] = bGO.AddComponent<Button>();
            var lGO = new GameObject("Label"); lGO.transform.SetParent(bGO.transform, false);
            var lRT = lGO.AddComponent<RectTransform>();
            lRT.anchorMin = Vector2.zero; lRT.anchorMax = Vector2.one;
            lRT.offsetMin = lRT.offsetMax = Vector2.zero;
            optTxts[i] = lGO.AddComponent<TextMeshProUGUI>();
            optTxts[i].text = i.ToString(); optTxts[i].fontSize = 56;
            optTxts[i].alignment = TextAlignmentOptions.Center; optTxts[i].color = Color.white;
        }

        var so = new SerializedObject(s);
        so.FindProperty("_groupAContainer").objectReferenceValue = groupART;
        so.FindProperty("_groupBContainer").objectReferenceValue = groupBRT;
        so.FindProperty("_mergeTarget").objectReferenceValue     = mergeRT;
        so.FindProperty("_objectItemPrefab").objectReferenceValue  = objItem;
        so.FindProperty("_equationText").objectReferenceValue    = eqTxt;
        var bp = so.FindProperty("_answerButtons"); bp.arraySize = 4;
        var tp = so.FindProperty("_answerTexts");  tp.arraySize = 4;
        for (int i = 0; i < 4; i++) {
            bp.GetArrayElementAtIndex(i).objectReferenceValue = optBtns[i];
            tp.GetArrayElementAtIndex(i).objectReferenceValue = optTxts[i];
        }
        so.ApplyModifiedProperties();
        objItem.SetActive(false);
    }

    static void BuildNumberLine(GameObject root) {
        root.AddComponent<Image>().color = BG_COLOR;
        var s = root.AddComponent<NumberLineTemplate>();

        var qTxt = MakeTMPRect(root.transform, "QuestionText", "Hop to the answer!", 46,
                               new Vector2(0.05f, 0.88f), new Vector2(0.95f, 0.98f));

        var hopCntTxt = MakeTMPRect(root.transform, "HopCountText", "3 hops left", 36,
                                    new Vector2(0.1f, 0.8f), new Vector2(0.9f, 0.88f));
        hopCntTxt.color = new Color(1f, 0.85f, 0.2f);

        var hopImg = MakeImageRect(root.transform, "HopperImage", new Color(1, 1, 1, 0),
                                   new Vector2(0.3f, 0.62f), new Vector2(0.7f, 0.8f));
        hopImg.preserveAspect = true;

        var lineRT = MakeAnchorRect(root.transform, "LineContainer",
                                    new Vector2(0.03f, 0.4f), new Vector2(0.97f, 0.62f));
        lineRT.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0);
        var lineHLG = lineRT.gameObject.AddComponent<HorizontalLayoutGroup>();
        lineHLG.spacing = 0; lineHLG.childAlignment = TextAnchor.MiddleCenter;
        lineHLG.childForceExpandWidth = true; lineHLG.childForceExpandHeight = true;

        var tokenItem = MakeDisabled(root.transform, "NumberTokenPrefab", new Vector2(80, 80));
        tokenItem.AddComponent<Image>().color = PANEL_CLR;
        var tLbl = new GameObject("Label"); tLbl.transform.SetParent(tokenItem.transform, false);
        var tRT  = tLbl.AddComponent<RectTransform>();
        tRT.anchorMin = Vector2.zero; tRT.anchorMax = Vector2.one;
        tRT.offsetMin = tRT.offsetMax = Vector2.zero;
        var tTMP = tLbl.AddComponent<TextMeshProUGUI>();
        tTMP.text = "0"; tTMP.fontSize = 36;
        tTMP.alignment = TextAlignmentOptions.Center; tTMP.color = Color.white;

        var ctrlRT = MakeAnchorRect(root.transform, "Controls",
                                    new Vector2(0.05f, 0.1f), new Vector2(0.95f, 0.38f));
        ctrlRT.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0);
        var ctrlHLG = ctrlRT.gameObject.AddComponent<HorizontalLayoutGroup>();
        ctrlHLG.spacing = 30; ctrlHLG.childAlignment = TextAnchor.MiddleCenter;
        ctrlHLG.childForceExpandWidth = false; ctrlHLG.childForceExpandHeight = false;

        Button MakeCtrlBtn(string lbl, Vector2 sz) {
            var bGO  = new GameObject(lbl + "Btn"); bGO.transform.SetParent(ctrlRT, false);
            var bRT  = bGO.AddComponent<RectTransform>(); bRT.sizeDelta = sz;
            var le   = bGO.AddComponent<LayoutElement>(); le.minWidth = sz.x; le.minHeight = sz.y;
            bGO.AddComponent<Image>().color = BTN_COLOR;
            var btn  = bGO.AddComponent<Button>();
            var lGO  = new GameObject("Label"); lGO.transform.SetParent(bGO.transform, false);
            var lLRT = lGO.AddComponent<RectTransform>();
            lLRT.anchorMin = Vector2.zero; lLRT.anchorMax = Vector2.one;
            lLRT.offsetMin = lLRT.offsetMax = Vector2.zero;
            var txt  = lGO.AddComponent<TextMeshProUGUI>();
            txt.text = lbl; txt.fontSize = 40; txt.color = Color.white;
            txt.alignment = TextAlignmentOptions.Center;
            return btn;
        }

        var backBtn    = MakeCtrlBtn("<", new Vector2(160, 120));
        var checkBtn   = MakeCtrlBtn("Check!", new Vector2(240, 120));
        var forwardBtn = MakeCtrlBtn(">", new Vector2(160, 120));

        var so = new SerializedObject(s);
        so.FindProperty("_questionText").objectReferenceValue    = qTxt;
        so.FindProperty("_lineContainer").objectReferenceValue   = lineRT;
        so.FindProperty("_numberTokenPrefab").objectReferenceValue = tokenItem;
        so.FindProperty("_hopperImage").objectReferenceValue     = hopImg;
        so.FindProperty("_forwardBtn").objectReferenceValue      = forwardBtn;
        so.FindProperty("_backBtn").objectReferenceValue         = backBtn;
        so.FindProperty("_checkBtn").objectReferenceValue        = checkBtn;
        so.FindProperty("_hopCountText").objectReferenceValue    = hopCntTxt;
        so.ApplyModifiedProperties();
        tokenItem.SetActive(false);
    }

    // ─── Shared util ──────────────────────────────────────────────────

    static void SavePrefab(GameObject go, string path) {
        PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);
        Debug.Log($"[LittleMathsSetup] Created: {path}");
    }
}
#endif
