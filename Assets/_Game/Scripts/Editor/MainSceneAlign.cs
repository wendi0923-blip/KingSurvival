using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 메뉴: 영주키우기 > Main 로직 위치를 아트에 맞추기
/// 게임 로직 이관(MainSceneMigration) 후, 로직 오브젝트를 아트 건물 위치로 옮긴다.
/// - 판매점: 아트 빨간 헛간(SM_Bld_Barn_03)이 로직 판매점 자리에 오도록 ArtRoot를 평행 이동한다.
/// - 마약식물 밭 → 온실(SM_Bld_Greenhouse_01), 양계장 → 양계장 마당(CH_deco), 창고 → 창고 마당(Storage 그룹).
///   각 로직 묶음의 겉모습 중심이 아트 중심(평면 x·z)에 오도록 옮긴다. 높이는 그대로다.
/// - 창고 로직 건물 큐브는 렌더러만 끈다 (콜라이더는 남김). 넣기 영역 판은 보인다.
/// - 제조실, 업그레이드 칸, 손님 길, 경찰 스폰 자리는 판매점 기준 위치 그대로 둔다.
/// 다시 실행해도 같은 자리로 맞춘다. Ctrl+Z 한 번으로 되돌린다.
/// </summary>
public static class MainSceneAlign
{
    const string ArtRootName = "ArtRoot";

    struct Target
    {
        public string logicPath; // Stage1 아래 경로
        public string artName;   // ArtRoot 안 이름
        public string label;
    }

    static readonly Target[] Targets =
    {
        new Target { logicPath = "Stage1/DrugPlantField", artName = "SM_Bld_Greenhouse_01", label = "마약식물 밭 → 온실" },
        new Target { logicPath = "Stage1/Coop", artName = "CH_deco", label = "양계장 → 양계장 마당" },
        new Target { logicPath = "Stage1/Storehouse", artName = "Storage", label = "창고 → 창고 마당" },
    };

    [MenuItem("영주키우기/Main 로직 위치를 아트에 맞추기")]
    static void Align()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("위치 맞추기", "플레이 중에는 실행할 수 없습니다.", "확인");
            return;
        }

        Scene scene = SceneManager.GetActiveScene();
        GameObject art = FindRoot(scene, ArtRootName);
        GameObject stage0 = FindRoot(scene, "Stage0");
        if (art == null || stage0 == null || FindRoot(scene, "Stage1") == null)
        {
            EditorUtility.DisplayDialog("위치 맞추기", "ArtRoot · Stage0 · Stage1이 있는 씬(게임 로직 이관 후 Main)에서 실행하세요.", "확인");
            return;
        }

        Undo.SetCurrentGroupName("Main 로직 위치 맞추기");
        int undoGroup = Undo.GetCurrentGroup();
        var report = new List<string>();

        // 1. 판매점: 아트 헛간 중심을 로직 판매점 자리로
        Transform shop = stage0.transform.Find("Shop");
        Transform barn = FindDeep(art.transform, "SM_Bld_Barn_03");
        if (shop != null && barn != null && TryBounds(barn, out Bounds barnBounds))
        {
            Vector3 delta = Flat(shop.position - barnBounds.center);
            Undo.RecordObject(art.transform, "ArtRoot 이동");
            art.transform.position += delta;
            report.Add($"판매점 → 헛간: ArtRoot {Fmt(delta)} 이동");
        }
        else report.Add("판매점: Stage0/Shop 또는 아트 SM_Bld_Barn_03을 찾지 못해 건너뜀");

        // 2. 로직 묶음을 아트 중심으로
        foreach (Target t in Targets)
        {
            Transform logic = FindPath(scene, t.logicPath);
            Transform artTarget = FindDeep(art.transform, t.artName);
            if (logic == null || artTarget == null || !TryBounds(artTarget, out Bounds artBounds))
            {
                report.Add($"{t.label}: {t.logicPath} 또는 아트 {t.artName}을 찾지 못해 건너뜀");
                continue;
            }

            Vector3 current = TryBounds(logic, out Bounds logicBounds) ? logicBounds.center : logic.position;
            Vector3 delta = Flat(artBounds.center - current);
            Undo.RecordObject(logic, t.label);
            logic.position += delta;
            report.Add($"{t.label}: {Fmt(delta)} 이동 → {Fmt(logic.position)}");
        }

        // 3. 창고 로직 건물은 아트가 대신 보이도록 렌더러만 끈다
        Transform storeBuilding = FindPath(scene, "Stage1/Storehouse/Building");
        if (storeBuilding != null)
            foreach (Renderer r in storeBuilding.GetComponentsInChildren<Renderer>(true))
            {
                Undo.RecordObject(r, "창고 건물 숨김");
                r.enabled = false;
            }

        Undo.CollapseUndoOperations(undoGroup);
        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log("[위치 맞추기]\n- " + string.Join("\n- ", report) +
                  "\n제조실 · 업그레이드 칸 · 손님 길 · 경찰 스폰 자리는 그대로입니다. 확인 후 Ctrl+S로 저장하세요.");
    }

    static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
    static string Fmt(Vector3 v) => $"({v.x:0.0}, {v.z:0.0})";

    static bool TryBounds(Transform root, out Bounds bounds)
    {
        bounds = default;
        bool found = false;
        foreach (Renderer r in root.GetComponentsInChildren<Renderer>())
        {
            if (!r.enabled) continue;
            if (!found) { bounds = r.bounds; found = true; }
            else bounds.Encapsulate(r.bounds);
        }
        return found;
    }

    static GameObject FindRoot(Scene scene, string name)
    {
        foreach (GameObject go in scene.GetRootGameObjects())
            if (go.name == name) return go;
        return null;
    }

    static Transform FindPath(Scene scene, string path)
    {
        int slash = path.IndexOf('/');
        GameObject root = FindRoot(scene, slash < 0 ? path : path.Substring(0, slash));
        if (root == null) return null;
        return slash < 0 ? root.transform : root.transform.Find(path.Substring(slash + 1));
    }

    static Transform FindDeep(Transform root, string name)
    {
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            if (t.name == name) return t;
        return null;
    }
}
