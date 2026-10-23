using UnityEngine;

/// <summary>
/// 고정 각도 쿼터뷰 카메라. 정면(남쪽)에서 비스듬히 내려다보며 대상을 부드럽게 따라간다. 회전·줌 조작은 없다.
/// </summary>
public class QuarterViewCamera : MonoBehaviour
{
    [SerializeField] private Transform target;
    [Tooltip("내려다보는 기울기")]
    [SerializeField] private float pitch = 50f;
    [SerializeField] private float distance = 18f;
    [Tooltip("클수록 빨리 따라붙음")]
    [SerializeField] private float followSpeed = 6f;
    [Tooltip("대상 피벗(발밑)에서 바라볼 지점까지의 오프셋")]
    [SerializeField] private Vector3 targetOffset = new Vector3(0f, 1f, 0f);

    void Start()
    {
        SnapToTarget();
    }

    void LateUpdate()
    {
        if (target == null) return;

        float t = 1f - Mathf.Exp(-followSpeed * Time.deltaTime);
        transform.position = Vector3.Lerp(transform.position, DesiredPosition(), t);
        transform.rotation = ViewRotation;
    }

    /// <summary>보간 없이 바로 목표 위치로 옮긴다.</summary>
    public void SnapToTarget()
    {
        if (target == null) return;
        transform.SetPositionAndRotation(DesiredPosition(), ViewRotation);
    }

    Quaternion ViewRotation => Quaternion.Euler(pitch, 0f, 0f);

    Vector3 DesiredPosition() => target.position + targetOffset + ViewRotation * new Vector3(0f, 0f, -distance);
}
