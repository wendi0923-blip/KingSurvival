using UnityEngine;

/// <summary>
/// 경찰 총알. 쏜 순간의 목표 지점으로 직선으로 날아가고, 도착했을 때
/// 사장이 맞음 반경 안에 있으면 사장에게, 판매점을 쐈으면 판매점에 피해를 준다.
/// </summary>
public class PoliceBullet : MonoBehaviour
{
    [Tooltip("도착 지점에서 사장이 이 수평 거리 안이면 명중")]
    [SerializeField] private float hitRadius = 0.8f;
    [SerializeField] private float defaultSize = 0.15f;

    private LordHealth lord;
    private SalesShop shop;
    private Vector3 end;
    private float speed;
    private int damage;

    public static void Fire(Vector3 from, LordHealth lord, SalesShop shop, Vector3 targetPoint, PoliceData data)
    {
        GameObject go;
        if (data.bulletPrefab != null)
        {
            go = Instantiate(data.bulletPrefab, from, Quaternion.identity);
        }
        else
        {
            go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(go.GetComponent<Collider>());
            go.transform.position = from;
        }
        go.name = "PoliceBullet";

        PoliceBullet b = go.GetComponent<PoliceBullet>();
        if (b == null) b = go.AddComponent<PoliceBullet>();
        if (data.bulletPrefab == null)
        {
            go.transform.localScale = Vector3.one * b.defaultSize;
            go.GetComponent<Renderer>().material.color = new Color(1f, 0.85f, 0.2f);
        }
        b.lord = lord;
        b.shop = shop;
        b.end = new Vector3(targetPoint.x, from.y, targetPoint.z);
        b.speed = data.bulletSpeed;
        b.damage = data.attackDamage;
        Vector3 dir = b.end - from;
        if (dir.sqrMagnitude > 0.0001f) go.transform.rotation = Quaternion.LookRotation(dir, Vector3.up);
    }

    void Update()
    {
        GameStateManager gsm = GameStateManager.Instance;
        if (gsm != null && gsm.CurrentState != GameState.Night)
        {
            Destroy(gameObject);
            return;
        }

        transform.position = Vector3.MoveTowards(transform.position, end, speed * Time.deltaTime);
        if ((transform.position - end).sqrMagnitude > 0.0001f) return;

        if (shop != null)
        {
            shop.TakeDamage(damage);
        }
        else if (lord != null && !lord.IsArrested)
        {
            Vector3 d = lord.transform.position - end;
            d.y = 0f;
            if (d.magnitude <= hitRadius) lord.TakeDamage(damage);
        }
        Destroy(gameObject);
    }
}
