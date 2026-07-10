using UnityEngine;
using TMPro;
using UnityEngine.UI;

/// <summary>
/// Runtime debug overlay to monitor button click protection
/// Shows real-time info about cooldowns and blocked clicks
/// </summary>
public class ButtonProtectionDebugUI : MonoBehaviour
{
    [Header("Debug UI Settings")]
    [SerializeField] private bool showDebugUI = true;
    [SerializeField] private KeyCode toggleKey = KeyCode.F1;

    [Header("UI Elements (Optional - Auto-creates if null)")]
    [SerializeField] private GameObject debugPanel;
    [SerializeField] private TextMeshProUGUI debugText;

    private int totalClicksBlocked = 0;
    private int totalClicksProcessed = 0;
    private float lastBlockedTime = 0f;
    private string lastBlockedReason = "";

    private static ButtonProtectionDebugUI instance;

    private void Awake()
    {
        if (instance == null)
        {
            instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
            return;
        }

        CreateDebugUIIfNeeded();
    }

    private void Update()
    {
        // Toggle debug UI with key
        if (Input.GetKeyDown(toggleKey))
        {
            showDebugUI = !showDebugUI;
            if (debugPanel != null)
            {
                debugPanel.SetActive(showDebugUI);
            }
        }

        // Update debug text
        if (showDebugUI && debugText != null)
        {
            UpdateDebugText();
        }
    }

    private void CreateDebugUIIfNeeded()
    {
        if (debugPanel == null)
        {
            // Create a canvas if needed
            Canvas canvas = FindObjectOfType<Canvas>();
            if (canvas == null)
            {
                GameObject canvasObj = new GameObject("DebugCanvas");
                canvas = canvasObj.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvasObj.AddComponent<CanvasScaler>();
                canvasObj.AddComponent<GraphicRaycaster>();
                canvasObj.transform.SetParent(transform);
            }

            // Create debug panel
            debugPanel = new GameObject("ButtonProtectionDebugPanel");
            debugPanel.transform.SetParent(canvas.transform, false);

            RectTransform panelRect = debugPanel.AddComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0, 1);
            panelRect.anchorMax = new Vector2(0, 1);
            panelRect.pivot = new Vector2(0, 1);
            panelRect.anchoredPosition = new Vector2(10, -10);
            panelRect.sizeDelta = new Vector2(400, 200);

            // Add background
            Image panelImage = debugPanel.AddComponent<Image>();
            panelImage.color = new Color(0, 0, 0, 0.7f);

            // Create text
            GameObject textObj = new GameObject("DebugText");
            textObj.transform.SetParent(debugPanel.transform, false);

            debugText = textObj.AddComponent<TextMeshProUGUI>();
            debugText.fontSize = 14;
            debugText.color = Color.white;
            debugText.alignment = TextAlignmentOptions.TopLeft;

            RectTransform textRect = textObj.GetComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(10, 10);
            textRect.offsetMax = new Vector2(-10, -10);
        }

        if (debugPanel != null)
        {
            debugPanel.SetActive(showDebugUI);
        }
    }

    private void UpdateDebugText()
    {
        if (debugText == null) return;

        SafeButtonClickManager manager = SafeButtonClickManager.Instance;

        string timeSinceBlock = lastBlockedTime > 0 
            ? $"{Time.time - lastBlockedTime:F1}s ago" 
            : "Never";

        debugText.text = $"<b>Button Protection Monitor</b>\n" +
                        $"Press <color=yellow>{toggleKey}</color> to hide\n" +
                        $"━━━━━━━━━━━━━━━━━━━━━━\n" +
                        $"<color=green>✓ Clicks Processed:</color> {totalClicksProcessed}\n" +
                        $"<color=red>✗ Clicks Blocked:</color> {totalClicksBlocked}\n" +
                        $"━━━━━━━━━━━━━━━━━━━━━━\n" +
                        $"<b>Last Blocked:</b> {timeSinceBlock}\n" +
                        $"<b>Reason:</b> {lastBlockedReason}\n" +
                        $"━━━━━━━━━━━━━━━━━━━━━━\n" +
                        $"<b>Settings:</b>\n" +
                        $"Global Cooldown: {GetGlobalCooldown():F2}s\n" +
                        $"Per-Button Cooldown: {GetPerButtonCooldown():F2}s";
    }

    // Helper methods to access SafeButtonClickManager settings
    private float GetGlobalCooldown()
    {
        SafeButtonClickManager manager = SafeButtonClickManager.Instance;
        return manager != null ? manager.GlobalClickCooldown : 0.3f;
    }

    private float GetPerButtonCooldown()
    {
        SafeButtonClickManager manager = SafeButtonClickManager.Instance;
        return manager != null ? manager.PerButtonCooldown : 0.5f;
    }


    public static void LogClickProcessed()
    {
        if (instance != null)
        {
            instance.totalClicksProcessed++;
        }
    }

    public static void LogClickBlocked(string reason)
    {
        if (instance != null)
        {
            instance.totalClicksBlocked++;
            instance.lastBlockedTime = Time.time;
            instance.lastBlockedReason = reason;
            Debug.Log($"<color=orange>[ButtonProtection]</color> Click blocked: {reason}");
        }
    }

    public static void ResetStats()
    {
        if (instance != null)
        {
            instance.totalClicksBlocked = 0;
            instance.totalClicksProcessed = 0;
            instance.lastBlockedTime = 0f;
            instance.lastBlockedReason = "";
        }
    }
}
