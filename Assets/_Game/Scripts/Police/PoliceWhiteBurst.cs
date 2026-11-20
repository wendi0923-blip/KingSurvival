
using UnityEngine;
using System.Collections;

public class PoliceWhiteBurst : MonoBehaviour
{
    [Header("파티클 설정")]
    public int particleCount = 50;
    public float burstHeight = 1.0f;
    public float burstRadius = 0.5f;
    public float particleSpeed = 5f;
    public float particleSize = 0.8f;
    public float particleLifetime = 1.2f;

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
        // Police 컴포넌트를 찾지 못했으면 다시 검색
        if (police == null)
        {
            police = GetComponent<Police>();
            return;
        }

        // 경찰 사망 감지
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

        // 흰색 섬광 생성
        CreateFlash(effectPosition);

        // 흰색 파티클 생성
        CreateWhiteParticles(effectPosition);

        Debug.Log("[WhiteBurst] 흰색 이펙트 생성 완료!");
    }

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
        rend.material = CreateWhiteMaterial();

        BurstFlash animation = flash.AddComponent<BurstFlash>();
        animation.Initialize(flashSize, flashDuration);
    }

    private void CreateWhiteParticles(Vector3 position)
    {
        GameObject particleObject =
            new GameObject("White_Burst_Particles");

        particleObject.transform.position = position;

        ParticleSystem ps =
            particleObject.AddComponent<ParticleSystem>();

        // 재생 전에 자동 재생 방지 및 정지
        var main = ps.main;

        main.playOnAwake = false;

        ps.Stop(
            true,
            ParticleSystemStopBehavior.StopEmittingAndClear
        );

        // 기본 설정
        main.duration = 0.5f;
        main.loop = false;
        main.startLifetime = particleLifetime;
        main.startSpeed = particleSpeed;
        main.startSize = particleSize;
        main.startColor = Color.white;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = particleCount;

        // 방출 설정
        var emission = ps.emission;

        emission.rateOverTime = 0;

        emission.SetBursts(new ParticleSystem.Burst[]
        {
            new ParticleSystem.Burst(0f, (short)particleCount)
        });

        // 방출 형태
        var shape = ps.shape;

        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = burstRadius;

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
                new GradientAlphaKey(1f, 0f),
                new GradientAlphaKey(1f, 0.6f),
                new GradientAlphaKey(0f, 1f)
            }
        );

        color.color = gradient;

        // 파티클 렌더링
        var particleRenderer =
            ps.GetComponent<ParticleSystemRenderer>();

        particleRenderer.renderMode =
            ParticleSystemRenderMode.Billboard;

        particleRenderer.material = CreateWhiteMaterial();

        // 모든 설정 완료 후 재생
        ps.Play();

        Destroy(particleObject, particleLifetime + 1f);
    }

    private Material CreateWhiteMaterial()
    {
        Shader shader = Shader.Find(
            "Universal Render Pipeline/Particles/Unlit"
        );

        if (shader == null)
            shader = Shader.Find(
                "Universal Render Pipeline/Unlit"
            );

        if (shader == null)
            shader = Shader.Find(
                "Particles/Standard Unlit"
            );

        if (shader == null)
            shader = Shader.Find("Unlit/Color");

        if (shader == null)
        {
            Debug.LogError(
                "[WhiteBurst] 사용할 수 있는 흰색 셰이더를 찾지 못했습니다."
            );

            return null;
        }

        Material mat = new Material(shader);
        mat.color = Color.white;

        return mat;
    }
}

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

            float progress = Mathf.Clamp01(timer / duration);

            float scale =
                Mathf.Sin(progress * Mathf.PI) * maxSize;

            transform.localScale = Vector3.one * scale;

            yield return null;
        }

        Destroy(gameObject);
    }
}
