using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 메뉴: 영주키우기 > 1단계 씬 세팅 (마약왕치킨샷 1단계 개편)
/// 0단계 씬 세팅이 된 씬에 창고 · 제조실 · 판매점(판매 영역, 손님 길) · 판매 게이지 · 마약식물 밭 · 양계장 · 골드 칸 · 시설 매니저를 배치하고,
/// 영주에 등짐(마약식물/닭고기/치킨)/소지금/수집/사냥 컴포넌트를 붙인다.
/// - 생성물은 "Stage1" 루트 아래. 다시 실행하면 Stage1만 지우고 새로 만든다.
/// - Stage0의 성(Castle) 큐브는 판매점(Shop)으로 이름과 머티리얼만 바꾼다.
/// - 영주 컴포넌트는 이미 있으면 그대로 쓴다. 빠진(Missing) 스크립트는 지운다.
/// 0단계 메뉴를 다시 실행하면 영주가 새로 만들어지므로 이 메뉴도 다시 실행해야 한다.
/// </summary>
public static class Stage1SceneSetup
{
    public const string GeneratedRootName = "Stage1";
    const string MaterialFolder = "Assets/_Game/Materials/Stage1";
    const string FacilityDataFolder = "Assets/_Game/Data/Facilities";

    // 임시값. 생성 후 Inspector/Transform에서 바로 바꿔도 된다.
    const int PlantColumns = 2;
    const int PlantRows = 5;
    const float PlantSpacing = 3f;
    const float PlantDiameter = 0.6f;
    const float PlantHeight = 3f;
    const float PlateThickness = 0.05f;
    const float PlateY = 0.02f + PlateThickness * 0.5f; // 0단계 구역 바닥 위
    const float ShopHeight = 4f; // 0단계 성 큐브 크기
    static readonly Vector2 CellSize = new Vector2(3f, 3f);
    static readonly Vector3 StackAnchorDrugPlant = new Vector3(-0.4f, 0.8f, -0.7f);
    static readonly Vector3 StackAnchorChickenMeat = new Vector3(0f, 0.8f, -0.7f);
    static readonly Vector3 StackAnchorChicken = new Vector3(0.4f, 0.8f, -0.7f);

    static readonly Vector3 StorehousePosition = new Vector3(6f, 0f, 6f);
    static readonly Vector3 StorehouseSize = new Vector3(4f, 3f, 3f);
    static readonly Vector3 DepositAreaOffset = new Vector3(0f, 0f, -3f);

    static readonly Vector3 KitchenPosition = new Vector3(-6f, 0f, 6f);
    static readonly Vector3 KitchenSize = new Vector3(4f, 3f, 3f);
    static readonly Vector3 CraftAreaOffset = new Vector3(0f, 0f, -3f);

    static readonly Vector3 SellAreaPosition = new Vector3(0f, 0f, -4f);
    static readonly Vector3 CustomerEntrance = new Vector3(2.5f, 0f, -27f);
    static readonly Vector3 CustomerStop = new Vector3(2.5f, 0f, -6.5f);
    const float CustomerPathWidth = 2f;

    static readonly Vector3 CoopPosition = new Vector3(18f, 0f, 18f);
    static readonly Vector2 CoopSize = new Vector2(12f, 12f);

    struct CellDef
    {
        public string name;
        public Vector3 position;
        public int gold;
        public FacilityType? facility;
        public int storageBonus;
        public bool kitchenUpgrade;
    }

