using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class GradeTab : MonoBehaviour {
    [SerializeField] private Image _backgroundImage;
    [SerializeField] private Image _iconImage;
    [SerializeField] private TMP_Text _labelText;
    [SerializeField] private Button _button;
    [SerializeField] private GameObject _selectedOutline;

    public Image BackgroundImage => _backgroundImage;
    public Image IconImage => _iconImage;
    public TMP_Text LabelText => _labelText;
    public Button Button => _button;

    private void Awake() {
        if (_selectedOutline == null) {
            var t = transform.Find("SelectedOutline");
            if (t != null) _selectedOutline = t.gameObject;
        }
    }

    public void Setup(string label, Sprite buttonSprite, Sprite iconSprite, bool isSelected) {
        if (_labelText != null) {
            _labelText.text = label;
            _labelText.color = Color.white;
        }

        if (_backgroundImage != null) {
            _backgroundImage.sprite = buttonSprite;
        }

        if (_iconImage != null) {
            _iconImage.sprite = iconSprite;
            _iconImage.preserveAspect = true;
            _iconImage.gameObject.SetActive(iconSprite != null);
        }

        SetSelected(isSelected);
    }

    public void SetSelected(bool isSelected) {
        // if (_backgroundImage != null) {
        //     _backgroundImage.color = isSelected ? Color.white : new Color(1f, 1f, 1f, 0.45f);
        // }
        if (_iconImage != null) {
            _iconImage.color = isSelected ? Color.white : new Color(1f, 1f, 1f, 0.45f);
        }
        if (_labelText != null) {
            _labelText.color = isSelected ? Color.white : new Color(1f, 1f, 1f, 0.6f);
        }
        if (_selectedOutline != null) {
            _selectedOutline.SetActive(isSelected);
        }
    }
}
