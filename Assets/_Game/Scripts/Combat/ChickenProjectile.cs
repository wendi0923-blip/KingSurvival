using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 치킨 투사체 (임시: 작은 노란 구체). 두 가지 방식이 있다.
/// - 직선: 쏜 방향으로 날아가 경로에 닿은 첫 경찰에게 피해를 주고 사라진다. 사거리를 넘으면 사라진다 (사장 샷건 2-6).
/// - 유도: 목표 경찰을 따라가 명중하면 피해를 주고, 목표가 먼저 사라지면 투사체도 사라진다 (허수아비 포탑 2-3용).
/// </summary>
public class ChickenProjectile : MonoBehaviour
{
    static readonly List<ChickenProjectile> all = new List<ChickenProjectile>();

    [Tooltip("유도: 목표와 이 거리 안이면 명중")]
    [SerializeField] private float hitDistance = 0.3f;
    [Tooltip("직선: 경찰 중심과 이 수평 거리 안이면 명중 (경찰 캡슐 반지름 0.5 + 여유)")]
    [SerializeField] private float hitRadius = 0.8f;
    [Tooltip("이 시간이 지나면 그냥 사라짐 (안전장치)")]
    [SerializeField] private float maxLifetime = 5f;

    [Header("직선 탄 보정 (사장 샷건)")]
    [Tooltip("이 거리 안의 경찰 쪽으로 방향을 살짝 꺾는다. 0이면 보정 없음")]
    [SerializeField] private float assistRange = 6f;
    [Tooltip("진행 방향 기준 이 각도(좌우 각각) 안의 경찰만 보정 대상")]
    [SerializeField] private float assistAngle = 35f;
    [Tooltip("초당 꺾는 최대 각도")]
    [SerializeField] private float assistTurnSpeed = 240f;

    private Police target;
    private bool homing;
    private Vector3 direction;
    private float maxDistance;
    private float travelled;
    private float damage;
    private float speed;
    private float life;

    void OnEnable() => all.Add(this);
    void OnDisable() => all.Remove(this);

    /// <summary>유도 투사체: 목표를 따라간다.</summary>
    public static ChickenProjectile Spawn(Vector3 position, Police target, float damage, float speed, float size, Material material, GameObject prefab = null)
    {
        ChickenProjectile p = Create(position, damage, speed, size, material, prefab);
        p.homing = true;
        p.target = target;
        return p;
    }

    /// <summary>직선 투사체: direction(수평)으로 range만큼 날아간다.</summary>
    public static ChickenProjectile SpawnStraight(Vector3 position, Vector3 direction, float range, float damage, float speed, float size, Material material, GameObject prefab = null)
    {
        ChickenProjectile p = Create(position, damage, speed, size, material, prefab);
        direction.y = 0f;
        p.direction = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector3.forward;
        p.maxDistance = range;
        p.transform.rotation = Quaternion.LookRotation(p.direction, Vector3.up);
        return p;
    }

    static ChickenProjectile Create(Vector3 position, float damage, float speed, float size, Material material, GameObject prefab)
    {
        GameObject go;
        if (prefab != null)
        {
            go = Instantiate(prefab, position, Quaternion.identity);
        }
        else
        {
            go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(go.GetComponent<Collider>());
            go.transform.position = position;
            go.transform.localScale = Vector3.one * size;
            if (material != null) go.GetComponent<Renderer>().sharedMaterial = material;
        }
        go.name = "ChickenProjectile";

        ChickenProjectile p = go.GetComponent<ChickenProjectile>();
        if (p == null) p = go.AddComponent<ChickenProjectile>();
        p.damage = damage;
        p.speed = speed;
        return p;
    }

    /// <summary>모든 투사체를 지운다.</summary>
    public static void ClearAll()
    {
        for (int i = all.Count - 1; i >= 0; i--)
            if (all[i] != null) Destroy(all[i].gameObject);
        all.Clear();
    }

    void Update()
    {
        life += Time.deltaTime;
        if (life >= maxLifetime)
        {
            Destroy(gameObject);
            return;
        }

        if (homing) UpdateHoming();
        else UpdateStraight();
    }

    void UpdateHoming()
    {
        if (target == null || !target.IsAlive)
        {
            Destroy(gameObject);
            return;
        }

        Vector3 to = target.AimPoint - transform.position;
        float step = speed * Time.deltaTime;
        if (to.magnitude <= Mathf.Max(step, hitDistance))
        {
            target.TakeDamage(damage);
            Destroy(gameObject);
            return;
        }

        transform.position += to.normalized * step;
        transform.rotation = Quaternion.LookRotation(to.normalized, Vector3.up);
    }

    void UpdateStraight()
    {
        ApplyAssist();

        // 이번 프레임 이동 구간에 닿은 첫 경찰 (빠른 투사체도 건너뛰지 않게 선분 기준)
        float step = Mathf.Min(speed * Time.deltaTime, maxDistance - travelled);
        Vector3 start = transform.position;
        Police hit = null;
        float hitAlong = float.MaxValue;
        foreach (Police p in Police.All)
        {
            if (!p.IsAlive) continue;
            Vector3 d = p.transform.position - start;
            d.y = 0f;
            float along = Mathf.Clamp(Vector3.Dot(d, direction), 0f, step);
            if ((d - direction * along).sqrMagnitude > hitRadius * hitRadius || along >= hitAlong) continue;
            hit = p;
            hitAlong = along;
        }

        if (hit != null)
        {
            hit.TakeDamage(damage);
            Destroy(gameObject);
            return;
        }

        transform.position = start + direction * step;
        travelled += step;
        if (travelled >= maxDistance) Destroy(gameObject);
    }

    /// <summary>앞쪽 일정 각도 안의 가장 가까운 경찰 쪽으로 진행 방향을 조금씩 꺾는다.</summary>
    void ApplyAssist()
    {
        if (assistRange <= 0f) return;

        Vector3 pos = transform.position;
        Police best = null;
        float bestSqr = assistRange * assistRange;
        foreach (Police p in Police.All)
        {
            if (!p.IsAlive) continue;
            Vector3 d = p.transform.position - pos;
            d.y = 0f;
            float sqr = d.sqrMagnitude;
            if (sqr > bestSqr || sqr < 0.0001f) continue;
            if (Vector3.Angle(direction, d) > assistAngle) continue;
            bestSqr = sqr;
            best = p;
        }
        if (best == null) return;

        Vector3 to = best.transform.position - pos;
        to.y = 0f;
        direction = Vector3.RotateTowards(direction, to.normalized, assistTurnSpeed * Mathf.Deg2Rad * Time.deltaTime, 0f).normalized;
        transform.rotation = Quaternion.LookRotation(direction, Vector3.up);
    }
}
