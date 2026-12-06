using System;
using UnityEngine;

/// <summary>
/// 판매점 (구 영주성 자리). 낮(영업)에 영주가 판매 영역 안에 있고 등짐에 치킨이 있으면
/// 판매 간격마다 1개를 팔아 골드를 소지금에 더하고 판매 게이지를 +1 한다.
/// 판매 간격·가격은 단계별 데이터다 (단계를 올리는 업그레이드는 이번 개편에 없음).
/// 급습 중에는 경찰이 공격하는 대상이며, 체력바를 급습 중에만 보여준다.
/// </summary>
public class SalesShop : MonoBehaviour
{
    [Serializable]
    public class SalesLevel
    {
        public float sellInterval = 1f;
        public int pricePerChicken = 10;
    }

    [Header("판매")]
    [SerializeField] private SalesLevel[] levels = { new SalesLevel() };
    [Tooltip("현재 단계 (0부터). levels 범위로 잘린다")]
    [SerializeField] private int levelIndex;

    [Header("판매 영역")]
    [Tooltip("영역 중심. 비우면 이 오브젝트 위치")]
    [SerializeField] private Transform sellArea;
    [SerializeField] private Vector2 sellAreaSize = new Vector2(3f, 3f);

    [Header("체력 (급습)")]
    [SerializeField] private int maxHealth = 100;
    [Tooltip("경찰이 공격 거리를 잴 판매점 건물 콜라이더. 비우면 이 오브젝트 위치를 점으로 씀")]
    [SerializeField] private Collider building;
    [SerializeField] private Vector2 healthBarSize = new Vector2(90f, 10f);
    [SerializeField] private Color healthBarColor = new Color(0.9f, 0.25f, 0.2f);

    [Header("참조 (비우면 씬에서 찾음)")]
    [SerializeField] private Backpack backpack;
    [SerializeField] private Wallet wallet;
    [SerializeField] private SalesGauge salesGauge;

    [Header("표시")]
    [SerializeField] private float labelHeight = 5f;
    [Tooltip("사장이 이 거리(수평) 안에 있을 때만 라벨 표시. 0이면 항상 표시")]
    [SerializeField] private float labelShowRadius = 8f;

    public int MaxHealth => maxHealth;
    public int Health { get; private set; }
    public SalesLevel CurrentLevel => levels[Mathf.Clamp(levelIndex, 0, levels.Length - 1)];

    /// <summary>치킨 1개가 팔릴 때</summary>
    public event Action Sold;

    private float timer;

    void Awake()
    {
        Health = maxHealth;
    }

    void Start()
    {
        if (backpack == null) backpack = FindFirstObjectByType<Backpack>();
        if (wallet == null) wallet = Wallet.Instance;
        if (salesGauge == null) salesGauge = SalesGauge.Instance;
        if (levels == null || levels.Length == 0) levels = new[] { new SalesLevel() };
    }

    void Update()
    {
        GameStateManager gsm = GameStateManager.Instance;
        bool active = backpack != null && gsm != null && gsm.CurrentState == GameState.Day
            && Contains(backpack.transform.position) && backpack.Get(ResourceType.Chicken) > 0;
        if (!active)
        {
            timer = 0f;
            return;
        }

        SalesLevel level = CurrentLevel;
        timer += Time.deltaTime;
        if (timer < level.sellInterval) return;

        timer -= level.sellInterval;
        if (!backpack.TryTake(ResourceType.Chicken)) return;

        if (wallet != null) wallet.Add(level.pricePerChicken);
        if (salesGauge != null) salesGauge.Add(1);
        Sold?.Invoke();
    }

    /// <summary>급습이 시작될 때와 결과 후 영업으로 돌아갈 때 체력을 최대로 되돌린다.</summary>
    public void ResetHealth()
    {
        Health = maxHealth;
    }

    /// <summary>경찰 공격. 0에서 멈춘다. 0이면 RaidManager가 압수(실패)로 판정한다.</summary>
    public void TakeDamage(int damage)
    {
        if (Health <= 0 || damage <= 0) return;

        Health = Mathf.Max(0, Health - damage);
        if (Health == 0) Debug.Log("[판매점] 체력 0. 압수!");
    }

    /// <summary>from에서 가장 가까운 판매점 건물 표면 위치.</summary>
    public Vector3 ClosestPoint(Vector3 from)
    {
        return building != null ? building.ClosestPoint(from) : transform.position;
    }

    Transform AreaTransform => sellArea != null ? sellArea : transform;

    bool Contains(Vector3 world)
    {
        Vector3 local = AreaTransform.InverseTransformPoint(world);
        return Mathf.Abs(local.x) <= sellAreaSize.x * 0.5f && Mathf.Abs(local.z) <= sellAreaSize.y * 0.5f;
    }

    void OnGUI()
    {
        if (!DebugWorldGui.IsNear(this, labelShowRadius)) // 사장이 멀면 숨김
        {
            DebugWorldGui.Hide(this);
            return;
        }
        GameStateManager gsm = GameStateManager.Instance;
        bool night = gsm != null && gsm.CurrentState == GameState.Night;

        Vector3 world = transform.position + Vector3.up * labelHeight;

        string text = night
            ? $"판매점\n체력 {Health}/{maxHealth}"
            : $"판매점\n치킨 1개 {CurrentLevel.pricePerChicken}골드";

        float bottom = DebugWorldGui.Label(
            this,
            world,
            text
        );

        // 체력바는 급습 중에만
        if (!night || bottom < 0f || !DebugWorldGui.WorldToGui(world, out Vector2 p))
            return;

        DebugWorldGui.Bar(
            new Vector2(p.x, bottom + healthBarSize.y * 0.5f + 2f),
            healthBarSize,
            (float)Health / maxHealth,
            healthBarColor
        );
    }

    void OnDrawGizmos()
    {
        Gizmos.color = new Color(1f, 0.3f, 0.3f);
        Gizmos.matrix = AreaTransform.localToWorldMatrix;
        Gizmos.DrawWireCube(Vector3.zero, new Vector3(sellAreaSize.x, 0.1f, sellAreaSize.y));
    }
}
