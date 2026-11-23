using System;
using TMPro;
using UnityEngine;

/// <summary>
/// 획득 연출 (표시 전용).
/// - 획득한 자리: "+1" 이미지(돈·마약식물·생닭·치킨)가 떠올랐다가 사라진다.
/// - 상단 UI: 해당 숫자 아래에 "+N" 글자가 떠올랐다가 사라진다. 짧은 시간 안에 또 얻으면 숫자를 합친다.
/// 마약식물·생닭은 사장이 캘 때, 치킨은 등짐에 들어올 때.
/// 돈: UI 글자는 지갑에 돈이 들어올 때마다(판매마다), 월드 이미지는 손님이 치킨을 받아 떠날 때.
/// </summary>
public class GainPopup : MonoBehaviour
{
    [Serializable]
    public class Entry
    {
        public TMP_Text uiText;
        [Tooltip("획득 위치에 띄울 이미지")]
        public Sprite worldSprite;
        [NonSerialized] public RectTransform live;
        [NonSerialized] public TMP_Text liveText;
        [NonSerialized] public int liveAmount;
        [NonSerialized] public float liveTime;
    }

    [Header("종류별 (UI 글자 · 월드 이미지)")]
    [SerializeField] private Entry gold = new Entry();
    [SerializeField] private Entry drugPlant = new Entry();
    [SerializeField] private Entry chickenMeat = new Entry();
    [SerializeField] private Entry chicken = new Entry();

    [Header("UI 글자")]
    [Tooltip("숫자 아래쪽 기준 위치")]
    [SerializeField] private Vector2 uiOffset = new Vector2(0f, -2f);
    [SerializeField] private float uiFontSize = 32f;
    [SerializeField] private Color uiColor = new Color(1f, 0.92f, 0.45f);
    [SerializeField] private Color uiOutline = new Color(0.1f, 0.3f, 0.05f);
    [SerializeField] private float uiRise = 25f;
    [SerializeField] private float uiDuration = 1f;
    [Tooltip("이 시간 안에 같은 종류를 또 얻으면 숫자를 합침")]
    [SerializeField] private float mergeWindow = 0.5f;

    [Header("월드 이미지")]
    [SerializeField] private float worldHeight = 1.6f;
    [SerializeField] private float worldSize = 0.9f;
    [SerializeField] private float worldRise = 0.9f;
    [SerializeField] private float worldDuration = 0.9f;

    [Header("참조 (비우면 씬에서 찾음)")]
    [SerializeField] private Backpack backpack;

    private int lastChicken;
    private int lastGold;
    private Wallet wallet;

    void OnEnable()
    {
        Customer.Paid += OnPaid;
        LordGatherer.Harvested += OnHarvested;
    }

    void OnDisable()
    {
        Customer.Paid -= OnPaid;
        LordGatherer.Harvested -= OnHarvested;
        if (backpack != null) backpack.Changed -= OnBackpackChanged;
        if (wallet != null) wallet.Changed -= OnGoldChanged;
    }

    void Start()
    {
        if (backpack == null) backpack = FindFirstObjectByType<Backpack>();
        if (backpack != null)
        {
            lastChicken = backpack.Get(ResourceType.Chicken);
            backpack.Changed += OnBackpackChanged;
        }
        wallet = Wallet.Instance != null ? Wallet.Instance : FindFirstObjectByType<Wallet>();
        if (wallet != null)
        {
            lastGold = wallet.Gold;
            wallet.Changed += OnGoldChanged;
        }
    }

    void OnGoldChanged(int goldNow)
    {
        if (goldNow > lastGold && gold.uiText != null) ShowUi(gold, goldNow - lastGold);
        lastGold = goldNow;
    }

    void OnPaid(int amount, Vector3 at)
    {
        if (gold.worldSprite != null) SpawnWorld(gold.worldSprite, at);
    }

    void OnHarvested(ResourceType type, Vector3 at)
    {
        if (type == ResourceType.DrugPlant) Gain(drugPlant, 1, at);
        else if (type == ResourceType.ChickenMeat) Gain(chickenMeat, 1, at);
    }

    void OnBackpackChanged(ResourceType type, int count)
    {
        if (type != ResourceType.Chicken) return;
        if (count > lastChicken) Gain(chicken, count - lastChicken, backpack.transform.position);
        lastChicken = count;
    }

