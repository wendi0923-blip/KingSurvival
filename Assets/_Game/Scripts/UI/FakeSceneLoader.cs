using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 페이크 로딩.
/// - 다른 씬에서 FakeSceneLoader.LoadWithLoadingScene("목표씬")을 부르면 Loading 씬으로 넘어간다.
/// - Loading 씬에 있는 FakeSceneLoader(startOnSceneLoad 켬)가 목표 씬을 뒤에서 불러오고,
///   fakeLoadDuration 동안 진행률을 채운 뒤 넘어간다. 실제 로드가 더 오래 걸리면 99%에서 기다린다.
/// - Load(씬이름)를 직접 부르면 같은 씬 안의 loadingPanel을 띄워서 로딩한다(패널 방식).
/// </summary>
public class FakeSceneLoader : MonoBehaviour
{
    public const string DefaultLoadingScene = "Loading";

    /// <summary>Loading 씬이 다음에 불러올 씬.</summary>
    public static string PendingScene { get; private set; }

    /// <summary>Loading 씬을 거쳐 targetScene으로 이동한다.</summary>
    public static bool LoadWithLoadingScene(string targetScene, string loadingScene = DefaultLoadingScene)
    {
        if (!Application.CanStreamedLevelBeLoaded(loadingScene))
        {
            Debug.LogError($"[FakeSceneLoader] 로딩 씬 '{loadingScene}'을 불러올 수 없습니다. Build Settings를 확인하세요.");
            return false;
        }
        PendingScene = targetScene;
        SceneManager.LoadScene(loadingScene);
        return true;
    }

    [Header("Loading 씬용")]
    [Tooltip("켜면 씬이 열리자마자 PendingScene을 불러온다 (Loading 씬에서 켠다)")]
    [SerializeField] private bool startOnSceneLoad = false;
    [Tooltip("Loading 씬을 단독으로 플레이했을 때 넘어갈 씬 (테스트용)")]
    [SerializeField] private string fallbackScene = "Intro_Story";

    [Header("페이크 로딩")]
    [Tooltip("로딩 바가 다 차는 데 걸리는 시간(초)")]
    [SerializeField] private float fakeLoadDuration = 3f;
    [Tooltip("진행률 곡선 (가로: 시간 0~1, 세로: 진행률 0~1)")]
    [SerializeField] private AnimationCurve progressCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
    [Tooltip("100%를 보여준 뒤 넘어가기 전 잠깐 멈추는 시간(초)")]
    [SerializeField] private float holdAtFull = 0.15f;

    [Header("UI 연결")]
    [Tooltip("패널 방식일 때만 사용. Loading 씬에서는 비워 둬도 된다")]
    [SerializeField] private GameObject loadingPanel;
    [SerializeField] private Slider progressBar;
    [SerializeField] private TMP_Text percentText;
    [SerializeField] private TMP_Text loadingText;

    [Header("로딩 문구")]
    [SerializeField] private string loadingLabel = "LOADING";
    [SerializeField] private float dotInterval = 0.3f;

    public bool IsLoading { get; private set; }

    private void Awake()
    {
        if (loadingPanel != null && !startOnSceneLoad) loadingPanel.SetActive(false);
        SetProgress(0f);
    }

    private void Start()
    {
        if (!startOnSceneLoad) return;
        string target = string.IsNullOrEmpty(PendingScene) ? fallbackScene : PendingScene;
        PendingScene = null;
        Load(target);
    }

    /// <summary>로딩을 시작한다. 이미 로딩 중이거나 씬을 못 찾으면 false.</summary>
    public bool Load(string sceneName)
    {
        if (IsLoading) return false;
        if (!Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogError($"[FakeSceneLoader] '{sceneName}' 씬을 불러올 수 없습니다. Build Settings에 씬이 들어 있는지 확인하세요.");
            return false;
        }
        IsLoading = true;
        StartCoroutine(LoadRoutine(sceneName));
        return true;
    }

    private IEnumerator LoadRoutine(string sceneName)
    {
        if (loadingPanel != null) loadingPanel.SetActive(true);
        SetProgress(0f);

        AsyncOperation op = SceneManager.LoadSceneAsync(sceneName);
        op.allowSceneActivation = false;

        // 씬이 막 열린 첫 프레임은 시간이 크게 튀므로 한 프레임 쉬고 시작한다
        yield return null;

        float t = 0f;
        // 페이크 시간이 끝나고, 실제 로드도 끝날 때까지(progress 0.9 = 활성화 대기) 기다린다.
        while (t < fakeLoadDuration || op.progress < 0.9f)
        {
            // 프레임이 끊겨도 진행률이 건너뛰지 않게 한 프레임 최대 0.05초만 진행
            t += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            float shown = progressCurve.Evaluate(Mathf.Clamp01(t / Mathf.Max(0.01f, fakeLoadDuration)));
            if (op.progress < 0.9f) shown = Mathf.Min(shown, 0.99f);
            SetProgress(shown);
            UpdateDots(t);
            yield return null;
        }

        SetProgress(1f);
        if (holdAtFull > 0f) yield return new WaitForSecondsRealtime(holdAtFull);
        op.allowSceneActivation = true;
    }

    private void SetProgress(float value)
    {
        if (progressBar != null) progressBar.value = value;
        if (percentText != null) percentText.text = $"{Mathf.RoundToInt(value * 100f)}%";
    }

    private void UpdateDots(float time)
    {
        if (loadingText == null) return;
        int dots = Mathf.FloorToInt(time / Mathf.Max(0.05f, dotInterval)) % 4;
        loadingText.text = loadingLabel + new string('.', dots);
    }
}
