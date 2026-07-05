using UnityEngine;

/// <summary>
/// Tracks which activity template types the child has seen a tutorial for.
/// Persists via PlayerPrefs so the tutorial only plays once per template type,
/// ever — even across sessions.
/// </summary>
public class TutorialManager : MonoBehaviour {
    public static TutorialManager Instance { get; private set; }

    private const string PrefsPrefix = "tutorial_seen_";

    void Awake() {
        if (Instance != null) { Destroy(this); return; }
        Instance = this;
    }

    /// <summary>Returns true if the child has already seen the tutorial for this template type.</summary>
    public bool HasSeen(string templateType) =>
        PlayerPrefs.GetInt(PrefsPrefix + templateType, 0) == 1;

    /// <summary>Mark a template type's tutorial as completed. Call after the tutorial gesture finishes.</summary>
    public void MarkSeen(string templateType) {
        PlayerPrefs.SetInt(PrefsPrefix + templateType, 1);
        PlayerPrefs.Save();
    }

    /// <summary>Resets all tutorial flags — useful for QA and the settings screen.</summary>
    public void ResetAll() {
        foreach (TemplateType t in System.Enum.GetValues(typeof(TemplateType)))
            PlayerPrefs.DeleteKey(PrefsPrefix + t.ToString());
        PlayerPrefs.Save();
        Debug.Log("[TutorialManager] All tutorial flags reset.");
    }
}
