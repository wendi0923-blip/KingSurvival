
using UnityEngine;

[RequireComponent(typeof(PartTimerBackpack))]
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

    [Header("닭 사냥")]
    [SerializeField] private float huntRange = 1.2f;
    [SerializeField] private float attackInterval = 1f;
    [SerializeField] private int attackDamage = 1;

    [Header("창고 납품")]
    [SerializeField] private float depositInterval = 0.1f;

    [Header("애니메이션")]
    [SerializeField] private Animator animator;
    [SerializeField] private string moveParameter = "Speed";
    [SerializeField] private string stateParameter = "State";
    [SerializeField] private float animDamp = 0.1f;

    private PartTimerBackpack backpack;
    private WorkState state = WorkState.Working;

    private Vector3 destination;
    private bool hasDestination;

    private float gatherTimer;
    private float depositTimer;
    private float attackTimer;

    private int warehouseRouteIndex;

    private Deer currentHen;

    private int moveHash;
    private int stateHash;
    private bool hasMoveParameter;
    private bool hasStateParameter;

    public bool IsHired => isHired;
    public PartTimerPath Path => path;

    void Awake()
    {
        backpack = GetComponent<PartTimerBackpack>();

        if (path == null)
            path = GetComponent<PartTimerPath>();

        if (animator == null)
            animator = GetComponentInChildren<Animator>();

        moveHash = Animator.StringToHash(moveParameter);
        stateHash = Animator.StringToHash(stateParameter);

        FindAnimatorParameters();
    }

    void Start()
    {
        if (isHired)
        {
            MoveToSpawnPoint();
            BeginWorking();
        }
    }

    void Update()
    {
        if (!isHired || backpack == null || path == null)
            return;

        GameStateManager gsm = GameStateManager.Instance;

        if (gsm != null && gsm.CurrentState != GameState.Day)
        {
            UpdateAnimation(false);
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
    }

    // =========================================
    // 고용
    // =========================================

    public void Hire()
    {
        if (isHired)
            return;

        if (path == null || !path.IsValid())
        {
            Debug.LogError($"{name}: PartTimerPath 설정을 확인해주세요.", this);
            return;
        }

        if (backpack == null)
            backpack = GetComponent<PartTimerBackpack>();

        if (backpack == null)
        {
            Debug.LogError($"{name}: PartTimerBackpack이 없습니다.", this);
            return;
        }

        MoveToSpawnPoint();

        isHired = true;
        BeginWorking();

        Debug.Log($"{name}: 알바생 고용 완료!", this);
    }

    void MoveToSpawnPoint()
    {
        if (spawnPoint == null)
            return;

        transform.SetPositionAndRotation(
            spawnPoint.position,
            spawnPoint.rotation
        );
    }

    void BeginWorking()
    {
        state = WorkState.Working;
        hasDestination = false;

        gatherTimer = 0f;
        attackTimer = 0f;
        currentHen = null;

        SelectRandomDestination();
    }

    // =========================================
    // 작업
    // =========================================

    void UpdateWorking()
    {
        if (backpack.IsFull)
        {
            StartMovingToWarehouse();
            return;
        }

        if (backpack.Resource == ResourceType.ChickenMeat)
        {
            UpdateChickenHunting();
        }
        else
        {
            UpdatePlantGathering();
        }
    }

    // =========================================
    // 식물 수확
    // =========================================

    void UpdatePlantGathering()
    {
        if (!hasDestination)
            SelectRandomDestination();

        if (hasDestination)
        {
            MoveTo(destination);

            if (IsArrived(destination))
            {
                hasDestination = false;
                SelectRandomDestination();
            }
        }

        gatherTimer += Time.deltaTime;

        if (gatherTimer >= gatherInterval)
        {
            gatherTimer = 0f;
            TryGatherNode();
        }
    }

    // =========================================
    // 닭 사냥
    // =========================================

    void UpdateChickenHunting()
    {
        if (currentHen != null && !currentHen.IsAlive)
            currentHen = null;

        if (currentHen == null)
        {
            currentHen = FindNearestHen();

            if (currentHen == null)
            {
                UpdateChickenMeatGathering();
                return;
            }
        }

        Vector3 targetPosition = currentHen.transform.position;

        Vector3 direction = targetPosition - transform.position;
        direction.y = 0f;

        float distance = direction.magnitude;

        // 닭에게 접근할 때는 걷기
        if (distance > huntRange)
        {
            MoveTo(targetPosition);
            return;
        }

        // 닭을 바라본다.
        if (direction.sqrMagnitude > 0.001f)
        {
            Quaternion targetRotation =
                Quaternion.LookRotation(direction.normalized);

            transform.rotation = Quaternion.RotateTowards(
                transform.rotation,
                targetRotation,
                turnSpeed * Time.deltaTime
            );
        }

        // 공격 중에는 걷기 모션 정지
        UpdateAnimation(false);

        attackTimer += Time.deltaTime;

        if (attackTimer < attackInterval)
            return;

        attackTimer = 0f;

        Debug.Log($"{name}: 닭 공격! 대상 = {currentHen.name}", this);

        // 알바생 공격은 닭 피격 사운드를 재생하지 않는다.
        currentHen.TakeDamage(
            attackDamage,
            transform.position,
            false
        );

        if (currentHen == null || !currentHen.IsAlive)
        {
            currentHen = null;
            gatherTimer = 0f;
        }
    }

    Deer FindNearestHen()
    {
        Deer nearest = null;
        float nearestDistance = float.MaxValue;

        foreach (Deer hen in Deer.All)
        {
            if (hen == null || !hen.IsAlive)
                continue;

            if (!hen.gameObject.activeInHierarchy)
                continue;

            if (!path.Contains(hen.transform.position))
                continue;

            float distance = Vector3.Distance(
                transform.position,
                hen.transform.position
            );

            if (distance < nearestDistance)
            {
                nearestDistance = distance;
                nearest = hen;
            }
        }

        return nearest;
    }

    // =========================================
    // 닭고기 수집
    // =========================================

    void UpdateChickenMeatGathering()
    {
        if (backpack.IsFull)
        {
            StartMovingToWarehouse();
            return;
        }

        // 담당 구역 안에서 가장 가까운 닭고기를 찾는다.
        HarvestNode target = FindNearestChickenMeat();

        // 닭고기가 없다면 기존처럼 작업 구역을 돌아다닌다.
        if (target == null)
        {
            if (!hasDestination)
                SelectRandomDestination();

            if (hasDestination)
            {
                MoveTo(destination);

                if (IsArrived(destination))
                {
                    hasDestination = false;
                    SelectRandomDestination();
                }
            }

            gatherTimer = 0f;
            return;
        }

        // 닭고기가 발견되면 기존 랜덤 목적지를 취소한다.
        hasDestination = false;

        Vector3 targetPosition = target.transform.position;

        Vector3 direction = targetPosition - transform.position;
        direction.y = 0f;

        float distance = direction.magnitude;

        // 닭고기까지 이동한다.
        if (distance > gatherRadius)
        {
            MoveTo(targetPosition);
            gatherTimer = 0f;
            return;
        }

        // 닭고기 근처에 도착하면 정지한다.
        UpdateAnimation(false);

        gatherTimer += Time.deltaTime;

        if (gatherTimer < gatherInterval)
            return;

        gatherTimer = 0f;

        // 닭고기 수집
        if (target == null || !target.IsAvailable)
            return;

        if (!target.TryHarvest())
            return;

        backpack.TryAdd(ResourceType.ChickenMeat);

        Debug.Log($"{name}: 닭고기 수집 완료!", this);

        // 가방이 가득 찼으면 창고로 이동한다.
        if (backpack.IsFull)
        {
            StartMovingToWarehouse();
        }
    }

    // 담당 구역 안에서 가장 가까운 닭고기를 찾는다.
    // gatherRadius 제한 없이 전체 작업 구역을 검색한다.
    HarvestNode FindNearestChickenMeat()
    {
        HarvestNode nearest = null;
        float nearestDistance = float.MaxValue;

        HarvestNode[] nodes =
            FindObjectsByType<HarvestNode>(FindObjectsSortMode.None);

        foreach (HarvestNode node in nodes)
        {
            if (node == null || !node.IsAvailable)
                continue;

            if (node.Resource != ResourceType.ChickenMeat)
                continue;

            // 담당 작업 구역 밖의 닭고기는 제외한다.
            if (!path.Contains(node.transform.position))
                continue;

            Vector3 difference =
                node.transform.position - transform.position;

            difference.y = 0f;

            float distance = difference.sqrMagnitude;

            if (distance < nearestDistance)
            {
                nearestDistance = distance;
                nearest = node;
            }
        }

        return nearest;
    }

    // =========================================
    // HarvestNode 수집
    // =========================================

    void TryGatherNode()
    {
        if (backpack.IsFull)
            return;

        HarvestNode target = FindNearestNode(backpack.Resource);

        if (target == null)
            return;

        if (!target.TryHarvest())
            return;

        backpack.TryAdd(backpack.Resource);

        if (backpack.IsFull)
            StartMovingToWarehouse();
    }

    HarvestNode FindNearestNode(ResourceType resource)
    {
        HarvestNode nearest = null;
        float nearestDistance = gatherRadius * gatherRadius;

        HarvestNode[] nodes =
            FindObjectsByType<HarvestNode>(FindObjectsSortMode.None);

        foreach (HarvestNode node in nodes)
        {
            if (node == null || !node.IsAvailable)
                continue;

            if (node.Resource != resource)
                continue;

            if (!path.Contains(node.transform.position))
                continue;

            Vector3 difference =
                node.transform.position - transform.position;

            difference.y = 0f;

            float distance = difference.sqrMagnitude;

            if (distance <= nearestDistance)
            {
                nearestDistance = distance;
                nearest = node;
            }
        }

        return nearest;
    }

    // =========================================
    // 랜덤 작업 위치
    // =========================================

    void SelectRandomDestination()
    {
        if (path == null)
            return;

        destination = path.GetRandomPoint(transform.position.y);
        hasDestination = true;
    }

    // =========================================
    // 창고 이동
    // =========================================

    void StartMovingToWarehouse()
    {
        state = WorkState.MovingToWarehouse;

        hasDestination = false;
        currentHen = null;

        warehouseRouteIndex = 0;

        MoveToNextWarehousePoint();
    }

    void MoveToNextWarehousePoint()
    {
        Transform point =
            path.GetWarehouseRoutePoint(warehouseRouteIndex);

        destination = point != null
            ? point.position
            : path.WarehousePoint.position;

        hasDestination = true;
    }

    void UpdateMovingToWarehouse()
    {
        if (!hasDestination)
            MoveToNextWarehousePoint();

        MoveTo(destination);

        if (!IsArrived(destination))
            return;

        if (warehouseRouteIndex < path.WarehouseRouteCount)
        {
            warehouseRouteIndex++;

            if (warehouseRouteIndex < path.WarehouseRouteCount)
            {
                MoveToNextWarehousePoint();
                return;
            }

            destination = path.WarehousePoint.position;
            hasDestination = true;
            return;
        }

        state = WorkState.Depositing;
        depositTimer = 0f;

        UpdateAnimation(false);
    }

    // =========================================
    // 창고 납품
    // =========================================

    void UpdateDepositing()
    {
        UpdateAnimation(false);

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

        if (storehouse.TryAdd(backpack.Resource))
            backpack.TryTake(backpack.Resource);

        if (backpack.IsEmpty)
            StartReturningToWorkArea();
    }

    // =========================================
    // 작업 구역 복귀
    // =========================================

    void StartReturningToWorkArea()
    {
        state = WorkState.ReturningToWorkArea;

        warehouseRouteIndex = path.WarehouseRouteCount - 1;

        if (warehouseRouteIndex < 0)
        {
            BeginWorking();
            return;
        }

        MoveToReturnPoint();
    }

    void MoveToReturnPoint()
    {
        while (warehouseRouteIndex >= 0)
        {
            Transform point =
                path.GetWarehouseRoutePoint(warehouseRouteIndex);

            if (point != null)
            {
                destination = point.position;
                hasDestination = true;
                return;
            }

            warehouseRouteIndex--;
        }

        BeginWorking();
    }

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
            MoveToReturnPoint();
        else
            BeginWorking();
    }

    // =========================================
    // 이동
    // =========================================

    void MoveTo(Vector3 target)
    {
        Vector3 flatTarget = target;
        flatTarget.y = transform.position.y;

        Vector3 direction = flatTarget - transform.position;
        direction.y = 0f;

        if (direction.sqrMagnitude <= 0.001f)
        {
            UpdateAnimation(false);
            return;
        }

        Quaternion targetRotation =
            Quaternion.LookRotation(direction.normalized);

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

        UpdateAnimation(true);
    }

    bool IsArrived(Vector3 target)
    {
        Vector3 a = transform.position;
        Vector3 b = target;

        a.y = 0f;
        b.y = 0f;

        return Vector3.Distance(a, b) <= arriveDistance;
    }

    // =========================================
    // 애니메이션
    // =========================================

    void FindAnimatorParameters()
    {
        if (animator == null ||
            animator.runtimeAnimatorController == null)
            return;

        foreach (AnimatorControllerParameter parameter in animator.parameters)
        {
            if (parameter.nameHash == moveHash &&
                parameter.type == AnimatorControllerParameterType.Float)
                hasMoveParameter = true;

            if (parameter.nameHash == stateHash &&
                parameter.type == AnimatorControllerParameterType.Float)
                hasStateParameter = true;
        }
    }

    void UpdateAnimation(bool isMoving)
    {
        if (animator == null ||
            !animator.isActiveAndEnabled ||
            animator.runtimeAnimatorController == null)
            return;

        if (hasMoveParameter)
        {
            animator.SetFloat(moveHash, isMoving ? 1.5f : 0f);
        }

        if (hasStateParameter)
            animator.SetFloat(stateHash, 0f);
    }

    // =========================================
    // 에디터
    // =========================================

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(transform.position, gatherRadius);

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, huntRange);
    }

    void OnValidate()
    {
        moveSpeed = Mathf.Max(0f, moveSpeed);
        arriveDistance = Mathf.Max(0.01f, arriveDistance);
        turnSpeed = Mathf.Max(0f, turnSpeed);
        gatherRadius = Mathf.Max(0.1f, gatherRadius);
        gatherInterval = Mathf.Max(0.05f, gatherInterval);
        huntRange = Mathf.Max(0.1f, huntRange);
        attackInterval = Mathf.Max(0.05f, attackInterval);
        attackDamage = Mathf.Max(1, attackDamage);
        depositInterval = Mathf.Max(0.01f, depositInterval);
    }
}
