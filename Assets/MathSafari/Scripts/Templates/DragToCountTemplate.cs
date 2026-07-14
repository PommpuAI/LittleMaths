using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using LeanTweenNew;
using MathSafari;

public class DragToCountTemplate : BaseTemplate {
    [SerializeField] private TMP_Text   _questionText;
    [SerializeField] private Transform  _itemPool;
    [SerializeField] private Transform  _targetZone;
    [SerializeField] private GameObject _draggablePrefab;
    [SerializeField] private Button     _checkButton;
    [SerializeField] private TMP_Text   _counterText;
    [SerializeField] private TMP_Text   _feedbackText;

    private DragToCountData   _data;
    private int               _itemsInZone;
    private bool              _completed;
    private List<GameObject>  _poolItems = new();

    protected override void OnPopulate(JToken data) {
        _data = data.ToObject<DragToCountData>();
        _itemsInZone = 0;
        _completed = false;
        _questionText.text = _data.question;
        if (_feedbackText != null) _feedbackText.text = string.Empty;

        int displayCount = Mathf.Max(_data.targetCount, Mathf.Min(_data.targetCount + 3, 20));
        foreach (Transform child in _itemPool)   Destroy(child.gameObject);
        foreach (Transform child in _targetZone) Destroy(child.gameObject);
        _poolItems.Clear();

        // Adjust layout sizes dynamically based on screen resolution and count to prevent overflow.
        Canvas.ForceUpdateCanvases();
        var poolRT = _itemPool.GetComponent<RectTransform>();
        float maxW = poolRT != null ? poolRT.rect.width - 20f : 1300f;
        float maxH = poolRT != null ? poolRT.rect.height - 20f : 240f;
        float space = 4f;

        float finalCell = 96f;

        // Try cell sizes from 150 down to 30 to find the largest fitting cell size
        for (float s = 150f; s >= 30f; s -= 2f) {
            space = s > 100f ? 8f : (s > 70f ? 6f : 4f);
            int maxColsForWidth = Mathf.FloorToInt((maxW + space) / (s + space));
            int limitCols = Mathf.Min(displayCount, maxColsForWidth);
            if (limitCols < 1) continue;

            int r = Mathf.CeilToInt((float)displayCount / limitCols);
            float h = r * s + (r - 1) * space;
            if (h <= maxH) {
                finalCell = s;
                break;
            }
        }

        float finalSpace = finalCell > 100f ? 8f : (finalCell > 70f ? 6f : 4f);

        // Apply grid sizing to both target zone and pool
        DragDropUtil.EnsureGrid(_targetZone, new Vector2(finalCell, finalCell), new Vector2(finalSpace, finalSpace));
        var zoneGrid = _targetZone.GetComponent<GridLayoutGroup>();
        if (zoneGrid != null) {
            zoneGrid.cellSize = new Vector2(finalCell, finalCell);
            zoneGrid.spacing  = new Vector2(finalSpace, finalSpace);
        }

        var poolGrid = _itemPool.GetComponent<GridLayoutGroup>();
        if (poolGrid != null) {
            poolGrid.cellSize = new Vector2(finalCell, finalCell);
            poolGrid.spacing  = new Vector2(finalSpace, finalSpace);
        }

        for (int i = 0; i < displayCount; i++) {
            var go   = Instantiate(_draggablePrefab, _itemPool);
            BaseTemplate.EnableInstance(go);
            var drag = go.GetComponent<DragToZoneItem>();
            if (drag == null) drag = go.AddComponent<DragToZoneItem>();
            SpriteLoader.Load(_data.draggableSprite, s => {
                if (go == null) return;
                var img = go.GetComponent<Image>();
                if (img != null && s != null) img.sprite = s;
            });
            drag.Setup(_targetZone, _itemPool, OnItemEnterZone, OnItemLeaveZone);
            _poolItems.Add(go);
        }

        UpdateCounter();
        _checkButton.gameObject.SetActive(false);
        _checkButton.onClick.RemoveAllListeners();
        _checkButton.onClick.AddListener(CheckAnswer);

        var receiver = _targetZone.GetComponent<DropZoneReceiver>();
        if (receiver == null) receiver = _targetZone.gameObject.AddComponent<DropZoneReceiver>();
    }

    private void OnItemEnterZone() {
        if (_completed) return;
        _itemsInZone++;
        UpdateCounter();
        GameManager.Instance?.Audio.PlayCollect();
        // Auto-complete the moment the box holds exactly the asked-for count.
        if (_itemsInZone == _data.targetCount) {
            _completed = true;
            FreezeItems();
            VoiceGuide.Instance?.Stop();
            // Small beat so the collect SFX and drop settle before the recap.
            LeanTween.delayedCall(gameObject, 0.4f, HandleCorrect);
            return;
        }
        _checkButton.gameObject.SetActive(_itemsInZone > 0);
    }

    private void OnItemLeaveZone() {
        if (_completed) return;
        _itemsInZone = Mathf.Max(0, _itemsInZone - 1);
        UpdateCounter();
        _checkButton.gameObject.SetActive(_itemsInZone > 0);
    }

