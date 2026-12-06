
using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 영주(사장)의 등짐. 마약식물·닭고기·치킨을 종류마다 따로 들고, 상한도 따로 있다.
/// 상한 = 창고 상한 × 비율(사장 업그레이드 backpackRatio, 소수점 버림). 창고가 없으면 고정 상한을 쓴다.
/// 종류마다 등 뒤에 한 줄씩 쌓아 보여주며, 쌓인 개수는 항상 보유량과 같다.
/// </summary>
public class Backpack : MonoBehaviour
{
    [Serializable]
    public class StackSlot
    {
        public ResourceType resource;

        [Tooltip("쌓기 시작 위치(등 뒤)")]
        public Transform anchor;

        public Material itemMaterial;

        [Tooltip("비우면 납작한 기본 큐브")]
        public GameObject itemPrefab;

        [Tooltip("이 종류 한 개의 쌓이는 높이. 0이면 itemSize.y")]
        public float itemHeight;
    }

    [Header("상한")]
    [Tooltip("비우면 Storehouse.Instance")]
    [SerializeField] private Storehouse storehouse;

    [Tooltip("등짐 상한 = 창고 상한 × 이 비율")]
    [Range(0.01f, 1f)]
    [SerializeField] private float storageRatio = 0.1f;

    [Tooltip("창고가 없을 때의 상한")]
    [SerializeField] private int capacityWithoutStorage = 20;

    [Header("등 뒤 쌓기")]
    [SerializeField] private StackSlot[] slots;
    [SerializeField] private Vector3 itemSize = new Vector3(0.35f, 0.12f, 0.35f);
    [SerializeField] private float itemGap = 0.02f;

    [Header("MAX 표시")]
    [SerializeField] private float maxLabelHeight = 2.6f;

    /// <summary>보유량이 바뀔 때 (종류, 새 보유량)</summary>
    public event Action<ResourceType, int> Changed;

    private int[] amounts;
    private List<GameObject>[] stacks;

    /// <summary>등짐 상한 비율 (사장 업그레이드 PLY-CARRY). 상한 = 창고 상한 × 비율, 소수점 버림.</summary>
    public float StorageRatio { get => storageRatio; set => storageRatio = Mathf.Clamp(value, 0.01f, 1f); }

    private Storehouse Store =>
        storehouse != null ? storehouse : Storehouse.Instance;

    void Awake()
    {
        amounts = new int[ResourceTypeExtensions.Count];

        stacks = new List<GameObject>[ResourceTypeExtensions.Count];

        for (int i = 0; i < stacks.Length; i++)
        {
            stacks[i] = new List<GameObject>();
        }
    }

    public int Get(ResourceType type)
    {
        return amounts[(int)type];
    }

    public int Capacity(ResourceType type)
    {
        Storehouse store = Store;

        return store != null
            ? Mathf.FloorToInt(store.Capacity(type) * storageRatio + 0.0001f) // float 오차로 12가 11이 되지 않게
            : capacityWithoutStorage;
    }

    public bool IsFull(ResourceType type)
    {
        return Get(type) >= Capacity(type);
    }

    /// <summary>등짐과 창고 모두 여유가 있어야 수집한다.</summary>
    public bool CanGather(ResourceType type)
    {
        Storehouse store = Store;

        return !IsFull(type) && (store == null || !store.IsFull(type));
    }

    public bool TryAdd(ResourceType type)
    {
        if (IsFull(type))
            return false;

        amounts[(int)type]++;

        PushItem(type);

        Changed?.Invoke(type, amounts[(int)type]);

        return true;
    }

    public bool TryTake(ResourceType type)
    {
        if (amounts[(int)type] <= 0)
            return false;

        amounts[(int)type]--;

        PopItem(type);

        Changed?.Invoke(type, amounts[(int)type]);

        return true;
    }

    StackSlot FindSlot(ResourceType type)
    {
        if (slots == null)
            return null;

        foreach (StackSlot s in slots)
        {
            if (s.resource == type)
                return s;
        }

        return null;
    }

    void PushItem(ResourceType type)
    {
        StackSlot slot = FindSlot(type);

        Transform parent =
            slot != null && slot.anchor != null
                ? slot.anchor
                : transform;

        List<GameObject> stack = stacks[(int)type];

        GameObject item;

        if (slot != null && slot.itemPrefab != null)
        {
            item = Instantiate(slot.itemPrefab, parent);
        }
        else
        {
            item = GameObject.CreatePrimitive(PrimitiveType.Cube);

            Destroy(item.GetComponent<Collider>());

            item.transform.SetParent(parent, false);
            item.transform.localScale = itemSize;

            if (slot != null && slot.itemMaterial != null)
            {
                item.GetComponent<Renderer>().sharedMaterial =
                    slot.itemMaterial;
            }
        }

        item.name = $"{type}_{stack.Count}";

        float h =
            slot != null && slot.itemHeight > 0f
                ? slot.itemHeight
                : itemSize.y;

        float step = h + itemGap;

        item.transform.localPosition = new Vector3(
            0f,
            stack.Count * step + h * 0.5f,
            0f
        );

        item.transform.localRotation = Quaternion.identity;

        stack.Add(item);
    }

    void PopItem(ResourceType type)
    {
        List<GameObject> stack = stacks[(int)type];

        int last = stack.Count - 1;

        if (last < 0)
            return;

        Destroy(stack[last]);

        stack.RemoveAt(last);
    }

    void OnGUI()
    {
        if (amounts == null)
            return;

        string text = null;

        foreach (ResourceType type in ResourceTypeExtensions.All)
        {
            if (!IsFull(type))
                continue;

            text = text == null
                ? $"{type.DisplayName()} MAX"
                : $"{text}\n{type.DisplayName()} MAX";
        }

        if (text != null)
        {
            DebugWorldGui.Label(
                this,
                transform.position + Vector3.up * maxLabelHeight,
                text,
                null,
                18
            );
        }
        else
        {
            // MAX 상태가 아니면 기존 라벨 숨김
            DebugWorldGui.Hide(this);
        }
    }

    void OnDisable()
    {
        DebugWorldGui.Hide(this);
    }

    void OnDestroy()
    {
        DebugWorldGui.Remove(this);
    }
}
