using UnityEngine;
using MathSafari;

/// <summary>
/// Sits on the Game screen prefab. Points the shared ActivityLoader at this
/// screen's template area and starts the current activity.
/// </summary>
public class GameScreenController : MonoBehaviour {
    [SerializeField] private RectTransform _templateParent;

    private void Start() {
        var gm = GameManager.Instance;
        if (gm == null) return;

        gm.Loader.SetTemplateParent(_templateParent);

        var current = gm.Curriculum.CurrentActivity;
        if (current == null) {
            Debug.LogError("[GameScreen] No activity selected — returning to menu.");
            PlaySession.Clear();
            gm.Screens.Show("MainMenu");
            return;
        }
        gm.Loader.LoadActivity(current);
    }
}
