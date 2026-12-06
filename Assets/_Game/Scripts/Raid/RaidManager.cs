using Unity.AI.Navigation;
using UnityEngine;

/// <summary>
/// 급습 흐름 (2-1 · 2-4 · 2-5). 판매 게이지 '가득 참'을 받으면 경고(임시 3초) 후 상태를 밤(N차 급습)으로 바꾼다.
/// 밤에 들어가면 판매점 체력을 채우고, 경찰 웨이브를 시작하고, 조명을 바꾸고, 급습 시간을 센다.
/// 판정: 급습 시간(임시 1분)을 버티거나 이번 웨이브 경찰을 모두 잡으면 성공, 사장 체포 또는 판매점 체력 0(압수)이면 실패. 판정 즉시 결과 상태로 바꾼다.
/// 밤을 벗어나면(판정 · F1/F3 등 모든 경우) 경찰 생성을 멈추고 경찰 · 투사체를 지운다. 조명은 영업으로 돌아갈 때 되돌린다.
/// 실패: 소지금 · 창고 원재료를 각각 무작위 비율만큼 약탈, 판매 게이지 0, 계속을 누르면 같은 N차 영업.
/// 성공: 골드 꾸러미 수령 후 계속을 누르면 N+1차 영업, 판매 게이지 0(다음 필요량).
/// 경찰 길찾기용 NavMesh는 시작할 때 한 번 굽는다.
/// 결과 화면은 ResultPopup(uGUI)이 그린다. ResultPopup이 씬에 없을 때만 임시 OnGUI 결과 화면을 쓴다.
/// 영업 수익(판매 골드)은 결과 화면 표시용으로 결과 후 영업이 다시 시작될 때부터 센다.
/// </summary>
public class RaidManager : MonoBehaviour
{
    public enum RaidOutcome
    {
        None,
        Success,
        Arrested,
        Seized
    }

    public static RaidManager Instance { get; private set; }

    [Header("경고")]
    [SerializeField] private float warningTime = 3f;

    [Header("급습")]
    [Tooltip("급습 시간 (초)")]
    [SerializeField] private float raidDuration = 60f;
    [Tooltip("켜면 이번 웨이브 경찰이 다 나온 뒤 모두 잡혔을 때 바로 성공으로 끝낸다")]
    [SerializeField] private bool endWhenAllPoliceDown = true;
    [Tooltip("'N차 급습' 텍스트를 띄우는 시간 (초)")]
    [SerializeField] private float bannerTime = 2f;

    [Header("실패: 약탈 (2-4)")]
    [Tooltip("약탈 비율 최소 (%). 소지금 · 창고 자원 종류마다 따로 뽑는다")]
    [SerializeField] private float lootPercentMin = 5f;
    [Tooltip("약탈 비율 최대 (%)")]
    [SerializeField] private float lootPercentMax = 7f;

    [Header("성공: 골드 꾸러미 (2-5)")]
    [Tooltip("차수별 골드. [0]=1차. 비었거나 범위 밖이면 아래 공식")]
    [SerializeField] private int[] rewardByRound;
    [SerializeField] private int firstRoundReward = 150;
    [SerializeField] private int rewardIncreasePerRound = 50;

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
    [SerializeField] private LordHealth lordHealth;
    [SerializeField] private Wallet wallet;
    [SerializeField] private Storehouse storehouse;

    [Header("표시")]
    [SerializeField] private int warningFontSize = 48;
    [SerializeField] private int bannerFontSize = 56;
    [SerializeField] private int timerFontSize = 22;
    [Tooltip("남은 시간 표시 y (판매 게이지 아래)")]
    [SerializeField] private float timerTop = 70f;
    [SerializeField] private int resultFontSize = 26;
    [SerializeField] private Vector2 resultSize = new Vector2(520f, 300f);

    public bool IsWarning { get; private set; }
    public float WarningRemaining { get; private set; }
    public bool IsRaiding { get; private set; }
    public float RaidRemaining { get; private set; }
    /// <summary>마지막 판정. 영업으로 돌아가면 None</summary>
    public RaidOutcome Outcome { get; private set; }

    // 결과 화면(ResultPopup)용 읽기 전용 값
    public int ResultRound => resultRound;
    public int RewardAmount => rewardAmount;
    public bool RewardClaimed => rewardClaimed;
    public int LootGold => lootGold;
    public int LootOf(ResourceType type) => lootResources[(int)type];
    /// <summary>이번 영업(마지막 결과 이후) 판매로 번 골드</summary>
    public int RoundRevenue => roundRevenue;
    /// <summary>결과 화면에 그대로 남는 이번 영업 수익 (판정 시점 값)</summary>
    public int ResultRevenue => resultRevenue;

