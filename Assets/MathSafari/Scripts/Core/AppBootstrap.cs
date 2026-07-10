using System.Collections;
using UnityEngine;
using MathSafari;

/// <summary>
/// Lives in the (only) scene. Holds the loading overlay up until the curriculum,
/// topics and learning path are ready, then shows the MainMenu screen.
/// </summary>
public class AppBootstrap : MonoBehaviour {
    [SerializeField] private GameObject _loadingOverlay;

    IEnumerator Start() {
        if (_loadingOverlay != null) _loadingOverlay.SetActive(true);

        yield return new WaitUntil(() => GameManager.Instance != null);
        var gm = GameManager.Instance;
        yield return new WaitUntil(() => gm.Curriculum.IsLoaded || gm.Curriculum.LoadFailed);

        if (gm.Curriculum.LoadFailed) {
            Debug.LogError("[AppBootstrap] Curriculum failed to load.");
            yield break;   // keep overlay up — nothing is playable
        }

        yield return new WaitUntil(() => gm.Path.IsBuilt);

        if (_loadingOverlay != null) _loadingOverlay.SetActive(false);
        gm.Screens.Show("MainMenu");
    }
}
