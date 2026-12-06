
using UnityEngine;

/// <summary>
/// 게임 효과음 관리.
/// 치킨 사망, 판매, 제작, 허수아비 건설,
/// 치킨총 발사, 마약식물 수집, 경찰 사망 효과음을 담당한다.
/// </summary>
public class SFXManager : MonoBehaviour
{
    public static SFXManager Instance { get; private set; }

    [Header("기존 효과음")]
    [SerializeField] private AudioClip chickenDeathSFX;
    [SerializeField] private AudioClip chickenSellSFX;
    [SerializeField] private AudioClip chickenCraftSFX;
    [SerializeField] private AudioClip scarecrowBuildSFX;

    [Header("추가 효과음")]
    [SerializeField] private AudioClip chickenGunSFX;
    [SerializeField] private AudioClip drugPlantGatherSFX;
    [SerializeField] private AudioClip policeDeathSFX;

    [Tooltip("Chicken hit (every hit)")]
    [SerializeField] private AudioClip chickenHitSFX;

    [Header("설정")]
    [Range(0f, 1f)]
    [SerializeField] private float volume = 1f;

    [SerializeField] private AudioSource audioSource;

    [Header("이벤트 연결")]
    [SerializeField] private SalesShop salesShop;
    [SerializeField] private Kitchen kitchen;

    private FacilityManager facilityManager;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();

        if (audioSource == null)
            audioSource = gameObject.AddComponent<AudioSource>();

        audioSource.playOnAwake = false;
        audioSource.loop = false;
        audioSource.spatialBlend = 0f;
        audioSource.mute = false;
    }

    void Start()
    {
        if (salesShop == null)
            salesShop = FindFirstObjectByType<SalesShop>();

        if (kitchen == null)
            kitchen = FindFirstObjectByType<Kitchen>();

        facilityManager = FacilityManager.Instance;

        // 치킨 판매 이벤트
        if (salesShop != null)
            salesShop.Sold += OnChickenSold;

        // 치킨 제작 이벤트
        if (kitchen != null)
            kitchen.ChickenCrafted += OnChickenCrafted;

        // 허수아비 건설 이벤트
        if (facilityManager != null)
            facilityManager.FacilityBuilt += OnFacilityBuilt;

        // 치킨 사망 이벤트
        Deer.DeerDied += OnChickenDied;
    }

    void OnDestroy()
    {
        if (salesShop != null)
            salesShop.Sold -= OnChickenSold;

        if (kitchen != null)
            kitchen.ChickenCrafted -= OnChickenCrafted;

        if (facilityManager != null)
            facilityManager.FacilityBuilt -= OnFacilityBuilt;

        Deer.DeerDied -= OnChickenDied;

        if (Instance == this)
            Instance = null;
    }

    // -------------------------
    // 기존 효과음
    // -------------------------

    // 치킨 사망
    void OnChickenDied()
    {
        PlaySFX(chickenDeathSFX);
    }

    // 치킨 판매
    void OnChickenSold()
    {
        PlaySFX(chickenSellSFX);
    }

    // 치킨 제작
    void OnChickenCrafted()
    {
        PlaySFX(chickenCraftSFX);
    }

    // 시설 건설
    void OnFacilityBuilt(FacilityManager.BuiltFacility facility)
    {
        if (facility.Data.type == FacilityType.ScarecrowTurret)
        {
            PlaySFX(scarecrowBuildSFX);
        }
    }

    // -------------------------
    // 추가 효과음
    // -------------------------

    // 치킨총 발사
    public void PlayChickenGunSFX()
    {
        PlaySFX(chickenGunSFX);
    }

    // 마약식물 수집
    public void PlayDrugPlantGatherSFX()
    {
        PlaySFX(drugPlantGatherSFX);
    }

    // 경찰 사망
    public void PlayPoliceDeathSFX()
    {
        PlaySFX(policeDeathSFX);
    }

    // 치킨 피격
    public void PlayChickenHitSFX()
    {
        PlaySFX(chickenHitSFX);
    }

    // -------------------------
    // 허수아비 건설 및 업그레이드 효과음
    // -------------------------

    // 창고 확장 및 제조실 업그레이드 등에서 호출
    public void PlayScarecrowBuildSFX()
    {
        PlaySFX(scarecrowBuildSFX);
    }

    // -------------------------
    // 공통 효과음 재생
    // -------------------------

    void PlaySFX(AudioClip clip)
    {
        if (clip == null || audioSource == null)
            return;

        audioSource.PlayOneShot(clip, volume);
    }
}
