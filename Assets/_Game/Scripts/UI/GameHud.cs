using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// 인게임 HUD (Canvas). HUD 시안 기준.
/// 영업: 차수 배지 + 판매 게이지 ("경찰 출동까지").
/// 경고: 화면 중앙 "경찰 출동!" + 남은 초.
/// 급습: 차수·남은 시간, 판매점 체력, 사장 체력, 화면 밖 경찰 방향 표시.
/// 이 컴포넌트가 켜져 있으면 판매 게이지·경고·급습 타이머의 OnGUI 임시 표시는 그리지 않는다 (Active).
/// 바는 채움 이미지의 anchorMax.x를 비율로 바꿔 표시한다.
/// </summary>
public class GameHud : MonoBehaviour
{
    public static bool Active { get; private set; }

    [Serializable]
    public class EdgeIndicator
    {
        public RectTransform root;
        public TMP_Text countText;
    }

    [Header("영업")]
    [SerializeField] private GameObject dayGroup;
    [SerializeField] private TMP_Text roundBadgeText;
    [SerializeField] private RectTransform gaugeFill;
    [SerializeField] private TMP_Text gaugeText;

    [Header("급습")]
    [SerializeField] private GameObject raidGroup;
    [SerializeField] private TMP_Text raidRoundText;
    [SerializeField] private TMP_Text raidTimerText;
    [SerializeField] private RectTransform shopHpFill;
    [SerializeField] private TMP_Text shopHpText;
    [SerializeField] private RectTransform lordHpFill;
    [SerializeField] private TMP_Text lordHpText;

    [Header("경고 · 급습 시작 배너")]
    [SerializeField] private GameObject warningGroup;
    [SerializeField] private TMP_Text warningCountText;
    [SerializeField] private GameObject raidBannerGroup;
    [SerializeField] private TMP_Text raidBannerText;
    [SerializeField] private float raidBannerTime = 2f;
    [Tooltip("급습 배너가 튀어나오는 시간 (0이면 효과 없음)")]
    [SerializeField] private float raidBannerPopTime = 0.25f;

    [Header("판매점 피격 경고 (급습 중 판매점이 맞을 때만 표시)")]
    [SerializeField] private GameObject shopAttackGroup;
    [Tooltip("마지막으로 맞은 뒤 경고를 유지하는 시간 (초)")]
    [SerializeField] private float shopAttackHoldTime = 1.5f;
    [Tooltip("깜빡임 속도 (0이면 깜빡이지 않음)")]
    [SerializeField] private float shopAttackBlinkSpeed = 8f;
    [Range(0f, 1f)]
    [SerializeField] private float shopAttackMinAlpha = 0.55f;

    [Header("경찰 방향 (화면 밖 경찰 수)")]
    [SerializeField] private EdgeIndicator left;
    [SerializeField] private EdgeIndicator right;
    [SerializeField] private EdgeIndicator top;
    [SerializeField] private EdgeIndicator bottom;
    [Tooltip("가장자리 표시가 화면 끝에서 떨어지는 거리 (Canvas 단위)")]
    [SerializeField] private float edgeInset = 90f;
    [SerializeField] private float indicatorRefresh = 0.15f;

    [Header("일시정지")]
    [SerializeField] private Button pauseButton;
    [SerializeField] private GameObject pauseOverlay;

    [Header("디버그 패널")]
    [SerializeField] private GameObject debugPanel;
    [SerializeField] private Key debugToggleKey = Key.Backquote;
    [SerializeField] private bool debugPanelVisibleOnStart;

    [Header("체력 바 색")]
    [SerializeField] private Image lordHpFillImage;
    [SerializeField] private Color hpColor = new Color(0.365f, 0.682f, 0.231f);
    [SerializeField] private Color hpLowColor = new Color(0.898f, 0.282f, 0.302f);
    [Range(0f, 1f)]
    [SerializeField] private float lowHpRatio = 0.3f;

    [Header("참조 (비우면 씬에서 찾음)")]
    [SerializeField] private LordHealth lordHealth;
    [SerializeField] private SalesShop salesShop;

    private Camera cam;
    private bool wasRaiding;
    private float bannerTimer;
    private float shopAttackTimer;
    private int lastShopHealth = -1;
    private CanvasGroup shopAttackCanvas;
    private float indicatorTimer;
    private bool paused;
    private readonly int[] sideCount = new int[4];
    private readonly float[] sideSum = new float[4];

