using UnityEngine;

public class ActivityLoader : MonoBehaviour {
    [SerializeField] private Transform _templateParent;
    private GameObject _currentInstance;
    private IActivityTemplate _currentTemplate;
    private float _activityStartTime;

    public void SetTemplateParent(Transform parent) => _templateParent = parent;

    public void LoadActivity(ActivityData data) {
        if (_currentTemplate != null) {
            _currentTemplate.OnComplete -= HandleActivityComplete;
            _currentTemplate = null;
        }
        if (_currentInstance != null) Destroy(_currentInstance);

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

    private void RefreshHUD() {
        var hud = FindFirstObjectByType<HUD>(FindObjectsInactive.Include);
        if (hud != null) hud.Refresh();
    }
}
