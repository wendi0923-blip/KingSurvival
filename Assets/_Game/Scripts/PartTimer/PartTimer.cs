
using UnityEngine;

/// <summary>
/// 알바생 자동 작업 시스템.
/// 담당 BoxCollider 안을 랜덤하게 돌아다니며 자원을 자동 수확한다.
/// 등짐이 가득 차면 지정된 경로를 따라 공용 창고로 이동한다.
/// 납품을 완료하면 경로를 역순으로 돌아와 다시 작업한다.
/// </summary>
public class PartTimer : MonoBehaviour
{
    private enum WorkState
    {
        Working,
        MovingToWarehouse,
        Depositing,
        ReturningToWorkArea
    }

    [Header("고용")]
    [SerializeField] private bool isHired;

    [Tooltip("고용 시 알바생이 처음 생성될 위치와 방향")]
    [SerializeField] private Transform spawnPoint;

    [Header("담당 작업 경로")]
    [SerializeField] private PartTimerPath path;

    [Header("이동")]
    [SerializeField] private float moveSpeed = 3f;
    [SerializeField] private float arriveDistance = 0.2f;
    [SerializeField] private float turnSpeed = 720f;

    [Header("자동 수확")]
    [SerializeField] private float gatherRadius = 1.5f;
    [SerializeField] private float gatherInterval = 0.5f;

    [Header("창고 납품")]
    [SerializeField] private float depositInterval = 0.1f;

    [Header("애니메이션")]
    [SerializeField] private Animator animator;
    [SerializeField] private string speedParameter = "Speed";
    [SerializeField] private string animSpeedParameter = "AnimSpeed";

    [Tooltip("Carry 애니메이션을 사용할지 여부. 기본은 끔")]
    [SerializeField] private bool useCarryAnimation = false;

    [SerializeField] private string carryParameter = "Carry";
    [SerializeField] private float animDamp = 0.1f;

    private PartTimerBackpack backpack;
    private WorkState state = WorkState.Working;

    private Vector3 destination;
    private bool hasDestination;

    private float gatherTimer;
    private float depositTimer;

    // 창고 경로 인덱스
    private int warehouseRouteIndex;

    private int speedHash;
    private int animSpeedHash;
    private int carryHash;

    public bool IsHired => isHired;
    public PartTimerPath Path => path;

    void Awake()
    {
        backpack = GetComponent<PartTimerBackpack>();

        if (path == null)
            path = GetComponent<PartTimerPath>();

        if (animator == null)
            animator = GetComponentInChildren<Animator>();

        speedHash = Animator.StringToHash(speedParameter);
        animSpeedHash = Animator.StringToHash(animSpeedParameter);
        carryHash = Animator.StringToHash(carryParameter);
    }

    void Start()
    {
        if (!isHired)
            return;

        MoveToSpawnPoint();
        BeginWorking();
    }

    void Update()
    {
        if (!isHired)
            return;

        if (backpack == null || path == null)
            return;

        GameStateManager gsm = GameStateManager.Instance;

        // 영업 시간에만 작업한다.
        if (gsm != null && gsm.CurrentState != GameState.Day)
        {
            UpdateAnimation(0f);
            return;
        }

        switch (state)
        {
            case WorkState.Working:
                UpdateWorking();
                break;

            case WorkState.MovingToWarehouse:
                UpdateMovingToWarehouse();
                break;

            case WorkState.Depositing:
                UpdateDepositing();
                break;

            case WorkState.ReturningToWorkArea:
                UpdateReturningToWorkArea();
                break;
        }

        UpdateCarryAnimation();
    }

    /// <summary>
    /// 고용 발판에서 호출한다.
    /// </summary>
    public void Hire()
    {
        if (isHired)
            return;

        if (path == null || !path.IsValid())
        {
            Debug.LogError(
                $"{name}: PartTimerPath의 Work Area와 Warehouse Point를 확인해주세요.",
                this
            );
            return;
        }

        if (backpack == null)
            backpack = GetComponent<PartTimerBackpack>();

        if (backpack == null)
        {
            Debug.LogError($"{name}: PartTimerBackpack이 없습니다.", this);
            return;
        }

        // 지정된 스폰 위치로 이동
        MoveToSpawnPoint();

        isHired = true;
        BeginWorking();

        Debug.Log($"{name} 작업 시작!", this);
    }

    /// <summary>
    /// 지정한 스폰 위치와 방향으로 알바생을 이동시킨다.
    /// </summary>
    void MoveToSpawnPoint()
    {
        if (spawnPoint == null)
            return;

        transform.SetPositionAndRotation(
            spawnPoint.position,
            spawnPoint.rotation
        );
    }

