using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 임시 디버그 표시: 화면 왼쪽 위에 상태/N차, 소지금, 등짐, 창고, 판매 게이지, 사장·판매점 체력을 OnGUI로 보여주고,
/// 키로 상태를 강제로 바꾸거나 골드를 더한다. F3은 결과 화면 테스트(성공, Shift+F3 실패)다. 6단계 HUD가 생기면 교체한다. N차는 바꾸지 않는다.
/// 화면 표기는 낮=영업, 밤=N차 급습이다 (내부 상태 이름은 그대로).
/// </summary>
public class DebugStateHud : MonoBehaviour
{
    [SerializeField] private Key dayKey = Key.F1;
    [SerializeField] private Key nightKey = Key.F2;
    [SerializeField] private Key resultKey = Key.F3;
    [Tooltip("테스트용 골드 추가 키")]
    [SerializeField] private Key addGoldKey = Key.F4;
    [SerializeField] private int debugGoldAmount = 100;
    [SerializeField] private Vector2 screenPosition = new Vector2(10f, 10f);
    [SerializeField] private int fontSize = 22;
    [Tooltip("등짐 표시용. 비우면 씬에서 찾음")]
    [SerializeField] private Backpack backpack;
    [Tooltip("창고 표시용. 비우면 Storehouse.Instance")]
    [SerializeField] private Storehouse storehouse;
    [Tooltip("소지금 표시용. 비우면 Wallet.Instance")]
    [SerializeField] private Wallet wallet;
    [Tooltip("판매 게이지 표시용. 비우면 SalesGauge.Instance")]
    [SerializeField] private SalesGauge salesGauge;
    [Tooltip("사장 체력 표시용. 비우면 씬에서 찾음")]
    [SerializeField] private LordHealth lordHealth;
    [Tooltip("판매점 체력 표시용. 비우면 씬에서 찾음")]
    [SerializeField] private SalesShop salesShop;
    [Tooltip("지정하면 OnGUI 대신 이 UI 텍스트(왼쪽 위 임시 패널)에 표시")]
    [SerializeField] private UnityEngine.UI.Text panelText;

    private GUIStyle style;

    void Start()
    {
        if (backpack == null) backpack = FindFirstObjectByType<Backpack>();
        if (storehouse == null) storehouse = Storehouse.Instance;
        if (wallet == null) wallet = Wallet.Instance;
        if (salesGauge == null) salesGauge = SalesGauge.Instance;
        if (lordHealth == null) lordHealth = FindFirstObjectByType<LordHealth>();
        if (salesShop == null) salesShop = FindFirstObjectByType<SalesShop>();

        if (GameStateManager.Instance != null)
            GameStateManager.Instance.StateChanged += OnStateChanged;
    }

    void OnDestroy()
    {
        if (GameStateManager.Instance != null)
            GameStateManager.Instance.StateChanged -= OnStateChanged;
    }

    void Update()
    {
        Keyboard kb = Keyboard.current;
        GameStateManager gsm = GameStateManager.Instance;
        if (kb == null || gsm == null) return;

        if (kb[dayKey].wasPressedThisFrame) gsm.SetState(GameState.Day);
        else if (kb[nightKey].wasPressedThisFrame) gsm.SetState(GameState.Night);
        else if (kb[resultKey].wasPressedThisFrame) ForceResult(kb.shiftKey.isPressed);

        if (kb[addGoldKey].wasPressedThisFrame && wallet != null) wallet.Add(debugGoldAmount);
    }

    /// <summary>F3: 성공 결과, Shift+F3: 실패(체포) 결과. RaidManager가 없으면 상태만 바꾼다.</summary>
    void ForceResult(bool fail)
    {
        if (RaidManager.Instance != null)
            RaidManager.Instance.DebugForceResult(fail ? RaidManager.RaidOutcome.Arrested : RaidManager.RaidOutcome.Success);
        else
            GameStateManager.Instance.SetState(GameState.Result);
    }

    void OnStateChanged(GameState prev, GameState next)
    {
        Debug.Log($"[GameState] {StateName(prev)} → {StateName(next)} ({GameStateManager.Instance.Day}차)");
    }

    void LateUpdate()
    {
        if (panelText != null && GameStateManager.Instance != null) panelText.text = BuildText();
    }

    void OnGUI()
    {
        if (panelText != null || GameStateManager.Instance == null) return;

        style ??= new GUIStyle(GUI.skin.box) { alignment = TextAnchor.UpperLeft };
        style.fontSize = fontSize;

        string text = BuildText();
        Vector2 size = style.CalcSize(new GUIContent(text));
        GUI.Box(new Rect(screenPosition, size + new Vector2(10f, 6f)), text, style);
    }

    string BuildText()
    {
        GameStateManager gsm = GameStateManager.Instance;
        string text = $"상태: {StateName(gsm.CurrentState)}\n차수: {gsm.Day}차";
        if (wallet != null) text += $"\n골드: {wallet.Gold}";
        if (backpack != null) text += "\n등짐: " + ResourceLine(false, t => $"{backpack.Get(t)}/{backpack.Capacity(t)}");
        if (storehouse != null) text += "\n창고: " + ResourceLine(true, t => $"{storehouse.Get(t)}/{storehouse.Capacity(t)}");
        if (salesGauge != null) text += $"\n판매 게이지: {salesGauge.Current}/{salesGauge.Required}" + (salesGauge.IsFull ? " FULL" : "");
        if (lordHealth != null) text += $"\n사장 체력: {lordHealth.Health}/{lordHealth.MaxHealth}" + (lordHealth.IsArrested ? " 체포" : "");
        if (salesShop != null) text += $"\n판매점 체력: {salesShop.Health}/{salesShop.MaxHealth}";
        text += $"\n[{dayKey} 영업 / {nightKey} 급습 / {resultKey} 결과(Shift: 실패) / {addGoldKey} 골드+{debugGoldAmount}]";
        return text;
    }

    static string ResourceLine(bool storedOnly, System.Func<ResourceType, string> value)
    {
        string line = "";
        foreach (ResourceType type in ResourceTypeExtensions.All)
        {
            if (storedOnly && !type.IsStored()) continue;
            line += (line.Length > 0 ? " · " : "") + $"{type.DisplayName()} {value(type)}";
        }
        return line;
    }

    static string StateName(GameState state) => state switch
    {
        GameState.Day => "영업",
        GameState.Night => $"{(GameStateManager.Instance != null ? GameStateManager.Instance.Day : 1)}차 급습",
        GameState.Result => "결과",
        _ => state.ToString()
    };
}
