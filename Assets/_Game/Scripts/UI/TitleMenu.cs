using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 메인(타이틀) 씬: 시작 버튼 → Loading 씬 → nextSceneName 씬.
/// startButton 칸에 버튼을 넣어 두면 코드에서 자동으로 연결한다.
/// 버튼 On Click에 TitleMenu.StartGame을 직접 넣어도 되고, 둘 다 해도 한 번만 실행된다.
/// </summary>
public class TitleMenu : MonoBehaviour
{
    [Tooltip("시작 버튼을 누르면 갈 씬")]
    [SerializeField] private string nextSceneName = "Story";
    [Tooltip("거쳐 갈 로딩 씬 이름")]
    [SerializeField] private string loadingSceneName = FakeSceneLoader.DefaultLoadingScene;
    [Tooltip("시작 버튼. 넣어 두면 자동으로 StartGame이 연결되고, 누른 뒤 비활성화된다")]
    [SerializeField] private Button startButton;

    [Header("타이틀 BGM")]
    [Tooltip("BGM 전용 AudioSource. 비워 두면 자동으로 만든다")]
    [SerializeField] private AudioSource bgmSource;
    [SerializeField] private AudioClip titleBgm;
    [SerializeField, Range(0f, 1f)] private float bgmVolume = 0.5f;
    [Tooltip("시작 버튼을 누른 뒤 BGM이 꺼지는 시간(초)")]
    [SerializeField] private float bgmFadeOutDuration = 1f;

    private bool started;

    private void Start()
    {
        if (bgmSource == null) bgmSource = gameObject.AddComponent<AudioSource>();
        bgmSource.playOnAwake = false;
        bgmSource.loop = true;
        bgmSource.spatialBlend = 0f;
        bgmSource.volume = bgmVolume;

        if (titleBgm == null)
        {
            Debug.LogWarning("[TitleMenu] Title Bgm 칸이 비어 있습니다.");
            return;
        }
        bgmSource.clip = titleBgm;
        bgmSource.Play();
    }

    private void Awake()
    {
        if (startButton == null)
        {
            Debug.LogWarning("[TitleMenu] Start Button 칸이 비어 있습니다. 버튼 On Click에 TitleMenu.StartGame을 직접 연결해야 합니다.");
            return;
        }
        if (!HasPersistentStartCall(startButton)) startButton.onClick.AddListener(StartGame);
    }

    /// <summary>시작 버튼에서 부르는 함수.</summary>
    public void StartGame()
    {
        if (started) return;
        started = true;
        if (startButton != null) startButton.interactable = false;
        StartCoroutine(FadeOutBgmAndLoad());
    }

    // BGM을 페이드아웃한 뒤 기존 흐름대로 Loading 씬으로 넘어간다.
    private IEnumerator FadeOutBgmAndLoad()
    {
        if (bgmSource != null && bgmSource.isPlaying)
        {
            float startVolume = bgmSource.volume;
            float t = 0f;
            while (t < bgmFadeOutDuration)
            {
                t += Time.unscaledDeltaTime;
                bgmSource.volume = startVolume * (1f - Mathf.Clamp01(t / bgmFadeOutDuration));
                yield return null;
            }
            bgmSource.Stop();
        }

        if (!FakeSceneLoader.LoadWithLoadingScene(nextSceneName, loadingSceneName))
        {
            started = false;
            if (startButton != null) startButton.interactable = true;
            // 이동 실패 시 BGM 다시 재생
            if (bgmSource != null && titleBgm != null)
            {
                bgmSource.volume = bgmVolume;
                bgmSource.Play();
            }
        }
    }

    // On Click에 이미 TitleMenu.StartGame이 들어 있으면 코드로 또 연결하지 않는다.
    private bool HasPersistentStartCall(Button button)
    {
        for (int i = 0; i < button.onClick.GetPersistentEventCount(); i++)
            if (button.onClick.GetPersistentTarget(i) == this && button.onClick.GetPersistentMethodName(i) == nameof(StartGame))
                return true;
        return false;
    }
}
