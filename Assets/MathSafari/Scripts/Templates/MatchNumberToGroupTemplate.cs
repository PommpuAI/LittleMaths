using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using LeanTweenNew;
using MathSafari;

public class MatchNumberToGroupTemplate : BaseTemplate {
    [SerializeField] private TMP_Text   _questionText;
    [SerializeField] private Transform  _numbersColumn;
    [SerializeField] private Transform  _groupsColumn;
    [SerializeField] private GameObject _draggableNumberPrefab;
    [SerializeField] private GameObject _groupDropZonePrefab;

    private MatchNumberToGroupData _data;
    private int _matchedCount;

    protected override string GetVoicePrompt() => _data?.question;

    protected override void OnPopulate(JToken data) {
        _data = data.ToObject<MatchNumberToGroupData>();
        _matchedCount = 0;
        _questionText.text = _data.question;

        foreach (Transform child in _numbersColumn) Destroy(child.gameObject);
        foreach (Transform child in _groupsColumn)  Destroy(child.gameObject);

        // Shuffle the numbers column so matches aren't positionally aligned.
        var shuffled = new List<MatchPair>(_data.pairs);
        for (int i = shuffled.Count - 1; i > 0; i--) {
            int j = Random.Range(0, i + 1);
            (shuffled[i], shuffled[j]) = (shuffled[j], shuffled[i]);
        }

        foreach (var pair in shuffled) {
            var numGO   = Instantiate(_draggableNumberPrefab, _numbersColumn);
            BaseTemplate.EnableInstance(numGO);
            var numDrag = numGO.GetComponent<DraggableNumber>();
            if (numDrag == null) numDrag = numGO.AddComponent<DraggableNumber>();
            var numLbl  = numGO.GetComponentInChildren<TMP_Text>();
            if (numLbl != null) numLbl.text = pair.number.ToString();
            numDrag.Number = pair.number;
        }

        foreach (var pair in _data.pairs) {
            var grpGO   = Instantiate(_groupDropZonePrefab, _groupsColumn);
            BaseTemplate.EnableInstance(grpGO);
            var grpZone = grpGO.GetComponent<GroupDropZone>();
            if (grpZone == null) grpZone = grpGO.AddComponent<GroupDropZone>();
            grpZone.Setup(pair.number, pair.groupSprites, OnNumberDropped);
        }
    }

    private void OnNumberDropped(int droppedNumber, int zoneNumber, GameObject numGO, GroupDropZone zone) {
        if (droppedNumber == zoneNumber) {
            // Settle as a badge in the zone's corner — over the frame, not the sprites.
            var drag = numGO.GetComponent<DraggableNumber>();
            if (drag != null) drag.PlaceAsBadge(zone.transform);
            LTHelper.PunchScale(zone.gameObject, Vector3.one * 0.12f, 0.3f);
            GameManager.Instance.Audio.PlaySFX("audio/sfx/chime.mp3");
            _matchedCount++;
            if (_matchedCount >= _data.pairs.Count) {
                VoiceGuide.Instance?.Stop();
                LeanTween.delayedCall(gameObject, 0.5f, () => Complete(true));
            }
        } else {
            RecordWrong();
            var drag = numGO.GetComponent<DraggableNumber>();
            if (drag != null) drag.BounceBack();
            GameManager.Instance.Audio.PlaySFX("audio/sfx/wrong.mp3");
        }
    }

    // Hint after 3 wrong / inactivity: drag an unmatched number to its group.
    protected override void ShowHint() {
        DraggableNumber num = null;
        foreach (Transform t in _numbersColumn) {
            var d = t.GetComponent<DraggableNumber>();
            if (d != null && d.enabled) { num = d; break; }
        }
        if (num == null) return;

        GroupDropZone targetZone = null;
        foreach (Transform t in _groupsColumn) {
            var z = t.GetComponent<GroupDropZone>();
            if (z != null && z.ExpectedNumber == num.Number) { targetZone = z; break; }
        }
        if (targetZone == null) return;

        HandGestureUI.Instance?.ShowDrag(
            num.GetComponent<RectTransform>(), targetZone.GetComponent<RectTransform>());
    }
}

