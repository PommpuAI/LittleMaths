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

    protected override void OnPopulate(JToken data) {
        _data = data.ToObject<CountAndTapData>();
        _selected.Clear();
        _questionText.text = _data.question;
        if (_feedbackText != null) _feedbackText.text = string.Empty;

        foreach (Transform child in _grid.transform) Destroy(child.gameObject);

        foreach (var obj in _data.objects) {
            var card = Instantiate(_tapCardPrefab, _grid.transform);
            BaseTemplate.EnableInstance(card);
            var tc   = card.GetComponent<TapCard>();
            SpriteLoader.Load(obj.sprite, s => tc.SetSprite(s));
            var capturedObj = obj;
            tc.OnTap += () => ToggleSelect(capturedObj.id, tc);
        }

        _checkButton.onClick.RemoveAllListeners();
        _checkButton.onClick.AddListener(CheckAnswer);
    }

    private void ToggleSelect(string id, TapCard card) {
        if (_selected.Contains(id)) { _selected.Remove(id); card.Deselect(); }
        else                        { _selected.Add(id);    card.Select();   }
    }

    protected override string GetVoicePrompt() => _data?.question;

    private void CheckAnswer() {
        bool allTargetSelected  = _data.objects.Where(o =>  o.isTappable).All(o => _selected.Contains(o.id));
        bool noDistractorPicked = _data.objects.Where(o => !o.isTappable).All(o => !_selected.Contains(o.id));
        bool correct = allTargetSelected && noDistractorPicked;

        if (correct) {
            if (_feedbackText != null) _feedbackText.text = _data.feedbackCorrect;
            _checkButton.interactable = false;
            LeanTween.delayedCall(gameObject, 1.2f, () => Complete(true));
        } else {
            if (_feedbackText != null) _feedbackText.text = _data.feedbackWrong;
            RecordWrong();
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
