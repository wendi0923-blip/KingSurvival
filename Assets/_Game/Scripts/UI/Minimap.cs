using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// HUD 미니맵. 지도 그림(정사각형) 위에 사장·알바생·경찰 위치를 점으로 표시한다.
/// 지도 그림은 게임 카메라와 같은 방향이다: 지도 오른쪽 = 월드 -X, 지도 위쪽 = 월드 -Z.
/// worldCenter·worldSize로 지도와 월드를 맞춘다 (Inspector에서 미세 조정).
/// 거점 아이콘(마약식물 밭, 제조실, 창고, 양계장)은 Sprite가 있는 것만 보인다.
/// </summary>
public class Minimap : MonoBehaviour
{
    [Serializable]
    public class Landmark
    {
        public string name;
        [Tooltip("지도에 띄울 아이콘. Sprite가 비어 있으면 숨긴다")]
        public Image icon;
        [Tooltip("아이콘을 띄울 월드 위치 (x, z)")]
        public Vector2 worldPosition;
    }

    [Header("지도 ↔ 월드")]
    [Tooltip("지도 정사각형 한가운데의 월드 위치 (x, z)")]
    [SerializeField] private Vector2 worldCenter = new Vector2(-2.99f, -18.17f);

    [Tooltip("지도 한 변이 덮는 월드 길이 (m)")]
    [SerializeField] private float worldSize = 58.25f;

    [Tooltip("지도 오른쪽이 월드 -X면 켠다 (게임 카메라 기준)")]
    [SerializeField] private bool invertX = true;

    [Tooltip("지도 위쪽이 월드 -Z면 켠다 (게임 카메라 기준)")]
    [SerializeField] private bool invertZ = true;

    [Header("표시 영역")]
    [Tooltip("지도 창과 같은 크기의 마커 영역")]
    [SerializeField] private RectTransform markerArea;

    [Tooltip("거점 아이콘을 둘 영역 (보통 지도 이미지)")]
    [SerializeField] private RectTransform landmarkArea;

    [Header("마커")]
    [SerializeField] private RectTransform playerMarker;

    [Tooltip("사장이 바라보는 방향으로 화살표를 돌린다")]
    [SerializeField] private bool rotatePlayer = true;

    [Tooltip("알바생 점 원본 (꺼 둔 오브젝트)")]
    [SerializeField] private RectTransform partTimerTemplate;

    [Tooltip("경찰 점 원본 (꺼 둔 오브젝트)")]
    [SerializeField] private RectTransform policeTemplate;

    [Tooltip("지도 밖에 있는 대상은 가장자리에 붙여서 보여준다")]
    [SerializeField] private bool clampToEdge = true;

    [Tooltip("가장자리에 붙일 때 안쪽 여백 (UI 단위)")]
    [SerializeField] private float edgePadding = 6f;

    [Tooltip("알바생·경찰 위치 갱신 간격 (초). 사장은 매 프레임")]
    [SerializeField] private float refreshInterval = 0.1f;

    [Header("거점 아이콘")]
    [SerializeField] private Landmark[] landmarks;

    [Tooltip("거점 아이콘이 위아래로 둥실거리는 높이 (UI 단위, 0이면 고정)")]
    [SerializeField] private float landmarkBob = 3f;

    [SerializeField] private float landmarkBobSpeed = 2f;

    [Header("대상 (비우면 씬에서 찾음)")]
    [SerializeField] private Transform player;

    private PartTimer[] partTimers;
    private readonly List<RectTransform> partTimerDots = new List<RectTransform>();
    private readonly List<RectTransform> policeDots = new List<RectTransform>();
    private float timer;

    void Start()
    {
        if (player == null)
        {
            LordMovement lord = FindFirstObjectByType<LordMovement>();
            if (lord != null) player = lord.transform;
        }

        partTimers = FindObjectsByType<PartTimer>(FindObjectsInactive.Include, FindObjectsSortMode.None);

        if (partTimerTemplate != null) partTimerTemplate.gameObject.SetActive(false);
        if (policeTemplate != null) policeTemplate.gameObject.SetActive(false);

        PlaceLandmarks(0f);
        Refresh();
    }

    void LateUpdate()
    {
        UpdatePlayer();
        PlaceLandmarks(Time.time);

        timer -= Time.deltaTime;
        if (timer <= 0f)
        {
            timer = refreshInterval;
            Refresh();
        }
    }

