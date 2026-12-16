using System;
using System.Collections;
using UnityEngine;
using Random = UnityEngine.Random;

public class SoundManager : MonoBehaviour
{
    public static SoundManager Instance { get; private set; }

    [Header("Speaker")]
    [SerializeField] private AudioSource bgmSource;
    [SerializeField] private AudioSource sfxSource;

    [Header("Volume settings")]
    [SerializeField, Range(0f,1f)] private float bgmVolume = 0.7f;
    [SerializeField] private float fadeTime = 0.4f;

    AudioClip targetClip;
    Coroutine fadeRoutine;

    void Awake()
    {
        if(Instance != null)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        bgmSource.loop = true;
        bgmSource.playOnAwake = false;
    }

    IEnumerator Fade(float from, float to)
    {
        float t = 0f;
        while(t < fadeTime)
        {
            t += Time.unscaledDeltaTime;
            bgmSource.volume = Mathf.Lerp(from, to, t/fadeTime);
            yield return null;
        }
        bgmSource.volume = to;
    }

    IEnumerator FadeToClip(AudioClip next)
    {
        if (bgmSource.isPlaying)
        {
            yield return Fade(bgmSource.volume, 0f);
        }

        bgmSource.Stop();
        bgmSource.clip = next;
        if(next == null) yield break;

        bgmSource.Play();
        yield return Fade(0f, bgmVolume);
    }
    private void StartFade(AudioClip next)
    {
        if(fadeRoutine != null) StopCoroutine(fadeRoutine);
        fadeRoutine = StartCoroutine(FadeToClip(next));
    } 
    public void StopBGM()
    {
        targetClip = null;
        StartFade(null);
    }

    public void PlayBGM(AudioClip next)
    {
        if(next == null) return;
        if(targetClip == next) return;

        targetClip = next;
        StartFade(targetClip);
    }

    public void PlaySFX(AudioClip sfx, float volume = 1f)
    {
        if(sfx == null) return;
        sfxSource.pitch = Random.Range(0.95f, 1.05f);
        sfxSource.PlayOneShot(sfx, volume);
    }
}
