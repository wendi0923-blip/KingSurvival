using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 판매 게이지 옆 사이렌 아이콘.
/// 게이지가 blinkFromRatio(기본 2/3) 이상이면 사이렌처럼 깜빡이며 빛난다 (빛 번짐 + 커졌다 작아짐 + 밝기 깜빡임).
/// 가득 차면 더 빨리 깜빡인다.
/// </summary>
public class SirenBlink : MonoBehaviour
{
    [Header("참조 (비우면 자동)")]
    [Tooltip("사이렌 아이콘 이미지. 비우면 이 오브젝트의 Image")]
    [SerializeField] private Image siren;

    [Tooltip("사이렌 뒤에서 번지는 빛 이미지")]
    [SerializeField] private Image glow;

    [Tooltip("비우면 SalesGauge.Instance")]
    [SerializeField] private SalesGauge gauge;

    [Header("깜빡임 시작")]
    [Tooltip("게이지가 이 비율 이상이면 깜빡이기 시작 (0.667 = 2/3)")]
    [Range(0f, 1f)]
    [SerializeField] private float blinkFromRatio = 0.667f;

    [Tooltip("초당 깜빡임 횟수")]
    [SerializeField] private float blinksPerSecond = 1.5f;

    [Tooltip("가득 찼을 때 초당 깜빡임 횟수")]
    [SerializeField] private float fullBlinksPerSecond = 2.5f;

    [Header("모양")]
    [Tooltip("가장 밝을 때 아이콘 크기 배율")]
    [SerializeField] private float punchScale = 1.2f;

    [Tooltip("깜빡임 꺼진 순간의 아이콘 색 (켜진 순간은 흰색 = 원래 색)")]
    [SerializeField] private Color dimColor = new Color(0.7f, 0.55f, 0.55f, 1f);

    [SerializeField] private Color glowColor = new Color(1f, 0.15f, 0.1f, 1f);

    [Range(0f, 1f)]
    [SerializeField] private float glowMaxAlpha = 0.85f;

    [Tooltip("빛 번짐이 가장 작을 때 크기 배율")]
    [SerializeField] private float glowMinScale = 0.6f;

    private Vector3 baseScale = Vector3.one;
    private float phase;

    void Awake()
    {
        if (siren == null) siren = GetComponent<Image>();
        baseScale = transform.localScale;
    }

    void OnEnable()
    {
        phase = 0f;
        Apply(0f, false);
    }

    void OnDisable()
    {
        Apply(0f, false);
    }

    void Update()
    {
        if (gauge == null) gauge = SalesGauge.Instance;

        float ratio = gauge != null && gauge.Required > 0 ? (float)gauge.Current / gauge.Required : 0f;
        bool active = gauge != null && ratio >= blinkFromRatio;

        if (!active)
        {
            phase = 0f;
            Apply(0f, false);
            return;
        }

        // 꺼진 상태(0)에서 시작해 켜졌다 꺼짐을 반복
        phase += Time.deltaTime * (gauge.IsFull ? fullBlinksPerSecond : blinksPerSecond);
        float k = Mathf.Abs(Mathf.Sin(phase * Mathf.PI));
        Apply(k, true);
    }

    /// <summary>k: 0 = 꺼짐, 1 = 가장 밝음. active가 아니면 원래 모습.</summary>
    void Apply(float k, bool active)
    {
        transform.localScale = baseScale * (active ? Mathf.Lerp(1f, punchScale, k) : 1f);

        if (siren != null)
            siren.color = active ? Color.Lerp(dimColor, Color.white, k) : Color.white;

        if (glow != null)
        {
            Color c = glowColor;
            c.a = active ? glowMaxAlpha * k : 0f;
            glow.color = c;
            glow.rectTransform.localScale = Vector3.one * (active ? Mathf.Lerp(glowMinScale, 1f, k) : glowMinScale);
        }
    }
}
