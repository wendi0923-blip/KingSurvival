using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 페이크 로딩 바 위를 달리는 닭. 스프라이트 프레임을 돌려 재생하고,
/// 로딩 바(Slider)의 채워진 끝을 따라 오른쪽으로 달린다.
/// </summary>
[ExecuteAlways]
[RequireComponent(typeof(Image))]
public class LoadingRunner : MonoBehaviour
{
    [SerializeField] private Slider progressBar;
    [SerializeField] private Sprite[] frames;
    [Tooltip("초당 프레임")]
    [SerializeField] private float fps = 18f;
    [Tooltip("바 끝 기준 위치 보정 (x: 앞뒤, y: 바 위로 띄우는 높이)")]
    [SerializeField] private Vector2 offset = new Vector2(0f, 4f);
    [Tooltip("켜면 좌우 반전")]
    [SerializeField] private bool flipX;

    [Header("먼지")]
    [Tooltip("비우면 먼지 없음 (동그란 스프라이트)")]
    [SerializeField] private Sprite dustSprite;
    [SerializeField] private Color dustColor = new Color(0.85f, 0.78f, 0.65f, 0.9f);
    [Tooltip("먼지가 나오는 간격(초)")]
    [SerializeField] private float dustInterval = 0.12f;
    [Tooltip("닭 발 기준 먼지 시작 위치 (닭 뒤쪽)")]
    [SerializeField] private Vector2 dustOffset = new Vector2(-38f, 8f);
    [SerializeField] private Vector2 dustSizeRange = new Vector2(10f, 18f);
    [SerializeField] private float dustLifetime = 0.5f;
    [Tooltip("먼지가 뒤로·위로 퍼지는 속도 (px/초)")]
    [SerializeField] private Vector2 dustDrift = new Vector2(-60f, 25f);

    private float dustTimer;

    private Image image;
    private RectTransform rt;
    private RectTransform barRect;

    void Awake()
    {
        image = GetComponent<Image>();
        rt = (RectTransform)transform;
        if (progressBar != null) barRect = (RectTransform)progressBar.transform;
        if (flipX) rt.localScale = new Vector3(-Mathf.Abs(rt.localScale.x), rt.localScale.y, rt.localScale.z);
    }

    void Update()
    {
        if (image == null) Awake();
        if (Application.isPlaying && frames != null && frames.Length > 0)
        {
            int i = Mathf.FloorToInt(Time.unscaledTime * fps) % frames.Length;
            image.sprite = frames[i];
        }

        if (barRect == null) return;
        float v = progressBar.normalizedValue;
        Rect r = barRect.rect;
        // 바 안쪽 좌표: 채워진 끝(오른쪽 끝) 위, 바 윗면
        Vector3 local = new Vector3(Mathf.Lerp(r.xMin, r.xMax, v) + offset.x, r.yMax + offset.y, 0f);
        rt.position = barRect.TransformPoint(local);

        if (Application.isPlaying) UpdateDust();
    }

    void UpdateDust()
    {
        if (dustSprite == null) return;
        dustTimer += Time.unscaledDeltaTime;
        if (dustTimer < dustInterval) return;
        dustTimer = 0f;

        var go = new GameObject("Dust", typeof(RectTransform), typeof(Image));
        var d = (RectTransform)go.transform;
        d.SetParent(rt.parent, false);
        d.SetSiblingIndex(rt.GetSiblingIndex()); // 닭 뒤에 그리기
        float dir = flipX ? -1f : 1f;
        Vector3 start = rt.localPosition + new Vector3(dustOffset.x * dir + Random.Range(-4f, 4f), dustOffset.y + Random.Range(-3f, 3f), 0f);
        d.localPosition = start;
        float size = Random.Range(dustSizeRange.x, dustSizeRange.y);
        d.sizeDelta = new Vector2(size, size);
        var img = go.GetComponent<Image>();
        img.sprite = dustSprite;
        img.color = dustColor;
        img.raycastTarget = false;
        StartCoroutine(Puff(d, img, start, new Vector3(dustDrift.x * dir, dustDrift.y, 0f) * Random.Range(0.7f, 1.2f)));
    }

    System.Collections.IEnumerator Puff(RectTransform d, Image img, Vector3 start, Vector3 drift)
    {
        float t = 0f;
        while (t < dustLifetime && d != null)
        {
            t += Time.unscaledDeltaTime;
            float k = t / dustLifetime;
            d.localPosition = start + drift * t;
            d.localScale = Vector3.one * Mathf.Lerp(0.6f, 1.3f, k);
            Color c = dustColor;
            c.a = dustColor.a * (1f - k);
            img.color = c;
            yield return null;
        }
        if (d != null) Destroy(d.gameObject);
    }
}
