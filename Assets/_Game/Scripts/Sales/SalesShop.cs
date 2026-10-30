using System;
using UnityEngine;

/// <summary>
/// 판매점 (구 영주성 자리). 낮(영업)에 영주가 판매 영역 안에 있고 등짐에 치킨이 있으면
/// 판매 간격마다 1개를 팔아 골드를 소지금에 더하고 판매 게이지를 +1 한다.
/// 판매 간격·가격은 단계별 데이터다 (단계를 올리는 업그레이드는 이번 개편에 없음).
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

    [Header("체력 (2단계에서 사용)")]
    [SerializeField] private int maxHealth = 100;

    [Header("참조 (비우면 씬에서 찾음)")]
    [SerializeField] private Backpack backpack;
    [SerializeField] private Wallet wallet;
    [SerializeField] private SalesGauge salesGauge;

    [Header("표시")]
    [SerializeField] private float labelHeight = 5f;

    public int MaxHealth => maxHealth;
    public SalesLevel CurrentLevel => levels[Mathf.Clamp(levelIndex, 0, levels.Length - 1)];

    /// <summary>치킨 1개가 팔릴 때</summary>
    public event Action Sold;

    private float timer;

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

    Transform AreaTransform => sellArea != null ? sellArea : transform;

    bool Contains(Vector3 world)
    {
        Vector3 local = AreaTransform.InverseTransformPoint(world);
        return Mathf.Abs(local.x) <= sellAreaSize.x * 0.5f && Mathf.Abs(local.z) <= sellAreaSize.y * 0.5f;
    }

    void OnGUI()
    {
        DebugWorldGui.Label(transform.position + Vector3.up * labelHeight, $"판매점\n치킨 1개 {CurrentLevel.pricePerChicken}골드");
    }

    void OnDrawGizmos()
    {
        Gizmos.color = new Color(1f, 0.3f, 0.3f);
        Gizmos.matrix = AreaTransform.localToWorldMatrix;
        Gizmos.DrawWireCube(Vector3.zero, new Vector3(sellAreaSize.x, 0.1f, sellAreaSize.y));
    }
}
