using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 메뉴: 영주키우기 > Main 씬으로 게임 로직 이관
/// Dev 씬의 게임 로직(Stage0 · Stage1 · Stage2 · 게임 카메라)을 맵 아트가 있는 Main 씬으로 옮긴다.
/// - Main의 기존 루트(아트 그룹)는 ArtRoot 아래로 묶고, 게임 로직 크기에 맞게 줄인다.
///   판매점 아트(house)가 원점(로직의 판매점 자리)에 오도록 맞춘다. 이후 크기·위치는 ArtRoot Transform에서 조절한다.
/// - 아트의 카메라는 끄고, 아트 Point/Spot Light의 range는 같은 비율로 줄인다.
/// - 테스트 맵(바닥 · 벽 · 구역 판)은 렌더러만 끄고 콜라이더는 남긴다. 아트에 콜라이더가 없어서
///   사장이 서 있을 바닥과 경찰 NavMesh 굽기에 쓴다.
/// - 로직 판매점 큐브는 렌더러만 끈다 (아트 house가 보이도록). 콜라이더는 경찰 공격 거리 계산에 쓴다.
/// - Dev 씬 파일은 바꾸지 않는다 (추가로 열었다가 저장하지 않고 닫는다). Main은 직접 저장(Ctrl+S)한다.
/// </summary>
public static class MainSceneMigration
{
    const string MainPath = "Assets/Scenes/Main.unity";
    const string DevPath = "Assets/Scenes/Dev.unity";
    const string ArtRootName = "ArtRoot";

    // 아트 맵은 약 1/80 단위로 만들어져 있다 (판매점→창고 거리, 판매점→밭 거리가 Dev 배치와 맞는 비율)
    const float ArtScale = 0.012f;
    const string ShopArtName = "house";
    const string GroundArtName = "ground";

    static readonly string[] RequiredLogicRoots = { "Stage0", "Stage1", "Stage2" };
    const string GameCameraName = "Main Camera";

    [MenuItem("영주키우기/Main 씬으로 게임 로직 이관")]
    static void Migrate()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("게임 로직 이관", "플레이 중에는 실행할 수 없습니다.", "확인");
            return;
        }
        if (!EditorUtility.DisplayDialog("게임 로직 이관",
                "Dev 씬의 Stage0 · Stage1 · Stage2와 게임 카메라를 Main 씬으로 옮깁니다.\n" +
                "Main의 아트는 ArtRoot 아래로 묶고 크기를 줄입니다.\n\n" +
                "Dev 씬 파일은 바뀌지 않습니다. 실행 전에 git 커밋을 권장합니다.", "진행", "취소"))
            return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        Scene main = EditorSceneManager.OpenScene(MainPath, OpenSceneMode.Single);
        if (FindRoot(main, "Stage1") != null || FindRoot(main, ArtRootName) != null)
        {
            EditorUtility.DisplayDialog("게임 로직 이관", "Main 씬에 이미 Stage1 또는 ArtRoot가 있습니다. 이관이 끝난 씬으로 보고 멈춥니다.", "확인");
            return;
        }

        Scene dev = EditorSceneManager.OpenScene(DevPath, OpenSceneMode.Additive);
        var missing = new List<string>();
        foreach (string n in RequiredLogicRoots)
            if (FindRoot(dev, n) == null) missing.Add(n);
        if (missing.Count > 0)
        {
            EditorSceneManager.CloseScene(dev, true);
            EditorUtility.DisplayDialog("게임 로직 이관", $"Dev 씬에 {string.Join(", ", missing)}가 없습니다. 멈춥니다.", "확인");
            return;
        }

        // 1. 아트를 ArtRoot로 묶고 줄인다
        GameObject[] artRoots = main.GetRootGameObjects();
        var art = new GameObject(ArtRootName);
        SceneManager.MoveGameObjectToScene(art, main);
        foreach (GameObject go in artRoots) go.transform.SetParent(art.transform, true);

        Transform shopArt = FindDeep(art.transform, ShopArtName);
        Transform groundArt = FindDeep(art.transform, GroundArtName);
        Vector3 anchor = shopArt != null ? shopArt.position : Vector3.zero;
        float groundY = groundArt != null ? groundArt.position.y : 0f;
        if (shopArt == null) Debug.LogWarning($"[이관] 아트에서 '{ShopArtName}'을 찾지 못해 원점 기준으로 줄였습니다. ArtRoot 위치를 직접 맞춰 주세요.");

        art.transform.localScale = Vector3.one * ArtScale;
        art.transform.position = new Vector3(-anchor.x * ArtScale, -groundY * ArtScale, -anchor.z * ArtScale);

        int lights = 0, cameras = 0;
        foreach (Light l in art.GetComponentsInChildren<Light>(true))
        {
            if (l.type == LightType.Directional) continue;
            l.range *= ArtScale;
            lights++;
        }
        foreach (Camera c in art.GetComponentsInChildren<Camera>(true))
        {
            c.gameObject.SetActive(false);
            cameras++;
        }

        // 2. 게임 로직을 옮긴다
        foreach (string n in RequiredLogicRoots) SceneManager.MoveGameObjectToScene(FindRoot(dev, n), main);
        GameObject gameCamera = FindRoot(dev, GameCameraName);
        if (gameCamera != null) SceneManager.MoveGameObjectToScene(gameCamera, main);
        else Debug.LogWarning("[이관] Dev 씬에 게임 카메라(Main Camera)가 없습니다. 카메라를 직접 확인해 주세요.");

        // 3. 테스트 맵 · 판매점 큐브는 보이지 않게 (콜라이더는 남김)
        Transform stage0 = FindRoot(main, "Stage0").transform;
        int hidden = HideRenderers(stage0.Find("Map")) + HideRenderers(stage0.Find("Shop"));

        EditorSceneManager.CloseScene(dev, true);
        SceneManager.SetActiveScene(main);
        EditorSceneManager.MarkSceneDirty(main);
        Selection.activeGameObject = art;

        Debug.Log($"[이관] 완료. 아트 축소 {ArtScale} (기준: {(shopArt != null ? ShopArtName : "원점")}), 렌더러 숨김 {hidden}개, " +
                  $"아트 라이트 range 조정 {lights}개, 아트 카메라 끔 {cameras}개. 확인 후 Main 씬을 저장(Ctrl+S)하세요.\n" +
                  "다음: 창고 · 제조실 · 마약식물 밭 · 양계장 · 경찰 스폰 자리를 아트 위치로 옮기고, Main에서는 0·1·2단계 씬 세팅 메뉴를 실행하지 마세요.");
    }

    static int HideRenderers(Transform root)
    {
        if (root == null) return 0;
        int count = 0;
        foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true))
        {
            if (!r.enabled) continue;
            r.enabled = false;
            count++;
        }
        return count;
    }

    static GameObject FindRoot(Scene scene, string name)
    {
        foreach (GameObject go in scene.GetRootGameObjects())
            if (go.name == name) return go;
        return null;
    }

    static Transform FindDeep(Transform root, string name)
    {
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            if (t.name == name) return t;
        return null;
    }
}
