using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// 건물 지붕 가리기. 사장이 이 오브젝트 기준 상자(zoneCenter · zoneSize, 로컬 좌표) 안에 들어오면
/// hideRenderers를 안 보이게 하고, 나가면 되돌린다. 그림자는 남긴다(ShadowsOnly) — 실내가 어두운 느낌을 유지한다.
/// </summary>
public class RoofHider : MonoBehaviour
{
    [Tooltip("사장이 안에 있을 때 숨길 렌더러 (지붕, 위층 벽 등)")]
    [SerializeField] private Renderer[] hideRenderers;
    [Tooltip("실내 판정 상자 중심 (로컬)")]
    [SerializeField] private Vector3 zoneCenter = new Vector3(0f, 1.5f, 0f);
    [Tooltip("실내 판정 상자 크기 (로컬)")]
    [SerializeField] private Vector3 zoneSize = new Vector3(6f, 3f, 6f);
    [Tooltip("비우면 씬의 사장(LordMovement)")]
    [SerializeField] private Transform target;

    private ShadowCastingMode[] originalModes;
    private bool hidden;

    void Start()
    {
        if (target == null)
        {
            LordMovement lord = FindFirstObjectByType<LordMovement>();
            if (lord != null) target = lord.transform;
        }
        originalModes = new ShadowCastingMode[hideRenderers != null ? hideRenderers.Length : 0];
        for (int i = 0; i < originalModes.Length; i++)
            if (hideRenderers[i] != null) originalModes[i] = hideRenderers[i].shadowCastingMode;
    }

    void LateUpdate()
    {
        if (target == null) return;
        bool inside = IsInside(target.position);
        if (inside != hidden) SetHidden(inside);
    }

    void OnDisable()
    {
        if (hidden) SetHidden(false);
    }

    public bool IsInside(Vector3 world)
    {
        Vector3 p = transform.InverseTransformPoint(world) - zoneCenter;
        return Mathf.Abs(p.x) <= zoneSize.x * 0.5f && Mathf.Abs(p.y) <= zoneSize.y * 0.5f && Mathf.Abs(p.z) <= zoneSize.z * 0.5f;
    }

    void SetHidden(bool value)
    {
        hidden = value;
        if (hideRenderers == null || originalModes == null) return;
        for (int i = 0; i < hideRenderers.Length; i++)
        {
            if (hideRenderers[i] == null) continue;
            hideRenderers[i].shadowCastingMode = value ? ShadowCastingMode.ShadowsOnly : originalModes[i];
        }
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.3f, 0.8f, 1f);
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.DrawWireCube(zoneCenter, zoneSize);
    }
}
