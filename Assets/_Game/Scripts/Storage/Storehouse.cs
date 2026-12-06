
using System;
using UnityEngine;

/// <summary>
/// 창고. 낮(영업)에 영주가 넣기 영역에 서 있으면 등짐 자원을 투입 간격마다 1개씩 넣는다.
/// 마약식물·닭고기만 보관한다. 치킨은 넣지 않고 등짐에 남는다 (ResourceType.IsStored).
/// 자원 종류마다 같은 상한이 따로 걸리고, 가득 찬 종류는 더 넣지 않는다.
/// 제조실이 TryTake로 꺼내 쓰고, 업그레이드 칸(STORE)이 SetUpgrade로 단계와 상한을 정한다.
/// </summary>
[DefaultExecutionOrder(-50)]
public class Storehouse : MonoBehaviour
{
    public static Storehouse Instance { get; private set; }

    [Tooltip("종류별 상한. STORE 업그레이드 칸이 있으면 시작 시 그 데이터의 Lv0 값으로 덮어쓴다")]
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

    /// <summary>업그레이드 단계. Lv0이 처음 상태</summary>
    public int Level => upgradeCount;

    /// <summary>보관량이나 상한이 바뀔 때</summary>
    public event Action Changed;

    private int[] amounts;
    private int upgradeCount;
    private float timer;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogWarning("Storehouse가 씬에 2개 이상 있습니다. 중복을 제거합니다.", this);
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

        SetWarehouseVisual(Level + 1);
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    public int Get(ResourceType type) => amounts[(int)type];

    public int Capacity(ResourceType type) => baseCapacity;

    public bool IsFull(ResourceType type) => Get(type) >= Capacity(type);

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

    /// <summary>최대 max개, 있는 만큼만 뺀다. 뺀 양을 돌려준다 (2-4 약탈).</summary>
    public int TakeUpTo(ResourceType type, int max)
    {
        int taken = Mathf.Clamp(max, 0, amounts[(int)type]);

        if (taken <= 0)
            return 0;

        amounts[(int)type] -= taken;
        Changed?.Invoke();

        return taken;
    }

    /// <summary>업그레이드 단계(Lv0~)와 종류별 상한을 정한다 (STORE 칸).</summary>
    public void SetUpgrade(int level, int capacity)
    {
        // Lv0 → Lv1 처음 오를 때만 2단계 외형으로 바꾸고 이펙트 재생
        bool isFirstUpgrade = upgradeCount < 1 && level >= 1;

        upgradeCount = Mathf.Max(0, level);
        baseCapacity = Mathf.Max(0, capacity);

        if (isFirstUpgrade)
            PlayUpgradeEffect();

        SetWarehouseVisual(Level + 1);
        Changed?.Invoke();
    }

    /// <summary>창고 외형 변경</summary>
    void SetWarehouseVisual(int level)
    {
        bool isLevel2 = level >= 2;

        if (level1Object != null)
            level1Object.SetActive(!isLevel2);

        if (level2Object != null)
            level2Object.SetActive(isLevel2);
    }

    /// <summary>창고 업그레이드 팝 이펙트</summary>
    void PlayUpgradeEffect()
    {
        if (upgradeEffectPoint == null)
        {
            Debug.LogWarning("창고 Upgrade Effect Point가 연결되지 않았습니다.", this);
            return;
        }

        KitchenUpgradePopEffect.Play(upgradeEffectPoint.position);
    }

    void Update()
    {
        bool inside = backpack != null && Contains(backpack.transform.position);

        GameStateManager gsm = GameStateManager.Instance;

        if (!inside || gsm == null || gsm.CurrentState != GameState.Day)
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

    /// <summary>넣을 수 있는 종류 중 하나를 등짐에서 1개 옮긴다. 옮길 게 없으면 false.</summary>
    bool DepositOne()
    {
        foreach (ResourceType type in ResourceTypeExtensions.All)
        {
            if (!type.IsStored() || backpack.Get(type) <= 0 || IsFull(type))
                continue;

            if (backpack.TryTake(type))
                return TryAdd(type);
        }

        return false;
    }

    Transform AreaTransform => depositArea != null ? depositArea : transform;

    bool Contains(Vector3 world)
    {
        Vector3 local = AreaTransform.InverseTransformPoint(world);

        return Mathf.Abs(local.x) <= depositAreaSize.x * 0.5f &&
               Mathf.Abs(local.z) <= depositAreaSize.y * 0.5f;
    }

    void OnGUI()
    {
        if (amounts == null)
            return;

        if (!DebugWorldGui.IsNear(this, labelShowRadius)) // 사장이 멀면 숨김
        {
            DebugWorldGui.Hide(this);
            return;
        }

        string text = $"창고 Lv{Level}";

        foreach (ResourceType type in ResourceTypeExtensions.All)
        {
            if (type.IsStored())
            {
                text += $"\n{type.DisplayName()} {Get(type)} / {Capacity(type)}";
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
