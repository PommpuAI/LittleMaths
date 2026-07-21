using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using MathSafari;

public class TapCard : MonoBehaviour, IPointerClickHandler {
    public event System.Action OnTap;
    private bool _selected;
    
    [SerializeField] private Image _bgImage;
    [SerializeField] private Image _glowRing;
    [SerializeField] private Image _feedbackIcon;

    [SerializeField] private Sprite _correctGlowRingSprite;
    [SerializeField] private Sprite _wrongGlowRingSprite;
    [SerializeField] private Sprite _correctFeedbackIconSprite;
    [SerializeField] private Sprite _wrongFeedbackIconSprite;

    private Sprite _defaultGlowRingSprite;

    void Awake() {
        if (_bgImage == null) _bgImage = GetComponent<Image>();
        if (_glowRing == null) {
            var glowT = transform.Find("GlowRing");
            if (glowT != null) _glowRing = glowT.GetComponent<Image>();
        }
        if (_glowRing != null) _defaultGlowRingSprite = _glowRing.sprite;

        if (_feedbackIcon == null) {
            var fbT = transform.Find("FeedbackIcon");
            if (fbT != null) _feedbackIcon = fbT.GetComponent<Image>();
        }
        HideFeedback();
    }

    public void SetSprite(Sprite s) {
        if (_bgImage == null) return;
        _bgImage.sprite = s;
        // Clear the dark panel tint so the sprite shows true colors.
        if (s != null) _bgImage.color = Color.white;
    }

    public void Select() {
        _selected = true;
        HideFeedback();
        if (_glowRing != null) {
            _glowRing.gameObject.SetActive(true);
            _glowRing.sprite = _defaultGlowRingSprite;
            LTHelper.FadeImage(_glowRing, 1f, 0.15f);
        }
        // Bounce is handled on the physical tap (OnPointerClick) so it fires on
        // every tap, not only selections — avoids a double punch here.
    }

    public void Deselect() {
        _selected = false;
        HideFeedback();
        if (_glowRing != null)
            LTHelper.FadeImage(_glowRing, 0f, 0.15f);
    }

    public void ShowFeedback(bool isCorrect) {
        if (_glowRing != null) {
            _glowRing.gameObject.SetActive(true);
            var targetSprite = isCorrect ? _correctGlowRingSprite : _wrongGlowRingSprite;
            if (targetSprite != null) {
                _glowRing.sprite = targetSprite;
                _glowRing.color = Color.white;
            }
        }
        if (_feedbackIcon != null) {
            _feedbackIcon.gameObject.SetActive(true);
            var targetIcon = isCorrect ? _correctFeedbackIconSprite : _wrongFeedbackIconSprite;
            if (targetIcon != null) {
                _feedbackIcon.sprite = targetIcon;
                _feedbackIcon.color = Color.white;
            }
        }
    }

    public void HideFeedback() {
        if (_feedbackIcon != null) _feedbackIcon.gameObject.SetActive(false);
        if (_glowRing != null) {
            _glowRing.sprite = _defaultGlowRingSprite;
            if (!_selected) {
                _glowRing.color = new Color(1f, 1f, 1f, 0f);
            } else {
                _glowRing.color = Color.white;
            }
        }
    }

    public bool IsSelected => _selected;

    public void OnPointerClick(PointerEventData eventData) {
        // Tap feedback: a springy bounce + a light "pop" on every tap.
        GameManager.Instance?.Audio?.PlayTap();
        LTHelper.PunchScale(gameObject, Vector3.one * 0.12f, 0.25f);
        OnTap?.Invoke();
    }
}
