using System;
using UnityEngine;

/// <summary>
/// 손님 NPC. 입구 → 판매점 앞까지 걷고, 멈춰서 치킨을 손에 받은 뒤 입구로 돌아가 사라진다. 연출 전용.
/// 떠나기 시작할 때 받은 돈(이미 판매 때 지갑에 들어간 금액)을 Paid로 알린다.
/// </summary>
public class Customer : MonoBehaviour
{
    enum Phase { ToShop, Waiting, Leaving }

    /// <summary>손님이 치킨을 받아 떠날 때. 이 손님 몫의 금액과 손님 위치.</summary>
    public static event Action<int, Vector3> Paid;

    private Vector3 home;
    private Vector3 stop;
    private float speed;
    private float waitTimer;
    private Phase phase;
    private int gold;
    private GameObject handItemPrefab;
    private Vector3 handItemOffset;
    private Vector3 facePoint;
    private Transform heldItem;
    private Transform heldHand;
    private bool hasFace;

    public void Init(Vector3 entrance, Vector3 stopPoint, float walkSpeed, float waitTime, int paidGold, GameObject handItem, Vector3 handOffset)
        => Init(entrance, stopPoint, walkSpeed, waitTime, paidGold, handItem, handOffset, null);

    /// <summary>face: 멈췄을 때 바라볼 곳 (판매점). null이면 걷던 방향 그대로.</summary>
    public void Init(Vector3 entrance, Vector3 stopPoint, float walkSpeed, float waitTime, int paidGold, GameObject handItem, Vector3 handOffset, Vector3? face)
    {
        hasFace = face.HasValue;
        if (hasFace) facePoint = face.Value;
        home = entrance;
        stop = stopPoint;
        speed = walkSpeed;
        waitTimer = waitTime;
        gold = paidGold;
        handItemPrefab = handItem;
        handItemOffset = handOffset;
        phase = Phase.ToShop;
    }

    void Update()
    {
        switch (phase)
        {
            case Phase.ToShop:
                if (MoveTo(stop))
                {
                    phase = Phase.Waiting;
                    if (hasFace)
                    {
                        Vector3 d = facePoint - transform.position;
                        d.y = 0f;
                        if (d.sqrMagnitude > 0.0001f) transform.rotation = Quaternion.LookRotation(d, Vector3.up);
                    }
                    GiveItem();
                }
                break;
            case Phase.Waiting:
                waitTimer -= Time.deltaTime;
                if (waitTimer > 0f) break;
                phase = Phase.Leaving;
                if (gold > 0) Paid?.Invoke(gold, transform.position);
                break;
            case Phase.Leaving:
                if (MoveTo(home)) Destroy(gameObject);
                break;
        }
    }

    /// <summary>왼손(들고 걷는 애니메이션이 왼손을 듦, 없으면 몸 앞)에 치킨을 쥐여 주고 들고 걷는 자세로 바꾼다.</summary>
    void GiveItem()
    {
        if (handItemPrefab == null) return;

        Animator animator = GetComponentInChildren<Animator>();
        Transform hand = animator != null && animator.isHuman ? animator.GetBoneTransform(HumanBodyBones.LeftHand) : null;
        GameObject item = Instantiate(handItemPrefab, hand != null ? hand : transform);
        heldItem = item.transform;
        heldHand = hand;
        if (hand != null)
        {
            // 손 뼈 스케일과 상관없이 프리팹 크기 그대로
            Vector3 s = hand.lossyScale;
            item.transform.localScale = new Vector3(item.transform.localScale.x / s.x, item.transform.localScale.y / s.y, item.transform.localScale.z / s.z);
            item.transform.position = hand.position + transform.TransformVector(handItemOffset);
            item.transform.rotation = transform.rotation;
        }
        else
        {
            item.transform.localPosition = new Vector3(0.3f, 1f, 0.3f);
        }
        foreach (Collider c in item.GetComponentsInChildren<Collider>()) Destroy(c);

        CharacterAnim anim = GetComponent<CharacterAnim>();
        if (anim != null) anim.SetCarry(true);
    }

    void LateUpdate()
    {
        // 손이 흔들려도 통은 반듯하게: 위치만 손을 따라가고 방향은 손님 몸 기준
        if (heldItem == null || heldHand == null) return;
        heldItem.position = heldHand.position + transform.TransformVector(handItemOffset);
        heldItem.rotation = transform.rotation;
    }

    /// <summary>XZ로 목표까지 이동. 도착하면 true.</summary>
    bool MoveTo(Vector3 target)
    {
        Vector3 to = target - transform.position;
        to.y = 0f;
        float step = speed * Time.deltaTime;
        if (to.magnitude <= step)
        {
            transform.position = new Vector3(target.x, transform.position.y, target.z);
            return true;
        }

        transform.position += to.normalized * step;
        transform.rotation = Quaternion.LookRotation(to, Vector3.up);
        return false;
    }
}
