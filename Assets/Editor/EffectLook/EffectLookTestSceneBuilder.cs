using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// [역할] 메뉴 "SuHan/Setup EffectLook Test": 진열장 테스트 씬(Assets/Scenes/DevTest/EffectLookTest.unity)을 새로 만든다.
///        실제 바닥 재질 3줄(던전 돌 · 얼음 · 나무) 위에 범위 표시 모양 5종(원·부채꼴·도넛·사각·삼각)을 놓고, 맵 테마 볼륨 1~6 을 바꿔 본다.
/// [이유] 범위 표시 겉모습·맵별 진홍을 한 화면에서 반복해 보며 맞추려고. 메뉴 한 번으로 언제든 다시 만듦(작업 규칙 5장).
/// [근거] 이펙트 밝기·색 맞추기 명세 3.7(시안 s6_layout.png). 테마 프로필은 셰이더 통일의 Theme_<씬>.asset.
///        세 번째 줄 "탑 바닥"은 나무 바닥으로 바꿈 — 탑 바닥 재질을 조사하지 못해서(계획 보충). 기 모으기(B·N)·이펙트(E) 자리는 부분 4에서 더함.
/// </summary>
public static class EffectLookTestSceneBuilder
{
    private const string ScenePath = "Assets/Scenes/DevTest/EffectLookTest.unity";
    private const string Pack = "Assets/DownloadAssets/Fantastic Dungeon Pack/materials/";
    private static readonly (string label, string material, float z)[] Floors =
    {
        ("던전 돌", Pack + "M_MOD_Floor_01_v3.mat", 8f),
        ("얼음", "Assets/DownloadAssets/BK/PureNature_Glacier/Textures/Surfaces/Materials/Icelake.mat", 0f),
        ("나무", Pack + "M_wood_planks_dungeon_01.mat", -8f),
    };
    // 1~6 순서(명세 3.7, 셰이더 통일 진열장과 같음)
    private static readonly (string label, string scene)[] Themes =
    {
        ("로비", "LobbyScene"), ("Thema1", "Thema1Scene"), ("Thema2", "Thema2Scene"), ("탑", "TowerScene"), ("보스 러시", "BossRushScene"), ("메인", "MainScene"),
    };
    // (이름, 프리팹, Transform 크기) — 프리팹은 크기 1 기준이라 localScale 로 실제 크기를 줌(기존 코드와 같은 방식)
    private static readonly (string name, string prefab, Vector3 scale, float yaw)[] Shapes =
    {
        ("원 지름 5", "TG_Circle", new Vector3(5f, 5f, 5f), 0f),
        ("부채꼴 60° 반지름 4", "TG_Sector", new Vector3(4f, 4f, 4f), 180f),
        ("도넛 12 · 안전 4 (축소)", "TG_Donut", new Vector3(6f, 6f, 6f), 0f),
        ("사각 폭 2 · 길이 6", "TG_Rect", new Vector3(2f, 1f, 6f), 180f),
        ("삼각 길이 6", "TG_Triangle", new Vector3(3f, 1f, 6f), 180f),
    };
    private const float Spacing = 7f;

