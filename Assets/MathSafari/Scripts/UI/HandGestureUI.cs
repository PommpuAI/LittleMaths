using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using LeanTweenNew;

/// <summary>
/// Fullscreen overlay that shows an animated hand (Hand1.png) to guide the child.
///
/// Two gesture modes:
///   ShowTap(target)        — hand hovers over a UI element and taps it repeatedly
///   ShowDrag(from, to)     — hand grabs at 'from', drags to 'to', releases, repeats
///
/// Always stays as a standalone ScreenSpaceOverlay canvas with sort order 999
/// so it renders on top of everything. Never reparented.
/// Sprite loaded from Resources/Sprites/UI/Hand1.
/// </summary>
[RequireComponent(typeof(Canvas))]
public class HandGestureUI : MonoBehaviour {
    public static HandGestureUI Instance { get; private set; }

    [SerializeField] private Image _handImage;

    private Canvas        _canvas;
    private RectTransform _myRT;
    private RectTransform _handRT;
    private Coroutine     _animCoroutine;
    private Action        _onHideDone;

    // ── Lifecycle ────────────────────────────────────────────────────────────

    void Awake() {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        _canvas = GetComponent<Canvas>();
        _canvas.renderMode   = RenderMode.ScreenSpaceOverlay;
        _canvas.sortingOrder = 999;

        // Add a CanvasScaler so the hand image is consistent across screen sizes
        var scaler = GetComponent<CanvasScaler>();
        if (scaler == null) scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode         = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight  = 0.5f;

        _myRT = GetComponent<RectTransform>();

        EnsureHandImage();
        Hide();
    }

