using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using UnityEngine;
using Random = UnityEngine.Random;

/// <summary>
/// Central voice output for MathSafari.
///
/// Priority order for each phrase:
///   1. In-memory cache (instant)
///   2. Resources/Audio/Voice/<key>  — full pre-baked clip from generate_voices.py
///      (preferred: natural intonation, no stitching seams)
///   3. Fragment stitching — math equations, counting, answer recaps
///      (clips in Resources/Audio/Voice/Fragments/ concatenated at runtime)
///   4. Silent drop with a warning (phrase not pre-baked and no matching fragments)
///
/// Audio is generated offline via:  ./venv_voices/bin/python Tools/generate_voices.py
/// </summary>
public class VoiceGuide : MonoBehaviour {
    public static VoiceGuide Instance { get; private set; }

    // Fired when voice playback starts / fully stops (queue drained).
    // AudioManager subscribes to these for BGM ducking.
    public static event Action OnSpeechStart;
    public static event Action OnSpeechEnd;

    private AudioSource _audioSource;

    // ── Phrase banks ─────────────────────────────────────────────────────────
    private static readonly string[] CorrectPhrases = {
        "Nice job!", "You did it!", "Great thinking!", "You're a math star!",
        "High five!", "Fantastic work!", "You nailed it!", "Spot on!",
        "Math champion!", "Roar-some job!", "You found it!", "Brilliant counting!",
        "Incredible work!", "Safari success!", "You're shining like a star!"
    };
    private static readonly string[] WrongPhrases = {
        "Almost!", "Good try!", "Keep exploring!", "You're getting closer!",
        "One more try!", "Nearly there!", "You can do this!", "Let's try together!",
        "Take another look!", "You're learning!", "Almost solved!", "We're close!"
    };
    private static readonly string[] InactivePhrases = {
        "Ready for the next challenge?", "Let's discover the answer!", "Can you spot it?",
        "Tap your answer!", "Time to explore!", "Let's solve this together!",
        "What should we choose?", "Can you figure it out?", "Your turn!",
        "I'm waiting for your answer!", "Look carefully!", "Find the answer!"
    };
    private static readonly string[] StreakPhrases = {
        "Awesome streak!", "You're on fire!", "Math superstar!",
        "Keep the streak going!", "You're unstoppable!", "What a smart explorer!",
        "Fantastic momentum!", "Brilliant work today!"
    };
    private static readonly string[] FastAnswerPhrases = {
        "Quick thinking!", "Speedy solving!", "That was fast!",
        "Lightning quick!", "Super speedy!", "Fast and smart!"
    };
    private static readonly string[] EncouragementPhrases = {
        "Mistakes help us learn!", "Keep trying!", "Every try makes you stronger!",
        "You've got this!", "Practice makes progress!", "You're a great learner!",
        "Believe in yourself!", "You're doing wonderfully!"
    };
    private const string HintPhrase     = "Here's a clue!";
    private const string TutorialPhrase = "Follow along with me!";

    // ── In-memory clip cache ──────────────────────────────────────────────────
    private readonly Dictionary<string, AudioClip> _cache = new();

    private readonly Queue<string> _queue = new();
    private bool   _draining;
    private bool   _speechRequested;
    private Action _onQueueEmpty; // fired once when the queue drains
    private int    _currentSpeechId = 0;

    // ── Lifecycle ─────────────────────────────────────────────────────────────

    void Awake() {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;

        _audioSource             = gameObject.AddComponent<AudioSource>();
        _audioSource.playOnAwake = false;
        _audioSource.loop        = false;
        _audioSource.volume      = 1f;
        _audioSource.spatialBlend = 0f;

        // Pre-load common phrases from Resources into the in-memory cache.
        int loaded = 0;
        foreach (string phrase in AllCommonPhrases()) {
            var clip = LoadFromResources(phrase);
            if (clip != null) { _cache[phrase] = clip; loaded++; }
        }
        Debug.Log($"[VoiceGuide] Awake — {loaded}/{TotalCommonPhrases()} common phrases loaded from Resources.");
    }

    // ── Public API ────────────────────────────────────────────────────────────

