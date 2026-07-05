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
    private int _current;

    protected override void OnPopulate(JToken data) {
        var d = data.ToObject<ShapeIntroData>();
        _shapes  = d.shapes;
        _current = 0;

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

    protected override string GetVoicePrompt() =>
        _shapes != null && _current < _shapes.Count
            ? $"This is a {_shapes[_current].name}. {_shapes[_current].description}"
            : null;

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

    private void OnNext() {
        InactivityMonitor.Instance?.Reset();
        if (_current < _shapes.Count - 1) {
            _current++;
            if (_shapeImage != null) {
                _shapeImage.transform.localScale = Vector3.one * 0.7f;
                LeanTween.scale(_shapeImage.gameObject, Vector3.one, 0.3f)
                    .setEase(LeanTweenType.easeOutBack);
            }
            ShowShape(_current);
            VoiceGuide.Instance?.SpeakQuestion(GetVoicePrompt());
        } else {
            Complete(true);
        }
    }

    protected override int CalculateStars(bool _) => _meta != null ? _meta.starsAvailable : 3;
}
