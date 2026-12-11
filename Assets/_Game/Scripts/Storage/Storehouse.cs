
using System;
using UnityEngine;

/// <summary>
/// 창고.
/// 낮(영업)에 영주가 넣기 영역에 서 있으면 등짐 자원을 투입 간격마다 1개씩 넣는다.
/// 마약식물·닭고기만 보관한다. 치킨은 넣지 않고 등짐에 남는다.
/// 자원 종류마다 같은 상한이 따로 걸리고, 가득 찬 종류는 더 넣지 않는다.
/// 제조실이 TryTake로 꺼내 쓰고, 업그레이드 칸이 SetUpgrade로 단계와 상한을 정한다.
/// 기본은 Lv1이며 업그레이드 시 Lv2 외형으로 변경된다.
/// </summary>
[DefaultExecutionOrder(-50)]
public class Storehouse : MonoBehaviour
{
    public static Storehouse Instance { get; private set; }

    [Tooltip("종류별 상한. STORE 업그레이드 칸이 시작 시 Lv1 값으로 설정한다.")]
    [SerializeField] private int baseCapacity = 100;

    [Header("넣기")]
    [Tooltip("넣기 영역 중심. 비우면 이 오브젝트 위치")]
    [SerializeField] private Transform depositArea;
    [SerializeField] private Vector2 depositAreaSize = new Vector2(3f, 3f);
    [SerializeField] private float depositInterval = 0.1f;
    [Tooltip("비우면 씬에서 찾음")]
    [SerializeField] private Backpack backpack;

    [Header("창고 외형")]
    [SerializeField] private GameObject level1Object;
    [SerializeField] private GameObject level2Object;

    [Header("업그레이드 이펙트")]
    [SerializeField] private Transform upgradeEffectPoint;

    [Header("표시")]
    [SerializeField] private float labelHeight = 3.8f;
    [Tooltip("사장이 이 거리(수평) 안에 있을 때만 라벨 표시. 0이면 항상 표시")]
    [SerializeField] private float labelShowRadius = 7f;

    // 내부 업그레이드 단계는 0부터, 실제 표시 레벨은 1부터
    public int Level => 1 + upgradeCount;

    public event Action Changed;

    private int[] amounts;
    private int upgradeCount;
    private float timer;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogWarning(
                "Storehouse가 씬에 2개 이상 있습니다. 중복을 제거합니다.",
                this
            );
            Destroy(this);
            return;
        }

        Instance = this;
        amounts = new int[ResourceTypeExtensions.Count];
    }

    void Start()
    {
        if (backpack == null)
            backpack = FindFirstObjectByType<Backpack>();

        // 게임 시작 시 기본 Lv1 외형
        SetWarehouseVisual(Level);
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    public int Get(ResourceType type) => amounts[(int)type];

    public int Capacity(ResourceType type) => baseCapacity;

    public bool IsFull(ResourceType type) =>
        Get(type) >= Capacity(type);

    public bool TryAdd(ResourceType type)
    {
        if (!type.IsStored() || IsFull(type))
            return false;

        amounts[(int)type]++;
        Changed?.Invoke();
        return true;
    }

    public bool TryTake(ResourceType type)
    {
        if (amounts[(int)type] <= 0)
            return false;

        amounts[(int)type]--;
        Changed?.Invoke();
        return true;
    }

    /// <summary>
    /// 최대 max개, 있는 만큼만 뺀다.
    /// 뺀 양을 돌려준다 (약탈).
    /// </summary>
    public int TakeUpTo(ResourceType type, int max)
    {
        int taken = Mathf.Clamp(max, 0, amounts[(int)type]);

        if (taken <= 0)
            return 0;

        amounts[(int)type] -= taken;
        Changed?.Invoke();

        return taken;
    }

    /// <summary>
    /// 업그레이드 칸에서 현재 내부 단계와 종류별 상한을 전달한다.
    /// 내부 단계 0 = 실제 Lv1, 내부 단계 1 = 실제 Lv2.
    /// </summary>
    public void SetUpgrade(int level, int capacity)
    {
        bool isFirstUpgrade = upgradeCount < 1 && level >= 1;

        upgradeCount = Mathf.Max(0, level);
        baseCapacity = Mathf.Max(0, capacity);

        SetWarehouseVisual(Level);

        if (isFirstUpgrade)
            PlayUpgradeEffect();

        Changed?.Invoke();
    }

    // -------------------------
    // 외형 전환
    // -------------------------

    void SetWarehouseVisual(int level)
    {
        if (level1Object == null || level2Object == null)
        {
            Debug.LogWarning(
                $"{name}: Lv1 또는 Lv2 창고 오브젝트가 연결되지 않았습니다.",
                this
            );
            return;
        }

        bool isLevel2 = level >= 2;

        level1Object.SetActive(!isLevel2);
        level2Object.SetActive(isLevel2);
    }

    // -------------------------
    // 업그레이드 이펙트
    // -------------------------

    void PlayUpgradeEffect()
    {
        if (upgradeEffectPoint == null)
        {
            Debug.LogWarning(
                "창고 Upgrade Effect Point가 연결되지 않았습니다.",
                this
            );
            return;
        }

        KitchenUpgradePopEffect.Play(upgradeEffectPoint.position);
    }

    // -------------------------
    // 자원 넣기 시스템
    // -------------------------

    void Update()
    {
        bool inside =
            backpack != null &&
            Contains(backpack.transform.position);

        GameStateManager gsm = GameStateManager.Instance;

        if (!inside ||
            gsm == null ||
            gsm.CurrentState != GameState.Day)
        {
            timer = 0f;
            return;
        }

        timer += Time.deltaTime;

        while (timer >= depositInterval)
        {
            timer -= depositInterval;

            if (!DepositOne())
            {
                timer = 0f;
                break;
            }
        }
    }

    /// <summary>
    /// 넣을 수 있는 종류 중 하나를 등짐에서 1개 옮긴다.
    /// 옮길 게 없으면 false.
    /// </summary>
    bool DepositOne()
    {
        foreach (ResourceType type in ResourceTypeExtensions.All)
        {
            if (!type.IsStored() ||
                backpack.Get(type) <= 0 ||
                IsFull(type))
                continue;

            if (backpack.TryTake(type))
                return TryAdd(type);
        }

        return false;
    }

    Transform AreaTransform =>
        depositArea != null ? depositArea : transform;

    bool Contains(Vector3 world)
    {
        Vector3 local =
            AreaTransform.InverseTransformPoint(world);

        return Mathf.Abs(local.x) <= depositAreaSize.x * 0.5f &&
               Mathf.Abs(local.z) <= depositAreaSize.y * 0.5f;
    }

    // -------------------------
    // 월드 UI
    // -------------------------

    void OnGUI()
    {
        if (amounts == null)
            return;

        if (!DebugWorldGui.IsNear(this, labelShowRadius))
        {
            DebugWorldGui.Hide(this);
            return;
        }

        string text = $"창고 Lv{Level}";

        foreach (ResourceType type in ResourceTypeExtensions.All)
        {
            if (type.IsStored())
            {
                text +=
                    $"\n{type.DisplayName()} {Get(type)} / {Capacity(type)}";
            }
        }

        DebugWorldGui.Label(
            this,
            transform.position + Vector3.up * labelHeight,
            text
        );
    }

    void OnDrawGizmos()
    {
        Gizmos.color = Color.cyan;
        Gizmos.matrix = AreaTransform.localToWorldMatrix;

        Gizmos.DrawWireCube(
            Vector3.zero,
            new Vector3(depositAreaSize.x, 0.1f, depositAreaSize.y)
        );
    }
}