public class DraggableNumber : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler {
    public int Number;
    private Canvas        _canvas;
    private RectTransform _rt;
    private CanvasGroup   _cg;
    private GameObject    _placeholder;   // reserves the column slot while dragging

    private void Awake() {
        _canvas = GetComponentInParent<Canvas>();
        _rt     = GetComponent<RectTransform>();
        _cg     = GetComponent<CanvasGroup>();
        if (_cg == null) _cg = gameObject.AddComponent<CanvasGroup>();
    }

    /// <summary>Correct match: park as a small badge on the zone's corner.</summary>
    public void PlaceAsBadge(Transform zone) {
        DragDropUtil.ClearPlaceholder(ref _placeholder);
        transform.SetParent(zone, false);
        var le = GetComponent<LayoutElement>();
        if (le == null) le = gameObject.AddComponent<LayoutElement>();
        le.ignoreLayout = true;            // the zone's grid must not resize the badge
        _rt.anchorMin = _rt.anchorMax = new Vector2(1f, 1f);
        _rt.pivot = new Vector2(1f, 1f);
        _rt.anchoredPosition = new Vector2(6f, 6f);
        _rt.localScale = Vector3.one * 0.55f;
        enabled = false;
    }

    public void OnBeginDrag(PointerEventData e) {
        // Unity fires drag events even on disabled components — guard matched numbers.
        if (!enabled) { e.pointerDrag = null; return; }
        _placeholder = DragDropUtil.CreatePlaceholder(_rt);
        transform.SetParent(_canvas.transform, true);
        _cg.blocksRaycasts = false;
    }

    public void OnDrag(PointerEventData e) {
        if (!enabled || _placeholder == null) return;
        _rt.anchoredPosition += e.delta / _canvas.scaleFactor;
    }

    public void OnEndDrag(PointerEventData e) {
        _cg.blocksRaycasts = true;
        if (_placeholder == null && transform.parent != _canvas.transform) return;
        if (transform.parent == _canvas.transform) BounceBack();
        else DragDropUtil.ClearPlaceholder(ref _placeholder);
    }

    public void BounceBack() {
        DragDropUtil.ReturnToSlot(_rt, ref _placeholder);
    }
}

public class GroupDropZone : MonoBehaviour, IDropHandler {
    private int _expectedNumber;
    public int ExpectedNumber => _expectedNumber;
    private System.Action<int, int, GameObject, GroupDropZone> _onDrop;

    public void Setup(int expectedNumber, List<string> sprites, System.Action<int, int, GameObject, GroupDropZone> onDrop) {
        _expectedNumber = expectedNumber;
        _onDrop = onDrop;

        Canvas.ForceUpdateCanvases();
        var rt = GetComponent<RectTransform>();
        var grid = GetComponent<GridLayoutGroup>();
        if (grid != null && rt != null) {
            int count = sprites.Count;
            float maxW = rt.rect.width - 24f; // margin padding
            float maxH = rt.rect.height - 20f;
            
            float bestCell = 100f;
            float bestSpace = 5f;
            
            // Loop cell sizes from 100 down to 20 to find the largest fitting cell size
            for (float s = 100f; s >= 20f; s -= 2f) {
                float space = s > 60f ? 5f : (s > 40f ? 4f : 2f);
                int maxCols = Mathf.FloorToInt((maxW + space) / (s + space));
                int limitCols = Mathf.Min(count, maxCols);
                if (limitCols < 1) continue;
                
                int r = Mathf.CeilToInt((float)count / limitCols);
                float h = r * s + (r - 1) * space;
                if (h <= maxH) {
                    bestCell = s;
                    bestSpace = space;
                    break;
                }
            }
            
            grid.cellSize = new Vector2(bestCell, bestCell);
            grid.spacing = new Vector2(bestSpace, bestSpace);
        }

        foreach (var sp in sprites) {
            var go  = new GameObject("sprite", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(transform, false);
            SpriteLoader.Load(sp, s => {
                var img = go.GetComponent<Image>();
                if (img != null) img.sprite = s;
            });
        }
    }

    public void OnDrop(PointerEventData eventData) {
        var num = eventData.pointerDrag?.GetComponent<DraggableNumber>();
        if (num != null)
            _onDrop?.Invoke(num.Number, _expectedNumber, num.gameObject, this);
    }
}
