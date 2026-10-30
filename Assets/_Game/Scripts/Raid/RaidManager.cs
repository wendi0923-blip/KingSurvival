using Unity.AI.Navigation;
using UnityEngine;

/// <summary>
/// 급습 흐름 (2-1). 판매 게이지 '가득 참'을 받으면 경고(임시 3초) 후 상태를 밤(N차 급습)으로 바꾼다.
/// 밤에 들어가면 판매점 체력을 채우고, 경찰 웨이브를 시작하고, 조명을 바꾸고, 급습 시간을 센다.
/// 밤을 벗어나면(시간 종료 · F1/F3 등 모든 경우) 경찰 생성을 멈추고 경찰 · 투사체를 지우고 조명을 되돌린다.
/// 3분이 지나면 임시로 로그만 찍고 판매 게이지를 0으로 돌린 뒤 영업으로 돌아간다 (2-4에서 승패 판정으로 교체).
/// 경찰 길찾기용 NavMesh는 시작할 때 한 번 굽는다.
/// </summary>
public class RaidManager : MonoBehaviour
{
    public static RaidManager Instance { get; private set; }

    [Header("경고")]
    [SerializeField] private float warningTime = 3f;

    [Header("급습")]
    [Tooltip("급습 시간 (초)")]
    [SerializeField] private float raidDuration = 180f;
    [Tooltip("'N차 급습' 텍스트를 띄우는 시간 (초)")]
    [SerializeField] private float bannerTime = 2f;

    [Header("조명 (임시: 라이트 색 · 밝기만 바꿈)")]
    [Tooltip("비우면 씬의 Directional Light")]
    [SerializeField] private Light raidLight;
    [SerializeField] private float raidIntensity = 0.35f;
    [SerializeField] private Color raidColor = new Color(0.6f, 0.45f, 0.9f);

    [Header("길찾기")]
    [Tooltip("경찰용 NavMesh. 시작할 때 굽는다")]
    [SerializeField] private NavMeshSurface navMeshSurface;
    [SerializeField] private bool buildNavMeshOnStart = true;

    [Header("참조 (비우면 씬에서 찾음)")]
    [SerializeField] private SalesGauge salesGauge;
    [SerializeField] private PoliceSpawner policeSpawner;
    [SerializeField] private SalesShop salesShop;

    [Header("표시")]
    [SerializeField] private int warningFontSize = 48;
    [SerializeField] private int bannerFontSize = 56;
    [SerializeField] private int timerFontSize = 22;
    [Tooltip("남은 시간 표시 y (판매 게이지 아래)")]
    [SerializeField] private float timerTop = 70f;

    public bool IsWarning { get; private set; }
    public float WarningRemaining { get; private set; }
    public bool IsRaiding { get; private set; }
    public float RaidRemaining { get; private set; }

