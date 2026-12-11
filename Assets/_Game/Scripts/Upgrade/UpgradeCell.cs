
using UnityEngine;
using TMPro;

/// <summary>
/// 고정형 업그레이드 칸.
/// 시설·스탯마다 칸이 하나씩 있고, 내부 단계(Lv0~)만 오른다.
/// 영업(낮) + 사장이 칸 안 + 소지금이 있으면 투입 간격마다 골드를 넣는다.
/// 칸을 떠나도 넣은 양은 남는다.
/// 비용을 다 채우면 단계 +1, 효과 적용, 같은 칸에 다음 단계 비용을 띄운다.
/// 최대 단계면 칸을 숨긴다.
/// </summary>
public class UpgradeCell : MonoBehaviour
{
    [Header("칸 데이터")]
    [SerializeField] private UpgradeData data;

    [Tooltip("포탑 슬롯 칸만: 포탑을 세울 자리. 칸은 이 옆에 둔다")]
    [SerializeField] private Transform turretSlot;

    [Header("판정 · 투입")]
    [Tooltip("진입 판정 영역 (XZ)")]
    [SerializeField] private Vector2 areaSize = new Vector2(3f, 3f);

    [SerializeField] private float depositInterval = 0.1f;

    [Tooltip("한 번에 넣는 골드")]
    [SerializeField] private int goldPerDeposit = 5;

    [Header("참조 (비우면 씬에서 찾음)")]
    [Tooltip("사장 위치 판정용")]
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
    [Tooltip("사장이 이 거리(수평) 안에 있을 때만 라벨 표시. 0이면 항상 표시")]
    [SerializeField] private float labelShowRadius = 4.5f;
    [SerializeField] private Vector2 barSize = new Vector2(90f, 10f);
    [SerializeField] private Color barColor = new Color(0.95f, 0.8f, 0.2f);

    public UpgradeData Data => data;

    // 내부 단계는 기존처럼 0부터 유지
    public int Level { get; private set; }

    // 제조실·창고만 표시 레벨을 1부터 시작
    public int DisplayLevel =>
        data is KitchenUpgradeData || data is StoreUpgradeData
            ? Level + 1
            : Level;

    public bool IsMaxLevel =>
        data == null || Level >= data.MaxLevel;

    public bool IsUnlocked =>
        !(data is TurretSlotUpgradeData slot) ||
        Day > slot.unlockAfterRaid;

    public bool IsOpen { get; private set; }

    public bool IsLordInside { get; private set; }

    /// <summary>다음 단계 비용</summary>
    public int RequiredAmount =>
        data != null ? data.CostFor(Level + 1) : 0;

    /// <summary>다음 단계까지 남은 골드</summary>
    public int Remaining =>
        Mathf.Max(0, RequiredAmount - deposited);

    /// <summary>칸 이름</summary>
    public string Title =>
        data == null
            ? name
            : (string.IsNullOrEmpty(data.displayName)
                ? data.cellId
                : data.displayName);

    public float Progress =>
        RequiredAmount > 0
            ? (float)deposited / RequiredAmount
            : 1f;

    private int deposited;
    private float timer;
    private ScarecrowTurret turret;
    private LordMovement lordMovement;
    private LordShotgun lordShotgun;
    private LordHealth lordHealth;

    static int Day =>
        GameStateManager.Instance != null
            ? GameStateManager.Instance.Day
            : 1;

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

        lordMovement = FindFirstObjectByType<LordMovement>();
        lordShotgun = FindFirstObjectByType<LordShotgun>();
        lordHealth = FindFirstObjectByType<LordHealth>();

        if (data == null)
            Debug.LogWarning(
                $"{name}: 업그레이드 데이터가 비어 있습니다.",
                this
            );

