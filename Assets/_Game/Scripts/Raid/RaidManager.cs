
using Unity.AI.Navigation;
using UnityEngine;
using TMPro;

/// <summary>
/// 급습 흐름 (2-1 · 2-4 · 2-5).
/// 판매 게이지가 가득 차면 경고 후 밤 상태로 전환한다.
/// 급습 시간, 경찰 웨이브, 조명, 승패 판정을 관리한다.
/// 결과 화면은 ResultPopup이 담당하며, 없을 때만 임시 OnGUI 결과 화면을 쓴다.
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
    [Tooltip("약탈 비율 최소 (%)")]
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

    [Header("폰트")]
    [SerializeField] private TMP_FontAsset warningFont;
    [SerializeField] private TMP_FontAsset bannerFont;
    [SerializeField] private TMP_FontAsset timerFont;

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

    /// <summary>결과 화면에 그대로 남는 이번 영업 수익</summary>
    public int ResultRevenue => resultRevenue;

    private float bannerTimer;

    private bool lightSaved;
    private Color savedColor;
    private float savedIntensity;

    private GUIStyle resultStyle;
    private GUIStyle buttonStyle;

    // 화면 라벨 고유 키
    private const int WarningLabelKey = 1001;
    private const int BannerLabelKey = 1002;
    private const int TimerLabelKey = 1003;

    // 결과 화면용
    private int resultRound;
    private int rewardAmount;
    private bool rewardClaimed;
    private int lootGold;
    private readonly int[] lootResources =
        new int[ResourceTypeExtensions.Count];

    private int roundRevenue;
    private int resultRevenue;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogWarning(
                "RaidManager가 씬에 2개 이상 있습니다. 중복을 제거합니다.",
                this
            );

            Destroy(this);
            return;
        }

        Instance = this;
    }

    void OnDestroy()
    {
        DebugWorldGui.RemoveAll(this);

        if (Instance == this)
            Instance = null;

        if (salesGauge != null)
            salesGauge.Filled -= OnGaugeFilled;

        if (salesShop != null)
            salesShop.Sold -= OnSold;

        if (GameStateManager.Instance != null)
            GameStateManager.Instance.StateChanged -= OnStateChanged;
    }

    void OnDisable()
    {
        DebugWorldGui.RemoveAll(this);
    }

    void Start()
    {
        if (salesGauge == null)
            salesGauge = SalesGauge.Instance;

        if (policeSpawner == null)
            policeSpawner = FindFirstObjectByType<PoliceSpawner>();

        if (salesShop == null)
            salesShop = FindFirstObjectByType<SalesShop>();

        if (lordHealth == null)
            lordHealth = FindFirstObjectByType<LordHealth>();

        if (wallet == null)
            wallet = Wallet.Instance;

        if (storehouse == null)
            storehouse = Storehouse.Instance;

        if (raidLight == null)
            raidLight = FindDirectionalLight();

        if (buildNavMeshOnStart && navMeshSurface != null)
            navMeshSurface.BuildNavMesh();

        if (salesGauge != null)
            salesGauge.Filled += OnGaugeFilled;

        if (salesShop != null)
            salesShop.Sold += OnSold;

        if (GameStateManager.Instance != null)
        {
            GameStateManager.Instance.StateChanged += OnStateChanged;

            if (GameStateManager.Instance.CurrentState == GameState.Night)
                BeginRaid();
        }
    }

    static Light FindDirectionalLight()
    {
        foreach (Light l in FindObjectsByType<Light>(
            FindObjectsSortMode.None))
        {
            if (l.type == LightType.Directional && l.isActiveAndEnabled)
                return l;
        }

        return null;
    }

    public int RewardFor(int round)
    {
        int i = round - 1;

        if (rewardByRound != null &&
            i >= 0 &&
            i < rewardByRound.Length)
        {
            return Mathf.Max(0, rewardByRound[i]);
        }

        return Mathf.Max(
            0,
            firstRoundReward + rewardIncreasePerRound * Mathf.Max(0, i)
        );
    }

    void OnSold()
    {
        if (salesShop != null)
            roundRevenue += salesShop.CurrentLevel.pricePerChicken;
    }

    void OnGaugeFilled()
    {
        GameStateManager gsm = GameStateManager.Instance;

        if (gsm == null ||
            gsm.CurrentState != GameState.Day ||
            IsWarning)
        {
            return;
        }

        IsWarning = true;
        WarningRemaining = warningTime;
    }

    void OnStateChanged(GameState prev, GameState next)
    {
        if (next != GameState.Day)
            IsWarning = false;

        if (next == GameState.Night)
            BeginRaid();
        else if (prev == GameState.Night)
            EndRaid();

        // 영업 복귀
        if (next == GameState.Day)
        {
            if (prev == GameState.Result)
                roundRevenue = 0;

            Outcome = RaidOutcome.None;

            RestoreLight();

            if (salesShop != null)
                salesShop.ResetHealth();
        }
    }

    void Update()
    {
        GameStateManager gsm = GameStateManager.Instance;

        if (gsm == null)
            return;

        if (IsWarning)
        {
            WarningRemaining -= Time.deltaTime;

            if (WarningRemaining <= 0f)
            {
                IsWarning = false;
                gsm.SetState(GameState.Night);
            }
        }

        if (bannerTimer > 0f)
            bannerTimer -= Time.deltaTime;

        if (!IsRaiding)
            return;

        RaidRemaining = Mathf.Max(
            0f,
            RaidRemaining - Time.deltaTime
        );

        if (lordHealth != null && lordHealth.IsArrested)
        {
            Judge(gsm, RaidOutcome.Arrested);
        }
        else if (salesShop != null && salesShop.Health <= 0)
        {
            Judge(gsm, RaidOutcome.Seized);
        }
        else if (RaidRemaining <= 0f || (endWhenAllPoliceDown && AllPoliceDown()))
        {
            Judge(gsm, RaidOutcome.Success);
        }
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

        if (salesShop != null)
            salesShop.ResetHealth();

        if (policeSpawner != null)
            policeSpawner.StartWave(gsm != null ? gsm.Day : 1);

        DarkenLight();

        Debug.Log(
            $"[급습] {(gsm != null ? gsm.Day : 1)}차 급습 시작 ({raidDuration:0}초)"
        );
    }

    void EndRaid()
    {
        IsRaiding = false;
        bannerTimer = 0f;

        DebugWorldGui.Hide(this, BannerLabelKey);
        DebugWorldGui.Hide(this, TimerLabelKey);

        if (policeSpawner != null)
        {
            policeSpawner.StopWave();
            policeSpawner.ClearAll();
        }

        ChickenProjectile.ClearAll();
    }

    /// <summary>승패 판정.</summary>
    void Judge(GameStateManager gsm, RaidOutcome outcome)
    {
        IsRaiding = false;
        Outcome = outcome;

        resultRound = gsm.Day;
        resultRevenue = roundRevenue;

        DebugWorldGui.Hide(this, BannerLabelKey);
        DebugWorldGui.Hide(this, TimerLabelKey);
        DebugWorldGui.Hide(this, WarningLabelKey);

        if (outcome == RaidOutcome.Success)
        {
            rewardAmount = RewardFor(resultRound);
            rewardClaimed = false;

            Debug.Log(
                $"[급습] {resultRound}차 급습 방어 성공. 골드 꾸러미 {rewardAmount}"
            );
        }
        else
        {
            Plunder();

            if (salesGauge != null)
                salesGauge.ResetGauge();

            Debug.Log(
                $"[급습] {resultRound}차 급습 방어 실패 ({ReasonText(outcome)}). {LootText()}"
            );
        }

        gsm.SetState(GameState.Result);
    }

    /// <summary>
    /// 소지금과 창고 원재료 각각 무작위 비율만큼 잃는다.
    /// 소수점은 버린다.
    /// </summary>
    void Plunder()
    {
        lootGold = 0;

        System.Array.Clear(
            lootResources,
            0,
            lootResources.Length
        );

        if (wallet != null)
            lootGold = wallet.TakeUpTo(LootAmount(wallet.Gold));

        if (storehouse == null)
            return;

        foreach (ResourceType type in ResourceTypeExtensions.All)
        {
            if (type.IsStored())
            {
                lootResources[(int)type] =
                    storehouse.TakeUpTo(
                        type,
                        LootAmount(storehouse.Get(type))
                    );
            }
        }
    }

    int LootAmount(int have)
    {
        float min = Mathf.Min(lootPercentMin, lootPercentMax);
        float max = Mathf.Max(lootPercentMin, lootPercentMax);

        return Mathf.FloorToInt(
            have * Random.Range(min, max) / 100f
        );
    }

    void ClaimReward()
    {
        if (rewardClaimed)
            return;

        rewardClaimed = true;

        if (wallet != null)
            wallet.Add(rewardAmount);
    }

    /// <summary>
    /// 결과 화면 '영업 계속하기'.
    /// 성공이면 골드 꾸러미를 받고 N+1차,
    /// 실패면 같은 N차 영업으로 돌아간다.
    /// </summary>
    public void ContinueFromResult()
    {
        GameStateManager gsm = GameStateManager.Instance;

        if (gsm == null ||
            gsm.CurrentState != GameState.Result ||
            Outcome == RaidOutcome.None)
        {
            return;
        }

        if (Outcome == RaidOutcome.Success)
            ClaimReward();

        Continue();
    }

    /// <summary>
    /// 테스트용 (F3): 지금 바로 판정해서 결과 화면을 띄운다.
    /// 이미 결과 상태면 무시한다.
    /// </summary>
    public void DebugForceResult(RaidOutcome outcome)
    {
        GameStateManager gsm = GameStateManager.Instance;

        if (gsm == null ||
            outcome == RaidOutcome.None ||
            gsm.CurrentState == GameState.Result)
        {
            return;
        }

        IsWarning = false;

        Judge(gsm, outcome);
    }

    /// <summary>
    /// 결과 화면 '계속'.
    /// 성공이면 N+1차, 실패면 같은 N차 영업으로 돌아간다.
    /// </summary>
    void Continue()
    {
        GameStateManager gsm = GameStateManager.Instance;

        if (gsm == null)
            return;

        if (Outcome == RaidOutcome.Success)
        {
            gsm.AdvanceDay();

            if (salesGauge != null)
                salesGauge.ResetGauge();

            Debug.Log($"[급습] {gsm.Day}차 영업 시작");
        }

        gsm.SetState(GameState.Day);
    }

    static string ReasonText(RaidOutcome outcome)
    {
        return outcome switch
        {
            RaidOutcome.Arrested => "체포",
            RaidOutcome.Seized => "압수",
            _ => ""
        };
    }

    string LootText()
    {
        string text = $"약탈: 골드 {lootGold}";

        foreach (ResourceType type in ResourceTypeExtensions.All)
        {
            if (type.IsStored())
            {
                text +=
                    $", {type.DisplayName()} {lootResources[(int)type]}";
            }
        }

        return text;
    }

    void DarkenLight()
    {
        if (raidLight == null || lightSaved)
            return;

        savedColor = raidLight.color;
        savedIntensity = raidLight.intensity;

        lightSaved = true;

        raidLight.color = raidColor;
        raidLight.intensity = raidIntensity;
    }

    void RestoreLight()
    {
        if (raidLight == null || !lightSaved)
            return;

        raidLight.color = savedColor;
        raidLight.intensity = savedIntensity;

        lightSaved = false;
    }

    void OnGUI()
    {
        GameStateManager gsm = GameStateManager.Instance;

        if (gsm == null)
            return;

        // 경찰 출동 경고 (Canvas HUD가 있으면 HUD가 표시)
        if (IsWarning && !GameHud.Active)
        {
            string warningText =
                $"경찰 출동!\n{Mathf.CeilToInt(WarningRemaining)}";

            DebugWorldGui.ScreenLabel(
                this,
                new Vector2(
                    Screen.width * 0.5f,
                    Screen.height * 0.3f + warningFontSize
                ),
                warningText,
                warningFont,
                warningFontSize,
                WarningLabelKey
            );
        }
        else
        {
            DebugWorldGui.Hide(this, WarningLabelKey);
        }

        // 결과 화면
        if (gsm.CurrentState == GameState.Result &&
            Outcome != RaidOutcome.None)
        {
            DebugWorldGui.Hide(this, BannerLabelKey);
            DebugWorldGui.Hide(this, TimerLabelKey);

            if (ResultPopup.Instance == null)
                DrawResult();

            return;
        }

        // 급습 중이 아닐 때 (Canvas HUD가 있으면 배너·타이머는 HUD가 표시)
        if (!IsRaiding || GameHud.Active)
        {
            DebugWorldGui.Hide(this, BannerLabelKey);
            DebugWorldGui.Hide(this, TimerLabelKey);
            return;
        }

        // 급습 시작 배너
        if (bannerTimer > 0f)
        {
            DebugWorldGui.ScreenLabel(
                this,
                new Vector2(
                    Screen.width * 0.5f,
                    Screen.height * 0.3f + bannerFontSize * 0.5f
                ),
                $"{gsm.Day}차 급습",
                bannerFont,
                bannerFontSize,
                BannerLabelKey
            );
        }
        else
        {
            DebugWorldGui.Hide(this, BannerLabelKey);
        }

        // 남은 시간
        int sec = Mathf.CeilToInt(RaidRemaining);

        string timer =
            $"{gsm.Day}차 급습  남은 시간 {sec / 60}:{sec % 60:00}";

        DebugWorldGui.ScreenLabel(
            this,
            new Vector2(
                Screen.width * 0.5f,
                timerTop + timerFontSize * 0.5f + 3f
            ),
            timer,
            timerFont,
            timerFontSize,
            TimerLabelKey
        );
    }

    /// <summary>임시 결과 화면.</summary>
    void DrawResult()
    {
        resultStyle ??= new GUIStyle(GUI.skin.box)
        {
            alignment = TextAnchor.UpperCenter,
            wordWrap = true
        };

        buttonStyle ??= new GUIStyle(GUI.skin.button);

        resultStyle.fontSize = resultFontSize;
        buttonStyle.fontSize = resultFontSize;

        bool success = Outcome == RaidOutcome.Success;

        string text;

        if (success)
        {
            text =
                $"\n{resultRound}차 급습 방어 성공\n\n골드 꾸러미 {rewardAmount}골드";

            if (rewardClaimed)
                text += " 수령 완료";
        }
        else
        {
            text =
                $"\n{resultRound}차 급습 방어 실패\n\n이유: {ReasonText(Outcome)}\n{LootText()}";
        }

        Rect box = new Rect(
            (Screen.width - resultSize.x) * 0.5f,
            (Screen.height - resultSize.y) * 0.5f,
            resultSize.x,
            resultSize.y
        );

        GUI.Box(box, text, resultStyle);

        float buttonHeight = resultFontSize + 20f;

        Rect button = new Rect(
            box.x + box.width * 0.25f,
            box.yMax - buttonHeight - 16f,
            box.width * 0.5f,
            buttonHeight
        );

        if (success && !rewardClaimed)
        {
            if (GUI.Button(button, "수령", buttonStyle))
                ClaimReward();
        }
        else if (GUI.Button(
            button,
            success
                ? $"계속 ({resultRound + 1}차 영업)"
                : $"계속 ({resultRound}차 영업)",
            buttonStyle))
        {
            Continue();
        }
    }
}
