using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 급습 결과 팝업 (2-4 · 2-5 결과 화면).
/// 게임 상태가 결과로 바뀌면 RaidManager의 판정 값을 읽어 띄운다.
/// 표시: N차 급습 결과, 성공/실패(실패 이유), 영업 수익, 급습 보상 또는 약탈, 합계.
/// '영업 계속하기'를 누르면 성공 시 골드 꾸러미를 받고 N+1차 영업, 실패 시 같은 N차 영업으로 돌아간다.
/// 문구와 색은 Inspector에서 바꾼다.
/// </summary>
public class ResultPopup : MonoBehaviour
{
    public static ResultPopup Instance { get; private set; }

    [Header("UI 연결")]
    [Tooltip("팝업 전체 (어두운 배경 포함). 평소에는 꺼 둔다")]
    [SerializeField] private GameObject root;
    [Tooltip("튀어나오는 연출을 줄 창")]
    [SerializeField] private RectTransform window;
    [SerializeField] private Text titleText;
    [SerializeField] private Text outcomeText;
    [SerializeField] private Text reasonText;
    [SerializeField] private Text revenueValue;
    [SerializeField] private Text raidLabel;
    [SerializeField] private Text raidValue;
    [Tooltip("약탈당한 창고 자원 줄. 잃은 게 없거나 성공이면 숨김")]
    [SerializeField] private Text lootDetailText;
    [SerializeField] private Text totalValue;
    [SerializeField] private Text nextText;
    [SerializeField] private Button continueButton;

    [Header("문구 (임시)")]
    [SerializeField] private string titleFormat = "{0}차 급습 결과";
    [SerializeField] private string successText = "방어 성공!";
    [SerializeField] private string failText = "방어 실패...";
    [SerializeField] private string successReason = "경찰을 막아내고 가게를 지켰다";
    [SerializeField] private string arrestedReason = "사장이 체포당했다";
    [SerializeField] private string seizedReason = "판매점을 압수당했다";
    [SerializeField] private string rewardLabel = "급습 보상";
    [SerializeField] private string lootLabel = "약탈당함";
    [SerializeField] private string goldUnit = "골드";
    [SerializeField] private string nextSuccessFormat = "{0}차 영업 시작";
    [SerializeField] private string nextFailFormat = "{0}차 영업 다시 시작";

    [Header("색")]
    [SerializeField] private Color successColor = new Color(0.18f, 0.62f, 0.39f);
    [SerializeField] private Color failColor = new Color(0.85f, 0.3f, 0.25f);
    [SerializeField] private Color plusColor = new Color(0.18f, 0.62f, 0.39f);
    [SerializeField] private Color minusColor = new Color(0.85f, 0.3f, 0.25f);

    [Header("연출")]
    [SerializeField] private float popDuration = 0.2f;
    [SerializeField] private float popStartScale = 0.85f;

    private Coroutine popRoutine;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogWarning("ResultPopup이 씬에 2개 이상 있습니다. 중복을 제거합니다.", this);
            Destroy(this);
            return;
        }
        Instance = this;
        if (root != null) root.SetActive(false);
        if (continueButton != null) continueButton.onClick.AddListener(OnContinue);
    }

    void Start()
    {
        if (GameStateManager.Instance != null) GameStateManager.Instance.StateChanged += OnStateChanged;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
        DebugWorldGui.SetVisible(true);
        if (GameStateManager.Instance != null) GameStateManager.Instance.StateChanged -= OnStateChanged;
    }

    void OnStateChanged(GameState prev, GameState next)
    {
        RaidManager raid = RaidManager.Instance;
        if (next == GameState.Result && raid != null && raid.Outcome != RaidManager.RaidOutcome.None) Show(raid);
        else Hide();
    }

    void Show(RaidManager raid)
    {
        bool success = raid.Outcome == RaidManager.RaidOutcome.Success;
        int round = raid.ResultRound;

        Set(titleText, string.Format(titleFormat, round));
        Set(outcomeText, success ? successText : failText, success ? successColor : failColor);
        Set(reasonText, success ? successReason : raid.Outcome == RaidManager.RaidOutcome.Arrested ? arrestedReason : seizedReason);

        int revenue = raid.ResultRevenue;
        Set(revenueValue, Signed(revenue), revenue > 0 ? plusColor : Color.gray);

        int total;
        if (success)
        {
            Set(raidLabel, rewardLabel);
            Set(raidValue, Signed(raid.RewardAmount), plusColor);
            total = revenue + raid.RewardAmount;
        }
        else
        {
            Set(raidLabel, lootLabel);
            Set(raidValue, Signed(-raid.LootGold), raid.LootGold > 0 ? minusColor : Color.gray);
            total = revenue - raid.LootGold;
        }
        string loot = success ? "" : LootResourceText(raid);
        if (lootDetailText != null)
        {
            lootDetailText.text = loot;
            lootDetailText.gameObject.SetActive(loot.Length > 0);
        }
        Set(totalValue, Signed(total), total > 0 ? plusColor : total < 0 ? minusColor : Color.gray);
        Set(nextText, string.Format(success ? nextSuccessFormat : nextFailFormat, success ? round + 1 : round));

        if (continueButton != null) continueButton.interactable = true;
        if (root != null) root.SetActive(true);
        DebugWorldGui.SetVisible(false); // 월드 라벨(검은 말풍선)이 팝업을 가리지 않게
        if (popRoutine != null) StopCoroutine(popRoutine);
        popRoutine = StartCoroutine(Pop());
    }

    void Hide()
    {
        if (root != null) root.SetActive(false);
        DebugWorldGui.SetVisible(true);
    }

    void OnContinue()
    {
        if (continueButton != null) continueButton.interactable = false;
        if (RaidManager.Instance != null) RaidManager.Instance.ContinueFromResult();
    }

    string Signed(int gold)
    {
        string sign = gold > 0 ? "+" : gold < 0 ? "-" : "";
        return $"{sign}{Mathf.Abs(gold):N0} {goldUnit}";
    }

    /// <summary>잃은 창고 자원만 "마약식물 -3 · 닭고기 -1" 형태로. 없으면 빈 문자열.</summary>
    static string LootResourceText(RaidManager raid)
    {
        string text = "";
        foreach (ResourceType type in ResourceTypeExtensions.All)
        {
            if (!type.IsStored() || raid.LootOf(type) <= 0) continue;
            text += (text.Length > 0 ? " · " : "") + $"{type.DisplayName()} -{raid.LootOf(type):N0}";
        }
        return text;
    }

    IEnumerator Pop()
    {
        if (window == null) yield break;
        LayoutRebuilder.ForceRebuildLayoutImmediate(window);
        float t = 0f;
        while (t < popDuration)
        {
            t += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(t / Mathf.Max(0.01f, popDuration));
            float ease = 1f - (1f - k) * (1f - k);
            window.localScale = Vector3.one * Mathf.LerpUnclamped(popStartScale, 1f, ease);
            yield return null;
        }
        window.localScale = Vector3.one;
    }

    static void Set(Text text, string value)
    {
        if (text != null) text.text = value;
    }

    static void Set(Text text, string value, Color color)
    {
        if (text == null) return;
        text.text = value;
        text.color = color;
    }
}
