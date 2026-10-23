using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 영주의 목재 보유량과 등 뒤 쌓기 표시. 쌓인 개수는 항상 보유량과 같다.
/// 다른 시스템은 TryAdd / TryTake로 1개씩 넣고 뺀다.
/// </summary>
public class WoodCarrier : MonoBehaviour
{
    [SerializeField] private int maxAmount = 20;

    [Header("등 뒤 쌓기")]
    [Tooltip("쌓기 시작 위치(등 뒤)")]
    [SerializeField] private Transform stackAnchor;
    [Tooltip("비우면 납작한 기본 큐브")]
    [SerializeField] private GameObject itemPrefab;
    [SerializeField] private Material itemMaterial;
    [SerializeField] private Vector3 itemSize = new Vector3(0.5f, 0.12f, 0.35f);
    [SerializeField] private float itemGap = 0.02f;

    [Header("MAX 표시")]
    [SerializeField] private float maxLabelHeight = 2.6f;

    public int Amount { get; private set; }
    public int MaxAmount => maxAmount;
    public bool IsFull => Amount >= maxAmount;

    /// <summary>보유량이 바뀔 때 (새 보유량)</summary>
    public event Action<int> Changed;

    private readonly List<GameObject> stack = new List<GameObject>();

    public bool TryAdd()
    {
        if (IsFull) return false;

        Amount++;
        PushItem();
        Changed?.Invoke(Amount);
        return true;
    }

    public bool TryTake()
    {
        if (Amount <= 0) return false;

        Amount--;
        PopItem();
        Changed?.Invoke(Amount);
        return true;
    }

    void PushItem()
    {
        Transform parent = stackAnchor != null ? stackAnchor : transform;
        GameObject item;
        if (itemPrefab != null)
        {
            item = Instantiate(itemPrefab, parent);
        }
        else
        {
            item = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(item.GetComponent<Collider>());
            item.transform.SetParent(parent, false);
            item.transform.localScale = itemSize;
            if (itemMaterial != null) item.GetComponent<Renderer>().sharedMaterial = itemMaterial;
        }

        item.name = $"Wood_{stack.Count}";
        float step = itemSize.y + itemGap;
        item.transform.localPosition = new Vector3(0f, stack.Count * step + itemSize.y * 0.5f, 0f);
        item.transform.localRotation = Quaternion.identity;
        stack.Add(item);
    }

    void PopItem()
    {
        int last = stack.Count - 1;
        if (last < 0) return;

        Destroy(stack[last]);
        stack.RemoveAt(last);
    }

    void OnGUI()
    {
        if (IsFull) DebugWorldGui.Label(transform.position + Vector3.up * maxLabelHeight, "MAX", 18);
    }
}
