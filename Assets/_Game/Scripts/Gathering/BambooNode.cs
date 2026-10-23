using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 대나무 1개. 수집량을 다 캐면 숨기고, 재생성 시간 후 다시 나타난다.
/// 남은 수집량에 따라 겉모습 높이가 줄어든다(임시 연출).
/// </summary>
public class BambooNode : MonoBehaviour
{
    static readonly List<BambooNode> all = new List<BambooNode>();
    public static IReadOnlyList<BambooNode> All => all;

    [SerializeField] private int maxAmount = 5;
    [SerializeField] private float respawnTime = 15f;
    [Tooltip("켜면 영주가 대나무를 통과하지 못한다")]
    [SerializeField] private bool useCollider = true;
    [Tooltip("높이를 줄일 겉모습. 피벗이 가운데, 바닥이 y=0인 기본 원기둥 기준")]
    [SerializeField] private Transform visual;
    [Tooltip("마지막 1개 남았을 때의 높이 비율")]
    [Range(0.05f, 1f)]
    [SerializeField] private float minHeightRatio = 0.2f;

    public ResourceType Resource => ResourceType.Wood;
    public bool IsAvailable => remaining > 0;
    public int Remaining => remaining;

    private int remaining;
    private float respawnTimer;
    private Collider[] colliders;
    private Vector3 baseScale;
    private Vector3 basePosition;

    void Awake()
    {
        colliders = GetComponentsInChildren<Collider>(true);
        if (visual != null)
        {
            baseScale = visual.localScale;
            basePosition = visual.localPosition;
        }
        remaining = maxAmount;
        SetShown(true);
    }

    void OnEnable() => all.Add(this);
    void OnDisable() => all.Remove(this);

    void OnValidate()
    {
        if (Application.isPlaying && colliders != null) ApplyCollider();
    }

    void Update()
    {
        if (remaining > 0) return;

        respawnTimer -= Time.deltaTime;
        if (respawnTimer <= 0f)
        {
            remaining = maxAmount;
            SetShown(true);
        }
    }

    /// <summary>1개 캔다. 캘 수 없으면 false.</summary>
    public bool TryHarvest()
    {
        if (remaining <= 0) return false;

        remaining--;
        if (remaining <= 0)
        {
            respawnTimer = respawnTime;
            SetShown(false);
        }
        else
        {
            UpdateHeight();
        }
        return true;
    }

    void SetShown(bool shown)
    {
        if (visual != null) visual.gameObject.SetActive(shown);
        if (shown) UpdateHeight();
        ApplyCollider();
    }

    void ApplyCollider()
    {
        bool on = useCollider && remaining > 0;
        foreach (Collider c in colliders) c.enabled = on;
    }

    void UpdateHeight()
    {
        if (visual == null) return;

        float ratio = Mathf.Lerp(minHeightRatio, 1f, (remaining - 1f) / Mathf.Max(1f, maxAmount - 1f));
        visual.localScale = new Vector3(baseScale.x, baseScale.y * ratio, baseScale.z);
        visual.localPosition = new Vector3(basePosition.x, basePosition.y * ratio, basePosition.z);
    }
}
