using TMPro;
using UnityEngine;
using UnityEngine.UI;
using MathSafari;

public class ActivityListPanel : MonoBehaviour {
    [SerializeField] private GameObject  _panel;
    [SerializeField] private Transform   _activityGrid;
    [SerializeField] private GameObject  _activityButtonPrefab;
    [SerializeField] private TMP_Text    _unitTitleText;
    [SerializeField] private Button      _closeButton;

    public void Show(UnitData unit) {
        // Panel is authored inactive in the prefab; no Awake-time hide needed.
        _panel.SetActive(true);
        _closeButton.onClick.RemoveAllListeners();
        _closeButton.onClick.AddListener(() => _panel.SetActive(false));
        _unitTitleText.text = unit.unitTitle;

        foreach (Transform child in _activityGrid) Destroy(child.gameObject);

        int earnedTotal = 0;
        foreach (var activity in unit.activities) {
            int earned = GameManager.Instance.Progress.GetActivityStars(activity.activityId);
            // Unlock check uses stars earned BEFORE this activity — its own stars
            // must not count toward unlocking itself.
            bool unlocked = earnedTotal >= activity.starsRequired;
            earnedTotal += earned;

            var go  = Instantiate(_activityButtonPrefab, _activityGrid);
            BaseTemplate.EnableInstance(go);
            var btn = go.GetComponent<Button>();
            var lbl = go.GetComponentInChildren<TMP_Text>();
            if (lbl != null) lbl.text = activity.title;
            btn.interactable = unlocked;

            // Star indicator
            var starsText = go.transform.Find("StarsText")?.GetComponent<TMP_Text>();
            if (starsText != null) starsText.text = $"{earned}/{activity.starsAvailable} stars";

            if (unlocked) {
                var unitId     = unit.unitId;
                var activityId = activity.activityId;
                btn.onClick.AddListener(() => {
                    _panel.SetActive(false);
                    // Queue the rest of the unit from this activity onward.
                    var queue = new System.Collections.Generic.List<ActivityRef>();
                    int start = unit.activities.FindIndex(a => a.activityId == activityId);
                    for (int i = start; i >= 0 && i < unit.activities.Count; i++)
                        queue.Add(new ActivityRef(unitId, unit.activities[i]));
                    PlaySession.StartUnit(unitId, queue);
                    GameManager.Instance.Curriculum.SetActivity(unitId, activityId);
                    GameManager.Instance.Screens.Show("Game");
                });
            }
        }
    }
}
