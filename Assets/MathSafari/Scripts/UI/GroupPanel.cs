using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class GroupPanel : MonoBehaviour {
    [SerializeField] private GridLayoutGroup _grid;
    [SerializeField] private GameObject _itemPrefab;
    [SerializeField] private TMP_Text   _countLabel;
    [SerializeField] private Button     _tapButton;

    private int _count;

    public void Setup(List<string> sprites, int count, System.Action onTap, bool showCount = true) {
        _count = count;
        _countLabel.text = showCount ? count.ToString() : "";
        foreach (Transform child in _grid.transform) Destroy(child.gameObject);
        foreach (var sp in sprites) {
            var go = Instantiate(_itemPrefab, _grid.transform);
            BaseTemplate.EnableInstance(go);
            SpriteLoader.Load(sp, s => {
                if (go == null) return;
                var img = go.GetComponent<Image>();
                if (img != null) img.sprite = s;
            });
        }
        _tapButton.onClick.RemoveAllListeners();
        _tapButton.onClick.AddListener(() => onTap?.Invoke());
    }

    /// <summary>Show the group's count — called after the child answers.</summary>
    public void RevealCount() => _countLabel.text = _count.ToString();

    public void AnimateCorrect() =>
        LTHelper.PunchScale(gameObject, Vector3.one * 0.2f, 0.4f);

    public void AnimateWrong() =>
        LTHelper.ShakeX(gameObject, 0.4f, 10f);
}
