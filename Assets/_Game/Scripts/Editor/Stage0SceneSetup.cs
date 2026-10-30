using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 메뉴: 영주키우기 > 0단계 씬 세팅
/// 열린 씬에 0단계 테스트 맵/영주/카메라/게임 상태를 배치한다.
/// - 생성물은 모두 "Stage0" 루트 아래에 둔다. 다시 실행하면 Stage0만 지우고 새로 만든다.
/// - 기존 루트 오브젝트(카메라·라이트 제외)는 "ArtMap_Disabled" 아래로 묶고 비활성화한다. 삭제하지 않는다.
/// 한 번의 Ctrl+Z로 전체를 되돌릴 수 있다.
/// </summary>
public static class Stage0SceneSetup
{
    const string GeneratedRootName = "Stage0";
    const string ArtGroupName = "ArtMap_Disabled";
    const string MaterialFolder = "Assets/_Game/Materials/Stage0";

    // 임시값. 생성 후에는 각 오브젝트 Transform을 Inspector에서 바로 바꿔도 된다.
    const float MapSize = 60f;
    const float WallHeight = 4f;
    const float WallThickness = 1f;
    const float CastleSize = 4f;
    const float LordSpawnGap = 4f; // 성 남쪽 면에서 떨어진 칸 수
    const float ZoneThickness = 0.02f;

