
using UnityEngine;

public class PlatformVisualEffect : MonoBehaviour
{
    [Header("플레이어")]
    [SerializeField] private Transform player;

    [Header("축소 설정")]
    [SerializeField, Range(0.5f, 1f)]
    private float pressedScale = 0.9f;

    [SerializeField] private float animationSpeed = 12f;

    private Vector3 originalScale;
    private Vector3 targetScale;
    private Renderer imageRenderer;

    private void Awake()
    {
        originalScale = transform.localScale;
        targetScale = originalScale;
        imageRenderer = GetComponent<Renderer>();
    }

    private void Update()
    {
        if (player == null || imageRenderer == null)
            return;

        Bounds bounds = imageRenderer.bounds;

        Vector3 playerPosition = player.position;

        bool isTouching =
            playerPosition.x >= bounds.min.x &&
            playerPosition.x <= bounds.max.x &&
            playerPosition.z >= bounds.min.z &&
            playerPosition.z <= bounds.max.z;

        targetScale = isTouching
            ? originalScale * pressedScale
            : originalScale;

        transform.localScale = Vector3.Lerp(
            transform.localScale,
            targetScale,
            Time.deltaTime * animationSpeed
        );
    }
}
