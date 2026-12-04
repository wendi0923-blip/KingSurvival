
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

    [Header("맞을 때 손맛")]
    [SerializeField] private Color hitColor = new Color(1f, 0.25f, 0.2f);
    [SerializeField] private float hitFlashTime = 0.15f;
    [Tooltip("맞으면 뒤로 밀리는 거리 (m)")]
    [SerializeField] private float knockbackDistance = 0.25f;
    [SerializeField] private float knockbackTime = 0.12f;
    [Tooltip("맞는 순간 몸이 커졌다 돌아오는 정도")]
    [SerializeField] private float hitPunchScale = 0.15f;

    private Renderer[] hitRenderers;
    private MaterialPropertyBlock hitBlock;
    private Vector3 baseScale;
    private Coroutine hitRoutine;

    /// <summary>attacker 위치에서 맞음: 빨갛게 번쩍 + 살짝 넉백 + 몸 튕김 후 피해.</summary>
    public void TakeDamage(int damage, Vector3 attacker)
    {
        if (!IsAlive) return;
        if (SFXManager.Instance != null) SFXManager.Instance.PlayChickenHitSFX();
        if (health - damage > 0) PlayHit(attacker);
        TakeDamage(damage);
    }

    void PlayHit(Vector3 attacker)
    {
        if (hitRenderers == null)
        {
            hitRenderers = GetComponentsInChildren<Renderer>();
            hitBlock = new MaterialPropertyBlock();
            baseScale = transform.localScale;
        }
        if (hitRoutine != null) StopCoroutine(hitRoutine);
        Vector3 dir = transform.position - attacker;
        dir.y = 0f;
        dir = dir.sqrMagnitude > 0.0001f ? dir.normalized : -transform.forward;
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
            // 넉백: 처음에 빠르게, 끝에 느리게
            float k = Mathf.Clamp01(t / Mathf.Max(0.01f, knockbackTime));
            float target = knockbackDistance * (1f - (1f - k) * (1f - k));
            transform.position += dir * (target - pushed);
            pushed = target;
            // 빨갛게 번쩍
            float f = 1f - Mathf.Clamp01(t / Mathf.Max(0.01f, hitFlashTime));
            SetTint(Color.Lerp(Color.white, hitColor, f));
            // 몸 튕김
            transform.localScale = baseScale * (1f + hitPunchScale * f);
            yield return null;
        }
        SetTint(Color.white, true);
        transform.localScale = baseScale;
        hitRoutine = null;
    }

    void SetTint(Color c, bool clear = false)
    {
        foreach (Renderer r in hitRenderers)
        {
            if (r == null) continue;
            if (clear) { r.SetPropertyBlock(null); continue; }
            r.GetPropertyBlock(hitBlock);
            hitBlock.SetColor("_BaseColor", c);
            hitBlock.SetColor("_Color", c);
            r.SetPropertyBlock(hitBlock);
        }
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
