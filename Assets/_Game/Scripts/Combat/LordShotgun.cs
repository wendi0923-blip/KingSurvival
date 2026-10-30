using UnityEngine;

/// <summary>
/// 사장 샷건. 급습(밤) 중 사거리 안 가장 가까운 경찰에게 발사 간격마다 치킨 투사체를 쏜다.
/// 이동 중에도 쏘고, 치킨(탄약)은 소모하지 않는다 (임시). 체포되면 쏘지 않는다.
/// </summary>
public class LordShotgun : MonoBehaviour
{
    [SerializeField] private float range = 8f;
    [Tooltip("발사 간격 (초)")]
    [SerializeField] private float fireInterval = 0.6f;
    [Tooltip("투사체 한 발 피해")]
    [SerializeField] private int damage = 1;
    [Tooltip("한 번에 나가는 발수")]
    [SerializeField] private int pelletsPerShot = 1;
    [Tooltip("여러 발일 때 좌우로 벌어지는 출발 간격")]
    [SerializeField] private float pelletSpacing = 0.25f;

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

    private float cooldown;

    void Start()
    {
        if (health == null) health = GetComponent<LordHealth>();
    }

    void Update()
    {
        cooldown -= Time.deltaTime;

        GameStateManager gsm = GameStateManager.Instance;
        if (gsm == null || gsm.CurrentState != GameState.Night) return;
        if (health != null && health.IsArrested) return;
        if (cooldown > 0f) return;

        Police target = Police.FindNearest(transform.position, range);
        if (target == null) return;

        cooldown = fireInterval;
        Fire(target);
    }

    void Fire(Police target)
    {
        Vector3 muzzle = transform.position + Vector3.up * muzzleHeight;
        Vector3 to = target.AimPoint - muzzle;
        to.y = 0f;
        Vector3 side = to.sqrMagnitude > 0.0001f ? Vector3.Cross(Vector3.up, to.normalized) : transform.right;

        int count = Mathf.Max(1, pelletsPerShot);
        for (int i = 0; i < count; i++)
        {
            float offset = (i - (count - 1) * 0.5f) * pelletSpacing;
            ChickenProjectile.Spawn(muzzle + side * offset, target, damage, projectileSpeed, projectileSize, projectileMaterial, projectilePrefab);
        }
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.85f, 0.1f);
        Gizmos.DrawWireSphere(transform.position, range);
    }
}
