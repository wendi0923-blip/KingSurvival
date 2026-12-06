using UnityEngine;

/// <summary>사장 스탯 종류. 값 이름은 데이터 키 그대로. 새 값은 맨 뒤에 추가한다.</summary>
public enum PlayerStatType
{
    moveSpeed,
    backpackRatio,
    shotDamage,
    shotInterval,
    maxHealth
}

/// <summary>사장 스탯 업그레이드 칸 (PLY-...). value[0] = Lv0 값.</summary>
[CreateAssetMenu(fileName = "PLY", menuName = "마약왕치킨샷/업그레이드/사장 스탯")]
public class PlayerStatUpgradeData : UpgradeData
{
    public PlayerStatType stat;

    [Tooltip("단계별 값. [0] = Lv0")]
    public float[] value;

    public float ValueAt(int level) => At(value, level);
}
