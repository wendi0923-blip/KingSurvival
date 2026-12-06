
using UnityEngine;

/// <summary>
/// 제조실.
/// 낮(영업)에 영주가 제조 영역 안에 서 있으면 창고 재료로 치킨을 만든다.
/// 업그레이드 시 제조 시간이 단축되고 외형이 Lv2로 변경된다.
/// Lv2로 변경될 때 귀여운 뿅 이펙트를 재생한다.
/// </summary>
public class Kitchen : MonoBehaviour
{
    [Header("레시피 (치킨 1개)")]
    [SerializeField] private int drugPlantCost = 2;
    [SerializeField] private int chickenMeatCost = 1;
    [SerializeField] private float craftTime = 3f;

    [Tooltip("단계별 제조 시간 배율. [0]이 기본(Lv0). KITCHEN 업그레이드 칸이 있으면 시작 시 데이터로 덮어쓴다")]
    [SerializeField] private float[] craftTimeMultipliers = { 1f, 0.7f, 0.5f };

    [Header("제조실 외형")]
    [SerializeField] private GameObject level1Object;
    [SerializeField] private GameObject level2Object;

    [Header("업그레이드 이펙트")]
    [Tooltip("업그레이드 시 재생할 흰색 뿅 이펙트 프리팹")]
    [SerializeField] private ParticleSystem upgradePopEffectPrefab;

    [Tooltip("이펙트가 생성될 위치. 비우면 Lv2 제조실 위치")]
    [SerializeField] private Transform upgradeEffectPoint;

    [Tooltip("이펙트 생성 위치 보정")]
    [SerializeField] private Vector3 upgradeEffectOffset = new Vector3(0f, 1f, 0f);

    [Header("제조 영역")]
    [SerializeField] private Transform craftArea;
    [SerializeField] private Vector2 craftAreaSize = new Vector2(3f, 3f);

    [Header("참조")]
    [SerializeField] private Backpack backpack;
    [SerializeField] private Storehouse storehouse;

    [Header("표시")]
    [SerializeField] private float labelHeight = 3.8f;
    [Tooltip("사장이 이 거리(수평) 안에 있을 때만 라벨 표시. 0이면 항상 표시")]
    [SerializeField] private float labelShowRadius = 7f;
    [SerializeField] private Vector2 barSize = new Vector2(90f, 10f);
    [SerializeField] private Color barColor = new Color(0.95f, 0.6f, 0.2f);

    public event System.Action ChickenCrafted;

    /// <summary>업그레이드 단계. Lv0이 처음 상태</summary>
    public int Level => upgradeCount;

    /// <summary>
    /// 기본 제조 시간과 단계별 배율을 정한다 (KITCHEN 업그레이드 칸이 시작 시 데이터로 넣는다).
    /// 배율 [i] = i단계 제조 시간 / 기본 제조 시간.
    /// </summary>
    public void Configure(float baseCraftTime, float[] multipliers)
    {
        craftTime = Mathf.Max(0.01f, baseCraftTime);
        craftTimeMultipliers = multipliers;
    }

    public float CraftTime => craftTime * Multiplier;

    public bool IsCrafting { get; private set; }

    /// <summary>정지 이유 ('MAX', '재료 부족'). 없으면 null.</summary>
    public string Status => status;

    public float Progress =>
        IsCrafting && CraftTime > 0f
            ? Mathf.Clamp01(elapsed / CraftTime)
            : 0f;

    private int upgradeCount;
    private float elapsed;
    private string status;

    float Multiplier
    {
        get
        {
            if (craftTimeMultipliers == null ||
                craftTimeMultipliers.Length == 0)
                return 1f;

            return craftTimeMultipliers[
                Mathf.Min(
                    upgradeCount,
                    craftTimeMultipliers.Length - 1
                )
            ];
        }
    }

    void Start()
    {
        if (backpack == null)
            backpack = FindFirstObjectByType<Backpack>();

        if (storehouse == null)
            storehouse = Storehouse.Instance;

        SetKitchenVisual(1);
    }

    // -------------------------
    // 제조실 업그레이드
    // -------------------------

    public void Upgrade()
    {
        if (craftTimeMultipliers != null &&
            upgradeCount >= craftTimeMultipliers.Length - 1)
        {
            Debug.Log("제조실이 이미 최대 레벨입니다.", this);
            return;
        }

        upgradeCount++;

        if (Level == 1) // Lv0 → Lv1 처음 오를 때만 2단계 외형 + 이펙트
        {
            SetKitchenVisual(2);
            PlayUpgradePopEffect();
        }

        Debug.Log(
            $"제조실 업그레이드 완료! Lv{Level} / 제조 시간: {CraftTime:0.##}초",
            this
        );
    }

