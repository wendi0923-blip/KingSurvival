
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

public static class DebugWorldGui
{
    private class LabelView
    {
        public GameObject root;
        public RectTransform rect;
        public Image background;
        public TextMeshProUGUI text;
    }

    private static Canvas canvas;
    private static bool visible = true;

    /// <summary>월드 라벨·바가 보이는지 (결과 팝업이 떠 있으면 false)</summary>
    public static bool Visible => visible;

    /// <summary>월드 라벨·바 전체를 보이거나 숨긴다. 결과 팝업이 뜰 때 숨긴다.</summary>
    public static void SetVisible(bool value)
    {
        visible = value;
        if (canvas != null) canvas.enabled = value;
    }
    private static RectTransform canvasRect;

    private static readonly Dictionary<int, LabelView> labels = new();
    private static readonly Dictionary<string, LabelView> multipleLabels = new();

    private static void CreateCanvas()
    {
        if (canvas != null) return;

        GameObject canvasObject = new GameObject("DebugWorldGuiCanvas");

        canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        canvas.enabled = visible;

        canvasRect = canvasObject.GetComponent<RectTransform>();

        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        canvasObject.AddComponent<GraphicRaycaster>();
    }

    private static Transform lord;

    /// <summary>사장이 owner 근처(수평 거리 radius 이내)에 있는지. radius가 0 이하이거나 사장을 못 찾으면 true.</summary>
    public static bool IsNear(MonoBehaviour owner, float radius)
    {
        if (owner == null || radius <= 0f) return true;
        if (lord == null)
        {
            LordHealth lh = Object.FindFirstObjectByType<LordHealth>();
            if (lh == null) return true;
            lord = lh.transform;
        }
        Vector3 d = lord.position - owner.transform.position;
        d.y = 0f;
        return d.sqrMagnitude <= radius * radius;
    }

    public static bool WorldToGui(Vector3 world, out Vector2 gui)
    {
        gui = default;

        Camera cam = Camera.main;
        if (cam == null) return false;

        Vector3 screenPosition = cam.WorldToScreenPoint(world);

        if (screenPosition.z < 0f)
            return false;

        gui = new Vector2(
            screenPosition.x,
            Screen.height - screenPosition.y
        );

        return true;
    }

    public static float Label(
        Vector3 world,
        string text,
        int fontSize = 16)
    {
        string key = "Legacy_" + world.GetHashCode();

        if (!multipleLabels.TryGetValue(key, out LabelView view))
        {
            view = CreateLabelView();
            multipleLabels.Add(key, view);
        }

        if (!WorldToGui(world, out Vector2 position))
        {
            view.root.SetActive(false);
            return -1f;
        }

        return UpdateLabel(
            view, position, text,
            TMP_Settings.defaultFontAsset,
            fontSize, true
        );
    }

    public static float Label(
        MonoBehaviour owner,
        Vector3 world,
        string text,
        TMP_FontAsset font = null,
        int fontSize = 16)
    {
        if (owner == null) return -1f;

        int key = owner.GetInstanceID();

        if (!labels.TryGetValue(key, out LabelView view))
        {
            view = CreateLabelView();
            labels.Add(key, view);
        }

        if (!WorldToGui(world, out Vector2 position))
        {
            view.root.SetActive(false);
            return -1f;
        }

        return UpdateLabel(
            view, position, text,
            font != null ? font : TMP_Settings.defaultFontAsset,
            fontSize, true
        );
    }

    public static float Label(
        MonoBehaviour owner,
        Vector3 world,
        string text,
        TMP_FontAsset font,
        int fontSize,
        int uniqueKey)
    {
        if (owner == null) return -1f;

        string key = owner.GetInstanceID() + "_" + uniqueKey;

        if (!multipleLabels.TryGetValue(key, out LabelView view))
        {
            view = CreateLabelView();
            multipleLabels.Add(key, view);
        }

        if (!WorldToGui(world, out Vector2 position))
        {
            view.root.SetActive(false);
            return -1f;
        }

        return UpdateLabel(
            view, position, text,
            font != null ? font : TMP_Settings.defaultFontAsset,
            fontSize, true
        );
    }

    // 화면 좌표용 라벨: 배경 없이 출력
    public static float ScreenLabel(
        MonoBehaviour owner,
        Vector2 position,
        string text,
        TMP_FontAsset font,
        int fontSize = 16)
    {
        if (owner == null) return -1f;

        int key = owner.GetInstanceID();

        if (!labels.TryGetValue(key, out LabelView view))
        {
            view = CreateLabelView();
            labels.Add(key, view);
        }

        return UpdateLabel(
            view, position, text,
            font != null ? font : TMP_Settings.defaultFontAsset,
            fontSize, false
        );
    }

