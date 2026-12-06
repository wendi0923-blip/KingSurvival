using UnityEngine;

/// <summary>
/// 사장 샷건. 급습(밤) 중 사거리 안에 경찰이 있으면 발사 간격마다 사장이 바라보는 방향으로 치킨 투사체를 직선으로 쏜다.
/// 유도하지 않으므로 경찰 쪽을 바라봐야 맞는다. 여러 발이면 퍼짐 각도 안에 고르게 나간다.
/// 이동 중에도 쏘고, 치킨(탄약)은 소모하지 않는다 (임시). 체포되면 쏘지 않는다.
/// </summary>
public class LordShotgun : MonoBehaviour
{
    [Tooltip("사거리. 이 안에 경찰이 있을 때만 쏘고, 투사체도 이 거리까지 날아간다")]
    [SerializeField] private float range = 8f;
    [Tooltip("발사 간격 (초)")]
    [SerializeField] private float fireInterval = 0.6f;
    [Tooltip("투사체 한 발 피해")]
    [SerializeField] private float damage = 1f;
    [Tooltip("한 번에 나가는 발수")]
    [SerializeField] private int pelletsPerShot = 1;
    [Tooltip("여러 발일 때 전체 퍼짐 각도 (도)")]
    [SerializeField] private float spreadAngle = 20f;

    [Header("투사체")]
    [SerializeField] private float projectileSpeed = 15f;
    [SerializeField] private float projectileSize = 0.25f;
    [SerializeField] private Material projectileMaterial;
    [Tooltip("비우면 임시 구체")]
    [SerializeField] private GameObject projectilePrefab;
    [Tooltip("발사 높이 (발밑 기준)")]
    [SerializeField] private float muzzleHeight = 1.2f;

    [Header("참조 (비우면 같은 오브젝트에서 찾음)")]
    [SerializeField] private LordHealth health;
    [Tooltip("급습(밤)일 때만 보이는 총 모델")]
    [SerializeField] private GameObject gunVisual;

    /// <summary>한 발 피해 (사장 업그레이드 PLY-DAMAGE)</summary>
    public float Damage { get => damage; set => damage = Mathf.Max(0f, value); }
    /// <summary>발사 간격 (사장 업그레이드 PLY-FIRERATE)</summary>
    public float FireInterval { get => fireInterval; set => fireInterval = Mathf.Max(0.01f, value); }

    private float cooldown;
    private bool armed;
    private CharacterAnim anim;

    void Start()
    {
        if (health == null) health = GetComponent<LordHealth>();
        anim = GetComponent<CharacterAnim>();
    }

    void Update()
    {
        cooldown -= Time.deltaTime;

        GameStateManager gsm = GameStateManager.Instance;
        bool night = gsm != null && gsm.CurrentState == GameState.Night;
        if (gunVisual != null && gunVisual.activeSelf != night) gunVisual.SetActive(night);
        if (night != armed)
        {
            armed = night;
            if (anim != null) anim.SetArmed(night);
        }
        if (!night) return;
        if (health != null && health.IsArrested) return;
        if (cooldown > 0f) return;
        if (Police.FindNearest(transform.position, range) == null) return;

        cooldown = fireInterval;
        Fire();
    }

    void Fire()
    {
        if (anim != null) anim.Trigger("Fire");

        // 치킨총 발사 효과음
        SFXManager.Instance?.PlayChickenGunSFX();

        Vector3 muzzle = transform.position + Vector3.up * muzzleHeight;
        Vector3 forward = transform.forward;

        int count = Mathf.Max(1, pelletsPerShot);
        for (int i = 0; i < count; i++)
        {
            float angle = count > 1 ? Mathf.Lerp(-spreadAngle * 0.5f, spreadAngle * 0.5f, (float)i / (count - 1)) : 0f;
            Vector3 dir = Quaternion.Euler(0f, angle, 0f) * forward;
            ChickenProjectile.SpawnStraight(muzzle, dir, range, damage, projectileSpeed, projectileSize, projectileMaterial, projectilePrefab);
        }
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.85f, 0.1f);
        Gizmos.DrawWireSphere(transform.position, range);
        Gizmos.DrawLine(transform.position + Vector3.up * muzzleHeight, transform.position + Vector3.up * muzzleHeight + transform.forward * range);
    }
}
