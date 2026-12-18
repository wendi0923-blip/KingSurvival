
using UnityEngine;
using TMPro;

/// <summary>
/// 알바생 전용 고용 발판.
/// 영주가 발판 범위에 들어오면 골드를 일정량씩 투입한다.
/// 비용을 모두 지불하면 미리 배치된 알바생을 활성화하고 고용 발판을 비활성화한다.
/// UpgradeCell과 동일한 월드 UI 및 결제 효과음을 사용한다.
/// </summary>
public class PartTimerHireCell : MonoBehaviour
{
    [Header("고용 대상")]
    [Tooltip("고용할 알바생 오브젝트의 PartTimer 컴포넌트")]
    [SerializeField] private PartTimer partTimer;

    [Header("고용 비용")]
    [SerializeField] private int hireCost = 300;
    [SerializeField] private int goldPerDeposit = 5;
    [SerializeField] private float depositInterval = 0.1f;

    [Header("판정 범위")]
    [SerializeField] private Vector2 areaSize = new Vector2(3f, 3f);

    [Header("참조")]
    [SerializeField] private Backpack backpack;
    [SerializeField] private Wallet wallet;

    [Header("외형")]
    [Tooltip("고용 완료 시 사라질 발판 외형")]
    [SerializeField] private GameObject visual;

    [Header("이펙트")]
    [SerializeField] private bool playHireEffect = true;

    [Header("표시")]
    [SerializeField] private TMP_FontAsset labelFont;
    [SerializeField] private int labelFontSize = 16;
    [SerializeField] private float labelHeight = 1.2f;
    [SerializeField] private float labelShowRadius = 4.5f;

    [SerializeField] private Vector2 barSize = new Vector2(90f, 10f);
    [SerializeField] private Color barColor = new Color(0.95f, 0.8f, 0.2f);

    private int deposited;
    private float timer;
    private bool isHired;

    // 결제 효과음
    private bool paySoundOn;
    private float payingUntil;

    public int Remaining => Mathf.Max(0, hireCost - deposited);

    public float Progress =>
        hireCost > 0 ? (float)deposited / hireCost : 1f;

    void Start()
    {
        if (backpack == null)
            backpack = FindFirstObjectByType<Backpack>();

        if (wallet == null)
            wallet = Wallet.Instance;

        if (partTimer == null)
        {
            Debug.LogError(
                $"{name}: 고용할 PartTimer가 연결되지 않았습니다.",
                this
            );
            return;
        }

        // 게임 시작 시 알바생은 고용 전 상태로 대기
        partTimer.gameObject.SetActive(false);

        if (hireCost <= 0)
            CompleteHire();
    }

    void Update()
    {
        UpdatePaySound();

        if (isHired || partTimer == null)
            return;

        if (wallet == null)
            wallet = Wallet.Instance;

        if (backpack == null || wallet == null)
        {
            timer = 0f;
            return;
        }

        GameStateManager gsm = GameStateManager.Instance;

        if (gsm == null || gsm.CurrentState != GameState.Day)
        {
            timer = 0f;
            return;
        }

        if (!Contains(backpack.transform.position))
        {
            timer = 0f;
            return;
        }

        if (Remaining <= 0)
        {
            CompleteHire();
            return;
        }

        timer += Time.deltaTime;

        while (timer >= depositInterval && !isHired)
        {
            timer -= depositInterval;

            int amount = wallet.TakeUpTo(
                Mathf.Min(
                    Mathf.Max(1, goldPerDeposit),
                    Remaining
                )
            );

            if (amount <= 0)
            {
                timer = 0f;
                break;
            }

            deposited += amount;

            // 실제 골드가 투입된 경우 결제 효과음 유지
            payingUntil = Time.time + depositInterval * 2.5f;

            if (Remaining <= 0)
            {
                CompleteHire();
                break;
            }
        }
    }

    // 골드를 넣는 동안 업그레이드 칸과 같은 지불 소리를 낸다.
    void UpdatePaySound()
    {
        bool on = !isHired && Time.time < payingUntil;

        if (on == paySoundOn)
            return;

        paySoundOn = on;

        if (SFXManager.Instance != null)
            SFXManager.Instance.SetUpgradePaying(on);
    }

    bool Contains(Vector3 world)
    {
        Vector3 local = transform.InverseTransformPoint(world);

        return Mathf.Abs(local.x) <= areaSize.x * 0.5f &&
               Mathf.Abs(local.z) <= areaSize.y * 0.5f;
    }

    /// <summary>
    /// 비용을 모두 지불했을 때 알바생을 고용한다.
    /// </summary>
    void CompleteHire()
    {
        if (isHired || partTimer == null)
            return;

        // 알바생 오브젝트 활성화
        partTimer.gameObject.SetActive(true);

        // 담당 구역 작업 시작
        partTimer.Hire();

        // 경로 설정 등이 잘못되어 고용되지 않았다면 다시 대기
        if (!partTimer.IsHired)
        {
            partTimer.gameObject.SetActive(false);

            Debug.LogError(
                $"{name}: 알바생 고용 실패! PartTimer의 Path와 Work Area 설정을 확인해주세요.",
                this
            );
            return;
        }

        isHired = true;

        // 결제 효과음 정리
        payingUntil = 0f;
        UpdatePaySound();

        // 업그레이드 완료와 같은 소리
        if (SFXManager.Instance != null)
            SFXManager.Instance.PlayScarecrowBuildSFX();

        // 치킨 팝 이펙트 재사용
        if (playHireEffect)
            KitchenUpgradePopEffect.Play(partTimer.transform.position);

        Debug.Log($"{partTimer.name} 고용 완료!", partTimer);

        // 고용 발판 제거
        if (visual != null)
            visual.SetActive(false);

        gameObject.SetActive(false);
    }

    // -------------------------
    // 월드 UI
    // -------------------------

    void OnGUI()
    {
        if (isHired || Remaining <= 0)
        {
            DebugWorldGui.Hide(this);
            return;
        }

        if (!DebugWorldGui.IsNear(this, labelShowRadius))
        {
            DebugWorldGui.Hide(this);
            return;
        }

        Vector3 world =
            transform.position + Vector3.up * labelHeight;

        string text =
            $"알바생 고용\n골드 {Remaining}";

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
        // 발판이 비활성화될 때 결제 효과음 정리
        if (paySoundOn && SFXManager.Instance != null)
            SFXManager.Instance.SetUpgradePaying(false);

        paySoundOn = false;
        payingUntil = 0f;

        DebugWorldGui.Hide(this);
    }

    void OnDestroy()
    {
        DebugWorldGui.Remove(this);
    }

    // -------------------------
    // 기즈모
    // -------------------------

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.matrix = transform.localToWorldMatrix;

        Gizmos.DrawWireCube(
            Vector3.zero,
            new Vector3(areaSize.x, 0.1f, areaSize.y)
        );
    }

    void OnValidate()
    {
        hireCost = Mathf.Max(0, hireCost);
        goldPerDeposit = Mathf.Max(1, goldPerDeposit);
        depositInterval = Mathf.Max(0.01f, depositInterval);
        areaSize.x = Mathf.Max(0.1f, areaSize.x);
        areaSize.y = Mathf.Max(0.1f, areaSize.y);

        labelFontSize = Mathf.Max(1, labelFontSize);
        labelHeight = Mathf.Max(0f, labelHeight);
        labelShowRadius = Mathf.Max(0f, labelShowRadius);

        barSize.x = Mathf.Max(1f, barSize.x);
        barSize.y = Mathf.Max(1f, barSize.y);
    }
}
