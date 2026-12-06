
using UnityEngine;
using System.Collections;

public class PoliceWhiteBurst : MonoBehaviour
{
    [Header("파티클 설정")]
    [Tooltip("If set, spawn this effect prefab instead of the code-made white smoke")]
    public GameObject burstPrefab;
    [Tooltip("Effect prefab scale")]
    public float burstPrefabScale = 1f;
    [Tooltip("Seconds before the spawned effect is removed")]
    public float burstPrefabLifetime = 3f;

    public int particleCount = 30;
    public float burstHeight = 1.0f;
    public float burstRadius = 0.35f;
    public float particleSpeed = 1.8f;
    public float particleSize = 1.0f;
    public float particleLifetime = 2.0f;

    [Header("연기 확산 설정")]
    public float upwardSpeed = 1.2f;
    public float spreadSpeed = 0.5f;
    public float noiseStrength = 0.6f;
    public float smokeSizeMin = 0.7f;
    public float smokeSizeMax = 1.4f;

    [Header("흰색 섬광 설정")]
    public float flashSize = 2.5f;
    public float flashDuration = 0.3f;

    private Police police;
    private Renderer[] renderers;
    private bool played = false;

    private void Awake()
    {
        police = GetComponent<Police>();
        renderers = GetComponentsInChildren<Renderer>(true);
    }

    private void LateUpdate()
    {
        if (police == null)
        {
            police = GetComponent<Police>();
            return;
        }

        if (!police.IsAlive && !played)
        {
            Debug.Log("[WhiteBurst] 경찰 사망 감지 성공!");
            PlayBurst();
        }
    }

    private void PlayBurst()
    {
        if (played) return;

        played = true;

        Vector3 effectPosition =
            transform.position + Vector3.up * burstHeight;

        // 경찰 모델 숨기기
        if (renderers != null)
        {
            foreach (Renderer r in renderers)
            {
                if (r != null)
                    r.enabled = false;
            }
        }

        // 원형 섬광 제거
        if (burstPrefab != null)
        {
            GameObject fx = Instantiate(burstPrefab, effectPosition, burstPrefab.transform.rotation);
            fx.transform.localScale *= burstPrefabScale;
            Destroy(fx, burstPrefabLifetime);
        }
        else
        {
            CreateWhiteParticles(effectPosition);
        }

        Debug.Log("[WhiteBurst] 흰색 이펙트 생성 완료!");
    }

    // =========================================
    // 흰색 섬광
    // =========================================

    private void CreateFlash(Vector3 position)
    {
        GameObject flash =
            GameObject.CreatePrimitive(PrimitiveType.Sphere);

        flash.name = "White_Burst_Flash";
        flash.transform.position = position;
        flash.transform.localScale = Vector3.zero;

        Collider col = flash.GetComponent<Collider>();

        if (col != null)
            Destroy(col);

        Renderer rend = flash.GetComponent<Renderer>();
        Material flashMaterial = CreateWhiteMaterial();

        if (flashMaterial != null)
            rend.material = flashMaterial;

        BurstFlash animation = flash.AddComponent<BurstFlash>();
        animation.Initialize(flashSize, flashDuration);
    }

    // =========================================
    // 연기 파티클 생성
    // =========================================

    private void CreateWhiteParticles(Vector3 position)
    {
        GameObject particleObject =
            new GameObject("White_Burst_Particles");

        particleObject.transform.position = position;

        ParticleSystem ps =
            particleObject.AddComponent<ParticleSystem>();

        ps.Stop(
            true,
            ParticleSystemStopBehavior.StopEmittingAndClear
        );

        var main = ps.main;

        main.playOnAwake = false;
        main.loop = false;
        main.duration = 0.5f;

        main.startLifetime =
            new ParticleSystem.MinMaxCurve(
                particleLifetime * 0.8f,
                particleLifetime * 1.3f
            );

        main.startSpeed =
            new ParticleSystem.MinMaxCurve(
                particleSpeed * 0.5f,
                particleSpeed
            );

        main.startSize =
            new ParticleSystem.MinMaxCurve(
                particleSize * smokeSizeMin,
                particleSize * smokeSizeMax
            );

        main.startColor = Color.white;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = particleCount;

        main.startRotation =
            new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);

