using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 공용 로딩 화면. Load(씬이름)을 부르면 로딩 패널을 띄우고 페이크 로딩 후 씬을 넘긴다.
/// 실제 씬 로드는 뒤에서 비동기로 진행하고, 표시용 진행률은 fakeLoadDuration 동안 채운다.
/// 실제 로드가 더 오래 걸리면 99%에서 기다렸다가 넘어간다.
/// </summary>
public class FakeSceneLoader : MonoBehaviour
{
    [Header("페이크 로딩")]
    [Tooltip("로딩 바가 다 차는 데 걸리는 시간(초)")]
    [SerializeField] private float fakeLoadDuration = 2.5f;
    [Tooltip("진행률 곡선 (가로: 시간 0~1, 세로: 진행률 0~1)")]
    [SerializeField] private AnimationCurve progressCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
    [Tooltip("100%를 보여준 뒤 넘어가기 전 잠깐 멈추는 시간(초)")]
    [SerializeField] private float holdAtFull = 0.15f;

    [Header("UI 연결")]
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
        if (loadingPanel != null) loadingPanel.SetActive(false);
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

        float t = 0f;
        // 페이크 시간이 끝나고, 실제 로드도 끝날 때까지(progress 0.9 = 활성화 대기) 기다린다.
        while (t < fakeLoadDuration || op.progress < 0.9f)
        {
            t += Time.unscaledDeltaTime;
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