    /// <param name="onComplete">Called once the utterance finishes playing.
    /// Called immediately if text is null/empty.</param>
    public void SpeakQuestion(string text, Action onComplete = null) {
        if (string.IsNullOrWhiteSpace(text)) {
            onComplete?.Invoke();
            return;
        }
        Debug.Log($"[VoiceGuide] SpeakQuestion: \"{text}\"");
        _speechRequested = true;
        StopAll();
        _onQueueEmpty = onComplete; // set AFTER StopAll so it isn't cleared
        Enqueue(text);
    }

    public void SpeakCorrect()       => Enqueue(CorrectPhrases[Random.Range(0, CorrectPhrases.Length)]);
    public void SpeakWrong()         => Enqueue(WrongPhrases[Random.Range(0, WrongPhrases.Length)]);
    public void SpeakStreak()        => Enqueue(StreakPhrases[Random.Range(0, StreakPhrases.Length)]);
    public void SpeakFastAnswer()    => Enqueue(FastAnswerPhrases[Random.Range(0, FastAnswerPhrases.Length)]);
    public void SpeakEncouragement() => Enqueue(EncouragementPhrases[Random.Range(0, EncouragementPhrases.Length)]);
    public void SpeakHint()          { StopAll(); Enqueue(HintPhrase); }
    public void SpeakTutorial()      { StopAll(); Enqueue(TutorialPhrase); }

    public void SpeakInactivity(string questionText = null) {
        string nudge = InactivePhrases[Random.Range(0, InactivePhrases.Length)];
        StopAll();
        Enqueue(string.IsNullOrEmpty(questionText) ? nudge : nudge + " " + questionText);
    }

    public void Speak(string text) {
        if (!string.IsNullOrWhiteSpace(text)) Enqueue(text);
    }

    /// <summary>Speaks a bare number ("1", "2", …) using the num_N fragment clips.
    /// Interrupts any current speech so rapid taps always voice the latest count.</summary>
    public void SpeakNumber(int n) {
        StopAll();
        Enqueue(n.ToString());
    }

    public void Stop() => StopAll();

    public void PrewarmQuestion(string text) {
        if (string.IsNullOrWhiteSpace(text) || _cache.ContainsKey(text)) return;
        // Full clips are preferred at playback, so warm that first.
        var clip = LoadFromResources(text);
        if (clip != null) { _cache[text] = clip; return; }
        // Otherwise pre-load the stitch fragments into cache.
        if (TryGetFragments(text, out string[] keys))
            foreach (var key in keys) GetFragmentClip(key);
    }

    // ── Resources loader ──────────────────────────────────────────────────────

    private static string GetResourcesKey(string text) {
        string slug = Regex.Replace(text.ToLower(), @"[^a-z0-9]+", "_").Trim('_');
        if (slug.Length > 48) slug = slug.Substring(0, 48);
        return $"{slug}_{text.Length}";
    }

    private static AudioClip LoadFromResources(string text) {
        var clip = Resources.Load<AudioClip>("Audio/Voice/" + GetResourcesKey(text));
        if (clip != null) Debug.Log($"[VoiceGuide] Resources HIT: \"{text}\"");
        return clip;
    }

    // ── Fragment stitching ────────────────────────────────────────────────────

    private const string FragPath = "Audio/Voice/Fragments/";

    private AudioClip GetFragmentClip(string key) {
        string cacheKey = "frag:" + key;
        if (_cache.TryGetValue(cacheKey, out AudioClip cached)) return cached;
        var clip = Resources.Load<AudioClip>(FragPath + key);
        if (clip != null) _cache[cacheKey] = clip;
        return clip;
    }

