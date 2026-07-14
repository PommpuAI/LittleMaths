using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using LeanTweenNew;

public class ShapeIntroTemplate : BaseTemplate {
    [SerializeField] private Image    _shapeImage;
    [SerializeField] private TMP_Text _nameText;
    [SerializeField] private TMP_Text _sidesText;
    [SerializeField] private TMP_Text _descText;
    [SerializeField] private TMP_Text _pageIndicator;
    [SerializeField] private Button   _nextButton;
    [SerializeField] private TMP_Text _nextButtonLabel;

    private List<ShapeEntry> _shapes;
    private int  _current;
    private bool _completed;
    private int  _autoAdvanceToken;   // invalidates pending auto-advances after a manual tap

    protected override void OnPopulate(JToken data) {
        var d = data.ToObject<ShapeIntroData>();
        _shapes    = d.shapes;
        _current   = 0;
        _completed = false;

        _nextButton.onClick.RemoveAllListeners();
        _nextButton.onClick.AddListener(OnNext);

        ShowShape(0);
    }

    private void ShowShape(int index) {
        var shape = _shapes[index];

        if (_nameText  != null) _nameText.text  = shape.name;
        if (_sidesText != null) _sidesText.text  = shape.sides > 0 ? $"{shape.sides} sides" : "No corners";
        if (_descText  != null) _descText.text   = shape.description;
        if (_pageIndicator != null) _pageIndicator.text = $"{index + 1} / {_shapes.Count}";
        if (_nextButtonLabel != null) _nextButtonLabel.text = index < _shapes.Count - 1 ? "Next →" : "Done!";

        if (_shapeImage != null) {
            _shapeImage.sprite = null;
            _shapeImage.color  = Color.white;
            SpriteLoader.Load(shape.sprite, s => { if (_shapeImage != null) _shapeImage.sprite = s; });

            LeanTween.cancel(_shapeImage.gameObject);
            _shapeImage.transform.localRotation = Quaternion.identity;
            LeanTween.rotateZ(_shapeImage.gameObject, 6f, 2.2f)
                .setEase(LeanTweenType.easeInOutSine)
                .setLoopPingPong(-1);
        }
    }

    // Speaks everything shown on screen: name, sides/corners line, and description.
    // Must stay in sync with collect_shape_intros() in Tools/generate_voices.py.
    protected override string GetVoicePrompt() {
        if (_shapes == null || _current >= _shapes.Count) return null;
        var shape = _shapes[_current];
        string article   = "aeiouAEIOU".IndexOf(shape.name[0]) >= 0 ? "an" : "a";
        string sidesLine = shape.sides > 0 ? $"It has {shape.sides} sides" : "It has no corners";
        return $"This is {article} {shape.name}! {sidesLine}. {shape.description}";
    }

    // Hint + Tutorial: tap the Next button
    protected override void ShowHint() {
        if (_nextButton != null)
            HandGestureUI.Instance?.ShowTap(_nextButton.GetComponent<RectTransform>());
    }

    protected override void ShowTutorial(System.Action onDone) {
        if (_nextButton != null)
            HandGestureUI.Instance?.ShowTap(_nextButton.GetComponent<RectTransform>(), onDone, repeatCount: 2);
        else
            onDone?.Invoke();
    }

    // Passive template: each page moves on by itself 1 s after its VO ends.
    // The Next button stays as a manual skip.
    protected override void OnQuestionVoiceDone() => ScheduleAutoNext();

    private void ScheduleAutoNext() {
        int token = ++_autoAdvanceToken;
        LeanTween.delayedCall(gameObject, 1f, () => {
            if (token == _autoAdvanceToken && !_completed) OnNext();
        });
    }

    private void OnNext() {
        if (_completed) return;
        _autoAdvanceToken++;   // cancel any pending auto-advance
        InactivityMonitor.Instance?.Reset();
        if (_current < _shapes.Count - 1) {
            _current++;
            if (_shapeImage != null) {
                _shapeImage.transform.localScale = Vector3.one * 0.7f;
                LeanTween.scale(_shapeImage.gameObject, Vector3.one, 0.3f)
                    .setEase(LeanTweenType.easeOutBack);
            }
            ShowShape(_current);
            VoiceGuide.Instance?.SpeakQuestion(GetVoicePrompt(), () => {
                if (this != null && gameObject != null) ScheduleAutoNext();
            });
        } else {
            _completed = true;
            Complete(true);
        }
    }

    protected override int CalculateStars(bool _) => _meta != null ? _meta.starsAvailable : 3;
}
