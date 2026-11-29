
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

public class RulePanelController : MonoBehaviour
{
    [Header("게임 방법 버튼")]
    [SerializeField] private Button ruleButton;

    [Header("게임 방법 이미지 오브젝트")]
    [SerializeField] private GameObject rulePanel;

    private void Awake()
    {
        // 게임 시작 시 게임 방법 창 숨기기
        if (rulePanel != null)
        {
            rulePanel.SetActive(false);
        }
    }

    private void Start()
    {
        // Rule 버튼 클릭 이벤트 연결
        if (ruleButton != null)
        {
            ruleButton.onClick.RemoveListener(OpenRulePanel);
            ruleButton.onClick.AddListener(OpenRulePanel);
        }
        else
        {
            Debug.LogError("Rule Button이 연결되지 않았습니다.");
        }
    }

    private void Update()
    {
        // 게임 방법 창이 열려 있을 때 ESC를 누르면 닫기
        if (rulePanel != null &&
            rulePanel.activeSelf &&
            Keyboard.current != null &&
            Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            CloseRulePanel();
        }
    }

    // 게임 방법 창 열기
    public void OpenRulePanel()
    {
        if (rulePanel != null)
        {
            rulePanel.SetActive(true);
        }
    }

    // 게임 방법 창 닫기
    public void CloseRulePanel()
    {
        if (rulePanel != null)
        {
            rulePanel.SetActive(false);
        }
    }

    private void OnDestroy()
    {
        if (ruleButton != null)
        {
            ruleButton.onClick.RemoveListener(OpenRulePanel);
        }
    }
}