    private static bool TryGetFragments(string text, out string[] keys) {
        // Bare number "7" — counting voice-over while tapping objects
        var m = Regex.Match(text, @"^(\d+)$");
        if (m.Success) {
            keys = new[] { "num_" + m.Groups[1].Value };
            return true;
        }
        // Number list "1, 2, 3, 4, 5!" — answer recap for sequence activities
        m = Regex.Match(text, @"^(\d+(?:, \d+)+)!$");
        if (m.Success) {
            keys = m.Groups[1].Value.Split(new[] { ", " }, StringSplitOptions.None)
                    .Select(n => "num_" + n).ToArray();
            return true;
        }
        // "5 is more than 2!"  /  "2 is less than 5!" — compare-groups recap
        m = Regex.Match(text, @"^(\d+) is (more|less) than (\d+)!$");
        if (m.Success) {
            string cmp = m.Groups[2].Value == "more" ? "sfx_is_more_than" : "sfx_is_less_than";
            keys = new[] { "num_" + m.Groups[1].Value, cmp, "num_" + m.Groups[3].Value };
            return true;
        }
        // "2 plus 3 equals 5!"  /  "5 minus 2 equals 3!" — equation answer recap
        m = Regex.Match(text, @"^(\d+) (plus|minus) (\d+) equals (\d+)!$");
        if (m.Success) {
            string op = m.Groups[2].Value == "plus" ? "sfx_plus" : "sfx_minus";
            keys = new[] { "num_" + m.Groups[1].Value, op, "num_" + m.Groups[3].Value,
                           "sfx_equals_stmt", "num_" + m.Groups[4].Value };
            return true;
        }
        // "5 + 3 = ?"  or  "5 - 3 = ?"
        m = Regex.Match(text, @"^(\d+) ([+\-]) (\d+) = \?$");
        if (m.Success) {
            string op = m.Groups[2].Value == "+" ? "sfx_plus" : "sfx_minus";
            keys = new[] { "num_" + m.Groups[1].Value, op, "num_" + m.Groups[3].Value, "sfx_equals" };
            return true;
        }
        // "Tap all the monkeys!"
        m = Regex.Match(text, @"^Tap all the (.+)!$");
        if (m.Success) {
            keys = new[] { "pfx_tap_all_the", "noun_" + NounKey(m.Groups[1].Value) };
            return true;
        }
        // "Drag 5 monkeys into the box!"
        m = Regex.Match(text, @"^Drag (\d+) (.+) into the box!$");
        if (m.Success) {
            keys = new[] { "pfx_drag", "num_" + m.Groups[1].Value, "noun_" + NounKey(m.Groups[2].Value), "sfx_into_box" };
            return true;
        }
        // "5 monkeys!" — count answer recap (kept last: most generic pattern).
        // Falls back to a full pre-baked clip when the noun fragment is missing.
        m = Regex.Match(text, @"^(\d+) (.+)!$");
        if (m.Success) {
            keys = new[] { "num_" + m.Groups[1].Value, "noun_" + NounKey(m.Groups[2].Value) };
            return true;
        }
        keys = null;
        return false;
    }

    private static string NounKey(string noun) =>
        Regex.Replace(noun.ToLower(), @"[^a-z0-9]+", "_").Trim('_');

    // Amplitude below which a sample frame counts as silence when trimming.
    private const float SilenceThreshold = 0.01f;

    // Concatenates clips into one continuous phrase. Each edge-tts fragment ships
    // with a chunk of leading/trailing silence, which — stacked across fragments —
    // makes stitched phrases sound gappy. We trim that dead air (keeping a few ms
    // of padding so onsets/tails aren't clipped) and join with a short 20 ms gap.
    // All fragments share the same edge-tts voice/settings so frequency and
    // channel count are guaranteed to match.
    private static AudioClip StitchClips(AudioClip[] clips) {
        if (clips.Length == 1) return clips[0];
        int freq = clips[0].frequency;
        int ch   = clips[0].channels;
        int gap  = (int)(freq * 0.02f); // 20 ms word separation
        int pad  = (int)(freq * 0.005f); // 5 ms kept around speech so it isn't clipped

        // Read + trim each clip up front so we know the exact stitched length.
        var trimmed     = new float[clips.Length][];
        var frameCounts = new int[clips.Length];
        int totalFrames = gap * (clips.Length - 1);
        for (int i = 0; i < clips.Length; i++) {
            var raw = new float[clips[i].samples * ch];
            clips[i].GetData(raw, 0);
            TrimSilence(raw, ch, pad, out int startFrame, out int frameCount);

            var slice = new float[frameCount * ch];
            System.Array.Copy(raw, startFrame * ch, slice, 0, frameCount * ch);
            trimmed[i]     = slice;
            frameCounts[i] = frameCount;
            totalFrames   += frameCount;
        }

        var result      = AudioClip.Create("stitched", totalFrames, ch, freq, false);
        var silenceData = new float[gap * ch];
        int offset      = 0;
        for (int i = 0; i < clips.Length; i++) {
            result.SetData(trimmed[i], offset);
            offset += frameCounts[i];
            if (i < clips.Length - 1) {
                result.SetData(silenceData, offset);
                offset += gap;
            }
        }
        return result;
    }

