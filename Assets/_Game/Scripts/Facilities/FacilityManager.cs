using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 시설 생성과 기록. 생성한 시설은 장애물이며, 생성 순간 영주가 겹쳐 있으면 밖으로 밀어낸다.
/// 다른 시스템은 Instance.Built / FindAll로 지어진 시설을 찾는다.
/// </summary>
[DefaultExecutionOrder(-50)]
public class FacilityManager : MonoBehaviour
{
    public class BuiltFacility
    {
        public FacilityData Data { get; }
        public Vector3 Position { get; }
        public GameObject Instance { get; }

        public BuiltFacility(FacilityData data, Vector3 position, GameObject instance)
        {
            Data = data;
            Position = position;
            Instance = instance;
        }
    }

    public static FacilityManager Instance { get; private set; }

    [Tooltip("생성한 시설을 넣을 부모")]
    [SerializeField] private Transform container;
    [Tooltip("겹치면 밀어낼 영주")]
    [SerializeField] private CharacterController lord;
    [SerializeField] private float pushMargin = 0.1f;
    [SerializeField] private float labelOffset = 0.8f;

    private readonly List<BuiltFacility> built = new List<BuiltFacility>();
    public IReadOnlyList<BuiltFacility> Built => built;

    public event Action<BuiltFacility> FacilityBuilt;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogWarning("FacilityManager가 씬에 2개 이상 있습니다. 중복을 제거합니다.", this);
            Destroy(this);
            return;
        }
        Instance = this;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public IEnumerable<BuiltFacility> FindAll(FacilityType type)
    {
        foreach (BuiltFacility f in built)
            if (f.Data.type == type) yield return f;
    }

    /// <summary>position(바닥)에 시설을 즉시 생성하고 기록한다.</summary>
    public BuiltFacility Build(FacilityData data, Vector3 position)
    {
        Transform parent = container != null ? container : transform;
        GameObject go;
        if (data.prefab != null)
        {
            go = Instantiate(data.prefab, position, Quaternion.identity, parent);
        }
        else
        {
            go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.transform.SetParent(parent, false);
            go.transform.position = position + Vector3.up * (data.size.y * 0.5f);
            go.transform.localScale = data.size;
            if (data.material != null) go.GetComponent<Renderer>().sharedMaterial = data.material;
        }
        go.name = $"Facility_{data.type}";

        PushLordOut(position, data.size);

        var facility = new BuiltFacility(data, position, go);
        built.Add(facility);
        FacilityBuilt?.Invoke(facility);
        return facility;
    }

    void PushLordOut(Vector3 center, Vector3 size)
    {
        if (lord == null) return;

        Vector3 p = lord.transform.position;
        float hx = size.x * 0.5f + lord.radius + pushMargin;
        float hz = size.z * 0.5f + lord.radius + pushMargin;
        float dx = p.x - center.x;
        float dz = p.z - center.z;
        if (Mathf.Abs(dx) >= hx || Mathf.Abs(dz) >= hz) return;

        // 덜 파고든 축으로 가장자리까지 밀어낸다
        if (hx - Mathf.Abs(dx) < hz - Mathf.Abs(dz)) p.x = center.x + (dx >= 0f ? hx : -hx);
        else p.z = center.z + (dz >= 0f ? hz : -hz);

        lord.enabled = false;
        lord.transform.position = p;
        lord.enabled = true;
    }

    void OnGUI()
    {
        foreach (BuiltFacility f in built)
            DebugWorldGui.Label(f.Position + Vector3.up * (f.Data.size.y + labelOffset), f.Data.displayName);
    }
}
