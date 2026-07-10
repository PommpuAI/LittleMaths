using TMPro;
using UnityEngine;
using UnityEngine.UI;
using LeanTweenNew;
using MathSafari;

public class StarRewardUI : MonoBehaviour {
    [SerializeField] private GameObject _panel;
    [SerializeField] private Image[]    _stars;
    [SerializeField] private Button     _nextButton;
    [SerializeField] private TMP_Text   _congratsText;
    [SerializeField] private Button     _homeButton;

    private ParticleSystem[] _confettiParticles;

    private void Awake() {
        // Find all particle systems in children (including inactive ones)
        _confettiParticles = GetComponentsInChildren<ParticleSystem>(true);
        foreach (var ps in _confettiParticles) {
            var main = ps.main;
            main.playOnAwake = false;
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        // Only hide _panel if it is a CHILD — not this object itself.
        // Hiding gameObject from Awake causes a self-deactivation loop when Show() calls SetActive(true).
        if (_panel != null && _panel != gameObject)
            _panel.SetActive(false);
    }

    private void Start() {
        if (_homeButton != null) {
            _homeButton.onClick.RemoveAllListeners();
            _homeButton.onClick.AddListener(OnHomePressed);
        }
    }

    private void OnHomePressed() {
        GameManager.Instance?.Audio?.PlayButton();
        string home = PlaySession.CurrentMode != PlaySession.Mode.None
            ? PlaySession.ReturnScene : "MainMenu";
        PlaySession.Clear();
        GameManager.Instance?.Screens?.Show(home);
    }

    public void Show(int earned, System.Action onNext) =>
        Show(earned, _stars != null ? _stars.Length : 3, onNext);

    public void Show(int earned, int available, System.Action onNext) {
        // Bring root active first (handles the case where the root itself is the panel)
        if (!gameObject.activeSelf) gameObject.SetActive(true);

        if (_panel != null) {
            _panel.SetActive(true);
            // Animate panel scale in
            _panel.transform.localScale = Vector3.zero;
            LeanTween.scale(_panel, Vector3.one, 0.35f).setEase(LeanTweenType.easeOutBack);
        }

        if (earned > 0) {
            GameManager.Instance?.Audio.PlayWin();

            // Stop any playing confetti from a previous reward screen
            if (_confettiParticles != null) {
                foreach (var ps in _confettiParticles) {
                    if (ps != null) ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                }
            }

            // Play confetti after a 1.0 second delay (once all star punch animations finish)
            LeanTween.delayedCall(_panel != null ? _panel : gameObject, 1.0f, () => {
                if (_confettiParticles != null) {
                    foreach (var ps in _confettiParticles) {
                        if (ps != null) ps.Play();
                    }
                }
            });
        }

        if (_congratsText != null) {
            _congratsText.text = earned >= available && available > 0 ? "Perfect!" :
                                 earned > 0                           ? "Great job!" :
                                                                        "Keep trying!";
        }

        if (_stars != null) {
            for (int i = 0; i < _stars.Length; i++) {
                _stars[i].color = new Color(0.35f, 0.35f, 0.35f);
                _stars[i].transform.localScale = Vector3.one;
            }
            for (int i = 0; i < _stars.Length && i < earned; i++) {
                int c = i;
                LeanTween.delayedCall(_panel != null ? _panel : gameObject, 0.4f + c * 0.22f, () => {
                    LTHelper.ColorImage(_stars[c], Color.yellow, 0.18f);
                    LTHelper.PunchScale(_stars[c].gameObject, Vector3.one * 0.5f, 0.3f);
                    GameManager.Instance?.Audio.PlayStar();
                });
            }
        }

        _nextButton.onClick.RemoveAllListeners();
        _nextButton.onClick.AddListener(() => {
            GameManager.Instance?.Audio.PlayButton();
            var target = _panel != null ? _panel : gameObject;
            LeanTween.scale(target, Vector3.zero, 0.2f)
                .setEase(LeanTweenType.easeInBack)
                .setOnComplete(() => {
                    if (_panel != null && _panel != gameObject)
                        _panel.SetActive(false);
                    else
                        gameObject.SetActive(false);
                    onNext?.Invoke();
                });
        });
    }
}
