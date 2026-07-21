using Newtonsoft.Json.Linq;
using TMPro;
using UnityEngine;
using LeanTweenNew;

public class CompareGroupsTemplate : BaseTemplate {
    [SerializeField] private GroupPanel _panelA;
    [SerializeField] private GroupPanel _panelB;
    [SerializeField] private TMP_Text   _questionText;

    private CompareGroupsData _data;
    private bool _interactable = true;

    protected override string GetVoicePrompt() => _questionText?.text;

    protected override void OnPopulate(JToken data) {
        _data = data.ToObject<CompareGroupsData>();
        _interactable = true;
        _questionText.text = _data.question;
        // Counts stay hidden until the child answers — otherwise the label
        // gives the comparison away without any counting.
        _panelA.Setup(_data.groupA.sprites, _data.groupA.count, () => HandleTap("A", _data.correctAnswer), showCount: false);
        _panelB.Setup(_data.groupB.sprites, _data.groupB.count, () => HandleTap("B", _data.correctAnswer), showCount: false);
    }

    // Speaks the comparison back once answered, e.g. "5 is more than 2!"
    // (stitched from num_* and sfx_is_more/less_than fragments).
    private string BuildRecap(string tapped) {
        int chosen = tapped == "A" ? _data.groupA.count : _data.groupB.count;
        int other  = tapped == "A" ? _data.groupB.count : _data.groupA.count;
        if (chosen == other) return null;
        return chosen > other ? $"{chosen} is more than {other}!"
                              : $"{chosen} is less than {other}!";
    }

    private void HandleTap(string tapped, string correct) {
        if (!_interactable) return;
        _interactable = false;
        VoiceGuide.Instance?.Stop();

        if (tapped == correct) {
            _panelA.RevealCount();
            _panelB.RevealCount();
            (tapped == "A" ? _panelA : _panelB).AnimateCorrect();
            // Let the revealed counts land for a beat, then recap the comparison.
            LeanTween.delayedCall(gameObject, 0.6f, () => CompleteWithRecap(BuildRecap(tapped), 0.4f));
        } else {
            RecordWrong();
            var panel = tapped == "A" ? _panelA : _panelB;
            panel.AnimateWrong();
            LeanTween.delayedCall(gameObject, 0.8f, () => {
                if (panel != null) panel.ResetTint();
                _interactable = true;
            });
        }
    }

    // Hint after 3 wrong / inactivity: tap the group panel that is the answer.
    protected override void ShowHint() {
        if (_data == null) return;
        var panel = _data.correctAnswer == "A" ? _panelA : _panelB;
        if (panel == null) return;
        var rt = panel.GetComponent<RectTransform>();
        if (rt != null) HandGestureUI.Instance?.ShowTap(rt);
    }
}
