using System.Collections;
using UnityEngine;

public class GameManager : MonoBehaviour {
    public static GameManager Instance { get; private set; }

    public CurriculumManager   Curriculum { get; private set; }
    public ActivityLoader      Loader     { get; private set; }
    public ProgressManager     Progress   { get; private set; }
    public AudioManager        Audio      { get; private set; }
    public ScreenManager       Screens    { get; private set; }
    public TopicManager        Topics     { get; private set; }
    public LearningPathManager Path       { get; private set; }

    void Awake() {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;
        InitManagers();
    }

    void InitManagers() {
        Curriculum = GetOrAdd<CurriculumManager>();
        Loader     = GetOrAdd<ActivityLoader>();
        Progress   = GetOrAdd<ProgressManager>();
        Audio      = GetOrAdd<AudioManager>();
        Screens    = GetOrAdd<ScreenManager>();
        Topics     = GetOrAdd<TopicManager>();
        Path       = GetOrAdd<LearningPathManager>();

        Progress.LoadProgress();
        Curriculum.LoadCurriculum();
        StartCoroutine(InitAfterCurriculum());
    }

    IEnumerator InitAfterCurriculum() {
        yield return new WaitUntil(() => Curriculum.IsLoaded || Curriculum.LoadFailed);
        if (Curriculum.LoadFailed) yield break;
        yield return Topics.LoadCatalog(Curriculum);
        Path.BuildPath(Curriculum);
    }

    T GetOrAdd<T>() where T : Component {
        var c = GetComponentInChildren<T>(true);
        if (c == null) c = gameObject.AddComponent<T>();
        return c;
    }
}
