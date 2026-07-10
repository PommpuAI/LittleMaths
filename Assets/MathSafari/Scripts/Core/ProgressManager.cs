using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;
using UnityEngine;
using MathSafari;

/// <summary>
/// Owns the child's saved progress. Persists a ProfileProgress JSON file locally
/// on every completion and forwards ProgressEvents to the configured backend
/// (local file by default; swap in RestProgressBackend when a server exists).
/// </summary>
public class ProgressManager : MonoBehaviour {
    public ProfileProgress Data { get; private set; } = new ProfileProgress();
    public event Action OnProgressChanged;

    private IProgressBackend _backend;
    private string SavePath =>
        Path.Combine(Application.persistentDataPath, $"progress_{Data.profileId}.json");

    public void SetBackend(IProgressBackend backend) => _backend = backend;

    public void LoadProgress() {
        _backend ??= new LocalProgressBackend();

        string path = Path.Combine(Application.persistentDataPath, "progress_local.json");
        if (File.Exists(path)) {
            try {
                Data = JsonConvert.DeserializeObject<ProfileProgress>(File.ReadAllText(path))
                       ?? new ProfileProgress();
            } catch (Exception e) {
                Debug.LogError($"[ProgressManager] Corrupt save, starting fresh: {e.Message}");
                Data = new ProfileProgress();
            }
        } else {
            Data = new ProfileProgress();
            MigrateFromPlayerPrefs();
        }
        UpdateStreak();
        Debug.Log($"[ProgressManager] Loaded progress: {Data.activities.Count} activities, rev {Data.revision}.");
    }

    // Pre-v1 saves lived in PlayerPrefs["progress"] as {activityId: stars}.
    private void MigrateFromPlayerPrefs() {
        string legacy = PlayerPrefs.GetString("progress", null);
        if (string.IsNullOrEmpty(legacy) || legacy == "{}") return;
        try {
            var old = JsonConvert.DeserializeObject<Dictionary<string, int>>(legacy);
            foreach (var kv in old)
                Data.activities[kv.Key] = new ActivityRecord { stars = kv.Value, attempts = 1 };
            Persist();
            Debug.Log($"[ProgressManager] Migrated {old.Count} activities from PlayerPrefs.");
        } catch { /* unreadable legacy data — ignore */ }
    }

    /// <summary>Full completion record — preferred entry point.</summary>
    public void RecordCompletion(ActivityData activity, string unitId, int stars,
                                 int wrongAnswers = 0, float durationSeconds = 0f,
                                 string topicId = null) {
        string now = DateTime.UtcNow.ToString("o");

        if (!Data.activities.TryGetValue(activity.activityId, out var rec)) {
            rec = new ActivityRecord();
            Data.activities[activity.activityId] = rec;
        }
        rec.attempts++;
        rec.wrongAnswers += wrongAnswers;
        rec.lastPlayedUtc = now;
        if (stars > 0 && string.IsNullOrEmpty(rec.firstCompletedUtc)) rec.firstCompletedUtc = now;
        if (stars > rec.stars) rec.stars = stars;

        Data.lastPlayedUtc = now;
        Data.revision++;
        UpdateStreak();
        Persist();

        var evt = new ProgressEvent {
            eventId         = Guid.NewGuid().ToString(),
            profileId       = Data.profileId,
            activityId      = activity.activityId,
            unitId          = unitId,
            topicId         = topicId,
            templateType    = activity.templateType,
            starsEarned     = stars,
            wrongAnswers    = wrongAnswers,
            durationSeconds = durationSeconds,
            completedUtc    = now
        };
        StartCoroutine(_backend.PushEvent(evt, ok => {
            if (!ok) Debug.LogWarning($"[ProgressManager] Backend push failed for {evt.activityId} (queued for retry).");
        }));

        OnProgressChanged?.Invoke();
    }

    /// <summary>Legacy-compatible entry point used by older call sites.</summary>
    public void SaveActivityStars(string activityId, int stars) {
        if (!Data.activities.TryGetValue(activityId, out var rec)) {
            rec = new ActivityRecord();
            Data.activities[activityId] = rec;
        }
        rec.attempts++;
        rec.lastPlayedUtc = DateTime.UtcNow.ToString("o");
        if (stars > rec.stars) rec.stars = stars;
        Data.revision++;
        Persist();
        OnProgressChanged?.Invoke();
    }

    public int GetActivityStars(string activityId) =>
        Data.activities.TryGetValue(activityId, out var rec) ? rec.stars : 0;

    public int GetUnitStars(string unitId) {
        if (GameManager.Instance == null || !GameManager.Instance.Curriculum.IsLoaded) return 0;
        var unit = GameManager.Instance.Curriculum.GetUnit(unitId);
        if (unit == null) return 0;
        int total = 0;
        foreach (var a in unit.activities)
            total += GetActivityStars(a.activityId);
        return total;
    }

    public int GetTotalStars() {
        int total = 0;
        foreach (var rec in Data.activities.Values) total += rec.stars;
        return total;
    }

    public void SavePathPosition(string unitId, string activityId) {
        Data.pathUnitId     = unitId;
        Data.pathActivityId = activityId;
        Persist();
    }

    private void UpdateStreak() {
        if (string.IsNullOrEmpty(Data.lastPlayedUtc)) { Data.currentStreakDays = 1; return; }
        if (!DateTime.TryParse(Data.lastPlayedUtc, null,
                System.Globalization.DateTimeStyles.RoundtripKind, out var last)) return;
        int gapDays = (DateTime.UtcNow.Date - last.Date).Days;
        if      (gapDays == 1) Data.currentStreakDays++;
        else if (gapDays > 1)  Data.currentStreakDays = 1;
        else if (Data.currentStreakDays == 0) Data.currentStreakDays = 1;
    }

    private void Persist() {
        try {
            File.WriteAllText(SavePath, JsonConvert.SerializeObject(Data, Formatting.Indented));
        } catch (Exception e) {
            Debug.LogError($"[ProgressManager] Save failed: {e.Message}");
        }
    }

    public void ResetProgress() {
        Data = new ProfileProgress();
        if (File.Exists(SavePath)) File.Delete(SavePath);
        PlayerPrefs.DeleteKey("progress");
        PlayerPrefs.Save();
        OnProgressChanged?.Invoke();
    }
}
