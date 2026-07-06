using Newtonsoft.Json.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using LeanTweenNew;

public class QuizMultipleChoiceTemplate : BaseTemplate {
    [SerializeField] private TMP_Text     _questionText;
    [SerializeField] private Transform    _spritesRow;
    [SerializeField] private GameObject   _spriteItemPrefab;
    [SerializeField] private Button[]     _optionButtons;
    [SerializeField] private TMP_Text[]   _optionTexts;
    [SerializeField] private GameObject[] _progressDots;

    private QuizMultipleChoiceData _data;
    private int _qIndex;
    private int _correct;

    protected override string GetVoicePrompt() =>
        (_data?.questions != null && _qIndex < _data.questions.Count)
            ? _data.questions[_qIndex].questionText : null;

    protected override void OnPopulate(JToken data) {
        _data    = data.ToObject<QuizMultipleChoiceData>();
        _correct = 0;
        ShowQuestion(0);
    }

    private void ShowQuestion(int idx) {
        _qIndex = idx;
        var q   = _data.questions[idx];
        _questionText.text = q.questionText;
        // Speak each question as the quiz advances (first question is spoken by BaseTemplate).
        // Inactivity timer restarts only after the VO finishes so the timer doesn't
        // count down while the child is listening.
        if (idx > 0) {
            InactivityMonitor.Instance?.Unregister();
            VoiceGuide.Instance?.SpeakQuestion(q.questionText, StartInactivityWatch);
        }

        foreach (Transform t in _spritesRow) Destroy(t.gameObject);
        if (q.questionSprites != null) {
            foreach (var sp in q.questionSprites) {
                var go = Instantiate(_spriteItemPrefab, _spritesRow);
                BaseTemplate.EnableInstance(go);
                SpriteLoader.Load(sp, s => {
                    if (go == null) return;
                    var img = go.GetComponent<Image>();
                    if (img != null) img.sprite = s;
                });
            }
        }

        for (int i = 0; i < _optionButtons.Length; i++) {
            if (i < q.options.Count) {
                _optionTexts[i].text = q.options[i];
                _optionButtons[i].gameObject.SetActive(true);
                _optionButtons[i].interactable = true;
                LTHelper.ColorImage(_optionButtons[i].image, Color.white, 0f);
                int captured = i;
                _optionButtons[i].onClick.RemoveAllListeners();
                _optionButtons[i].onClick.AddListener(() => HandleAnswer(captured, q.correctIndex));
            } else {
                _optionButtons[i].gameObject.SetActive(false);
            }
        }

        if (_progressDots != null) {
            for (int i = 0; i < _progressDots.Length; i++) {
                _progressDots[i].SetActive(i < _data.questions.Count);
                var dotImg = _progressDots[i].GetComponent<Image>();
                if (dotImg == null) continue;
                if      (i < idx)  dotImg.color = Color.green;
                else if (i == idx) dotImg.color = Color.white;
                else               dotImg.color = Color.gray;
            }
        }
    }

    private void HandleAnswer(int chosen, int correct) {
        GameManager.Instance?.Audio.PlayButton();
        for (int i = 0; i < _optionButtons.Length; i++)
            _optionButtons[i].interactable = false;

        if (chosen == correct) {
            _correct++;
            FlashButton(_optionButtons[chosen], Color.green);
        } else {
            RecordWrong();
            FlashButton(_optionButtons[chosen], Color.red);
            FlashButton(_optionButtons[correct], Color.green);
        }

        LeanTween.delayedCall(gameObject, 0.8f, () => {
            if (_qIndex + 1 < _data.questions.Count)
                ShowQuestion(_qIndex + 1);
            else
                Complete(_correct >= _data.passScore);
        });
    }

    private void FlashButton(Button btn, Color flashColor) {
        LTHelper.ColorImageFlash(btn.image, flashColor, 0.2f, Color.white, 0.3f);
    }
}
