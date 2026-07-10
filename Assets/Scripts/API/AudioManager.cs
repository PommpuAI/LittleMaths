using System;
using System.Collections;
using UnityEngine;

public class AudioManager : MonoBehaviour
{
    public static AudioManager instance;

    public AudioClip buttonPressClip;

    public AudioClip bgMusicClip;
    public AudioClip loadingMusicClip;
    public AudioClip onboardingBgMusicClip;

    [Header("Fade Settings")]
    public float fadeDuration = 1.0f; // Duration for fade in/out effect

    [Header("Volume Settings")]
    [Range(0f, 1f)]
    public float maxBgMusicVolume = 1.0f; // Maximum volume for background music

    private AudioSource audioSource;
    public AudioSource bgAudioSource;

    private Coroutine currentFadeCoroutine;
    private bool isFading = false;

    private void Awake()
    {
        instance = this;
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        audioSource = GetComponent<AudioSource>();

        // Ensure bgAudioSource is set to loop
        if (bgAudioSource != null)
        {
            bgAudioSource.loop = true;
        }
    }

    // Update is called once per frame
    public void PlayButtonPress()
    {
        audioSource.clip = buttonPressClip;
        audioSource.Play();
    }

    public void PlayBgMusic()
    {
        PlayBgMusicWithClip(bgMusicClip);
    }

    public void StopBgMusic()
    {
        FadeOutAndStop();
    }

    public void PlayLoadingMusic()
    {
        PlayBgMusicWithClip(loadingMusicClip);
    }

    public void PlayOnboardingBgMusic()
    {
        PlayBgMusicWithClip(onboardingBgMusicClip);
    }

    /// <summary>
    /// Play background music with fade-in effect
    /// </summary>
    private void PlayBgMusicWithClip(AudioClip clip)
    {
        if (clip == null)
        {
            Debug.LogWarning("AudioManager: Trying to play null audio clip");
            return;
        }

        // If already playing the same clip, don't restart
        if (bgAudioSource.isPlaying && bgAudioSource.clip == clip)
        {
            Debug.Log("AudioManager: Same music already playing");
            return;
        }

        // Stop any existing fade coroutine
        if (currentFadeCoroutine != null)
        {
            StopCoroutine(currentFadeCoroutine);
            currentFadeCoroutine = null;
        }

        // If different music is playing, fade out first, then fade in new music
        if (bgAudioSource.isPlaying && bgAudioSource.clip != clip)
        {
            currentFadeCoroutine = StartCoroutine(CrossFadeMusic(clip));
        }
        else
        {
            // Start fresh with fade in
            bgAudioSource.clip = clip;
            bgAudioSource.volume = 0f;
            bgAudioSource.Play();
            currentFadeCoroutine = StartCoroutine(FadeIn());
        }
    }

    /// <summary>
    /// Fade out current music and stop
    /// </summary>
    private void FadeOutAndStop()
    {
        if (!bgAudioSource.isPlaying)
        {
            return;
        }

        // Stop any existing fade coroutine
        if (currentFadeCoroutine != null)
        {
            StopCoroutine(currentFadeCoroutine);
            currentFadeCoroutine = null;
        }

        currentFadeCoroutine = StartCoroutine(FadeOutCoroutine());
    }

    /// <summary>
    /// Fade in the background music
    /// </summary>
    private IEnumerator FadeIn()
    {
        isFading = true;
        float startVolume = 0f;
        float targetVolume = maxBgMusicVolume;
        float elapsed = 0f;

        bgAudioSource.volume = startVolume;

        while (elapsed < fadeDuration)
        {
            elapsed += Time.deltaTime;
            bgAudioSource.volume = Mathf.Lerp(startVolume, targetVolume, elapsed / fadeDuration);
            yield return null;
        }

        bgAudioSource.volume = targetVolume;
        isFading = false;
        currentFadeCoroutine = null;
    }

    /// <summary>
    /// Fade out the background music and stop
    /// </summary>
    private IEnumerator FadeOutCoroutine()
    {
        isFading = true;
        float startVolume = bgAudioSource.volume;
        float elapsed = 0f;

        while (elapsed < fadeDuration)
        {
            elapsed += Time.deltaTime;
            bgAudioSource.volume = Mathf.Lerp(startVolume, 0f, elapsed / fadeDuration);
            yield return null;
        }

        bgAudioSource.volume = 0f;
        bgAudioSource.Stop();
        isFading = false;
        currentFadeCoroutine = null;
    }

    /// <summary>
    /// Cross-fade from current music to new music
    /// </summary>
    private IEnumerator CrossFadeMusic(AudioClip newClip)
    {
        isFading = true;
        float startVolume = bgAudioSource.volume;
        float elapsed = 0f;

        // Fade out current music
        while (elapsed < fadeDuration)
        {
            elapsed += Time.deltaTime;
            bgAudioSource.volume = Mathf.Lerp(startVolume, 0f, elapsed / fadeDuration);
            yield return null;
        }

        // Switch to new clip
        bgAudioSource.Stop();
        bgAudioSource.clip = newClip;
        bgAudioSource.volume = 0f;
        bgAudioSource.Play();

        // Fade in new music
        elapsed = 0f;
        while (elapsed < fadeDuration)
        {
            elapsed += Time.deltaTime;
            bgAudioSource.volume = Mathf.Lerp(0f, maxBgMusicVolume, elapsed / fadeDuration);
            yield return null;
        }

        bgAudioSource.volume = maxBgMusicVolume;
        isFading = false;
        currentFadeCoroutine = null;
    }

    /// <summary>
    /// Check if background music is currently playing
    /// </summary>
    public bool IsBgMusicPlaying()
    {
        return bgAudioSource.isPlaying;
    }

    /// <summary>
    /// Check if currently fading
    /// </summary>
    public bool IsFading()
    {
        return isFading;
    }
}
