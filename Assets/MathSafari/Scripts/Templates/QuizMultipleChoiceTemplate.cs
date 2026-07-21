using Newtonsoft.Json.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using LeanTweenNew;
using MathSafari;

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
        if (q.questionSprites != null && q.questionSprites.Count > 0) {
            int count = q.questionSprites.Count;
            Canvas.ForceUpdateCanvases();
            var rowRT = _spritesRow.GetComponent<RectTransform>();
            float maxW = rowRT != null ? rowRT.rect.width - 40f : 1700f;
            float maxH = rowRT != null ? rowRT.rect.height - 10f : 190f;
            float space = 10f;

            float finalCell = 150f;
            int finalCols = count;

            for (float s = 150f; s >= 30f; s -= 5f) {
                space = s > 100f ? 15f : (s > 60f ? 10f : 6f);
                int maxColsForWidth = Mathf.FloorToInt((maxW + space) / (s + space));
                int limitCols = Mathf.Min(count, maxColsForWidth);
                if (limitCols < 1) continue;

                int r = Mathf.CeilToInt((float)count / limitCols);
                float h = r * s + (r - 1) * space;
                if (h <= maxH) {
                    finalCell = s;
                    finalCols = limitCols;
                    break;
                }
            }

            float finalSpace = finalCell > 100f ? 15f : (finalCell > 60f ? 10f : 6f);

            var horiz = _spritesRow.GetComponent<HorizontalLayoutGroup>();
            if (horiz != null) DestroyImmediate(horiz);

            var grid = _spritesRow.GetComponent<GridLayoutGroup>();
            if (grid == null) grid = _spritesRow.gameObject.AddComponent<GridLayoutGroup>();

            grid.cellSize = new Vector2(finalCell, finalCell);
            grid.spacing = new Vector2(finalSpace, finalSpace);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = finalCols;
            grid.childAlignment = TextAnchor.MiddleCenter;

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
        VoiceGuide.Instance?.Stop();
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

    // Hint after 3 wrong / inactivity: tap the correct option for the current question.
    protected override void ShowHint() {
        if (_data?.questions == null || _qIndex >= _data.questions.Count) return;
        int correct = _data.questions[_qIndex].correctIndex;
        if (_optionButtons == null || correct < 0 || correct >= _optionButtons.Length) return;
        var btn = _optionButtons[correct];
        if (btn != null && btn.gameObject.activeInHierarchy)
            HandGestureUI.Instance?.ShowTap(btn.GetComponent<RectTransform>());
    }
}
