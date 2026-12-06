
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 제조실 업그레이드 순간 재생되는
/// 귀여운 흰색 구슬 팡! 이펙트.
/// Particle System이나 프리팹이 필요하지 않다.
/// </summary>
public class KitchenUpgradePopEffect : MonoBehaviour
{
    [Header("이펙트 설정")]
    [SerializeField] private int particleCount = 22;
    [SerializeField] private float duration = 0.8f;

    [Header("구슬 크기")]
    [SerializeField] private float minSize = 0.35f;
    [SerializeField] private float maxSize = 0.65f;

    [Header("퍼지는 범위")]
    [SerializeField] private float minDistance = 2.0f;
    [SerializeField] private float maxDistance = 3.5f;
    [SerializeField] private float upwardForce = 0.8f;

    private readonly List<GameObject> particles = new();
    private readonly List<Material> materials = new();

    private static Shader effectShader;

    /// <summary>
    /// 원하는 위치에서 업그레이드 이펙트 재생
    /// </summary>
    public static void Play(Vector3 position)
    {
        GameObject effectObject =
            new GameObject("KitchenUpgradePopEffect");

        effectObject.transform.position = position;

        KitchenUpgradePopEffect effect =
            effectObject.AddComponent<KitchenUpgradePopEffect>();

        effect.StartCoroutine(effect.PlayRoutine());
    }

    IEnumerator PlayRoutine()
    {
        CreateParticles();

        float timer = 0f;

        while (timer < duration)
        {
            timer += Time.deltaTime;

            float progress = Mathf.Clamp01(timer / duration);

            for (int i = 0; i < particles.Count; i++)
            {
                if (particles[i] == null)
                    continue;

                GameObject particle = particles[i];

                Vector3 start = particle.GetComponent<ParticleMotion>().start;
                Vector3 end = particle.GetComponent<ParticleMotion>().end;

                float size = particle.GetComponent<ParticleMotion>().size;

                // 바깥쪽으로 퍼지면서 살짝 위로 튀어 오른다
                float eased = 1f - Mathf.Pow(1f - progress, 2f);

                Vector3 position = Vector3.Lerp(start, end, eased);

                position.y +=
                    Mathf.Sin(progress * Mathf.PI) * upwardForce;

                particle.transform.position =
                    transform.position + position;

                // 처음 커졌다가 마지막에 작아진다
                float scale;

                if (progress < 0.25f)
                {
                    scale = Mathf.Lerp(
                        0.15f,
                        1.15f,
                        progress / 0.25f
                    );
                }
                else
                {
                    scale = Mathf.Lerp(
                        1.15f,
                        0f,
                        (progress - 0.25f) / 0.75f
                    );
                }

                particle.transform.localScale =
                    Vector3.one * size * scale;

                // 서서히 투명해진다
                float alpha = 1f - Mathf.SmoothStep(
                    0.2f,
                    1f,
                    progress
                );

                SetMaterialAlpha(materials[i], alpha);
            }

            yield return null;
        }

        Cleanup();
    }

    void CreateParticles()
    {
        if (effectShader == null)
        {
            effectShader =
                Shader.Find("Universal Render Pipeline/Unlit");

            if (effectShader == null)
                effectShader = Shader.Find("Sprites/Default");
        }

        for (int i = 0; i < particleCount; i++)
        {
            GameObject sphere =
                GameObject.CreatePrimitive(PrimitiveType.Sphere);

            sphere.name = "WhitePop";
            sphere.transform.SetParent(transform);

            // 충돌 판정 제거
            Collider col = sphere.GetComponent<Collider>();

            if (col != null)
                Destroy(col);

            // 퍼져나갈 방향
            Vector3 direction = Random.onUnitSphere;

            // 아래쪽으로 향하지 않도록 조정
            direction.y = Mathf.Abs(direction.y) + 0.2f;
            direction.Normalize();

            float distance = Random.Range(
                minDistance,
                maxDistance
            );

            float size = Random.Range(minSize, maxSize);

            ParticleMotion motion =
                sphere.AddComponent<ParticleMotion>();

            motion.start = direction * 0.15f;
            motion.end = direction * distance;
            motion.size = size;

            Material material = new Material(effectShader);

            Color white = new Color(1f, 1f, 1f, 1f);

            if (material.HasProperty("_BaseColor"))
                material.SetColor("_BaseColor", white);

            if (material.HasProperty("_Color"))
                material.SetColor("_Color", white);

            // 투명 렌더링 설정
            if (material.HasProperty("_Surface"))
                material.SetFloat("_Surface", 1f);

            if (material.HasProperty("_Blend"))
                material.SetFloat("_Blend", 0f);

            if (material.HasProperty("_ZWrite"))
                material.SetFloat("_ZWrite", 0f);

            material.renderQueue = 3000;

            Renderer renderer = sphere.GetComponent<Renderer>();
            renderer.material = material;

            particles.Add(sphere);
            materials.Add(material);
        }
    }

    void SetMaterialAlpha(Material material, float alpha)
    {
        if (material == null)
            return;

        Color color = Color.white;
        color.a = alpha;

        if (material.HasProperty("_BaseColor"))
            material.SetColor("_BaseColor", color);

        if (material.HasProperty("_Color"))
            material.SetColor("_Color", color);
    }

    void Cleanup()
    {
        foreach (GameObject particle in particles)
        {
            if (particle != null)
                Destroy(particle);
        }

        foreach (Material material in materials)
        {
            if (material != null)
                Destroy(material);
        }

        Destroy(gameObject);
    }

    void OnDestroy()
    {
        // 중간에 오브젝트가 제거되는 경우에도 생성한 재질 정리
        foreach (Material material in materials)
        {
            if (material != null)
                Destroy(material);
        }
    }

    /// <summary>
    /// 각 구슬의 시작 위치와 도착 위치, 크기
    /// </summary>
    private class ParticleMotion : MonoBehaviour
    {
        public Vector3 start;
        public Vector3 end;
        public float size;
    }
}
