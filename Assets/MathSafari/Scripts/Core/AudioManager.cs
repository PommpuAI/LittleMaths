using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace MathSafari {
    public class AudioManager : MonoBehaviour {
        // AudioSources are created at runtime — AudioManager is added via GetOrAdd<T>()
        // so [SerializeField] cannot be Inspector-assigned. All clips load from Resources.
        private AudioSource _musicSource;
        private AudioSource _sfxSource;
        private AudioSource _voiceSource;

        private const float BgmVolume = 0.1f;

        // Paths inside Resources/Audio/
        private const string BgmPath    = "Audio/jungle-adventure";
        private const string SfxCorrect = "Audio/SFX/correct";
        private const string SfxWrong   = "Audio/SFX/wrong";
        private const string SfxWin     = "Audio/SFX/Win";
        private const string SfxStar    = "Audio/SFX/Star";
        private const string SfxCollect = "Audio/SFX/collect";
        private const string SfxButton  = "Audio/SFX/ButtonPress";

        private readonly Dictionary<string, AudioClip> _cache = new();
        private Coroutine _fadeCoroutine;
        private float _currentBgmVolume = BgmVolume;

        // ── Lifecycle ─────────────────────────────────────────────────────────────

        void Awake() {
            _musicSource  = CreateSource(false);
            _sfxSource    = CreateSource(false);
            _voiceSource  = CreateSource(false);

            VoiceGuide.OnSpeechStart += DuckBGM;
            VoiceGuide.OnSpeechEnd   += RestoreBGM;
        }

        void OnDestroy() {
            VoiceGuide.OnSpeechStart -= DuckBGM;
            VoiceGuide.OnSpeechEnd   -= RestoreBGM;
        }

        void Start() {
            StartBGM();
        }

        private AudioSource CreateSource(bool loop) {
            var s = gameObject.AddComponent<AudioSource>();
            s.playOnAwake  = false;
            s.loop         = loop;
            s.spatialBlend = 0f;
            return s;
        }

        // ── BGM ───────────────────────────────────────────────────────────────────

        private void StartBGM() {
            var clip = Resources.Load<AudioClip>(BgmPath);
            if (clip == null) {
                Debug.LogWarning($"[AudioManager] BGM not found at Resources/{BgmPath}");
                return;
            }
            _musicSource.clip   = clip;
            _musicSource.loop   = true;
            _musicSource.volume = BgmVolume;
            _musicSource.Play();
        }

        private void DuckBGM() {
            if (_musicSource == null || !_musicSource.isPlaying) return;
            FadeTo(BgmVolume * 0.5f, 0.3f);
        }

        private void RestoreBGM() {
            if (_musicSource == null) return;
            FadeTo(BgmVolume, 0.5f);
        }

        private void FadeTo(float target, float duration) {
            if (_fadeCoroutine != null) StopCoroutine(_fadeCoroutine);
            _fadeCoroutine = StartCoroutine(FadeRoutine(target, duration));
        }

        private IEnumerator FadeRoutine(float target, float duration) {
            float start   = _musicSource.volume;
            float elapsed = 0f;
            while (elapsed < duration) {
                elapsed             += Time.deltaTime;
                _musicSource.volume  = Mathf.Lerp(start, target, elapsed / duration);
                yield return null;
            }
            _musicSource.volume = target;
        }

        // ── Named SFX ─────────────────────────────────────────────────────────────

        public void PlayCorrect() => PlayResources(SfxCorrect);
        public void PlayWrong()   => PlayResources(SfxWrong);
        public void PlayWin()     => PlayResources(SfxWin);
        public void PlayStar()    => PlayResources(SfxStar);
        public void PlayCollect() => PlayResources(SfxCollect);
        public void PlayButton()  => PlayResources(SfxButton);

        /// <summary>Star "ding" at a custom pitch — used for the rising count-up on the reward screen.</summary>
        public void PlayStar(float pitch) => PlayResourcesPitched(SfxStar, pitch, 1f);

        /// <summary>Light, slightly-random "pop" for tapping game objects.</summary>
        public void PlayTap() => PlayResourcesPitched(SfxCollect, UnityEngine.Random.Range(1.2f, 1.45f), 0.5f);

        private AudioClip GetClip(string resourcePath) {
            if (!_cache.TryGetValue(resourcePath, out var clip)) {
                clip = Resources.Load<AudioClip>(resourcePath);
                if (clip == null) {
                    Debug.LogWarning($"[AudioManager] SFX not found: Resources/{resourcePath}");
                    return null;
                }
                _cache[resourcePath] = clip;
            }
            return clip;
        }

        private void PlayResources(string resourcePath) {
            if (_sfxSource == null) return;
            var clip = GetClip(resourcePath);
            if (clip != null) _sfxSource.PlayOneShot(clip);
        }

        // Plays a one-shot at a custom pitch/volume on a throwaway AudioSource so
        // it doesn't retro-shift other SFX still ringing on the shared source.
        private void PlayResourcesPitched(string resourcePath, float pitch, float volume) {
            var clip = GetClip(resourcePath);
            if (clip == null) return;
            var src = CreateSource(false);
            src.pitch = pitch;
            src.PlayOneShot(clip, volume);
            Destroy(src, clip.length / Mathf.Max(0.05f, pitch) + 0.2f);
        }

        // ── Generic path-based API (used by ActivityLoader, older templates) ──────

        public void PlayMusic(string path) {
            if (string.IsNullOrEmpty(path)) return;
            var clip = LoadClip(path);
            if (clip == null) return;
            _musicSource.clip   = clip;
            _musicSource.loop   = true;
            _musicSource.volume = BgmVolume;
            _musicSource.Play();
        }

        public void PlayNarration(string path) {
            if (string.IsNullOrEmpty(path)) return;
            var clip = LoadClip(path);
            if (clip == null) return;
            _voiceSource.clip = clip;
            _voiceSource.loop = false;
            _voiceSource.Play();
        }

        public void PlaySFX(string path) {
            if (string.IsNullOrEmpty(path)) return;
            var clip = LoadClip(path);
            if (clip != null) _sfxSource.PlayOneShot(clip);
        }

        public void StopMusic()     { if (_musicSource != null && _musicSource.isPlaying)  _musicSource.Stop(); }
        public void StopNarration() { if (_voiceSource != null && _voiceSource.isPlaying)  _voiceSource.Stop(); }

        private AudioClip LoadClip(string path) {
            if (_cache.TryGetValue(path, out var cached)) return cached;
            string resourcePath = "Audio/" + Path.GetFileNameWithoutExtension(path);
            var clip = Resources.Load<AudioClip>(resourcePath);
            if (clip != null) _cache[path] = clip;
            return clip;
        }
    }
}
