using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 양계장 구역 (구 사냥터). 구역 안에 닭 수를 유지하고, 잡힌 닭 자리에 닭고기 더미를 떨어뜨린다.
/// 닭은 재생성 시간 후 구역 안 랜덤 위치에 다시 나타난다. 위치는 이 오브젝트가 구역 중심.
/// </summary>
public class HuntingGround : MonoBehaviour
{
    [Header("구역")]
    [SerializeField] private Vector2 areaSize = new Vector2(12f, 12f);
    [Tooltip("가장자리에서 이만큼 안쪽에서만 움직임")]
    [SerializeField] private float edgeMargin = 1f;

    [Header("닭")]
    [SerializeField] private int deerCount = 3;
    [SerializeField] private float respawnTime = 20f;
    [SerializeField] private int deerHealth = 3;
    [SerializeField] private float deerSpeed = 1.5f;
    [Tooltip("멈춰 있는 시간 범위 (최소, 최대)")]
    [SerializeField] private Vector2 idleTimeRange = new Vector2(1f, 3f);
    [Tooltip("비우면 누운 작은 기본 캡슐")]
    [SerializeField] private GameObject deerPrefab;
    [SerializeField] private Material deerMaterial;

    [Header("닭고기 더미")]
    [SerializeField] private int meatPerDeer = 3;
    [SerializeField] private Material meatMaterial;
    [Tooltip("비우면 납작한 기본 큐브 (meatMaterial 적용)")]
    [SerializeField] private GameObject meatPrefab;
    [SerializeField] private float meatPrefabScale = 1f;

    private readonly List<float> respawnTimers = new List<float>();

    void Start()
    {
        for (int i = 0; i < deerCount; i++) SpawnDeer();
    }

    void Update()
    {
        for (int i = respawnTimers.Count - 1; i >= 0; i--)
        {
            respawnTimers[i] -= Time.deltaTime;
            if (respawnTimers[i] > 0f) continue;

            respawnTimers.RemoveAt(i);
            SpawnDeer();
        }
    }

    public Vector3 RandomPoint()
    {
        float hx = Mathf.Max(0f, areaSize.x * 0.5f - edgeMargin);
        float hz = Mathf.Max(0f, areaSize.y * 0.5f - edgeMargin);
        return transform.TransformPoint(new Vector3(Random.Range(-hx, hx), 0f, Random.Range(-hz, hz)));
    }

    public void OnDeerKilled(Vector3 position)
    {
        SpawnMeat(position);
        respawnTimers.Add(respawnTime);
    }

    void SpawnDeer()
    {
        GameObject go;
        if (deerPrefab != null)
        {
            go = Instantiate(deerPrefab, RandomPoint(), Quaternion.identity, transform);
        }
        else
        {
            go = new GameObject();
            go.transform.SetParent(transform, false);
            go.transform.position = RandomPoint();

            // 누운 작은 캡슐 (길이 0.9, 높이 0.45)
            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "Body";
            Destroy(body.GetComponent<Collider>());
            body.transform.SetParent(go.transform, false);
            body.transform.localPosition = new Vector3(0f, 0.3f, 0f);
            body.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            body.transform.localScale = new Vector3(0.45f, 0.45f, 0.45f);
            if (deerMaterial != null) body.GetComponent<Renderer>().sharedMaterial = deerMaterial;
        }
        go.name = "Hen";
        go.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);

        Deer deer = go.GetComponent<Deer>();
        if (deer == null) deer = go.AddComponent<Deer>();
        deer.Init(this, deerHealth, deerSpeed, idleTimeRange);
    }

    void SpawnMeat(Vector3 position)
    {
        GameObject go = new GameObject("ChickenMeatPile");
        go.transform.SetParent(transform, false);
        go.transform.position = new Vector3(position.x, transform.position.y, position.z);

        GameObject visual;
        if (meatPrefab != null)
        {
            visual = Instantiate(meatPrefab, go.transform, false);
            visual.transform.localPosition = Vector3.zero;
            visual.transform.localRotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            visual.transform.localScale *= meatPrefabScale;
            foreach (Collider c in visual.GetComponentsInChildren<Collider>()) Destroy(c);
        }
        else
        {
            visual = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(visual.GetComponent<Collider>());
            visual.transform.SetParent(go.transform, false);
            visual.transform.localScale = new Vector3(0.6f, 0.3f, 0.6f);
            visual.transform.localPosition = new Vector3(0f, 0.15f, 0f);
            if (meatMaterial != null) visual.GetComponent<Renderer>().sharedMaterial = meatMaterial;
        }
        visual.name = "Visual";

        go.AddComponent<HarvestNode>().Configure(ResourceType.ChickenMeat, meatPerDeer, 0f, visual.transform, false);
    }

    void OnDrawGizmos()
    {
        Gizmos.color = new Color(0.8f, 0.5f, 0.2f);
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.DrawWireCube(Vector3.zero, new Vector3(areaSize.x, 0.1f, areaSize.y));
    }
}
