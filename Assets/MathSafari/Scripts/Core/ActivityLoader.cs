using Newtonsoft.Json.Linq;
using UnityEngine;
using MathSafari;

public class ActivityLoader : MonoBehaviour {
    [SerializeField] private Transform _templateParent;
    private GameObject _currentInstance;
    private IActivityTemplate _currentTemplate;
    private float _activityStartTime;

    public void SetTemplateParent(Transform parent) => _templateParent = parent;

#if TRAILER_CAPTURE
    private GameObject _showcaseInstance;

    // Trailer-only: mount a template purely for display — populate it but do NOT
    // subscribe to OnComplete, so intro templates that auto-finish never trigger
    // the reward screen or the auto-advance flow. Lets the showcase step through
    // every template cleanly.
    public void ShowcaseMount(ActivityData data) {
        if (_showcaseInstance != null) {
            var old = _showcaseInstance.GetComponent<IActivityTemplate>();
            if (old != null) old.OnExit(); else Destroy(_showcaseInstance);
            _showcaseInstance = null;
        }

        string prefabName = "Template_" + data.templateType;
        var prefab = Resources.Load<GameObject>("Prefabs/Templates/" + prefabName);
        if (prefab == null) { Debug.LogError($"[Showcase] Prefab not found: {prefabName}"); return; }

        _showcaseInstance = Instantiate(prefab, _templateParent);
        var t = _showcaseInstance.GetComponent<IActivityTemplate>();
        if (t == null) { Debug.LogError($"[Showcase] No IActivityTemplate on {prefabName}"); return; }

        JToken td = (data.extraFields != null && data.extraFields.ContainsKey("templateData"))
            ? data.extraFields["templateData"] : null;
        t.Populate(td, data);   // no OnComplete subscription — display only
        RefreshHUD();

        if (data.audio != null) {
            GameManager.Instance.Audio.PlayNarration(data.audio.narration);
            GameManager.Instance.Audio.PlayMusic(data.audio.bgMusic);
        }
    }
#endif

    public void LoadActivity(ActivityData data) {
        if (_currentTemplate != null) {
            _currentTemplate.OnComplete -= HandleActivityComplete;
            _currentTemplate = null;
        }
        // Exit via the template rather than a raw Destroy: OnExit stops the voice
        // NOW and marks the template as exited, so its deferred OnDestroy won't
        // stop the next activity's question VO. (_currentTemplate is already null
        // here on the reward-screen path — HandleActivityComplete cleared it —
        // so resolve the template from the instance.)
        if (_currentInstance != null) {
            var oldTemplate = _currentInstance.GetComponent<IActivityTemplate>();
            if (oldTemplate != null) oldTemplate.OnExit();
            else Destroy(_currentInstance);
            _currentInstance = null;
        }

        string prefabName = "Template_" + data.templateType;
        GameObject prefab = Resources.Load<GameObject>("Prefabs/Templates/" + prefabName);
        if (prefab == null) {
            Debug.LogError($"[ActivityLoader] Prefab not found: {prefabName}");
            return;
        }

        _currentInstance = Instantiate(prefab, _templateParent);

        _currentTemplate = _currentInstance.GetComponent<IActivityTemplate>();
        if (_currentTemplate == null) {
            Debug.LogError($"[ActivityLoader] No IActivityTemplate component on {prefabName}");
            return;
        }

        if (data.extraFields != null && data.extraFields.ContainsKey("templateData")) {
            _currentTemplate.Populate(data.extraFields["templateData"], data);
        } else {
            Debug.LogWarning($"[ActivityLoader] No templateData found for {data.activityId}");
            _currentTemplate.Populate(null, data);
        }

        _currentTemplate.OnComplete += HandleActivityComplete;
        _activityStartTime = Time.realtimeSinceStartup;

        // Pre-warm question VO for fast playback (fire-and-forget)
        PrewarmVoice(data);

        RefreshHUD();

        if (data.audio != null) {
            GameManager.Instance.Audio.PlayNarration(data.audio.narration);
            GameManager.Instance.Audio.PlayMusic(data.audio.bgMusic);
        }
    }

    private void HandleActivityComplete(int starsEarned) {
        if (_currentTemplate != null) {
            _currentTemplate.OnComplete -= HandleActivityComplete;
            _currentTemplate = null;
        }

        var curriculum = GameManager.Instance.Curriculum;
        var current    = curriculum.CurrentActivity;
        float duration = Time.realtimeSinceStartup - _activityStartTime;

        GameManager.Instance.Progress.RecordCompletion(
            current, curriculum.CurrentUnit?.unitId, starsEarned,
            wrongAnswers: 0, durationSeconds: duration);

        if (PlaySession.CurrentMode == PlaySession.Mode.Path)
            GameManager.Instance.Progress.SavePathPosition(
                curriculum.CurrentUnit?.unitId, current.activityId);

        if (current.audio != null)
            GameManager.Instance.Audio.PlaySFX(
                starsEarned > 0 ? current.audio.sfxSuccess : current.audio.sfxFail);

        var rewardUI = FindFirstObjectByType<StarRewardUI>(FindObjectsInactive.Include);
        if (rewardUI != null) {
            rewardUI.Show(starsEarned, current.starsAvailable, AdvanceToNext);
        } else {
            AdvanceToNext();
        }
    }

    private void AdvanceToNext() {
        // Session queue (learning path / topic play) takes priority.
        if (PlaySession.CurrentMode != PlaySession.Mode.None) {
            var next = PlaySession.HasNext ? PlaySession.Advance() : null;
            if (next != null) {
                GameManager.Instance.Curriculum.SetActivity(next.unitId, next.activity.activityId);
                LoadActivity(next.activity);
            } else {
                string returnScreen = PlaySession.ReturnScene;
                PlaySession.Clear();
                GameManager.Instance.Screens.Show(returnScreen);
            }
            return;
        }

        // No session queue: fall back to sequential-unit flow.
        var nextActivity = GameManager.Instance.Curriculum.GetNextActivity();
        if (nextActivity != null) {
            GameManager.Instance.Curriculum.SetActivity(
                GameManager.Instance.Curriculum.CurrentUnit.unitId, nextActivity.activityId);
            LoadActivity(nextActivity);
        } else {
            GameManager.Instance.Screens.Show("UnitMap");
        }
    }

    // Try to extract the "question" field from templateData for voice pre-warming.
    // Covers all templates that have a top-level "question" key in their data JSON.
    private void PrewarmVoice(ActivityData data) {
        if (data?.extraFields == null || !data.extraFields.ContainsKey("templateData")) return;
        try {
            var token    = data.extraFields["templateData"];
            var question = token?["question"]?.Value<string>();
            if (!string.IsNullOrWhiteSpace(question))
                VoiceGuide.Instance?.PrewarmQuestion(question);
        } catch { /* best-effort */ }
    }

    private void RefreshHUD() {
        var hud = FindFirstObjectByType<HUD>(FindObjectsInactive.Include);
        if (hud != null) hud.Refresh();
    }
}
