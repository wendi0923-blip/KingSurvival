
using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 알바생 전용 등짐.
/// 담당 자원 한 종류만 수집하며, 수집한 수량만큼 등에 오브젝트를 쌓는다.
/// 식물 알바생은 최대 6개, 닭 알바생은 최대 5개로 설정한다.
/// </summary>
public class PartTimerBackpack : MonoBehaviour
{
    [Header("담당 자원")]
    [SerializeField] private ResourceType resourceType = ResourceType.DrugPlant;

    [Tooltip("이 알바생이 운반할 수 있는 최대 개수")]
    [SerializeField] private int maxCapacity = 6;

    [Header("등 뒤 쌓기")]
    [Tooltip("수확물이 쌓일 위치")]
    [SerializeField] private Transform stackAnchor;

    [Tooltip("수확물 프리팹. 비우면 기본 큐브 사용")]
    [SerializeField] private GameObject itemPrefab;

    [Tooltip("기본 큐브에 적용할 재질")]
    [SerializeField] private Material itemMaterial;

    [Tooltip("기본 큐브 크기")]
    [SerializeField] private Vector3 itemSize = new Vector3(0.35f, 0.12f, 0.35f);

    [Tooltip("수확물 사이 간격")]
    [SerializeField] private float itemGap = 0.02f;

    [Tooltip("수확물 한 개의 쌓이는 높이. 0이면 itemSize.y 사용")]
    [SerializeField] private float itemHeight;

    [Header("표시")]
    [SerializeField] private float maxLabelHeight = 2.6f;

    public event Action<int> Changed;

    private readonly List<GameObject> stacks = new List<GameObject>();

    public ResourceType Resource => resourceType;

    public int Count => stacks.Count;

    public int Capacity => Mathf.Max(0, maxCapacity);

    public bool IsFull => Count >= Capacity;

    public bool IsEmpty => Count <= 0;

    /// <summary>
    /// 담당 자원이고 등짐에 여유가 있으면 수집 가능.
    /// </summary>
    public bool CanGather(ResourceType type)
    {
        return type == resourceType && !IsFull;
    }

    /// <summary>
    /// 담당 자원 1개를 등짐에 추가한다.
    /// </summary>
    public bool TryAdd(ResourceType type)
    {
        if (!CanGather(type))
            return false;

        PushItem();

        Changed?.Invoke(Count);

        return true;
    }

    /// <summary>
    /// 담당 자원 1개를 등짐에서 제거한다.
    /// 창고에 전달할 때 사용한다.
    /// </summary>
    public bool TryTake(ResourceType type)
    {
        if (type != resourceType || IsEmpty)
            return false;

        PopItem();

        Changed?.Invoke(Count);

        return true;
    }

    /// <summary>
    /// 등짐에 수확물 하나를 생성한다.
    /// </summary>
    void PushItem()
    {
        Transform parent = stackAnchor != null
            ? stackAnchor
            : transform;

        GameObject item;

        if (itemPrefab != null)
        {
            item = Instantiate(itemPrefab, parent);
            item.transform.localPosition = Vector3.zero;
            item.transform.localRotation = Quaternion.identity;

            foreach (Collider col in item.GetComponentsInChildren<Collider>())
                col.enabled = false;
        }
        else
        {
            item = GameObject.CreatePrimitive(PrimitiveType.Cube);

            Collider col = item.GetComponent<Collider>();

            if (col != null)
                Destroy(col);

            item.transform.SetParent(parent, false);
            item.transform.localScale = itemSize;

            if (itemMaterial != null)
            {
                Renderer renderer = item.GetComponent<Renderer>();

                if (renderer != null)
                    renderer.sharedMaterial = itemMaterial;
            }
        }

        item.name = $"{resourceType}_PartTimer_{stacks.Count}";

        float height = itemHeight > 0f
            ? itemHeight
            : itemSize.y;

        float step = height + itemGap;

        item.transform.localPosition = new Vector3(
            0f,
            stacks.Count * step + height * 0.5f,
            0f
        );

        stacks.Add(item);
    }

    /// <summary>
    /// 가장 마지막에 쌓인 수확물을 제거한다.
    /// </summary>
    void PopItem()
    {
        int last = stacks.Count - 1;

        if (last < 0)
            return;

        GameObject item = stacks[last];

        stacks.RemoveAt(last);

        if (item != null)
            Destroy(item);
    }

    void OnGUI()
    {
        if (!IsFull)
        {
            DebugWorldGui.Hide(this);
            return;
        }

        DebugWorldGui.Label(
            this,
            transform.position + Vector3.up * maxLabelHeight,
            $"{resourceType.DisplayName()} MAX",
            null,
            18
        );
    }

    void OnDisable()
    {
        DebugWorldGui.Hide(this);
    }

    void OnDestroy()
    {
        DebugWorldGui.Remove(this);
    }

    void OnValidate()
    {
        maxCapacity = Mathf.Max(0, maxCapacity);
        itemGap = Mathf.Max(0f, itemGap);
        itemHeight = Mathf.Max(0f, itemHeight);
    }
}
