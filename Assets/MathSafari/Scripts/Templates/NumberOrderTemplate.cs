using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using LeanTweenNew;

public class NumberOrderTemplate : BaseTemplate {
    [SerializeField] private TMP_Text   _questionText;
    [SerializeField] private Transform  _cardPool;
    [SerializeField] private Transform  _orderStrip;
    [SerializeField] private GameObject _numberCardPrefab;
    [SerializeField] private GameObject _slotPrefab;
    [SerializeField] private TMP_Text   _feedbackText;

    private NumberOrderData  _data;
    private List<int>        _sortedOrder;
    private List<GameObject> _poolCards = new();
    private List<GameObject> _slots     = new();
    private int              _nextSlot;

    protected override string GetVoicePrompt() => _data?.question;

    protected override void OnPopulate(JToken data) {
        _data     = data.ToObject<NumberOrderData>();
        _nextSlot = 0;
        _poolCards.Clear();
        _slots.Clear();
        if (_questionText != null) _questionText.text = _data.question;
        if (_feedbackText != null) _feedbackText.text = string.Empty;

        _sortedOrder = new List<int>(_data.numbers);
        if (_data.type == "ascending") _sortedOrder.Sort();
        else                           _sortedOrder.Sort((a, b) => b.CompareTo(a));

        var shuffled = new List<int>(_data.numbers);
        for (int i = shuffled.Count - 1; i > 0; i--) {
            int j = Random.Range(0, i + 1);
            (shuffled[i], shuffled[j]) = (shuffled[j], shuffled[i]);
        }

        foreach (Transform child in _cardPool)   Destroy(child.gameObject);
        foreach (Transform child in _orderStrip) Destroy(child.gameObject);

        foreach (int n in shuffled) {
            var card = Instantiate(_numberCardPrefab, _cardPool);
            BaseTemplate.EnableInstance(card);
            var lbl  = card.GetComponentInChildren<TMP_Text>();
            if (lbl != null) lbl.text = n.ToString();
            var btn = card.GetComponent<Button>();
            int captured = n;
            if (btn != null) btn.onClick.AddListener(() => TapNumber(captured, card));
            _poolCards.Add(card);
        }

        for (int i = 0; i < _data.numbers.Count; i++) {
            var slot = Instantiate(_slotPrefab, _orderStrip);
            BaseTemplate.EnableInstance(slot);
            _slots.Add(slot);
        }
    }

    private void TapNumber(int number, GameObject card) {
        if (_nextSlot >= _sortedOrder.Count) return;
        int expected = _sortedOrder[_nextSlot];

        if (number == expected) {
            var slotLbl = _slots[_nextSlot].GetComponentInChildren<TMP_Text>();
            if (slotLbl != null) {
                slotLbl.text = number.ToString();
                LTHelper.PunchScale(_slots[_nextSlot], Vector3.one * 0.2f, 0.3f);
            }
            card.SetActive(false);
            _nextSlot++;
            if (_nextSlot >= _sortedOrder.Count) {
                // Recap the finished sequence out loud: "1, 2, 3, 4, 5!"
                string recap = string.Join(", ", _sortedOrder) + "!";
                LeanTween.delayedCall(gameObject, 0.5f, () => CompleteWithRecap(recap, 0.3f));
            }
        } else {
            RecordWrong();
            // Gentle rotation wiggle shake to avoid layout-group translation conflict
            LeanTween.cancel(card);
            card.transform.localRotation = Quaternion.identity;
            LeanTween.rotateAroundLocal(card, Vector3.forward, 4f, 0.08f)
                .setLoopPingPong(2)
                .setOnComplete(() => card.transform.localRotation = Quaternion.identity);

            if (_feedbackText != null) _feedbackText.text = "Find the right order!";
        }
    }

    // Hint after 3 wrong / inactivity: tap the number card that comes next in order.
    protected override void ShowHint() {
        if (_sortedOrder == null || _nextSlot >= _sortedOrder.Count) return;
        string expected = _sortedOrder[_nextSlot].ToString();
        foreach (var card in _poolCards) {
            if (card == null || !card.activeSelf) continue;
            var lbl = card.GetComponentInChildren<TMP_Text>();
            if (lbl != null && lbl.text == expected) {
                HandGestureUI.Instance?.ShowTap(card.GetComponent<RectTransform>());
                return;
            }
        }
    }
}
