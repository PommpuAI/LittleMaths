using System;
using System.Collections.Generic;

/// <summary>
/// Full saved state for one child profile. Serialized to
/// persistentDataPath/progress_&lt;profileId&gt;.json and mirrored to the
/// remote backend when available.
/// </summary>
[Serializable]
public class ProfileProgress {
    public int    schemaVersion = 1;
    public string profileId     = "local";
    public string displayName   = "Little Star";
    public string gradeId       = "PRE_K";

    // activityId -> record
    public Dictionary<string, ActivityRecord> activities = new();

    // Learning-path position (last activity completed on the guided path).
    public string pathUnitId;
    public string pathActivityId;

    // Engagement
    public int    currentStreakDays;
    public string lastPlayedUtc;        // ISO-8601
    public int    totalSessions;

    // Monotonic counter for event ordering / server reconciliation.
    public long   revision;
}

[Serializable]
public class ActivityRecord {
    public int    stars;               // best result, 0-3
    public int    attempts;            // total plays
    public int    wrongAnswers;        // cumulative, for difficulty signals
    public string firstCompletedUtc;
    public string lastPlayedUtc;
}

/// <summary>One completion event — the unit of sync sent to the backend.</summary>
[Serializable]
public class ProgressEvent {
    public string eventId;             // GUID, idempotency key
    public string profileId;
    public string activityId;
    public string unitId;
    public string templateType;
    public int    starsEarned;
    public int    wrongAnswers;
    public float  durationSeconds;
    public string completedUtc;        // ISO-8601
}