    [MenuItem("영주키우기/0단계 씬 세팅")]
    static void Setup()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("0단계 씬 세팅", "플레이 중에는 실행할 수 없습니다.", "확인");
            return;
        }

        Scene scene = SceneManager.GetActiveScene();
        if (scene.name != "Dev" &&
            !EditorUtility.DisplayDialog("0단계 씬 세팅", $"현재 씬은 '{scene.name}'입니다. (작업 씬: Dev)\n그래도 진행할까요?", "진행", "취소"))
            return;

        Undo.SetCurrentGroupName("영주키우기 0단계 씬 세팅");
        int undoGroup = Undo.GetCurrentGroup();

        RemoveOldGenerated(scene);
        int movedCount = DisableArtMap(scene);

        Transform root = new GameObject(GeneratedRootName).transform;

        // 게임 상태 + 디버그 표시
        GameObject systems = new GameObject("GameSystems");
        systems.transform.SetParent(root, false);
        systems.AddComponent<GameStateManager>();
        systems.AddComponent<DebugStateHud>();

        BuildMap(root);

        // 성
        CreateBox("Castle", root, new Vector3(0f, CastleSize * 0.5f, 0f), Vector3.one * CastleSize,
            GetOrCreateMaterial("Castle", new Color(0.6f, 0.6f, 0.65f)), true);

        // 영주 시작 위치: 성 남쪽 4칸 앞
        GameObject spawn = new GameObject("LordSpawn");
        spawn.transform.SetParent(root, false);
        spawn.transform.localPosition = new Vector3(0f, 0f, -(CastleSize * 0.5f + LordSpawnGap));

        GameObject lord = BuildLord(root, spawn.transform);

        if (!HasDirectionalLight(scene)) BuildLight(root);

        Undo.RegisterCreatedObjectUndo(root.gameObject, "Stage0 생성");

        SetupCamera(scene, lord.transform);

        Undo.CollapseUndoOperations(undoGroup);
        EditorSceneManager.MarkSceneDirty(scene);
        Selection.activeGameObject = lord;

        Debug.Log($"[0단계 씬 세팅] 완료. 아트맵으로 묶은 루트 오브젝트 {movedCount}개 → '{ArtGroupName}' (비활성). 씬 저장(Ctrl+S)을 잊지 마세요.");
    }

    static void RemoveOldGenerated(Scene scene)
    {
        foreach (GameObject go in scene.GetRootGameObjects())
        {
            if (go.name == GeneratedRootName)
                Undo.DestroyObjectImmediate(go);
        }
    }

    /// <summary>카메라·라이트·Stage0를 뺀 루트 오브젝트를 ArtMap_Disabled 아래로 옮기고 비활성화한다.</summary>
    static int DisableArtMap(Scene scene)
    {
        GameObject group = null;
        var targets = new List<GameObject>();

        foreach (GameObject go in scene.GetRootGameObjects())
        {
            if (go.name == ArtGroupName)
            {
                if (group == null) group = go;
                continue;
            }
            if (go.name == GeneratedRootName || go.name == Stage1SceneSetup.GeneratedRootName || go.name == Stage2SceneSetup.GeneratedRootName) continue;
            if (go.GetComponent<Camera>() != null || go.GetComponent<Light>() != null) continue;
            targets.Add(go);
        }

        if (targets.Count > 0 && group == null)
        {
            group = new GameObject(ArtGroupName);
            Undo.RegisterCreatedObjectUndo(group, "ArtMap_Disabled 생성");
        }

        foreach (GameObject go in targets)
            Undo.SetTransformParent(go.transform, group.transform, "아트맵 묶기");

        if (group != null && group.activeSelf)
        {
            Undo.RecordObject(group, "아트맵 비활성화");
            group.SetActive(false);
        }

        return targets.Count;
    }

    static void BuildMap(Transform root)
    {
        Transform map = new GameObject("Map").transform;
        map.SetParent(root, false);

        float half = MapSize * 0.5f;

        // 바닥: 윗면이 y=0
        CreateBox("Ground", map, new Vector3(0f, -0.5f, 0f), new Vector3(MapSize, 1f, MapSize),
            GetOrCreateMaterial("Ground", new Color(0.45f, 0.58f, 0.35f)), true);

        // 구역 (바닥 색만, 콜라이더 없음). 배치는 임시.
        Transform zones = new GameObject("Zones").transform;
        zones.SetParent(map, false);
        CreateZone("Zone_Village", zones, new Vector3(0f, 0f, 0f), new Vector2(16f, 16f),
            GetOrCreateMaterial("Zone_Village", new Color(0.78f, 0.68f, 0.48f)));
        CreateZone("Zone_Bamboo", zones, new Vector3(-20f, 0f, 0f), new Vector2(12f, 20f),
            GetOrCreateMaterial("Zone_Bamboo", new Color(0.18f, 0.42f, 0.2f)));
        CreateZone("Zone_EnemySpawn", zones, new Vector3(half - 3f, 0f, 0f), new Vector2(6f, 20f),
            GetOrCreateMaterial("Zone_EnemySpawn", new Color(0.62f, 0.25f, 0.25f)));

        // 보이지 않는 벽
        Transform walls = new GameObject("Walls").transform;
        walls.SetParent(map, false);
        float offset = half + WallThickness * 0.5f;
        float y = WallHeight * 0.5f;
        CreateWall("Wall_North", walls, new Vector3(0f, y, offset), new Vector3(MapSize + WallThickness * 2f, WallHeight, WallThickness));
        CreateWall("Wall_South", walls, new Vector3(0f, y, -offset), new Vector3(MapSize + WallThickness * 2f, WallHeight, WallThickness));
        CreateWall("Wall_East", walls, new Vector3(offset, y, 0f), new Vector3(WallThickness, WallHeight, MapSize));
        CreateWall("Wall_West", walls, new Vector3(-offset, y, 0f), new Vector3(WallThickness, WallHeight, MapSize));
    }

    static GameObject BuildLord(Transform root, Transform spawn)
    {
        GameObject lord = new GameObject("Lord");
        lord.transform.SetParent(root, false);
        lord.transform.localPosition = spawn.localPosition;

        CharacterController cc = lord.AddComponent<CharacterController>();
        cc.height = 2f;
        cc.radius = 0.5f;
        cc.center = new Vector3(0f, 1f, 0f);

        LordMovement movement = lord.AddComponent<LordMovement>();
        var so = new SerializedObject(movement);
        so.FindProperty("spawnPoint").objectReferenceValue = spawn;
        so.ApplyModifiedPropertiesWithoutUndo();

        // 겉모습 (나중에 에셋으로 교체)
        Transform visual = new GameObject("Visual").transform;
        visual.SetParent(lord.transform, false);

        GameObject body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        body.name = "Body";
        body.transform.SetParent(visual, false);
        body.transform.localPosition = new Vector3(0f, 1f, 0f);
        Object.DestroyImmediate(body.GetComponent<Collider>());
        body.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial("Lord", new Color(0.2f, 0.35f, 0.8f));

        // 앞쪽 표시
        CreateBox("Nose", visual, new Vector3(0f, 1.5f, 0.5f), new Vector3(0.3f, 0.3f, 0.4f),
            GetOrCreateMaterial("Lord_Nose", new Color(0.95f, 0.8f, 0.2f)), false);

        return lord;
    }

    static void BuildLight(Transform root)
    {
        GameObject go = new GameObject("Directional Light");
        go.transform.SetParent(root, false);
        go.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
        Light light = go.AddComponent<Light>();
        light.type = LightType.Directional;
        light.shadows = LightShadows.Soft;
    }

    static bool HasDirectionalLight(Scene scene)
    {
        foreach (GameObject go in scene.GetRootGameObjects())
        {
            Light light = go.GetComponent<Light>();
            if (light != null && light.type == LightType.Directional && go.activeInHierarchy) return true;
        }
        return false;
    }

    /// <summary>루트의 Main Camera(없으면 첫 루트 카메라, 그것도 없으면 새로 생성)에 쿼터뷰를 붙인다.</summary>
    static void SetupCamera(Scene scene, Transform target)
    {
        Camera cam = null;
        foreach (GameObject go in scene.GetRootGameObjects())
        {
            Camera c = go.GetComponent<Camera>();
            if (c == null) continue;
            if (go.CompareTag("MainCamera")) { cam = c; break; }
            if (cam == null) cam = c;
        }

        if (cam == null)
        {
            GameObject go = new GameObject("Main Camera");
            go.tag = "MainCamera";
            cam = go.AddComponent<Camera>();
            go.AddComponent<AudioListener>();
            Undo.RegisterCreatedObjectUndo(go, "Main Camera 생성");
        }

        QuarterViewCamera qv = cam.GetComponent<QuarterViewCamera>();
        if (qv == null) qv = Undo.AddComponent<QuarterViewCamera>(cam.gameObject);

        var so = new SerializedObject(qv);
        so.FindProperty("target").objectReferenceValue = target;
        so.ApplyModifiedProperties();

        Undo.RecordObject(cam.transform, "카메라 위치");
        qv.SnapToTarget();
    }

    internal static GameObject CreateBox(string name, Transform parent, Vector3 localPos, Vector3 scale, Material mat, bool keepCollider)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = scale;
        if (!keepCollider) Object.DestroyImmediate(go.GetComponent<Collider>());
        go.GetComponent<Renderer>().sharedMaterial = mat;
        return go;
    }

    static void CreateZone(string name, Transform parent, Vector3 center, Vector2 size, Material mat)
    {
        CreateBox(name, parent, center + Vector3.up * (ZoneThickness * 0.5f), new Vector3(size.x, ZoneThickness, size.y), mat, false);
    }

    static void CreateWall(string name, Transform parent, Vector3 localPos, Vector3 size)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.AddComponent<BoxCollider>().size = size;
    }

    /// <summary>임시 머티리얼 에셋. 이미 있으면 그대로 써서 사용자가 바꾼 색을 유지한다.</summary>
    internal static Material GetOrCreateMaterial(string name, Color color, string folder = MaterialFolder)
    {
        string path = $"{folder}/{name}.mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat != null) return mat;

        EnsureFolder(folder);
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        mat = new Material(shader);
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
        else mat.color = color;
        AssetDatabase.CreateAsset(mat, path);
        return mat;
    }

    internal static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(path));
    }
}
