using UnityEngine;

/// <summary>시설 정의. 임시 건물은 size 크기의 큐브, prefab을 넣으면 그걸 쓴다.</summary>
[CreateAssetMenu(fileName = "Facility", menuName = "영주키우기/시설 데이터")]
public class FacilityData : ScriptableObject
{
    public FacilityType type;
    public string displayName = "시설";
    [Tooltip("임시 큐브 크기 (바닥 기준)")]
    public Vector3 size = new Vector3(3f, 2f, 3f);
    public Material material;
    [Tooltip("비우면 임시 큐브. 넣으면 칸 위치에 이 프리팹을 생성")]
    public GameObject prefab;
}
