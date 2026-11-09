using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

/// <summary>
/// 메뉴: 영주키우기 > 2단계 씬 세팅 (마약왕치킨샷 2-1 · 2-2 · 2-6)
/// 1단계 씬 세팅이 된 씬에 급습 관리 · 경찰 웨이브 · 경찰 스폰 자리(북쪽 · 동쪽) · 경찰 길찾기(NavMesh)를 배치하고,
/// 영주에 체력(체포)과 샷건을 붙인다.
/// - 생성물은 "Stage2" 루트 아래. 다시 실행하면 Stage2만 지우고 새로 만든다.
/// - NavMesh는 플레이 시작 때 RaidManager가 굽는다. 영주 · 양계장(닭 · 닭고기 더미) · 마약식물 밭 · 시설 컨테이너는 굽기에서 뺀다.
///   마약식물은 수확하면 콜라이더가 꺼지므로 굽지 않고 NavMeshObstacle로 자리를 막는다. 지은 시설은 FacilityManager가 막는다.
/// 0단계나 1단계 메뉴를 다시 실행하면 이 메뉴도 다시 실행해야 한다.
/// </summary>
public static class Stage2SceneSetup
{
    public const string GeneratedRootName = "Stage2";
    const string MaterialFolder = "Assets/_Game/Materials/Stage2";
    const string PoliceDataFolder = "Assets/_Game/Data/Police";

    // 임시값. 생성 후 Inspector/Transform에서 바로 바꿔도 된다.
    static readonly Vector3 SpawnNorth = new Vector3(0f, 0f, 27f);  // 길목 A: 북쪽 국도
    static readonly Vector3 SpawnEast = new Vector3(27f, 0f, 0f);   // 길목 B: 동쪽 다리
    const float SpawnMarkerSize = 3f;
    const float PlateThickness = 0.05f;
    const float PlateY = 0.03f + PlateThickness * 0.5f; // 0단계 구역 바닥 위
    const float PlantRadius = 0.3f;  // 1단계 마약식물 원기둥 지름 0.6
    const float PlantHeight = 3f;

