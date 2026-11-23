using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 메인(타이틀) 씬: 시작 버튼 → Loading 씬 → nextSceneName 씬.
/// 버튼의 On Click에 TitleMenu.StartGame을 연결해서 쓴다.
/// (startButton 칸은 선택: 넣어 두면 누른 뒤 버튼을 비활성화한다)
/// </summary>
public class TitleMenu : MonoBehaviour
{
    [Tooltip("시작 버튼을 누르면 갈 씬")]
    [SerializeField] private string nextSceneName = "Intro_Story";
    [Tooltip("거쳐 갈 로딩 씬 이름")]
    [SerializeField] private string loadingSceneName = FakeSceneLoader.DefaultLoadingScene;
    [Tooltip("선택: 누른 뒤 비활성화할 버튼")]
    [SerializeField] private Button startButton;

    /// <summary>시작 버튼 On Click에 연결하는 함수.</summary>
    public void StartGame()
    {
        if (startButton != null) startButton.interactable = false;
        if (!FakeSceneLoader.LoadWithLoadingScene(nextSceneName, loadingSceneName) && startButton != null)
            startButton.interactable = true;
    }
}
