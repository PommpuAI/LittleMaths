using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Topics scene: one tab per grade, a scrollable grid of topic cards below.
/// Tapping a topic queues its unplayed activities and jumps into the Game scene.
/// </summary>
public class TopicListController : MonoBehaviour {
    [SerializeField] private Transform  _gradeTabBar;
    [SerializeField] private GameObject _gradeTabPrefab;
    [SerializeField] private Transform  _topicGrid;
    [SerializeField] private GameObject _topicCardPrefab;
    [SerializeField] private Button     _backButton;

    private const string ALL_GRADES = "ALL";
    private string _selectedGrade = ALL_GRADES;

    private readonly System.Collections.Generic.Dictionary<string, Image> _tabImages = new();
    private static readonly Color TabIdle     = new Color(0.2f, 0.35f, 0.6f);
    private static readonly Color TabSelected = new Color(0.32f, 0.62f, 0.95f);

    IEnumerator Start() {
        if (_backButton != null) {
            _backButton.onClick.RemoveAllListeners();
            _backButton.onClick.AddListener(() =>
                GameManager.Instance.Screens.Show("MainMenu"));
        }

        yield return new WaitUntil(() =>
            GameManager.Instance != null && GameManager.Instance.Topics.IsLoaded);

        var catalog = GameManager.Instance.Topics.Catalog;
        BuildGradeTabs(catalog);
        BuildTopicGrid();
    }

    private void BuildGradeTabs(TopicCatalogRoot catalog) {
        foreach (Transform child in _gradeTabBar) Destroy(child.gameObject);
        _tabImages.Clear();

        AddTab("All Topics", ALL_GRADES);
        foreach (var grade in catalog.grades)
            AddTab($"{grade.label} ({grade.ageRange})", grade.gradeId);
        RefreshTabHighlight();
    }

    private void AddTab(string label, string gradeId) {
        var tab = Instantiate(_gradeTabPrefab, _gradeTabBar);
        BaseTemplate.EnableInstance(tab);
        var lbl = tab.GetComponentInChildren<TMP_Text>();
        if (lbl != null) lbl.text = label;
        var img = tab.GetComponent<Image>();
        if (img != null) _tabImages[gradeId] = img;
        var btn = tab.GetComponent<Button>();
        if (btn != null) {
            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(() => {
                _selectedGrade = gradeId;
                RefreshTabHighlight();
                BuildTopicGrid();
            });
        }
    }

    private void RefreshTabHighlight() {
        foreach (var kv in _tabImages)
            kv.Value.color = kv.Key == _selectedGrade ? TabSelected : TabIdle;
    }

    private void BuildTopicGrid() {
        foreach (Transform child in _topicGrid) Destroy(child.gameObject);

        var topicsMgr = GameManager.Instance.Topics;
        var topics = _selectedGrade == ALL_GRADES
            ? topicsMgr.Catalog.topics
            : topicsMgr.GetTopicsForGrade(_selectedGrade);
        var progress = GameManager.Instance.Progress;

        foreach (var topic in topics) {
            var cardGO = Instantiate(_topicCardPrefab, _topicGrid);
            BaseTemplate.EnableInstance(cardGO);
            var card = cardGO.GetComponent<TopicCard>();
            if (card == null) continue;

            var (completed, total, _) = GameManager.Instance.Topics.GetTopicProgress(topic.topicId, progress);
            var topicId = topic.topicId;
            card.Setup(topic, completed, total, () => PlayTopic(topicId));
        }
    }

    private void PlayTopic(string topicId) {
        var topics = GameManager.Instance.Topics;
        var progress = GameManager.Instance.Progress;
        var all = topics.GetActivities(topicId);
        if (all.Count == 0) return;

        // Queue unplayed activities first; if everything's done, replay from the start.
        var queue = new List<ActivityRef>();
        foreach (var a in all)
            if (progress.GetActivityStars(a.activity.activityId) == 0)
                queue.Add(a);
        if (queue.Count == 0) queue.AddRange(all);

        PlaySession.StartTopic(topicId, queue);
        GameManager.Instance.Curriculum.SetActivity(queue[0].unitId, queue[0].activity.activityId);
        GameManager.Instance.Screens.Show("Game");
    }
}