    // -------------------------
    // 외형 전환
    // -------------------------

    void SetKitchenVisual(int level)
    {
        if (level1Object == null || level2Object == null)
        {
            Debug.LogWarning(
                $"{name}: Lv1 또는 Lv2 제조실 오브젝트가 연결되지 않았습니다.",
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



    void PlayUpgradePopEffect()
    {
        // 제조실 루트 오브젝트 위치를 기준으로 생성
        Vector3 effectPosition = transform.position;

        // 별도 위치를 지정했다면 해당 위치를 우선 사용
        if (upgradeEffectPoint != null)
        {
            effectPosition = upgradeEffectPoint.position;
        }

        effectPosition += upgradeEffectOffset;

        KitchenUpgradePopEffect.Play(effectPosition);
    }



    // -------------------------
    // 제조 시스템
    // -------------------------

    void Update()
    {
        GameStateManager gsm = GameStateManager.Instance;

        bool active =
            backpack != null &&
            storehouse != null &&
            gsm != null &&
            gsm.CurrentState == GameState.Day &&
            Contains(backpack.transform.position);

        if (!active)
        {
            Cancel();
            status = null;
            return;
        }

        if (!IsCrafting && !TryStart())
            return;

        elapsed += Time.deltaTime;

        if (elapsed < CraftTime)
            return;

        if (!backpack.TryAdd(ResourceType.Chicken))
        {
            elapsed = CraftTime;
            status = "MAX";
            return;
        }

        ChickenCrafted?.Invoke();

        IsCrafting = false;
        elapsed = 0f;

        TryStart();
    }

    bool TryStart()
    {
        if (backpack.IsFull(ResourceType.Chicken))
        {
            status = "MAX";
            return false;
        }

        if (storehouse.Get(ResourceType.DrugPlant) < drugPlantCost ||
            storehouse.Get(ResourceType.ChickenMeat) < chickenMeatCost)
        {
            status = "재료 부족";
            return false;
        }

        Take(ResourceType.DrugPlant, drugPlantCost);
        Take(ResourceType.ChickenMeat, chickenMeatCost);

        IsCrafting = true;
        elapsed = 0f;
        status = null;

        return true;
    }

    void Cancel()
    {
        if (!IsCrafting)
            return;

        IsCrafting = false;
        elapsed = 0f;

        if (storehouse == null)
            return;

        for (int i = 0; i < drugPlantCost; i++)
            storehouse.TryAdd(ResourceType.DrugPlant);

        for (int i = 0; i < chickenMeatCost; i++)
            storehouse.TryAdd(ResourceType.ChickenMeat);
    }

    void Take(ResourceType type, int count)
    {
        for (int i = 0; i < count; i++)
            storehouse.TryTake(type);
    }

    Transform AreaTransform =>
        craftArea != null ? craftArea : transform;

    bool Contains(Vector3 world)
    {
        Vector3 local =
            AreaTransform.InverseTransformPoint(world);

        return Mathf.Abs(local.x) <= craftAreaSize.x * 0.5f &&
               Mathf.Abs(local.z) <= craftAreaSize.y * 0.5f;
    }

    // -------------------------
    // 월드 UI
    // -------------------------

    void OnGUI()
    {
        if (!DebugWorldGui.IsNear(this, labelShowRadius)) // 사장이 멀면 숨김
        {
            DebugWorldGui.Hide(this);
            return;
        }

        Vector3 world =
            transform.position + Vector3.up * labelHeight;

        string text =
            $"제조실 Lv{Level} ({CraftTime:0.#}초)";

        if (status != null)
            text += $"\n{status}";

        float bottom = DebugWorldGui.Label(
            this,
            world,
            text
        );

        if (!IsCrafting ||
            bottom < 0f ||
            !DebugWorldGui.WorldToGui(world, out Vector2 p))
            return;

        DebugWorldGui.Bar(
            new Vector2(
                p.x,
                bottom + barSize.y * 0.5f + 2f
            ),
            barSize,
            Progress,
            barColor
        );
    }

    void OnDrawGizmos()
    {
        Gizmos.color = new Color(1f, 0.6f, 0.2f);
        Gizmos.matrix = AreaTransform.localToWorldMatrix;

        Gizmos.DrawWireCube(
            Vector3.zero,
            new Vector3(craftAreaSize.x, 0.1f, craftAreaSize.y)
        );
    }
}
