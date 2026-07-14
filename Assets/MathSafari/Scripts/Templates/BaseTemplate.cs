using System;
using Newtonsoft.Json.Linq;
using UnityEngine;
using LeanTweenNew;
using MathSafari;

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
    private   bool         _exited;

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
                if (this == null || gameObject == null) return;
                VoiceGuide.Instance?.SpeakTutorial();
                LeanTween.delayedCall(gameObject, 2f, () => {
                    if (this != null && gameObject != null) {
                        ShowTutorial(OnTutorialDone);
                    }
                });
            });
        } else {
            // Inactivity watch starts only after the question VO finishes so the
            // timer doesn't count down while the child is still listening.
            VoiceGuide.Instance?.SpeakQuestion(GetVoicePrompt(), () => {
                if (this != null && gameObject != null) {
                    StartInactivityWatch();
                    OnQuestionVoiceDone();
                }
            });
        }
    }

    public virtual void OnExit() {
        _exited = true;
        InactivityMonitor.Instance?.Unregister();
        HandGestureUI.Instance?.Hide();
        VoiceGuide.Instance?.Stop();
        Destroy(gameObject);
    }

    protected virtual void OnDestroy() {
        // If OnExit already cleaned up, skip: Destroy() defers OnDestroy to end of
        // frame, by which time the NEXT activity may have started its question VO —
        // stopping the voice here would silence it.
        if (_exited) return;
        InactivityMonitor.Instance?.Unregister();
        HandGestureUI.Instance?.Hide();
        VoiceGuide.Instance?.Stop();
    }

    // ── Override points ──────────────────────────────────────────────────────

    protected abstract void OnPopulate(JToken data);

    /// <summary>The question text spoken by TTS when the activity starts. Return null to skip.</summary>
    protected virtual string GetVoicePrompt() => null;

    /// <summary>Called after WrongAnswerHintThreshold wrong answers or after inactivity timeout.</summary>
    protected virtual void ShowHint() { }

    /// <summary>
    /// Called once the opening question VO has finished (after the tutorial on
    /// first-ever play). Lets passive templates auto-advance without a button.
    /// </summary>
    protected virtual void OnQuestionVoiceDone() { }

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

        VoiceGuide.Instance?.Stop();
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
    /// <summary>
    /// Speaks a recap of the child's answer (e.g. "3 giraffes!", "2 plus 3 equals 5!")
    /// and fires Complete(true) 0.3 s after the VO finishes. Falls back to a plain
    /// delayed Complete when there is nothing to speak.
    /// </summary>
    protected void CompleteWithRecap(string recapVO, float fallbackDelay = 1.2f) {
        if (!string.IsNullOrEmpty(recapVO) && VoiceGuide.Instance != null) {
            VoiceGuide.Instance.SpeakQuestion(recapVO, () => {
                if (this != null && gameObject != null)
                    LeanTween.delayedCall(gameObject, 0.3f, () => Complete(true));
            });
        } else {
            LeanTween.delayedCall(gameObject, fallbackDelay, () => Complete(true));
        }
    }

    protected void Complete(bool allCorrect) {
        InactivityMonitor.Instance?.Unregister();
        HandGestureUI.Instance?.Hide();

        int stars = CalculateStars(allCorrect);
        GameManager.Instance?.Audio.PlayCorrect();
        VoiceGuide.Instance?.Stop();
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

    protected virtual void Start() {
        #if UNITY_EDITOR || DEVELOPMENT_BUILD
        CreateDebugCompleteButton();
        #endif
    }

    protected virtual void Update() {
        #if UNITY_EDITOR || DEVELOPMENT_BUILD
        if (Input.GetKeyDown(KeyCode.C)) {
            Debug.Log($"[BaseTemplate] Keyboard shortcut: Completing level immediately.");
            Complete(true);
        }
        #endif
    }

    private void CreateDebugCompleteButton() {
        var canvas = GetComponentInParent<Canvas>();
        if (canvas == null) canvas = FindFirstObjectByType<Canvas>();
        if (canvas == null) return;

        var btnGO = new GameObject("DebugCompleteButton", typeof(RectTransform), typeof(CanvasRenderer), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.Button));
        var btnRT = btnGO.GetComponent<RectTransform>();
        btnRT.SetParent(canvas.transform, false);
        
        btnRT.anchorMin = new Vector2(1f, 0f);
        btnRT.anchorMax = new Vector2(1f, 0f);
        btnRT.pivot = new Vector2(1f, 0f);
        btnRT.anchoredPosition = new Vector2(-10f, 10f); // bottom-right corner offset
        btnRT.sizeDelta = new Vector2(120f, 40f);

        var img = btnGO.GetComponent<UnityEngine.UI.Image>();
        img.color = new Color(0.8f, 0.2f, 0.2f, 0.7f); // semi-transparent red

        var textGO = new GameObject("Text", typeof(RectTransform), typeof(CanvasRenderer), typeof(TMPro.TextMeshProUGUI));
        var textRT = textGO.GetComponent<RectTransform>();
        textRT.SetParent(btnRT, false);
        textRT.anchorMin = Vector2.zero;
        textRT.anchorMax = Vector2.one;
        textRT.sizeDelta = Vector2.zero;
        
        var txt = textGO.GetComponent<TMPro.TextMeshProUGUI>();
        txt.text = "SKIP LEVEL";
        txt.fontSize = 14;
        txt.fontStyle = TMPro.FontStyles.Bold;
        txt.alignment = TMPro.TextAlignmentOptions.Center;
        txt.color = Color.white;

        var btn = btnGO.GetComponent<UnityEngine.UI.Button>();
        btn.onClick.AddListener(() => {
            Debug.Log($"[BaseTemplate] Debug button: Completing activity immediately!");
            Complete(true);
        });
    }

    // ── Private ──────────────────────────────────────────────────────────────

    private void OnTutorialDone() {
        StartInactivityWatch();
        OnQuestionVoiceDone();
    }

    protected void StartInactivityWatch() {
        InactivityMonitor.Instance?.Register(OnInactive);
    }

    private void OnInactive() {
        VoiceGuide.Instance?.SpeakInactivity(GetVoicePrompt());
        ShowHint();
    }
}
