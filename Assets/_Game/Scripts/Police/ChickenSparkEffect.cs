
using UnityEngine;

/// <summary>
/// 경찰이 사망하면 치킨 모형을 여러 개 사방으로 발사하는 이펙트.
/// 기존 Police 스크립트는 수정하지 않고 별도 컴포넌트로 작동한다.
/// </summary>
public class ChickenSparkEffect : MonoBehaviour
{
    [Header("치킨 프리팹")]
    [SerializeField] private GameObject[] chickenPrefabs;

    [Header("생성 설정")]
    [SerializeField] private int spawnCount = 12;
    [SerializeField] private Vector3 spawnOffset = new Vector3(0f, 1f, 0f);

    [Header("발사 설정")]
    [SerializeField] private float launchForce = 5f;
    [SerializeField] private float upwardForce = 3f;
    [SerializeField] private float randomTorque = 8f;

    [Header("삭제 설정")]
    [SerializeField] private float lifeTime = 3f;

    private Police police;
    private bool effectPlayed;

    void Start()
    {
        police = GetComponent<Police>();
    }

    void Update()
    {
        if (police == null)
            police = GetComponent<Police>();

        if (police == null || effectPlayed)
            return;

        // 경찰의 체력이 0이 되면 이펙트 실행
        if (!police.IsAlive)
        {
            PlayEffect();
        }
    }

    void OnDestroy()
    {
        // 애니메이션이 없어 바로 삭제되는 경우를 위한 안전장치
        if (police == null)
            police = GetComponent<Police>();

        if (police != null && !police.IsAlive && !effectPlayed)
        {
            PlayEffect();
        }
    }

    void PlayEffect()
    {
        if (effectPlayed) return;
        effectPlayed = true;

        if (chickenPrefabs == null || chickenPrefabs.Length == 0)
        {
            Debug.LogWarning("치킨 프리팹이 등록되지 않았습니다.", this);
            return;
        }

        Vector3 center = transform.position + spawnOffset;

        for (int i = 0; i < spawnCount; i++)
        {
            GameObject prefab =
                chickenPrefabs[Random.Range(0, chickenPrefabs.Length)];

            if (prefab == null) continue;

            GameObject chicken = Instantiate(
                prefab,
                center,
                Random.rotation
            );

            Rigidbody rb = chicken.GetComponent<Rigidbody>();

            if (rb == null)
                rb = chicken.AddComponent<Rigidbody>();

            rb.isKinematic = false;
            rb.useGravity = true;

            // 수평 방향 랜덤 + 위쪽 방향
            Vector2 randomDirection = Random.insideUnitCircle.normalized;

            Vector3 direction = new Vector3(
                randomDirection.x,
                Random.Range(0.4f, 1f),
                randomDirection.y
            ).normalized;

            // 사방으로 튀어나가는 힘
            rb.AddForce(
                direction * launchForce +
                Vector3.up * upwardForce,
                ForceMode.Impulse
            );

            // 랜덤 회전
            rb.AddTorque(
                Random.insideUnitSphere * randomTorque,
                ForceMode.Impulse
            );

            // 일정 시간 후 자동 삭제
            Destroy(chicken, lifeTime);
        }
    }
}