    /// <summary>
    /// 작업 구역으로 돌아가 랜덤 목적지를 정한다.
    /// </summary>
    void BeginWorking()
    {
        state = WorkState.Working;
        hasDestination = false;
        gatherTimer = 0f;
        depositTimer = 0f;

        SelectRandomDestination();
    }

    void UpdateWorking()
    {
        if (backpack.IsFull)
        {
            StartMovingToWarehouse();
            return;
        }

        if (!hasDestination)
            SelectRandomDestination();

        MoveTo(destination);

        // 목적지에 도착하면 다음 랜덤 위치를 정한다.
        if (IsArrived(destination))
        {
            SelectRandomDestination();
        }

        // 이동 중에도 주변 수확물을 자동으로 수집한다.
        gatherTimer += Time.deltaTime;

        if (gatherTimer >= gatherInterval)
        {
            gatherTimer = 0f;
            TryGatherNearby();
        }
    }

    /// <summary>
    /// 작업 구역 안에서 새로운 랜덤 목적지를 선택한다.
    /// </summary>
    void SelectRandomDestination()
    {
        if (path == null || !path.IsValid())
            return;

        destination = path.GetRandomPoint(transform.position.y);
        hasDestination = true;
    }

    /// <summary>
    /// 주변의 담당 자원을 찾아 하나 수확한다.
    /// 수확 중에도 별도의 수확 애니메이션은 재생하지 않는다.
    /// </summary>
    void TryGatherNearby()
    {
        if (backpack == null || backpack.IsFull)
            return;

        HarvestNode[] nodes =
            FindObjectsByType<HarvestNode>(FindObjectsSortMode.None);

        HarvestNode nearest = null;
        float nearestDistance = gatherRadius;

        foreach (HarvestNode node in nodes)
        {
            if (node == null || !node.IsAvailable)
                continue;

            if (node.Resource != backpack.Resource)
                continue;

            // 담당 작업 구역 밖의 자원은 수확하지 않는다.
            if (!path.Contains(node.transform.position))
                continue;

            float distance = Vector3.Distance(
                transform.position,
                node.transform.position
            );

            if (distance < nearestDistance)
            {
                nearestDistance = distance;
                nearest = node;
            }
        }

        if (nearest == null)
            return;

        if (nearest.TryHarvest())
        {
            backpack.TryAdd(nearest.Resource);

            if (backpack.IsFull)
                StartMovingToWarehouse();
        }
    }

    /// <summary>
    /// 창고 이동을 시작한다.
    /// </summary>
    void StartMovingToWarehouse()
    {
        state = WorkState.MovingToWarehouse;
        hasDestination = false;

        warehouseRouteIndex = 0;
        MoveToNextWarehousePoint();
    }

    /// <summary>
    /// 다음 창고 경유 지점을 설정한다.
    /// 경유 지점이 없으면 창고로 바로 이동한다.
    /// </summary>
    void MoveToNextWarehousePoint()
    {
        Transform point = path.GetWarehouseRoutePoint(warehouseRouteIndex);

        if (point != null)
        {
            destination = point.position;
        }
        else
        {
            destination = path.WarehousePoint.position;
        }

        hasDestination = true;
    }

    /// <summary>
    /// 지정된 경유 지점을 순서대로 통과해 창고로 이동한다.
    /// </summary>
    void UpdateMovingToWarehouse()
    {
        if (path.WarehousePoint == null)
            return;

        if (!hasDestination)
            MoveToNextWarehousePoint();

        MoveTo(destination);

        if (!IsArrived(destination))
            return;

        // 아직 남은 경유 지점이 있다면 다음 지점으로 이동
        if (warehouseRouteIndex < path.WarehouseRouteCount)
        {
            warehouseRouteIndex++;

            // 마지막 경유 지점을 지나면 최종 창고 위치로 이동
            if (warehouseRouteIndex < path.WarehouseRouteCount)
            {
                MoveToNextWarehousePoint();
                return;
            }

            destination = path.WarehousePoint.position;
            hasDestination = true;
            return;
        }

        // 창고 도착
        state = WorkState.Depositing;
        depositTimer = 0f;
        UpdateAnimation(0f);
    }

    /// <summary>
    /// 등짐에 든 자원을 전부 창고에 넣는다.
    /// 창고가 가득 차면 들어갈 수 있을 때까지 기다린다.
    /// </summary>
    void UpdateDepositing()
    {
        UpdateAnimation(0f);

        if (backpack.IsEmpty)
        {
            StartReturningToWorkArea();
            return;
        }

        depositTimer += Time.deltaTime;

        if (depositTimer < depositInterval)
            return;

        depositTimer = 0f;

        Storehouse storehouse = Storehouse.Instance;

        if (storehouse == null)
            return;

        ResourceType resource = backpack.Resource;

        // 창고에 넣을 수 있을 때만 등짐에서 제거한다.
        if (storehouse.TryAdd(resource))
        {
            backpack.TryTake(resource);
        }

        // 전부 납품했다면 작업 구역으로 복귀한다.
        if (backpack.IsEmpty)
            StartReturningToWorkArea();
    }

