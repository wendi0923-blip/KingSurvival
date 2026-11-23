using UnityEngine;

/// <summary>
/// 사람 캐릭터(사장·경찰) 애니메이션 연결. 이동 속도는 이 오브젝트의 위치 변화로 계산해 Speed에 넣고,
/// 다른 스크립트가 사격·피격·수집·공격·쓰러짐을 알려 준다. Animator가 없으면 아무것도 하지 않는다.
/// 파라미터: Speed(float), AnimSpeed(float), Armed(bool), Dead(bool), Fire·Hit·Gather·Attack(trigger)
/// </summary>
public class CharacterAnim : MonoBehaviour
{
    [Tooltip("비우면 자식에서 찾는다")]
    [SerializeField] private Animator animator;
    [Tooltip("걷기 애니메이션이 원래 속도로 재생되는 이동 속도 (이보다 빠르면 빨리 재생)")]
    [SerializeField] private float walkAnimRefSpeed = 1.5f;
    [Tooltip("이 속도 이하면 멈춘 것으로 본다")]
    [SerializeField] private float stopSpeed = 0.1f;
    [SerializeField] private float speedSmoothing = 10f;

    [Header("동작 최소 간격 (초) - 계속 끊기지 않게")]
    [SerializeField] private float hitMinInterval = 3f;
    [SerializeField] private float attackMinInterval = 1.2f;
    [SerializeField] private float gatherMinInterval = 1.5f;

    public bool IsMoving => speed > stopSpeed;

    private Vector3 lastPos;
    private float speed;
    private float nextHit, nextAttack, nextGather;

    void Awake()
    {
        if (animator == null) animator = GetComponentInChildren<Animator>();
        if (animator != null) animator.applyRootMotion = false;
        lastPos = transform.position;
    }

    void Update()
    {
        if (animator == null || Time.deltaTime <= 0f) return;

        Vector3 d = transform.position - lastPos;
        d.y = 0f;
        lastPos = transform.position;
        speed = Mathf.Lerp(speed, d.magnitude / Time.deltaTime, 1f - Mathf.Exp(-speedSmoothing * Time.deltaTime));

        animator.SetFloat("Speed", speed);
        animator.SetFloat("AnimSpeed", Mathf.Max(1f, speed / Mathf.Max(0.01f, walkAnimRefSpeed)));
    }

    public void Trigger(string name)
    {
        if (animator == null) return;

        float now = Time.time;
        switch (name)
        {
            case "Hit":
                if (now < nextHit) return;
                nextHit = now + hitMinInterval;
                break;
            case "Attack":
                if (now < nextAttack) return;
                nextAttack = now + attackMinInterval;
                break;
            case "Gather":
                if (now < nextGather) return;
                nextGather = now + gatherMinInterval;
                break;
        }
        animator.SetTrigger(name);
    }

    public void SetArmed(bool armed)
    {
        if (animator != null) animator.SetBool("Armed", armed);
    }

    /// <summary>물건을 들고 걷는 자세 (손님).</summary>
    public void SetCarry(bool carry)
    {
        if (animator != null) animator.SetBool("Carry", carry);
    }

    public void SetDead(bool dead)
    {
        if (animator != null) animator.SetBool("Dead", dead);
    }
}
