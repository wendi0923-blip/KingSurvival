using UnityEngine;

/// <summary>
/// 경찰 종류 정의. 지금은 일반 경찰 1종만 있고, 방패·특수 경찰은 같은 구조로 에셋을 더한다 (기믹은 아직 없음).
/// 임시 겉모습은 파란 캡슐, prefab을 넣으면 그걸 쓴다.
/// </summary>
[CreateAssetMenu(fileName = "Police", menuName = "영주키우기/경찰 데이터")]
public class PoliceData : ScriptableObject
{
    public string displayName = "일반 경찰";
    public int maxHealth = 3;
    public float moveSpeed = 2.5f;
    public int attackDamage = 5;
    [Tooltip("공격 간격 (초)")]
    public float attackInterval = 1f;
    [Tooltip("사장이 이 거리 안이면 사장을 우선 공격")]
    public float detectRange = 3f;
    [Tooltip("판매점(벽면)·사장까지 이 거리 안이면 멈추고 공격")]
    public float attackRange = 1.5f;
    public Material material;
    [Tooltip("비우면 임시 파란 캡슐")]
    public GameObject prefab;
}
