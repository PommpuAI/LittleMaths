using UnityEngine;
using Newtonsoft.Json;
using MathSafari;

public class CurriculumManager : MonoBehaviour {
    public CurriculumRoot Data            { get; private set; }
    public UnitData       CurrentUnit     { get; private set; }
    public ActivityData   CurrentActivity { get; private set; }

    private int _unitIndex;
    private int _activityIndex;
    public bool IsLoaded   { get; private set; }
    public bool LoadFailed { get; private set; }

    public void LoadCurriculum() {
        var ta = Resources.Load<TextAsset>("Data/curriculum");
        if (ta == null) {
            LoadFailed = true;
            Debug.LogError("[CurriculumManager] Resources/Data/curriculum TextAsset not found.");
            return;
        }
        try {
            Data = JsonConvert.DeserializeObject<CurriculumRoot>(ta.text);
            IsLoaded = true;
            Debug.Log($"[CurriculumManager] Loaded {Data.curriculum.totalActivities} activities across {Data.curriculum.totalUnits} units.");
        } catch (System.Exception e) {
            LoadFailed = true;
            Debug.LogError($"[CurriculumManager] Failed to parse curriculum: {e.Message}");
        }
    }

    public UnitData GetUnit(string unitId) =>
        Data?.curriculum?.units?.Find(u => u.unitId == unitId);

    public bool IsUnitUnlocked(UnitData unit) {
        if (unit == null) return false;
        if (unit.unlockRequirement == null) return true;
        int stars = GameManager.Instance.Progress.GetUnitStars(unit.unlockRequirement.unitId);
        return stars >= unit.unlockRequirement.minStars;
    }

    public void SetActivity(string unitId, string activityId) {
        CurrentUnit = GetUnit(unitId);
        if (CurrentUnit == null) { Debug.LogError($"Unit not found: {unitId}"); return; }
        CurrentActivity = CurrentUnit.activities.Find(a => a.activityId == activityId);
        if (CurrentActivity == null) { Debug.LogError($"Activity not found: {activityId}"); return; }
        _unitIndex      = Data.curriculum.units.IndexOf(CurrentUnit);
        _activityIndex  = CurrentUnit.activities.IndexOf(CurrentActivity);
    }

    public void SetFirstActivityInUnit(string unitId) {
        var unit = GetUnit(unitId);
        if (unit == null || unit.activities.Count == 0) return;
        SetActivity(unitId, unit.activities[0].activityId);
    }

    /// <summary>
    /// Next sequential activity in the current unit, gated by cumulative unit
    /// stars vs the candidate's starsRequired. Null when the unit is finished
    /// or the child needs more stars first.
    /// </summary>
    public ActivityData GetNextActivity() {
        if (CurrentUnit == null) return null;
        int next = _activityIndex + 1;
        if (next >= CurrentUnit.activities.Count) return null;

        var candidate  = CurrentUnit.activities[next];
        int unitStars  = GameManager.Instance.Progress.GetUnitStars(CurrentUnit.unitId);
        return unitStars >= candidate.starsRequired ? candidate : null;
    }
}
