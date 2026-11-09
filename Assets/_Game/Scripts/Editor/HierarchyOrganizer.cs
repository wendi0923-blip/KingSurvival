using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 메뉴: 영주키우기 > 히어라키 정리
/// Main 씬(아트 맵)의 루트 오브젝트를 구역별 빈 부모 아래로 묶는다.
/// - 부모는 원점, 회전 0, 스케일 1. 옮겨도 월드 위치·회전·스케일은 그대로다.
/// - 그룹이 이미 있으면 그대로 쓰므로 다시 실행해도 중복으로 생기지 않는다.
/// - 아래 규칙에 없는 루트 오브젝트는 Props로 간다.
/// 한 번의 Ctrl+Z로 전체를 되돌릴 수 있다.
/// </summary>
public static class HierarchyOrganizer
{
    const string TargetSceneName = "Main";
    const string FallbackGroup = "Props";

    struct GroupRule
    {
        public string group;
        public string[] names;    // 정확히 같은 이름
        public string[] prefixes; // 이 문자열로 시작하는 이름
    }

    // 위에서부터 먼저 맞는 그룹으로 간다. 그룹은 이 순서대로 히어라키에 놓인다.
    static readonly GroupRule[] Rules =
    {
        new GroupRule { group = "Camera·Light", names = new[] { "Main Camera", "Directional Light", "Point Light" } },
        new GroupRule { group = "Map", names = new[] { "ground", "SM_Generic_Ground_Hill_02", "SM_Gen_Env_Cloud_Ring_01" } },
        new GroupRule { group = "Field_마약식물", names = new[] { "farm" } },
        new GroupRule { group = "Chicken_양계장", names = new[] { "chicken" }, prefixes = new[] { "SM_Prop_Chicken_Coop_01" } },
        new GroupRule
        {
            group = "Shop",
            names = new[]
            {
                "house", "SM_Prop_Table_02", "Chicken_Bucket", "Chicken_Bucket (1)", "Chicken_Bucket (2)", "Chicken_Bucket (3)",
                "SM_Bld_ProduceStand_01 (1)", "SM_Prop_SeedPacket_02", "SM_Prop_Rubbish_Pile_03", "SM_Prop_Stop_Sign_01",
            },
        },
        new GroupRule
        {
            group = "Kitchen",
            names = new[]
            {
                "SM_Gen_Prop_Table_01", "SM_Gen_Prop_Sack_Stack_02", "SM_Gen_Prop_Aircon_Roof_02", "SM_Gen_Prop_Aircon_Roof_03",
                "Chicken_Bucket (4)", "Chicken_Bucket (5)", "Chicken_Bucket (6)", "Chicken_Bucket (7)", "Chicken_Bucket (8)",
            },
            prefixes = new[] { "SM_Bld_Base_Floor_", "SM_Gen_Prop_Food_Meat_02" },
        },
        new GroupRule { group = "Storage", prefixes = new[] { "SM_Gen_Prop_Barrel_Wood_" } },
        new GroupRule { group = FallbackGroup },
    };

    [MenuItem("영주키우기/히어라키 정리")]
    static void Organize()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("히어라키 정리", "플레이 중에는 실행할 수 없습니다.", "확인");
            return;
        }

        Scene scene = SceneManager.GetActiveScene();
        if (FindRoot(scene, "ArtRoot") != null)
        {
            // 게임 로직 이관 후에는 루트가 ArtRoot · Stage0~2라서, 이 메뉴가 로직까지 Props로 묶어 버린다
            EditorUtility.DisplayDialog("히어라키 정리", "게임 로직 이관이 끝난 씬(ArtRoot 있음)에서는 실행하지 않습니다.", "확인");
            return;
        }
        if (scene.name != TargetSceneName &&
            !EditorUtility.DisplayDialog("히어라키 정리", $"현재 씬은 '{scene.name}'입니다. (정리 규칙은 {TargetSceneName} 씬 기준)\n규칙에 없는 루트는 전부 {FallbackGroup}로 갑니다. 그래도 진행할까요?", "진행", "취소"))
            return;

        Undo.SetCurrentGroupName("히어라키 정리");
        int undoGroup = Undo.GetCurrentGroup();

        var groupNames = new HashSet<string>();
        foreach (GroupRule rule in Rules) groupNames.Add(rule.group);

        // 그룹이 아닌 루트만 옮긴다 (그룹 생성 전에 목록을 먼저 뽑아 둔다)
        var targets = new List<GameObject>();
        foreach (GameObject go in scene.GetRootGameObjects())
            if (!groupNames.Contains(go.name)) targets.Add(go);

        var groups = new Dictionary<string, Transform>();
        int moved = 0;
        foreach (GameObject go in targets)
        {
            string groupName = FindGroup(go.name);
            if (!groups.TryGetValue(groupName, out Transform group))
            {
                group = GetOrCreateGroup(scene, groupName);
                groups[groupName] = group;
            }
            Undo.SetTransformParent(go.transform, group, "히어라키 정리");
            moved++;
        }

        // 그룹 순서를 규칙 순서로 맞춘다
        int index = 0;
        foreach (GroupRule rule in Rules)
        {
            GameObject group = FindRoot(scene, rule.group);
            if (group == null) continue;
            Undo.SetSiblingIndex(group.transform, index++, "그룹 순서");
        }

        Undo.CollapseUndoOperations(undoGroup);
        EditorSceneManager.MarkSceneDirty(scene);

        Debug.Log($"[히어라키 정리] 루트 오브젝트 {moved}개를 그룹 아래로 옮겼습니다. 씬 저장(Ctrl+S)을 잊지 마세요.");
    }

    static string FindGroup(string objectName)
    {
        foreach (GroupRule rule in Rules)
        {
            if (rule.names != null)
                foreach (string n in rule.names)
                    if (objectName == n) return rule.group;
            if (rule.prefixes != null)
                foreach (string p in rule.prefixes)
                    if (objectName.StartsWith(p)) return rule.group;
        }
        return FallbackGroup;
    }

    static Transform GetOrCreateGroup(Scene scene, string name)
    {
        GameObject go = FindRoot(scene, name);
        if (go != null)
        {
            // 이미 있는 그룹은 건드리지 않는다. 옮기면 안에 든 오브젝트까지 같이 움직인다.
            Transform t = go.transform;
            if (t.position != Vector3.zero || t.rotation != Quaternion.identity || t.localScale != Vector3.one)
                Debug.LogWarning($"[히어라키 정리] '{name}' 그룹이 원점·스케일 1이 아닙니다. 새로 넣는 오브젝트의 월드 위치는 유지됩니다.", go);
            return t;
        }

        go = new GameObject(name);
        SceneManager.MoveGameObjectToScene(go, scene);
        Undo.RegisterCreatedObjectUndo(go, $"{name} 생성");
        return go.transform;
    }

    static GameObject FindRoot(Scene scene, string name)
    {
        foreach (GameObject go in scene.GetRootGameObjects())
            if (go.name == name) return go;
        return null;
    }
}
