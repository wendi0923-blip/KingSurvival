
using UnityEngine;

/// <summary>
/// 제조실. 낮(영업)에 영주가 제조 영역 안에 서 있으면 창고 재료로 치킨을 만들어 등짐에 쌓는다.
/// 시작할 때 재료를 한꺼번에 빼고, 제조 시간이 지나면 치킨 1개를 등짐에 넣고 다음 제조를 시작한다.
/// 영역을 나가면 진행 시간을 초기화하고 뺀 재료를 돌려준다(임시).
/// 업그레이드(Upgrade)는 제조 시간 배율 한 곳에서만 적용한다.
/// </summary>
public class Kitchen : MonoBehaviour
{
    [Header("레시피 (치킨 1개)")]
    [SerializeField] private int drugPlantCost = 2;
    [SerializeField] private int chickenMeatCost = 1;
    [SerializeField] private float craftTime = 3f;
    [Tooltip("단계별 제조 시간 배율. [0]이 기본(Lv1)")]
    [SerializeField] private float[] craftTimeMultipliers = { 1f, 0.7f, 0.5f };

    [Header("제조 영역")]
    [Tooltip("영역 중심. 비우면 이 오브젝트 위치")]
    [SerializeField] private Transform craftArea;
    [SerializeField] private Vector2 craftAreaSize = new Vector2(3f, 3f);

    [Header("참조 (비우면 씬에서 찾음)")]
    [SerializeField] private Backpack backpack;
    [SerializeField] private Storehouse storehouse;

    [Header("표시")]
    [SerializeField] private float labelHeight = 3.8f;
    [SerializeField] private Vector2 barSize = new Vector2(90f, 10f);
    [SerializeField] private Color barColor = new Color(0.95f, 0.6f, 0.2f);

    // 치킨 제작 성공 이벤트
    public event System.Action ChickenCrafted;

    public int Level => 1 + upgradeCount;
    public float CraftTime => craftTime * Multiplier;
    public bool IsCrafting { get; private set; }
    /// <summary>정지 이유 ('재료 부족', 'MAX'), 없으면 null (말풍선 라벨용)</summary>
    public string Status => status;
    public float Progress => IsCrafting && CraftTime > 0f ? Mathf.Clamp01(elapsed / CraftTime) : 0f;

    float Multiplier
    {
        get
        {
            if (craftTimeMultipliers == null || craftTimeMultipliers.Length == 0) return 1f;
            return craftTimeMultipliers[Mathf.Min(upgradeCount, craftTimeMultipliers.Length - 1)];
        }
    }

    private int upgradeCount;
    private float elapsed;
    private string status;

    void Start()
    {
        if (backpack == null) backpack = FindFirstObjectByType<Backpack>();
        if (storehouse == null) storehouse = Storehouse.Instance;
    }

    /// <summary>제조실 업그레이드. 제조 시간 배율이 다음 단계로 바뀐다.</summary>
    public void Upgrade() => upgradeCount++;

    void Update()
    {
        GameStateManager gsm = GameStateManager.Instance;
        bool active = backpack != null && storehouse != null && gsm != null && gsm.CurrentState == GameState.Day
            && Contains(backpack.transform.position);
        if (!active)
        {
            Cancel();
            status = null;
            return;
        }

        if (!IsCrafting && !TryStart()) return;

        elapsed += Time.deltaTime;
        if (elapsed < CraftTime) return;

        // 등짐이 가득 차 넣지 못하면 다 된 상태로 기다린다
        if (!backpack.TryAdd(ResourceType.Chicken))
        {
            elapsed = CraftTime;
            status = "MAX";
            return;
        }

        // 치킨 제작 성공 이벤트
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
        if (storehouse.Get(ResourceType.DrugPlant) < drugPlantCost || storehouse.Get(ResourceType.ChickenMeat) < chickenMeatCost)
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

    /// <summary>진행 중이던 제조를 취소하고 재료를 돌려준다.</summary>
    void Cancel()
    {
        if (!IsCrafting) return;

        IsCrafting = false;
        elapsed = 0f;
        if (storehouse == null) return;
        for (int i = 0; i < drugPlantCost; i++) storehouse.TryAdd(ResourceType.DrugPlant);
        for (int i = 0; i < chickenMeatCost; i++) storehouse.TryAdd(ResourceType.ChickenMeat);
    }

    void Take(ResourceType type, int count)
    {
        for (int i = 0; i < count; i++) storehouse.TryTake(type);
    }

    Transform AreaTransform => craftArea != null ? craftArea : transform;

    bool Contains(Vector3 world)
    {
        Vector3 local = AreaTransform.InverseTransformPoint(world);
        return Mathf.Abs(local.x) <= craftAreaSize.x * 0.5f && Mathf.Abs(local.z) <= craftAreaSize.y * 0.5f;
    }

    void OnGUI()
    {
        if (WorldLabel.Covers(this)) return; // Canvas 말풍선 라벨이 대신 표시
        Vector3 world = transform.position + Vector3.up * labelHeight;
        string text = $"제조실 Lv{Level} ({CraftTime:0.#}초)";
        if (status != null) text += $"\n{status}";
        float bottom = DebugWorldGui.Label(world, text);
        if (!IsCrafting || bottom < 0f || !DebugWorldGui.WorldToGui(world, out Vector2 p)) return;

        DebugWorldGui.Bar(new Vector2(p.x, bottom + barSize.y * 0.5f + 2f), barSize, Progress, barColor);
    }

    void OnDrawGizmos()
    {
        Gizmos.color = new Color(1f, 0.6f, 0.2f);
        Gizmos.matrix = AreaTransform.localToWorldMatrix;
        Gizmos.DrawWireCube(Vector3.zero, new Vector3(craftAreaSize.x, 0.1f, craftAreaSize.y));
    }
}
