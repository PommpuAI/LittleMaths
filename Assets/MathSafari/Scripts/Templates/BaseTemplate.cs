using System;
using Newtonsoft.Json.Linq;
using UnityEngine;
using LeanTweenNew;

/// <summary>
/// Base class for all activity templates. Handles:
///   - Populate lifecycle (OnPopulate → voice question → tutorial check → inactivity watch)
///   - Wrong-answer tracking with hint trigger after WrongAnswerHintThreshold attempts
///   - Inactivity: re-speaks question + calls ShowHint() after 10 s of no input
///   - Tutorial: shows hand gesture on first-ever play of this template type
///   - Star calculation (overrideable)
///
/// Template authors override:
///   OnPopulate(JToken)          — parse data and build UI
///   GetVoicePrompt()            — return the question text for TTS
///   ShowHint()                  — show hand gesture pointing to the correct answer
///   ShowTutorial(Action onDone) — show hand gesture tutorial; call onDone when finished
/// </summary>
public abstract class BaseTemplate : MonoBehaviour, IActivityTemplate {
    public event Action<int> OnComplete;

    protected ActivityData _meta;
    protected int          _wrongAnswers;

    private const int HintThreshold = 3;   // wrong answers before hint gesture

    // ── IActivityTemplate ────────────────────────────────────────────────────

    public virtual void Populate(JToken data, ActivityData meta) {
        _meta         = meta;
        _wrongAnswers = 0;

        if (data != null) OnPopulate(data);
        else Debug.LogWarning($"[{GetType().Name}] Null templateData for {meta?.activityId}");

        string tplType    = meta?.templateType;
        bool showTutorial = !string.IsNullOrEmpty(tplType) &&
                            TutorialManager.Instance != null &&
                            !TutorialManager.Instance.HasSeen(tplType);

        if (showTutorial) {
            TutorialManager.Instance.MarkSeen(tplType);
            // Speak question first; after it finishes, speak tutorial phrase then show gesture.
            VoiceGuide.Instance?.SpeakQuestion(GetVoicePrompt(), () => {
                VoiceGuide.Instance?.SpeakTutorial();
                LeanTween.delayedCall(gameObject, 2f, () => ShowTutorial(OnTutorialDone));
            });
        } else {
            // Inactivity watch starts only after the question VO finishes so the
            // timer doesn't count down while the child is still listening.
            VoiceGuide.Instance?.SpeakQuestion(GetVoicePrompt(), StartInactivityWatch);
        }
    }

    public virtual void OnExit() {
        InactivityMonitor.Instance?.Unregister();
        HandGestureUI.Instance?.Hide();
        Destroy(gameObject);
    }

    // ── Override points ──────────────────────────────────────────────────────

    protected abstract void OnPopulate(JToken data);

    /// <summary>The question text spoken by TTS when the activity starts. Return null to skip.</summary>
    protected virtual string GetVoicePrompt() => null;

    /// <summary>Called after WrongAnswerHintThreshold wrong answers or after inactivity timeout.</summary>
    protected virtual void ShowHint() { }

    /// <summary>
    /// Show a hand-gesture tutorial for first-time players.
    /// Call onDone when the gesture finishes so inactivity monitoring can begin.
    /// Default implementation skips straight to onDone.
    /// </summary>
    protected virtual void ShowTutorial(Action onDone) => onDone?.Invoke();

    // ── Helpers for template implementations ─────────────────────────────────

    /// <summary>
    /// Call this instead of incrementing _wrongAnswers directly.
    /// Handles TTS feedback, hint threshold, and inactivity reset.
    /// </summary>
    protected void RecordWrong() {
        _wrongAnswers++;
        InactivityMonitor.Instance?.Reset();
        GameManager.Instance?.Audio.PlayWrong();

        if (_wrongAnswers >= HintThreshold) {
            VoiceGuide.Instance?.SpeakHint();
            HandGestureUI.Instance?.Hide();
            LeanTween.delayedCall(gameObject, 0.8f, ShowHint);
        } else {
            VoiceGuide.Instance?.SpeakWrong();
        }
    }

    /// <summary>
    /// Call this when the child answers correctly.
    /// Fires OnComplete with calculated stars.
    /// </summary>
    protected void Complete(bool allCorrect) {
        InactivityMonitor.Instance?.Unregister();
        HandGestureUI.Instance?.Hide();

        int stars = CalculateStars(allCorrect);
        GameManager.Instance?.Audio.PlayCorrect();
        VoiceGuide.Instance?.SpeakCorrect();
        OnComplete?.Invoke(stars);
    }

    protected virtual int CalculateStars(bool allCorrect) {
        if (!allCorrect) return 0;
        int max = _meta != null ? _meta.starsAvailable : 3;
        if (_wrongAnswers == 0) return max;
        if (_wrongAnswers == 1) return Mathf.Max(1, max - 1);
        return 1;
    }

    protected Color ParseColor(string hex, Color fallback) =>
        ColorUtility.TryParseHtmlString(hex, out Color c) ? c : fallback;

    // Activates an instantiated sub-prefab and ensures all Behaviour components are enabled.
    public static void EnableInstance(GameObject go) {
        go.SetActive(true);
        foreach (var b in go.GetComponentsInChildren<Behaviour>(true))
            b.enabled = true;
    }

    // ── Private ──────────────────────────────────────────────────────────────

    private void OnTutorialDone() {
        StartInactivityWatch();
    }

    protected void StartInactivityWatch() {
        InactivityMonitor.Instance?.Register(OnInactive);
    }

    private void OnInactive() {
        VoiceGuide.Instance?.SpeakInactivity(GetVoicePrompt());
        ShowHint();
    }
}
