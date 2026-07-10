using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using MathSafari;

public class MainMenuController : MonoBehaviour {
    [SerializeField] private Button   _playButton;      // "Continue" — guided learning path
    [SerializeField] private Button   _topicsButton;    // pick a topic by grade
    [SerializeField] private Button   _worldsButton;    // classic unit map
    [SerializeField] private Button   _settingsButton;
    [SerializeField] private TMP_Text _activitiesCompletedText;
    [SerializeField] private TMP_Text _starsCollectedText;

    private IEnumerator Start() {
        _playButton.onClick.AddListener(OnContinuePath);
        if (_topicsButton != null)  _topicsButton.onClick.AddListener(() => Load("Topics"));
        if (_worldsButton != null)  _worldsButton.onClick.AddListener(() => Load("UnitMap"));
        if (_settingsButton != null) _settingsButton.onClick.AddListener(OnSettings);

        yield return new WaitUntil(() =>
            GameManager.Instance != null && GameManager.Instance.Path.IsBuilt);
        RefreshPathProgress();
    }

    private void RefreshPathProgress() {
        var (done, total) = GameManager.Instance.Path.GetPathProgress();
        int stars = GameManager.Instance.Progress.GetTotalStars();

        if (_activitiesCompletedText != null) {
            _activitiesCompletedText.text = $"{done}/{total}";
        }
        if (_starsCollectedText != null) {
            _starsCollectedText.text = stars.ToString();
        }
    }

    private void OnContinuePath() {
        var path = GameManager.Instance.Path;
        if (!path.IsBuilt) return;

        var queue = path.GetSessionQueue(10);
        if (queue.Count == 0) return;

        PlaySession.StartPath(queue);
        GameManager.Instance.Curriculum.SetActivity(queue[0].unitId, queue[0].activity.activityId);
        Load("Game");
    }

    private void Load(string screen) => GameManager.Instance.Screens.Show(screen);

    private void OnSettings() {
        Debug.Log("[MainMenu] Settings not yet implemented.");
    }
}