    /// <summary>
    /// 창고에서 작업 구역으로 돌아가는 경로를 시작한다.
    /// </summary>
    void StartReturningToWorkArea()
    {
        state = WorkState.ReturningToWorkArea;
        hasDestination = false;

        warehouseRouteIndex = path.WarehouseRouteCount - 1;

        // 경유 지점이 없다면 바로 작업 구역으로 복귀
        if (warehouseRouteIndex < 0)
        {
            BeginWorking();
            return;
        }

        MoveToReturnPoint();
    }

    /// <summary>
    /// 창고 경유 지점을 역순으로 설정한다.
    /// </summary>
    void MoveToReturnPoint()
    {
        Transform point = path.GetWarehouseRoutePoint(warehouseRouteIndex);

        if (point != null)
        {
            destination = point.position;
            hasDestination = true;
        }
        else
        {
            warehouseRouteIndex--;
            MoveToReturnPoint();
        }
    }

    /// <summary>
    /// 경유 지점을 역순으로 지나 작업 구역으로 복귀한다.
    /// </summary>
    void UpdateReturningToWorkArea()
    {
        if (!hasDestination)
        {
            BeginWorking();
            return;
        }

        MoveTo(destination);

        if (!IsArrived(destination))
            return;

        warehouseRouteIndex--;

        if (warehouseRouteIndex >= 0)
        {
            MoveToReturnPoint();
        }
        else
        {
            BeginWorking();
        }
    }

    /// <summary>
    /// 목적지 방향으로 회전하며 이동한다.
    /// </summary>
    void MoveTo(Vector3 target)
    {
        Vector3 flatTarget = target;
        flatTarget.y = transform.position.y;

        Vector3 direction = flatTarget - transform.position;
        direction.y = 0f;

        if (direction.sqrMagnitude <= 0.001f)
        {
            UpdateAnimation(0f);
            return;
        }

        Quaternion targetRotation =
            Quaternion.LookRotation(direction.normalized, Vector3.up);

        transform.rotation = Quaternion.RotateTowards(
            transform.rotation,
            targetRotation,
            turnSpeed * Time.deltaTime
        );

        transform.position = Vector3.MoveTowards(
            transform.position,
            flatTarget,
            moveSpeed * Time.deltaTime
        );

        UpdateAnimation(moveSpeed);
    }

    bool IsArrived(Vector3 target)
    {
        Vector3 a = transform.position;
        Vector3 b = target;

        a.y = 0f;
        b.y = 0f;

        return Vector3.Distance(a, b) <= arriveDistance;
    }

    void UpdateCarryAnimation()
    {
        if (!useCarryAnimation || backpack == null)
            return;

        if (animator != null &&
            animator.isActiveAndEnabled &&
            animator.runtimeAnimatorController != null &&
            HasParameter(carryHash, AnimatorControllerParameterType.Bool))
        {
            animator.SetBool(carryHash, !backpack.IsEmpty);
        }
    }

    void UpdateAnimation(float speed)
    {
        if (animator == null ||
            !animator.isActiveAndEnabled ||
            animator.runtimeAnimatorController == null)
            return;

        if (HasParameter(speedHash, AnimatorControllerParameterType.Float))
        {
            animator.SetFloat(
                speedHash,
                speed,
                animDamp,
                Time.deltaTime
            );
        }

        if (HasParameter(animSpeedHash, AnimatorControllerParameterType.Float))
        {
            animator.SetFloat(animSpeedHash, speed > 0f ? 1f : 0f);
        }
    }

    bool HasParameter(
        int hash,
        AnimatorControllerParameterType parameterType)
    {
        foreach (AnimatorControllerParameter parameter in animator.parameters)
        {
            if (parameter.nameHash == hash &&
                parameter.type == parameterType)
                return true;
        }

        return false;
    }

    void OnValidate()
    {
        moveSpeed = Mathf.Max(0f, moveSpeed);
        arriveDistance = Mathf.Max(0.01f, arriveDistance);
        turnSpeed = Mathf.Max(0f, turnSpeed);
        gatherRadius = Mathf.Max(0.1f, gatherRadius);
        gatherInterval = Mathf.Max(0.05f, gatherInterval);
        depositInterval = Mathf.Max(0.01f, depositInterval);
        animDamp = Mathf.Max(0f, animDamp);
    }
}