    [MenuItem("SuHan/Setup EffectLook Test")]
    public static void Build()
    {
        if (EditorApplication.isPlaying) return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        if (AssetDatabase.LoadAssetAtPath<GameObject>(EffectLookPrefabTool.PrefabPath("TG_Circle")) == null)
        {
            Debug.LogError("[EffectLookTest] 범위 표시 프리팹이 없음 — 메뉴 SuHan/EffectLook/1 을 먼저 실행");
            return;
        }
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var telegraphs = new List<Telegraph>();
        var labels = new List<(Transform, string)>();
        float x0 = -(Shapes.Length - 1) * Spacing * 0.5f;

        // 바닥 3줄(2m 칸 사각판) + 각 줄에 모양 5종
        var floorRoot = new GameObject("Floors").transform;
        var showRoot = new GameObject("Telegraphs").transform;
        foreach (var f in Floors)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(f.material);
            if (mat == null) Debug.LogWarning($"[EffectLookTest] 바닥 재질 없음: {f.material}");
            for (int x = -18; x < 18; x += 2)
                for (int z = -3; z < 4; z += 2)
                {
                    var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
                    Object.DestroyImmediate(q.GetComponent<Collider>());
                    q.name = f.label;
                    q.transform.SetParent(floorRoot);
                    q.transform.SetPositionAndRotation(new Vector3(x + 1, 0, f.z + z), Quaternion.Euler(90, 0, 0));
                    q.transform.localScale = new Vector3(2, 2, 1);
                    if (mat != null) q.GetComponent<MeshRenderer>().sharedMaterial = mat;
                }
            for (int i = 0; i < Shapes.Length; i++)
            {
                var s = Shapes[i];
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(EffectLookPrefabTool.PrefabPath(s.prefab));
                var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                go.name = $"[{f.label}] {s.name}";
                go.transform.SetParent(showRoot);
                // 사각·삼각·부채꼴은 보스 쪽 기준점이 카메라 반대쪽(뒤)에 오도록 180° 돌려 앞으로 펼침
                bool fromBack = s.yaw != 0f;
                go.transform.SetPositionAndRotation(new Vector3(x0 + i * Spacing, 0f, f.z + (fromBack ? 3f : 0f)), Quaternion.Euler(0f, s.yaw, 0f));
                go.transform.localScale = s.scale;
                var tg = go.GetComponent<Telegraph>();
                tg.Fit();
                telegraphs.Add(tg);
                if (f.z == Floors[0].z) labels.Add((go.transform, s.name));
            }
        }

        // 해: 바닥 재질이 보이게(범위 표시는 빛을 안 받음)
        var sun = new GameObject("Directional Light").AddComponent<Light>();
        sun.type = LightType.Directional; sun.intensity = 1f; sun.shadows = LightShadows.Soft;
        sun.transform.rotation = Quaternion.Euler(50, -30, 0);

        // 카메라: 게임과 같은 51.6°·FOV 60, 세 줄이 다 보이게 높이·거리만 늘림
        var cam = new GameObject("Main Camera") { tag = "MainCamera" };
        var camComp = cam.AddComponent<Camera>();
        camComp.fieldOfView = 60f;
        cam.AddComponent<AudioListener>();
        cam.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = true;
        cam.transform.SetPositionAndRotation(new Vector3(0f, 24f, -16f), Quaternion.Euler(51.6f, 0f, 0f));

        // 전역 볼륨(맵 테마 프로필, 1~6 키로 바꿈)
        var vol = new GameObject("Global Volume").AddComponent<Volume>();
        vol.isGlobal = true;
        var profiles = Themes.Select(t => AssetDatabase.LoadAssetAtPath<VolumeProfile>(ShaderLookVolumeTool.ThemePath(t.scene))).ToArray();
        vol.sharedProfile = profiles[1];

        var show = new GameObject("EffectLook Showroom").AddComponent<EffectLookShowroom>();
        show.sceneVolume = vol;
        show.themeProfiles = profiles;
        show.themeNames = Themes.Select(t => t.label).ToArray();
        show.themeScenes = Themes.Select(t => t.scene).ToArray();
        show.telegraphs = telegraphs.ToArray();
        show.labelTargets = labels.Select(l => l.Item1).ToArray();
        show.labelNames = labels.Select(l => l.Item2).ToArray();

        EffectLookPrefabTool.EnsureFolder("Assets/Scenes/DevTest");
        EditorSceneManager.SaveScene(scene, ScenePath);
        int missing = profiles.Count(p => p == null);
        Debug.Log($"[EffectLookTest] 진열장 만듦: {ScenePath} — 바닥 {Floors.Length}줄 × 모양 {Shapes.Length}종 = 범위 표시 {telegraphs.Count}개, 테마 프로필 {profiles.Length - missing}/{profiles.Length}");
    }
}
