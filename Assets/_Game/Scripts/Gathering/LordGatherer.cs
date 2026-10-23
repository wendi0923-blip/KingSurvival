using UnityEngine;

/// <summary>
/// 낮 상태에서 수집 범위 안의 가장 가까운 대나무를 수집 간격마다 1개씩 캐서 WoodCarrier로 넘긴다.
/// 이동 중에도 수집한다. 운반량이 최대면 캐지 않는다.
/// </summary>
[RequireComponent(typeof(WoodCarrier))]
public class LordGatherer : MonoBehaviour
{
    [SerializeField] private float gatherRadius = 2f;
    [SerializeField] private float gatherInterval = 0.3f;

    private WoodCarrier carrier;
    private float timer;

    void Awake()
    {
        carrier = GetComponent<WoodCarrier>();
    }

    void Update()
    {
        GameStateManager gsm = GameStateManager.Instance;
        bool canGather = gsm != null && gsm.CurrentState == GameState.Day && !carrier.IsFull;
        BambooNode target = canGather ? FindNearest() : null;

        if (target == null)
        {
            timer = 0f;
            return;
        }

        timer += Time.deltaTime;
        if (timer < gatherInterval) return;

        timer -= gatherInterval;
        if (target.TryHarvest()) carrier.TryAdd();
    }

    BambooNode FindNearest()
    {
        Vector3 p = transform.position;
        BambooNode best = null;
        float bestSqr = gatherRadius * gatherRadius;

        foreach (BambooNode node in BambooNode.All)
        {
            if (!node.IsAvailable) continue;

            Vector3 d = node.transform.position - p;
            d.y = 0f;
            float sqr = d.sqrMagnitude;
            if (sqr <= bestSqr)
            {
                bestSqr = sqr;
                best = node;
            }
        }
        return best;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(transform.position, gatherRadius);
    }
}
