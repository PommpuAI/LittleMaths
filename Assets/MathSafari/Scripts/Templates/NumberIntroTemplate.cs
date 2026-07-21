using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using LeanTweenNew;

public class NumberIntroTemplate : BaseTemplate {
    [SerializeField] private TMP_Text    _numberText;
    [SerializeField] private TMP_Text    _wordText;
    [SerializeField] private TMP_Text    _funFactText;
    [SerializeField] private Image       _characterImage;
    [SerializeField] private Transform   _objectsContainer;
    [SerializeField] private GameObject  _objectPrefab;
    [SerializeField] private Button      _continueButton;
    [SerializeField] private Color       _highlightColor = new Color(1f, 0.82f, 0.2f); // warm gold

    // Above this count, skip the object-by-object count-along (too long / not
    // a small-number teaching moment). The reinforcement VO still plays.
    private const int MaxCountAlong = 10;

    private string _numberWord;
    private bool   _completed;
    private Color  _numberBaseColor;
    private readonly List<GameObject> _objectGOs = new();

    protected override string GetVoicePrompt() =>
        _numberWord != null ? $"The number {_numberWord}!" : null;

    // Intro is passive. Sequence once the opening "The number X!" VO finishes:
    //   1. Reinforce with "This is number X!" for extra engagement.
    //   2. Pulse + colour-flash the big number while that VO plays so the child's
    //      eye is drawn to the digit being named.
    //   3. Count the objects one-by-one (glow + "one, two, three…"), then advance.
    // The Continue button stays as a skip for impatient fingers.
    protected override void OnQuestionVoiceDone() {
        string reinforceVO = _numberWord != null ? $"This is number {_numberWord}!" : null;

        if (!string.IsNullOrEmpty(reinforceVO) && VoiceGuide.Instance != null) {
            StartNumberHighlight();
            VoiceGuide.Instance.SpeakQuestion(reinforceVO, () => {
                if (this == null || gameObject == null) return;
                StopNumberHighlight();
                StartCountAlong();
            });
        } else {
            AutoAdvance();
        }
    }

    private void AutoAdvance() {
        LeanTween.delayedCall(gameObject, 2f, () => {
            if (!_completed) { _completed = true; Complete(true); }
        });
    }

    // Count the displayed objects one-by-one: each pops with a "num" VO
    // ("one", "two", …) so the child associates the digit with the quantity.
    // Skipped for large counts — those fall back to a plain auto-advance.
    private void StartCountAlong() {
        int n = _objectGOs.Count;
        if (n == 0 || n > MaxCountAlong) { AutoAdvance(); return; }

        const float interval = 0.6f;
        for (int i = 0; i < n; i++) {
            int c = i;
            LeanTween.delayedCall(gameObject, c * interval, () => {
                GlowObject(_objectGOs[c]);
                VoiceGuide.Instance?.SpeakNumber(c + 1);
            });
        }

        // Advance shortly after the last object is counted.
        LeanTween.delayedCall(gameObject, n * interval + 0.6f, () => {
            if (!_completed) { _completed = true; Complete(true); }
        });
    }

    private void GlowObject(GameObject go) {
        if (go == null) return;
        LTHelper.PunchScale(go, Vector3.one * 0.5f, 0.45f);
    }

    // Looping pulse + warm colour flash on the big number, driving attention
    // while "This is number X!" plays. Cancelled/reset by StopNumberHighlight.
    private void StartNumberHighlight() {
        if (_numberText == null) return;
        var go = _numberText.gameObject;
        LeanTween.cancel(go);
        go.transform.localScale = Vector3.one;
        _numberBaseColor = _numberText.color;

        LeanTween.scale(go, Vector3.one * 1.25f, 0.4f)
            .setEase(LeanTweenType.easeInOutSine)
            .setLoopPingPong();

        LeanTween.value(go, c => { if (_numberText != null) _numberText.color = c; },
                        _numberBaseColor, _highlightColor, 0.4f)
            .setEase(LeanTweenType.easeInOutSine)
            .setLoopPingPong();
    }

    private void StopNumberHighlight() {
        if (_numberText == null) return;
        var go = _numberText.gameObject;
        LeanTween.cancel(go);
        LeanTween.scale(go, Vector3.one, 0.15f);
        _numberText.color = _numberBaseColor;
    }

    protected override void OnPopulate(JToken data) {
        var d = data.ToObject<NumberIntroData>();
        _numberWord = d.numberWord;
        _completed  = false;

        _numberText.text  = d.number.ToString();
        _wordText.text    = d.numberWord;
        _funFactText.text = d.funFact;

        if (!string.IsNullOrEmpty(d.backgroundColor)) {
            var cam = Camera.main;
            if (cam != null) cam.backgroundColor = ParseColor(d.backgroundColor, cam.backgroundColor);
        }

        SpriteLoader.Load(d.characterSprite, s => {
            if (_characterImage != null) _characterImage.sprite = s;
        });

        // Clear any existing children
        _objectGOs.Clear();
        foreach (Transform child in _objectsContainer) {
            Destroy(child.gameObject);
        }

        // Adjust layout group dynamically to prevent items from being squished when count increases
        var horiz = _objectsContainer.GetComponent<HorizontalLayoutGroup>();
        if (horiz != null) DestroyImmediate(horiz);

        var grid = _objectsContainer.GetComponent<GridLayoutGroup>();
        if (grid == null) grid = _objectsContainer.gameObject.AddComponent<GridLayoutGroup>();

        int count = d.objects.Count;
        float cell = 150f;
        if (count > 15) cell = 75f;
        else if (count > 10) cell = 90f;
        else if (count > 5) cell = 115f;

        grid.cellSize       = new Vector2(cell, cell);
        grid.spacing        = new Vector2(10f, 10f);
        grid.padding        = new RectOffset(10, 10, 10, 10);
        grid.childAlignment = TextAnchor.MiddleCenter;
        grid.constraint     = GridLayoutGroup.Constraint.Flexible;

        foreach (var obj in d.objects) {
            var go  = Instantiate(_objectPrefab, _objectsContainer);
            BaseTemplate.EnableInstance(go);
            _objectGOs.Add(go);
            var img = go.GetComponent<Image>();
            SpriteLoader.Load(obj.sprite, s => { if (img != null) img.sprite = s; });
        }

        // Pop-in: scale 0 → 1.2 → 1.0
        _numberText.transform.localScale = Vector3.zero;
        LeanTween.scale(_numberText.gameObject, new Vector3(1.2f, 1.2f, 1.2f), 0.3f)
            .setEase(LeanTweenType.easeOutBack)
            .setOnComplete(() =>
                LeanTween.scale(_numberText.gameObject, Vector3.one, 0.1f));

        _continueButton.onClick.RemoveAllListeners();
        _continueButton.onClick.AddListener(() => {
            if (!_completed) { _completed = true; Complete(true); }
        });
    }

    protected override int CalculateStars(bool _) => _meta != null ? _meta.starsAvailable : 3;
}
