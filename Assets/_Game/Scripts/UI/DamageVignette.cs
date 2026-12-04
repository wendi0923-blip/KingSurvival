
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 영주 또는 판매점의 체력 감소를 감지한다.
/// 영주 피격: 화면 가장자리 붉은 비네팅
/// 판매점 피격: 가게 공격 경고 UI + 삐용삐용 확대 효과
/// 기존 체력 스크립트는 수정하지 않는다.
/// </summary>
public class DamageVignette : MonoBehaviour
{
    [Header("감시 대상")]
    [SerializeField] private LordHealth lordHealth;
    [SerializeField] private SalesShop salesShop;

    [Header("화면 가장자리 효과")]
    [SerializeField]
    private Color vignetteColor =
        new Color(1f, 0.02f, 0.02f);

    [Tooltip("Hit at full HP: peak alpha")]
    [Range(0f, 1f)]
    [SerializeField] private float peakAlphaAtFullHealth = 0.18f;

    [Tooltip("Hit near 0 HP: peak alpha")]
    [Range(0f, 1f)]
    [SerializeField] private float peakAlphaAtLowHealth = 0.6f;

    [SerializeField] private float fadeInDuration = 0.12f;
    [SerializeField] private float fadeOutDuration = 0.85f;

    [Header("그라데이션")]
    [Range(0f, 1f)]
    [SerializeField] private float innerRadius = 0.72f;

    [SerializeField] private int textureSize = 512;

    [Header("가게 공격 경고 UI")]
    [Tooltip("가게가 공격받을 때 표시할 경고 이미지")]
    [SerializeField] private Image shopWarningImage;

    [Tooltip("경고 이미지 표시 시간")]
    [SerializeField] private float shopWarningDuration = 2f;

    [Header("경고 UI 펄스 효과")]
    [Tooltip("경고 이미지 기본 크기 배율")]
    [SerializeField] private float warningBaseScale = 0.5f;

    [Tooltip("기본 크기에서 커지는 최대 배율")]
    [SerializeField] private float warningMaxScale = 1.08f;

    [Tooltip("커졌다 작아지는 반복 속도")]
    [SerializeField] private float warningPulseSpeed = 3.5f;

    private int previousLordHealth;
    private int previousShopHealth;

    private Image vignetteImage;
    private RectTransform warningRect;

    private float effectTimer;
    private float peakAlpha;
    private float shopWarningTimer;

    private bool effectActive;

    // -------------------------
    // 초기화
    // -------------------------

    void Start()
    {
        if (lordHealth == null)
            lordHealth = FindFirstObjectByType<LordHealth>();

        if (salesShop == null)
            salesShop = FindFirstObjectByType<SalesShop>();

        if (lordHealth != null)
            previousLordHealth = lordHealth.Health;

        if (salesShop != null)
            previousShopHealth = salesShop.Health;

        // 가게 경고 UI 초기화
        if (shopWarningImage != null)
        {
            warningRect =
                shopWarningImage.GetComponent<RectTransform>();

            shopWarningImage.enabled = false;
            shopWarningImage.raycastTarget = false;

            if (warningRect != null)
            {
                warningRect.localScale =
                    Vector3.one * warningBaseScale;
            }
        }

        CreateVignetteUI();
    }

    // -------------------------
    // 매 프레임 체력 감지
    // -------------------------

    void Update()
    {
        bool isNight =
            GameStateManager.Instance != null &&
            GameStateManager.Instance.CurrentState == GameState.Night;

        // 밤이 아닐 때 모든 효과 숨김
        if (!isNight)
        {
            effectActive = false;
            peakAlpha = 0f;

            SetAlpha(0f);
            HideShopWarning();

            UpdatePreviousHealth();
            return;
        }

        // -------------------------
        // 영주 체력 감소 감지
        // -------------------------

        if (lordHealth != null)
        {
            int current = lordHealth.Health;

            if (current < previousLordHealth)
            {
                PlayEffect(
                    (float)current /
                    Mathf.Max(1, lordHealth.MaxHealth)
                );
            }

            previousLordHealth = current;
        }

        // -------------------------
        // 가게 체력 감소 감지
        // -------------------------

        if (salesShop != null)
        {
            int current = salesShop.Health;

            if (current < previousShopHealth)
            {
                // 가게는 붉은 화면 효과 대신 경고 UI 표시
                ShowShopWarning();
            }

            previousShopHealth = current;
        }

        UpdateEffect();
        UpdateShopWarning();
    }

    // -------------------------
    // 체력 기록 갱신
    // -------------------------

    void UpdatePreviousHealth()
    {
        if (lordHealth != null)
            previousLordHealth = lordHealth.Health;

        if (salesShop != null)
            previousShopHealth = salesShop.Health;
    }

    // -------------------------
    // 영주 피격 효과
    // -------------------------

    /// <summary>
    /// healthRatio: remaining HP 0~1.
    /// Lower HP = stronger red edge.
    /// </summary>
    public void PlayEffect(float healthRatio = 1f)
    {
        float strength = Mathf.Max(
            peakAlpha * (effectActive ? 1f : 0f),
            Mathf.Lerp(
                peakAlphaAtLowHealth,
                peakAlphaAtFullHealth,
                Mathf.Clamp01(healthRatio)
            )
        );

        peakAlpha = strength;
        effectTimer = 0f;
        effectActive = true;
    }