    private float bannerTimer;
    private bool lightSaved;
    private Color savedColor;
    private float savedIntensity;
    private GUIStyle centerStyle;
    private GUIStyle timerStyle;
    private GUIStyle resultStyle;
    private GUIStyle buttonStyle;

    // 결과 화면용
    private int resultRound;
    private int rewardAmount;
    private bool rewardClaimed;
    private int lootGold;
    private readonly int[] lootResources = new int[ResourceTypeExtensions.Count];
    private int roundRevenue;
    private int resultRevenue;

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
        if (salesShop != null) salesShop.Sold -= OnSold;
        if (GameStateManager.Instance != null) GameStateManager.Instance.StateChanged -= OnStateChanged;
    }

    void Start()
    {
        if (salesGauge == null) salesGauge = SalesGauge.Instance;
        if (policeSpawner == null) policeSpawner = FindFirstObjectByType<PoliceSpawner>();
        if (salesShop == null) salesShop = FindFirstObjectByType<SalesShop>();
        if (lordHealth == null) lordHealth = FindFirstObjectByType<LordHealth>();
        if (wallet == null) wallet = Wallet.Instance;
        if (storehouse == null) storehouse = Storehouse.Instance;
        if (raidLight == null) raidLight = FindDirectionalLight();

        if (buildNavMeshOnStart && navMeshSurface != null) navMeshSurface.BuildNavMesh();

        if (salesGauge != null) salesGauge.Filled += OnGaugeFilled;
        if (salesShop != null) salesShop.Sold += OnSold;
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

    public int RewardFor(int round)
    {
        int i = round - 1;
        if (rewardByRound != null && i >= 0 && i < rewardByRound.Length) return Mathf.Max(0, rewardByRound[i]);
        return Mathf.Max(0, firstRoundReward + rewardIncreasePerRound * Mathf.Max(0, i));
    }

    void OnSold()
    {
        if (salesShop != null) roundRevenue += salesShop.CurrentLevel.pricePerChicken;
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

        // 영업 복귀: 조명 · 판매점 체력 되돌림 (사장 체포 해제 · 체력은 LordHealth가 직접)
        if (next == GameState.Day)
        {
            if (prev == GameState.Result) roundRevenue = 0;
            Outcome = RaidOutcome.None;
            RestoreLight();
            if (salesShop != null) salesShop.ResetHealth();
        }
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

        if (!IsRaiding) return;

        RaidRemaining = Mathf.Max(0f, RaidRemaining - Time.deltaTime);
        if (lordHealth != null && lordHealth.IsArrested) Judge(gsm, RaidOutcome.Arrested);
        else if (salesShop != null && salesShop.Health <= 0) Judge(gsm, RaidOutcome.Seized);
        else if (RaidRemaining <= 0f || (endWhenAllPoliceDown && AllPoliceDown())) Judge(gsm, RaidOutcome.Success);
    }

    /// <summary>이번 웨이브를 다 만들었고 살아 있는 경찰이 없다.</summary>
    bool AllPoliceDown()
    {
        return policeSpawner != null && policeSpawner.TotalCount > 0 && policeSpawner.IsSpawningDone
            && policeSpawner.SpawnedCount >= policeSpawner.TotalCount && policeSpawner.AliveCount == 0;
    }

    void BeginRaid()
    {
        GameStateManager gsm = GameStateManager.Instance;
        IsWarning = false;
        IsRaiding = true;
        Outcome = RaidOutcome.None;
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
    }

    /// <summary>승패 판정 (2-4). 결과를 정리하고 바로 결과 상태로 바꾼다.</summary>
    void Judge(GameStateManager gsm, RaidOutcome outcome)
    {
        IsRaiding = false;
        Outcome = outcome;
        resultRound = gsm.Day;
        resultRevenue = roundRevenue;

        if (outcome == RaidOutcome.Success)
        {
            rewardAmount = RewardFor(resultRound);
            rewardClaimed = false;
            Debug.Log($"[급습] {resultRound}차 급습 방어 성공. 골드 꾸러미 {rewardAmount}");
        }
        else
        {
            Plunder();
            if (salesGauge != null) salesGauge.ResetGauge();
            Debug.Log($"[급습] {resultRound}차 급습 방어 실패 ({ReasonText(outcome)}). {LootText()}");
        }

        gsm.SetState(GameState.Result);
    }

    /// <summary>소지금과 창고 원재료 각각 무작위 비율만큼 잃는다. 소수점은 버린다.</summary>
    void Plunder()
    {
        lootGold = 0;
        System.Array.Clear(lootResources, 0, lootResources.Length);

        if (wallet != null) lootGold = wallet.TakeUpTo(LootAmount(wallet.Gold));
        if (storehouse == null) return;

        foreach (ResourceType type in ResourceTypeExtensions.All)
            if (type.IsStored()) lootResources[(int)type] = storehouse.TakeUpTo(type, LootAmount(storehouse.Get(type)));
    }

    int LootAmount(int have)
    {
        float min = Mathf.Min(lootPercentMin, lootPercentMax);
        float max = Mathf.Max(lootPercentMin, lootPercentMax);
        return Mathf.FloorToInt(have * Random.Range(min, max) / 100f);
    }

    void ClaimReward()
    {
        if (rewardClaimed) return;
        rewardClaimed = true;
        if (wallet != null) wallet.Add(rewardAmount);
    }

    /// <summary>결과 화면 '영업 계속하기'. 성공이면 골드 꾸러미를 받고 N+1차, 실패면 같은 N차 영업으로.</summary>
    public void ContinueFromResult()
    {
        GameStateManager gsm = GameStateManager.Instance;
        if (gsm == null || gsm.CurrentState != GameState.Result || Outcome == RaidOutcome.None) return;
        if (Outcome == RaidOutcome.Success) ClaimReward();
        Continue();
    }

    /// <summary>테스트용 (F3): 지금 바로 판정해서 결과 화면을 띄운다. 이미 결과 상태면 무시.</summary>
    public void DebugForceResult(RaidOutcome outcome)
    {
        GameStateManager gsm = GameStateManager.Instance;
        if (gsm == null || outcome == RaidOutcome.None || gsm.CurrentState == GameState.Result) return;
        IsWarning = false;
        Judge(gsm, outcome);
    }

    /// <summary>결과 화면 '계속'. 성공이면 N+1차, 실패면 같은 N차 영업으로.</summary>
    void Continue()
    {
        GameStateManager gsm = GameStateManager.Instance;
        if (gsm == null) return;

        if (Outcome == RaidOutcome.Success)
        {
            gsm.AdvanceDay();
            if (salesGauge != null) salesGauge.ResetGauge(); // 다음 차수 필요량으로
            Debug.Log($"[급습] {gsm.Day}차 영업 시작");
        }
        gsm.SetState(GameState.Day);
    }

    static string ReasonText(RaidOutcome outcome) => outcome switch
    {
        RaidOutcome.Arrested => "체포",
        RaidOutcome.Seized => "압수",
        _ => ""
    };

    string LootText()
    {
        string text = $"약탈: 골드 {lootGold}";
        foreach (ResourceType type in ResourceTypeExtensions.All)
            if (type.IsStored()) text += $", {type.DisplayName()} {lootResources[(int)type]}";
        return text;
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

        if (IsWarning && !GameHud.Active) // Canvas HUD가 있으면 HUD가 표시
        {
            centerStyle.fontSize = warningFontSize;
            centerStyle.normal.textColor = new Color(1f, 0.3f, 0.25f);
            string text = $"경찰 출동!\n{Mathf.CeilToInt(WarningRemaining)}";
            GUI.Label(new Rect(0f, Screen.height * 0.3f, Screen.width, warningFontSize * 3f), text, centerStyle);
        }

        if (gsm.CurrentState == GameState.Result && Outcome != RaidOutcome.None)
        {
            if (ResultPopup.Instance == null) DrawResult(); // 팝업이 없을 때만 임시 결과 화면
            return;
        }

        if (!IsRaiding || GameHud.Active) return;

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

    /// <summary>임시 결과 화면 (2-4 · 2-5).</summary>
    void DrawResult()
    {
        resultStyle ??= new GUIStyle(GUI.skin.box) { alignment = TextAnchor.UpperCenter, wordWrap = true };
        buttonStyle ??= new GUIStyle(GUI.skin.button);
        resultStyle.fontSize = resultFontSize;
        buttonStyle.fontSize = resultFontSize;

        bool success = Outcome == RaidOutcome.Success;
        string text;
        if (success)
        {
            text = $"\n{resultRound}차 급습 방어 성공\n\n골드 꾸러미 {rewardAmount}골드";
            if (rewardClaimed) text += " 수령 완료";
        }
        else
        {
            text = $"\n{resultRound}차 급습 방어 실패\n\n이유: {ReasonText(Outcome)}\n{LootText()}";
        }

        Rect box = new Rect((Screen.width - resultSize.x) * 0.5f, (Screen.height - resultSize.y) * 0.5f, resultSize.x, resultSize.y);
        GUI.Box(box, text, resultStyle);

        float buttonHeight = resultFontSize + 20f;
        Rect button = new Rect(box.x + box.width * 0.25f, box.yMax - buttonHeight - 16f, box.width * 0.5f, buttonHeight);
        if (success && !rewardClaimed)
        {
            if (GUI.Button(button, "수령", buttonStyle)) ClaimReward();
        }
        else if (GUI.Button(button, success ? $"계속 ({resultRound + 1}차 영업)" : $"계속 ({resultRound}차 영업)", buttonStyle))
        {
            Continue();
        }
    }
}
