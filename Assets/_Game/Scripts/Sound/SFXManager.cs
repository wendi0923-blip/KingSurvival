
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
    [Tooltip("shotgun pump (reload) after each shot")]
    [SerializeField] private AudioClip gunPumpSFX;
    [Tooltip("seconds after the shot before the pump sound")]
    [SerializeField] private float gunPumpDelay = 0.22f;
    [Range(0f, 1f)]
    [SerializeField] private float gunPumpVolume = 0.8f;
    [SerializeField] private AudioClip drugPlantGatherSFX;
    [SerializeField] private AudioClip policeDeathSFX;

    [Tooltip("Chicken hit (every hit)")]
    [SerializeField] private AudioClip chickenHitSFX;

    [Tooltip("upgrade cell paying (loops while paying)")]
    [SerializeField] private AudioClip upgradePaySFX;

    [Range(0f, 1f)]
    [SerializeField] private float upgradePayVolume = 1f;

    [SerializeField] private float upgradePayFadeOut = 0.2f;

    [Header("설정")]
    [Range(0f, 1f)]
    [SerializeField] private float volume = 1f;

    [SerializeField] private AudioSource audioSource;

    [Header("이벤트 연결")]
    [SerializeField] private SalesShop salesShop;
    [SerializeField] private Kitchen kitchen;

    private FacilityManager facilityManager;

    private AudioSource payLoop;
    private Coroutine payFade;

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

        if (salesShop != null)
            salesShop.Sold += OnChickenSold;

        if (kitchen != null)
            kitchen.ChickenCrafted += OnChickenCrafted;

        if (facilityManager != null)
            facilityManager.FacilityBuilt += OnFacilityBuilt;

        // 기존 DeerDied 이벤트 대신 사운드 허용 여부를 전달받는다.
        Deer.DeerDiedWithSfx += OnChickenDied;
    }

    void OnDestroy()
    {
        if (salesShop != null)
            salesShop.Sold -= OnChickenSold;

        if (kitchen != null)
            kitchen.ChickenCrafted -= OnChickenCrafted;

        if (facilityManager != null)
            facilityManager.FacilityBuilt -= OnFacilityBuilt;

        Deer.DeerDiedWithSfx -= OnChickenDied;

        if (Instance == this)
            Instance = null;
    }

    // -------------------------
    // 기존 효과음
    // -------------------------

    // 치킨 사망
    void OnChickenDied(bool playSfx)
    {
        if (!playSfx)
            return;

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
            PlaySFX(scarecrowBuildSFX);
    }

    // -------------------------
    // 추가 효과음
    // -------------------------

    public void PlayChickenGunSFX()
    {
        PlaySFX(chickenGunSFX);
        if (gunPumpSFX != null) StartCoroutine(PlayPumpLater());
    }

    System.Collections.IEnumerator PlayPumpLater()
    {
        yield return new WaitForSeconds(gunPumpDelay);
        if (audioSource != null) audioSource.PlayOneShot(gunPumpSFX, volume * gunPumpVolume);
    }

    public void PlayDrugPlantGatherSFX()
    {
        PlaySFX(drugPlantGatherSFX);
    }

    public void PlayPoliceDeathSFX()
    {
        PlaySFX(policeDeathSFX);
    }

    public void PlayChickenHitSFX()
    {
        PlaySFX(chickenHitSFX);
    }

    // -------------------------
    // 허수아비 건설 및 업그레이드
    // -------------------------

    public void PlayScarecrowBuildSFX()
    {
        PlaySFX(scarecrowBuildSFX);
    }

    // -------------------------
    // 업그레이드 결제 루프
    // -------------------------

    public void SetUpgradePaying(bool paying)
    {
        if (upgradePaySFX == null)
            return;

        if (payLoop == null)
        {
            payLoop = gameObject.AddComponent<AudioSource>();
            payLoop.playOnAwake = false;
            payLoop.loop = true;
            payLoop.spatialBlend = 0f;

            if (audioSource != null)
                payLoop.outputAudioMixerGroup =
                    audioSource.outputAudioMixerGroup;
        }

        if (payFade != null)
        {
            StopCoroutine(payFade);
            payFade = null;
        }

        if (paying)
        {
            payLoop.clip = upgradePaySFX;
            payLoop.volume = volume * upgradePayVolume;

            if (!payLoop.isPlaying)
                payLoop.Play();
        }
        else if (payLoop.isPlaying)
        {
            payFade = StartCoroutine(FadeOutPayLoop());
        }
    }

    System.Collections.IEnumerator FadeOutPayLoop()
    {
        float start = payLoop.volume;
        float t = 0f;

        while (t < upgradePayFadeOut)
        {
            t += Time.unscaledDeltaTime;

            payLoop.volume = Mathf.Lerp(
                start,
                0f,
                t / Mathf.Max(0.01f, upgradePayFadeOut)
            );

            yield return null;
        }

        payLoop.Stop();
        payFade = null;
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
