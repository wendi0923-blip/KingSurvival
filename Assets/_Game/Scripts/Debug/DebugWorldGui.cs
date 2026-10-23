using UnityEngine;

/// <summary>
/// 임시 월드 표시: OnGUI 안에서 월드 위치에 텍스트·게이지를 그린다.
/// 6단계 HUD 때 교체한다. 반드시 OnGUI에서 호출한다.
/// </summary>
public static class DebugWorldGui
{
    static GUIStyle labelStyle;

    public static bool WorldToGui(Vector3 world, out Vector2 gui)
    {
        gui = default;
        Camera cam = Camera.main;
        if (cam == null) return false;

        Vector3 sp = cam.WorldToScreenPoint(world);
        if (sp.z < 0f) return false;

        gui = new Vector2(sp.x, Screen.height - sp.y);
        return true;
    }

    /// <summary>월드 위치 중앙에 텍스트. 그린 사각형의 아래쪽 y를 돌려준다.</summary>
    public static float Label(Vector3 world, string text, int fontSize = 16)
    {
        if (!WorldToGui(world, out Vector2 p)) return -1f;

        labelStyle ??= new GUIStyle(GUI.skin.box) { alignment = TextAnchor.MiddleCenter };
        labelStyle.fontSize = fontSize;

        Vector2 size = labelStyle.CalcSize(new GUIContent(text)) + new Vector2(8f, 4f);
        Rect rect = new Rect(p.x - size.x * 0.5f, p.y - size.y * 0.5f, size.x, size.y);
        GUI.Box(rect, text, labelStyle);
        return rect.yMax;
    }

    /// <summary>화면 좌표 기준 게이지 (0~1).</summary>
    public static void Bar(Vector2 center, Vector2 size, float t, Color fill)
    {
        Rect bg = new Rect(center.x - size.x * 0.5f, center.y - size.y * 0.5f, size.x, size.y);
        Color prev = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, 0.6f);
        GUI.DrawTexture(bg, Texture2D.whiteTexture);
        GUI.color = fill;
        GUI.DrawTexture(new Rect(bg.x + 1f, bg.y + 1f, (bg.width - 2f) * Mathf.Clamp01(t), bg.height - 2f), Texture2D.whiteTexture);
        GUI.color = prev;
    }
}
