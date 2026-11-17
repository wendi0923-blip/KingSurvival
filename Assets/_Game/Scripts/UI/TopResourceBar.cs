using TMPro;
using UnityEngine;

/// <summary>
/// 상단 자원 바. 생닭(닭고기), 마약식물, 돈(골드) 수량을 표시한다.
/// 생닭·마약식물 = 등짐 + 창고 (includeStorage로 끌 수 있음)
/// 돈 = Wallet 소지금
/// 값이 바뀐 프레임에만 텍스트를 갱신한다.
/// </summary>
public class TopResourceBar : MonoBehaviour
{
    [Header("표시 텍스트")]
    [SerializeField] private TMP_Text chickenMeatText;
    [SerializeField] private TMP_Text drugPlantText;
    [SerializeField] private TMP_Text goldText;

    [Header("참조 (비우면 씬에서 찾음)")]
    [SerializeField] private Backpack backpack;

    [Header("규칙 (임시)")]
    [Tooltip("생닭·마약식물 수량에 창고 보관량을 더할지")]
    [SerializeField] private bool includeStorage = true;

    private int lastMeat = -1, lastPlant = -1, lastGold = -1;

    void Start()
    {
        if (backpack == null) backpack = FindFirstObjectByType<Backpack>();
    }

    void Update()
    {
        Set(chickenMeatText, Count(ResourceType.ChickenMeat), ref lastMeat);
        Set(drugPlantText, Count(ResourceType.DrugPlant), ref lastPlant);
        Set(goldText, Wallet.Instance != null ? Wallet.Instance.Gold : 0, ref lastGold);
    }

    int Count(ResourceType type)
    {
        int n = backpack != null ? backpack.Get(type) : 0;
        if (includeStorage && Storehouse.Instance != null) n += Storehouse.Instance.Get(type);
        return n;
    }

    static void Set(TMP_Text text, int value, ref int last)
    {
        if (text == null || value == last) return;
        last = value;
        text.text = value.ToString("N0");
    }
}
