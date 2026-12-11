using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 경찰 웨이브. 급습이 시작되면(RaidManager가 StartWave 호출) 스폰 자리를 번갈아 생성 간격마다 1마리씩 만든다.
/// 차수별 마릿수 · 간격 · 경찰 종류는 데이터다 (덮어쓰기 배열이 없으면 공식).
/// 남은 경찰 수(AliveCount)와 생성 완료 여부를 2-4 승패 판정이 읽는다.
/// spawnWindow 안에 웨이브가 다 나오도록, 마릿수가 많으면 생성 간격을 자동으로 줄인다.
/// </summary>
public class PoliceSpawner : MonoBehaviour
{
    [Serializable]
    public class Wave
    {
        public int count = 5;
        [Tooltip("생성 간격 (초)")]
        public float spawnInterval = 6f;
        [Tooltip("비우면 기본 경찰")]
        public PoliceData police;
    }

    [Header("차수별 구성")]
    [Tooltip("차수별 덮어쓰기. [0]=1차. 비었거나 범위 밖이면 아래 공식")]
    [SerializeField] private Wave[] wavesByRound;
    [SerializeField] private int firstRoundCount = 8;
    [SerializeField] private int increasePerRound = 4;
    [Tooltip("기본 생성 간격 (초)")]
    [SerializeField] private float spawnInterval = 3f;
    [Tooltip("웨이브를 이 시간(초) 안에 다 내보낸다. 마릿수가 많으면 간격을 줄임. 0이면 끔")]
    [SerializeField] private float spawnWindow = 40f;
    [SerializeField] private PoliceData defaultPolice;

    [Header("스폰 자리 (번갈아 사용)")]
    [SerializeField] private Transform[] spawnPoints;

    [Header("급습 시작 연출")]
    [Tooltip("급습 시작 후 첫 경찰이 나오기까지 기다리는 시간(초). 그동안 사이렌이 울린다")]
    [SerializeField] private float startDelay = 2f;
    [SerializeField] private AudioClip sirenClip;
    [Range(0f, 1f)]
    [SerializeField] private float sirenVolume = 0.3f;
    [Tooltip("첫 경찰이 나온 뒤 사이렌이 줄어들며 꺼지는 시간(초)")]
    [SerializeField] private float sirenFadeOut = 1.5f;
    [Tooltip("첫 경찰 직전에 나오는 차 드리프트 소리")]
    [SerializeField] private AudioClip driftClip;
    [Range(0f, 1f)]
    [SerializeField] private float driftVolume = 0.45f;
    [Tooltip("첫 경찰이 나오기 몇 초 전에 드리프트 소리를 낼지")]
    [SerializeField] private float driftLead = 0.5f;

    [Header("참조 (비우면 씬에서 찾음)")]
    [SerializeField] private SalesShop salesShop;
    [SerializeField] private LordHealth lordHealth;

    private readonly List<Police> spawned = new List<Police>();
    private Wave current;
    private float timer;

    public bool IsSpawning { get; private set; }
    /// <summary>이번 웨이브를 다 만들었는지</summary>
    public bool IsSpawningDone => current != null && !IsSpawning;
    public int SpawnedCount { get; private set; }
    public int TotalCount => current != null ? current.count : 0;
    public int AliveCount
    {
        get
        {
            spawned.RemoveAll(p => p == null || !p.IsAlive);
            return spawned.Count;
        }
    }

    void Start()
    {
        if (salesShop == null) salesShop = FindFirstObjectByType<SalesShop>();
        if (lordHealth == null) lordHealth = FindFirstObjectByType<LordHealth>();
    }

    public Wave WaveFor(int round)
    {
        int i = round - 1;
        Wave wave = wavesByRound != null && i >= 0 && i < wavesByRound.Length ? wavesByRound[i] : null;
        return new Wave
        {
            count = wave != null ? Mathf.Max(0, wave.count) : Mathf.Max(0, firstRoundCount + increasePerRound * Mathf.Max(0, i)),
            spawnInterval = wave != null ? wave.spawnInterval : spawnInterval,
            police = wave != null && wave.police != null ? wave.police : defaultPolice,
        };
    }

