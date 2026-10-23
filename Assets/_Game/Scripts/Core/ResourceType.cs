/// <summary>자원 종류. 1~2단계는 목재만 쓴다.</summary>
public enum ResourceType
{
    Wood
}

public static class ResourceTypeExtensions
{
    public static string DisplayName(this ResourceType type) => type switch
    {
        ResourceType.Wood => "목재",
        _ => type.ToString()
    };
}
