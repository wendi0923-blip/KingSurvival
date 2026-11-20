
using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 닭 (구 사슴). 양계장 구역 안의 랜덤 지점을 천천히 배회한다(도망가지 않음).
/// 체력이 0이 되면 양계장에 알리고 사라진다. 수치는 HuntingGround가 Init으로 넣는다.
/// </summary>
public class Deer : MonoBehaviour
{
    static readonly List<Deer> all = new List<Deer>();
    public static IReadOnlyList<Deer> All => all;

    // 사슴 사망 이벤트
    public static event Action DeerDied;

    [SerializeField] private float healthBarHeight = 1.4f;
    [SerializeField] private Vector2 healthBarSize = new Vector2(50f, 7f);

    [Header("애니메이션 (없으면 무시)")]
    [Tooltip("비우면 자식에서 찾는다")]
    [SerializeField] private Animator animator;
    [Tooltip("이동 블렌드 파라미터 (ithappy 닭: Vert 0=대기, 1=이동)")]
    [SerializeField] private string moveParam = "Vert";
    [Tooltip("걷기/뛰기 파라미터 (ithappy 닭: State 0=걷기, 1=뛰기)")]
    [SerializeField] private string stateParam = "State";
    [SerializeField] private float animDamp = 0.1f;

    public bool IsAlive => health > 0;

    private HuntingGround ground;
    private int maxHealth;
    private int health;
    private float moveSpeed;
    private Vector2 idleTimeRange;

    private Vector3 destination;
    private bool moving;
    private float idleTimer;

    void OnEnable() => all.Add(this);
    void OnDisable() => all.Remove(this);

    public void Init(HuntingGround owner, int hp, float speed, Vector2 idleRange)
    {
        ground = owner;
        maxHealth = health = hp;
        moveSpeed = speed;
        idleTimeRange = idleRange;
        moving = false;
        idleTimer = UnityEngine.Random.Range(idleRange.x, idleRange.y);

        if (animator == null)
            animator = GetComponentInChildren<Animator>();

        hasMove = HasParam(moveParam);
        hasState = HasParam(stateParam);

        if (hasState)
            animator.SetFloat(stateParam, 0f);
    }

    private bool hasMove, hasState;

    bool HasParam(string name)
    {
        if (animator == null || string.IsNullOrEmpty(name))
            return false;

        foreach (AnimatorControllerParameter p in animator.parameters)
        {
            if (p.name == name && p.type == AnimatorControllerParameterType.Float)
                return true;
        }

        return false;
    }

    void LateUpdate()
    {
        if (hasMove)
            animator.SetFloat(moveParam, moving ? 1f : 0f, animDamp, Time.deltaTime);
    }

    void Update()
    {
        if (ground == null || !IsAlive)
            return;

        if (!moving)
        {
            idleTimer -= Time.deltaTime;
            if (idleTimer > 0f)
                return;

            destination = ground.RandomPoint();
            moving = true;
        }

        Vector3 to = destination - transform.position;
        to.y = 0f;

        float step = moveSpeed * Time.deltaTime;

        if (to.magnitude <= step)
        {
            transform.position = new Vector3(destination.x, transform.position.y, destination.z);
            moving = false;
            idleTimer = UnityEngine.Random.Range(idleTimeRange.x, idleTimeRange.y);
            return;
        }

        transform.position += to.normalized * step;
        transform.rotation = Quaternion.LookRotation(to, Vector3.up);
    }

    public void TakeDamage(int damage)
    {
        if (!IsAlive)
            return;

        health = Mathf.Max(0, health - damage);

        if (health > 0)
            return;

        if (ground != null)
            ground.OnDeerKilled(transform.position);

        // 사슴 사망 이벤트
        DeerDied?.Invoke();

        Destroy(gameObject);
    }

    void OnGUI()
    {
        if (!IsAlive || health >= maxHealth)
            return;

        if (!DebugWorldGui.WorldToGui(
            transform.position + Vector3.up * healthBarHeight,
            out Vector2 p))
            return;

        DebugWorldGui.Bar(
            p,
            healthBarSize,
            (float)health / maxHealth,
            new Color(0.9f, 0.25f, 0.2f)
        );
    }
}
