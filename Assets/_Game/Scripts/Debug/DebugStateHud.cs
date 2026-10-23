using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 임시 디버그 표시: 화면 왼쪽 위에 상태/N일차를 OnGUI로 보여주고, 키로 상태를 강제로 바꾼다.
/// 6단계 HUD가 생기면 교체한다. N일차는 바꾸지 않는다.
/// </summary>
public class DebugStateHud : MonoBehaviour
{
    [SerializeField] private Key dayKey = Key.F1;
    [SerializeField] private Key nightKey = Key.F2;
    [SerializeField] private Key resultKey = Key.F3;
    [SerializeField] private Vector2 screenPosition = new Vector2(10f, 10f);
    [SerializeField] private int fontSize = 22;
    [Tooltip("목재 보유량 표시용. 비우면 씬에서 찾음")]
    [SerializeField] private WoodCarrier woodCarrier;

    private GUIStyle style;

    void Start()
    {
        if (woodCarrier == null) woodCarrier = FindFirstObjectByType<WoodCarrier>();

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
        else if (kb[resultKey].wasPressedThisFrame) gsm.SetState(GameState.Result);
    }

    void OnStateChanged(GameState prev, GameState next)
    {
        Debug.Log($"[GameState] {StateName(prev)} → {StateName(next)} ({GameStateManager.Instance.Day}일차)");
    }

    void OnGUI()
    {
        GameStateManager gsm = GameStateManager.Instance;
        if (gsm == null) return;

        style ??= new GUIStyle(GUI.skin.box) { alignment = TextAnchor.UpperLeft };
        style.fontSize = fontSize;

        string text = $"상태: {StateName(gsm.CurrentState)}\nN일차: {gsm.Day}일차";
        if (woodCarrier != null) text += $"\n목재: {woodCarrier.Amount} / {woodCarrier.MaxAmount}";
        text += $"\n[{dayKey} 낮 / {nightKey} 밤 / {resultKey} 결과]";
        Vector2 size = style.CalcSize(new GUIContent(text));
        GUI.Box(new Rect(screenPosition, size + new Vector2(10f, 6f)), text, style);
    }

    static string StateName(GameState state) => state switch
    {
        GameState.Day => "낮",
        GameState.Night => "밤",
        GameState.Result => "결과",
        _ => state.ToString()
    };
}
