using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class TapCard : MonoBehaviour, IPointerClickHandler {
    public event System.Action OnTap;
    private bool _selected;
    private Image _bgImage;
    private Image _glowRing;

    void Awake() {
        _bgImage = GetComponent<Image>();
        var glowT = transform.Find("GlowRing");
        if (glowT != null) _glowRing = glowT.GetComponent<Image>();
    }

    public void SetSprite(Sprite s) {
        if (_bgImage == null) return;
        _bgImage.sprite = s;
        // Clear the dark panel tint so the sprite shows true colors.
        if (s != null) _bgImage.color = Color.white;
    }

    public void Select() {
        _selected = true;
        if (_glowRing != null)
            LTHelper.FadeImage(_glowRing, 1f, 0.15f);
        LTHelper.PunchScale(gameObject, Vector3.one * 0.1f, 0.2f);
    }

    public void Deselect() {
        _selected = false;
        if (_glowRing != null)
            LTHelper.FadeImage(_glowRing, 0f, 0.15f);
    }

    public bool IsSelected => _selected;

    public void OnPointerClick(PointerEventData eventData) => OnTap?.Invoke();
}
