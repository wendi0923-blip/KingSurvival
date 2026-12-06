using System;
using UnityEngine;

/// <summary>
/// 판매 게이지. 판매된 치킨 개수를 낮(영업)에만 모은다. 필요량에 도달하면 더 쌓지 않고 Filled를 한 번만 보낸다.
/// 1단계에서는 Filled를 받는 쪽이 없어 화면에 'FULL'만 표시한다 (급습 시작 연결은 2-1).
/// 필요량은 차수(GameStateManager.Day)별 데이터다.
/// </summary>
[DefaultExecutionOrder(-50)]
public class SalesGauge : MonoBehaviour
{
    public static SalesGauge Instance { get; private set; }

    [Header("필요량")]
    [Tooltip("차수별 필요량. [0]=1차. 비었거나 범위 밖이면 아래 공식")]
    [SerializeField] private int[] requiredByRound;
    [SerializeField] private int firstRoundRequired = 10;
    [SerializeField] private int increasePerRound = 5;

    [Header("표시")]
    [SerializeField] private Vector2 barSize = new Vector2(320f, 18f);
    [SerializeField] private float topMargin = 12f;
    [SerializeField] private int fontSize = 18;
    [SerializeField] private Color barColor = new Color(0.9f, 0.3f, 0.25f);

    public int Current { get; private set; }
    public int Required => RequiredFor(GameStateManager.Instance != null ? GameStateManager.Instance.Day : 1);
    public bool IsFull => Current >= Required;

    /// <summary>값이 바뀔 때 (현재, 필요량)</summary>
    public event Action<int, int> Changed;
    /// <summary>필요량에 도달한 순간 한 번</summary>
    public event Action Filled;

    private bool filledNotified;
    private GUIStyle style;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogWarning("SalesGauge가 씬에 2개 이상 있습니다. 중복을 제거합니다.", this);
            Destroy(this);
            return;
        }
        Instance = this;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public int RequiredFor(int round)
    {
        int i = round - 1;
        if (requiredByRound != null && i >= 0 && i < requiredByRound.Length) return Mathf.Max(1, requiredByRound[i]);
        return Mathf.Max(1, firstRoundRequired + increasePerRound * Mathf.Max(0, i));
    }

    public void Add(int count = 1)
    {
        GameStateManager gsm = GameStateManager.Instance;
        if (count <= 0 || IsFull || (gsm != null && gsm.CurrentState != GameState.Day)) return;

        Current = Mathf.Min(Required, Current + count);
        Changed?.Invoke(Current, Required);

        if (IsFull && !filledNotified)
        {
            filledNotified = true;
            Debug.Log($"[판매 게이지] 가득 참 ({Current}/{Required})");
            Filled?.Invoke();
        }
    }

    /// <summary>0으로 되돌린다 (2-5에서 사용).</summary>
    public void ResetGauge()
    {
        Current = 0;
        filledNotified = false;
        Changed?.Invoke(Current, Required);
    }

    void OnGUI()
    {
        if (GameHud.Active) return; // Canvas HUD가 대신 표시
        style ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
        style.fontSize = fontSize;

        float cx = Screen.width * 0.5f;
        float y = topMargin;
        string text = IsFull ? $"판매 게이지 {Current} / {Required}  FULL" : $"판매 게이지 {Current} / {Required}";
        GUI.Label(new Rect(cx - 200f, y, 400f, fontSize + 8f), text, style);
        y += fontSize + 10f;
        DebugWorldGui.Bar(new Vector2(cx, y + barSize.y * 0.5f), barSize, (float)Current / Required, barColor);
    }
}
