using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 인트로 스토리 씬: 화면을 클릭하면 컷이 하나씩 넘어간다.
/// 마지막 컷이 나오면 '영업 시작' 버튼이 보이고, 누르면 nextSceneName 씬으로 바로 간다(useLoading을 켜면 로딩 화면을 거친다).
/// 컷은 cuts 배열 순서대로 보여준다. 컷 수는 배열 길이를 바꾸면 된다.
/// </summary>
public class IntroStory : MonoBehaviour
{
    [SerializeField] private string nextSceneName = "Game";
    [Tooltip("켜면 로딩 화면을 거쳐 이동, 끄면 바로 이동")]
    [SerializeField] private bool useLoading = false;

    [Header("컷 (순서대로)")]
    [SerializeField] private GameObject[] cuts;

    [Header("UI 연결")]
    [Tooltip("화면 전체를 덮는 투명 버튼. 누르면 다음 컷")]
    [SerializeField] private Button clickArea;
    [SerializeField] private Button startButton;
    [Tooltip("'클릭해서 계속' 안내. 마지막 컷에서 숨김")]
    [SerializeField] private GameObject clickHint;
    [SerializeField] private FakeSceneLoader loader;

    private int index;

    private void Awake()
    {
        if (clickArea != null) clickArea.onClick.AddListener(Next);
        if (startButton != null) startButton.onClick.AddListener(OnStart);
        Show(0);
    }

    private void Next()
    {
        if (cuts == null || index >= cuts.Length - 1) return;
        Show(index + 1);
    }

    private void Show(int i)
    {
        index = i;
        int count = cuts != null ? cuts.Length : 0;
        for (int k = 0; k < count; k++)
            if (cuts[k] != null) cuts[k].SetActive(k == i);

        bool last = i >= count - 1;
        if (startButton != null) startButton.gameObject.SetActive(last);
        if (clickHint != null) clickHint.SetActive(!last);
    }

    private void OnStart()
    {
        if (useLoading && loader != null)
        {
            if (loader.Load(nextSceneName) && startButton != null) startButton.interactable = false;
            return;
        }

        if (!Application.CanStreamedLevelBeLoaded(nextSceneName))
        {
            Debug.LogError($"[IntroStory] '{nextSceneName}' 씬을 불러올 수 없습니다. Build Settings를 확인하세요.");
            return;
        }
        if (startButton != null) startButton.interactable = false;
        SceneManager.LoadScene(nextSceneName);
    }
}
