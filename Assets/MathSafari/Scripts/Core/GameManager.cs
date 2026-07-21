using System.Collections;
using UnityEngine;

namespace MathSafari {
    public class GameManager : MonoBehaviour {
        public static GameManager Instance { get; private set; }

        public CurriculumManager   Curriculum  { get; private set; }
        public ActivityLoader      Loader      { get; private set; }
        public ProgressManager     Progress    { get; private set; }
        public AudioManager        Audio       { get; private set; }
        public ScreenManager       Screens     { get; private set; }
        public TopicManager        Topics      { get; private set; }
        public LearningPathManager Path        { get; private set; }
        public VoiceGuide          Voice       { get; private set; }
        public InactivityMonitor   Inactivity  { get; private set; }
        public TutorialManager     Tutorial    { get; private set; }

        void Awake() {
            if (Instance != null) { Destroy(gameObject); return; }
            Instance = this;
            RatingPrompt.CountLaunch();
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
            Voice      = GetOrAdd<VoiceGuide>();
            Inactivity = GetOrAdd<InactivityMonitor>();
            Tutorial   = GetOrAdd<TutorialManager>();
            GetOrAdd<NotificationReminder>();

            // HandGestureUI needs its own Canvas — create it separately
            if (FindFirstObjectByType<HandGestureUI>() == null) {
                var hg = new GameObject("HandGestureUI", typeof(Canvas), typeof(HandGestureUI));
                DontDestroyOnLoad(hg);
            }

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
}
