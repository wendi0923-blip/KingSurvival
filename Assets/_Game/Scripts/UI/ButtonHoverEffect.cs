
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class ButtonHoverEffect : MonoBehaviour,
    IPointerEnterHandler,
    IPointerExitHandler,
    IPointerDownHandler,
    IPointerUpHandler
{
    [Header("크기 설정")]
    public float hoverScale = 1.05f;
    public float clickScale = 0.97f;
    public float animationSpeed = 12f;

    [Header("색상 설정")]
    public Color normalColor = Color.white;
    public Color hoverColor = new Color(1f, 0.92f, 0.78f, 1f);
    public Color clickColor = new Color(0.65f, 0.45f, 0.3f, 1f);

    private RectTransform rectTransform;
    private Graphic targetGraphic;

    private Vector3 originalScale;
    private Color targetColor;

    private bool isHovering;
    private bool isClicking;

    void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        targetGraphic = GetComponent<Graphic>();

        originalScale = rectTransform.localScale;
        targetColor = normalColor;

        if (targetGraphic != null)
            targetGraphic.color = normalColor;

        // 기존 Outline 제거
        Outline oldOutline = GetComponent<Outline>();
        if (oldOutline != null)
            Destroy(oldOutline);
    }

    void Update()
    {
        float t = Time.unscaledDeltaTime * animationSpeed;

        float scale = 1f;

        if (isClicking)
            scale = clickScale;
        else if (isHovering)
            scale = hoverScale;

        rectTransform.localScale = Vector3.Lerp(
            rectTransform.localScale,
            originalScale * scale,
            t
        );

        if (targetGraphic != null)
        {
            targetGraphic.color = Color.Lerp(
                targetGraphic.color,
                targetColor,
                t
            );
        }
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        isHovering = true;

        if (!isClicking)
            targetColor = hoverColor;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        isHovering = false;

        if (!isClicking)
            targetColor = normalColor;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        isClicking = true;
        targetColor = clickColor;
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        isClicking = false;

        targetColor = isHovering ? hoverColor : normalColor;
    }
}