    void Gain(Entry e, int amount, Vector3 worldPos)
    {
        if (e.worldSprite != null) SpawnWorld(e.worldSprite, worldPos);
        if (e.uiText != null) ShowUi(e, amount);
    }

    // ---------- 월드 이미지 ----------
    void SpawnWorld(Sprite sprite, Vector3 pos)
    {
        var go = new GameObject("GainFx");
        go.transform.position = pos + Vector3.up * worldHeight;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = 100;
        float size = Mathf.Max(sprite.bounds.size.x, sprite.bounds.size.y);
        float baseScale = size > 0f ? worldSize / size : 1f;
        StartCoroutine(AnimateWorld(go.transform, sr, baseScale));
    }

    System.Collections.IEnumerator AnimateWorld(Transform t, SpriteRenderer sr, float baseScale)
    {
        Vector3 start = t.position;
        float time = 0f;
        while (time < worldDuration && t != null)
        {
            time += Time.deltaTime;
            float k = time / worldDuration;
            t.position = start + Vector3.up * (worldRise * (1f - (1f - k) * (1f - k)));
            float pop = k < 0.15f ? Mathf.Lerp(0.5f, 1.15f, k / 0.15f) : Mathf.Lerp(1.15f, 1f, Mathf.Clamp01((k - 0.15f) / 0.15f));
            t.localScale = Vector3.one * (baseScale * pop);
            Camera cam = Camera.main;
            if (cam != null) t.rotation = cam.transform.rotation;
            Color c = sr.color;
            c.a = k < 0.6f ? 1f : 1f - (k - 0.6f) / 0.4f;
            sr.color = c;
            yield return null;
        }
        if (t != null) Destroy(t.gameObject);
    }

    // ---------- UI 글자 ----------
    void ShowUi(Entry e, int amount)
    {
        if (e.live != null && Time.unscaledTime - e.liveTime < mergeWindow)
        {
            e.liveAmount += amount;
            e.liveText.text = "+" + e.liveAmount;
            e.liveTime = Time.unscaledTime;
            return;
        }

        // 숫자 텍스트의 자식으로, 숫자 바로 아래에 같은 정렬로 붙인다
        RectTransform anchor = e.uiText.rectTransform;
        var text = new GameObject("GainText", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
        RectTransform rt = text.rectTransform;
        rt.SetParent(anchor, false);
        rt.anchorMin = new Vector2(0f, 0f);
        rt.anchorMax = new Vector2(1f, 0f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.sizeDelta = new Vector2(0f, uiFontSize + 10f);
        rt.anchoredPosition = uiOffset;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.font = e.uiText.font;
        text.fontSize = uiFontSize;
        text.fontStyle = FontStyles.Bold;
        text.alignment = e.uiText.alignment;
        text.color = uiColor;
        text.outlineWidth = 0.25f;
        text.outlineColor = uiOutline;
        text.raycastTarget = false;
        text.text = "+" + amount;

        e.live = rt;
        e.liveText = text;
        e.liveAmount = amount;
        e.liveTime = Time.unscaledTime;
        StartCoroutine(AnimateUi(e, rt, text));
    }

    System.Collections.IEnumerator AnimateUi(Entry e, RectTransform rt, TMP_Text text)
    {
        Vector2 start = rt.anchoredPosition;
        while (rt != null)
        {
            // 합쳐질 때마다 시간이 다시 시작된다
            float k = (Time.unscaledTime - e.liveTime) / uiDuration;
            if (e.live != rt) k = Mathf.Max(k, 0f);
            if (k >= 1f) break;
            rt.anchoredPosition = start + Vector2.up * (uiRise * k);
            float pop = k < 0.12f ? Mathf.Lerp(0.6f, 1.15f, k / 0.12f) : Mathf.Lerp(1.15f, 1f, Mathf.Clamp01((k - 0.12f) / 0.12f));
            rt.localScale = Vector3.one * pop;
            text.alpha = k < 0.6f ? 1f : 1f - (k - 0.6f) / 0.4f;
            yield return null;
        }
        if (e.live == rt) e.live = null;
        if (rt != null) Destroy(rt.gameObject);
    }
}