        // 방출
        var emission = ps.emission;
        emission.rateOverTime = 0;

        emission.SetBursts(new ParticleSystem.Burst[]
        {
            new ParticleSystem.Burst(0f, (short)particleCount)
        });

        // 구 형태 방출
        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = burstRadius;

        // 상승 및 확산
        var velocity = ps.velocityOverLifetime;

        velocity.enabled = true;
        velocity.space = ParticleSystemSimulationSpace.Local;

        velocity.x = new ParticleSystem.MinMaxCurve(
            -spreadSpeed,
            spreadSpeed
        );

        velocity.y = new ParticleSystem.MinMaxCurve(
            upwardSpeed * 0.5f,
            upwardSpeed
        );

        velocity.z = new ParticleSystem.MinMaxCurve(
            -spreadSpeed,
            spreadSpeed
        );

        // 자연스러운 흔들림
        var noise = ps.noise;

        noise.enabled = true;
        noise.separateAxes = false;
        noise.strength = noiseStrength;
        noise.frequency = 0.35f;
        noise.scrollSpeed = 0.2f;
        noise.damping = true;

        // 크기 변화
        var sizeOverLifetime = ps.sizeOverLifetime;

        sizeOverLifetime.enabled = true;

        AnimationCurve sizeCurve = new AnimationCurve(
            new Keyframe(0f, 0.65f),
            new Keyframe(0.35f, 1.15f),
            new Keyframe(1f, 1.3f)
        );

        sizeOverLifetime.size =
            new ParticleSystem.MinMaxCurve(1f, sizeCurve);

        // 투명도 변화
        var color = ps.colorOverLifetime;
        color.enabled = true;

        Gradient gradient = new Gradient();

        gradient.SetKeys(
            new GradientColorKey[]
            {
                new GradientColorKey(Color.white, 0f),
                new GradientColorKey(Color.white, 1f)
            },
            new GradientAlphaKey[]
            {
                new GradientAlphaKey(0f, 0f),
                new GradientAlphaKey(0.65f, 0.08f),
                new GradientAlphaKey(0.7f, 0.3f),
                new GradientAlphaKey(0.4f, 0.7f),
                new GradientAlphaKey(0f, 1f)
            }
        );

        color.color = gradient;

        // 연기 텍스처 생성
        Texture2D smokeTexture = CreateSmokeTexture();

        // 연기 머티리얼 생성
        Material smokeMaterial = CreateSmokeMaterial(smokeTexture);

        var particleRenderer =
            ps.GetComponent<ParticleSystemRenderer>();

        particleRenderer.renderMode =
            ParticleSystemRenderMode.Billboard;

        particleRenderer.alignment =
            ParticleSystemRenderSpace.View;

        particleRenderer.sortMode =
            ParticleSystemSortMode.Distance;

        if (smokeMaterial != null)
            particleRenderer.material = smokeMaterial;

        // 재생
        ps.Play();

        float destroyTime = particleLifetime * 1.3f + 1f;

        Destroy(particleObject, destroyTime);

        if (smokeMaterial != null)
            Destroy(smokeMaterial, destroyTime);

