using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using LeanTweenNew;

public class CountAndTapTemplate : BaseTemplate {
    [SerializeField] private TMP_Text        _questionText;
    [SerializeField] private GridLayoutGroup _grid;
    [SerializeField] private GameObject      _tapCardPrefab;
    [SerializeField] private Button          _checkButton;
    [SerializeField] private TMP_Text        _feedbackText;

    private CountAndTapData _data;
    private HashSet<string> _selected = new();
    private List<TapCard>   _cards = new();
    private bool            _completed;

    protected override void OnPopulate(JToken data) {
        _data = data.ToObject<CountAndTapData>();
        _selected.Clear();
        _cards.Clear();
        _completed = false;
        _questionText.text = _data.question;
        if (_feedbackText != null) _feedbackText.text = string.Empty;

        foreach (Transform child in _grid.transform) Destroy(child.gameObject);

        // Adjust grid layout dynamically to handle high item counts by widening the grid horizontally.
        // We read the parent container's width dynamically so it spans the sides perfectly on both iPad and iPhone.
        int count = _data.objects.Count;
        Canvas.ForceUpdateCanvases();
        var parentRT = _grid.transform.parent as RectTransform;
        float maxW = parentRT != null ? parentRT.rect.width - 80f : 1500f;
        float maxH = parentRT != null ? parentRT.rect.height - 280f : 370f;
        float space = 10f;

        float finalCell = 80f;
        int finalCols = 5;

        // Try cell sizes from 160 down to 35 to find the largest fitting cell size
        for (float s = 160f; s >= 35f; s -= 5f) {
            int maxColsForWidth = Mathf.FloorToInt((maxW + space) / (s + space));
            int limitCols = Mathf.Min(count, maxColsForWidth);
            if (limitCols < 1) continue;

            for (int c = limitCols; c >= 1; c--) {
                int r = Mathf.CeilToInt((float)count / c);
                float h = r * s + (r - 1) * space;
                if (h <= maxH) {
                    finalCell = s;
                    finalCols = c;
                    goto Found;
                }
            }
        }
    Found:
        float finalSpace = finalCell > 100f ? 12f : (finalCell > 70f ? 8f : 6f);

        _grid.cellSize = new Vector2(finalCell, finalCell);
        _grid.spacing = new Vector2(finalSpace, finalSpace);
        _grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        _grid.constraintCount = finalCols;

        foreach (var obj in _data.objects) {
            var card = Instantiate(_tapCardPrefab, _grid.transform);
            BaseTemplate.EnableInstance(card);
            var tc   = card.GetComponent<TapCard>();
            _cards.Add(tc);
            SpriteLoader.Load(obj.sprite, s => tc.SetSprite(s));
            var capturedObj = obj;
            tc.OnTap += () => ToggleSelect(capturedObj.id, tc);
        }

        _checkButton.onClick.RemoveAllListeners();
        _checkButton.onClick.AddListener(CheckAnswer);
    }

    private void ToggleSelect(string id, TapCard card) {
        if (_completed) return;

        // Reset feedback indicators whenever child modifies their selection
        foreach (var c in _cards) {
            if (c != null) c.HideFeedback();
        }

        if (_selected.Contains(id)) { _selected.Remove(id); card.Deselect(); }
        else {
            _selected.Add(id);
            card.Select();
            if (_data.countOnTap) {
                // Auto-complete once every object is tapped — the recap VO
                // ("3 giraffes!") speaks the final count, so skip the number here.
                if (AllTargetsSelected()) { AutoCompleteIntro(); return; }
                // Otherwise count out loud with each tap: "1", "2", "3"…
                VoiceGuide.Instance?.SpeakNumber(_selected.Count);
            }
        }
    }

    private bool AllTargetsSelected() =>
        _data.objects.Where(o =>  o.isTappable).All(o =>  _selected.Contains(o.id)) &&
        _data.objects.Where(o => !o.isTappable).All(o => !_selected.Contains(o.id));

    // Intro activities have no distractors, so tapping the last object IS the
    // correct answer — celebrate immediately without waiting for the Check button.
    private void AutoCompleteIntro() {
        for (int i = 0; i < _cards.Count; i++) {
            if (_cards[i] != null && _selected.Contains(_data.objects[i].id))
                _cards[i].ShowFeedback(true);
        }
        HandleCorrect();
    }

    protected override string GetVoicePrompt() => _data?.question;

    // Shared success flow for both the Check button and intro auto-complete:
    // recap VO ("3 giraffes!") first, then the reward screen 0.3 s after it ends.
    private void HandleCorrect() {
        _completed = true;
        if (_feedbackText != null) _feedbackText.text = _data.feedbackCorrect;
        _checkButton.interactable = false;
        CompleteWithRecap(_data.successVO);
    }

    private void CheckAnswer() {
        VoiceGuide.Instance?.Stop();
        bool allTargetSelected  = _data.objects.Where(o =>  o.isTappable).All(o => _selected.Contains(o.id));
        bool noDistractorPicked = _data.objects.Where(o => !o.isTappable).All(o => !_selected.Contains(o.id));
        bool correct = allTargetSelected && noDistractorPicked;

        // Display correct/wrong feedback on the cards
        for (int i = 0; i < _cards.Count; i++) {
            if (_cards[i] == null) continue;
            bool isTarget = _data.objects[i].isTappable;
            bool isSelected = _selected.Contains(_data.objects[i].id);
            if (isSelected) {
                _cards[i].ShowFeedback(isTarget);
            } else {
                _cards[i].HideFeedback();
            }
        }

        if (correct) {
            HandleCorrect();
        } else {
            if (_feedbackText != null) _feedbackText.text = _data.feedbackWrong;
            RecordWrong();

            // Reset only the wrong selections automatically after 2 seconds
            LeanTween.delayedCall(gameObject, 2f, () => {
                for (int i = 0; i < _cards.Count; i++) {
                    if (_cards[i] == null) continue;
                    bool isTarget = _data.objects[i].isTappable;
                    bool isSelected = _selected.Contains(_data.objects[i].id);
                    if (isSelected && !isTarget) {
                        _selected.Remove(_data.objects[i].id);
                        _cards[i].Deselect();
                        _cards[i].HideFeedback();
                    }
                }
            });
        }
    }

    // Hint: tap on the first un-selected tappable card
    protected override void ShowHint() {
        var firstUnselected = _data.objects.FirstOrDefault(o => o.isTappable && !_selected.Contains(o.id));
        if (firstUnselected == null) return;
        int idx = _data.objects.IndexOf(firstUnselected);
        if (idx < 0 || idx >= _grid.transform.childCount) return;
        var cardRT = _grid.transform.GetChild(idx).GetComponent<RectTransform>();
        if (cardRT != null) HandGestureUI.Instance?.ShowTap(cardRT);
    }

    // Tutorial: tap gesture on the first card
    protected override void ShowTutorial(System.Action onDone) {
        if (_grid.transform.childCount == 0) { onDone?.Invoke(); return; }
        var cardRT = _grid.transform.GetChild(0).GetComponent<RectTransform>();
        if (cardRT != null) HandGestureUI.Instance?.ShowTap(cardRT, onDone);
        else onDone?.Invoke();
    }
}
