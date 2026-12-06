using UnityEngine;

/// <summary>
/// 고정형 업그레이드 칸 하나의 데이터 (공통). 칸은 Lv0에서 시작해 cost 길이만큼 단계가 오른다.
/// cost[0] = Lv1 비용, cost[1] = Lv2 비용 ... 최대 단계 = cost.Length.
/// 효과 값은 하위 클래스가 가진다.
/// </summary>
public abstract class UpgradeData : ScriptableObject
{
    [Tooltip("칸 ID (예: STORE, KITCHEN, TUR-D1-a, PLY-SPEED)")]
    public string cellId;

    [Tooltip("칸 위에 보일 이름")]
    public string displayName;

    [Tooltip("단계별 비용. [0] = Lv1 비용")]
    public int[] cost;

    public int MaxLevel => cost != null ? cost.Length : 0;

    /// <summary>level(1~MaxLevel)로 오르는 비용</summary>
    public int CostFor(int level) =>
        cost != null && level >= 1 && level <= cost.Length ? cost[level - 1] : 0;

    /// <summary>Lv0부터 시작하는 값 배열에서 level 값을 꺼낸다 (범위를 넘으면 끝 값).</summary>
    protected static T At<T>(T[] values, int level)
    {
        if (values == null || values.Length == 0) return default;
        return values[Mathf.Clamp(level, 0, values.Length - 1)];
    }
}
