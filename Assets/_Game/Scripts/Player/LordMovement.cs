using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 영주 WASD 이동. 방향은 카메라 Y 회전 기준(W = 화면 위쪽).
/// 피벗은 발밑이고, 겉모습은 자식 오브젝트라 나중에 에셋으로 바꿀 수 있다.
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class LordMovement : MonoBehaviour
{
    [SerializeField] private float moveSpeed = 5f;
    [Tooltip("초당 회전 각도")]
    [SerializeField] private float turnSpeed = 720f;
    [SerializeField] private float gravity = 20f;
    [Tooltip("게임 시작 시 이 위치로 옮긴다. 비우면 현재 위치에서 시작")]
    [SerializeField] private Transform spawnPoint;
    [Tooltip("이동 방향 기준 카메라. 비우면 Main Camera")]
    [SerializeField] private Transform viewCamera;

    /// <summary>이동 속도 (사장 업그레이드 PLY-SPEED)</summary>
    public float MoveSpeed { get => moveSpeed; set => moveSpeed = Mathf.Max(0f, value); }

    private CharacterController controller;
    private float verticalVelocity;

    void Awake()
    {
        controller = GetComponent<CharacterController>();
    }

    void Start()
    {
        if (viewCamera == null && Camera.main != null) viewCamera = Camera.main.transform;

        if (spawnPoint != null)
        {
            controller.enabled = false;
            transform.SetPositionAndRotation(spawnPoint.position, spawnPoint.rotation);
            controller.enabled = true;
        }
    }

    void Update()
    {
        float dt = Time.deltaTime;
        Vector3 move = Vector3.zero;

        // 결과 화면 중에는 움직이지 않는다 (2-4)
        GameStateManager gsm = GameStateManager.Instance;
        Vector2 input = gsm != null && gsm.CurrentState == GameState.Result ? Vector2.zero : ReadInput();
        if (input != Vector2.zero)
        {
            float yaw = viewCamera != null ? viewCamera.eulerAngles.y : 0f;
            move = Quaternion.Euler(0f, yaw, 0f) * new Vector3(input.x, 0f, input.y).normalized;

            Quaternion look = Quaternion.LookRotation(move, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, look, turnSpeed * dt);
        }

        if (controller.isGrounded && verticalVelocity < 0f) verticalVelocity = -1f;
        else verticalVelocity -= gravity * dt;

        controller.Move((move * moveSpeed + Vector3.up * verticalVelocity) * dt);
    }

    static Vector2 ReadInput()
    {
        Keyboard kb = Keyboard.current;
        if (kb == null) return Vector2.zero;

        Vector2 v = Vector2.zero;
        if (kb.wKey.isPressed) v.y += 1f;
        if (kb.sKey.isPressed) v.y -= 1f;
        if (kb.dKey.isPressed) v.x += 1f;
        if (kb.aKey.isPressed) v.x -= 1f;
        return v;
    }
}
