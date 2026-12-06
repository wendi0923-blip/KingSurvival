using UnityEngine;

/// <summary>제조실 업그레이드 [KITCHEN]. craftTime = 치킨 1개 제조 시간(초).</summary>
[CreateAssetMenu(fileName = "KITCHEN", menuName = "마약왕치킨샷/업그레이드/제조실")]
public class KitchenUpgradeData : UpgradeData
{
    [Tooltip("단계별 제조 시간 (초). [0] = Lv0")]
    public float[] craftTime = { 3f, 2.5f, 2f, 1.5f };

    public float CraftTimeAt(int level) => At(craftTime, level);
}