    void OnEnable() => Active = true;

    void OnDisable()
    {
        Active = false;
        if (paused) SetPaused(false);
    }

    void Start()
    {
        cam = Camera.main;
        if (lordHealth == null) lordHealth = FindFirstObjectByType<LordHealth>();
        if (salesShop == null) salesShop = FindFirstObjectByType<SalesShop>();
        if (pauseButton != null) pauseButton.onClick.AddListener(() => SetPaused(!paused));
        if (pauseOverlay != null) pauseOverlay.SetActive(false);
        if (debugPanel != null) debugPanel.SetActive(debugPanelVisibleOnStart);
        if (shopAttackGroup != null)
        {
            shopAttackCanvas = shopAttackGroup.GetComponent<CanvasGroup>();
            if (shopAttackCanvas == null) shopAttackCanvas = shopAttackGroup.AddComponent<CanvasGroup>();
            shopAttackCanvas.blocksRaycasts = false;
            shopAttackGroup.SetActive(false);
        }
    }

    void Update()
    {
        Keyboard kb = Keyboard.current;
        if (kb != null && debugPanel != null && kb[debugToggleKey].wasPressedThisFrame)
            debugPanel.SetActive(!debugPanel.activeSelf);

        GameStateManager gsm = GameStateManager.Instance;
        RaidManager raid = RaidManager.Instance;
        int round = gsm != null ? gsm.Day : 1;
        bool raiding = raid != null && raid.IsRaiding;
        bool warning = raid != null && raid.IsWarning;
        bool day = gsm != null && gsm.CurrentState == GameState.Day;

        SetActive(dayGroup, day && !raiding);
        SetActive(raidGroup, raiding);
        SetActive(warningGroup, warning);

        if (day && !raiding) UpdateDay(round);
        if (warning && warningCountText != null) warningCountText.text = Mathf.CeilToInt(raid.WarningRemaining).ToString();
        if (raiding) UpdateRaid(round, raid);

        if (raiding && !wasRaiding) bannerTimer = raidBannerTime;
        wasRaiding = raiding;
        bannerTimer -= Time.deltaTime;
        SetActive(raidBannerGroup, raiding && bannerTimer > 0f);
        if (raidBannerText != null) raidBannerText.text = $"{round}차 급습";
        if (raidBannerGroup != null && raidBannerGroup.activeSelf && raidBannerPopTime > 0f)
        {
            float t = Mathf.Clamp01((raidBannerTime - bannerTimer) / raidBannerPopTime);
            raidBannerGroup.transform.localScale = Vector3.one * Mathf.LerpUnclamped(0.5f, 1f, EaseOutBack(t));
        }

        UpdateShopAttack(raiding);

        indicatorTimer -= Time.deltaTime;
        if (indicatorTimer <= 0f)
        {
            indicatorTimer = indicatorRefresh;
            UpdateIndicators(raiding);
        }
    }

    void UpdateDay(int round)
    {
        if (roundBadgeText != null) roundBadgeText.text = $"{round}차 · 영업 중";
        SalesGauge gauge = SalesGauge.Instance;
        if (gauge == null) return;
        SetRatio(gaugeFill, gauge.Required > 0 ? (float)gauge.Current / gauge.Required : 0f);
        if (gaugeText != null) gaugeText.text = gauge.IsFull ? "출동 준비!" : $"판매 {gauge.Current} / {gauge.Required}";
    }

    void UpdateRaid(int round, RaidManager raid)
    {
        if (raidRoundText != null) raidRoundText.text = $"{round}차 급습";
        int sec = Mathf.Max(0, Mathf.CeilToInt(raid.RaidRemaining));
        if (raidTimerText != null) raidTimerText.text = $"{sec / 60}:{sec % 60:00}";

        if (salesShop != null)
        {
            SetRatio(shopHpFill, salesShop.MaxHealth > 0 ? (float)salesShop.Health / salesShop.MaxHealth : 0f);
            if (shopHpText != null) shopHpText.text = $"{salesShop.Health}/{salesShop.MaxHealth}";
        }
        if (lordHealth != null)
        {
            float r = lordHealth.MaxHealth > 0 ? (float)lordHealth.Health / lordHealth.MaxHealth : 0f;
            SetRatio(lordHpFill, r);
            if (lordHpFillImage != null) lordHpFillImage.color = r <= lowHpRatio ? hpLowColor : hpColor;
            if (lordHpText != null) lordHpText.text = $"{lordHealth.Health}/{lordHealth.MaxHealth}";
        }
    }