    public void StartWave(int round)
    {
        current = WaveFor(round);
        if (spawnWindow > 0f && current.count > 1)
            current.spawnInterval = Mathf.Min(current.spawnInterval, spawnWindow / (current.count - 1));
        SpawnedCount = 0;
        timer = Mathf.Max(0f, startDelay); // 사이렌이 울리는 동안 기다렸다가 첫 마리
        driftPlayed = false;
        sirenFading = false;
        IsSpawning = current.count > 0;

        if (current.police == null || spawnPoints == null || spawnPoints.Length == 0)
        {
            Debug.LogWarning($"{name}: 경찰 데이터 또는 스폰 자리가 없어 경찰을 만들지 않습니다.", this);
            IsSpawning = false;
        }

        if (IsSpawning) PlaySiren();
    }

    public void StopWave()
    {
        IsSpawning = false;
        StopSiren(true);
    }

    private AudioSource siren;
    private AudioSource sfx;
    private bool driftPlayed;
    private bool sirenFading;
    private float sirenFadeTimer;

    AudioSource MakeSource()
    {
        AudioSource a = gameObject.AddComponent<AudioSource>();
        a.playOnAwake = false;
        a.spatialBlend = 0f;
        return a;
    }

    void PlaySiren()
    {
        if (sirenClip == null) return;
        if (siren == null) siren = MakeSource();
        siren.clip = sirenClip;
        siren.loop = true;
        siren.volume = sirenVolume;
        siren.Play();
    }

    void StopSiren(bool immediate)
    {
        if (siren == null || !siren.isPlaying) return;
        if (immediate || sirenFadeOut <= 0f) { siren.Stop(); sirenFading = false; return; }
        sirenFading = true;
        sirenFadeTimer = 0f;
    }

    void UpdateSirenFade()
    {
        if (!sirenFading || siren == null) return;
        sirenFadeTimer += Time.deltaTime;
        siren.volume = Mathf.Lerp(sirenVolume, 0f, sirenFadeTimer / sirenFadeOut);
        if (sirenFadeTimer >= sirenFadeOut) { siren.Stop(); sirenFading = false; }
    }

    /// <summary>만든 경찰을 모두 지운다.</summary>
    public void ClearAll()
    {
        foreach (Police p in spawned)
            if (p != null) Destroy(p.gameObject);
        spawned.Clear();
    }

    void Update()
    {
        UpdateSirenFade();
        if (!IsSpawning) return;

        timer -= Time.deltaTime;

        // 첫 경찰 직전: 차 드리프트 소리, 첫 경찰이 나오면 사이렌은 서서히 끔
        if (SpawnedCount == 0)
        {
            if (!driftPlayed && timer <= driftLead)
            {
                driftPlayed = true;
                if (driftClip != null)
                {
                    if (sfx == null) sfx = MakeSource();
                    sfx.PlayOneShot(driftClip, driftVolume);
                }
            }
            if (timer <= 0f) StopSiren(false);
        }
        while (timer <= 0f && SpawnedCount < current.count)
        {
            Spawn(spawnPoints[SpawnedCount % spawnPoints.Length]);
            SpawnedCount++;
            timer += Mathf.Max(0.05f, current.spawnInterval);
        }

        if (SpawnedCount >= current.count) IsSpawning = false;
    }

    void Spawn(Transform point)
    {
        PoliceData data = current.police;
        Vector3 pos = point != null ? point.position : transform.position;

        GameObject go;
        if (data.prefab != null)
        {
            go = Instantiate(data.prefab, pos, Quaternion.identity, transform);
        }
        else
        {
            go = new GameObject();
            go.transform.SetParent(transform, false);
            go.transform.position = pos;

            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "Body";
            Destroy(body.GetComponent<Collider>());
            body.transform.SetParent(go.transform, false);
            body.transform.localPosition = new Vector3(0f, 1f, 0f);
            if (data.material != null) body.GetComponent<Renderer>().sharedMaterial = data.material;
        }
        go.name = "Police";

        Police police = go.GetComponent<Police>();
        if (police == null) police = go.AddComponent<Police>();
        police.Init(data, salesShop, lordHealth);
        spawned.Add(police);
    }
}
