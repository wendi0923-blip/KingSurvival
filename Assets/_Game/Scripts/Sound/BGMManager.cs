
using UnityEngine;
using System.Collections;

public class BGMManager : MonoBehaviour
{
    [Header("배경 음악")]
    [SerializeField] private AudioClip dayBGM;
    [SerializeField] private AudioClip nightBGM;

    [Header("음량 설정")]
    [Range(0f, 1f)]
    [SerializeField] private float volume = 0.5f;

    [Header("전환 설정")]
    [SerializeField] private float fadeDuration = 1.5f;

    private AudioSource audioSource;
    private Coroutine fadeCoroutine;

    private void Awake()
    {
        audioSource = GetComponent<AudioSource>();

        if (audioSource == null)
            audioSource = gameObject.AddComponent<AudioSource>();

        audioSource.playOnAwake = false;
        audioSource.loop = true;
        audioSource.spatialBlend = 0f;
        audioSource.volume = volume;
        audioSource.mute = false;
    }

    private void Start()
    {
        if (GameStateManager.Instance == null)
            return;

        GameStateManager.Instance.StateChanged += OnStateChanged;

        PlayBGM(GameStateManager.Instance.CurrentState, true);
    }

    private void OnDestroy()
    {
        if (GameStateManager.Instance != null)
            GameStateManager.Instance.StateChanged -= OnStateChanged;
    }

    private void OnStateChanged(GameState previous, GameState next)
    {
        PlayBGM(next, false);
    }

    private void PlayBGM(GameState state, bool instant)
    {
        AudioClip nextClip = null;

        switch (state)
        {
            case GameState.Day:
                nextClip = dayBGM;
                break;

            case GameState.Night:
                nextClip = nightBGM;
                break;

            default:
                if (fadeCoroutine != null)
                    StopCoroutine(fadeCoroutine);

                fadeCoroutine = StartCoroutine(FadeOut());
                return;
        }

        if (nextClip == null)
            return;

        if (instant)
        {
            audioSource.Stop();
            audioSource.clip = nextClip;
            audioSource.volume = volume;
            audioSource.Play();
            return;
        }

        if (audioSource.clip == nextClip && audioSource.isPlaying)
            return;

        if (fadeCoroutine != null)
            StopCoroutine(fadeCoroutine);

        fadeCoroutine = StartCoroutine(FadeTo(nextClip));
    }

    private IEnumerator FadeTo(AudioClip nextClip)
    {
        float duration = Mathf.Max(0.01f, fadeDuration);

        while (audioSource.isPlaying && audioSource.volume > 0.01f)
        {
            audioSource.volume = Mathf.MoveTowards(
                audioSource.volume,
                0f,
                Time.deltaTime * volume / duration
            );

            yield return null;
        }

        audioSource.Stop();
        audioSource.clip = nextClip;
        audioSource.volume = 0f;
        audioSource.Play();

        while (audioSource.volume < volume)
        {
            audioSource.volume = Mathf.MoveTowards(
                audioSource.volume,
                volume,
                Time.deltaTime * volume / duration
            );

            yield return null;
        }

        audioSource.volume = volume;
        fadeCoroutine = null;
    }

    private IEnumerator FadeOut()
    {
        float duration = Mathf.Max(0.01f, fadeDuration);

        while (audioSource.isPlaying && audioSource.volume > 0.01f)
        {
            audioSource.volume = Mathf.MoveTowards(
                audioSource.volume,
                0f,
                Time.deltaTime * volume / duration
            );

            yield return null;
        }

        audioSource.Stop();
        audioSource.volume = volume;
        fadeCoroutine = null;
    }
}
