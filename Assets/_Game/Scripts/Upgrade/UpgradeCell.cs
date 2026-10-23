using UnityEngine;

/// <summary>
/// 업그레이드 칸. 낮 + 영주가 칸 안이면 투입 간격마다 1개씩 받는다. 등짐에서 먼저 쓰고, 모자라면 창고에서 뺀다.
/// 다 채우면 결과(시설 건설 / 창고 확장)를 적용하고, 칸을 숨기고, 다음 칸을 연다. 위치는 이 오브젝트의 Transform.
/// </summary>
public class UpgradeCell : MonoBehaviour
{
    [Header("칸 데이터")]
    [SerializeField] private ResourceType requiredResource = ResourceType.Bamboo;
    [SerializeField] private int requiredAmount = 10;
    [Tooltip("완료 시 지을 시설. 비우면 짓지 않음")]
    [SerializeField] private FacilityData resultFacility;
    [Tooltip("완료 시 창고 상한 증가량 (창고 확장). 0이면 없음")]
    [SerializeField] private int storageCapacityBonus;
    [Tooltip("완료 후 열 칸. 비우면 없음")]
    [SerializeField] private UpgradeCell nextCell;
    [Tooltip("게임 시작 시 열린 상태인지")]
    [SerializeField] private bool openOnStart;

    [Header("판정 · 투입")]
    [Tooltip("진입 판정 영역 (XZ)")]
    [SerializeField] private Vector2 areaSize = new Vector2(3f, 3f);
    [SerializeField] private float depositInterval = 0.1f;

    [Header("참조 (비우면 씬에서 찾음)")]
    [SerializeField] private Backpack backpack;
    [SerializeField] private Storehouse storehouse;
    [SerializeField] private FacilityManager facilityManager;
    [Tooltip("열림/숨김을 바꿀 겉모습")]
    [SerializeField] private GameObject visual;

    [Header("표시")]
    [SerializeField] private float labelHeight = 1.2f;
    [SerializeField] private Vector2 barSize = new Vector2(90f, 10f);
    [SerializeField] private Color barColor = new Color(0.95f, 0.8f, 0.2f);

    public bool IsOpen { get; private set; }
    public bool IsCompleted { get; private set; }
    public bool IsLordInside { get; private set; }
    public int Remaining { get; private set; }
    public int RequiredAmount => requiredAmount;
    public float Progress => requiredAmount > 0 ? 1f - (float)Remaining / requiredAmount : 1f;

    private float timer;

    void Start()
    {
        if (backpack == null) backpack = FindFirstObjectByType<Backpack>();
        if (storehouse == null) storehouse = Storehouse.Instance;
        if (facilityManager == null) facilityManager = FacilityManager.Instance;

        Remaining = requiredAmount;
        if (!IsOpen) SetOpen(openOnStart);
    }

    public void SetOpen(bool open)
    {
        IsOpen = open && !IsCompleted;
        if (visual != null) visual.SetActive(IsOpen);
    }

    void Update()
    {
        IsLordInside = IsOpen && backpack != null && Contains(backpack.transform.position);
        GameStateManager gsm = GameStateManager.Instance;
        if (!IsLordInside || gsm == null || gsm.CurrentState != GameState.Day)
        {
            timer = 0f;
            return;
        }

        timer += Time.deltaTime;
        while (timer >= depositInterval && !IsCompleted)
        {
            timer -= depositInterval;
            if (!TakeOne())
            {
                timer = 0f;
                break;
            }

            Remaining--;
            if (Remaining <= 0) Complete();
        }
    }

    /// <summary>등짐에서 먼저, 없으면 창고에서 1개 꺼낸다.</summary>
    bool TakeOne()
    {
        if (backpack.TryTake(requiredResource)) return true;
        return storehouse != null && storehouse.TryTake(requiredResource);
    }

    bool Contains(Vector3 world)
    {
        Vector3 local = transform.InverseTransformPoint(world);
        return Mathf.Abs(local.x) <= areaSize.x * 0.5f && Mathf.Abs(local.z) <= areaSize.y * 0.5f;
    }

    void Complete()
    {
        Remaining = 0;
        IsCompleted = true;
        SetOpen(false);

        if (resultFacility != null)
        {
            if (facilityManager != null) facilityManager.Build(resultFacility, transform.position);
            else Debug.LogWarning($"{name}: FacilityManager가 없어 시설을 짓지 못했습니다.", this);
        }

        if (storageCapacityBonus > 0)
        {
            if (storehouse != null) storehouse.IncreaseCapacity(storageCapacityBonus);
            else Debug.LogWarning($"{name}: Storehouse가 없어 창고 확장을 적용하지 못했습니다.", this);
        }

        if (nextCell != null) nextCell.SetOpen(true);
    }

    string ResultName()
    {
        if (resultFacility != null) return resultFacility.displayName;
        return storageCapacityBonus > 0 ? "창고 확장" : "";
    }

    void OnGUI()
    {
        if (!IsOpen) return;

        Vector3 world = transform.position + Vector3.up * labelHeight;
        string text = $"{ResultName()}\n{requiredResource.DisplayName()} {Remaining}";
        float bottom = DebugWorldGui.Label(world, text);
        if (bottom < 0f || !DebugWorldGui.WorldToGui(world, out Vector2 p)) return;

        DebugWorldGui.Bar(new Vector2(p.x, bottom + barSize.y * 0.5f + 2f), barSize, Progress, barColor);
    }

    void OnDrawGizmos()
    {
        Gizmos.color = IsCompleted ? Color.gray : Color.yellow;
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.DrawWireCube(Vector3.zero, new Vector3(areaSize.x, 0.1f, areaSize.y));
    }
}
