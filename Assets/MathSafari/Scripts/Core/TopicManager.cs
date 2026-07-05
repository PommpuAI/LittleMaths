using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using UnityEngine;

/// <summary>
/// Loads topics.json and resolves each topic's filter rules into concrete
/// activity lists from the loaded curriculum. Also computes per-topic progress.
/// </summary>
public class TopicManager : MonoBehaviour {
    public TopicCatalogRoot Catalog { get; private set; }
    public bool IsLoaded { get; private set; }

    private CurriculumManager _curriculum;
    private readonly Dictionary<string, List<ActivityRef>> _resolved = new();

    public IEnumerator LoadCatalog(CurriculumManager curriculum) {
        _curriculum = curriculum;
        var ta = Resources.Load<TextAsset>("Data/topics");
        if (ta == null) {
            Debug.LogError("[TopicManager] Resources/Data/topics TextAsset not found.");
            yield break;
        }
        Catalog = JsonConvert.DeserializeObject<TopicCatalogRoot>(ta.text);
        ResolveAll();
        IsLoaded = true;
        Debug.Log($"[TopicManager] Loaded {Catalog.topics.Count} topics across {Catalog.grades.Count} grades.");
        yield return null;
    }

    private void ResolveAll() {
        _resolved.Clear();
        foreach (var topic in Catalog.topics)
            _resolved[topic.topicId] = ResolveTopic(topic);
    }

    private List<ActivityRef> ResolveTopic(TopicData topic) {
        var list = new List<ActivityRef>();
        foreach (var src in topic.sources) {
            var unit = _curriculum.GetUnit(src.unitId);
            if (unit == null) {
                Debug.LogWarning($"[TopicManager] Topic {topic.topicId} references unknown unit {src.unitId}");
                continue;
            }
            bool all = src.templateTypes == null || src.templateTypes.Count == 0;
            foreach (var act in unit.activities) {
                if (all || src.templateTypes.Contains(act.templateType))
                    list.Add(new ActivityRef(unit.unitId, act));
            }
        }
        return list;
    }

    public List<TopicData> GetTopicsForGrade(string gradeId) =>
        Catalog.topics.Where(t => t.gradeId == gradeId).ToList();

    public List<ActivityRef> GetActivities(string topicId) =>
        _resolved.TryGetValue(topicId, out var list) ? list : new List<ActivityRef>();

    /// <summary>Completed count / total count for a topic given saved progress.</summary>
    public (int completed, int total, int stars) GetTopicProgress(string topicId, ProgressManager progress) {
        var acts = GetActivities(topicId);
        int done = 0, stars = 0;
        foreach (var a in acts) {
            int s = progress.GetActivityStars(a.activity.activityId);
            if (s > 0) done++;
            stars += s;
        }
        return (done, acts.Count, stars);
    }

    /// <summary>Next unplayed activity in a topic; falls back to the first if all done.</summary>
    public ActivityRef GetNextActivityInTopic(string topicId, ProgressManager progress) {
        var acts = GetActivities(topicId);
        if (acts.Count == 0) return null;
        foreach (var a in acts)
            if (progress.GetActivityStars(a.activity.activityId) == 0)
                return a;
        return acts[0];
    }
}
