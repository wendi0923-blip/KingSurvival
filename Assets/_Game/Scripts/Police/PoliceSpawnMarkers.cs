using UnityEngine;

/// <summary>
/// 경찰 스폰 발판(Marker) 표시. 평소(영업)에는 숨기고, 급습 중에만 보인다.
/// showDuringRaid를 끄면 항상 숨긴다. 스폰 동작에는 영향이 없다 (자리 Transform은 그대로).
/// </summary>
public class PoliceSpawnMarkers : MonoBehaviour
{
    [Tooltip("숨길 발판 오브젝트들 (PoliceSpawn_*/Marker)")]
    [SerializeField] private GameObject[] markers;

    [Tooltip("급습 경고·급습 중에는 보이게 할지. 끄면 항상 숨김")]
    [SerializeField] private bool showDuringRaid = true;

    private bool shown = true;

    void Start()
    {
        Apply(ShouldShow(), true);
    }

    void Update()
    {
        Apply(ShouldShow(), false);
    }

    bool ShouldShow()
    {
        if (!showDuringRaid) return false;
        RaidManager raid = RaidManager.Instance;
        return raid != null && (raid.IsRaiding || raid.IsWarning);
    }

    void Apply(bool show, bool force)
    {
        if (!force && show == shown) return;
        shown = show;
        if (markers == null) return;
        foreach (GameObject m in markers)
        {
            if (m != null && m.activeSelf != show) m.SetActive(show);
        }
    }
}