    private float bannerTimer;
    private bool lightSaved;
    private Color savedColor;
    private float savedIntensity;
    private GUIStyle centerStyle;
    private GUIStyle timerStyle;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogWarning("RaidManager가 씬에 2개 이상 있습니다. 중복을 제거합니다.", this);
            Destroy(this);
            return;
        }
        Instance = this;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
        if (salesGauge != null) salesGauge.Filled -= OnGaugeFilled;
        if (GameStateManager.Instance != null) GameStateManager.Instance.StateChanged -= OnStateChanged;
    }

    void Start()
    {
        if (salesGauge == null) salesGauge = SalesGauge.Instance;
        if (policeSpawner == null) policeSpawner = FindFirstObjectByType<PoliceSpawner>();
        if (salesShop == null) salesShop = FindFirstObjectByType<SalesShop>();
        if (raidLight == null) raidLight = FindDirectionalLight();

        if (buildNavMeshOnStart && navMeshSurface != null) navMeshSurface.BuildNavMesh();

        if (salesGauge != null) salesGauge.Filled += OnGaugeFilled;
        if (GameStateManager.Instance != null)
        {
            GameStateManager.Instance.StateChanged += OnStateChanged;
            if (GameStateManager.Instance.CurrentState == GameState.Night) BeginRaid();
        }
    }

    static Light FindDirectionalLight()
    {
        foreach (Light l in FindObjectsByType<Light>(FindObjectsSortMode.None))
            if (l.type == LightType.Directional && l.isActiveAndEnabled) return l;
        return null;
    }

    void OnGaugeFilled()
    {
        GameStateManager gsm = GameStateManager.Instance;
        if (gsm == null || gsm.CurrentState != GameState.Day || IsWarning) return;

        IsWarning = true;
        WarningRemaining = warningTime;
    }

    void OnStateChanged(GameState prev, GameState next)
    {
        if (next != GameState.Day) IsWarning = false;
        if (next == GameState.Night) BeginRaid();
        else if (prev == GameState.Night) EndRaid();
    }

    void Update()
    {
        GameStateManager gsm = GameStateManager.Instance;
        if (gsm == null) return;

        if (IsWarning)
        {
            WarningRemaining -= Time.deltaTime;
            if (WarningRemaining <= 0f)
            {
                IsWarning = false;
                gsm.SetState(GameState.Night);
            }
        }

        if (bannerTimer > 0f) bannerTimer -= Time.deltaTime;

        if (IsRaiding)
        {
            RaidRemaining = Mathf.Max(0f, RaidRemaining - Time.deltaTime);
            if (RaidRemaining <= 0f) OnRaidTimeUp(gsm);
        }
    }

    void BeginRaid()
    {
        GameStateManager gsm = GameStateManager.Instance;
        IsWarning = false;
        IsRaiding = true;
        RaidRemaining = raidDuration;
        bannerTimer = bannerTime;

        if (salesShop != null) salesShop.ResetHealth();
        if (policeSpawner != null) policeSpawner.StartWave(gsm != null ? gsm.Day : 1);
        DarkenLight();

        Debug.Log($"[급습] {(gsm != null ? gsm.Day : 1)}차 급습 시작 ({raidDuration:0}초)");
    }

    void EndRaid()
    {
        IsRaiding = false;
        bannerTimer = 0f;

        if (policeSpawner != null)
        {
            policeSpawner.StopWave();
            policeSpawner.ClearAll();
        }
        ChickenProjectile.ClearAll();
        RestoreLight();
    }

    /// <summary>임시: 승패 판정 없이 영업으로 돌아간다 (2-4에서 교체).</summary>
    void OnRaidTimeUp(GameStateManager gsm)
    {
        Debug.Log($"[급습] {gsm.Day}차 급습 3분 경과. (임시) 판정 없이 영업으로 돌아갑니다. 판매 게이지 0으로 초기화.");
        if (salesGauge != null) salesGauge.ResetGauge();
        gsm.SetState(GameState.Day);
    }

    void DarkenLight()
    {
        if (raidLight == null || lightSaved) return;

        savedColor = raidLight.color;
        savedIntensity = raidLight.intensity;
        lightSaved = true;
        raidLight.color = raidColor;
        raidLight.intensity = raidIntensity;
    }

    void RestoreLight()
    {
        if (raidLight == null || !lightSaved) return;

        raidLight.color = savedColor;
        raidLight.intensity = savedIntensity;
        lightSaved = false;
    }

    void OnGUI()
    {
        GameStateManager gsm = GameStateManager.Instance;
        if (gsm == null) return;

        centerStyle ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };

        if (IsWarning)
        {
            centerStyle.fontSize = warningFontSize;
            centerStyle.normal.textColor = new Color(1f, 0.3f, 0.25f);
            string text = $"경찰 출동!\n{Mathf.CeilToInt(WarningRemaining)}";
            GUI.Label(new Rect(0f, Screen.height * 0.3f, Screen.width, warningFontSize * 3f), text, centerStyle);
        }

        if (!IsRaiding) return;

        if (bannerTimer > 0f)
        {
            centerStyle.fontSize = bannerFontSize;
            centerStyle.normal.textColor = new Color(0.55f, 0.75f, 1f);
            GUI.Label(new Rect(0f, Screen.height * 0.3f, Screen.width, bannerFontSize * 2f), $"{gsm.Day}차 급습", centerStyle);
        }

        timerStyle ??= new GUIStyle(GUI.skin.box) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
        timerStyle.fontSize = timerFontSize;
        int sec = Mathf.CeilToInt(RaidRemaining);
        string timer = $"{gsm.Day}차 급습  남은 시간 {sec / 60}:{sec % 60:00}";
        Vector2 size = timerStyle.CalcSize(new GUIContent(timer)) + new Vector2(16f, 6f);
        GUI.Box(new Rect((Screen.width - size.x) * 0.5f, timerTop, size.x, size.y), timer, timerStyle);
    }
}
