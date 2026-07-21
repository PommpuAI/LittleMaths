using Newtonsoft.Json.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using LeanTweenNew;

public class AdditionVisualTemplate : BaseTemplate {
    [SerializeField] private Transform   _groupAContainer;
    [SerializeField] private Transform   _groupBContainer;
    [SerializeField] private Transform   _mergeTarget;
    [SerializeField] private GameObject  _objectItemPrefab;
    [SerializeField] private TMP_Text    _equationText;
    [SerializeField] private Button[]    _answerButtons;
    [SerializeField] private TMP_Text[]  _answerTexts;
    [SerializeField] private TMP_Text    _operatorText;

    private AdditionVisualData _data;
    private bool _answered;

    protected override string GetVoicePrompt() => _data?.question;

    protected override void OnPopulate(JToken data) {
        _data     = data.ToObject<AdditionVisualData>();
        _answered = false;

        foreach (Transform child in _groupAContainer) Destroy(child.gameObject);
        foreach (Transform child in _groupBContainer) Destroy(child.gameObject);

        SpawnGroup(_groupAContainer, _data.groupA);
        SpawnGroup(_groupBContainer, _data.groupB);

        _equationText.text = _data.showEquation ? _data.equation : _data.question;

        if (_operatorText != null) {
            string op = "+";
            string sourceText = !string.IsNullOrEmpty(_data.equation) ? _data.equation : _data.question;
            if (sourceText.Contains("-") || sourceText.Contains("−")) op = "−";
            else if (sourceText.Contains("+")) op = "+";
            else if (sourceText.Contains("x") || sourceText.Contains("×") || sourceText.Contains("*")) op = "×";
            else if (sourceText.Contains("/") || sourceText.Contains("÷")) op = "÷";

            _operatorText.text = op;
            _operatorText.gameObject.SetActive(true);
        }

        for (int i = 0; i < _answerButtons.Length; i++) {
            if (i < _data.options.Count) {
                _answerTexts[i].text = _data.options[i];
                _answerButtons[i].gameObject.SetActive(true);
                string opt = _data.options[i];
                Button btn = _answerButtons[i];
                btn.onClick.RemoveAllListeners();
                btn.onClick.AddListener(() => HandleAnswer(opt, btn));
            } else {
                _answerButtons[i].gameObject.SetActive(false);
            }
        }
    }

    private void SpawnGroup(Transform container, GroupVisual g) {
        var grid = container.GetComponent<GridLayoutGroup>();
        if (grid != null) {
            Canvas.ForceUpdateCanvases();
            var rt = container.GetComponent<RectTransform>();
            float maxW = rt != null ? rt.rect.width - 20f : 430f;
            float maxH = rt != null ? rt.rect.height - 20f : 180f;
            
            float bestCell = 100f;
            float bestSpace = 10f;
            int bestCols = g.count;
            
            // Loop cell sizes from 100 down to 25 to find the largest fitting cell size
            for (float s = 100f; s >= 25f; s -= 2f) {
                float space = s > 80f ? 10f : (s > 50f ? 8f : (s > 35f ? 6f : 4f));
                int maxCols = Mathf.FloorToInt((maxW + space) / (s + space));
                int limitCols = Mathf.Min(g.count, maxCols);
                if (limitCols < 1) continue;
                
                int r = Mathf.CeilToInt((float)g.count / limitCols);
                float h = r * s + (r - 1) * space;
                if (h <= maxH) {
                    bestCell = s;
                    bestSpace = space;
                    bestCols = limitCols;
                    break;
                }
            }
            
            grid.cellSize = new Vector2(bestCell, bestCell);
            grid.spacing = new Vector2(bestSpace, bestSpace);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = bestCols;
        }

        for (int i = 0; i < g.count; i++) {
            var go  = Instantiate(_objectItemPrefab, container);
            BaseTemplate.EnableInstance(go);
            var img = go.GetComponent<Image>();
            SpriteLoader.Load(g.sprite, s => { if (img != null) img.sprite = s; });

            go.transform.localScale = Vector3.zero;
            int captured = i;
            LeanTween.delayedCall(gameObject, captured * 0.1f, () =>
                LeanTween.scale(go, Vector3.one, 0.25f).setEase(LeanTweenType.easeOutBack));
        }
    }

    private void HandleAnswer(string chosen, Button clickedButton) {
        if (_answered) return;
        bool correct = int.TryParse(chosen, out int val) && val == _data.correctAnswer;
        if (correct) {
            _answered = true;
            VoiceGuide.Instance?.Stop();
            foreach (var btn in _answerButtons) btn.interactable = false;
            
            // Correct answer: punch scale clicked button up and down
            if (clickedButton != null) {
                LTHelper.PunchScale(clickedButton.gameObject, Vector3.one * 0.15f, 0.3f);
            }

            // AnimateMerge();
            // Recap the full equation with the answer: "2 plus 3 equals 5!"
            string src = !string.IsNullOrEmpty(_data.equation) ? _data.equation : _data.question;
            var m = System.Text.RegularExpressions.Regex.Match(src ?? "", @"^(\d+)\s*([+\-−])\s*(\d+)");
            string recap = m.Success
                ? $"{m.Groups[1].Value} {(m.Groups[2].Value == "+" ? "plus" : "minus")} {m.Groups[3].Value} equals {_data.correctAnswer}!"
                : null;
            CompleteWithRecap(recap);
        } else {
            RecordWrong();

            // Wrong answer: gentle rotation wiggle shake on the clicked button
            if (clickedButton != null) {
                LeanTween.cancel(clickedButton.gameObject);
                clickedButton.transform.localRotation = Quaternion.identity;
                LeanTween.rotateAroundLocal(clickedButton.gameObject, Vector3.forward, 4f, 0.08f)
                    .setLoopPingPong(2)
                    .setOnComplete(() => clickedButton.transform.localRotation = Quaternion.identity);
            }
        }
    }

    // Hint after 3 wrong / inactivity: tap the answer button matching correctAnswer.
    protected override void ShowHint() {
        if (_data?.options == null || _answerButtons == null) return;
        for (int i = 0; i < _answerButtons.Length && i < _data.options.Count; i++) {
            if (int.TryParse(_data.options[i], out int v) && v == _data.correctAnswer) {
                var btn = _answerButtons[i];
                if (btn != null && btn.gameObject.activeInHierarchy)
                    HandGestureUI.Instance?.ShowTap(btn.GetComponent<RectTransform>());
                return;
            }
        }
    }

    private void AnimateMerge() {
        if (_mergeTarget == null) return;

        // Hide operator text during merge animation
        if (_operatorText != null) {
            _operatorText.gameObject.SetActive(false);
        }

        Vector3 target = _mergeTarget.position;
        foreach (Transform t in _groupBContainer) {
            var captured = t.gameObject;
            LeanTween.move(captured, target, 0.4f)
                .setEase(LeanTweenType.easeInBack)
                .setOnComplete(() => captured.SetActive(false));
        }
    }
}
