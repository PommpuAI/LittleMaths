using System.Collections;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.UI;

public class TemplateTestBridge : MonoBehaviour {
    [Header("Which activity to test")]
    public string unitId     = "unit_07";
    public string activityId = "u07_a001";

    [Header("Where to mount the template (leave null → uses this RectTransform)")]
    public RectTransform templateParent;

    private CurriculumRoot _root;
    private UnitData       _unit;
    private ActivityData   _currentActivity;
    private GameObject     _currentInstance;

    IEnumerator Start() {
        if (templateParent == null)
            templateParent = GetComponent<RectTransform>()
                          ?? gameObject.AddComponent<RectTransform>();

        var ta = Resources.Load<TextAsset>("Data/curriculum");
        if (ta == null) {
            Debug.LogError("[TestBridge] Resources/Data/curriculum TextAsset not found.");
            yield break;
        }
        yield return null;
        _root = JsonConvert.DeserializeObject<CurriculumRoot>(ta.text);
        _unit = _root.curriculum.units.Find(u => u.unitId == unitId);

        var activity = _unit?.activities.Find(a => a.activityId == activityId);
        if (activity == null) {
            Debug.LogError($"[TestBridge] Activity not found: {unitId}/{activityId}");
            yield break;
        }

        LoadActivity(activity);
    }

    void LoadActivity(ActivityData activity) {
        _currentActivity = activity;

        if (_currentInstance != null) Destroy(_currentInstance);

        string prefabName = "Template_" + activity.templateType;
        var prefab = Resources.Load<GameObject>("Prefabs/Templates/" + prefabName);
        if (prefab == null) {
            Debug.LogError($"[TestBridge] Prefab not found: Resources/Prefabs/Templates/{prefabName}");
            return;
        }

        _currentInstance = Instantiate(prefab, templateParent);

        var template = _currentInstance.GetComponent<IActivityTemplate>();
        if (template == null) {
            Debug.LogError($"[TestBridge] {prefabName} has no IActivityTemplate component.");
            return;
        }

        JToken templateData = null;
        if (activity.extraFields != null && activity.extraFields.ContainsKey("templateData"))
            templateData = activity.extraFields["templateData"];

        template.Populate(templateData, activity);
        template.OnComplete += starsEarned => StartCoroutine(OnActivityComplete(starsEarned));

        Debug.Log($"[TestBridge] Loaded: {activity.title} ({activity.templateType})");
    }

    IEnumerator OnActivityComplete(int starsEarned) {
        Debug.Log($"[TestBridge] Complete! Stars: {starsEarned}");

        // Destroy template immediately so it doesn't cover the reward screen
        if (_currentInstance != null) {
            Destroy(_currentInstance);
            _currentInstance = null;
        }

        // Wait one frame so Destroy is processed before we show the overlay
        yield return null;

        // Find StarRewardUI even if its root GameObject is currently inactive
        var rewardUI = FindFirstObjectByType<StarRewardUI>(FindObjectsInactive.Include);

        if (rewardUI != null) {
            // Move StarRewardUI to the top of the Canvas so it renders above everything
            var canvas = FindFirstObjectByType<Canvas>();
            if (canvas != null)
                rewardUI.transform.SetParent(canvas.transform, false);
            rewardUI.transform.SetAsLastSibling();

            int available = _currentActivity?.starsAvailable ?? 3;
            rewardUI.Show(starsEarned, available, AdvanceToNext);
        } else {
            Debug.LogWarning("[TestBridge] No StarRewardUI found in scene — skipping reward screen.");
            AdvanceToNext();
        }
    }

    void AdvanceToNext() {
        if (_unit == null) return;

        int idx = _unit.activities.FindIndex(a => a.activityId == _currentActivity.activityId);
        if (idx >= 0 && idx + 1 < _unit.activities.Count) {
            var next = _unit.activities[idx + 1];
            Debug.Log($"[TestBridge] Advancing to: {next.title}");
            LoadActivity(next);
        } else {
            Debug.Log("[TestBridge] No more activities in this unit.");
        }
    }
}
