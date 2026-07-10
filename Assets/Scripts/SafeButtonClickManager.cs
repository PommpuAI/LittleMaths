using UnityEngine;
using UnityEngine.UI;
using System.Collections;

/// <summary>
/// Global manager to prevent multiple button clicks at once and prevent rapid double-clicks
/// Singleton pattern - automatically prevents button spam across the entire app
/// </summary>
public class SafeButtonClickManager : MonoBehaviour
{
    private static SafeButtonClickManager instance;
    public static SafeButtonClickManager Instance
    {
        get
        {
            if (instance == null)
            {
                GameObject go = new GameObject("SafeButtonClickManager");
                instance = go.AddComponent<SafeButtonClickManager>();
                DontDestroyOnLoad(go);
            }
            return instance;
        }
    }

    [Header("Click Protection Settings")]
    [Tooltip("Global cooldown between any button clicks (in seconds)")]
    [SerializeField] private float globalClickCooldown = 0.3f;

    [Tooltip("Per-button cooldown to prevent double-clicking the same button")]
    [SerializeField] private float perButtonCooldown = 0.5f;

    private bool isGlobalCooldownActive = false;
    private Button lastClickedButton = null;
    private float lastClickTime = 0f;

    // Public properties to expose settings
    public float GlobalClickCooldown => globalClickCooldown;
    public float PerButtonCooldown => perButtonCooldown;
    public bool IsGlobalCooldownActive => isGlobalCooldownActive;


    private void Awake()
    {
        if (instance == null)
        {
            instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else if (instance != this)
        {
            Destroy(gameObject);
        }
    }

    /// <summary>
    /// Call this before executing any button click logic
    /// Returns true if the click should be processed, false if it should be ignored
    /// </summary>
    public bool CanProcessClick(Button button)
    {
        if (button == null)
        {
            Debug.LogWarning("[SafeButtonClickManager] Button is null");
            return false;
        }

        // Check if button is interactable
        if (!button.interactable)
        {
            ButtonProtectionDebugUI.LogClickBlocked("Button not interactable");
            return false;
        }

        float currentTime = Time.time;

        // Check global cooldown
        if (isGlobalCooldownActive)
        {
            Debug.Log("[SafeButtonClickManager] Global cooldown active - click ignored");
            ButtonProtectionDebugUI.LogClickBlocked("Global cooldown active");
            return false;
        }

        // Check per-button cooldown (prevent double-clicking same button)
        if (lastClickedButton == button)
        {
            float timeSinceLastClick = currentTime - lastClickTime;
            if (timeSinceLastClick < perButtonCooldown)
            {
                Debug.Log($"[SafeButtonClickManager] Same button clicked too quickly ({timeSinceLastClick:F2}s) - click ignored");
                ButtonProtectionDebugUI.LogClickBlocked($"Double-click prevented ({timeSinceLastClick:F2}s since last click)");
                return false;
            }
        }

        // Allow the click and start cooldown
        StartCooldown(button);
        ButtonProtectionDebugUI.LogClickProcessed();
        return true;
    }


    /// <summary>
    /// Starts the global and per-button cooldown
    /// </summary>
    private void StartCooldown(Button button)
    {
        lastClickedButton = button;
        lastClickTime = Time.time;

        // Start global cooldown
        if (!isGlobalCooldownActive)
        {
            StartCoroutine(GlobalCooldownCoroutine());
        }
    }

    private IEnumerator GlobalCooldownCoroutine()
    {
        isGlobalCooldownActive = true;
        yield return new WaitForSeconds(globalClickCooldown);
        isGlobalCooldownActive = false;
    }

    /// <summary>
    /// Manually reset all cooldowns (use with caution)
    /// </summary>
    public void ResetCooldowns()
    {
        isGlobalCooldownActive = false;
        lastClickedButton = null;
        lastClickTime = 0f;
        StopAllCoroutines();
    }

    /// <summary>
    /// Set global cooldown duration at runtime
    /// </summary>
    public void SetGlobalCooldown(float seconds)
    {
        globalClickCooldown = Mathf.Max(0, seconds);
    }

    /// <summary>
    /// Set per-button cooldown duration at runtime
    /// </summary>
    public void SetPerButtonCooldown(float seconds)
    {
        perButtonCooldown = Mathf.Max(0, seconds);
    }
}
