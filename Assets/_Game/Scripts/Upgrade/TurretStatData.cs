using UnityEngine;

/// <summary>허수아비 포탑 단계별 스탯. 모든 슬롯이 같이 쓴다. [0] = Lv1(설치), [1] = Lv2, [2] = Lv3.</summary>
[CreateAssetMenu(fileName = "TurretStats", menuName = "마약왕치킨샷/업그레이드/포탑 스탯")]
public class TurretStatData : ScriptableObject
{
    [Tooltip("[0] = Lv1")]
    public float[] damage = { 1f, 2f, 3f };

    [Tooltip("공격 간격 (초). [0] = Lv1")]
    public float[] attackInterval = { 1f, 0.9f, 0.75f };

    [Tooltip("사거리. [0] = Lv1")]
    public float[] range = { 8f, 9f, 10f };

    static float At(float[] v, int level) =>
        v == null || v.Length == 0 ? 0f : v[Mathf.Clamp(level - 1, 0, v.Length - 1)];

    public float DamageAt(int level) => At(damage, level);
    public float AttackIntervalAt(int level) => At(attackInterval, level);
    public float RangeAt(int level) => At(range, level);
}
