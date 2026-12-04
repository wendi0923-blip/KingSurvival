using UnityEngine;

/// <summary>낮(영업) 상태에서 공격 범위 안의 가장 가까운 닭(Deer)을 공격 간격마다 자동 공격한다.</summary>
public class LordHunter : MonoBehaviour
{
    [SerializeField] private float attackRadius = 2f;
    [SerializeField] private float attackInterval = 0.5f;
    [SerializeField] private int damage = 1;

    private float timer;

    void Update()
    {
        GameStateManager gsm = GameStateManager.Instance;
        Deer target = gsm != null && gsm.CurrentState == GameState.Day ? FindNearest() : null;

        if (target == null)
        {
            timer = 0f;
            return;
        }

        timer += Time.deltaTime;
        if (timer < attackInterval) return;

        timer -= attackInterval;
        target.TakeDamage(damage, transform.position);
    }

    Deer FindNearest()
    {
        Vector3 p = transform.position;
        Deer best = null;
        float bestSqr = attackRadius * attackRadius;

        foreach (Deer deer in Deer.All)
        {
            if (!deer.IsAlive) continue;

            Vector3 d = deer.transform.position - p;
            d.y = 0f;
            float sqr = d.sqrMagnitude;
            if (sqr <= bestSqr)
            {
                bestSqr = sqr;
                best = deer;
            }
        }
        return best;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, attackRadius);
    }
}
