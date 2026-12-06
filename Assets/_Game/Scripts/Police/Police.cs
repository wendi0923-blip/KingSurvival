
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// 경찰. NavMeshAgent로 판매점을 향해 이동한다 (시설은 NavMesh 구멍/장애물이라 돌아간다).
/// 사장이 인식 범위 안이면 사장을 우선 노리고, 벗어나거나 체포되면 판매점으로 돌아간다.
/// 공격 범위에 들어오면 멈추고 공격 간격마다 피해를 준다. 체력이 0이면 바로 사라진다.
/// 수치는 PoliceSpawner가 Init으로 넣는다. 급습(밤) 중에만 움직인다.
/// </summary>
public class Police : MonoBehaviour
{
    static readonly List<Police> all = new List<Police>();
    public static IReadOnlyList<Police> All => all;

    [SerializeField] private float healthBarHeight = 3.3f;
    [SerializeField] private Vector2 healthBarSize = new Vector2(50f, 7f);
    [Tooltip("목적지 다시 계산 간격 (초)")]
    [SerializeField] private float repathInterval = 0.25f;
    [Tooltip("투사체가 노리는 높이")]
    [SerializeField] private float aimHeight = 1.4f;
    [Tooltip("쓰러지는 애니메이션을 보여 준 뒤 사라지는 시간 (애니메이션 없으면 바로 사라짐)")]
    [SerializeField] private float deathRemoveDelay = 1.5f;

    public bool IsAlive => health > 0;
    public PoliceData Data => data;
    public Vector3 AimPoint => transform.position + Vector3.up * aimHeight;

    private PoliceData data;
    private int health;
    private SalesShop shop;
    private LordHealth lord;
    private NavMeshAgent agent;
    private bool useFallback;
    private float attackCooldown;
    private float repathTimer;
    private CharacterAnim anim;

    void OnEnable() => all.Add(this);
    void OnDisable() => all.Remove(this);

    public void Init(PoliceData policeData, SalesShop targetShop, LordHealth targetLord)
    {
        data = policeData;
        health = data.maxHealth;
        shop = targetShop;
        lord = targetLord;
        anim = GetComponentInChildren<CharacterAnim>();
        if (anim != null) anim.SetArmed(true);

        agent = GetComponent<NavMeshAgent>();
        if (agent == null) agent = gameObject.AddComponent<NavMeshAgent>();
        agent.speed = data.moveSpeed;
        agent.angularSpeed = 720f;
        agent.acceleration = 20f;
        agent.stoppingDistance = 0f;
        agent.autoBraking = true;

        if (NavMesh.SamplePosition(transform.position, out NavMeshHit hit, 3f, NavMesh.AllAreas))
        {
            agent.Warp(hit.position);
        }
        else
        {
            // NavMesh가 없으면 직선 이동으로 대신한다
            Debug.LogWarning($"{name}: 근처에 NavMesh가 없어 직선 이동합니다. RaidManager의 NavMesh 굽기를 확인하세요.", this);
            agent.enabled = false;
            useFallback = true;
        }
    }

    void Update()
    {
        if (data == null || !IsAlive) return;

        GameStateManager gsm = GameStateManager.Instance;
        if (gsm != null && gsm.CurrentState != GameState.Night)
        {
            Stop();
            return;
        }

        attackCooldown -= Time.deltaTime;

        bool targetLord = lord != null && !lord.IsArrested && FlatDistance(lord.transform.position) <= data.detectRange;
        Vector3 targetPoint;
        if (targetLord) targetPoint = lord.transform.position;
        else if (shop != null) targetPoint = shop.ClosestPoint(transform.position);
        else return;

        if (FlatDistance(targetPoint) <= data.attackRange)
        {
            Stop();
            Face(targetPoint);
            if (attackCooldown > 0f) return;

            attackCooldown = data.attackInterval;
            if (anim != null) anim.Trigger("Fire");
            if (data.ranged)
                PoliceBullet.Fire(transform.position + Vector3.up * data.muzzleHeight, targetLord ? lord : null, targetLord ? null : shop, targetPoint, data);
            else if (targetLord) lord.TakeDamage(data.attackDamage);
            else shop.TakeDamage(data.attackDamage);
            return;
        }

        MoveTo(targetPoint);
    }

    void MoveTo(Vector3 point)
    {
        if (useFallback)
        {
            Vector3 to = point - transform.position;
            to.y = 0f;
            transform.position += to.normalized * (data.moveSpeed * Time.deltaTime);
            Face(point);
            return;
        }

        agent.isStopped = false;
        repathTimer -= Time.deltaTime;
        if (repathTimer > 0f && agent.hasPath) return;

        repathTimer = repathInterval;
        if (NavMesh.SamplePosition(point, out NavMeshHit hit, 3f, NavMesh.AllAreas)) agent.SetDestination(hit.position);
    }

    void Stop()
    {
        if (!useFallback && agent != null && agent.isOnNavMesh) agent.isStopped = true;
    }

    void Face(Vector3 point)
    {
        Vector3 to = point - transform.position;
        to.y = 0f;
        if (to.sqrMagnitude > 0.0001f) transform.rotation = Quaternion.LookRotation(to, Vector3.up);
    }

    float FlatDistance(Vector3 point)
    {
        Vector3 d = point - transform.position;
        d.y = 0f;
        return d.magnitude;
    }

    public void TakeDamage(int damage)
    {
        if (!IsAlive) return;

        health = Mathf.Max(0, health - damage);
        if (health > 0)
        {
            if (anim != null) anim.Trigger("Hit");
            return;
        }

        // 죽으면 바로 목록에서 빠지고, 사망 효과음을 재생한다
        all.Remove(this);
        SFXManager.Instance?.PlayPoliceDeathSFX();

        if (anim == null)
        {
            Destroy(gameObject);
            return;
        }

        anim.SetDead(true);
        Stop();
        if (agent != null) agent.enabled = false;
        Destroy(gameObject, deathRemoveDelay);
    }

    /// <summary>range 안에서 가장 가까운 살아 있는 경찰. 없으면 null (사장 샷건 · 2-3 포탑 공용).</summary>
    public static Police FindNearest(Vector3 from, float range)
    {
        Police best = null;
        float bestSqr = range * range;
        foreach (Police p in all)
        {
            if (!p.IsAlive) continue;
            Vector3 d = p.transform.position - from;
            d.y = 0f;
            float sqr = d.sqrMagnitude;
            if (sqr > bestSqr) continue;
            bestSqr = sqr;
            best = p;
        }
        return best;
    }

    void OnGUI()
    {
        if (data == null || !IsAlive) return;
        if (!DebugWorldGui.WorldToGui(transform.position + Vector3.up * healthBarHeight, out Vector2 p)) return;

        DebugWorldGui.Bar(p, healthBarSize, (float)health / data.maxHealth, new Color(0.3f, 0.55f, 1f));
    }
}
