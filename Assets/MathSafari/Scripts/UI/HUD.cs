using TMPro;
using UnityEngine;
using UnityEngine.UI;
using MathSafari;

public class HUD : MonoBehaviour {
    [SerializeField] private TMP_Text _unitNameText;
    [SerializeField] private Slider   _progressBar;
    [SerializeField] private Button   _homeButton;
    [SerializeField] private TMP_Text _starCountText;

    private void Start() {
        if (_homeButton != null)
            _homeButton.onClick.AddListener(OnHomePressed);
        Refresh();
    }

    public void Refresh() {
        if (GameManager.Instance == null) return;
        var curriculum = GameManager.Instance.Curriculum;
        if (curriculum.CurrentUnit == null) return;

        _unitNameText.text = curriculum.CurrentUnit.unitTitle;

        var unit = curriculum.CurrentUnit;
        int totalActivities = unit.activities.Count;
        int currentIndex    = unit.activities.IndexOf(curriculum.CurrentActivity);
        _progressBar.value  = totalActivities > 0 ? (float)currentIndex / totalActivities : 0f;

        int stars = GameManager.Instance.Progress.GetUnitStars(unit.unitId);
        // _starCountText.text = $"Stars: {stars}";
        _starCountText.text = $"{stars}";
    }

    private void OnHomePressed() {
        // Leave mid-session: return to wherever this session was started from.
        string home = PlaySession.CurrentMode != PlaySession.Mode.None
            ? PlaySession.ReturnScene : "MainMenu";
        PlaySession.Clear();
        GameManager.Instance.Screens.Show(home);
    }
}
