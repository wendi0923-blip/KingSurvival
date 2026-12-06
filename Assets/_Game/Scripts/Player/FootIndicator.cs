using UnityEngine;

/// <summary>
/// 사장 발밑 인디케이터. 바닥 원판(ring)은 안쪽이 투명하고 바깥으로 갈수록 진하며 테두리 선이 있다.
/// 방향 부채꼴(front)이 이동 방향으로 돌아간다. 움직이면 진해지고, 멈추면 마지막 방향을 은은하게 남긴다.
/// 텍스처는 흰색이고 color로 칠한다.
/// 이 오브젝트는 사장 루트(Lord)의 자식으로 둔다. 모델(Visual) 밑에 두면 애니메이션에 흔들린다.
/// </summary>
public class FootIndicator : MonoBehaviour
{
    [Header("연결")]
    [SerializeField] private SpriteRenderer ring;
    [SerializeField] private SpriteRenderer front;
    [Tooltip("front가 들어 있는 회전 축. Y축으로만 돈다")]
    [SerializeField] private Transform frontPivot;
    [Tooltip("이동 방향을 읽을 대상. 비우면 부모(사장)")]
    [SerializeField] private Transform mover;

    [Header("색")]
    [SerializeField] private Color color = new Color(0.35f, 0.92f, 1f, 1f);

    [Header("크기 · 높이")]
    [Tooltip("링 지름 (월드 단위)")]
    [SerializeField] private float diameter = 2.4f;
    [Tooltip("바닥에서 띄우는 높이. 너무 낮으면 바닥과 겹쳐 깜빡인다")]
    [SerializeField] private float groundOffset = 0.04f;

    [Header("투명도")]
    [SerializeField, Range(0f, 1f)] private float ringAlpha = 1f;
    [SerializeField, Range(0f, 1f)] private float frontMovingAlpha = 0.9f;
    [SerializeField, Range(0f, 1f)] private float frontIdleAlpha = 0.25f;
    [Tooltip("부채꼴이 진해지고 옅어지는 속도")]
    [SerializeField] private float fadeSpeed = 6f;

    [Header("회전")]
    [Tooltip("부채꼴이 이동 방향을 따라가는 속도 (도/초)")]
    [SerializeField] private float turnSpeed = 720f;
    [Tooltip("이 속도(m/s)보다 빠르면 움직이는 중으로 본다")]
    [SerializeField] private float moveThreshold = 0.3f;

    private Vector3 lastPos;
    private float frontAlpha;
    private float yaw;

    void Awake()
    {
        if (mover == null) mover = transform.parent != null ? transform.parent : transform;
        ApplyLayout();
        lastPos = mover.position;
        yaw = mover.eulerAngles.y;
        frontAlpha = frontIdleAlpha;
        SetColor(ring, ringAlpha);
        SetColor(front, frontAlpha);
    }

    void OnValidate()
    {
        ApplyLayout();
        SetColor(ring, ringAlpha);
        SetColor(front, Application.isPlaying ? frontAlpha : frontIdleAlpha);
    }

    void LateUpdate()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f || mover == null) return;

        Vector3 delta = mover.position - lastPos;
        lastPos = mover.position;
        delta.y = 0f;
        bool moving = delta.magnitude / dt > moveThreshold;

        if (moving)
        {
            float target = Mathf.Atan2(delta.x, delta.z) * Mathf.Rad2Deg;
            yaw = Mathf.MoveTowardsAngle(yaw, target, turnSpeed * dt);
        }
        if (frontPivot != null) frontPivot.rotation = Quaternion.Euler(0f, yaw, 0f);

        frontAlpha = Mathf.MoveTowards(frontAlpha, moving ? frontMovingAlpha : frontIdleAlpha, fadeSpeed * dt);
        SetColor(front, frontAlpha);
    }

    /// <summary>지름과 높이를 링에 적용한다.</summary>
    void ApplyLayout()
    {
        Fit(ring, ring != null ? ring.transform : null);
        Fit(front, frontPivot);
    }

    void Fit(SpriteRenderer sr, Transform holder)
    {
        if (sr == null || sr.sprite == null) return;
        float size = sr.sprite.bounds.size.x;
        if (size > 0f) sr.transform.localScale = Vector3.one * (diameter / size);
        if (holder != null) holder.localPosition = new Vector3(0f, groundOffset, 0f);
    }

    void SetColor(SpriteRenderer sr, float alpha)
    {
        if (sr == null) return;
        Color c = color;
        c.a = color.a * alpha;
        sr.color = c;
    }
}
