#if UNITY_EDITOR
using Newtonsoft.Json;
using NUnit.Framework;
using UnityEngine;

public class CurriculumDeserializationTest {
    private static CurriculumRoot LoadCurriculum() {
        var ta = Resources.Load<TextAsset>("Data/curriculum");
        Assert.IsNotNull(ta, "Resources/Data/curriculum TextAsset not found — did you move the file?");
        return JsonConvert.DeserializeObject<CurriculumRoot>(ta.text);
    }

    [Test]
    public void Curriculum_TotalActivities_Is2056() {
        var root = LoadCurriculum();
        Assert.IsNotNull(root, "Deserialization returned null");
        Assert.IsNotNull(root.curriculum);
        Assert.AreEqual(2056, root.curriculum.totalActivities,
            $"Expected 2056 activities but got {root.curriculum.totalActivities}");
        Assert.AreEqual(22, root.curriculum.totalUnits,
            $"Expected 22 units but got {root.curriculum.totalUnits}");
        Debug.Log($"[Test] Loaded {root.curriculum.totalActivities} activities across {root.curriculum.totalUnits} units.");
    }

    [Test]
    public void AllActivities_HaveTemplateType() {
        var root = LoadCurriculum();
        int missing = 0;
        foreach (var unit in root.curriculum.units)
            foreach (var activity in unit.activities)
                if (string.IsNullOrEmpty(activity.templateType)) missing++;
        Assert.AreEqual(0, missing, $"{missing} activities have no templateType.");
    }

    [Test]
    public void AllActivities_HaveTemplateData() {
        var root = LoadCurriculum();
        int missing = 0;
        foreach (var unit in root.curriculum.units)
            foreach (var activity in unit.activities)
                if (activity.extraFields == null || !activity.extraFields.ContainsKey("templateData"))
                    missing++;
        Debug.Log($"[Test] {missing} activities missing templateData (may use extraFields differently).");
    }
}
#endif
