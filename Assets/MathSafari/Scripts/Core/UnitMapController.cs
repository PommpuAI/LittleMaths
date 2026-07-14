using UnityEngine;
using UnityEngine.UI;
using MathSafari;

public class UnitMapController : MonoBehaviour {
    [SerializeField] private Transform  _unitListContainer;
    [SerializeField] private GameObject _unitCardPrefab;
    [SerializeField] private Button     _backButton;

    private void Start() {
        if (_backButton != null) {
            _backButton.onClick.RemoveAllListeners();
            _backButton.onClick.AddListener(() =>
                GameManager.Instance.Screens.Show("MainMenu"));
        }

        VoiceGuide.Instance?.SpeakQuestion("Pick a world to explore!");

        if (!GameManager.Instance.Curriculum.IsLoaded) {
            Debug.LogError("[UnitMapController] Curriculum not loaded!");
            return;
        }

        var units = GameManager.Instance.Curriculum.Data.curriculum.units;
        foreach (var unit in units) {
            var card = Instantiate(_unitCardPrefab, _unitListContainer);
            BaseTemplate.EnableInstance(card);
            bool unlocked = GameManager.Instance.Curriculum.IsUnitUnlocked(unit);
            card.GetComponent<UnitCard>().Setup(unit, unlocked, () => OpenUnit(unit));
        }
    }

    private void OpenUnit(UnitData unit) {
        var panel = FindFirstObjectByType<ActivityListPanel>(FindObjectsInactive.Include);
        if (panel != null)
            panel.Show(unit);
        else
            Debug.LogError("[UnitMapController] ActivityListPanel not found.");
    }
}
