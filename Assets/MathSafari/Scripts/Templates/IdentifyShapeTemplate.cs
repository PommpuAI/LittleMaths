using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using LeanTweenNew;

public class IdentifyShapeTemplate : BaseTemplate {
    [SerializeField] private TMP_Text        _questionText;
    [SerializeField] private GridLayoutGroup _grid;
    [SerializeField] private GameObject      _tapCardPrefab;
    [SerializeField] private Button          _checkButton;
    [SerializeField] private TMP_Text        _feedbackText;

    private IdentifyShapeData _data;
    private HashSet<int>      _selectedIndices = new();
    private List<TapCard>     _cards = new();
    private bool              _completed;

    protected override string GetVoicePrompt() => _data?.question;

    protected override void OnPopulate(JToken data) {
        _data = data.ToObject<IdentifyShapeData>();
        _selectedIndices.Clear();
        _cards.Clear();
        _completed = false;
        _questionText.text = _data.question;
        if (_feedbackText != null) _feedbackText.text = string.Empty;

        foreach (Transform child in _grid.transform) Destroy(child.gameObject);

        for (int i = 0; i < _data.shapesToShow.Count; i++) {
            var item = _data.shapesToShow[i];
            var card = Instantiate(_tapCardPrefab, _grid.transform);
            BaseTemplate.EnableInstance(card);
            var tc   = card.GetComponent<TapCard>();
            _cards.Add(tc);
            if (tc == null) {
                Debug.LogError("IdentifyShapeTemplate: TapCard component missing on tap card prefab; skipping card wiring.");
                continue;
            }
            SpriteLoader.Load(item.sprite, s => { if (tc != null) tc.SetSprite(s); });
            int captured = i;
            tc.OnTap += () => ToggleSelect(captured);
        }

        _checkButton.onClick.RemoveAllListeners();
        _checkButton.onClick.AddListener(CheckAnswer);
    }

    private void ToggleSelect(int idx) {
        if (_completed) return;

        // Reset feedback indicators whenever child modifies their selection
        foreach (var c in _cards) c.HideFeedback();

        if (_selectedIndices.Contains(idx)) { _selectedIndices.Remove(idx); _cards[idx].Deselect(); }
        else                                { _selectedIndices.Add(idx);    _cards[idx].Select();   }

        // Auto-complete the moment the selection is exactly right — all target
        // shapes tapped and no wrong ones — without waiting for the Check button.
        if (IsSelectionCorrect()) {
            VoiceGuide.Instance?.Stop();
            HandleCorrect();
        }
    }

    private bool IsSelectionCorrect() {
        bool allTargetsSelected = _data.shapesToShow
            .Select((item, i) => (item, i))
            .Where(x => x.item.isTarget)
            .All(x => _selectedIndices.Contains(x.i));
        bool noWrongSelected = _data.shapesToShow
            .Select((item, i) => (item, i))
            .Where(x => !x.item.isTarget)
            .All(x => !_selectedIndices.Contains(x.i));
        return allTargetsSelected && noWrongSelected;
    }

    private void ShowCardFeedback() {
        for (int i = 0; i < _cards.Count; i++) {
            bool isTarget = _data.shapesToShow[i].isTarget;
            bool isSelected = _selectedIndices.Contains(i);
            if (isSelected) {
                _cards[i].ShowFeedback(isTarget);
            } else {
                _cards[i].HideFeedback();
            }
        }
    }

    private void HandleCorrect() {
        _completed = true;
        ShowCardFeedback();
        if (_feedbackText != null) _feedbackText.text = "Great job!";
        _checkButton.interactable = false;
        LeanTween.delayedCall(gameObject, 1.2f, () => Complete(true));
    }

    private void CheckAnswer() {
        if (_completed) return;
        VoiceGuide.Instance?.Stop();
        ShowCardFeedback();

        if (IsSelectionCorrect()) {
            HandleCorrect();
        } else {
            RecordWrong();
            if (_feedbackText != null) _feedbackText.text = "Try again!";

            // After 2 seconds: reset only the wrong selections automatically
            LeanTween.delayedCall(gameObject, 2f, () => {
                for (int i = 0; i < _cards.Count; i++) {
                    bool isTarget = _data.shapesToShow[i].isTarget;
                    bool isSelected = _selectedIndices.Contains(i);
                    if (isSelected && !isTarget) {
                        _selectedIndices.Remove(i);
                        _cards[i].Deselect();
                        _cards[i].HideFeedback();
                    }
                }
            });
        }
    }

    // Hint after 3 wrong / inactivity: tap the first correct shape not yet selected.
    protected override void ShowHint() {
        if (_data?.shapesToShow == null) return;
        for (int i = 0; i < _data.shapesToShow.Count && i < _cards.Count; i++) {
            if (_data.shapesToShow[i].isTarget && !_selectedIndices.Contains(i)) {
                var card = _cards[i];
                if (card != null) HandGestureUI.Instance?.ShowTap(card.GetComponent<RectTransform>());
                return;
            }
        }
    }

    protected override int CalculateStars(bool allCorrect) {
        if (!allCorrect) return 0;
        int max = _meta != null ? _meta.starsAvailable : 3;
        if (_wrongAnswers == 0) return max;
        if (_wrongAnswers == 1) return Mathf.Max(1, max - 1);
        return 1;
    }
}
