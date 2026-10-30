using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 치킨 투사체 (임시: 작은 노란 구체). 목표 경찰을 따라가 명중하면 피해를 주고 사라진다.
/// 목표가 먼저 사라지면 투사체도 사라진다. 사장 샷건(2-6)과 허수아비 포탑(2-3)이 함께 쓴다.
/// </summary>
public class ChickenProjectile : MonoBehaviour
{
    static readonly List<ChickenProjectile> all = new List<ChickenProjectile>();

    [Tooltip("이 거리 안이면 명중")]
    [SerializeField] private float hitDistance = 0.3f;
    [Tooltip("이 시간이 지나면 그냥 사라짐 (안전장치)")]
    [SerializeField] private float maxLifetime = 5f;

    private Police target;
    private int damage;
    private float speed;
    private float life;

    void OnEnable() => all.Add(this);
    void OnDisable() => all.Remove(this);

    /// <summary>임시 구체 투사체를 만들어 발사한다. prefab을 넣으면 그걸 쓴다.</summary>
    public static ChickenProjectile Spawn(Vector3 position, Police target, int damage, float speed, float size, Material material, GameObject prefab = null)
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
        p.target = target;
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
        if (target == null || !target.IsAlive || life >= maxLifetime)
        {
            Destroy(gameObject);
            return;
        }

        Vector3 aim = target.AimPoint;
        Vector3 to = aim - transform.position;
        float step = speed * Time.deltaTime;
        if (to.magnitude <= Mathf.Max(step, hitDistance))
        {
            target.TakeDamage(damage);
            Destroy(gameObject);
            return;
        }

        transform.position += to.normalized * step;
    }
}
