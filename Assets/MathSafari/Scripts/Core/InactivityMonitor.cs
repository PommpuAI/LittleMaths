using System;
using UnityEngine;
using MathSafari;

/// <summary>
/// Detects when the player hasn't touched the screen for TimeoutSeconds.
/// Lives on GameManager. Templates call Register() when they load and
/// Unregister() when they complete or are destroyed.
///
/// Any touch or mouse click resets the timer automatically.
/// </summary>
public class InactivityMonitor : MonoBehaviour {
    public static InactivityMonitor Instance { get; private set; }

    public float TimeoutSeconds = 10f;

    private Action  _onInactive;
    private float   _timer;
    private bool    _active;
    private bool    _hintShown;   // prevents re-triggering until the player interacts again

    void Awake() {
        if (Instance != null) { Destroy(this); return; }
        Instance = this;
    }

    void Update() {
        if (!_active) return;

        bool playerTouched = Input.touchCount > 0 || Input.GetMouseButtonDown(0);
        if (playerTouched) {
            Reset();
            return;
        }

        if (_hintShown) return;

        _timer += Time.deltaTime;
        if (_timer >= TimeoutSeconds) {
            _hintShown = true;
            _onInactive?.Invoke();
        }
    }

    /// <summary>Start monitoring. Called by BaseTemplate after Populate().</summary>
    public void Register(Action onInactive) {
        _onInactive = onInactive;
        _timer      = 0;
        _hintShown  = false;
        _active     = true;
    }

    /// <summary>Stop monitoring. Called when template completes or is destroyed.</summary>
    public void Unregister() {
        _active     = false;
        _onInactive = null;
    }

    /// <summary>Reset timer — call this on any meaningful player interaction.</summary>
    public void Reset() {
        _timer     = 0;
        _hintShown = false;
    }
}
