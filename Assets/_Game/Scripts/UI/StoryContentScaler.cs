
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(RectTransform))]
public class StoryContentScaler : MonoBehaviour
{
    [Header("화면 여백 비율")]
    [Range(0.5f, 1f)]
    [SerializeField] private float screenPadding = 0.94f;

    private RectTransform content;
    private RectTransform canvasRect;
    private Image[] storyImages;

    private void Awake()
    {
        content = GetComponent<RectTransform>();

        Canvas canvas = GetComponentInParent<Canvas>();

        if (canvas == null)
        {
            Debug.LogError("StoryCanvas를 찾을 수 없습니다.");
            enabled = false;
            return;
        }

        canvasRect = canvas.GetComponent<RectTransform>();

        // 이미지 컴포넌트가 있는 자식들을 모두 가져옴
        storyImages = GetComponentsInChildren<Image>(true);

        content.anchorMin = new Vector2(0.5f, 0.5f);
        content.anchorMax = new Vector2(0.5f, 0.5f);
        content.pivot = new Vector2(0.5f, 0.5f);
    }

    private void LateUpdate()
    {
        if (canvasRect == null || storyImages == null)
            return;

        Bounds bounds = new Bounds();
        bool hasBounds = false;

        // 실제 이미지들의 전체 영역 계산
        foreach (Image image in storyImages)
        {
            if (image == null) continue;

            RectTransform rect = image.rectTransform;

            Vector3[] corners = new Vector3[4];
            rect.GetWorldCorners(corners);

            for (int i = 0; i < 4; i++)
            {
                Vector3 localPoint =
                    content.InverseTransformPoint(corners[i]);

                if (!hasBounds)
                {
                    bounds = new Bounds(localPoint, Vector3.zero);
                    hasBounds = true;
                }
                else
                {
                    bounds.Encapsulate(localPoint);
                }
            }
        }

        if (!hasBounds) return;

        float availableWidth =
            canvasRect.rect.width * screenPadding;

        float availableHeight =
            canvasRect.rect.height * screenPadding;

        float scaleX = availableWidth / bounds.size.x;
        float scaleY = availableHeight / bounds.size.y;

        // 전체 이미지가 화면 안에 들어오는 최대 크기
        float scale = Mathf.Min(scaleX, scaleY);

        content.localScale = Vector3.one * scale;

        // 이미지 전체 영역을 화면 중앙에 배치
        content.anchoredPosition =
            new Vector2(-bounds.center.x * scale,
                        -bounds.center.y * scale);
    }
}
