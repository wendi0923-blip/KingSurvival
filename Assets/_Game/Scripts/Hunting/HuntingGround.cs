
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 양계장 구역. 구역 안에 닭 수를 유지하고,
/// 잡힌 닭 자리에 닭고기 더미를 떨어뜨린다.
/// </summary>
public class HuntingGround : MonoBehaviour
{
    [Header("구역")]
    [SerializeField] private Vector2 areaSize = new Vector2(12f, 12f);
    [SerializeField] private float edgeMargin = 1f;

    [Header("닭")]
    [SerializeField] private int deerCount = 3;
    [SerializeField] private float respawnTime = 20f;
    [SerializeField] private int deerHealth = 3;
    [SerializeField] private float deerSpeed = 1.5f;
    [SerializeField] private Vector2 idleTimeRange = new Vector2(1f, 3f);
    [SerializeField] private GameObject deerPrefab;
    [SerializeField] private Material deerMaterial;

    [Header("닭고기 더미")]
    [SerializeField] private Vector2Int meatDropRange = new Vector2Int(2, 3);
    [SerializeField] private Vector2 scatterDistance = new Vector2(0.5f, 1.2f);
    [SerializeField] private float dropTime = 0.35f;
    [SerializeField] private float dropHeight = 0.6f;
    [SerializeField] private Material meatMaterial;
    [SerializeField] private GameObject meatPrefab;
    [SerializeField] private float meatPrefabScale = 1f;

    private readonly List<float> respawnTimers = new List<float>();

    void Start()
    {
        for (int i = 0; i < deerCount; i++)
            SpawnDeer();
    }

    void Update()
    {
        for (int i = respawnTimers.Count - 1; i >= 0; i--)
        {
            respawnTimers[i] -= Time.deltaTime;

            if (respawnTimers[i] > 0f)
                continue;

            respawnTimers.RemoveAt(i);
            SpawnDeer();
        }
    }

    public Vector3 RandomPoint()
    {
        float hx = Mathf.Max(0f, areaSize.x * 0.5f - edgeMargin);
        float hz = Mathf.Max(0f, areaSize.y * 0.5f - edgeMargin);

        return transform.TransformPoint(
            new Vector3(
                Random.Range(-hx, hx),
                0f,
                Random.Range(-hz, hz)
            )
        );
    }

    // 기존 호출부 호환용. 기본 호출은 사운드를 허용한다.
    public void OnDeerKilled(Vector3 position)
    {
        OnDeerKilled(position, true);
    }

    // 사운드 허용 여부를 전달받는다.
    // 현재 이 스크립트에는 사망 사운드 호출이 없으며,
    // 닭고기 생성과 재생성 기능을 그대로 유지한다.
    public void OnDeerKilled(Vector3 position, bool playDeathSfx)
    {
        int count = Random.Range(
            meatDropRange.x,
            meatDropRange.y + 1
        );

        float baseAngle = Random.Range(0f, 360f);

        for (int i = 0; i < count; i++)
        {
            float angle = baseAngle +
                360f / count * i +
                Random.Range(-25f, 25f);

            Vector3 offset =
                Quaternion.Euler(0f, angle, 0f) *
                Vector3.forward *
                Random.Range(scatterDistance.x, scatterDistance.y);

            SpawnMeat(position, position + offset);
        }

        respawnTimers.Add(respawnTime);
    }

    void SpawnDeer()
    {
        GameObject go;

        if (deerPrefab != null)
        {
            go = Instantiate(
                deerPrefab,
                RandomPoint(),
                Quaternion.identity,
                transform
            );
        }
        else
        {
            go = new GameObject();
            go.transform.SetParent(transform, false);
            go.transform.position = RandomPoint();

            GameObject body = GameObject.CreatePrimitive(
                PrimitiveType.Capsule
            );

            body.name = "Body";
            Destroy(body.GetComponent<Collider>());

            body.transform.SetParent(go.transform, false);
            body.transform.localPosition = new Vector3(0f, 0.3f, 0f);
            body.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            body.transform.localScale = new Vector3(0.45f, 0.45f, 0.45f);

            if (deerMaterial != null)
                body.GetComponent<Renderer>().sharedMaterial = deerMaterial;
        }

        go.name = "Hen";
        go.transform.rotation = Quaternion.Euler(
            0f,
            Random.Range(0f, 360f),
            0f
        );

        Deer deer = go.GetComponent<Deer>();

        if (deer == null)
            deer = go.AddComponent<Deer>();

        deer.Init(this, deerHealth, deerSpeed, idleTimeRange);
    }

    void SpawnMeat(Vector3 from, Vector3 position)
    {
        GameObject go = new GameObject("ChickenMeatPile");

        go.transform.SetParent(transform, false);
        go.transform.position = new Vector3(
            position.x,
            transform.position.y,
            position.z
        );

        GameObject visual;

        if (meatPrefab != null)
        {
            visual = Instantiate(meatPrefab, go.transform, false);

            visual.transform.localPosition = Vector3.zero;
            visual.transform.localRotation = Quaternion.Euler(
                0f,
                Random.Range(0f, 360f),
                0f
            );

            visual.transform.localScale *= meatPrefabScale;

            foreach (Collider c in visual.GetComponentsInChildren<Collider>())
                Destroy(c);
        }
        else
        {
            visual = GameObject.CreatePrimitive(PrimitiveType.Cube);

            Destroy(visual.GetComponent<Collider>());

            visual.transform.SetParent(go.transform, false);
            visual.transform.localScale = new Vector3(0.6f, 0.3f, 0.6f);
            visual.transform.localPosition = new Vector3(0f, 0.15f, 0f);

            if (meatMaterial != null)
                visual.GetComponent<Renderer>().sharedMaterial = meatMaterial;
        }

        visual.name = "Visual";

        go.AddComponent<HarvestNode>().Configure(
            ResourceType.ChickenMeat,
            1,
            0f,
            visual.transform,
            false
        );

        StartCoroutine(
            DropArc(
                go.transform,
                new Vector3(from.x, transform.position.y, from.z),
                go.transform.position
            )
        );
    }

    void OnDrawGizmos()
    {
        Gizmos.color = new Color(0.8f, 0.5f, 0.2f);
        Gizmos.matrix = transform.localToWorldMatrix;

        Gizmos.DrawWireCube(
            Vector3.zero,
            new Vector3(areaSize.x, 0.1f, areaSize.y)
        );
    }

    /// <summary>
    /// 잡은 자리에서 떨어질 자리까지 작은 포물선으로 튀어 나간다.
    /// </summary>
    System.Collections.IEnumerator DropArc(
        Transform t,
        Vector3 start,
        Vector3 end)
    {
        float time = 0f;

        while (t != null && time < dropTime)
        {
            time += Time.deltaTime;

            float k = Mathf.Clamp01(
                time / Mathf.Max(0.01f, dropTime)
            );

            t.position =
                Vector3.Lerp(start, end, k) +
                Vector3.up * (4f * dropHeight * k * (1f - k));

            yield return null;
        }

        if (t != null)
            t.position = end;
    }
}
