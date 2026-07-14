using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using MathSafari;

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

    [System.Serializable]
    public struct TabTheme {
        public string gradeId;
        public Sprite buttonSprite;
        public Sprite iconSprite;
    }

    [SerializeField] private List<TabTheme> _tabThemes;

    private readonly Dictionary<string, GradeTab> _tabs = new();

    IEnumerator Start() {
        if (_backButton != null) {
            _backButton.onClick.RemoveAllListeners();
            _backButton.onClick.AddListener(() =>
                GameManager.Instance.Screens.Show("MainMenu"));
        }

        yield return new WaitUntil(() =>
            GameManager.Instance != null && GameManager.Instance.Topics.IsLoaded);

        VoiceGuide.Instance?.SpeakQuestion("Which topic should we explore today?");

        var catalog = GameManager.Instance.Topics.Catalog;
        BuildGradeTabs(catalog);
        BuildTopicGrid();
    }

    private void BuildGradeTabs(TopicCatalogRoot catalog) {
        foreach (Transform child in _gradeTabBar) Destroy(child.gameObject);
        _tabs.Clear();

        AddTab("All Topics", ALL_GRADES);
        foreach (var grade in catalog.grades)
            AddTab($"{grade.label} ({grade.ageRange})", grade.gradeId);
        RefreshTabHighlight();
        RebuildTabBarLayout();
    }

    private TabTheme GetThemeForGrade(string gradeId) {
        if (_tabThemes != null) {
            foreach (var theme in _tabThemes) {
                if (theme.gradeId == gradeId) return theme;
            }
        }
        return default;
    }

    private void AddTab(string label, string gradeId) {
        var tabGO = Instantiate(_gradeTabPrefab, _gradeTabBar);
        BaseTemplate.EnableInstance(tabGO);

        var tab = tabGO.GetComponent<GradeTab>();
        if (tab == null) tab = tabGO.AddComponent<GradeTab>();

        _tabs[gradeId] = tab;

        bool isSelected = (gradeId == _selectedGrade);

        var theme = GetThemeForGrade(gradeId);
        tab.Setup(label, theme.buttonSprite, theme.iconSprite, isSelected);
        RebuildTabBarLayout();

        var btn = tab.Button != null ? tab.Button : tabGO.GetComponent<Button>();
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
        foreach (var kv in _tabs) {
            var gradeId = kv.Key;
            var tab = kv.Value;
            if (tab != null) {
                tab.SetSelected(gradeId == _selectedGrade);
            }
        }
    }

    private void RebuildTabBarLayout() {
        StartCoroutine(CoRebuildLayout());
    }

    private IEnumerator CoRebuildLayout() {
        yield return null;
        if (_gradeTabBar == null) yield break;

        Canvas.ForceUpdateCanvases();

        foreach (Transform child in _gradeTabBar) {
            if (child is RectTransform childRect) {
                LayoutRebuilder.ForceRebuildLayoutImmediate(childRect);
            }
        }

        if (_gradeTabBar is RectTransform parentRect) {
            LayoutRebuilder.ForceRebuildLayoutImmediate(parentRect);
        }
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
