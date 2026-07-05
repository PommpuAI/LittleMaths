using UnityEngine;

/// <summary>
/// Single-scene navigation: each screen (MainMenu, Topics, UnitMap, Game) is a
/// prefab in Resources/Prefabs/Screens/. Show() destroys the current screen and
/// instantiates the next one under the screen root — nothing survives between
/// screens except the persistent managers.
/// </summary>
public class ScreenManager : MonoBehaviour {
    [SerializeField] private RectTransform _screenRoot;

    private GameObject _current;
    public string CurrentScreen { get; private set; }

    public void SetRoot(RectTransform root) => _screenRoot = root;

    public GameObject Show(string screenName) {
        if (_screenRoot == null) {
            // Fallback for test scenes: mount directly under the first canvas.
            var canvas = FindFirstObjectByType<Canvas>();
            if (canvas == null) {
                Debug.LogError("[ScreenManager] No screen root and no Canvas in scene.");
                return null;
            }
            var rootGO = new GameObject("ScreenRoot", typeof(RectTransform));
            var rt = (RectTransform)rootGO.transform;
            rt.SetParent(canvas.transform, false);
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            _screenRoot = rt;
        }

        if (_current != null) Destroy(_current);

        var prefab = Resources.Load<GameObject>("Prefabs/Screens/Screen_" + screenName);
        if (prefab == null) {
            Debug.LogError($"[ScreenManager] Screen prefab not found: Screen_{screenName}");
            return null;
        }

        _current = Instantiate(prefab, _screenRoot);
        _current.SetActive(true);
        CurrentScreen = screenName;
        return _current;
    }
}
