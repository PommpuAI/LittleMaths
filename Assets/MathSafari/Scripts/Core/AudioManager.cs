using System.Collections.Generic;
using System.IO;
using UnityEngine;

// Loads audio clips from Assets/Resources/Audio/<name-without-extension>
// Place audio files at:  Assets/Resources/Audio/chime.mp3  etc.
public class AudioManager : MonoBehaviour {
    [SerializeField] private AudioSource _musicSource;
    [SerializeField] private AudioSource _sfxSource;
    [SerializeField] private AudioSource _voiceSource;

    private readonly Dictionary<string, AudioClip> _cache = new();

    public void PlayMusic(string path) {
        if (string.IsNullOrEmpty(path)) return;
        var clip = LoadClip(path);
        if (clip == null) return;
        _musicSource.clip = clip;
        _musicSource.loop = true;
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

    public void StopMusic()     { if (_musicSource.isPlaying)  _musicSource.Stop(); }
    public void StopNarration() { if (_voiceSource.isPlaying)  _voiceSource.Stop(); }

    private AudioClip LoadClip(string path) {
        if (_cache.TryGetValue(path, out var cached)) return cached;
        string resourcePath = "Audio/" + Path.GetFileNameWithoutExtension(path);
        var clip = Resources.Load<AudioClip>(resourcePath);
        if (clip != null) _cache[path] = clip;
        return clip;
    }
}
