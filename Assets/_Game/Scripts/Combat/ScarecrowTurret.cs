using System;
using UnityEngine;

/// <summary>
/// 허수아비 포탑 자동 공격 (2-3). FacilityManager가 허수아비 포탑을 지을 때 붙인다.
/// 급습(밤) 중에만 사거리 안 가장 가까운 경찰을 노리고, 목표가 사라지거나 벗어나면 다시 고른다.
/// 공격 간격마다 유도 치킨 투사체(ChickenProjectile.Spawn)를 쏜다.
/// 수치는 FacilityManager의 포탑 설정을 함께 쓴다 (프리팹에 이 컴포넌트가 있으면 프리팹 값을 쓴다).
/// </summary>
public class ScarecrowTurret : MonoBehaviour
{
    [Serializable]
    public class Settings
    {
        public float range = 8f;
        [Tooltip("공격 간격 (초)")]
        public float attackInterval = 1f;
        public float damage = 1f;

        [Header("투사체")]
        public float projectileSpeed = 10f;
        public float projectileSize = 0.25f;
        public Material projectileMaterial;
        [Tooltip("비우면 임시 구체")]
        public GameObject projectilePrefab;
        [Tooltip("발사 높이 (바닥 기준)")]
        public float muzzleHeight = 2f;
        [Tooltip("쏘는 동안 빙글빙글 도는 속도 (도/초). 0이면 목표를 바라봄")]
        public float spinSpeed = 540f;

        public Settings Clone() => (Settings)MemberwiseClone();
    }

    [SerializeField] private Settings settings = new Settings();

    private Vector3 groundPosition;
    private bool hasGround;
    private Police target;
    private float cooldown;

    /// <summary>지을 때 설정과 바닥 위치를 넣는다. settings는 공유 참조라 Inspector에서 바꾸면 바로 반영된다.</summary>
    public void Init(Settings shared, Vector3 ground)
    {
        if (shared != null) settings = shared;
        groundPosition = ground;
        hasGround = true;
    }

    /// <summary>
    /// 업그레이드 칸이 단계별 스탯을 넣는다. 공유 설정을 이 포탑 전용 복사본으로 바꾼 뒤 수치만 덮어쓴다
    /// (투사체 모양 등 나머지는 공유 설정 값을 그대로 쓴다).
    /// </summary>
    public void SetStats(float damage, float attackInterval, float range)
    {
        if (!ownsSettings)
        {
            settings = settings.Clone();
            ownsSettings = true;
        }
        settings.damage = damage;
        settings.attackInterval = attackInterval;
        settings.range = range;
    }

    private bool ownsSettings;

    public float Damage => settings.damage;
    public float AttackInterval => settings.attackInterval;
    public float Range => settings.range;

    Vector3 Ground => hasGround ? groundPosition : transform.position;

    void Update()
    {
        cooldown = Mathf.Max(0f, cooldown - Time.deltaTime);

        GameStateManager gsm = GameStateManager.Instance;
        if (gsm == null || gsm.CurrentState != GameState.Night)
        {
            target = null;
            return;
        }

        if (target == null || !target.IsAlive || FlatDistance(target.transform.position) > settings.range)
            target = Police.FindNearest(Ground, settings.range);
        if (target != null)
        {
            if (settings.spinSpeed > 0f)
            {
                transform.Rotate(0f, settings.spinSpeed * Time.deltaTime, 0f, Space.World);
            }
            else
            {
                Vector3 look = target.transform.position - transform.position;
                look.y = 0f;
                if (look.sqrMagnitude > 0.0001f) transform.rotation = Quaternion.LookRotation(look, Vector3.up);
            }
        }
        if (target == null || cooldown > 0f) return;

        cooldown = settings.attackInterval;
        ChickenProjectile.Spawn(Ground + Vector3.up * settings.muzzleHeight, target, settings.damage,
            settings.projectileSpeed, settings.projectileSize, settings.projectileMaterial, settings.projectilePrefab);
    }

    float FlatDistance(Vector3 point)
    {
        Vector3 d = point - Ground;
        d.y = 0f;
        return d.magnitude;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.85f, 0.1f);
        Gizmos.DrawWireSphere(Ground, settings.range);
    }
}