    // Finds the speech region of a clip (first/last frame above SilenceThreshold),
    // expanded by `pad` frames on each side. Falls back to the whole clip if it
    // reads as entirely silent.
    private static void TrimSilence(float[] data, int ch, int pad, out int startFrame, out int frameCount) {
        int totalFrames = data.Length / ch;
        int first = -1, last = -1;
        for (int f = 0; f < totalFrames; f++) {
            bool loud = false;
            for (int c = 0; c < ch; c++) {
                if (Mathf.Abs(data[f * ch + c]) > SilenceThreshold) { loud = true; break; }
            }
            if (loud) { if (first < 0) first = f; last = f; }
        }

        if (first < 0) { startFrame = 0; frameCount = totalFrames; return; } // all silent

        startFrame = Mathf.Max(0, first - pad);
        int endFrame = Mathf.Min(totalFrames, last + 1 + pad);
        frameCount = endFrame - startFrame;
    }

    // ── Playback ──────────────────────────────────────────────────────────────

    private void StopAll() {
        _currentSpeechId++;
        _queue.Clear();
        _draining     = false;
        _onQueueEmpty = null;
        if (_audioSource != null && _audioSource.isPlaying) _audioSource.Stop();
    }

    private void Enqueue(string text) {
        _queue.Enqueue(text);
        if (!_draining) DrainQueue();
    }

    private async void DrainQueue() {
        _draining = true;
        int myId = _currentSpeechId;
        while (_queue.Count > 0) {
            if (this == null || myId != _currentSpeechId) return;
            await PlayOne(_queue.Dequeue());
        }
        if (this == null || myId != _currentSpeechId) return;
        _draining        = false;
        _speechRequested = false;
        OnSpeechEnd?.Invoke();
        var cb = _onQueueEmpty;
        _onQueueEmpty = null;
        cb?.Invoke();
    }

    private async Task PlayOne(string text) {
        // 1. Memory cache
        if (_cache.TryGetValue(text, out AudioClip cached)) {
            PlayClip(cached);
            await Task.Delay(Mathf.Max(200, (int)(cached.length * 1000f)));
            return;
        }

        // 2. Full pre-baked Resources clip — preferred over stitching for natural intonation
        var resClip = LoadFromResources(text);
        if (resClip != null) {
            _cache[text] = resClip;
            PlayClip(resClip);
            await Task.Delay(Mathf.Max(200, (int)(resClip.length * 1000f)));
            return;
        }

        // 3. Fragment stitching fallback (math equations, counting, answer recaps)
        if (TryGetFragments(text, out string[] keys)) {
            var frags = new AudioClip[keys.Length];
            bool allFound = true;
            for (int i = 0; i < keys.Length; i++) {
                frags[i] = GetFragmentClip(keys[i]);
                if (frags[i] == null) { allFound = false; break; }
            }
            if (allFound) {
                Debug.Log($"[VoiceGuide] Stitching \"{text}\" from {keys.Length} fragments");
                var stitched = StitchClips(frags);
                _cache[text] = stitched;
                PlayClip(stitched);
                await Task.Delay(Mathf.Max(200, (int)(stitched.length * 1000f)));
                return;
            }
            Debug.LogWarning($"[VoiceGuide] Fragment miss for \"{text}\"");
        }

        Debug.LogWarning($"[VoiceGuide] No audio for \"{text}\" — run Tools/generate_voices.py to pre-bake.");
    }

    private void PlayClip(AudioClip clip) {
        _audioSource.clip = clip;
        _audioSource.Play();
        OnSpeechStart?.Invoke();
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private static IEnumerable<string> AllCommonPhrases() {
        foreach (var s in CorrectPhrases)       yield return s;
        foreach (var s in WrongPhrases)         yield return s;
        foreach (var s in InactivePhrases)      yield return s;
        foreach (var s in StreakPhrases)        yield return s;
        foreach (var s in FastAnswerPhrases)    yield return s;
        foreach (var s in EncouragementPhrases) yield return s;
        yield return HintPhrase;
        yield return TutorialPhrase;
    }

    private static int TotalCommonPhrases() =>
        CorrectPhrases.Length + WrongPhrases.Length + InactivePhrases.Length +
        StreakPhrases.Length + FastAnswerPhrases.Length + EncouragementPhrases.Length + 2;
}
