#if TRAILER_CAPTURE
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using MathSafari;

// Trailer capture driver. Compiled ONLY when the TRAILER_CAPTURE scripting
// define is set, so it can never affect a normal build. On boot it waits for
// GameManager, then drives a fully hands-free reel for screen recording:
//   1. a short tour of the menu screens (Home / Topics / Unit Map),
//   2. one activity of every template type through the real Game screen,
//   3. a guaranteed 3-star + confetti celebration finale.
public class TemplateShowcase : MonoBehaviour
{
    // Order chosen to open gentle (intros/counting) and build up to richer activities.
    static readonly string[] Order =
    {
        "NUMBER_INTRO", "COUNT_AND_TAP", "DRAG_TO_COUNT", "MATCH_NUMBER_TO_GROUP",
        "COMPARE_GROUPS", "NUMBER_ORDER", "NUMBER_LINE", "ADDITION_VISUAL",
        "FILL_IN_THE_BLANK", "QUIZ_MULTIPLE_CHOICE", "SHAPE_INTRO", "IDENTIFY_SHAPE",
        "SORT_AND_CLASSIFY",
    };

    const float MenuSeconds     = 4.5f;
    const float PerTemplateSecs = 9f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        var go = new GameObject("~TemplateShowcase");
        DontDestroyOnLoad(go);
        go.AddComponent<TemplateShowcase>();
    }

    IEnumerator Start()
    {
        // Wait for the game to finish booting (managers + curriculum parsed).
        float t = 0f;
        while ((GameManager.Instance == null ||
                GameManager.Instance.Curriculum == null ||
                !GameManager.Instance.Curriculum.IsLoaded) && t < 30f)
        {
            t += Time.unscaledDeltaTime;
            yield return null;
        }

        var gm = GameManager.Instance;
        if (gm == null || gm.Curriculum == null || !gm.Curriculum.IsLoaded)
        {
            Debug.LogError("[Showcase] GameManager/curriculum not ready — aborting.");
            yield break;
        }

        // Give topics catalog / learning path a moment to finish building.
        yield return new WaitForSeconds(1.5f);

        Debug.Log("[Showcase] <<<CAPTURE-BEGIN>>>");

        // ── 1. Menu tour ──────────────────────────────────────────────────
        foreach (var screen in new[] { "MainMenu", "Topics", "UnitMap" })
        {
            Debug.Log($"[Showcase] screen: {screen}");
            gm.Screens.Show(screen);
            yield return new WaitForSeconds(MenuSeconds);
        }

        // ── 2. Template montage ───────────────────────────────────────────
        var picks = new List<(string unit, ActivityData act, string type)>();
        foreach (var type in Order)
        {
            var found = FindActivity(gm, type);
            if (found.act != null) picks.Add((found.unit, found.act, type));
            else Debug.LogWarning($"[Showcase] no activity found for template {type}");
        }

        if (picks.Count > 0)
        {
            // Show the Game screen so GameScreenController wires the loader's
            // template parent (it will NOT auto-load under TRAILER_CAPTURE).
            gm.Curriculum.SetActivity(picks[0].unit, picks[0].act.activityId);
            gm.Screens.Show("Game");
            yield return null;
            yield return null;

            for (int i = 0; i < picks.Count; i++)
            {
                var p = picks[i];
                Debug.Log($"[Showcase] >>> {i + 1}/{picks.Count}  {p.type}  ({p.unit}/{p.act.activityId})");
                gm.Curriculum.SetActivity(p.unit, p.act.activityId);
                gm.Loader.ShowcaseMount(p.act);   // display only — no reward/advance
                yield return new WaitForSeconds(PerTemplateSecs);
            }
        }

        // ── 3. Confetti finale ────────────────────────────────────────────
        var reward = FindFirstObjectByType<StarRewardUI>(FindObjectsInactive.Include);
        if (reward != null)
        {
            var canvas = FindFirstObjectByType<Canvas>();
            if (canvas != null) reward.transform.SetParent(canvas.transform, false);
            reward.transform.SetAsLastSibling();
            Debug.Log("[Showcase] finale: 3-star + confetti");
            reward.Show(3, 3, () => { });
            yield return new WaitForSeconds(6f);
        }
        else
        {
            Debug.LogWarning("[Showcase] no StarRewardUI found for finale.");
        }

        Debug.Log("[Showcase] DONE <<<CAPTURE-END>>>");
    }

    static (string unit, ActivityData act) FindActivity(GameManager gm, string type)
    {
        var units = gm.Curriculum.Data?.curriculum?.units;
        if (units == null) return (null, null);
        foreach (var u in units)
        {
            if (u.activities == null) continue;
            var a = u.activities.Find(x => x.templateType == type);
            if (a != null) return (u.unitId, a);
        }
        return (null, null);
    }
}
#endif
