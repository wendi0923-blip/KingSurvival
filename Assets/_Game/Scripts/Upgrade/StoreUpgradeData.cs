using UnityEngine;

/// <summary>창고 업그레이드 [STORE]. storageCap = 종류별 창고 상한.</summary>
[CreateAssetMenu(fileName = "STORE", menuName = "마약왕치킨샷/업그레이드/창고")]
public class StoreUpgradeData : UpgradeData
{
    [Tooltip("단계별 종류별 창고 상한. [0] = Lv0")]
    public int[] storageCap = { 100, 150, 220, 300 };

    public int StorageCapAt(int level) => At(storageCap, level);
}
