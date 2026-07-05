using UnityEngine;
using LeanTweenNew;

/// <summary>
/// Convenience wrappers for LeanTween patterns that don't have a direct single-method equivalent.
/// </summary>
public static class LTHelper {
    /// <summary>Scale punch: grows by <c>punch</c> then snaps back.</summary>
    public static void PunchScale(GameObject go, Vector3 punch, float dur) {
        Vector3 orig = go.transform.localScale;
        LeanTween.scale(go, orig + punch, dur * 0.55f)
            .setEase(LeanTweenType.easeOutBack)
            .setOnComplete(() =>
                LeanTween.scale(go, orig, dur * 0.45f).setEase(LeanTweenType.easeInBack));
    }

    /// <summary>Shake position on the X axis.</summary>
    public static void ShakeX(GameObject go, float dur, float strength = 10f) {
        float origX = go.transform.localPosition.x;
        LeanTween.value(go, origX - strength, origX + strength, dur)
            .setEase(LeanTweenType.easeShake)
            .setOnUpdate((float v) => {
                var pos = go.transform.localPosition;
                pos.x = v;
                go.transform.localPosition = pos;
            })
            .setOnComplete(() => {
                var pos = go.transform.localPosition;
                pos.x = origX;
                go.transform.localPosition = pos;
            });
    }

    /// <summary>Shake position on the X axis for world-space transforms.</summary>
    public static void ShakeXWorld(GameObject go, float dur, float strength = 10f) {
        float origX = go.transform.position.x;
        LeanTween.value(go, origX - strength, origX + strength, dur)
            .setEase(LeanTweenType.easeShake)
            .setOnUpdate((float v) => {
                var pos = go.transform.position;
                pos.x = v;
                go.transform.position = pos;
            })
            .setOnComplete(() => {
                var pos = go.transform.position;
                pos.x = origX;
                go.transform.position = pos;
            });
    }

    /// <summary>Fade a UI Image's alpha via its RectTransform.</summary>
    public static void FadeImage(UnityEngine.UI.Image img, float to, float dur) {
        var rt = img.GetComponent<RectTransform>();
        if (rt != null) LeanTween.alpha(rt, to, dur);
        else            LeanTween.alpha(img.gameObject, to, dur);
    }

    /// <summary>Tween a UI Image's color via its RectTransform.</summary>
    public static void ColorImage(UnityEngine.UI.Image img, Color to, float dur) {
        var rt = img.GetComponent<RectTransform>();
        if (rt != null) LeanTween.color(rt, to, dur);
        else            LeanTween.color(img.gameObject, to, dur);
    }

    /// <summary>Tween a UI Image's color, then tween it back to a second color after <c>holdDur</c>.</summary>
    public static void ColorImageFlash(UnityEngine.UI.Image img, Color flashColor, float flashDur,
                                       Color returnColor, float returnDur) {
        ColorImage(img, flashColor, flashDur);
        LeanTween.delayedCall(img.gameObject, flashDur, () => ColorImage(img, returnColor, returnDur));
    }
}
