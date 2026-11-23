
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 영주 또는 판매점의 체력이 감소하면
/// 화면 가장자리에 붉은 비네팅 효과를 표시한다.
/// 기존 체력 스크립트는 수정하지 않는다.
/// </summary>
public class DamageVignette : MonoBehaviour
{
    [Header("감시 대상")]
    [SerializeField] private LordHealth lordHealth;
    [SerializeField] private SalesShop salesShop;

    [Header("화면 효과")]
    [SerializeField] private Color vignetteColor = new Color(1f, 0.02f, 0.02f);
    [Tooltip("hit at full HP: peak alpha (faint)")]
    [Range(0f, 1f)]
    [SerializeField] private float peakAlphaAtFullHealth = 0.18f;
    [Tooltip("hit near 0 HP: peak alpha (strong)")]
    [Range(0f, 1f)]
    [SerializeField] private float peakAlphaAtLowHealth = 0.6f;

    [SerializeField] private float fadeInDuration = 0.12f;
    [SerializeField] private float fadeOutDuration = 0.85f;

    [Header("그라데이션")]
    [Range(0f, 1f)]
    [SerializeField] private float innerRadius = 0.72f;

    [SerializeField] private int textureSize = 512;

    private int previousLordHealth;
    private int previousShopHealth;

    private Image vignetteImage;
    private float effectTimer;
    private float peakAlpha;
    private bool effectActive;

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

        CreateVignetteUI();
    }

    void Update()
    {
        bool isNight =
            GameStateManager.Instance != null &&
            GameStateManager.Instance.CurrentState == GameState.Night;

        if (!isNight)
        {
            effectActive = false;
            SetAlpha(0f);
            UpdatePreviousHealth();
            return;
        }

        // 영주 체력 감소 감지
        if (lordHealth != null)
        {
            int current = lordHealth.Health;

            if (current < previousLordHealth)
                PlayEffect((float)current / Mathf.Max(1, lordHealth.MaxHealth));

            previousLordHealth = current;
        }

        // 판매점 체력 감소 감지
        if (salesShop != null)
        {
            int current = salesShop.Health;

            if (current < previousShopHealth)
                PlayEffect((float)current / Mathf.Max(1, salesShop.MaxHealth));

            previousShopHealth = current;
        }

        UpdateEffect();
    }

    void UpdatePreviousHealth()
    {
        if (lordHealth != null)
            previousLordHealth = lordHealth.Health;

        if (salesShop != null)
            previousShopHealth = salesShop.Health;
    }

    /// <summary>healthRatio: remaining HP 0~1. Lower HP = stronger red edge.</summary>
    public void PlayEffect(float healthRatio = 1f)
    {
        float strength = Mathf.Max(peakAlpha * (effectActive ? 1f : 0f),
            Mathf.Lerp(peakAlphaAtLowHealth, peakAlphaAtFullHealth, Mathf.Clamp01(healthRatio)));
        peakAlpha = strength;
        effectTimer = 0f;
        effectActive = true;
    }

    void UpdateEffect()
    {
        if (!effectActive) return;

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

    void CreateVignetteUI()
    {
        GameObject canvasObject = new GameObject("DamageVignetteCanvas");

        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10000;
        canvas.overrideSorting = true;

        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);

        canvasObject.AddComponent<GraphicRaycaster>();

        GameObject imageObject = new GameObject("RedVignette");
        imageObject.transform.SetParent(canvasObject.transform, false);

        RectTransform rect = imageObject.AddComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        vignetteImage = imageObject.AddComponent<Image>();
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

        Color32[] pixels = new Color32[textureSize * textureSize];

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

                gradient = Mathf.SmoothStep(0f, 1f, gradient);

                pixels[y * textureSize + x] = new Color(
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

    void SetAlpha(float alpha)
    {
        if (vignetteImage == null) return;

        vignetteImage.color = new Color(
            vignetteColor.r,
            vignetteColor.g,
            vignetteColor.b,
            alpha
        );
    }
}