    [MenuItem("영주키우기/2단계 씬 세팅")]
    static void Setup()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("2단계 씬 세팅", "플레이 중에는 실행할 수 없습니다.", "확인");
            return;
        }

        Scene scene = SceneManager.GetActiveScene();
        GameObject stage0 = FindRoot(scene, "Stage0");
        GameObject stage1 = FindRoot(scene, Stage1SceneSetup.GeneratedRootName);
        Transform lordTf = stage0 != null ? stage0.transform.Find("Lord") : null;
        Transform shopTf = stage0 != null ? (stage0.transform.Find("Shop") ?? stage0.transform.Find("Castle")) : null;
        SalesShop salesShop = stage1 != null ? stage1.GetComponentInChildren<SalesShop>(true) : null;
        SalesGauge salesGauge = stage1 != null ? stage1.GetComponentInChildren<SalesGauge>(true) : null;
        if (lordTf == null || shopTf == null || salesShop == null || salesGauge == null)
        {
            EditorUtility.DisplayDialog("2단계 씬 세팅", "Stage0/Lord, Stage0/Shop 또는 Stage1의 판매점 · 판매 게이지가 없습니다.\n먼저 0단계, 1단계 씬 세팅을 실행하세요.", "확인");
            return;
        }

        Undo.SetCurrentGroupName("영주키우기 2단계 씬 세팅");
        int undoGroup = Undo.GetCurrentGroup();

        GameObject old;
        while ((old = FindRoot(scene, GeneratedRootName)) != null)
            Undo.DestroyObjectImmediate(old);

        GameObject lord = lordTf.gameObject;
        LordHealth lordHealth = SetupLord(lord, salesShop);

        // 판매점 건물 콜라이더 (경찰 공격 거리용)
        SetRefs(salesShop, true, ("building", shopTf.GetComponent<Collider>()));

        Transform root = new GameObject(GeneratedRootName).transform;

        // 급습 관리 + 경찰 NavMesh
        GameObject systems = new GameObject("RaidSystems");
        systems.transform.SetParent(root, false);
        NavMeshSurface surface = systems.AddComponent<NavMeshSurface>();
        surface.collectObjects = CollectObjects.All;
        surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
        RaidManager raid = systems.AddComponent<RaidManager>();

        // 경찰 웨이브 + 스폰 자리
        GameObject spawnerGo = new GameObject("PoliceSpawner");
        spawnerGo.transform.SetParent(root, false);
        PoliceSpawner spawner = spawnerGo.AddComponent<PoliceSpawner>();
        Material spawnMat = Mat("PoliceSpawn", new Color(0.3f, 0.45f, 0.9f));
        Transform north = CreateSpawnPoint("PoliceSpawn_North", root, SpawnNorth, spawnMat);
        Transform east = CreateSpawnPoint("PoliceSpawn_East", root, SpawnEast, spawnMat);

        var so = new SerializedObject(spawner);
        so.FindProperty("defaultPolice").objectReferenceValue = GetOrCreatePoliceData();
        SerializedProperty points = so.FindProperty("spawnPoints");
        points.arraySize = 2;
        points.GetArrayElementAtIndex(0).objectReferenceValue = north;
        points.GetArrayElementAtIndex(1).objectReferenceValue = east;
        so.FindProperty("salesShop").objectReferenceValue = salesShop;
        so.FindProperty("lordHealth").objectReferenceValue = lordHealth;
        so.ApplyModifiedPropertiesWithoutUndo();

        SetRefs(raid, ("navMeshSurface", surface), ("salesGauge", salesGauge), ("policeSpawner", spawner),
            ("salesShop", salesShop), ("lordHealth", lordHealth), ("raidLight", FindDirectionalLight(scene)));

        Undo.RegisterCreatedObjectUndo(root.gameObject, "Stage2 생성");

        // NavMesh 굽기에서 뺄 것: 움직이거나 사라지는 오브젝트
        IgnoreFromNavMesh(lord);
        Transform coop = stage1.transform.Find("Coop");
        if (coop != null) IgnoreFromNavMesh(coop.gameObject);
        FacilityManager facilityManager = stage1.GetComponentInChildren<FacilityManager>(true);
        if (facilityManager != null)
        {
            IgnoreFromNavMesh(facilityManager.gameObject);
            SetTurretMaterial(facilityManager);
        }
        Transform plantField = stage1.transform.Find("DrugPlantField");
        if (plantField != null) SetupDrugPlants(plantField);

        DebugStateHud hud = stage0.GetComponentInChildren<DebugStateHud>(true);
        if (hud != null) SetRefs(hud, true, ("lordHealth", lordHealth), ("salesShop", salesShop));

        Undo.CollapseUndoOperations(undoGroup);
        EditorSceneManager.MarkSceneDirty(scene);
        AssetDatabase.SaveAssets();

        Debug.Log("[2단계 씬 세팅] 완료. 씬 저장(Ctrl+S)을 잊지 마세요.");
    }

    /// <summary>
    /// 메뉴: 영주키우기 > 2단계 포탑 세팅 (2-3)
    /// 이미 세팅된 씬을 다시 만들지 않고, FacilityManager의 포탑 투사체 재질(노란 치킨)만 연결한다.
    /// </summary>
    [MenuItem("영주키우기/2단계 포탑 세팅")]
    static void SetupTurret()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("2단계 포탑 세팅", "플레이 중에는 실행할 수 없습니다.", "확인");
            return;
        }

        FacilityManager facilityManager = Object.FindFirstObjectByType<FacilityManager>(FindObjectsInactive.Include);
        if (facilityManager == null)
        {
            EditorUtility.DisplayDialog("2단계 포탑 세팅", "FacilityManager가 없습니다. 먼저 1단계 씬 세팅을 실행하세요.", "확인");
            return;
        }

        SetTurretMaterial(facilityManager);
        EditorSceneManager.MarkSceneDirty(facilityManager.gameObject.scene);
        AssetDatabase.SaveAssets();
        Debug.Log("[2단계 포탑 세팅] 완료. 씬 저장(Ctrl+S)을 잊지 마세요.", facilityManager);
    }

    static void SetTurretMaterial(FacilityManager facilityManager)
    {
        var so = new SerializedObject(facilityManager);
        so.FindProperty("turretSettings.projectileMaterial").objectReferenceValue = Mat("ChickenProjectile", new Color(1f, 0.85f, 0.1f));
        so.ApplyModifiedProperties();
    }

    static GameObject FindRoot(Scene scene, string name)
    {
        foreach (GameObject go in scene.GetRootGameObjects())
            if (go.name == name) return go;
        return null;
    }

    static LordHealth SetupLord(GameObject lord, SalesShop shop)
    {
        LordHealth health = lord.GetComponent<LordHealth>();
        if (health == null) health = Undo.AddComponent<LordHealth>(lord);
        SetRefs(health, true, ("salesShop", shop), ("movement", lord.GetComponent<LordMovement>()));

        LordShotgun shotgun = lord.GetComponent<LordShotgun>();
        if (shotgun == null) shotgun = Undo.AddComponent<LordShotgun>(lord);
        SetRefs(shotgun, true, ("health", health), ("projectileMaterial", Mat("ChickenProjectile", new Color(1f, 0.85f, 0.1f))));
        return health;
    }

    static Transform CreateSpawnPoint(string name, Transform root, Vector3 position, Material mat)
    {
        Transform t = new GameObject(name).transform;
        t.SetParent(root, false);
        t.localPosition = position;
        Stage0SceneSetup.CreateBox("Marker", t, new Vector3(0f, PlateY, 0f),
            new Vector3(SpawnMarkerSize, PlateThickness, SpawnMarkerSize), mat, false);
        return t;
    }

    static void IgnoreFromNavMesh(GameObject go)
    {
        NavMeshModifier modifier = go.GetComponent<NavMeshModifier>();
        if (modifier == null) modifier = Undo.AddComponent<NavMeshModifier>(go);
        Undo.RecordObject(modifier, "NavMesh 제외");
        modifier.ignoreFromBuild = true;
        modifier.applyToChildren = true;
    }

    /// <summary>마약식물 밭은 굽기에서 빼고, 각 식물 자리를 NavMeshObstacle로 막는다 (수확해도 다시 자라는 자리).</summary>
    static void SetupDrugPlants(Transform field)
    {
        IgnoreFromNavMesh(field.gameObject);
        foreach (HarvestNode node in field.GetComponentsInChildren<HarvestNode>(true))
        {
            NavMeshObstacle obstacle = node.GetComponent<NavMeshObstacle>();
            if (obstacle == null) obstacle = Undo.AddComponent<NavMeshObstacle>(node.gameObject);
            Undo.RecordObject(obstacle, "마약식물 장애물");
            obstacle.shape = NavMeshObstacleShape.Capsule;
            obstacle.center = new Vector3(0f, PlantHeight * 0.5f, 0f);
            obstacle.radius = PlantRadius;
            obstacle.height = PlantHeight;
            obstacle.carving = true;
        }
    }

    static Light FindDirectionalLight(Scene scene)
    {
        foreach (GameObject go in scene.GetRootGameObjects())
            foreach (Light l in go.GetComponentsInChildren<Light>(false))
                if (l.type == LightType.Directional) return l;
        return null;
    }

    /// <summary>일반 경찰 데이터. 이미 있으면 그대로 써서 사용자가 바꾼 값을 유지한다.</summary>
    static PoliceData GetOrCreatePoliceData()
    {
        string path = $"{PoliceDataFolder}/NormalPolice.asset";
        PoliceData data = AssetDatabase.LoadAssetAtPath<PoliceData>(path);
        if (data != null) return data;

        Stage0SceneSetup.EnsureFolder(PoliceDataFolder);
        data = ScriptableObject.CreateInstance<PoliceData>();
        data.displayName = "일반 경찰";
        data.material = Mat("Police", new Color(0.15f, 0.3f, 0.9f));
        AssetDatabase.CreateAsset(data, path);
        return data;
    }

    static Material Mat(string name, Color color) => Stage0SceneSetup.GetOrCreateMaterial(name, color, MaterialFolder);

    static void SetRefs(Object target, params (string prop, Object value)[] refs) => SetRefs(target, false, refs);

    static void SetRefs(Object target, bool withUndo, params (string prop, Object value)[] refs)
    {
        var so = new SerializedObject(target);
        foreach (var (prop, value) in refs)
            so.FindProperty(prop).objectReferenceValue = value;
        if (withUndo) so.ApplyModifiedProperties();
        else so.ApplyModifiedPropertiesWithoutUndo();
    }
}