    /// <summary>화면 밖 경찰을 가장 가까운 가장자리(좌·우·상·하)로 묶어 수와 위치를 표시한다.</summary>
    void UpdateIndicators(bool raiding)
    {
        Array.Clear(sideCount, 0, 4);
        Array.Clear(sideSum, 0, 4);
        if (raiding && cam != null)
        {
            foreach (Police p in Police.All)
            {
                if (p == null || !p.IsAlive) continue;
                Vector3 v = cam.WorldToViewportPoint(p.transform.position);
                if (v.z < 0f) { v.x = 1f - v.x; v.y = 1f - v.y; }
                bool inside = v.z > 0f && v.x >= 0f && v.x <= 1f && v.y >= 0f && v.y <= 1f;
                if (inside) continue;
                float dx = v.x - 0.5f, dy = v.y - 0.5f;
                int side;
                if (Mathf.Abs(dx) > Mathf.Abs(dy)) side = dx < 0f ? 0 : 1;
                else side = dy > 0f ? 2 : 3;
                sideCount[side]++;
                sideSum[side] += side < 2 ? Mathf.Clamp01(v.y) : Mathf.Clamp01(v.x);
            }
        }
        Place(left, 0, true);
        Place(right, 1, true);
        Place(top, 2, false);
        Place(bottom, 3, false);
    }

    void Place(EdgeIndicator ind, int side, bool vertical)
    {
        if (ind == null || ind.root == null) return;
        int n = sideCount[side];
        ind.root.gameObject.SetActive(n > 0);
        if (n == 0) return;
        if (ind.countText != null) ind.countText.text = $"경찰 ×{n}";
        var parent = (RectTransform)ind.root.parent;
        float t = Mathf.Clamp(sideSum[side] / n, 0.15f, 0.85f) - 0.5f;
        Vector2 pos = ind.root.anchoredPosition;
        if (vertical) pos.y = t * parent.rect.height;
        else pos.x = t * parent.rect.width;
        ind.root.anchoredPosition = pos;
    }

    /// <summary>급습 중 판매점 체력이 줄면 경고를 띄우고, 마지막 피격 후 shopAttackHoldTime 동안 깜빡이며 유지한다.</summary>
    void UpdateShopAttack(bool raiding)
    {
        int hp = salesShop != null ? salesShop.Health : -1;
        if (raiding && lastShopHealth >= 0 && hp >= 0 && hp < lastShopHealth) shopAttackTimer = shopAttackHoldTime;
        lastShopHealth = hp;

        if (raiding) shopAttackTimer -= Time.deltaTime;
        else shopAttackTimer = 0f;

        bool show = shopAttackTimer > 0f;
        SetActive(shopAttackGroup, show);
        if (show && shopAttackCanvas != null)
        {
            shopAttackCanvas.alpha = shopAttackBlinkSpeed > 0f
                ? Mathf.Lerp(shopAttackMinAlpha, 1f, 0.5f + 0.5f * Mathf.Cos(Time.time * shopAttackBlinkSpeed))
                : 1f;
        }
    }

    static float EaseOutBack(float t)
    {
        const float c1 = 1.70158f;
        const float c3 = c1 + 1f;
        float u = t - 1f;
        return 1f + c3 * u * u * u + c1 * u * u;
    }

    void SetPaused(bool value)
    {
        paused = value;
        Time.timeScale = paused ? 0f : 1f;
        if (pauseOverlay != null) pauseOverlay.SetActive(paused);
    }

    static void SetRatio(RectTransform fill, float ratio)
    {
        if (fill == null) return;
        fill.anchorMax = new Vector2(Mathf.Clamp01(ratio), fill.anchorMax.y);
    }

    static void SetActive(GameObject go, bool value)
    {
        if (go != null && go.activeSelf != value) go.SetActive(value);
    }
}
