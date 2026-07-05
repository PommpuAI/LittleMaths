#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

/// <summary>
/// Little Math Stars → Test → Test [Template]
/// Creates a minimal Canvas-only test scene and launches Play Mode.
/// No GameManager required — TemplateTestBridge loads JSON + prefab itself.
/// </summary>
public static class TemplateTestRunner {

    // ── Per-template shortcuts ───────────────────────────────────────

    [MenuItem("Little Math Stars/Test/NUMBER_INTRO (unit_01 / u01_a001)")]
    public static void TestNumberIntro() => Test("unit_01", "u01_a001");

    [MenuItem("Little Math Stars/Test/COUNT_AND_TAP (unit_01 / u01_a011)")]
    public static void TestCountAndTap() => Test("unit_01", "u01_a011");

    [MenuItem("Little Math Stars/Test/MATCH_NUMBER_TO_GROUP (unit_01 / u01_a021)")]
    public static void TestMatchNumber() => Test("unit_01", "u01_a021");

    [MenuItem("Little Math Stars/Test/COMPARE_GROUPS (unit_01 / u01_a023)")]
    public static void TestCompareGroups() => Test("unit_01", "u01_a023");

    [MenuItem("Little Math Stars/Test/FILL_IN_THE_BLANK (unit_01 / u01_a022)")]
    public static void TestFillInTheBlank() => Test("unit_01", "u01_a022");

    [MenuItem("Little Math Stars/Test/DRAG_TO_COUNT (unit_01 / u01_a016)")]
    public static void TestDragToCount() => Test("unit_01", "u01_a016");

    [MenuItem("Little Math Stars/Test/NUMBER_ORDER (unit_01 / u01_a031)")]
    public static void TestNumberOrder() => Test("unit_01", "u01_a031");

    [MenuItem("Little Math Stars/Test/NUMBER_LINE (unit_01 / u01_a035)")]
    public static void TestNumberLine() => Test("unit_01", "u01_a035");

    [MenuItem("Little Math Stars/Test/QUIZ_MULTIPLE_CHOICE (unit_01 / u01_a044)")]
    public static void TestQuiz() => Test("unit_01", "u01_a044");

    [MenuItem("Little Math Stars/Test/ADDITION_VISUAL (unit_07 / u07_a001)")]
    public static void TestAdditionVisual() => Test("unit_07", "u07_a001");

    [MenuItem("Little Math Stars/Test/SHAPE_INTRO (unit_05 / u05_a001)")]
    public static void TestShapeIntro() => Test("unit_05", "u05_a001");

    [MenuItem("Little Math Stars/Test/IDENTIFY_SHAPE (unit_05 / u05_a006)")]
    public static void TestIdentifyShape() => Test("unit_05", "u05_a006");

    [MenuItem("Little Math Stars/Test/SORT_AND_CLASSIFY (unit_05 / u05_a016)")]
    public static void TestSortAndClassify() => Test("unit_05", "u05_a016");

    // ── Core launcher ────────────────────────────────────────────────

    private static void Test(string unitId, string activityId) {
        // 1. Open the single Main scene (has Canvas + EventSystem from BuildAll)
        const string gamePath = "Assets/MathSafari/Scenes/Main.unity";
        if (EditorSceneManager.GetActiveScene().path != gamePath) {
            EditorSceneManager.OpenScene(gamePath);
        }

        // Disable the app bootstrap so it doesn't show the MainMenu screen over the test.
        var bootstrap = Object.FindFirstObjectByType<AppBootstrap>();
        if (bootstrap != null) Object.DestroyImmediate(bootstrap.gameObject);
        var overlay = GameObject.Find("LoadingOverlay");
        if (overlay != null) overlay.SetActive(false);

        // 2. Find the existing Canvas (any Canvas works)
        var canvas = Object.FindFirstObjectByType<Canvas>();
        if (canvas == null) {
            // Safety fallback: create one
            var cvGO = new GameObject("TestCanvas");
            canvas = cvGO.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            cvGO.AddComponent<CanvasScaler>();
            cvGO.AddComponent<GraphicRaycaster>();
            Debug.Log("[TestRunner] No Canvas found — created TestCanvas.");
        }

        // 3. Remove stale bridge, then add fresh one on the Canvas
        var existing = Object.FindFirstObjectByType<TemplateTestBridge>();
        if (existing != null) Object.DestroyImmediate(existing.gameObject);

        var bridgeGO = new GameObject("TemplateTestBridge");
        bridgeGO.transform.SetParent(canvas.transform, false);

        var rt = bridgeGO.AddComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin  = Vector2.zero;
        rt.offsetMax  = Vector2.zero;

        var bridge = bridgeGO.AddComponent<TemplateTestBridge>();
        bridge.unitId     = unitId;
        bridge.activityId = activityId;
        // templateParent left null → bridge uses its own RectTransform as parent

        FixEventSystemInputModule();
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorApplication.EnterPlaymode();
        Debug.Log($"[TestRunner] Entering Play Mode → {unitId} / {activityId}");
    }

    // Swap StandaloneInputModule → InputSystemUIInputModule when project uses New Input System
    static void FixEventSystemInputModule() {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        var es = Object.FindFirstObjectByType<EventSystem>();
        if (es == null) {
            var esGO = new GameObject("EventSystem");
            esGO.AddComponent<EventSystem>();
            esGO.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
            return;
        }
        var old = es.GetComponent<StandaloneInputModule>();
        if (old != null) {
            Object.DestroyImmediate(old);
            if (es.GetComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>() == null)
                es.gameObject.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
        }
#endif
    }
}
#endif
