
using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 닭 (구 사슴). 양계장 구역 안의 랜덤 지점을 천천히 배회한다.
/// 체력이 0이 되면 양계장에 알리고 사라진다.
/// </summary>
public class Deer : MonoBehaviour
{
    static readonly List<Deer> all = new List<Deer>();
    public static IReadOnlyList<Deer> All => all;

    // 기존 사망 이벤트 호환성 유지
    public static event Action DeerDied;

    // 사망 사운드 허용 여부를 전달하는 이벤트
    public static event Action<bool> DeerDiedWithSfx;

    // 사망 이벤트 호출 순간의 사운드 허용 여부
    public static bool CurrentDeathSfxEnabled { get; private set; } = true;

    [SerializeField] private float healthBarHeight = 1.4f;
    [SerializeField] private Vector2 healthBarSize = new Vector2(50f, 7f);

    [Header("애니메이션")]
    [SerializeField] private Animator animator;
    [SerializeField] private string moveParam = "Vert";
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

    private bool hasMove;
    private bool hasState;

    void OnEnable()
    {
        if (!all.Contains(this))
            all.Add(this);
    }

    void OnDisable()
    {
        all.Remove(this);
    }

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

        if (animator != null && hasState)
            animator.SetFloat(stateParam, 0f);
    }

    bool HasParam(string paramName)
    {
        if (animator == null || string.IsNullOrEmpty(paramName))
            return false;

        foreach (AnimatorControllerParameter p in animator.parameters)
        {
            if (p.name == paramName &&
                p.type == AnimatorControllerParameterType.Float)
                return true;
        }

        return false;
    }

    void LateUpdate()
    {
        if (animator == null || !animator.isActiveAndEnabled)
            return;

        if (hasMove)
        {
            animator.SetFloat(
                moveParam,
                moving ? 1f : 0f,
                animDamp,
                Time.deltaTime
            );
        }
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
            transform.position = new Vector3(
                destination.x,
                transform.position.y,
                destination.z
            );

            moving = false;
            idleTimer = UnityEngine.Random.Range(
                idleTimeRange.x,
                idleTimeRange.y
            );

            return;
        }

        transform.position += to.normalized * step;
        transform.rotation = Quaternion.LookRotation(to, Vector3.up);
    }

    [Header("맞을 때 손맛")]
    [SerializeField] private Color hitColor = new Color(1f, 0.25f, 0.2f);
    [SerializeField] private float hitFlashTime = 0.15f;
    [SerializeField] private float knockbackDistance = 0.25f;
    [SerializeField] private float knockbackTime = 0.12f;
    [SerializeField] private float hitPunchScale = 0.15f;

    private Renderer[] hitRenderers;
    private MaterialPropertyBlock hitBlock;
    private Vector3 baseScale;
    private Coroutine hitRoutine;

    /// <summary>
    /// 기본 공격. 플레이어 등 기존 호출부의 사운드를 유지한다.
    /// </summary>
    public void TakeDamage(int damage, Vector3 attacker)
    {
        TakeDamage(damage, attacker, true);
    }

    /// <summary>
    /// 공격 주체가 사운드 재생 여부를 지정한다.
    /// 알바생은 false로 호출한다.
    /// </summary>
    public void TakeDamage(int damage, Vector3 attacker, bool playHitSfx)
    {
        if (!IsAlive)
            return;

        if (playHitSfx && SFXManager.Instance != null)
            SFXManager.Instance.PlayChickenHitSFX();

        if (health - damage > 0)
            PlayHit(attacker);

        TakeDamage(damage, playHitSfx);
    }

    void PlayHit(Vector3 attacker)
    {
        if (hitRenderers == null)
        {
            hitRenderers = GetComponentsInChildren<Renderer>();
            hitBlock = new MaterialPropertyBlock();
            baseScale = transform.localScale;
        }

        if (hitRoutine != null)
            StopCoroutine(hitRoutine);

        Vector3 dir = transform.position - attacker;
        dir.y = 0f;

        dir = dir.sqrMagnitude > 0.0001f
            ? dir.normalized
            : -transform.forward;

        hitRoutine = StartCoroutine(HitRoutine(dir));
    }

    System.Collections.IEnumerator HitRoutine(Vector3 dir)
    {
        float total = Mathf.Max(hitFlashTime, knockbackTime);
        float t = 0f;
        float pushed = 0f;

        while (t < total)
        {
            t += Time.deltaTime;

            float k = Mathf.Clamp01(
                t / Mathf.Max(0.01f, knockbackTime)
            );

            float target = knockbackDistance *
                (1f - (1f - k) * (1f - k));

            transform.position += dir * (target - pushed);
            pushed = target;

            float f = 1f - Mathf.Clamp01(
                t / Mathf.Max(0.01f, hitFlashTime)
            );

            SetTint(Color.Lerp(Color.white, hitColor, f));
            transform.localScale = baseScale * (1f + hitPunchScale * f);

            yield return null;
        }

        SetTint(Color.white, true);
        transform.localScale = baseScale;
        hitRoutine = null;
    }

    void SetTint(Color c, bool clear = false)
    {
        if (hitRenderers == null)
            return;

        foreach (Renderer r in hitRenderers)
        {
            if (r == null)
                continue;

            if (clear)
            {
                r.SetPropertyBlock(null);
                continue;
            }

            r.GetPropertyBlock(hitBlock);
            hitBlock.SetColor("_BaseColor", c);
            hitBlock.SetColor("_Color", c);
            r.SetPropertyBlock(hitBlock);
        }
    }

    /// <summary>
    /// 기존 호출부 호환용. 기본적으로 사운드를 허용한다.
    /// </summary>
    public void TakeDamage(int damage)
    {
        TakeDamage(damage, true);
    }

    private void TakeDamage(int damage, bool playDeathSfx)
    {
        if (!IsAlive)
            return;

        health = Mathf.Max(0, health - damage);

        if (health > 0)
            return;

        if (ground != null)
            ground.OnDeerKilled(transform.position, playDeathSfx);

        CurrentDeathSfxEnabled = playDeathSfx;

        DeerDiedWithSfx?.Invoke(playDeathSfx);
        DeerDied?.Invoke();

        CurrentDeathSfxEnabled = true;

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