    // 하나의 오브젝트에서 여러 화면 라벨 사용
    public static float ScreenLabel(
        MonoBehaviour owner,
        Vector2 position,
        string text,
        TMP_FontAsset font,
        int fontSize,
        int uniqueKey)
    {
        if (owner == null) return -1f;

        string key = owner.GetInstanceID() + "_" + uniqueKey;

        if (!multipleLabels.TryGetValue(key, out LabelView view))
        {
            view = CreateLabelView();
            multipleLabels.Add(key, view);
        }

        return UpdateLabel(
            view, position, text,
            font != null ? font : TMP_Settings.defaultFontAsset,
            fontSize, false
        );
    }

    private static LabelView CreateLabelView()
    {
        CreateCanvas();

        GameObject root = new GameObject("WorldLabel");
        root.transform.SetParent(canvas.transform, false);

        RectTransform rect = root.AddComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);

        Image background = root.AddComponent<Image>();
        background.color = new Color(0f, 0f, 0f, 0.7f);
        background.raycastTarget = false;

        GameObject textObject = new GameObject("LabelText");
        textObject.transform.SetParent(root.transform, false);

        RectTransform textRect = textObject.AddComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(4f, 2f);
        textRect.offsetMax = new Vector2(-4f, -2f);

        TextMeshProUGUI tmp = textObject.AddComponent<TextMeshProUGUI>();
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = Color.white;
        tmp.raycastTarget = false;

        return new LabelView
        {
            root = root,
            rect = rect,
            background = background,
            text = tmp
        };
    }

    private static float UpdateLabel(
        LabelView view,
        Vector2 position,
        string text,
        TMP_FontAsset font,
        int fontSize,
        bool showBackground)
    {
        if (view == null || view.root == null)
            return -1f;

        CreateCanvas();

        view.root.SetActive(true);
        view.background.enabled = showBackground;

        view.text.font = font;
        view.text.fontSize = fontSize;
        view.text.text = text;
        view.text.alignment = TextAlignmentOptions.Center;

        Vector2 preferredSize = view.text.GetPreferredValues(text);
        Vector2 size = preferredSize + new Vector2(8f, 4f);

        view.rect.sizeDelta = size;

        Vector2 screenPosition = new Vector2(
            position.x,
            Screen.height - position.y
        );

        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
            canvasRect,
            screenPosition,
            null,
            out Vector2 localPoint))
        {
            view.rect.anchoredPosition = localPoint;
        }

        return position.y + size.y * 0.5f;
    }

    public static void Hide(MonoBehaviour owner)
    {
        if (owner == null) return;

        int key = owner.GetInstanceID();

        if (labels.TryGetValue(key, out LabelView view))
        {
            if (view.root != null)
                view.root.SetActive(false);
        }
    }

    public static void Hide(MonoBehaviour owner, int uniqueKey)
    {
        if (owner == null) return;

        string key = owner.GetInstanceID() + "_" + uniqueKey;

        if (multipleLabels.TryGetValue(key, out LabelView view))
        {
            if (view.root != null)
                view.root.SetActive(false);
        }
    }

    public static void Remove(MonoBehaviour owner)
    {
        if (owner == null) return;

        int key = owner.GetInstanceID();

        if (labels.TryGetValue(key, out LabelView view))
        {
            if (view.root != null)
                Object.Destroy(view.root);

            labels.Remove(key);
        }
    }

    public static void Remove(MonoBehaviour owner, int uniqueKey)
    {
        if (owner == null) return;

        string key = owner.GetInstanceID() + "_" + uniqueKey;

        if (multipleLabels.TryGetValue(key, out LabelView view))
        {
            if (view.root != null)
                Object.Destroy(view.root);

            multipleLabels.Remove(key);
        }
    }

    public static void RemoveAll(MonoBehaviour owner)
    {
        if (owner == null) return;

        int ownerId = owner.GetInstanceID();

        Remove(owner);

        List<string> keysToRemove = new List<string>();

        foreach (var pair in multipleLabels)
        {
            if (pair.Key.StartsWith(ownerId + "_"))
            {
                if (pair.Value.root != null)
                    Object.Destroy(pair.Value.root);

                keysToRemove.Add(pair.Key);
            }
        }

        foreach (string key in keysToRemove)
            multipleLabels.Remove(key);
    }

    public static void Bar(
        Vector2 center,
        Vector2 size,
        float t,
        Color fill)
    {
        if (!visible) return;

        Rect background = new Rect(
            center.x - size.x * 0.5f,
            center.y - size.y * 0.5f,
            size.x,
            size.y
        );

        Color previousColor = GUI.color;

        GUI.color = new Color(0f, 0f, 0f, 0.6f);
        GUI.DrawTexture(background, Texture2D.whiteTexture);

        GUI.color = fill;

        GUI.DrawTexture(
            new Rect(
                background.x + 1f,
                background.y + 1f,
                (background.width - 2f) * Mathf.Clamp01(t),
                background.height - 2f
            ),
            Texture2D.whiteTexture
        );

        GUI.color = previousColor;
    }
}