        if (smokeTexture != null)
            Destroy(smokeTexture, destroyTime);
    }

    // =========================================
    // 부드러운 연기 텍스처
    // =========================================

    private Texture2D CreateSmokeTexture()
    {
        int resolution = 128;

        Texture2D texture = new Texture2D(
            resolution,
            resolution,
            TextureFormat.RGBA32,
            false
        );

        texture.name = "Generated_Soft_Smoke";
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.filterMode = FilterMode.Bilinear;

        float offsetX = Random.Range(0f, 1000f);
        float offsetY = Random.Range(0f, 1000f);

        for (int y = 0; y < resolution; y++)
        {
            for (int x = 0; x < resolution; x++)
            {
                float u = (float)x / (resolution - 1);
                float v = (float)y / (resolution - 1);

                float dx = (u - 0.5f) * 2f;
                float dy = (v - 0.5f) * 2f;

                float distance = Mathf.Sqrt(dx * dx + dy * dy);

                // 가장자리 투명도
                float edge = 1f - Mathf.SmoothStep(
                    0.15f,
                    1f,
                    distance
                );

                // 불규칙한 연기 질감
                float noise1 = Mathf.PerlinNoise(
                    u * 5f + offsetX,
                    v * 5f + offsetY
                );

                float noise2 = Mathf.PerlinNoise(
                    u * 12f + offsetX,
                    v * 12f + offsetY
                );

                float noise = Mathf.Lerp(
                    noise1,
                    noise2,
                    0.35f
                );

                float alpha = edge * Mathf.Lerp(
                    0.35f,
                    0.65f,
                    noise
                );

                alpha = Mathf.Pow(alpha, 1.5f);

                texture.SetPixel(
                    x,
                    y,
                    new Color(1f, 1f, 1f, alpha)
                );
            }
        }

        texture.Apply();

        return texture;
    }

    // =========================================
    // 투명 연기 머티리얼
    // =========================================

    private Material CreateSmokeMaterial(Texture2D texture)
    {
        Shader shader = Shader.Find(
            "Universal Render Pipeline/Particles/Unlit"
        );

        if (shader == null)
        {
            Debug.LogError(
                "[WhiteBurst] URP Particles Unlit 셰이더를 찾을 수 없습니다."
            );

            return null;
        }

        Material mat = new Material(shader);

        mat.name = "Soft_White_Smoke_Material";

        mat.SetTexture("_BaseMap", texture);
        mat.SetColor("_BaseColor", Color.white);

        // 투명 모드
        mat.SetFloat("_Surface", 1f);
        mat.SetFloat("_Blend", 0f);

        // 알파 블렌딩
        mat.SetInt(
            "_SrcBlend",
            (int)UnityEngine.Rendering.BlendMode.SrcAlpha
        );

        mat.SetInt(
            "_DstBlend",
            (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha
        );

        // 깊이 쓰기 끄기
        mat.SetInt("_ZWrite", 0);

        // 투명 셰이더 설정
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.DisableKeyword("_SURFACE_TYPE_OPAQUE");
        mat.DisableKeyword("_ALPHATEST_ON");

        mat.renderQueue = 3000;

        return mat;
    }

    // =========================================
    // 흰색 섬광 머티리얼
    // =========================================

    private Material CreateWhiteMaterial()
    {
        Shader shader = Shader.Find(
            "Universal Render Pipeline/Unlit"
        );

        if (shader == null)
            shader = Shader.Find("Unlit/Color");

        if (shader == null)
        {
            Debug.LogError(
                "[WhiteBurst] 흰색 셰이더를 찾지 못했습니다."
            );

            return null;
        }

        Material mat = new Material(shader);
        mat.color = Color.white;

        return mat;
    }
}

// =============================================
// 흰색 섬광 애니메이션
// =============================================

public class BurstFlash : MonoBehaviour
{
    private float maxSize;
    private float duration;

    public void Initialize(float size, float time)
    {
        maxSize = size;
        duration = time;

        StartCoroutine(AnimateFlash());
    }

    private IEnumerator AnimateFlash()
    {
        float timer = 0f;

        while (timer < duration)
        {
            timer += Time.deltaTime;

            float progress =
                Mathf.Clamp01(timer / duration);

            float scale =
                Mathf.Sin(progress * Mathf.PI) * maxSize;

            transform.localScale =
                Vector3.one * scale;

            yield return null;
        }

        Destroy(gameObject);
    }
}
