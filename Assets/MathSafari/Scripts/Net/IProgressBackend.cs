using System;
using System.Collections;

/// <summary>
/// Persistence boundary for child progress. LocalProgressBackend is the default;
/// RestProgressBackend syncs with the Little Math Stars API when a server is configured.
/// All methods are coroutines so callers never block the main thread.
/// </summary>
public interface IProgressBackend {
    /// <summary>Send one completion event. Implementations must be idempotent on eventId.</summary>
    IEnumerator PushEvent(ProgressEvent evt, Action<bool> done);

    /// <summary>Fetch the authoritative profile snapshot (null when unavailable/offline).</summary>
    IEnumerator FetchProfile(string profileId, Action<ProfileProgress> done);

    /// <summary>Push the full local snapshot (used for initial sync / conflict recovery).</summary>
    IEnumerator PushSnapshot(ProfileProgress data, Action<bool> done);
}
