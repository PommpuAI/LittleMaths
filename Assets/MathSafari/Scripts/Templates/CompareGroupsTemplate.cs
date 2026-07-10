using Newtonsoft.Json.Linq;
using TMPro;
using UnityEngine;
using LeanTweenNew;

public class CompareGroupsTemplate : BaseTemplate {
    [SerializeField] private GroupPanel _panelA;
    [SerializeField] private GroupPanel _panelB;
    [SerializeField] private TMP_Text   _questionText;

    private bool _interactable = true;

    protected override string GetVoicePrompt() => _questionText?.text;

    protected override void OnPopulate(JToken data) {
        var d = data.ToObject<CompareGroupsData>();
        _interactable = true;
        _questionText.text = d.question;
        // Counts stay hidden until the child answers — otherwise the label
        // gives the comparison away without any counting.
        _panelA.Setup(d.groupA.sprites, d.groupA.count, () => HandleTap("A", d.correctAnswer), showCount: false);
        _panelB.Setup(d.groupB.sprites, d.groupB.count, () => HandleTap("B", d.correctAnswer), showCount: false);
    }

    private void HandleTap(string tapped, string correct) {
        if (!_interactable) return;
        _interactable = false;
        VoiceGuide.Instance?.Stop();

        if (tapped == correct) {
            _panelA.RevealCount();
            _panelB.RevealCount();
            (tapped == "A" ? _panelA : _panelB).AnimateCorrect();
            LeanTween.delayedCall(gameObject, 1f, () => Complete(true));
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
}
