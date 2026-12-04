
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using System.Collections;

public class StorySequenceManager : MonoBehaviour
{
    [Header("스토리 이미지 1~15")]
    [SerializeField] private GameObject[] storyImages;

    [Header("화면 전체 클릭 영역")]
    [SerializeField] private Button backgroundButton;

    [Header("안내 텍스트")]
    [SerializeField] private GameObject continueText;

    [Header("16번 씬 이동 버튼")]
    [SerializeField] private Button sceneChangeButton;

    [Header("이동할 씬 이름")]
    [SerializeField] private string nextSceneName;

    [Header("페이드 설정")]
    [SerializeField] private float fadeDuration = 1.5f;

    [Header("효과음 AudioSource")]
    [SerializeField] private AudioSource audioSource;

    [Header("스토리 효과음")]
    [SerializeField] private AudioClip paperSound;
    [SerializeField] private AudioClip dingSound;
    [SerializeField] private AudioClip walkSound;
    [SerializeField] private AudioClip tadaSound;
    [SerializeField] private AudioClip carSound;

    [Header("효과음 개별 볼륨")]
    [SerializeField, Range(0f, 2f)] private float paperVolume = 1.5f;
    [SerializeField, Range(0f, 2f)] private float dingVolume = 0.5f;
    [SerializeField, Range(0f, 2f)] private float walkVolume = 1f;
    [SerializeField, Range(0f, 2f)] private float tadaVolume = 1f;
    [SerializeField, Range(0f, 2f)] private float carVolume = 1f;

    [Header("BGM AudioSource (효과음과 다른 것. 비워 두면 자동 생성)")]
    [SerializeField] private AudioSource bgmSource;

    [Header("스토리 BGM")]
    [SerializeField] private AudioClip storyBgm1;
    [SerializeField] private AudioClip storyBgm2;
    [SerializeField] private AudioClip storyBgm3;

    [Header("BGM 구간 시작 컷 번호")]
    [SerializeField] private int bgm1StartCut = 1;
    [SerializeField] private int bgm2StartCut = 5;
    [SerializeField] private int bgm3StartCut = 12;

    [Header("BGM 볼륨 / 페이드")]
    [SerializeField, Range(0f, 1f)] private float bgmVolume = 0.5f;
    [SerializeField] private float bgmCrossfadeDuration = 0.5f;
    [SerializeField] private float bgmFadeOutDuration = 1f;

    private readonly int[] fadeImageNumbers = { 4, 6, 9, 13, 15 };

    // 크로스페이드용 두 번째 BGM 소스 (자동 생성)
    private AudioSource bgmSourceB;
    private int currentBgmSection = -1;
    private Coroutine bgmFadeRoutine;
    private bool isChangingScene = false;

    private int currentIndex = 0;

    private bool isFading = false;
    private bool storyFinished = false;

    private void Awake()
    {
        // 씬 이동 버튼은 처음에 숨김
        if (sceneChangeButton != null)
        {
            sceneChangeButton.gameObject.SetActive(false);
        }

        SetupBgmSources();
    }

    private void Start()
    {
        // 스토리 이미지 개수 확인
        if (storyImages == null || storyImages.Length != 15)
        {
            Debug.LogError("스토리 이미지 15개를 순서대로 연결해 주세요.");
            return;
        }

        // 모든 스토리 이미지 초기화
        for (int i = 0; i < storyImages.Length; i++)
        {
            if (storyImages[i] == null)
            {
                Debug.LogError("스토리 이미지 " + (i + 1) + "번이 비어 있습니다.");
                return;
            }

            storyImages[i].SetActive(false);

            CanvasGroup group = storyImages[i].GetComponent<CanvasGroup>();

            if (group == null)
            {
                group = storyImages[i].AddComponent<CanvasGroup>();
            }

            group.alpha = 1f;
        }

        // 첫 번째 이미지 표시
        currentIndex = 0;
        storyImages[0].SetActive(true);

        // 첫 컷 BGM 시작
        UpdateBgmForCut(1);

        // 안내 텍스트 표시
        if (continueText != null)
        {
            continueText.SetActive(true);
        }

        // 화면 클릭 이벤트 연결
        if (backgroundButton != null)
        {
            backgroundButton.onClick.RemoveListener(ShowNextImage);
            backgroundButton.onClick.AddListener(ShowNextImage);
        }
        else
        {
            Debug.LogError("Background Button이 연결되지 않았습니다.");
        }

        // 씬 이동 버튼 이벤트 연결
        if (sceneChangeButton != null)
        {
            sceneChangeButton.onClick.RemoveListener(ChangeScene);
            sceneChangeButton.onClick.AddListener(ChangeScene);
        }
        else
        {
            Debug.LogError("Scene Change Button이 연결되지 않았습니다.");
        }
    }

