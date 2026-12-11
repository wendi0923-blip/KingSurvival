using UnityEngine;

/// <summary>
/// 사장 강화 칸 (PLY-BOSS). 단계마다 이름 붙은 스탯 묶음을 한 번에 적용한다.
/// 모든 배열은 [0] = Lv0. 최대 단계 = cost 길이.
/// </summary>
[CreateAssetMenu(fileName = "PLY-BOSS", menuName = "마약왕치킨샷/업그레이드/사장 강화")]
public class PlayerBundleUpgradeData : UpgradeData
{
    [Tooltip("단계별 묶음 이름. [0] = Lv0")]
    public string[] bundleName = { "기본", "장사꾼", "맷집", "마약왕" };

    [Tooltip("이동 속도. [0] = Lv0")]
    public float[] moveSpeed = { 5f, 5.8f, 5.8f, 6.5f };

    [Tooltip("등짐 상한 비율 (창고 상한 × 비율, 소수점 버림). [0] = Lv0")]
    public float[] backpackRatio = { 0.10f, 0.14f, 0.14f, 0.18f };

    [Tooltip("샷건 한 발 피해. [0] = Lv0")]
    public float[] shotDamage = { 1f, 1f, 1.5f, 2f };

    [Tooltip("샷건 발사 간격 (초). [0] = Lv0")]
    public float[] shotInterval = { 0.6f, 0.6f, 0.6f, 0.45f };

    [Tooltip("최대 체력 (다음 급습 시작 때 가득 찬 상태로 반영). [0] = Lv0")]
    public int[] maxHealth = { 50, 50, 80, 100 };

    public string BundleNameAt(int level) => At(bundleName, level);
    public float MoveSpeedAt(int level) => At(moveSpeed, level);
    public float BackpackRatioAt(int level) => At(backpackRatio, level);
    public float ShotDamageAt(int level) => At(shotDamage, level);
    public float ShotIntervalAt(int level) => At(shotInterval, level);
    public int MaxHealthAt(int level) => At(maxHealth, level);
}
