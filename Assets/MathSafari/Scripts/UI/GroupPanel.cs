using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using LeanTweenNew;

public class GroupPanel : MonoBehaviour {
    [SerializeField] private GridLayoutGroup _grid;
    [SerializeField] private GameObject _itemPrefab;
    [SerializeField] private TMP_Text   _countLabel;
    [SerializeField] private Button     _tapButton;

    private int   _count;
    private Image _bgImage;
    private Color _originalColor = Color.white;

    private void Awake() {
        _bgImage = GetComponent<Image>();
        if (_bgImage != null) _originalColor = _bgImage.color;
    }

    public void Setup(List<string> sprites, int count, System.Action onTap, bool showCount = true) {
        _count = count;
        _countLabel.text = showCount ? count.ToString() : "";
        foreach (Transform child in _grid.transform) Destroy(child.gameObject);

        int spriteCount = sprites.Count;
        if (spriteCount > 0) {
            Canvas.ForceUpdateCanvases();
            var gridRT = _grid.GetComponent<RectTransform>();
            float maxW = gridRT != null ? gridRT.rect.width - 10f : 450f;
            float maxH = gridRT != null ? gridRT.rect.height - 10f : 300f;
            float space = 6f;

            float finalCell = 70f;
            int finalCols = spriteCount;

            // Try cell sizes from 120 down to 20 to find the largest fitting cell size
            for (float s = 120f; s >= 20f; s -= 2f) {
                space = s > 80f ? 8f : (s > 50f ? 6f : 4f);
                int maxColsForWidth = Mathf.FloorToInt((maxW + space) / (s + space));
                int limitCols = Mathf.Min(spriteCount, maxColsForWidth);
                if (limitCols < 1) continue;

                int r = Mathf.CeilToInt((float)spriteCount / limitCols);
                float h = r * s + (r - 1) * space;
                if (h <= maxH) {
                    finalCell = s;
                    finalCols = limitCols;
                    break;
                }
            }
            
            float finalSpace = finalCell > 80f ? 8f : (finalCell > 50f ? 6f : 4f);
            _grid.cellSize = new Vector2(finalCell, finalCell);
            _grid.spacing = new Vector2(finalSpace, finalSpace);
            _grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            _grid.constraintCount = finalCols;
        }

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

    public void AnimateCorrect() {
        LTHelper.PunchScale(gameObject, Vector3.one * 0.2f, 0.4f);
        if (_bgImage != null) {
            Color greenTint = new Color(0.8f, 1f, 0.8f, _originalColor.a);
            ColorImageOnly(_bgImage, greenTint, 0.2f);
        }
    }

    public void AnimateWrong() {
        // Gentle rotation wiggle instead of localPosition shake
        LeanTween.cancel(gameObject);
        transform.localRotation = Quaternion.identity;
        LeanTween.rotateAroundLocal(gameObject, Vector3.forward, 4f, 0.08f)
            .setLoopPingPong(2)
            .setOnComplete(() => transform.localRotation = Quaternion.identity);

        if (_bgImage != null) {
            Color redTint = new Color(1f, 0.8f, 0.8f, _originalColor.a);
            ColorImageOnly(_bgImage, redTint, 0.2f);
        }
    }

    public void ResetTint() {
        if (_bgImage != null) {
            ColorImageOnly(_bgImage, _originalColor, 0.3f);
        }
    }

    private void ColorImageOnly(Image img, Color to, float dur) {
        if (img == null) return;
        Color from = img.color;
        LeanTween.value(img.gameObject, from, to, dur)
            .setOnUpdate((Color c) => {
                if (img != null) img.color = c;
            });
    }
}