    // 다음 스토리 이미지 표시
    public void ShowNextImage()
    {
        if (storyFinished || isFading)
            return;

        if (currentIndex >= storyImages.Length - 1)
            return;

        // 이전 이미지 그룹 제거
        if (currentIndex == 3)
        {
            HideImages(0, 3);
        }
        else if (currentIndex == 8)
        {
            HideImages(4, 8);
        }
        else if (currentIndex == 12)
        {
            HideImages(9, 12);
        }

        // 다음 이미지로 이동
        currentIndex++;

        GameObject nextImage = storyImages[currentIndex];
        nextImage.SetActive(true);

        int imageNumber = currentIndex + 1;

        // 해당 이미지 효과음 재생
        PlaySoundForImage(imageNumber);

        // 구간이 바뀌면 BGM 크로스페이드 (같은 구간이면 그대로)
        UpdateBgmForCut(imageNumber);

        // 지정된 이미지 페이드 효과
        if (System.Array.IndexOf(fadeImageNumbers, imageNumber) >= 0)
        {
            StartCoroutine(FadeIn(nextImage));
        }

        // 15번째 이미지 도달
        if (imageNumber == 15)
        {
            storyFinished = true;

            // 클릭하면 계속 텍스트 숨기기
            if (continueText != null)
            {
                continueText.SetActive(false);
            }

            // 16번째 씬 이동 버튼 표시
            if (sceneChangeButton != null)
            {
                sceneChangeButton.gameObject.SetActive(true);
                sceneChangeButton.transform.SetAsLastSibling();
            }
        }

        Debug.Log("현재 스토리 이미지: " + imageNumber);
    }

    // 이미지별 효과음 및 볼륨 설정
    private void PlaySoundForImage(int imageNumber)
    {
        if (audioSource == null)
            return;

        AudioClip clip = null;
        float volume = 1f;

        switch (imageNumber)
        {
            case 3:
                clip = paperSound;
                volume = paperVolume;
                break;

            case 6:
                clip = dingSound;
                volume = dingVolume;
                break;

            case 8:
                clip = walkSound;
                volume = walkVolume;
                break;

            case 12:
                clip = tadaSound;
                volume = tadaVolume;
                break;

            case 14:
                clip = carSound;
                volume = carVolume;
                break;
        }

        if (clip != null)
        {
            audioSource.PlayOneShot(clip, volume);
        }
    }

    // 이미지 페이드 인
    private IEnumerator FadeIn(GameObject image)
    {
        isFading = true;

        CanvasGroup group = image.GetComponent<CanvasGroup>();
        group.alpha = 0f;

        float elapsedTime = 0f;

        while (elapsedTime < fadeDuration)
        {
            elapsedTime += Time.deltaTime;

            group.alpha = Mathf.Clamp01(elapsedTime / fadeDuration);

            yield return null;
        }

        group.alpha = 1f;
        isFading = false;
    }

    // 이전 이미지 그룹 숨기기
    private void HideImages(int start, int end)
    {
        for (int i = start; i <= end; i++)
        {
            storyImages[i].SetActive(false);
        }
    }

    // 다음 씬으로 이동
    private void ChangeScene()
    {
        if (string.IsNullOrEmpty(nextSceneName))
        {
            Debug.LogError("이동할 씬 이름을 입력해 주세요.");
            return;
        }

        if (isChangingScene)
            return;

        isChangingScene = true;

        if (sceneChangeButton != null)
        {
            sceneChangeButton.interactable = false;
        }

        StartCoroutine(FadeOutBgmAndLoad());
    }