    void UpdateEffect()
    {
        if (!effectActive)
            return;

        effectTimer += Time.unscaledDeltaTime;

        float alpha;

        if (effectTimer < fadeInDuration)
        {
            alpha = Mathf.Lerp(
                0f,
                peakAlpha,
                effectTimer / fadeInDuration
            );
        }
        else
        {
            float elapsed = effectTimer - fadeInDuration;

            alpha = Mathf.Lerp(
                peakAlpha,
                0f,
                Mathf.Clamp01(elapsed / fadeOutDuration)
            );
        }

        SetAlpha(alpha);

        if (effectTimer >= fadeInDuration + fadeOutDuration)
        {
            effectActive = false;
            peakAlpha = 0f;
            SetAlpha(0f);
        }
    }

    // -------------------------
    // 가게 공격 경고 UI
    // -------------------------

    void ShowShopWarning()
    {
        if (shopWarningImage == null)
            return;

        // 공격받을 때마다 표시 시간 갱신
        shopWarningTimer = shopWarningDuration;

        shopWarningImage.enabled = true;
    }

    void UpdateShopWarning()
    {
        if (shopWarningImage == null)
            return;

        if (!shopWarningImage.enabled)
            return;

        shopWarningTimer -= Time.unscaledDeltaTime;

        // 삐용삐용 확대·축소 효과
        UpdateWarningPulse();

        if (shopWarningTimer <= 0f)
        {
            HideShopWarning();
        }
    }

    // -------------------------
    // 경고 UI 펄스 효과
    // -------------------------

    void UpdateWarningPulse()
    {
        if (warningRect == null)
            return;

        // 0~1 사이를 반복하는 부드러운 값
        float pulse = (
            Mathf.Sin(
                Time.unscaledTime *
                warningPulseSpeed *
                Mathf.PI * 2f
            ) + 1f
        ) * 0.5f;

        // 기본 크기와 최대 확대 크기 사이 반복
        float scale = Mathf.Lerp(
            warningBaseScale,
            warningBaseScale * warningMaxScale,
            pulse
        );

        warningRect.localScale =
            Vector3.one * scale;
    }

    // -------------------------
    // 경고 UI 숨기기
    // -------------------------

    void HideShopWarning()
    {
        shopWarningTimer = 0f;

        if (shopWarningImage != null)
            shopWarningImage.enabled = false;

        if (warningRect != null)
        {
            warningRect.localScale =
                Vector3.one * warningBaseScale;
        }
    }

    // -------------------------
    // 붉은 비네팅 UI 생성
    // -------------------------

    void CreateVignetteUI()
    {
        GameObject canvasObject =
            new GameObject("DamageVignetteCanvas");

        Canvas canvas =
            canvasObject.AddComponent<Canvas>();

        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10000;
        canvas.overrideSorting = true;

        CanvasScaler scaler =
            canvasObject.AddComponent<CanvasScaler>();

        scaler.uiScaleMode =
            CanvasScaler.ScaleMode.ScaleWithScreenSize;

        scaler.referenceResolution =
            new Vector2(1920, 1080);

        canvasObject.AddComponent<GraphicRaycaster>();

        GameObject imageObject =
            new GameObject("RedVignette");

        imageObject.transform.SetParent(
            canvasObject.transform,
            false
        );

        RectTransform rect =
            imageObject.AddComponent<RectTransform>();

        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        vignetteImage =
            imageObject.AddComponent<Image>();

        vignetteImage.sprite = CreateVignetteSprite();

        vignetteImage.color = new Color(
            vignetteColor.r,
            vignetteColor.g,
            vignetteColor.b,
            0f
        );

        vignetteImage.raycastTarget = false;
        vignetteImage.type = Image.Type.Simple;
    }

    // -------------------------
    // 비네팅 스프라이트 생성
    // -------------------------

    Sprite CreateVignetteSprite()
    {
        Texture2D texture = new Texture2D(
            textureSize,
            textureSize,
            TextureFormat.RGBA32,
            false
        );

        texture.wrapMode = TextureWrapMode.Clamp;
        texture.filterMode = FilterMode.Bilinear;

        Color32[] pixels =
            new Color32[textureSize * textureSize];

        for (int y = 0; y < textureSize; y++)
        {
            for (int x = 0; x < textureSize; x++)
            {
                float u = (float)x / (textureSize - 1);
                float v = (float)y / (textureSize - 1);

                float edge = Mathf.Max(
                    Mathf.Abs(u * 2f - 1f),
                    Mathf.Abs(v * 2f - 1f)
                );

                float gradient = Mathf.InverseLerp(
                    innerRadius,
                    1f,
                    edge
                );

                gradient = Mathf.SmoothStep(
                    0f,
                    1f,
                    gradient
                );

                pixels[y * textureSize + x] =
                    new Color(
                        vignetteColor.r,
                        vignetteColor.g,
                        vignetteColor.b,
                        gradient
                    );
            }
        }

        texture.SetPixels32(pixels);
        texture.Apply();

        return Sprite.Create(
            texture,
            new Rect(0, 0, textureSize, textureSize),
            new Vector2(0.5f, 0.5f)
        );
    }

    // -------------------------
    // 비네팅 투명도 설정
    // -------------------------

    void SetAlpha(float alpha)
    {
        if (vignetteImage == null)
            return;

        vignetteImage.color = new Color(
            vignetteColor.r,
            vignetteColor.g,
            vignetteColor.b,
            alpha
        );
    }
}
