
using UnityEngine;

/// <summary>
/// 알바생의 담당 작업 구역과 공용 창고 납품 경로.
/// 작업 구역 안에서는 랜덤 이동하고,
/// 창고로 이동할 때는 지정된 경유 지점을 순서대로 지나간다.
/// </summary>
public class PartTimerPath : MonoBehaviour
{
    [Header("담당 작업 구역")]
    [Tooltip("식물 또는 양계장 작업 구역의 BoxCollider")]
    [SerializeField] private BoxCollider workArea;

    [Header("창고 납품 위치")]
    [Tooltip("알바생이 자원을 전달할 창고 앞 최종 위치")]
    [SerializeField] private Transform warehousePoint;

    [Header("창고 이동 경로")]
    [Tooltip("창고로 이동할 때 순서대로 지나갈 포인트")]
    [SerializeField] private Transform[] warehouseRoutePoints;

    [Header("이동 높이")]
    [Tooltip("0이면 알바생의 현재 높이를 사용")]
    [SerializeField] private float movementY;

    [Header("구역 표시")]
    [SerializeField] private bool showGizmos = true;
    [SerializeField]
    private Color areaColor =
        new Color(0.2f, 1f, 0.3f, 0.2f);

    public Transform WarehousePoint => warehousePoint;

    public int WarehouseRouteCount =>
        warehouseRoutePoints != null ? warehouseRoutePoints.Length : 0;

    public bool IsValid()
    {
        return workArea != null && warehousePoint != null;
    }

    /// <summary>
    /// 창고 이동 경유 지점 반환.
    /// </summary>
    public Transform GetWarehouseRoutePoint(int index)
    {
        if (warehouseRoutePoints == null ||
            index < 0 ||
            index >= warehouseRoutePoints.Length)
            return null;

        return warehouseRoutePoints[index];
    }

    /// <summary>
    /// 작업 구역 내부의 랜덤 위치 반환.
    /// BoxCollider의 회전과 크기를 반영한다.
    /// </summary>
    public Vector3 GetRandomPoint(float currentY)
    {
        if (workArea == null)
            return transform.position;

        Vector3 half = workArea.size * 0.5f;

        Vector3 localPoint = workArea.center + new Vector3(
            Random.Range(-half.x, half.x),
            0f,
            Random.Range(-half.z, half.z)
        );

        Vector3 worldPoint =
            workArea.transform.TransformPoint(localPoint);

        worldPoint.y = movementY != 0f
            ? movementY
            : currentY;

        return worldPoint;
    }

    /// <summary>
    /// 특정 위치가 담당 작업 구역 안에 있는지 확인한다.
    /// </summary>
    public bool Contains(Vector3 worldPosition)
    {
        if (workArea == null)
            return false;

        Vector3 local =
            workArea.transform.InverseTransformPoint(worldPosition)
            - workArea.center;

        Vector3 half = workArea.size * 0.5f;

        return Mathf.Abs(local.x) <= half.x &&
               Mathf.Abs(local.z) <= half.z;
    }

    void OnDrawGizmos()
    {
        if (!showGizmos)
            return;

        if (workArea != null)
        {
            Gizmos.matrix = workArea.transform.localToWorldMatrix;

            Gizmos.color = areaColor;
            Gizmos.DrawCube(workArea.center, workArea.size);

            Gizmos.color = Color.green;
            Gizmos.DrawWireCube(workArea.center, workArea.size);
        }

        Gizmos.matrix = Matrix4x4.identity;

        // 창고 경로 표시
        if (warehouseRoutePoints != null &&
            warehouseRoutePoints.Length > 0)
        {
            Gizmos.color = Color.yellow;

            Vector3 previous = transform.position;

            foreach (Transform point in warehouseRoutePoints)
            {
                if (point == null)
                    continue;

                Gizmos.DrawLine(previous, point.position);
                Gizmos.DrawWireSphere(point.position, 0.2f);

                previous = point.position;
            }

            if (warehousePoint != null)
            {
                Gizmos.DrawLine(previous, warehousePoint.position);
            }
        }

        if (warehousePoint != null)
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(warehousePoint.position, 0.3f);
        }
    }

    void OnValidate()
    {
        if (warehouseRoutePoints == null)
            return;

        for (int i = 0; i < warehouseRoutePoints.Length; i++)
        {
            if (warehouseRoutePoints[i] == null)
                continue;
        }
    }
}
