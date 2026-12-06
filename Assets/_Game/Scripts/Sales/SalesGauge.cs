
using System;
using UnityEngine;
using TMPro;

[DefaultExecutionOrder(-50)]
public class SalesGauge : MonoBehaviour
{
    public static SalesGauge Instance { get; private set; }

    [Header("필요량")]
    [SerializeField] private int[] requiredByRound;
    [SerializeField] private int firstRoundRequired = 10;
    [SerializeField] private int increasePerRound = 5;

    [Header("표시")]
    [SerializeField] private Vector2 barSize = new Vector2(320f, 18f);

    [Tooltip("화면 위쪽에서 떨어진 거리. 값을 높이면 아래로 내려간다.")]
    [SerializeField] private float topMargin = 42f;

    [SerializeField] private int fontSize = 24;
    [SerializeField] private TMP_FontAsset labelFont;
    [SerializeField] private Color barColor = new Color(0.9f, 0.3f, 0.25f);

    [Tooltip("글씨와 게이지 사이 간격")]
    [SerializeField] private float textBarGap = 4f;

    public int Current { get; private set; }

    public int Required =>
        RequiredFor(
            GameStateManager.Instance != null
                ? GameStateManager.Instance.Day
                : 1
        );

    public bool IsFull => Current >= Required;

    public event Action<int, int> Changed;
    public event Action Filled;

    private bool filledNotified;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogWarning(
                "SalesGauge가 씬에 2개 이상 있습니다. 중복을 제거합니다.",
                this
            );

            Destroy(this);
            return;
        }

        Instance = this;
    }

    void OnDestroy()
    {
        DebugWorldGui.Remove(this);

        if (Instance == this)
            Instance = null;
    }

    public int RequiredFor(int round)
    {
        int i = round - 1;

        if (requiredByRound != null &&
            i >= 0 &&
            i < requiredByRound.Length)
        {
            return Mathf.Max(1, requiredByRound[i]);
        }

        return Mathf.Max(
            1,
            firstRoundRequired + increasePerRound * Mathf.Max(0, i)
        );
    }

    public void Add(int count = 1)
    {
        GameStateManager gsm = GameStateManager.Instance;

        if (count <= 0 ||
            IsFull ||
            (gsm != null && gsm.CurrentState != GameState.Day))
        {
            return;
        }

        Current = Mathf.Min(Required, Current + count);

        Changed?.Invoke(Current, Required);

        if (IsFull && !filledNotified)
        {
            filledNotified = true;

            Debug.Log($"[판매 게이지] 가득 참 ({Current}/{Required})");

            Filled?.Invoke();
        }
    }

    public void ResetGauge()
    {
        Current = 0;
        filledNotified = false;

        Changed?.Invoke(Current, Required);
    }

    void OnGUI()
    {
        if (GameHud.Active) // Canvas HUD가 대신 표시
        {
            DebugWorldGui.Hide(this);
            return;
        }

        float cx = Screen.width * 0.5f;

        string text = IsFull
            ? $"판매 게이지 {Current} / {Required}  FULL"
            : $"판매 게이지 {Current} / {Required}";

        // 글씨 중심 위치
        float textCenterY = topMargin + fontSize * 0.5f;

        DebugWorldGui.ScreenLabel(
            this,
            new Vector2(cx, textCenterY),
            text,
            labelFont,
            fontSize
        );

        // 글씨 바로 아래 게이지
        float barCenterY =
            topMargin + fontSize + textBarGap + barSize.y * 0.5f;

        DebugWorldGui.Bar(
            new Vector2(cx, barCenterY),
            barSize,
            Required > 0 ? (float)Current / Required : 0f,
            barColor
        );
    }

    void OnDisable()
    {
        DebugWorldGui.Hide(this);
    }
}
