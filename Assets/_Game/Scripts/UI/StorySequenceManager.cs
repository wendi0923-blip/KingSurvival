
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

    private readonly int[] fadeImageNumbers = { 4, 6, 9, 13, 15 };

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

        SceneManager.LoadScene(nextSceneName);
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
