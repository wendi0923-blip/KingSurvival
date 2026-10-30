using System;
using UnityEngine;

/// <summary>
/// 골드 소지금. 창고가 아니라 UI 소지금이며 상한이 없다.
/// 판매가 Add로 더하고, 업그레이드 칸이 TakeUpTo로 가진 만큼 가져간다.
/// </summary>
[DefaultExecutionOrder(-50)]
public class Wallet : MonoBehaviour
{
    public static Wallet Instance { get; private set; }

    [Tooltip("시작 골드 (테스트용)")]
    [SerializeField] private int startGold;

    public int Gold { get; private set; }

    /// <summary>소지금이 바뀔 때 (새 소지금)</summary>
    public event Action<int> Changed;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogWarning("Wallet이 씬에 2개 이상 있습니다. 중복을 제거합니다.", this);
            Destroy(this);
            return;
        }
        Instance = this;
        Gold = Mathf.Max(0, startGold);
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public void Add(int amount)
    {
        if (amount <= 0) return;
        Gold += amount;
        Changed?.Invoke(Gold);
    }

    /// <summary>amount만큼 있을 때만 뺀다.</summary>
    public bool TrySpend(int amount)
    {
        if (amount < 0 || Gold < amount) return false;
        Gold -= amount;
        Changed?.Invoke(Gold);
        return true;
    }

    /// <summary>최대 max만큼, 가진 만큼만 뺀다. 뺀 양을 돌려준다.</summary>
    public int TakeUpTo(int max)
    {
        int taken = Mathf.Clamp(max, 0, Gold);
        if (taken > 0) TrySpend(taken);
        return taken;
    }
}
