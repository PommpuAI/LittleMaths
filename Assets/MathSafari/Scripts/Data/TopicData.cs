using System;
using System.Collections.Generic;

[Serializable]
public class TopicCatalogRoot {
    public string version;
    public List<GradeData> grades;
    public List<TopicData> topics;
}

[Serializable]
public class GradeData {
    public string gradeId;
    public string label;
    public string ageRange;
}

[Serializable]
public class TopicData {
    public string topicId;
    public string title;
    public string gradeId;
    public string icon;
    public string description;
    public string accent;          // hex color for title/progress text, matches card art
    public List<TopicSource> sources;
}

[Serializable]
public class TopicSource {
    public string unitId;
    // Empty or null means "all templates in the unit".
    public List<string> templateTypes;
}

/// <summary>A single playable activity resolved from a topic filter.</summary>
public class ActivityRef {
    public string unitId;
    public ActivityData activity;

    public ActivityRef(string unitId, ActivityData activity) {
        this.unitId = unitId;
        this.activity = activity;
    }
}
