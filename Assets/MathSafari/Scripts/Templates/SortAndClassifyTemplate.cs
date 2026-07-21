using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using LeanTweenNew;
using MathSafari;

public class SortAndClassifyTemplate : BaseTemplate {
    [SerializeField] private TMP_Text   _questionText;
    [SerializeField] private Transform  _itemBank;
    [SerializeField] private Transform  _bucketsContainer;
    [SerializeField] private GameObject _draggableItemPrefab;
    [SerializeField] private GameObject _bucketPrefab;

    private SortAndClassifyData _data;
    private int _correctlyPlaced;

    protected override string GetVoicePrompt() => _data?.question;

    protected override void OnPopulate(JToken data) {
        _data = data.ToObject<SortAndClassifyData>();
        _correctlyPlaced = 0;
        _questionText.text = _data.question;

        foreach (Transform child in _itemBank)        Destroy(child.gameObject);
        foreach (Transform child in _bucketsContainer) Destroy(child.gameObject);

        foreach (var bucket in _data.buckets) {
            var go   = Instantiate(_bucketPrefab, _bucketsContainer);
            BaseTemplate.EnableInstance(go);
            var zone = go.GetComponent<BucketDropZone>();
            if (zone == null) zone = go.AddComponent<BucketDropZone>();
            var lbl  = go.GetComponentInChildren<TMP_Text>();
            if (lbl != null) lbl.text = bucket.label;
            // Color-sort activities: tint the bucket so it matches its items.
            bool tinted = TryGetNamedColor(bucket.acceptType, out var bucketColor);
            if (tinted) {
                var bImg = go.GetComponent<Image>();
                if (bImg != null) bImg.color = bucketColor;
            }
            SpriteLoader.Load(bucket.sprite, s => {
                if (go == null) return;
                var img = go.GetComponent<Image>();
                if (img != null && s != null) {
                    img.sprite = s;
                    // Drop the dark zone tint once real art is in (color tints stay).
                    if (!tinted) img.color = Color.white;
                }
            });

            // Items placed in the bucket arrange in a small grid above the label.
            var itemsGO = new GameObject("Items", typeof(RectTransform));
            var itemsRT = (RectTransform)itemsGO.transform;
            itemsRT.SetParent(go.transform, false);
            itemsRT.anchorMin = new Vector2(0.06f, 0.3f);
            itemsRT.anchorMax = new Vector2(0.94f, 0.95f);
            itemsRT.offsetMin = itemsRT.offsetMax = Vector2.zero;
            DragDropUtil.EnsureGrid(itemsRT, new Vector2(56, 56), new Vector2(4, 4));

            zone.Setup(bucket.id, bucket.acceptType, OnItemDropped);
            zone.ItemsContainer = itemsRT;
        }

        foreach (var item in _data.items) {
            var go   = Instantiate(_draggableItemPrefab, _itemBank);
            BaseTemplate.EnableInstance(go);
            var drag = go.GetComponent<DraggableSortItem>();
            if (drag == null) drag = go.AddComponent<DraggableSortItem>();
            // Color-sort activities: the item's type IS its color — apply it so
            // the child can see what to sort even with placeholder sprites.
            if (TryGetNamedColor(item.type, out var itemColor)) {
                var iImg = go.GetComponent<Image>();
                if (iImg != null) iImg.color = itemColor;
            }
            SpriteLoader.Load(item.sprite, s => {
                if (go == null) return;
                var img = go.GetComponent<Image>();
                if (img != null && s != null) img.sprite = s;
            });
            drag.Setup(item.id, item.type);
        }
    }

    private static readonly Dictionary<string, Color> NamedColors = new() {
        ["red"]    = new Color(0.90f, 0.22f, 0.21f),
        ["blue"]   = new Color(0.16f, 0.47f, 0.96f),
        ["green"]  = new Color(0.20f, 0.72f, 0.29f),
        ["yellow"] = new Color(1.00f, 0.83f, 0.15f),
        ["orange"] = new Color(1.00f, 0.55f, 0.10f),
        ["purple"] = new Color(0.61f, 0.31f, 0.88f),
        ["pink"]   = new Color(1.00f, 0.47f, 0.72f),
        ["brown"]  = new Color(0.55f, 0.36f, 0.20f),
        ["black"]  = new Color(0.15f, 0.15f, 0.15f),
        ["white"]  = Color.white,
        ["gray"]   = new Color(0.55f, 0.55f, 0.55f),
        ["grey"]   = new Color(0.55f, 0.55f, 0.55f),
    };

    private static bool TryGetNamedColor(string name, out Color color) {
        color = Color.white;
        return !string.IsNullOrEmpty(name)
            && NamedColors.TryGetValue(name.Trim().ToLowerInvariant(), out color);
    }

