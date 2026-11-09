using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 다가가면 자동으로 수집되는 대상 (마약식물, 닭고기 더미 등).
/// 수집량을 다 캐면 숨기고 재생성 시간 후 다시 나타난다. 재생성 시간이 0 이하면 사라지고 끝난다.
/// 남은 수집량에 따라 겉모습 높이가 줄어든다(임시 연출).
/// </summary>
public class HarvestNode : MonoBehaviour
{
    static readonly List<HarvestNode> all = new List<HarvestNode>();
    public static IReadOnlyList<HarvestNode> All => all;

    [SerializeField] private ResourceType resource = ResourceType.DrugPlant;
    [SerializeField] private int maxAmount = 5;
    [Tooltip("0 이하면 소진 시 사라지고 재생성하지 않음")]
    [SerializeField] private float respawnTime = 15f;
    [Tooltip("켜면 영주가 통과하지 못한다")]
    [SerializeField] private bool useCollider = true;
    [Tooltip("높이를 줄일 겉모습. 피벗이 가운데, 바닥이 y=0인 기본 도형 기준")]
    [SerializeField] private Transform visual;
    [Tooltip("마지막 1개 남았을 때의 높이 비율")]
    [Range(0.05f, 1f)]
    [SerializeField] private float minHeightRatio = 0.2f;

    public ResourceType Resource => resource;
    public bool IsAvailable => remaining > 0;
    public int Remaining => remaining;

    private int remaining;
    private float respawnTimer;
    private Collider[] colliders;
    private Vector3 baseScale;
    private Vector3 basePosition;

    void Awake() => Init();

    void OnEnable() => all.Add(this);
    void OnDisable() => all.Remove(this);

    /// <summary>런타임에 AddComponent로 만들 때 쓴다 (예: 닭고기 더미).</summary>
    public void Configure(ResourceType type, int amount, float respawn, Transform visualRoot, bool collider)
    {
        resource = type;
        maxAmount = amount;
        respawnTime = respawn;
        visual = visualRoot;
        useCollider = collider;
        Init();
    }

    void Init()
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
        if (remaining > 0)
        {
            UpdateHeight();
        }
        else if (respawnTime > 0f)
        {
            respawnTimer = respawnTime;
            SetShown(false);
        }
        else
        {
            Destroy(gameObject);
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

        // 수집량이 1이면 줄어들 단계가 없으므로 원래 높이 그대로 보인다
        float ratio = maxAmount <= 1 ? 1f : Mathf.Lerp(minHeightRatio, 1f, (remaining - 1f) / (maxAmount - 1f));
        visual.localScale = new Vector3(baseScale.x, baseScale.y * ratio, baseScale.z);
        visual.localPosition = new Vector3(basePosition.x, basePosition.y * ratio, basePosition.z);
    }
}
