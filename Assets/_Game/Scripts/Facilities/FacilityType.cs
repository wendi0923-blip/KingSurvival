/// <summary>
/// 시설 종류. 다른 시스템이 지어진 시설을 찾을 때 쓴다 (예: 2-3 허수아비 포탑).
/// 순서는 씬·에셋에 저장된 값 때문에 바꾸지 않는다. 새 값은 맨 뒤에 추가한다.
/// </summary>
public enum FacilityType
{
    /// <summary>미사용 (구 오두막). 4단계 자동화 시설 때 다시 쓸 수 있어 남겨 둔다.</summary>
    Hut,
    ScarecrowTurret,
    /// <summary>미사용 (구 임시 창고 건물). 창고 확장은 시설이 아닌 효과다.</summary>
    Storage
}
