using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 메뉴: 영주키우기 > 1단계 씬 세팅
/// 0단계 씬 세팅이 된 씬에 대나무 · 업그레이드 칸 · 시설 매니저를 배치하고, 영주에 수집/운반 컴포넌트를 붙인다.
/// - 생성물은 "Stage1" 루트 아래. 다시 실행하면 Stage1만 지우고 새로 만든다.
/// - 영주 컴포넌트는 이미 있으면 그대로 쓴다.
/// 0단계 메뉴를 다시 실행하면 영주가 새로 만들어지므로 이 메뉴도 다시 실행해야 한다.
/// </summary>
public static class Stage1SceneSetup
{
    public const string GeneratedRootName = "Stage1";
    const string MaterialFolder = "Assets/_Game/Materials/Stage1";
    const string FacilityDataFolder = "Assets/_Game/Data/Facilities";

    // 임시값. 생성 후 Inspector/Transform에서 바로 바꿔도 된다.
    const int BambooColumns = 2;
    const int BambooRows = 5;
    const float BambooSpacing = 3f;
    const float BambooDiameter = 0.6f;
    const float BambooHeight = 3f;
    const float CellPlateThickness = 0.05f;
    static readonly Vector2 CellSize = new Vector2(3f, 3f);
    static readonly Vector3 StackAnchorLocal = new Vector3(0f, 0.8f, -0.7f);

    struct CellDef
    {
        public string name;
        public Vector3 position;
        public int amount;
        public FacilityType facility;
    }

    static readonly CellDef[] Cells =
    {
        new CellDef { name = "Cell1_Hut", position = new Vector3(-5f, 0f, -3f), amount = 10, facility = FacilityType.Hut },
        new CellDef { name = "Cell2_Watchtower", position = new Vector3(5f, 0f, -3f), amount = 15, facility = FacilityType.Watchtower },
        new CellDef { name = "Cell3_Storage", position = new Vector3(0f, 0f, 5f), amount = 20, facility = FacilityType.Storage },
    };

