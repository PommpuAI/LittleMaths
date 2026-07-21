using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using LeanTweenNew;

public class NumberLineTemplate : BaseTemplate {
    [SerializeField] private TMP_Text   _questionText;
    [SerializeField] private Transform  _lineContainer;
    [SerializeField] private GameObject _numberTokenPrefab;
    [SerializeField] private Image      _hopperImage;
    [SerializeField] private Button     _forwardBtn;
    [SerializeField] private Button     _backBtn;
    [SerializeField] private Button     _checkBtn;
    [SerializeField] private TMP_Text   _hopCountText;
    [SerializeField] private Sprite     _highlightSprite;
    [SerializeField] private Sprite     _nextPathSprite;
    [SerializeField] private Sprite     _currentPathSprite;

    private NumberLineData       _data;
    private int                  _currentPos;
    private int                  _hopsLeft;
    private List<RectTransform>  _tokens = new();
    private List<GameObject>     _spawnedPaths = new();

    protected override string GetVoicePrompt() => _data?.question;

    protected override void OnPopulate(JToken data) {
        _data = data.ToObject<NumberLineData>();
        if (_data.correctAnswer > _data.lineEnd) {
            Debug.LogWarning($"NumberLine: correctAnswer {_data.correctAnswer} beyond lineEnd {_data.lineEnd}; extending line.");
            _data.lineEnd = _data.correctAnswer;
        }
        if (_data.startPosition < _data.lineStart || _data.startPosition > _data.lineEnd) {
            Debug.LogWarning($"NumberLine: startPosition {_data.startPosition} outside [{_data.lineStart}, {_data.lineEnd}]; clamping.");
            _data.startPosition = Mathf.Clamp(_data.startPosition, _data.lineStart, _data.lineEnd);
        }
        _currentPos = _data.startPosition;
        _hopsLeft   = _data.hops;
        _questionText.text = _data.question;

        BuildNumberLine();
        LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)_lineContainer);

        // Force the hopper RectTransform to non-stretching layout coordinates
        var hopperRT = _hopperImage.GetComponent<RectTransform>();
        if (hopperRT != null) {
            hopperRT.anchorMin = new Vector2(0.5f, 0.5f);
            hopperRT.anchorMax = new Vector2(0.5f, 0.5f);
            hopperRT.pivot     = new Vector2(0.5f, 0f); // Pivot at bottom center
            hopperRT.sizeDelta = new Vector2(120f, 120f);
        }

        UpdateHopperPosition(animate: false);
        UpdateHopCounter();
        UpdatePaths();

        SpriteLoader.Load(_data.hopperSprite, s => {
            if (_hopperImage != null) _hopperImage.sprite = s;
        });

        _forwardBtn.onClick.RemoveAllListeners();
        _backBtn.onClick.RemoveAllListeners();
        _checkBtn.onClick.RemoveAllListeners();
        _forwardBtn.onClick.AddListener(() => Hop(+1));
        _backBtn.onClick.AddListener(()    => Hop(-1));
        _checkBtn.onClick.AddListener(CheckAnswer);
    }

    private void BuildNumberLine() {
        foreach (Transform child in _lineContainer) Destroy(child.gameObject);
        _tokens.Clear();

        for (int n = _data.lineStart; n <= _data.lineEnd; n++) {
            var go  = Instantiate(_numberTokenPrefab, _lineContainer);
            BaseTemplate.EnableInstance(go);
            var lbl = go.GetComponentInChildren<TMP_Text>();
            if (lbl != null) lbl.text = n.ToString();
            var img = go.GetComponent<Image>();
            if (img != null && n == _data.startPosition) {
                if (_highlightSprite != null) {
                    img.sprite = _highlightSprite;
                    img.color = Color.white;
                } else {
                    img.color = new Color(1f, 0.6f, 0.2f);
                }
            }
            _tokens.Add(go.GetComponent<RectTransform>());
        }
    }

    private void Hop(int dir) {
        if (_hopsLeft <= 0) return;
        int next = Mathf.Clamp(_currentPos + dir, _data.lineStart, _data.lineEnd);
        if (next == _currentPos) return;
        _currentPos = next;
        
        if (_currentPos == _data.startPosition) {
            _hopsLeft = _data.hops;
        } else {
            _hopsLeft--;
        }

        UpdateHopCounter();
        UpdateHopperPosition(animate: true);
        UpdatePaths();
    }

    private void UpdateHopCounter() {
        if (_hopCountText != null)
            _hopCountText.text = _hopsLeft > 0 ? $"{_hopsLeft} hops left" : "Check!";
        _forwardBtn.interactable = _hopsLeft > 0 && _currentPos < _data.lineEnd;
        _backBtn.interactable    = _hopsLeft > 0 && _currentPos > _data.lineStart;
    }

    private void UpdateHopperPosition(bool animate) {
        if (_tokens == null || _tokens.Count == 0 || _hopperImage == null) return;
        int idx = _currentPos - _data.lineStart;
        if (idx < 0 || idx >= _tokens.Count) return;
        // Use TransformPoint to scale the offset correctly with the canvas scaling
        Vector3 targetPos = _tokens[idx].TransformPoint(new Vector3(0f, 50f, 0f));
        if (animate)
            LeanTween.move(_hopperImage.gameObject, targetPos, 0.3f).setEase(LeanTweenType.easeOutBack);
        else
            _hopperImage.transform.position = targetPos;
    }

    private void CheckAnswer() {
        if (_currentPos == _data.correctAnswer) {
            Complete(true);
        } else {
            RecordWrong();
            if (_hopperImage != null)
                LTHelper.ShakeXWorld(_hopperImage.gameObject, 0.4f, 10f);
            LeanTween.delayedCall(gameObject, 0.45f, () => {
                _currentPos = _data.startPosition;
                _hopsLeft   = _data.hops;
                UpdateHopCounter();
                UpdateHopperPosition(animate: true);
                UpdatePaths();
            });
        }
    }

    // Hint after 3 wrong / inactivity: point at the button that moves the hopper
    // toward the answer, or the Check button once it has landed on it.
    protected override void ShowHint() {
        if (_data == null) return;
        Button target = null;
        if      (_currentPos < _data.correctAnswer) target = _forwardBtn;
        else if (_currentPos > _data.correctAnswer) target = _backBtn;
        else                                        target = _checkBtn;
        if (target != null && target.gameObject.activeInHierarchy)
            HandGestureUI.Instance?.ShowTap(target.GetComponent<RectTransform>());
    }

    private void UpdatePaths() {
        foreach (var p in _spawnedPaths) {
            if (p != null) Destroy(p);
        }
        _spawnedPaths.Clear();

        if (_tokens == null || _tokens.Count < 2 || _lineContainer == null) return;

        int start = _data.startPosition;
        int current = _currentPos;

        // Draw traversed paths
        int minIdx = Mathf.Min(start, current);
        int maxIdx = Mathf.Max(start, current);
        
        // The last hop index is where the hopper currently landed
        int lastHopIdx = (current > start) ? (current - 1) : current;
        bool flipX = (current < start);

        for (int i = minIdx; i < maxIdx; i++) {
            int tokenIdxA = i - _data.lineStart;
            int tokenIdxB = (i + 1) - _data.lineStart;
            if (tokenIdxA >= 0 && tokenIdxB < _tokens.Count) {
                bool isLastHop = (i == lastHopIdx);
                Sprite spriteToUse = isLastHop ? _nextPathSprite : _currentPathSprite;
                SpawnPathSprite(tokenIdxA, tokenIdxB, spriteToUse, flipX);
            }
        }
    }

    private void SpawnPathSprite(int idxA, int idxB, Sprite sprite, bool flipX) {
        if (sprite == null) return;

        var pathGO = new GameObject("PathImage", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        pathGO.transform.SetParent(_lineContainer.parent, false);

        // Ensure path is rendered behind the hopper but in front of the line
        pathGO.transform.SetSiblingIndex(_hopperImage.transform.GetSiblingIndex());

        var pathRT = pathGO.GetComponent<RectTransform>();
        pathRT.anchorMin = new Vector2(0.5f, 0.5f);
        pathRT.anchorMax = new Vector2(0.5f, 0.5f);
        pathRT.pivot     = new Vector2(0.5f, 0.5f);
        pathRT.localScale = new Vector3(flipX ? -1f : 1f, 1f, 1f);

        var img = pathGO.GetComponent<Image>();
        img.sprite = sprite;
        img.preserveAspect = true;

        // Calculate positions in parent coordinate space (BG)
        Vector3 localPosA = _lineContainer.parent.InverseTransformPoint(_tokens[idxA].position);
        Vector3 localPosB = _lineContainer.parent.InverseTransformPoint(_tokens[idxB].position);

        // Midpoint with vertical offset (e.g. 35f local units above the line)
        Vector3 localCenter = (localPosA + localPosB) * 0.5f + new Vector3(0f, 35f, 0f);
        pathRT.anchoredPosition = localCenter;

        float dist = Vector3.Distance(localPosA, localPosB);
        pathRT.sizeDelta = new Vector2(dist, 55f);

        _spawnedPaths.Add(pathGO);
    }
}
