using TMPro;
using UnityEngine;
using UnityEngine.UI;
using MathSafari;

public class UnitCard : MonoBehaviour {
    [SerializeField] private TMP_Text _titleText;
    [SerializeField] private TMP_Text _starsText;
    [SerializeField] private Image    _lockIcon;
    [SerializeField] private Button   _button;
    [SerializeField] private Image    _background;

    private static readonly Color LockedColor   = new Color(0.6f, 0.6f, 0.6f);
    private static readonly Color UnlockedColor = Color.white;

    public void Setup(UnitData unit, bool unlocked, System.Action onTap) {
        _titleText.text = unit.unitTitle;

        int earned = GameManager.Instance.Progress.GetUnitStars(unit.unitId);
        _starsText.text = $"Stars: {earned}";

        _lockIcon.gameObject.SetActive(!unlocked);
        _button.interactable = unlocked;
        if (_background != null)
            _background.color = unlocked ? UnlockedColor : LockedColor;

        _button.onClick.RemoveAllListeners();
        if (unlocked) _button.onClick.AddListener(() => onTap?.Invoke());
    }
}
