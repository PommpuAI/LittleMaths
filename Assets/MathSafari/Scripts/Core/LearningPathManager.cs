using System.Collections.Generic;
using UnityEngine;
using MathSafari;

/// <summary>
/// The single guided journey through the whole curriculum: every unit in order,
/// every activity in activityOrder. "Continue" always resumes at the first
/// unfinished activity the child is allowed to play; star gates between units
/// send the child back to earn more stars in earlier units when needed.
/// </summary>
public class LearningPathManager : MonoBehaviour {
    private readonly List<ActivityRef> _path = new();
    public bool IsBuilt { get; private set; }
    public int PathLength => _path.Count;

    public void BuildPath(CurriculumManager curriculum) {
        _path.Clear();
        foreach (var unit in curriculum.Data.curriculum.units)
            foreach (var act in unit.activities)
                _path.Add(new ActivityRef(unit.unitId, act));
        IsBuilt = true;
        Debug.Log($"[LearningPath] Built path with {_path.Count} steps.");
    }

    /// <summary>
    /// The next activity on the guided path:
    /// 1. First activity with 0 stars inside an unlocked unit.
    /// 2. If the next unplayed activity sits in a LOCKED unit, the child needs more
    ///    stars — return the lowest-starred activity from unlocked units instead.
    /// 3. Everything done → lowest-starred activity anywhere (mastery replay).
    /// </summary>
    public ActivityRef GetNextActivity() {
        var progress   = GameManager.Instance.Progress;
        var curriculum = GameManager.Instance.Curriculum;

        ActivityRef lowestStarred = null;
        int lowestStars = int.MaxValue;

        foreach (var step in _path) {
            var unit = curriculum.GetUnit(step.unitId);
            bool unlocked = curriculum.IsUnitUnlocked(unit);
            int stars = progress.GetActivityStars(step.activity.activityId);

            if (unlocked) {
                if (stars == 0) return step;                       // normal forward progress
                if (stars < lowestStars && stars < step.activity.starsAvailable) {
                    lowestStars = stars;
                    lowestStarred = step;
                }
            } else {
                // Hit a locked unit before finding unplayed work → grind stars.
                return lowestStarred ?? _path[0];
            }
        }
        return lowestStarred ?? (_path.Count > 0 ? _path[0] : null);
    }

    /// <summary>Queue of upcoming path activities starting at the resume point.</summary>
    public List<ActivityRef> GetSessionQueue(int count = 10) {
        var queue = new List<ActivityRef>();
        var next  = GetNextActivity();
        if (next == null) return queue;

        var progress   = GameManager.Instance.Progress;
        var curriculum = GameManager.Instance.Curriculum;
        int start = _path.FindIndex(s => s.activity.activityId == next.activity.activityId);
        if (start < 0) return queue;

        for (int i = start; i < _path.Count && queue.Count < count; i++) {
            var unit = curriculum.GetUnit(_path[i].unitId);
            if (!curriculum.IsUnitUnlocked(unit)) break;
            if (progress.GetActivityStars(_path[i].activity.activityId) == 0 || i == start)
                queue.Add(_path[i]);
        }
        return queue;
    }

    public (int completed, int total) GetPathProgress() {
        var progress = GameManager.Instance.Progress;
        int done = 0;
        foreach (var step in _path)
            if (progress.GetActivityStars(step.activity.activityId) > 0) done++;
        return (done, _path.Count);
    }
}