    private void UpdateCounter() {
        if (_counterText != null)
            _counterText.text = $"{_itemsInZone} / {_data.targetCount}";
    }

    protected override string GetVoicePrompt() => _data?.question;

    // Stop further drags in or out while the success flow plays.
    private void FreezeItems() {
        foreach (var go in _poolItems) {
            if (go == null) continue;
            var drag = go.GetComponent<DragToZoneItem>();
            if (drag != null) drag.enabled = false;
        }
    }

    private void HandleCorrect() {
        if (_feedbackText != null) _feedbackText.text = _data.feedbackCorrect;
        _checkButton.gameObject.SetActive(false);
        // Recap the count: "5 monkeys!" — noun taken from the question text.
        var m = System.Text.RegularExpressions.Regex.Match(_data.question ?? "", @"^Drag \d+ (.+) into the box!$");
        string recap = m.Success ? $"{_data.targetCount} {m.Groups[1].Value}!" : null;
        CompleteWithRecap(recap, 1f);
    }

    private void CheckAnswer() {
        if (_completed) return;
        VoiceGuide.Instance?.Stop();
        GameManager.Instance?.Audio.PlayButton();
        if (_itemsInZone == _data.targetCount) {
            _completed = true;
            FreezeItems();
            HandleCorrect();
        } else {
            if (_feedbackText != null) _feedbackText.text = _data.feedbackWrong;
            RecordWrong();
        }
    }

    // Hint + Tutorial: drag from the first pool item into the target zone
    protected override void ShowHint() {
        var poolItem = _poolItems.Find(go => go != null && go.transform.parent == _itemPool);
        if (poolItem == null) return;
        var fromRT = poolItem.GetComponent<RectTransform>();
        var toRT   = _targetZone.GetComponent<RectTransform>();
        if (fromRT != null && toRT != null)
            HandGestureUI.Instance?.ShowDrag(fromRT, toRT);
    }

    protected override void ShowTutorial(System.Action onDone) {
        if (_poolItems.Count == 0) { onDone?.Invoke(); return; }
        var fromRT = _poolItems[0].GetComponent<RectTransform>();
        var toRT   = _targetZone.GetComponent<RectTransform>();
        if (fromRT != null && toRT != null)
            HandGestureUI.Instance?.ShowDrag(fromRT, toRT, onDone);
        else
            onDone?.Invoke();
    }
}

public class DragToZoneItem : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler {
    private Canvas        _canvas;
    private RectTransform _rt;
    private CanvasGroup   _cg;
    private GameObject    _placeholder;   // reserves the layout slot while dragging
    private Transform     _targetZone;
    private Transform     _pool;
    private bool          _inZone;
    private System.Action _onEnter;
    private System.Action _onLeave;

    public void Setup(Transform zone, Transform pool, System.Action onEnter, System.Action onLeave) {
        _targetZone = zone;
        _pool       = pool;
        _onEnter    = onEnter;
        _onLeave    = onLeave;
    }

    private void Awake() {
        _canvas = GetComponentInParent<Canvas>();
        _rt     = GetComponent<RectTransform>();
        _cg     = GetComponent<CanvasGroup>();
        if (_cg == null) _cg = gameObject.AddComponent<CanvasGroup>();
    }

    public void OnBeginDrag(PointerEventData e) {
        // Reserve our slot so siblings keep their positions until the drop resolves.
        _placeholder = DragDropUtil.CreatePlaceholder(_rt);
        transform.SetParent(_canvas.transform, true);
        _cg.blocksRaycasts = false;
    }

    public void OnDrag(PointerEventData e) =>
        _rt.anchoredPosition += e.delta / _canvas.scaleFactor;

    public void OnEndDrag(PointerEventData e) {
        _cg.blocksRaycasts = true;
        bool dropped = IsOverZone(e);

        if (dropped && !_inZone) {
            // Pool -> zone: the zone's grid arranges it next to the others.
            DragDropUtil.ClearPlaceholder(ref _placeholder);
            transform.SetParent(_targetZone, false);
            _inZone = true;
            _onEnter?.Invoke();
        } else if (!dropped && _inZone) {
            // Zone -> out: rejoin the pool grid.
            DragDropUtil.ClearPlaceholder(ref _placeholder);
            transform.SetParent(_pool, false);
            _inZone = false;
            _onLeave?.Invoke();
        } else {
            // Dropped where it started (or nowhere valid): back into the reserved slot.
            DragDropUtil.ReturnToSlot(_rt, ref _placeholder);
        }
    }

    private bool IsOverZone(PointerEventData e) {
        if (_targetZone == null) return false;
        var zoneRT = _targetZone.GetComponent<RectTransform>();
        var cam    = _canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : _canvas.worldCamera;
        return RectTransformUtility.RectangleContainsScreenPoint(zoneRT, e.position, cam);
    }
}

public class DropZoneReceiver : MonoBehaviour, IDropHandler {
    public void OnDrop(PointerEventData eventData) { }
}
