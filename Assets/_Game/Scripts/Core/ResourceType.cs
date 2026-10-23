using System;

/// <summary>자원 종류. 1단계: 대나무(벌목), 고기(사냥).</summary>
public enum ResourceType
{
    Bamboo,
    Meat
}

public static class ResourceTypeExtensions
{
    public static readonly ResourceType[] All = (ResourceType[])Enum.GetValues(typeof(ResourceType));
    public static int Count => All.Length;

    public static string DisplayName(this ResourceType type) => type switch
    {
        ResourceType.Bamboo => "대나무",
        ResourceType.Meat => "고기",
        _ => type.ToString()
    };
}