    [MenuItem("영주키우기/1단계 씬 세팅")]
    static void Setup()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("1단계 씬 세팅", "플레이 중에는 실행할 수 없습니다.", "확인");
            return;
        }

        Scene scene = SceneManager.GetActiveScene();
        GameObject stage0 = FindRoot(scene, "Stage0");
        Transform lordTf = stage0 != null ? stage0.transform.Find("Lord") : null;
        Transform bambooZone = stage0 != null ? stage0.transform.Find("Map/Zones/Zone_Bamboo") : null;
        if (lordTf == null || bambooZone == null)
        {
            EditorUtility.DisplayDialog("1단계 씬 세팅", "Stage0/Lord 또는 Stage0/Map/Zones/Zone_Bamboo가 없습니다.\n먼저 '영주키우기 > 0단계 씬 세팅'을 실행하세요.", "확인");
            return;
        }

        Undo.SetCurrentGroupName("영주키우기 1단계 씬 세팅");
        int undoGroup = Undo.GetCurrentGroup();

        GameObject old;
        while ((old = FindRoot(scene, GeneratedRootName)) != null)
            Undo.DestroyObjectImmediate(old);

        WoodCarrier carrier = SetupLord(lordTf.gameObject);

        Transform root = new GameObject(GeneratedRootName).transform;

        // 시설 매니저
        Transform facilities = new GameObject("Facilities").transform;
        facilities.SetParent(root, false);
        FacilityManager facilityManager = facilities.gameObject.AddComponent<FacilityManager>();
        SetRefs(facilityManager, ("container", facilities), ("lord", lordTf.GetComponent<CharacterController>()));

        BuildBamboo(root, bambooZone);
        BuildCells(root, carrier, facilityManager);

        Undo.RegisterCreatedObjectUndo(root.gameObject, "Stage1 생성");

        // 디버그 HUD에 목재 보유량 연결
        DebugStateHud hud = stage0.GetComponentInChildren<DebugStateHud>(true);
        if (hud != null) SetRefs(hud, true, ("woodCarrier", carrier));

        Undo.CollapseUndoOperations(undoGroup);
        EditorSceneManager.MarkSceneDirty(scene);
        AssetDatabase.SaveAssets();

        Debug.Log("[1단계 씬 세팅] 완료. 씬 저장(Ctrl+S)을 잊지 마세요.");
    }

    static GameObject FindRoot(Scene scene, string name)
    {
        foreach (GameObject go in scene.GetRootGameObjects())
            if (go.name == name) return go;
        return null;
    }

    static WoodCarrier SetupLord(GameObject lord)
    {
        Transform anchor = lord.transform.Find("StackAnchor");
        if (anchor == null)
        {
            anchor = new GameObject("StackAnchor").transform;
            anchor.SetParent(lord.transform, false);
            anchor.localPosition = StackAnchorLocal;
            Undo.RegisterCreatedObjectUndo(anchor.gameObject, "StackAnchor 생성");
        }

        WoodCarrier carrier = lord.GetComponent<WoodCarrier>();
        if (carrier == null) carrier = Undo.AddComponent<WoodCarrier>(lord);
        if (lord.GetComponent<LordGatherer>() == null) Undo.AddComponent<LordGatherer>(lord);

        Material woodMat = Stage0SceneSetup.GetOrCreateMaterial("Wood", new Color(0.75f, 0.55f, 0.3f), MaterialFolder);
        SetRefs(carrier, true, ("stackAnchor", anchor), ("itemMaterial", woodMat));
        return carrier;
    }

    static void BuildBamboo(Transform root, Transform zone)
    {
        Transform parent = new GameObject("Bamboo").transform;
        parent.SetParent(root, false);
        Vector3 center = new Vector3(zone.position.x, 0f, zone.position.z);
        parent.position = center;

        Material mat = Stage0SceneSetup.GetOrCreateMaterial("Bamboo", new Color(0.35f, 0.75f, 0.3f), MaterialFolder);

        int i = 0;
        for (int r = 0; r < BambooRows; r++)
        {
            for (int c = 0; c < BambooColumns; c++)
            {
                float x = (c - (BambooColumns - 1) * 0.5f) * BambooSpacing;
                float z = (r - (BambooRows - 1) * 0.5f) * BambooSpacing;

                GameObject node = new GameObject($"Bamboo_{i++:00}");
                node.transform.SetParent(parent, false);
                node.transform.localPosition = new Vector3(x, 0f, z);

                // 기본 원기둥: 높이 2, 피벗 가운데. 콜라이더(캡슐)는 그대로 둔다.
                GameObject visual = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                visual.name = "Visual";
                visual.transform.SetParent(node.transform, false);
                visual.transform.localScale = new Vector3(BambooDiameter, BambooHeight * 0.5f, BambooDiameter);
                visual.transform.localPosition = new Vector3(0f, BambooHeight * 0.5f, 0f);
                visual.GetComponent<Renderer>().sharedMaterial = mat;

                BambooNode bamboo = node.AddComponent<BambooNode>();
                SetRefs(bamboo, ("visual", visual.transform));
            }
        }
    }

    static void BuildCells(Transform root, WoodCarrier carrier, FacilityManager facilityManager)
    {
        Transform parent = new GameObject("UpgradeCells").transform;
        parent.SetParent(root, false);

        Material plateMat = Stage0SceneSetup.GetOrCreateMaterial("UpgradeCell", new Color(0.95f, 0.85f, 0.4f), MaterialFolder);

        UpgradeCell[] cells = new UpgradeCell[Cells.Length];
        for (int i = 0; i < Cells.Length; i++)
        {
            CellDef def = Cells[i];
            GameObject go = new GameObject(def.name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = def.position;

            GameObject plate = Stage0SceneSetup.CreateBox("Plate", go.transform, new Vector3(0f, 0.02f + CellPlateThickness * 0.5f, 0f),
                new Vector3(CellSize.x, CellPlateThickness, CellSize.y), plateMat, false);

            UpgradeCell cell = go.AddComponent<UpgradeCell>();
            var so = new SerializedObject(cell);
            so.FindProperty("requiredAmount").intValue = def.amount;
            so.FindProperty("resultFacility").objectReferenceValue = GetOrCreateFacility(def.facility);
            so.FindProperty("openOnStart").boolValue = i == 0;
            so.FindProperty("areaSize").vector2Value = CellSize;
            so.FindProperty("carrier").objectReferenceValue = carrier;
            so.FindProperty("facilityManager").objectReferenceValue = facilityManager;
            so.FindProperty("visual").objectReferenceValue = plate;
            so.ApplyModifiedPropertiesWithoutUndo();
            cells[i] = cell;
        }

        for (int i = 0; i < cells.Length - 1; i++)
            SetRefs(cells[i], ("nextCell", cells[i + 1]));
    }

    /// <summary>시설 데이터 에셋. 이미 있으면 그대로 써서 사용자가 바꾼 값을 유지한다.</summary>
    static FacilityData GetOrCreateFacility(FacilityType type)
    {
        string path = $"{FacilityDataFolder}/{type}.asset";
        FacilityData data = AssetDatabase.LoadAssetAtPath<FacilityData>(path);
        if (data != null) return data;

        Stage0SceneSetup.EnsureFolder(FacilityDataFolder);
        data = ScriptableObject.CreateInstance<FacilityData>();
        data.type = type;
        switch (type)
        {
            case FacilityType.Hut:
                data.displayName = "오두막";
                data.size = new Vector3(3f, 2f, 3f);
                data.material = Stage0SceneSetup.GetOrCreateMaterial("Facility_Hut", new Color(0.55f, 0.35f, 0.2f), MaterialFolder);
                break;
            case FacilityType.Watchtower:
                data.displayName = "망루";
                data.size = new Vector3(2f, 5f, 2f);
                data.material = Stage0SceneSetup.GetOrCreateMaterial("Facility_Watchtower", new Color(0.45f, 0.55f, 0.65f), MaterialFolder);
                break;
            case FacilityType.Storage:
                data.displayName = "창고";
                data.size = new Vector3(4f, 3f, 3f);
                data.material = Stage0SceneSetup.GetOrCreateMaterial("Facility_Storage", new Color(0.8f, 0.65f, 0.35f), MaterialFolder);
                break;
        }
        AssetDatabase.CreateAsset(data, path);
        return data;
    }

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
