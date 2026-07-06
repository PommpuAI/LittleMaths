using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using LeanTweenNew;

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
    private List<GameObject>  _poolItems = new();

    protected override void OnPopulate(JToken data) {
        _data = data.ToObject<DragToCountData>();
        _itemsInZone = 0;
        _questionText.text = _data.question;
        if (_feedbackText != null) _feedbackText.text = string.Empty;

        int displayCount = Mathf.Max(_data.targetCount, Mathf.Min(_data.targetCount + 3, 20));
        foreach (Transform child in _itemPool)   Destroy(child.gameObject);
        foreach (Transform child in _targetZone) Destroy(child.gameObject);
        _poolItems.Clear();

        // Dropped items arrange in a grid inside the box instead of stacking.
        float cell = displayCount > 24 ? 72f : 96f;
        DragDropUtil.EnsureGrid(_targetZone, new Vector2(cell, cell), new Vector2(4, 4));
        var poolGrid = _itemPool.GetComponent<GridLayoutGroup>();
        if (poolGrid != null && displayCount > 24)
            poolGrid.cellSize = new Vector2(cell, cell);   // keep big counts on screen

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
        _itemsInZone++;
        UpdateCounter();
        GameManager.Instance?.Audio.PlayCollect();
        _checkButton.gameObject.SetActive(_itemsInZone > 0);
    }

    private void OnItemLeaveZone() {
        _itemsInZone = Mathf.Max(0, _itemsInZone - 1);
        UpdateCounter();
        _checkButton.gameObject.SetActive(_itemsInZone > 0);
    }

    private void UpdateCounter() {
        if (_counterText != null)
            _counterText.text = $"{_itemsInZone} / {_data.targetCount}";
    }

    protected override string GetVoicePrompt() => _data?.question;

    private void CheckAnswer() {
        GameManager.Instance?.Audio.PlayButton();
        bool correct = _itemsInZone == _data.targetCount;
        if (correct) {
            if (_feedbackText != null) _feedbackText.text = _data.feedbackCorrect;
            _checkButton.interactable = false;
            LeanTween.delayedCall(gameObject, 1f, () => Complete(true));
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
