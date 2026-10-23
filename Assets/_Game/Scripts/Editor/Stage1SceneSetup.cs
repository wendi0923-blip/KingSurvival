using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 메뉴: 영주키우기 > 1단계 씬 세팅
/// 0단계 씬 세팅이 된 씬에 창고 · 대나무 · 사냥터 · 업그레이드 칸 · 시설 매니저를 배치하고, 영주에 등짐/수집/사냥 컴포넌트를 붙인다.
/// - 생성물은 "Stage1" 루트 아래. 다시 실행하면 Stage1만 지우고 새로 만든다.
/// - 영주 컴포넌트는 이미 있으면 그대로 쓴다. 빠진(Missing) 스크립트는 지운다.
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
    const float PlateThickness = 0.05f;
    const float PlateY = 0.02f + PlateThickness * 0.5f; // 0단계 구역 바닥 위
    static readonly Vector2 CellSize = new Vector2(3f, 3f);
    static readonly Vector3 StackAnchorBamboo = new Vector3(-0.2f, 0.8f, -0.7f);
    static readonly Vector3 StackAnchorMeat = new Vector3(0.2f, 0.8f, -0.7f);

    static readonly Vector3 StorehousePosition = new Vector3(6f, 0f, 6f);
    static readonly Vector3 StorehouseSize = new Vector3(4f, 3f, 3f);
    static readonly Vector3 DepositAreaOffset = new Vector3(0f, 0f, -3f);

    static readonly Vector3 HuntingPosition = new Vector3(18f, 0f, 18f);
    static readonly Vector2 HuntingSize = new Vector2(12f, 12f);

    struct CellDef
    {
        public string name;
        public Vector3 position;
        public int amount;
        public FacilityType? facility;
        public int storageBonus;
    }

    static readonly CellDef[] Cells =
    {
        new CellDef { name = "Cell1_Hut", position = new Vector3(-5f, 0f, -3f), amount = 10, facility = FacilityType.Hut },
        new CellDef { name = "Cell2_Watchtower", position = new Vector3(5f, 0f, -3f), amount = 15, facility = FacilityType.Watchtower },
        new CellDef { name = "Cell3_StorageExpand", position = new Vector3(0f, 0f, 5f), amount = 20, storageBonus = 100 },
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

        Backpack backpack = SetupLord(lordTf.gameObject);

        Transform root = new GameObject(GeneratedRootName).transform;

        // 시설 매니저
        Transform facilities = new GameObject("Facilities").transform;
        facilities.SetParent(root, false);
        FacilityManager facilityManager = facilities.gameObject.AddComponent<FacilityManager>();
        SetRefs(facilityManager, ("container", facilities), ("lord", lordTf.GetComponent<CharacterController>()));

        Storehouse storehouse = BuildStorehouse(root, backpack);
        BuildBamboo(root, bambooZone);
        BuildHuntingGround(root);
        BuildCells(root, backpack, storehouse, facilityManager);

        Undo.RegisterCreatedObjectUndo(root.gameObject, "Stage1 생성");

        SetRefs(backpack, true, ("storehouse", storehouse));

        DebugStateHud hud = stage0.GetComponentInChildren<DebugStateHud>(true);
        if (hud != null) SetRefs(hud, true, ("backpack", backpack), ("storehouse", storehouse));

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

    static Backpack SetupLord(GameObject lord)
    {
        Undo.RegisterCompleteObjectUndo(lord, "Missing 스크립트 제거");
        GameObjectUtility.RemoveMonoBehavioursWithMissingScript(lord);

        // 이전 버전의 단일 쌓기 위치 제거
        Transform oldAnchor = lord.transform.Find("StackAnchor");
        if (oldAnchor != null) Undo.DestroyObjectImmediate(oldAnchor.gameObject);

        Transform bambooAnchor = GetOrCreateChild(lord.transform, "StackAnchor_Bamboo", StackAnchorBamboo);
        Transform meatAnchor = GetOrCreateChild(lord.transform, "StackAnchor_Meat", StackAnchorMeat);

        Backpack backpack = lord.GetComponent<Backpack>();
        if (backpack == null) backpack = Undo.AddComponent<Backpack>(lord);
        if (lord.GetComponent<LordGatherer>() == null) Undo.AddComponent<LordGatherer>(lord);
        if (lord.GetComponent<LordHunter>() == null) Undo.AddComponent<LordHunter>(lord);

        Material bambooMat = Mat("Item_Bamboo", new Color(0.55f, 0.75f, 0.3f));
        Material meatMat = Mat("Item_Meat", new Color(0.75f, 0.3f, 0.3f));

        var so = new SerializedObject(backpack);
        SerializedProperty slots = so.FindProperty("slots");
        slots.arraySize = 2;
        SetSlot(slots.GetArrayElementAtIndex(0), ResourceType.Bamboo, bambooAnchor, bambooMat);
        SetSlot(slots.GetArrayElementAtIndex(1), ResourceType.Meat, meatAnchor, meatMat);
        so.ApplyModifiedProperties();
        return backpack;
    }

    static void SetSlot(SerializedProperty slot, ResourceType type, Transform anchor, Material mat)
    {
        slot.FindPropertyRelative("resource").enumValueIndex = (int)type;
        slot.FindPropertyRelative("anchor").objectReferenceValue = anchor;
        slot.FindPropertyRelative("itemMaterial").objectReferenceValue = mat;
    }

    static Transform GetOrCreateChild(Transform parent, string name, Vector3 localPos)
    {
        Transform t = parent.Find(name);
        if (t != null) return t;

        t = new GameObject(name).transform;
        t.SetParent(parent, false);
        t.localPosition = localPos;
        Undo.RegisterCreatedObjectUndo(t.gameObject, $"{name} 생성");
        return t;
    }

    static Storehouse BuildStorehouse(Transform root, Backpack backpack)
    {
        GameObject go = new GameObject("Storehouse");
        go.transform.SetParent(root, false);
        go.transform.localPosition = StorehousePosition;

        Stage0SceneSetup.CreateBox("Building", go.transform, new Vector3(0f, StorehouseSize.y * 0.5f, 0f), StorehouseSize,
            Mat("Storehouse", new Color(0.8f, 0.65f, 0.35f)), true);

        Transform area = new GameObject("DepositArea").transform;
        area.SetParent(go.transform, false);
        area.localPosition = DepositAreaOffset;
        Stage0SceneSetup.CreateBox("Plate", area, new Vector3(0f, PlateY, 0f), new Vector3(CellSize.x, PlateThickness, CellSize.y),
            Mat("StorehouseDeposit", new Color(0.4f, 0.75f, 0.85f)), false);

        Storehouse storehouse = go.AddComponent<Storehouse>();
        var so = new SerializedObject(storehouse);
        so.FindProperty("depositArea").objectReferenceValue = area;
        so.FindProperty("depositAreaSize").vector2Value = CellSize;
        so.FindProperty("backpack").objectReferenceValue = backpack;
        so.FindProperty("labelHeight").floatValue = StorehouseSize.y + 0.8f;
        so.ApplyModifiedPropertiesWithoutUndo();
        return storehouse;
    }

    static void BuildBamboo(Transform root, Transform zone)
    {
        Transform parent = new GameObject("Bamboo").transform;
        parent.SetParent(root, false);
        parent.position = new Vector3(zone.position.x, 0f, zone.position.z);

        Material mat = Mat("Bamboo", new Color(0.35f, 0.75f, 0.3f));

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

                HarvestNode harvest = node.AddComponent<HarvestNode>();
                SetRefs(harvest, ("visual", visual.transform));
            }
        }
    }

    static void BuildHuntingGround(Transform root)
    {
        GameObject go = new GameObject("HuntingGround");
        go.transform.SetParent(root, false);
        go.transform.localPosition = HuntingPosition;

        Stage0SceneSetup.CreateBox("Zone_Hunting", go.transform, new Vector3(0f, 0.01f, 0f), new Vector3(HuntingSize.x, 0.02f, HuntingSize.y),
            Mat("Zone_Hunting", new Color(0.55f, 0.5f, 0.3f)), false);

        HuntingGround ground = go.AddComponent<HuntingGround>();
        var so = new SerializedObject(ground);
        so.FindProperty("areaSize").vector2Value = HuntingSize;
        so.FindProperty("deerMaterial").objectReferenceValue = Mat("Deer", new Color(0.6f, 0.4f, 0.22f));
        so.FindProperty("meatMaterial").objectReferenceValue = Mat("MeatPile", new Color(0.75f, 0.3f, 0.3f));
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void BuildCells(Transform root, Backpack backpack, Storehouse storehouse, FacilityManager facilityManager)
    {
        Transform parent = new GameObject("UpgradeCells").transform;
        parent.SetParent(root, false);

        Material plateMat = Mat("UpgradeCell", new Color(0.95f, 0.85f, 0.4f));

        UpgradeCell[] cells = new UpgradeCell[Cells.Length];
        for (int i = 0; i < Cells.Length; i++)
        {
            CellDef def = Cells[i];
            GameObject go = new GameObject(def.name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = def.position;

            GameObject plate = Stage0SceneSetup.CreateBox("Plate", go.transform, new Vector3(0f, PlateY, 0f),
                new Vector3(CellSize.x, PlateThickness, CellSize.y), plateMat, false);

            UpgradeCell cell = go.AddComponent<UpgradeCell>();
            var so = new SerializedObject(cell);
            so.FindProperty("requiredAmount").intValue = def.amount;
            so.FindProperty("resultFacility").objectReferenceValue = def.facility.HasValue ? GetOrCreateFacility(def.facility.Value) : null;
            so.FindProperty("storageCapacityBonus").intValue = def.storageBonus;
            so.FindProperty("openOnStart").boolValue = i == 0;
            so.FindProperty("areaSize").vector2Value = CellSize;
            so.FindProperty("backpack").objectReferenceValue = backpack;
            so.FindProperty("storehouse").objectReferenceValue = storehouse;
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
                data.material = Mat("Facility_Hut", new Color(0.55f, 0.35f, 0.2f));
                break;
            case FacilityType.Watchtower:
                data.displayName = "망루";
                data.size = new Vector3(2f, 5f, 2f);
                data.material = Mat("Facility_Watchtower", new Color(0.45f, 0.55f, 0.65f));
                break;
            case FacilityType.Storage:
                data.displayName = "창고";
                data.size = StorehouseSize;
                data.material = Mat("Storehouse", new Color(0.8f, 0.65f, 0.35f));
                break;
        }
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
