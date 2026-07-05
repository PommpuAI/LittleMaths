using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.Networking;

/// <summary>
/// REST backend for the MathSafari Progress API (v1).
///   POST {base}/v1/progress/{profileId}/activity  — one completion event
///   GET  {base}/v1/progress/{profileId}           — topic summaries + path position
///   PATCH {base}/v1/progress/{profileId}/path     — update learning-path resume point
///
/// Failed events queue in memory and flush on the next successful push.
/// Switch LocalProgressBackend → RestProgressBackend in GameManager when the server is live.
/// </summary>
public class RestProgressBackend : IProgressBackend {
    private readonly string _baseUrl;
    private readonly string _token;
    private readonly Queue<ProgressEvent> _pending = new();

    public RestProgressBackend(string baseUrl, string token) {
        _baseUrl = baseUrl.TrimEnd('/');
        _token   = token;
    }

    // Called after every activity completion. Retries all pending events if any failed earlier.
    public IEnumerator PushEvent(ProgressEvent evt, Action<bool> done) {
        _pending.Enqueue(evt);

        // Flush the queue one event at a time (server is idempotent on eventId).
        var toFlush = new List<ProgressEvent>(_pending);
        bool allOk = true;
        foreach (var e in toFlush) {
            string url  = $"{_baseUrl}/v1/progress/{e.profileId}/activity";
            string body = JsonConvert.SerializeObject(e);
            using var req = MakeRequest(url, "POST", body);
            yield return req.SendWebRequest();
            if (req.result == UnityWebRequest.Result.Success)
                _pending.Dequeue();
            else
                allOk = false;
        }
        done?.Invoke(allOk);
    }

    // Called on launch. Returns null when offline — ProgressManager falls back to local file.
    public IEnumerator FetchProfile(string profileId, Action<ProfileProgress> done) {
        string url = $"{_baseUrl}/v1/progress/{profileId}";
        using var req = MakeRequest(url, "GET", null);
        yield return req.SendWebRequest();

        if (req.result != UnityWebRequest.Result.Success) { done?.Invoke(null); yield break; }
        try {
            // API returns { path, topics } — hydrate a ProfileProgress so ProgressManager
            // can merge it with its local activities dict using max-stars logic.
            var api = JsonConvert.DeserializeObject<ApiProgressResponse>(req.downloadHandler.text);
            var profile = new ProfileProgress {
                profileId       = profileId,
                pathUnitId      = api.path?.unitId,
                pathActivityId  = api.path?.activityId,
                apiTopics       = api.topics ?? new()
            };
            done?.Invoke(profile);
        } catch (Exception e) {
            Debug.LogError($"[RestProgressBackend] Bad payload: {e.Message}");
            done?.Invoke(null);
        }
    }

    // Saves the learning-path resume point. Called by ProgressManager.SavePathPosition.
    public IEnumerator PushSnapshot(ProfileProgress data, Action<bool> done) {
        if (string.IsNullOrEmpty(data.pathUnitId)) { done?.Invoke(true); yield break; }
        string url  = $"{_baseUrl}/v1/progress/{data.profileId}/path";
        string body = JsonConvert.SerializeObject(new { unitId = data.pathUnitId, activityId = data.pathActivityId });
        using var req = MakeRequest(url, "PATCH", body);
        yield return req.SendWebRequest();
        done?.Invoke(req.result == UnityWebRequest.Result.Success);
    }

    private UnityWebRequest MakeRequest(string url, string method, string body) {
        var req = new UnityWebRequest(url, method);
        if (body != null)
            req.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(body));
        req.downloadHandler = new DownloadHandlerBuffer();
        req.SetRequestHeader("Content-Type", "application/json");
        req.SetRequestHeader("Authorization", $"Bearer {_token}");
        req.timeout = 10;
        return req;
    }
}

// Matches the GET /progress/{profileId} response shape.
[Serializable]
class ApiProgressResponse {
    public ApiPath path;
    public Dictionary<string, ApiTopicSummary> topics;
}
[Serializable]
class ApiPath {
    public string unitId;
    public string activityId;
}
[Serializable]
public class ApiTopicSummary {
    public int completed;
    public int stars;
}
