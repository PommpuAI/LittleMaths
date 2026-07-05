using System.Collections.Generic;

/// <summary>
/// The activity queue for the current play session. Set up by whichever screen
/// starts play (learning path "Continue", a topic, or a unit's activity list),
/// then consumed by ActivityLoader as the child advances.
/// </summary>
public static class PlaySession {
    public enum Mode { None, Path, Topic, Unit }

    public static Mode CurrentMode { get; private set; } = Mode.None;
    public static string SourceId  { get; private set; }   // topicId or unitId
    public static string ReturnScene { get; private set; } = "UnitMap";

    private static List<ActivityRef> _queue = new();
    private static int _index;

    public static void StartPath(List<ActivityRef> queue) =>
        Start(Mode.Path, null, queue, "MainMenu");

    public static void StartTopic(string topicId, List<ActivityRef> queue) =>
        Start(Mode.Topic, topicId, queue, "Topics");

    public static void StartUnit(string unitId, List<ActivityRef> queue) =>
        Start(Mode.Unit, unitId, queue, "UnitMap");

    private static void Start(Mode mode, string sourceId, List<ActivityRef> queue, string returnScene) {
        CurrentMode = mode;
        SourceId    = sourceId;
        ReturnScene = returnScene;
        _queue      = queue ?? new List<ActivityRef>();
        _index      = 0;
    }

    public static ActivityRef Current =>
        _index < _queue.Count ? _queue[_index] : null;

    public static bool HasNext => _index + 1 < _queue.Count;

    public static ActivityRef Advance() {
        _index++;
        return Current;
    }

    public static void Clear() {
        CurrentMode = Mode.None;
        SourceId    = null;
        _queue.Clear();
        _index      = 0;
    }
}
