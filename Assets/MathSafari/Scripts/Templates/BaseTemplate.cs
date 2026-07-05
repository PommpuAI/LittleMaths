using System;
using Newtonsoft.Json.Linq;
using UnityEngine;

public abstract class BaseTemplate : MonoBehaviour, IActivityTemplate {
    public event Action<int> OnComplete;
    protected ActivityData _meta;
    protected int _attemptsUsed;
    protected int _wrongAnswers;

    public virtual void Populate(JToken data, ActivityData meta) {
        _meta = meta;
        _attemptsUsed = 0;
        _wrongAnswers = 0;
        if (data != null)
            OnPopulate(data);
        else
            Debug.LogWarning($"[{GetType().Name}] Null templateData for {meta?.activityId}");
    }

    protected abstract void OnPopulate(JToken data);

    protected void Complete(bool allCorrect) {
        int stars = CalculateStars(allCorrect);
        OnComplete?.Invoke(stars);
    }

    protected virtual int CalculateStars(bool allCorrect) {
        if (!allCorrect) return 0;
        int max = _meta != null ? _meta.starsAvailable : 3;
        if (_wrongAnswers == 0) return max;
        if (_wrongAnswers == 1) return Mathf.Max(1, max - 1);
        return 1;
    }

    public virtual void OnExit() => Destroy(gameObject);

    protected Color ParseColor(string hex, Color fallback) {
        return ColorUtility.TryParseHtmlString(hex, out Color c) ? c : fallback;
    }

    // Activates an instantiated sub-prefab and ensures all Behaviour components are
    // enabled, guarding against prefabs that were saved with components disabled.
    public static void EnableInstance(GameObject go) {
        go.SetActive(true);
        foreach (var b in go.GetComponentsInChildren<Behaviour>(true))
            b.enabled = true;
    }
}