        // 내부 단계 0 = 실제 제조실·창고 Lv1
        Level = 0;
        ApplyLevel(true);
        RefreshOpen();
    }

    /// <summary>해금·최대 단계에 맞춰 칸을 보이거나 숨긴다.</summary>
    void RefreshOpen()
    {
        bool open =
            data != null &&
            !IsMaxLevel &&
            IsUnlocked;

        if (open == IsOpen &&
            visual != null &&
            visual.activeSelf == open)
            return;

        IsOpen = open;

        if (visual != null)
            visual.SetActive(open);

        if (!open)
            DebugWorldGui.Hide(this);
    }

    // -------------------------
    // 업그레이드 지불 소리
    // -------------------------

    private float payingUntil;
    private bool paySoundOn;

    void UpdatePaySound()
    {
        bool on =
            IsOpen &&
            Time.time < payingUntil;

        if (on == paySoundOn)
            return;

        paySoundOn = on;

        if (SFXManager.Instance != null)
            SFXManager.Instance.SetUpgradePaying(on);
    }

    // -------------------------
    // 골드 투입
    // -------------------------

    void Update()
    {
        RefreshOpen();
        UpdatePaySound();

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

        while (timer >= depositInterval && IsOpen)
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

            deposited += taken;
            payingUntil = Time.time + depositInterval * 2.5f;

            if (Remaining <= 0)
                LevelUp();
        }
    }

    bool Contains(Vector3 world)
    {
        Vector3 local =
            transform.InverseTransformPoint(world);

        return Mathf.Abs(local.x) <= areaSize.x * 0.5f &&
               Mathf.Abs(local.z) <= areaSize.y * 0.5f;
    }

    // -------------------------
    // 단계 올리기 · 효과
    // -------------------------

    void LevelUp()
    {
        deposited = 0;
        Level++;

        ApplyLevel(false);

        Debug.Log(
            $"[업그레이드] {data.cellId} Lv{DisplayLevel}" +
            (IsMaxLevel ? " (최대)" : $" / 다음 비용 {RequiredAmount}"),
            this
        );

        RefreshOpen();
    }

    /// <summary>
    /// 현재 단계 효과를 대상에 넣는다.
    /// initial이면 시작 시 내부 Lv0 적용 (소리·이펙트 없음).
    /// </summary>
    void ApplyLevel(bool initial)
    {
        switch (data)
        {
            case StoreUpgradeData store:
                if (storehouse != null)
                    storehouse.SetUpgrade(
                        Level,
                        store.StorageCapAt(Level)
                    );
                else
                    Missing("Storehouse");
                break;

            case KitchenUpgradeData kd:
                if (kitchen == null)
                {
                    Missing("Kitchen");
                    break;
                }

                if (initial)
                {
                    kitchen.Configure(
                        kd.CraftTimeAt(0),
                        KitchenMultipliers(kd)
                    );
                }
                else
                {
                    kitchen.Upgrade();
                }
                break;

            case TurretSlotUpgradeData slot:
                ApplyTurret(slot);
                return;

            case PlayerStatUpgradeData ply:
                ApplyPlayerStat(ply);
                break;
        }

        if (!initial && SFXManager.Instance != null)
            SFXManager.Instance.PlayScarecrowBuildSFX();
    }

    static float[] KitchenMultipliers(KitchenUpgradeData kd)
    {
        float baseTime =
            Mathf.Max(0.01f, kd.CraftTimeAt(0));

        int count =
            Mathf.Max(1, kd.MaxLevel + 1);

        float[] multipliers = new float[count];

        for (int i = 0; i < count; i++)
        {
            multipliers[i] =
                kd.CraftTimeAt(i) / baseTime;
        }

        return multipliers;
    }

    // -------------------------
    // 포탑 업그레이드
    // -------------------------

    void ApplyTurret(TurretSlotUpgradeData slot)
    {
        if (Level < 1)
            return;

        if (turret == null)
        {
            if (facilityManager == null || slot.facility == null)
            {
                Missing(
                    facilityManager == null
                        ? "FacilityManager"
                        : "포탑 FacilityData"
                );
                return;
            }

            Vector3 at =
                turretSlot != null
                    ? turretSlot.position
                    : transform.position;

            FacilityManager.BuiltFacility built =
                facilityManager.Build(slot.facility, at);

            turret =
                built.Instance.GetComponentInChildren<ScarecrowTurret>();
        }

        if (turret != null && slot.stats != null)
        {
            turret.SetStats(
                slot.stats.DamageAt(Level),
                slot.stats.AttackIntervalAt(Level),
                slot.stats.RangeAt(Level)
            );
        }
    }

    // -------------------------
    // 플레이어 능력치 업그레이드
    // -------------------------

    void ApplyPlayerStat(PlayerStatUpgradeData ply)
    {
        float value = ply.ValueAt(Level);

        switch (ply.stat)
        {
            case PlayerStatType.moveSpeed:
                if (lordMovement != null)
                    lordMovement.MoveSpeed = value;
                else
                    Missing("LordMovement");
                break;

            case PlayerStatType.backpackRatio:
                if (backpack != null)
                    backpack.StorageRatio = value;
                else
                    Missing("Backpack");
                break;

            case PlayerStatType.shotDamage:
                if (lordShotgun != null)
                    lordShotgun.Damage = value;
                else
                    Missing("LordShotgun");
                break;

            case PlayerStatType.shotInterval:
                if (lordShotgun != null)
                    lordShotgun.FireInterval = value;
                else
                    Missing("LordShotgun");
                break;

            case PlayerStatType.maxHealth:
                if (lordHealth != null)
                    lordHealth.SetMaxHealth(Mathf.RoundToInt(value));
                else
                    Missing("LordHealth");
                break;
        }
    }

    void Missing(string what)
    {
        Debug.LogWarning(
            $"{name}: {what}이(가) 없어 업그레이드 효과를 적용하지 못했습니다.",
            this
        );
    }

    // -------------------------
    // 월드 UI
    // -------------------------

    void OnGUI()
    {
        if (!IsOpen ||
            !DebugWorldGui.IsNear(this, labelShowRadius))
        {
            DebugWorldGui.Hide(this);
            return;
        }

        Vector3 world =
            transform.position + Vector3.up * labelHeight;

        string text =
            $"{Title} Lv{DisplayLevel}\n골드 {Remaining}";

        float bottom = DebugWorldGui.Label(
            this,
            world,
            text,
            labelFont,
            labelFontSize
        );

        if (bottom < 0f ||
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

    // -------------------------
    // 정리
    // -------------------------

    void OnDisable()
    {
        if (paySoundOn && SFXManager.Instance != null)
            SFXManager.Instance.SetUpgradePaying(false);

        paySoundOn = false;

        DebugWorldGui.Hide(this);
    }

    void OnDestroy()
    {
        DebugWorldGui.Remove(this);
    }

    // -------------------------
    // 기즈모
    // -------------------------

    void OnDrawGizmos()
    {
        Gizmos.color =
            Application.isPlaying && !IsOpen
                ? Color.gray
                : Color.yellow;

        Gizmos.matrix = transform.localToWorldMatrix;

        Gizmos.DrawWireCube(
            Vector3.zero,
            new Vector3(areaSize.x, 0.1f, areaSize.y)
        );

        if (turretSlot != null)
        {
            Gizmos.matrix = Matrix4x4.identity;
            Gizmos.color = new Color(1f, 0.5f, 0.1f);

            Gizmos.DrawWireCube(
                turretSlot.position + Vector3.up * 0.75f,
                new Vector3(1.5f, 1.5f, 1.5f)
            );
        }
    }
}