    private void EnsureHandImage() {
        if (_handImage != null) { _handRT = _handImage.GetComponent<RectTransform>(); return; }

        var go = new GameObject("Hand", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
        go.transform.SetParent(transform, false);
        _handImage = go.GetComponent<Image>();
        _handRT    = go.GetComponent<RectTransform>();

        _handRT.sizeDelta = new Vector2(120, 120);
        _handRT.pivot     = new Vector2(0.3f, 0.9f); // tip of finger is the anchor point

        var sprite = Resources.Load<Sprite>("Sprites/UI/Hand1");
        if (sprite != null) _handImage.sprite = sprite;
        else Debug.LogWarning("[HandGestureUI] Hand1 sprite not found at Resources/Sprites/UI/Hand1");

        _handImage.raycastTarget = false;
        _handImage.preserveAspect = true;
    }

    // ── Public API ───────────────────────────────────────────────────────────

    /// <summary>Animated tap on a UI element. onDone fires after repeatCount taps.</summary>
    public void ShowTap(RectTransform target, Action onDone = null, int repeatCount = 3) {
        if (this == null || gameObject == null) return;
        StopGesture();
        _onHideDone = onDone;
        gameObject.SetActive(true);
        _handImage.gameObject.SetActive(true);
        _animCoroutine = StartCoroutine(TapRoutine(target, repeatCount));
    }

    /// <summary>Animated drag from one UI element to another. onDone fires after repeatCount cycles.</summary>
    public void ShowDrag(RectTransform from, RectTransform to, Action onDone = null, int repeatCount = 2) {
        if (this == null || gameObject == null) return;
        StopGesture();
        _onHideDone = onDone;
        gameObject.SetActive(true);
        _handImage.gameObject.SetActive(true);
        _animCoroutine = StartCoroutine(DragRoutine(from, to, repeatCount));
    }

    /// <summary>Hide the hand immediately.</summary>
    public void Hide() {
        if (this == null || gameObject == null) return;
        StopGesture();
        if (_handImage != null) _handImage.gameObject.SetActive(false);
        gameObject.SetActive(false);
    }

    // ── Animations ───────────────────────────────────────────────────────────

    private IEnumerator TapRoutine(RectTransform target, int repeatCount) {
        _handRT.localScale = Vector3.one;
        var cg = _handImage.GetComponent<CanvasGroup>() ?? _handImage.gameObject.AddComponent<CanvasGroup>();

        for (int i = 0; i < repeatCount; i++) {
            // Fade in at target position
            Vector2 pos = TargetToLocalPos(target);
            _handRT.anchoredPosition = pos + new Vector2(0, 30f);
            cg.alpha = 0;
            yield return Fade(cg, 0, 1, 0.2f);

            // Hover down (press)
            yield return MoveAnchored(_handRT, pos, 0.15f, LeanTweenType.easeInSine);
            // Scale squish to simulate press
            LeanTween.scale(_handImage.gameObject, new Vector3(0.88f, 0.88f, 1f), 0.1f);
            yield return new WaitForSeconds(0.12f);
            // Release
            LeanTween.scale(_handImage.gameObject, Vector3.one, 0.12f);
            yield return MoveAnchored(_handRT, pos + new Vector2(0, 30f), 0.2f, LeanTweenType.easeOutSine);

            // Pause before next tap or fade out
            if (i < repeatCount - 1)
                yield return new WaitForSeconds(0.4f);
        }

        yield return Fade(cg, 1, 0, 0.25f);
        _handImage.gameObject.SetActive(false);
        gameObject.SetActive(false);
        _onHideDone?.Invoke();
        _onHideDone = null;
    }

    private IEnumerator DragRoutine(RectTransform from, RectTransform to, int repeatCount) {
        _handRT.localScale = Vector3.one;
        var cg = _handImage.GetComponent<CanvasGroup>() ?? _handImage.gameObject.AddComponent<CanvasGroup>();

        for (int i = 0; i < repeatCount; i++) {
            Vector2 fromPos = TargetToLocalPos(from);
            Vector2 toPos   = TargetToLocalPos(to);

            // Appear at source
            _handRT.anchoredPosition = fromPos;
            cg.alpha = 0;
            yield return Fade(cg, 0, 1, 0.2f);

            // Hover down — grab
            yield return MoveAnchored(_handRT, fromPos - new Vector2(0, 20f), 0.15f, LeanTweenType.easeInSine);
            LeanTween.scale(_handImage.gameObject, new Vector3(0.85f, 0.85f, 1f), 0.1f);
            yield return new WaitForSeconds(0.15f);

            // Drag to destination (slightly squished to look like it's carrying weight)
            yield return MoveAnchored(_handRT, toPos, 0.6f, LeanTweenType.easeInOutSine);
            LeanTween.scale(_handImage.gameObject, Vector3.one, 0.12f);
            yield return new WaitForSeconds(0.2f);

            // Release — lift up
            yield return MoveAnchored(_handRT, toPos + new Vector2(0, 30f), 0.2f, LeanTweenType.easeOutSine);
            yield return Fade(cg, 1, 0, 0.2f);
            yield return new WaitForSeconds(0.35f);
        }

        _handImage.gameObject.SetActive(false);
        gameObject.SetActive(false);
        _onHideDone?.Invoke();
        _onHideDone = null;
    }

    // ── Helpers ──────────────────────────────────────────────────────────────

    private void StopGesture() {
        if (this == null || gameObject == null) return;
        if (_animCoroutine != null) {
            StopCoroutine(_animCoroutine);
            _animCoroutine = null;
        }
        LeanTween.cancel(gameObject);
        if (_handImage != null) {
            LeanTween.cancel(_handImage.gameObject);
            _handRT.localScale = Vector3.one;
            var cg = _handImage.GetComponent<CanvasGroup>();
            if (cg != null) cg.alpha = 1;
        }
    }

    /// <summary>
    /// Converts a target RectTransform's center into this overlay canvas's local coordinates.
    /// Works correctly regardless of whether the target lives in an Overlay or Camera-space canvas.
    /// </summary>
    private Vector2 TargetToLocalPos(RectTransform rt) {
        // Find the camera used by the target's canvas (null for ScreenSpaceOverlay)
        Camera targetCam = null;
        var targetCanvas = rt.GetComponentInParent<Canvas>();
        if (targetCanvas != null) {
            var root = targetCanvas.rootCanvas;
            if (root.renderMode != RenderMode.ScreenSpaceOverlay)
                targetCam = root.worldCamera ?? Camera.main;
        }

        // Get world-space center of target, then convert to screen point using the correct camera
        Vector3[] corners = new Vector3[4];
        rt.GetWorldCorners(corners);
        Vector3 worldCenter = (corners[0] + corners[2]) / 2f;
        Vector2 screenPoint = RectTransformUtility.WorldToScreenPoint(targetCam, worldCenter);

        // Convert screen point into our overlay canvas's local space (camera is null for overlay)
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            _myRT, screenPoint, null, out Vector2 local);
        return local;
    }

    private IEnumerator MoveAnchored(RectTransform rt, Vector2 target, float duration, LeanTweenType ease) {
        bool done = false;
        LeanTween.value(gameObject, rt.anchoredPosition, target, duration)
            .setEase(ease)
            .setOnUpdate((Vector2 v) => rt.anchoredPosition = v)
            .setOnComplete(() => done = true);
        yield return new WaitUntil(() => done);
    }

    private IEnumerator Fade(CanvasGroup cg, float from, float to, float duration) {
        bool done = false;
        LeanTween.value(gameObject, from, to, duration)
            .setOnUpdate((float v) => cg.alpha = v)
            .setOnComplete(() => done = true);
        yield return new WaitUntil(() => done);
    }
}
