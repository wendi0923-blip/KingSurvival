using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// 시설 위에 뜨는 크림 말풍선 라벨 (Canvas UI). 사장이 가까이 오면 나타난다.
/// 대상: 업그레이드 칸, 창고, 판매점, 제조실. 대상 컴포넌트의 값을 읽어 표시한다.
/// 이 라벨이 붙은 대상은 자기 OnGUI 임시 라벨을 그리지 않는다 (Covers).
/// </summary>
public class WorldLabel : MonoBehaviour
{
    public enum Source { UpgradeCell, Storehouse, SalesShop, Kitchen }

    static readonly HashSet<Object> covered = new HashSet<Object>();
    public static bool Covers(Object target) => target != null && covered.Contains(target);

    [Header("대상")]
    [SerializeField] private Source source;
    [SerializeField] private MonoBehaviour target;
    [Tooltip("대상 위로 띄우는 높이 (월드)")]
    [SerializeField] private float height = 4f;

    [Header("표시 조건")]
    [Tooltip("사장이 이 거리(수평) 안에 있을 때만 표시")]
    [SerializeField] private float showRadius = 6f;
    [SerializeField] private float fadeSpeed = 10f;

    [Header("UI")]
    [SerializeField] private CanvasGroup group;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text detailText;
    [SerializeField] private GameObject barRow;
    [SerializeField] private RectTransform barFill;
    [SerializeField] private TMP_Text barValueText;
    [SerializeField] private GameObject coinIcon;

    private static Transform lord;
    private Camera cam;
    private RectTransform rect;
    private RectTransform parentRect;

    void OnEnable() { if (target != null) covered.Add(target); }
    void OnDisable() { if (target != null) covered.Remove(target); }

    void Start()
    {
        cam = Camera.main;
        rect = (RectTransform)transform;
        parentRect = (RectTransform)transform.parent;
        if (group != null) group.alpha = 0f;
    }

    void LateUpdate()
    {
        if (lord == null)
        {
            LordHealth lh = FindFirstObjectByType<LordHealth>();
            if (lh != null) lord = lh.transform;
        }

        bool show = target != null && target.isActiveAndEnabled && Near() && Fill();
        Vector3 world = target != null ? target.transform.position + Vector3.up * height : Vector3.zero;
        if (show && cam != null)
        {
            Vector3 sp = cam.WorldToScreenPoint(world);
            if (sp.z <= 0f) show = false;
            else
            {
                Canvas canvas = GetComponentInParent<Canvas>();
                Camera uiCam = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
                if (RectTransformUtility.ScreenPointToLocalPointInRectangle(parentRect, sp, uiCam, out Vector2 local))
                    rect.anchoredPosition = local;
            }
        }

        if (group != null)
        {
            group.alpha = Mathf.MoveTowards(group.alpha, show ? 1f : 0f, fadeSpeed * Time.unscaledDeltaTime);
            group.gameObject.SetActive(group.alpha > 0.001f || show);
        }
    }

    bool Near()
    {
        if (lord == null) return true;
        Vector3 d = lord.position - target.transform.position;
        d.y = 0f;
        return d.sqrMagnitude <= showRadius * showRadius;
    }

    /// <summary>대상별 내용을 채운다. 표시하지 않을 상태면 false.</summary>
    bool Fill()
    {
        GameStateManager gsm = GameStateManager.Instance;
        bool day = gsm == null || gsm.CurrentState == GameState.Day;

        switch (source)
        {
            case Source.UpgradeCell:
            {
                var cell = target as UpgradeCell;
                if (cell == null || !cell.IsOpen) return false;
                Set(cell.Title, null, true, cell.Progress, $"{cell.RequiredAmount - cell.Remaining}/{cell.RequiredAmount}", true);
                return true;
            }
            case Source.Storehouse:
            {
                var store = target as Storehouse;
                if (store == null) return false;
                string lines = "";
                foreach (ResourceType type in ResourceTypeExtensions.All)
                    if (type.IsStored()) lines += (lines.Length > 0 ? "\n" : "") + $"{type.DisplayName()} {store.Get(type)} / {store.Capacity(type)}";
                Set($"창고 Lv{store.Level}", lines, false, 0f, null, false);
                return true;
            }
            case Source.SalesShop:
            {
                var shop = target as SalesShop;
                if (shop == null || !day) return false; // 급습 중 체력은 상단 HUD가 표시
                Set("판매점", $"치킨 1개 {shop.CurrentLevel.pricePerChicken}골드", false, 0f, null, false);
                return true;
            }
            case Source.Kitchen:
            {
                var kitchen = target as Kitchen;
                if (kitchen == null) return false;
                string detail = $"치킨 1개 {kitchen.CraftTime:0.#}초";
                if (!string.IsNullOrEmpty(kitchen.Status)) detail += $"\n{kitchen.Status}";
                Set($"제조실 Lv{kitchen.Level}", detail, kitchen.IsCrafting, kitchen.Progress, null, false);
                return true;
            }
        }
        return false;
    }

    void Set(string title, string detail, bool showBar, float ratio, string barValue, bool coin)
    {
        if (titleText != null) titleText.text = title;
        if (detailText != null)
        {
            detailText.gameObject.SetActive(!string.IsNullOrEmpty(detail));
            detailText.text = detail;
        }
        if (barRow != null) barRow.SetActive(showBar);
        if (barFill != null) barFill.anchorMax = new Vector2(Mathf.Clamp01(ratio), 1f);
        if (barValueText != null)
        {
            barValueText.gameObject.SetActive(!string.IsNullOrEmpty(barValue));
            barValueText.text = barValue;
        }
        if (coinIcon != null) coinIcon.SetActive(coin);
    }
}
