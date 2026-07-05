using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class TopicCard : MonoBehaviour {
    [SerializeField] private Image    _background;      // full-card illustrated art
    [SerializeField] private TMP_Text _titleText;
    [SerializeField] private TMP_Text _descriptionText;
    [SerializeField] private TMP_Text _progressText;
    [SerializeField] private Image    _progressFill;
    [SerializeField] private Button   _playButton;

    private static readonly Color DescColor = new Color(0.28f, 0.26f, 0.32f);

    public void Setup(TopicData topic, int completed, int total, System.Action onPlay) {
        Color accent = new Color(0.35f, 0.3f, 0.7f);
        if (!string.IsNullOrEmpty(topic.accent))
            ColorUtility.TryParseHtmlString(topic.accent, out accent);

        if (_titleText != null) {
            _titleText.text  = topic.title;
            _titleText.color = accent;
        }
        if (_descriptionText != null) {
            _descriptionText.text  = topic.description;
            _descriptionText.color = DescColor;
        }
        if (_progressText != null) {
            _progressText.text  = $"{completed}/{total}";
            _progressText.color = accent;
        }
        if (_progressFill != null)
            _progressFill.fillAmount = total > 0 ? completed / (float)total : 0f;

        // Illustrated card background generated per topic (mascot + border, no text).
        if (_background != null) {
            SpriteLoader.Load($"sprites/topic_cards/{topic.topicId}.png", s => {
                if (_background == null) return;
                if (s != null) {
                    _background.sprite = s;
                    _background.color  = Color.white;
                }
            });
        }

        if (_playButton != null) {
            _playButton.onClick.RemoveAllListeners();
            _playButton.onClick.AddListener(() => onPlay?.Invoke());
        }
    }
}
