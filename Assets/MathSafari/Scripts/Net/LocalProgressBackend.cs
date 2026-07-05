using System;
using System.Collections;
using System.IO;
using Newtonsoft.Json;
using UnityEngine;

/// <summary>
/// Offline backend: appends completion events to an NDJSON journal so they can
/// be replayed to a real server later, once RestProgressBackend is configured.
/// </summary>
public class LocalProgressBackend : IProgressBackend {
    private string JournalPath =>
        Path.Combine(Application.persistentDataPath, "progress_events.ndjson");

    public IEnumerator PushEvent(ProgressEvent evt, Action<bool> done) {
        try {
            File.AppendAllText(JournalPath, JsonConvert.SerializeObject(evt) + "\n");
            done?.Invoke(true);
        } catch (Exception e) {
            Debug.LogError($"[LocalProgressBackend] Journal write failed: {e.Message}");
            done?.Invoke(false);
        }
        yield break;
    }

    public IEnumerator FetchProfile(string profileId, Action<ProfileProgress> done) {
        done?.Invoke(null);   // local mode: ProgressManager's own file is authoritative
        yield break;
    }

    public IEnumerator PushSnapshot(ProfileProgress data, Action<bool> done) {
        done?.Invoke(true);   // no-op: snapshot already saved by ProgressManager
        yield break;
    }
}
