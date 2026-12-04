
using UnityEngine;
using TMPro;

/// <summary>
/// 업그레이드 칸. 낮(영업) + 영주가 칸 안이면 투입 간격마다 소지금에서 골드를 단위만큼 받는다.
/// 소지금이 모자라면 가진 만큼만 받고 멈춘다. 떠났다 돌아와도 투입량은 유지된다.
/// 다 채우면 결과(시설 건설 / 창고 확장 / 제조실 업그레이드)를 적용하고, 칸을 숨기고, 다음 칸을 연다.
/// 위치는 이 오브젝트의 Transform.
/// </summary>
public class UpgradeCell : MonoBehaviour
{
    [Header("칸 데이터")]
    [Tooltip("필요 골드")]
    [SerializeField] private int requiredAmount = 100;

    [Tooltip("완료 시 지을 시설. 비우면 짓지 않음")]
    [SerializeField] private FacilityData resultFacility;

    [Tooltip("완료 시 창고 상한 증가량 (창고 확장). 0이면 없음")]
    [SerializeField] private int storageCapacityBonus;

    [Tooltip("완료 시 제조실 업그레이드 (제조 시간 단축)")]
    [SerializeField] private bool upgradeKitchen;

    [Tooltip("완료 후 열 칸. 비우면 없음")]
    [SerializeField] private UpgradeCell nextCell;

    [Tooltip("게임 시작 시 열린 상태인지")]
    [SerializeField] private bool openOnStart;

    [Header("판정 · 투입")]
    [Tooltip("진입 판정 영역 (XZ)")]
    [SerializeField] private Vector2 areaSize = new Vector2(3f, 3f);

    [SerializeField] private float depositInterval = 0.1f;

    [Tooltip("한 번에 넣는 골드")]
    [SerializeField] private int goldPerDeposit = 5;

    [Header("참조 (비우면 씬에서 찾음)")]
    [Tooltip("영주 위치 판정용")]
    [SerializeField] private Backpack backpack;

    [SerializeField] private Wallet wallet;
    [SerializeField] private Storehouse storehouse;
    [SerializeField] private Kitchen kitchen;
    [SerializeField] private FacilityManager facilityManager;

    [Tooltip("열림/숨김을 바꿀 겉모습")]
    [SerializeField] private GameObject visual;

    [Header("표시")]
    [SerializeField] private TMP_FontAsset labelFont;
    [SerializeField] private int labelFontSize = 16;
    [SerializeField] private float labelHeight = 1.2f;
    [SerializeField] private Vector2 barSize = new Vector2(90f, 10f);
    [SerializeField] private Color barColor = new Color(0.95f, 0.8f, 0.2f);

    public bool IsOpen { get; private set; }
    public bool IsCompleted { get; private set; }
    public bool IsLordInside { get; private set; }
    public int Remaining { get; private set; }

    public int RequiredAmount => requiredAmount;

    public float Progress =>
        requiredAmount > 0
            ? 1f - (float)Remaining / requiredAmount
            : 1f;

    private float timer;

    void Start()
    {
        if (backpack == null)
            backpack = FindFirstObjectByType<Backpack>();

        if (wallet == null)
            wallet = Wallet.Instance;

        if (storehouse == null)
            storehouse = Storehouse.Instance;

        if (kitchen == null)
            kitchen = FindFirstObjectByType<Kitchen>();

        if (facilityManager == null)
            facilityManager = FacilityManager.Instance;

        Remaining = requiredAmount;

        if (!IsOpen)
            SetOpen(openOnStart);
    }

    public void SetOpen(bool open)
    {
        IsOpen = open && !IsCompleted;

        if (visual != null)
            visual.SetActive(IsOpen);

        if (!IsOpen)
            DebugWorldGui.Hide(this);
    }

    void Update()
    {
        IsLordInside =
            IsOpen &&
            backpack != null &&
            Contains(backpack.transform.position);

        GameStateManager gsm = GameStateManager.Instance;

        if (!IsLordInside ||
            wallet == null ||
            gsm == null ||
            gsm.CurrentState != GameState.Day)
        {
            timer = 0f;
            return;
        }

        timer += Time.deltaTime;

        while (timer >= depositInterval && !IsCompleted)
        {
            timer -= depositInterval;

            int taken = wallet.TakeUpTo(
                Mathf.Min(
                    Mathf.Max(1, goldPerDeposit),
                    Remaining
                )
            );

            if (taken <= 0)
            {
                timer = 0f;
                break;
            }

            Remaining -= taken;

            if (Remaining <= 0)
                Complete();
        }
    }

    bool Contains(Vector3 world)
    {
        Vector3 local = transform.InverseTransformPoint(world);

        return Mathf.Abs(local.x) <= areaSize.x * 0.5f
            && Mathf.Abs(local.z) <= areaSize.y * 0.5f;
    }

    void Complete()
    {
        Remaining = 0;
        IsCompleted = true;

        // 완료 즉시 라벨 숨김
        SetOpen(false);

        if (resultFacility != null)
        {
            if (facilityManager != null)
            {
                facilityManager.Build(
                    resultFacility,
                    transform.position
                );
            }
            else
            {
                Debug.LogWarning(
                    $"{name}: FacilityManager가 없어 시설을 짓지 못했습니다.",
                    this
                );
            }
        }

        // 창고 확장
        if (storageCapacityBonus > 0)
        {
            if (storehouse != null)
            {
                storehouse.IncreaseCapacity(storageCapacityBonus);

                // 업그레이드 성공 효과음
                if (SFXManager.Instance != null)
                    SFXManager.Instance.PlayScarecrowBuildSFX();
            }
            else
            {
                Debug.LogWarning(
                    $"{name}: Storehouse가 없어 창고 확장을 적용하지 못했습니다.",
                    this
                );
            }
        }

        // 제조실 업그레이드
        if (upgradeKitchen)
        {
            if (kitchen != null)
            {
                kitchen.Upgrade();

                // 업그레이드 성공 효과음
                if (SFXManager.Instance != null)
                    SFXManager.Instance.PlayScarecrowBuildSFX();
            }
            else
            {
                Debug.LogWarning(
                    $"{name}: Kitchen이 없어 제조실 업그레이드를 적용하지 못했습니다.",
                    this
                );
            }
        }

        if (nextCell != null)
            nextCell.SetOpen(true);
    }

    string ResultName()
    {
        if (resultFacility != null)
            return resultFacility.displayName;

        if (storageCapacityBonus > 0)
            return "창고 확장";

        return upgradeKitchen
            ? "제조실 업그레이드"
            : "";
    }

    void OnGUI()
    {
        if (!IsOpen)
        {
            DebugWorldGui.Hide(this);
            return;
        }

        Vector3 world =
            transform.position + Vector3.up * labelHeight;

        string text =
            $"{ResultName()}\n골드 {Remaining}";

        float bottom = DebugWorldGui.Label(
            this,
            world,
            text,
            labelFont,
            labelFontSize
        );

        if (bottom < 0f ||
            !DebugWorldGui.WorldToGui(world, out Vector2 p))
        {
            return;
        }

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

    void OnDisable()
    {
        DebugWorldGui.Hide(this);
    }

    void OnDestroy()
    {
        DebugWorldGui.Remove(this);
    }

    void OnDrawGizmos()
    {
        Gizmos.color = IsCompleted ? Color.gray : Color.yellow;
        Gizmos.matrix = transform.localToWorldMatrix;

        Gizmos.DrawWireCube(
            Vector3.zero,
            new Vector3(areaSize.x, 0.1f, areaSize.y)
        );
    }
}