    static readonly CellDef[] Cells =
    {
        new CellDef { name = "Cell1_ScarecrowTurret", position = new Vector3(-5f, 0f, -3f), gold = 100, facility = FacilityType.ScarecrowTurret },
        new CellDef { name = "Cell2_StorageExpand", position = new Vector3(5f, 0f, -3f), gold = 150, storageBonus = 100 },
        new CellDef { name = "Cell3_KitchenUpgrade", position = new Vector3(0f, 0f, 5f), gold = 200, kitchenUpgrade = true },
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
        Transform plantZone = stage0 != null ? stage0.transform.Find("Map/Zones/Zone_Bamboo") : null;
        Transform shopTf = stage0 != null ? (stage0.transform.Find("Shop") ?? stage0.transform.Find("Castle")) : null;
        if (lordTf == null || plantZone == null || shopTf == null)
        {
            EditorUtility.DisplayDialog("1단계 씬 세팅", "Stage0/Lord, Stage0/Castle(Shop) 또는 Stage0/Map/Zones/Zone_Bamboo가 없습니다.\n먼저 '영주키우기 > 0단계 씬 세팅'을 실행하세요.", "확인");
            return;
        }

        Undo.SetCurrentGroupName("영주키우기 1단계 씬 세팅");
        int undoGroup = Undo.GetCurrentGroup();

        GameObject old;
        while ((old = FindRoot(scene, GeneratedRootName)) != null)
            Undo.DestroyObjectImmediate(old);

        Backpack backpack = SetupLord(lordTf.gameObject, out Wallet wallet);
        SetupShopBuilding(shopTf.gameObject);

        Transform root = new GameObject(GeneratedRootName).transform;

        // 판매 게이지
        Transform systems = new GameObject("Systems").transform;
        systems.SetParent(root, false);
        SalesGauge salesGauge = systems.gameObject.AddComponent<SalesGauge>();

        // 시설 매니저
        Transform facilities = new GameObject("Facilities").transform;
        facilities.SetParent(root, false);
        FacilityManager facilityManager = facilities.gameObject.AddComponent<FacilityManager>();
        SetRefs(facilityManager, ("container", facilities), ("lord", lordTf.GetComponent<CharacterController>()));

        Storehouse storehouse = BuildStorehouse(root, backpack);
        Kitchen kitchen = BuildKitchen(root, backpack, storehouse);
        SalesShop shop = BuildSalesShop(root, shopTf.position, backpack, wallet, salesGauge);
        BuildCustomerPath(root, shop);
        BuildDrugPlants(root, plantZone);
        BuildCoop(root);
        BuildCells(root, backpack, wallet, storehouse, kitchen, facilityManager);

        Undo.RegisterCreatedObjectUndo(root.gameObject, "Stage1 생성");

        SetRefs(backpack, true, ("storehouse", storehouse));

        DebugStateHud hud = stage0.GetComponentInChildren<DebugStateHud>(true);
        if (hud != null) SetRefs(hud, true, ("backpack", backpack), ("storehouse", storehouse), ("wallet", wallet), ("salesGauge", salesGauge));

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

    static Backpack SetupLord(GameObject lord, out Wallet wallet)
    {
        Undo.RegisterCompleteObjectUndo(lord, "Missing 스크립트 제거");
        GameObjectUtility.RemoveMonoBehavioursWithMissingScript(lord);

        // 이전 버전의 쌓기 위치 제거
        foreach (string oldName in new[] { "StackAnchor", "StackAnchor_Bamboo", "StackAnchor_Meat" })
        {
            Transform oldAnchor = lord.transform.Find(oldName);
            if (oldAnchor != null) Undo.DestroyObjectImmediate(oldAnchor.gameObject);
        }

        Transform plantAnchor = GetOrCreateChild(lord.transform, "StackAnchor_DrugPlant", StackAnchorDrugPlant);
        Transform meatAnchor = GetOrCreateChild(lord.transform, "StackAnchor_ChickenMeat", StackAnchorChickenMeat);
        Transform chickenAnchor = GetOrCreateChild(lord.transform, "StackAnchor_Chicken", StackAnchorChicken);

        Backpack backpack = lord.GetComponent<Backpack>();
        if (backpack == null) backpack = Undo.AddComponent<Backpack>(lord);
        wallet = lord.GetComponent<Wallet>();
        if (wallet == null) wallet = Undo.AddComponent<Wallet>(lord);
        if (lord.GetComponent<LordGatherer>() == null) Undo.AddComponent<LordGatherer>(lord);
        if (lord.GetComponent<LordHunter>() == null) Undo.AddComponent<LordHunter>(lord);

        var so = new SerializedObject(backpack);
        SerializedProperty slots = so.FindProperty("slots");
        slots.arraySize = 3;
        SetSlot(slots.GetArrayElementAtIndex(0), ResourceType.DrugPlant, plantAnchor, Mat("Item_DrugPlant", new Color(0.6f, 0.95f, 0.2f)));
        SetSlot(slots.GetArrayElementAtIndex(1), ResourceType.ChickenMeat, meatAnchor, Mat("Item_ChickenMeat", new Color(0.95f, 0.65f, 0.6f)));
        SetSlot(slots.GetArrayElementAtIndex(2), ResourceType.Chicken, chickenAnchor, Mat("Item_Chicken", new Color(0.85f, 0.55f, 0.15f)));
        so.ApplyModifiedProperties();
        return backpack;
    }

    static void SetSlot(SerializedProperty slot, ResourceType type, Transform anchor, Material mat)
    {
        slot.FindPropertyRelative("resource").enumValueIndex = (int)type;
        slot.FindPropertyRelative("anchor").objectReferenceValue = anchor;
        slot.FindPropertyRelative("itemMaterial").objectReferenceValue = mat;
    }

    /// <summary>자식이 없으면 만들고, 있으면 위치를 지금 값으로 맞춘다.</summary>
    static Transform GetOrCreateChild(Transform parent, string name, Vector3 localPos)
    {
        Transform t = parent.Find(name);
        if (t == null)
        {
            t = new GameObject(name).transform;
            t.SetParent(parent, false);
            Undo.RegisterCreatedObjectUndo(t.gameObject, $"{name} 생성");
        }
        else
        {
            Undo.RecordObject(t, $"{name} 위치");
        }
        t.localPosition = localPos;
        return t;
    }

    /// <summary>0단계 성 큐브를 판매점으로 바꾼다 (이름·머티리얼만, 장애물 콜라이더는 그대로).</summary>
    static void SetupShopBuilding(GameObject building)
    {
        Undo.RecordObject(building, "판매점 이름");
        building.name = "Shop";
        Renderer r = building.GetComponent<Renderer>();
        if (r == null) return;
        Undo.RecordObject(r, "판매점 머티리얼");
        r.sharedMaterial = Mat("Shop", new Color(0.85f, 0.3f, 0.25f));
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

    static Kitchen BuildKitchen(Transform root, Backpack backpack, Storehouse storehouse)
    {
        GameObject go = new GameObject("Kitchen");
        go.transform.SetParent(root, false);
        go.transform.localPosition = KitchenPosition;

        Stage0SceneSetup.CreateBox("Building", go.transform, new Vector3(0f, KitchenSize.y * 0.5f, 0f), KitchenSize,
            Mat("Kitchen", new Color(0.55f, 0.6f, 0.7f)), true);

        Transform area = new GameObject("CraftArea").transform;
        area.SetParent(go.transform, false);
        area.localPosition = CraftAreaOffset;
        Stage0SceneSetup.CreateBox("Plate", area, new Vector3(0f, PlateY, 0f), new Vector3(CellSize.x, PlateThickness, CellSize.y),
            Mat("KitchenArea", new Color(0.95f, 0.6f, 0.25f)), false);

        Kitchen kitchen = go.AddComponent<Kitchen>();
        var so = new SerializedObject(kitchen);
        so.FindProperty("craftArea").objectReferenceValue = area;
        so.FindProperty("craftAreaSize").vector2Value = CellSize;
        so.FindProperty("backpack").objectReferenceValue = backpack;
        so.FindProperty("storehouse").objectReferenceValue = storehouse;
        so.FindProperty("labelHeight").floatValue = KitchenSize.y + 0.8f;
        so.ApplyModifiedPropertiesWithoutUndo();
        return kitchen;
    }

    static SalesShop BuildSalesShop(Transform root, Vector3 shopPosition, Backpack backpack, Wallet wallet, SalesGauge gauge)
    {
        GameObject go = new GameObject("SalesShop");
        go.transform.SetParent(root, false);
        go.transform.position = new Vector3(shopPosition.x, 0f, shopPosition.z);

        Transform area = new GameObject("SellArea").transform;
        area.SetParent(go.transform, false);
        area.localPosition = SellAreaPosition;
        Stage0SceneSetup.CreateBox("Plate", area, new Vector3(0f, PlateY, 0f), new Vector3(CellSize.x, PlateThickness, CellSize.y),
            Mat("SellArea", new Color(0.95f, 0.4f, 0.45f)), false);

        SalesShop shop = go.AddComponent<SalesShop>();
        var so = new SerializedObject(shop);
        so.FindProperty("sellArea").objectReferenceValue = area;
        so.FindProperty("sellAreaSize").vector2Value = CellSize;
        so.FindProperty("backpack").objectReferenceValue = backpack;
        so.FindProperty("wallet").objectReferenceValue = wallet;
        so.FindProperty("salesGauge").objectReferenceValue = gauge;
        so.FindProperty("labelHeight").floatValue = ShopHeight + 1f;
        so.ApplyModifiedPropertiesWithoutUndo();
        return shop;
    }

    static void BuildCustomerPath(Transform root, SalesShop shop)
    {
        GameObject go = new GameObject("CustomerPath");
        go.transform.SetParent(root, false);

        Transform entrance = new GameObject("Entrance").transform;
        entrance.SetParent(go.transform, false);
        entrance.localPosition = CustomerEntrance;
        Stage0SceneSetup.CreateBox("Marker", entrance, new Vector3(0f, PlateY + 0.01f, 0f), new Vector3(3f, PlateThickness, 3f),
            Mat("CustomerEntrance", new Color(0.6f, 0.4f, 0.8f)), false);

        Transform stop = new GameObject("StopPoint").transform;
        stop.SetParent(go.transform, false);
        stop.localPosition = CustomerStop;

        // 길 표시 (입구 → 마당 가장자리)
        float startZ = CustomerEntrance.z;
        float endZ = -8f;
        Stage0SceneSetup.CreateBox("Road", go.transform, new Vector3(CustomerEntrance.x, PlateY, (startZ + endZ) * 0.5f),
            new Vector3(CustomerPathWidth, PlateThickness, Mathf.Abs(endZ - startZ)), Mat("CustomerPath", new Color(0.75f, 0.7f, 0.55f)), false);

        CustomerSpawner spawner = go.AddComponent<CustomerSpawner>();
        var so = new SerializedObject(spawner);
        so.FindProperty("entrance").objectReferenceValue = entrance;
        so.FindProperty("stopPoint").objectReferenceValue = stop;
        so.FindProperty("customerMaterial").objectReferenceValue = Mat("Customer", new Color(0.55f, 0.35f, 0.75f));
        so.FindProperty("salesShop").objectReferenceValue = shop;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void BuildDrugPlants(Transform root, Transform zone)
    {
        Transform parent = new GameObject("DrugPlantField").transform;
        parent.SetParent(root, false);
        parent.position = new Vector3(zone.position.x, 0f, zone.position.z);

        Material mat = Mat("DrugPlant", new Color(0.6f, 0.95f, 0.2f));

        int i = 0;
        for (int r = 0; r < PlantRows; r++)
        {
            for (int c = 0; c < PlantColumns; c++)
            {
                float x = (c - (PlantColumns - 1) * 0.5f) * PlantSpacing;
                float z = (r - (PlantRows - 1) * 0.5f) * PlantSpacing;

                GameObject node = new GameObject($"DrugPlant_{i++:00}");
                node.transform.SetParent(parent, false);
                node.transform.localPosition = new Vector3(x, 0f, z);

                // 기본 원기둥: 높이 2, 피벗 가운데. 콜라이더(캡슐)는 그대로 둔다.
                GameObject visual = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                visual.name = "Visual";
                visual.transform.SetParent(node.transform, false);
                visual.transform.localScale = new Vector3(PlantDiameter, PlantHeight * 0.5f, PlantDiameter);
                visual.transform.localPosition = new Vector3(0f, PlantHeight * 0.5f, 0f);
                visual.GetComponent<Renderer>().sharedMaterial = mat;

                HarvestNode harvest = node.AddComponent<HarvestNode>();
                var so = new SerializedObject(harvest);
                so.FindProperty("resource").enumValueIndex = (int)ResourceType.DrugPlant;
                so.FindProperty("visual").objectReferenceValue = visual.transform;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }
    }

    static void BuildCoop(Transform root)
    {
        GameObject go = new GameObject("Coop");
        go.transform.SetParent(root, false);
        go.transform.localPosition = CoopPosition;

        Stage0SceneSetup.CreateBox("Zone_Coop", go.transform, new Vector3(0f, 0.01f, 0f), new Vector3(CoopSize.x, 0.02f, CoopSize.y),
            Mat("Zone_Coop", new Color(0.7f, 0.6f, 0.4f)), false);

        HuntingGround ground = go.AddComponent<HuntingGround>();
        var so = new SerializedObject(ground);
        so.FindProperty("areaSize").vector2Value = CoopSize;
        so.FindProperty("deerMaterial").objectReferenceValue = Mat("Hen", new Color(0.95f, 0.95f, 0.9f));
        so.FindProperty("meatMaterial").objectReferenceValue = Mat("ChickenMeatPile", new Color(0.95f, 0.65f, 0.6f));
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void BuildCells(Transform root, Backpack backpack, Wallet wallet, Storehouse storehouse, Kitchen kitchen, FacilityManager facilityManager)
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
            so.FindProperty("requiredAmount").intValue = def.gold;
            so.FindProperty("resultFacility").objectReferenceValue = def.facility.HasValue ? GetOrCreateFacility(def.facility.Value) : null;
            so.FindProperty("storageCapacityBonus").intValue = def.storageBonus;
            so.FindProperty("upgradeKitchen").boolValue = def.kitchenUpgrade;
            so.FindProperty("openOnStart").boolValue = i == 0;
            so.FindProperty("areaSize").vector2Value = CellSize;
            so.FindProperty("backpack").objectReferenceValue = backpack;
            so.FindProperty("wallet").objectReferenceValue = wallet;
            so.FindProperty("storehouse").objectReferenceValue = storehouse;
            so.FindProperty("kitchen").objectReferenceValue = kitchen;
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
            case FacilityType.ScarecrowTurret:
                data.displayName = "허수아비 포탑";
                data.size = new Vector3(1.5f, 3f, 1.5f);
                data.material = Mat("Facility_ScarecrowTurret", new Color(0.85f, 0.75f, 0.35f));
                break;
            default:
                data.displayName = type.ToString();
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
