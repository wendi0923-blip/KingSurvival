using UnityEngine;

/// <summary>
/// 낮 상태에서 수집 범위 안의 가장 가까운 수집 대상(마약식물, 닭고기 더미)을 수집 간격마다 1개씩 캐서 등짐에 넣는다.
/// 이동 중에도 수집한다. 등짐이나 창고가 그 종류로 가득 차면 그 종류는 캐지 않는다.
/// </summary>
[RequireComponent(typeof(Backpack))]
public class LordGatherer : MonoBehaviour
{
    [SerializeField] private float gatherRadius = 2f;
    [SerializeField] private float gatherInterval = 0.3f;

    private Backpack backpack;
    private float timer;

    /// <summary>수집해서 등짐에 넣었을 때. 종류와 수집한 위치 (획득 연출용).</summary>
    public static event System.Action<ResourceType, Vector3> Harvested;

    void Awake()
    {
        backpack = GetComponent<Backpack>();
    }

    void Update()
    {
        GameStateManager gsm = GameStateManager.Instance;
        HarvestNode target = gsm != null && gsm.CurrentState == GameState.Day ? FindNearest() : null;

        if (target == null)
        {
            timer = 0f;
            return;
        }

        timer += Time.deltaTime;
        if (timer < gatherInterval) return;

        timer -= gatherInterval;
        ResourceType type = target.Resource;
        Vector3 at = target.transform.position;
        if (target.TryHarvest() && backpack.TryAdd(type))
        {
            Harvested?.Invoke(type, at);
            if (type == ResourceType.DrugPlant)
                SFXManager.Instance?.PlayDrugPlantGatherSFX();
        }
    }

    HarvestNode FindNearest()
    {
        Vector3 p = transform.position;
        HarvestNode best = null;
        float bestSqr = gatherRadius * gatherRadius;

        foreach (HarvestNode node in HarvestNode.All)
        {
            if (!node.IsAvailable || !backpack.CanGather(node.Resource)) continue;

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
