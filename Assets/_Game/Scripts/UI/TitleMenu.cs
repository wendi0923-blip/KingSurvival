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

    private bool started;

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

        if (!FakeSceneLoader.LoadWithLoadingScene(nextSceneName, loadingSceneName))
        {
            started = false;
            if (startButton != null) startButton.interactable = true;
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
