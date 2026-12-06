using UnityEngine;

/// <summary>
/// 허수아비 포탑 슬롯 칸 (TUR-...). Lv1을 채우면 슬롯 자리에 포탑을 세우고, Lv2·3은 스탯만 오른다.
/// unlockAfterRaid = k: k차 급습을 성공해 다음 차수 영업이 시작될 때 칸이 나타난다. 0은 처음부터.
/// </summary>
[CreateAssetMenu(fileName = "TUR", menuName = "마약왕치킨샷/업그레이드/포탑 슬롯")]
public class TurretSlotUpgradeData : UpgradeData
{
    [Tooltip("이 차수 급습을 성공한 뒤 칸이 나타남. 0 = 처음부터")]
    public int unlockAfterRaid;

    [Tooltip("단계별 포탑 스탯")]
    public TurretStatData stats;

    [Tooltip("세울 포탑 시설")]
    public FacilityData facility;
}
