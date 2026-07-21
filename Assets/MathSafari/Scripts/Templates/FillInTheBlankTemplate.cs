using Newtonsoft.Json.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using LeanTweenNew;

public class FillInTheBlankTemplate : BaseTemplate {
    [SerializeField] private Transform   _sequenceRow;
    [SerializeField] private GameObject  _filledCardPrefab;
    [SerializeField] private GameObject  _blankCardPrefab;
    [SerializeField] private Button[]    _optionButtons;
    [SerializeField] private TMP_Text[]  _optionTexts;
    [SerializeField] private TMP_Text    _feedbackText;

    private FillInTheBlankData _data;
    private TMP_Text _blankFillText;
    private bool _answered;

    protected override string GetVoicePrompt() => _data?.question;

    protected override void OnPopulate(JToken data) {
        _data     = data.ToObject<FillInTheBlankData>();
        _answered = false;
        if (_feedbackText != null) _feedbackText.text = string.Empty;

        foreach (Transform child in _sequenceRow) Destroy(child.gameObject);

        foreach (var val in _data.sequence) {
            if (val.HasValue) {
                var card = Instantiate(_filledCardPrefab, _sequenceRow);
                BaseTemplate.EnableInstance(card);
                var lbl  = card.GetComponentInChildren<TMP_Text>();
                if (lbl != null) lbl.text = val.Value.ToString();
            } else {
                var blank = Instantiate(_blankCardPrefab, _sequenceRow);
                BaseTemplate.EnableInstance(blank);
                _blankFillText = blank.GetComponentInChildren<TMP_Text>();
                if (_blankFillText != null) _blankFillText.text = "?";
            }
        }

        for (int i = 0; i < _optionButtons.Length; i++) {
            if (i < _data.options.Count) {
                _optionTexts[i].text = _data.options[i];
                _optionButtons[i].gameObject.SetActive(true);
                string opt = _data.options[i];
                _optionButtons[i].onClick.RemoveAllListeners();
                _optionButtons[i].onClick.AddListener(() => CheckAnswer(opt));
            } else {
                _optionButtons[i].gameObject.SetActive(false);
            }
        }
    }

    private void CheckAnswer(string chosen) {
        if (_answered) return;
        VoiceGuide.Instance?.Stop();
        if (int.TryParse(chosen, out int val) && val == _data.correctAnswer) {
            _answered = true;
            if (_blankFillText != null) {
                _blankFillText.text = chosen;
                LTHelper.PunchScale(_blankFillText.gameObject, Vector3.one * 0.3f, 0.3f);
            }
            if (_feedbackText != null) _feedbackText.text = "Correct!";
            // Recap the completed sequence out loud: "6, 7, 8, 9, 10!"
            string recap = null;
            if (_data.sequence != null && _data.sequence.Count > 1) {
                var parts = new System.Collections.Generic.List<string>();
                foreach (var v in _data.sequence) parts.Add((v ?? _data.correctAnswer).ToString());
                recap = string.Join(", ", parts) + "!";
            }
            LeanTween.delayedCall(gameObject, 0.5f, () => CompleteWithRecap(recap, 0.3f));
        } else {
            RecordWrong();
            if (_feedbackText != null) _feedbackText.text = "Try again!";
        }
    }

    // Hint after 3 wrong / inactivity: tap the option matching the correct answer.
    protected override void ShowHint() {
        if (_data?.options == null || _optionButtons == null) return;
        for (int i = 0; i < _optionButtons.Length && i < _data.options.Count; i++) {
            if (int.TryParse(_data.options[i], out int v) && v == _data.correctAnswer) {
                var btn = _optionButtons[i];
                if (btn != null && btn.gameObject.activeInHierarchy)
                    HandGestureUI.Instance?.ShowTap(btn.GetComponent<RectTransform>());
                return;
            }
        }
    }
}
