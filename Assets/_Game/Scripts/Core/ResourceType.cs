using System;

/// <summary>
/// 자원 종류. 원재료: 마약식물(수확), 닭고기(닭 잡기). 완제품: 치킨(제조실에서만 생김, 창고에 넣지 않음).
/// 순서는 씬에 저장된 값 때문에 바꾸지 않는다. 새 값은 맨 뒤에 추가한다.
/// </summary>
public enum ResourceType
{
    DrugPlant,
    ChickenMeat,
    Chicken
}

public static class ResourceTypeExtensions
{
    public static readonly ResourceType[] All = (ResourceType[])Enum.GetValues(typeof(ResourceType));
    public static int Count => All.Length;

    public static string DisplayName(this ResourceType type) => type switch
    {
        ResourceType.DrugPlant => "마약식물",
        ResourceType.ChickenMeat => "닭고기",
        ResourceType.Chicken => "치킨",
        _ => type.ToString()
    };

    /// <summary>창고에 보관하는 종류인지 (치킨은 등짐에만 있다).</summary>
    public static bool IsStored(this ResourceType type) => type != ResourceType.Chicken;
}
