using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using MathSafari;

public class PlaySoundOnClick : MonoBehaviour, IPointerClickHandler {
    public enum SoundType {
        ButtonPress,
        Correct,
        Wrong,
        Win,
        Star,
        Collect
    }

    [SerializeField] private SoundType _soundType = SoundType.ButtonPress;
    [SerializeField] private bool      _bounceOnClick = true;

    public void OnPointerClick(PointerEventData eventData) {
        // Respect the Button's interactable state if it exists
        var button = GetComponent<Button>();
        if (button != null && !button.interactable) return;

        // Gentle tap bounce for tactile feedback (toggle off on large panels).
        if (_bounceOnClick) LTHelper.PunchScale(gameObject, Vector3.one * 0.08f, 0.2f);

        var audio = GameManager.Instance?.Audio;
        if (audio == null) return;

        switch (_soundType) {
            case SoundType.ButtonPress: audio.PlayButton(); break;
            case SoundType.Correct:     audio.PlayCorrect(); break;
            case SoundType.Wrong:       audio.PlayWrong(); break;
            case SoundType.Win:         audio.PlayWin(); break;
            case SoundType.Star:        audio.PlayStar(); break;
            case SoundType.Collect:     audio.PlayCollect(); break;
        }
    }
}