    /// <summary>월드 위치 → 지도 비율 (0~1, 왼쪽 아래 기준).</summary>
    public Vector2 WorldToMap(Vector3 world)
    {
        float size = Mathf.Max(0.01f, worldSize);
        float u = (world.x - worldCenter.x) / size;
        float v = (world.z - worldCenter.y) / size;
        if (invertX) u = -u;
        if (invertZ) v = -v;
        return new Vector2(0.5f + u, 0.5f + v);
    }

    Vector2 ToLocal(RectTransform area, Vector2 uv, bool clamp, out bool inside)
    {
        Rect r = area.rect;
        Vector2 p = new Vector2(r.xMin + uv.x * r.width, r.yMin + uv.y * r.height);
        inside = uv.x >= 0f && uv.x <= 1f && uv.y >= 0f && uv.y <= 1f;

        if (clamp)
        {
            p.x = Mathf.Clamp(p.x, r.xMin + edgePadding, r.xMax - edgePadding);
            p.y = Mathf.Clamp(p.y, r.yMin + edgePadding, r.yMax - edgePadding);
        }

        return p;
    }

    void UpdatePlayer()
    {
        if (playerMarker == null || markerArea == null) return;

        bool show = player != null && player.gameObject.activeInHierarchy;
        if (playerMarker.gameObject.activeSelf != show) playerMarker.gameObject.SetActive(show);
        if (!show) return;

        playerMarker.anchoredPosition = ToLocal(markerArea, WorldToMap(player.position), true, out _);

        if (rotatePlayer)
        {
            Vector3 f = player.forward;
            float du = invertX ? -f.x : f.x;
            float dv = invertZ ? -f.z : f.z;
            if (du * du + dv * dv > 0.0001f)
            {
                float angle = Mathf.Atan2(du, dv) * Mathf.Rad2Deg; // 위쪽 기준 시계 방향
                playerMarker.localRotation = Quaternion.Euler(0f, 0f, -angle);
            }
        }
    }

    void Refresh()
    {
        if (markerArea == null) return;

        // 알바생 (고용된 사람만)
        int n = 0;
        if (partTimers != null && partTimerTemplate != null)
        {
            foreach (PartTimer pt in partTimers)
            {
                if (pt == null || !pt.gameObject.activeInHierarchy) continue;
                Place(GetDot(partTimerDots, partTimerTemplate, n++), pt.transform.position);
            }
        }
        HideFrom(partTimerDots, n);

        // 경찰 (살아 있는 경찰만)
        n = 0;
        if (policeTemplate != null)
        {
            foreach (Police p in Police.All)
            {
                if (p == null || !p.IsAlive) continue;
                Place(GetDot(policeDots, policeTemplate, n++), p.transform.position);
            }
        }
        HideFrom(policeDots, n);
    }

    void Place(RectTransform dot, Vector3 world)
    {
        dot.anchoredPosition = ToLocal(markerArea, WorldToMap(world), clampToEdge, out bool inside);
        bool show = inside || clampToEdge;
        if (dot.gameObject.activeSelf != show) dot.gameObject.SetActive(show);
    }

    RectTransform GetDot(List<RectTransform> pool, RectTransform template, int index)
    {
        while (pool.Count <= index)
        {
            RectTransform d = Instantiate(template, template.parent);
            d.name = template.name + "_" + pool.Count;
            pool.Add(d);
        }
        return pool[index];
    }

    static void HideFrom(List<RectTransform> pool, int start)
    {
        for (int i = start; i < pool.Count; i++)
        {
            if (pool[i] != null && pool[i].gameObject.activeSelf) pool[i].gameObject.SetActive(false);
        }
    }

    void PlaceLandmarks(float time)
    {
        if (landmarks == null || landmarkArea == null) return;

        for (int i = 0; i < landmarks.Length; i++)
        {
            Landmark lm = landmarks[i];
            if (lm == null || lm.icon == null) continue;

            bool show = lm.icon.sprite != null;
            if (lm.icon.gameObject.activeSelf != show) lm.icon.gameObject.SetActive(show);
            if (!show) continue;

            Vector3 world = new Vector3(lm.worldPosition.x, 0f, lm.worldPosition.y);
            Vector2 pos = ToLocal(landmarkArea, WorldToMap(world), false, out _);
            pos.y += landmarkBob * Mathf.Sin(time * landmarkBobSpeed + i * 1.3f);
            lm.icon.rectTransform.anchoredPosition = pos;
        }
    }
}
