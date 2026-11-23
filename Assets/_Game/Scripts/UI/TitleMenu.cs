using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 메인(타이틀) 씬: 시작 버튼 → 로딩 화면 → nextSceneName 씬.
/// </summary>
public class TitleMenu : MonoBehaviour
{
    [Tooltip("시작 버튼을 누르면 갈 씬 (Main → Intro_Story로 바꾸면 인트로를 거친다)")]
    [SerializeField] private string nextSceneName = "Game";
    [SerializeField] private Button startButton;
    [SerializeField] private FakeSceneLoader loader;

    private void Awake()
    {
        if (startButton != null) startButton.onClick.AddListener(OnStart);
    }

    private void OnStart()
    {
        if (loader != null && loader.Load(nextSceneName) && startButton != null)
            startButton.interactable = false;
    }
}