    // BGM 페이드아웃 후 씬 이동
    private IEnumerator FadeOutBgmAndLoad()
    {
        if (bgmFadeRoutine != null)
        {
            StopCoroutine(bgmFadeRoutine);
            bgmFadeRoutine = null;
        }

        float startA = bgmSource != null ? bgmSource.volume : 0f;
        float startB = bgmSourceB != null ? bgmSourceB.volume : 0f;
        float elapsed = 0f;

        while (elapsed < bgmFadeOutDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float k = 1f - Mathf.Clamp01(elapsed / bgmFadeOutDuration);

            if (bgmSource != null) bgmSource.volume = startA * k;
            if (bgmSourceB != null) bgmSourceB.volume = startB * k;

            yield return null;
        }

        if (bgmSource != null) bgmSource.Stop();
        if (bgmSourceB != null) bgmSourceB.Stop();

        SceneManager.LoadScene(nextSceneName);
    }

    // BGM 소스 준비 (효과음 소스와 분리)
    private void SetupBgmSources()
    {
        if (bgmSource == null || bgmSource == audioSource)
        {
            if (bgmSource != null)
            {
                Debug.LogWarning("BGM AudioSource가 효과음 AudioSource와 같습니다. BGM용을 새로 만듭니다.");
            }

            bgmSource = gameObject.AddComponent<AudioSource>();
        }

        bgmSourceB = gameObject.AddComponent<AudioSource>();

        InitBgmSource(bgmSource);
        InitBgmSource(bgmSourceB);
    }

    private void InitBgmSource(AudioSource source)
    {
        source.playOnAwake = false;
        source.loop = true;
        source.spatialBlend = 0f;
        source.volume = 0f;
        source.Stop();
    }

    // 컷 번호 → BGM 구간 (0, 1, 2)
    private int GetBgmSection(int cutNumber)
    {
        if (cutNumber >= bgm3StartCut) return 2;
        if (cutNumber >= bgm2StartCut) return 1;
        return 0;
    }

    private AudioClip GetBgmClip(int section)
    {
        switch (section)
        {
            case 0: return storyBgm1;
            case 1: return storyBgm2;
            default: return storyBgm3;
        }
    }

    private void UpdateBgmForCut(int cutNumber)
    {
        if (isChangingScene)
            return;

        int section = GetBgmSection(cutNumber);

        if (section == currentBgmSection)
            return;

        bool isFirst = currentBgmSection < 0;
        currentBgmSection = section;

        AudioClip clip = GetBgmClip(section);

        if (clip == null)
        {
            Debug.LogWarning("스토리 BGM " + (section + 1) + "번 클립이 비어 있습니다.");
        }

        if (bgmFadeRoutine != null)
        {
            StopCoroutine(bgmFadeRoutine);
            bgmFadeRoutine = null;
        }

        // 지금 들리는 쪽이 bgmSource가 되도록 교체
        if (bgmSourceB.isPlaying && bgmSourceB.volume > bgmSource.volume)
        {
            AudioSource temp = bgmSource;
            bgmSource = bgmSourceB;
            bgmSourceB = temp;
        }

        AudioSource from = bgmSource;
        AudioSource to = bgmSourceB;

        to.Stop();
        to.clip = clip;
        to.volume = 0f;

        if (clip != null)
        {
            to.Play();
        }

        if (isFirst)
        {
            // 첫 곡은 페이드 없이 바로 시작
            to.volume = bgmVolume;
            from.Stop();
            from.volume = 0f;
        }
        else
        {
            bgmFadeRoutine = StartCoroutine(CrossfadeBgm(from, to));
        }

        bgmSource = to;
        bgmSourceB = from;
    }

    private IEnumerator CrossfadeBgm(AudioSource from, AudioSource to)
    {
        float fromStart = from.volume;
        float elapsed = 0f;

        while (elapsed < bgmCrossfadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / bgmCrossfadeDuration);

            from.volume = fromStart * (1f - t);
            to.volume = bgmVolume * t;

            yield return null;
        }

        from.volume = 0f;
        from.Stop();
        to.volume = bgmVolume;

        bgmFadeRoutine = null;
    }

    private void OnDestroy()
    {
        if (backgroundButton != null)
        {
            backgroundButton.onClick.RemoveListener(ShowNextImage);
        }

        if (sceneChangeButton != null)
        {
            sceneChangeButton.onClick.RemoveListener(ChangeScene);
        }
    }
}
