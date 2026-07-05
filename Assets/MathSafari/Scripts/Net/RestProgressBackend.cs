using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.Networking;

/// <summary>
/// REST backend for the Little Math Stars progress API.
/// Endpoints (see docs/progress-api spec):
///   POST {base}/v1/profiles/{profileId}/events        — batch of ProgressEvents
///   GET  {base}/v1/profiles/{profileId}/progress      — ProfileProgress snapshot
///   PUT  {base}/v1/profiles/{profileId}/progress      — full snapshot upload
/// Failed events queue in memory and flush with the next successful push.
/// </summary>
public class RestProgressBackend : IProgressBackend {
    private readonly string _baseUrl;
    private readonly string _apiKey;
    private readonly Queue<ProgressEvent> _pending = new();

    public RestProgressBackend(string baseUrl, string apiKey) {
        _baseUrl = baseUrl.TrimEnd('/');
        _apiKey  = apiKey;
    }

    public IEnumerator PushEvent(ProgressEvent evt, Action<bool> done) {
        _pending.Enqueue(evt);
        var batch = new List<ProgressEvent>(_pending);
        string url  = $"{_baseUrl}/v1/profiles/{evt.profileId}/events";
        string body = JsonConvert.SerializeObject(new { events = batch });

        using var req = MakeJsonRequest(url, "POST", body);
        yield return req.SendWebRequest();

        bool ok = req.result == UnityWebRequest.Result.Success;
        if (ok) _pending.Clear();
        done?.Invoke(ok);
    }

    public IEnumerator FetchProfile(string profileId, Action<ProfileProgress> done) {
        string url = $"{_baseUrl}/v1/profiles/{profileId}/progress";
        using var req = MakeJsonRequest(url, "GET", null);
        yield return req.SendWebRequest();

        if (req.result != UnityWebRequest.Result.Success) { done?.Invoke(null); yield break; }
        try {
            done?.Invoke(JsonConvert.DeserializeObject<ProfileProgress>(req.downloadHandler.text));
        } catch (Exception e) {
            Debug.LogError($"[RestProgressBackend] Bad profile payload: {e.Message}");
            done?.Invoke(null);
        }
    }

    public IEnumerator PushSnapshot(ProfileProgress data, Action<bool> done) {
        string url = $"{_baseUrl}/v1/profiles/{data.profileId}/progress";
        using var req = MakeJsonRequest(url, "PUT", JsonConvert.SerializeObject(data));
        yield return req.SendWebRequest();
        done?.Invoke(req.result == UnityWebRequest.Result.Success);
    }

    private UnityWebRequest MakeJsonRequest(string url, string method, string body) {
        var req = new UnityWebRequest(url, method);
        if (body != null)
            req.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(body));
        req.downloadHandler = new DownloadHandlerBuffer();
        req.SetRequestHeader("Content-Type", "application/json");
        if (!string.IsNullOrEmpty(_apiKey))
            req.SetRequestHeader("Authorization", $"Bearer {_apiKey}");
        req.timeout = 10;
        return req;
    }
}