    private void OnItemDropped(string itemType, string acceptType, GameObject itemGO, BucketDropZone zone) {
        if (itemType == acceptType) {
            var drag = itemGO.GetComponent<DraggableSortItem>();
            if (drag != null) drag.PlaceInto(zone.ItemsContainer != null ? zone.ItemsContainer : zone.transform);

            // Correct drop: scale up and down (punch scale)
            LTHelper.PunchScale(zone.gameObject, Vector3.one * 0.15f, 0.3f);

            GameManager.Instance.Audio.PlaySFX("audio/sfx/pop.mp3");
            _correctlyPlaced++;

            // Speak the bucket's name on every correct drop: "Circles!", "Red!"…
            var bucket = _data.buckets.Find(b => b.id == zone.BucketId);
            string bucketVO = string.IsNullOrEmpty(bucket?.label) ? null : bucket.label + "!";

            if (_correctlyPlaced >= _data.items.Count) {
                // Final drop: bucket VO first, reward screen 0.3 s after it ends.
                CompleteWithRecap(bucketVO, 0.5f);
            } else if (bucketVO != null) {
                // Interrupts the previous label so rapid sorting always voices the latest.
                VoiceGuide.Instance?.SpeakQuestion(bucketVO);
            }
        } else {
            RecordWrong();
            
            // Wrong drop: gentle rotation wiggle shake to avoid layout-group translation conflict
            LeanTween.cancel(zone.gameObject);
            zone.transform.localRotation = Quaternion.identity;
            LeanTween.rotateAroundLocal(zone.gameObject, Vector3.forward, 4f, 0.08f)
                .setLoopPingPong(2)
                .setOnComplete(() => zone.transform.localRotation = Quaternion.identity);

            GameManager.Instance.Audio.PlaySFX("audio/sfx/wrong.mp3");
        }
    }

    // Hint after 3 wrong / inactivity: drag an unsorted item into its bucket.
    protected override void ShowHint() {
        DraggableSortItem item = null;
        foreach (Transform t in _itemBank) {
            var d = t.GetComponent<DraggableSortItem>();
            if (d != null && d.enabled) { item = d; break; }
        }
        if (item == null) return;

        BucketDropZone targetZone = null;
        foreach (Transform t in _bucketsContainer) {
            var z = t.GetComponent<BucketDropZone>();
            if (z != null && z.AcceptType == item.ItemType) { targetZone = z; break; }
        }
        if (targetZone == null) return;

        HandGestureUI.Instance?.ShowDrag(
            item.GetComponent<RectTransform>(), targetZone.GetComponent<RectTransform>());
    }
}

public class BucketDropZone : MonoBehaviour, IDropHandler {
    public string BucketId   { get; private set; }
    public string AcceptType { get; private set; }
    public Transform ItemsContainer;   // grid the accepted items settle into
    private System.Action<string, string, GameObject, BucketDropZone> _onDrop;

    public void Setup(string id, string acceptType, System.Action<string, string, GameObject, BucketDropZone> onDrop) {
        BucketId   = id;
        AcceptType = acceptType;
        _onDrop    = onDrop;
    }

    public void OnDrop(PointerEventData eventData) {
        var drag = eventData.pointerDrag?.GetComponent<DraggableSortItem>();
        if (drag != null)
            _onDrop?.Invoke(drag.ItemType, AcceptType, drag.gameObject, this);
    }
}

public class DraggableSortItem : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler {
    public string ItemId   { get; private set; }
    public string ItemType { get; private set; }

    private RectTransform _rt;
    private Canvas        _canvas;
    private CanvasGroup   _cg;
    private GameObject    _placeholder;   // reserves the bank slot while dragging

    public void Setup(string id, string type) { ItemId = id; ItemType = type; }

    private void Awake() {
        _rt     = GetComponent<RectTransform>();
        _canvas = GetComponentInParent<Canvas>();
        _cg     = GetComponent<CanvasGroup>();
        if (_cg == null) _cg = gameObject.AddComponent<CanvasGroup>();
    }

    /// <summary>Correct drop: settle into the bucket's item grid and stop being draggable.</summary>
    public void PlaceInto(Transform container) {
        DragDropUtil.ClearPlaceholder(ref _placeholder);
        transform.SetParent(container, false);
        transform.localScale = Vector3.one;
        enabled = false;
    }

    public void OnBeginDrag(PointerEventData e) {
        // Unity fires drag events even on disabled components — guard placed items.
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
        // Still parented to the canvas means no bucket accepted it — back to the
        // reserved bank slot, where the layout group positions it cleanly.
        if (transform.parent == _canvas.transform)
            DragDropUtil.ReturnToSlot(_rt, ref _placeholder);
        else
            DragDropUtil.ClearPlaceholder(ref _placeholder);
    }
}
