using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// [역할] 메뉴 "SuHan/Setup ShaderLook Test": 진열장 테스트 씬(Assets/Scenes/DevTest/ShaderLookTest.unity)을 새로 만든다.
///        실제 프리팹을 꺼내 보이는 것만 남기고 두 줄(위 = 백업 재질 / 아래 = 새 재질)로 세운다.
/// [이유] 지금 ↔ 새를 한 화면에서 비교하고, 테마·조명을 바꿔 보며 값을 맞추려고(질문 6 C). 메뉴 한 번으로 언제든 다시 만듦(작업 규칙 5장).
/// [근거] 셰이더 통일 명세 L20, 3.6. 카메라는 Virtual Camera 프리팹 값(높이 14.03, 뒤 10.33, 51.6°, FOV 60).
/// </summary>
public static class ShaderLookTestSceneBuilder
{
    private const string ScenePath = "Assets/Scenes/DevTest/ShaderLookTest.unity";
    private const string DungeonPrefabs = "Assets/DownloadAssets/Fantastic Dungeon Pack/prefabs";

    // (이름, 프리팹 경로) — 캐릭터·적은 실제 게임 프리팹
    private static readonly (string name, string path)[] Characters =
    {
        ("플레이어", "Assets/Prefabs/Player/Player.prefab"),
        ("AI 기사", "Assets/Prefabs/AI/Knight.prefab"),
        ("AI 힐러", "Assets/Prefabs/AI/Healer.prefab"),
        ("늑대 졸개", "Assets/Prefabs/Enemy/Wolf Minion 1.prefab"),
        ("거미 졸개", "Assets/Prefabs/Enemy/Spider/SpiderMinion.prefab"),
        ("고양이", "Assets/Prefabs/Enemy/CatMinion.prefab"),
        ("늑대 보스", "Assets/Prefabs/Enemy/Thema1Boss.prefab"),
    };
    private const string DragonPrefab = "Assets/Prefabs/Enemy/Theam2/Thema2Boss.prefab";
    // 던전 소품은 재질 이름으로 그 재질을 쓰는 가장 단순한 프리팹을 찾음
    private static readonly (string name, string material)[] DungeonProps =
    {
        ("벽", "M_MOD_Wall_01_v3"), ("촛불", "M_PROP_candle_dungeon"), ("모닥불", "M_PROP_campfire_dungeon"),
        ("사슬", "M_PROP_chains_dungeon"), ("풀", "M_PROP_vegetation_dungeon"), ("금화", "M_PROP_goldpile_dungeon"),
    };
    private static readonly (string name, string path)[] GlacierProps =
    {
        ("빙산", "Assets/DownloadAssets/BK/PureNature_Glacier/Prefabs/Icebergs/Iceberg_5.prefab"),
        ("얼음 절벽", "Assets/DownloadAssets/BK/PureNature_Glacier/Prefabs/IceRifts/IceRift_1.prefab"),
    };
    private const string FloorMat = "Assets/DownloadAssets/Fantastic Dungeon Pack/materials/M_MOD_Floor_01_v3.mat";
    private const string IcelakeMat = "Assets/DownloadAssets/BK/PureNature_Glacier/Textures/Surfaces/Materials/Icelake.mat";
    // 1~6 순서(명세 3.6)
    private static readonly (string label, string scene)[] Themes =
    {
        ("로비", "LobbyScene"), ("Thema1", "Thema1Scene"), ("Thema2", "Thema2Scene"), ("탑", "TowerScene"), ("보스 러시", "BossRushScene"), ("메인", "MainScene"),
    };

    private const float OldRowZ = 4f, NewRowZ = -2f, Spacing = 3.2f;

    [MenuItem("SuHan/Setup ShaderLook Test")]
    public static void Build()
    {
        if (EditorApplication.isPlaying) return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        // 대응표는 새 씬을 만든 뒤에 읽는다: 씬을 바꾸면 Unity 가 지역 변수로만 잡은 에셋(대응표·재질)을 메모리에서 내려서(L23)
        var map = AssetDatabase.LoadAssetAtPath<ShaderLookMap>(ShaderLookMap.AssetPath);
        var toOld = new Dictionary<Material, Material>();
        if (map != null) foreach (var p in map.materials) if (p.current != null && p.backup != null) toOld[p.current] = p.backup;
        var labels = new List<(Transform, string)>();
        var oldRenderers = new List<Renderer>();

        // 바닥: 왼쪽 던전 바닥 · 오른쪽 얼음 호수 (2m 칸)
        var floor = new GameObject("Floor").transform;
        for (int x = -12; x < 14; x += 2)
            for (int z = -6; z < 10; z += 2)
            {
                var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
                Object.DestroyImmediate(q.GetComponent<Collider>());
                q.transform.SetParent(floor);
                q.transform.SetPositionAndRotation(new Vector3(x + 1, 0, z + 1), Quaternion.Euler(90, 0, 0));
                q.transform.localScale = new Vector3(2, 2, 1);
                q.GetComponent<MeshRenderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(x < 4 ? FloorMat : IcelakeMat);
            }

        // 두 줄 진열
        var items = new List<(string name, GameObject prefab, float scale)>();
        foreach (var c in Characters) items.Add((c.name, AssetDatabase.LoadAssetAtPath<GameObject>(c.path), 1f));
        foreach (var d in DungeonProps) items.Add((d.name, FindPrefabUsing(d.material), 1f));
        foreach (var g in GlacierProps) items.Add((g.name, AssetDatabase.LoadAssetAtPath<GameObject>(g.path), 0.25f));
        var root = new GameObject("Showcase").transform;
        float x0 = -(items.Count - 1) * Spacing * 0.5f;
        for (int i = 0; i < items.Count; i++)
        {
            var (name, prefab, scale) = items[i];
            if (prefab == null) { Debug.LogWarning($"[ShaderLookTest] 프리팹 없음: {name}"); continue; }
            for (int row = 0; row < 2; row++)
            {
                var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                go.name = (row == 0 ? "[지금] " : "[새] ") + name;
                go.transform.SetParent(root);
                go.transform.SetPositionAndRotation(new Vector3(x0 + i * Spacing, 0, row == 0 ? OldRowZ : NewRowZ), Quaternion.Euler(0, 180, 0));
                go.transform.localScale *= scale;
                StripToVisual(go);
                if (row == 0)
                    foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                    {
                        var mats = r.sharedMaterials;
                        for (int k = 0; k < mats.Length; k++) if (mats[k] != null && toOld.TryGetValue(mats[k], out var o)) mats[k] = o;
                        r.sharedMaterials = mats;
                        oldRenderers.Add(r);
                    }
                if (row == 1) labels.Add((go.transform, name));
            }
        }
        // 드래곤은 커서 오른쪽 뒤에 따로(한 마리 = 새 재질, F9 로 비교)
        var dragonPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(DragonPrefab);
        if (dragonPrefab != null)
        {
            var dragon = (GameObject)PrefabUtility.InstantiatePrefab(dragonPrefab, scene);
            PrefabUtility.UnpackPrefabInstance(dragon, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            dragon.name = "[새] 드래곤 (F9 로 지금)";
            dragon.transform.SetParent(root);
            dragon.transform.SetPositionAndRotation(new Vector3(x0 + items.Count * Spacing + 4f, 0, 6f), Quaternion.Euler(0, 210, 0));
            dragon.transform.localScale *= 0.5f;
            StripToVisual(dragon);
            labels.Add((dragon.transform, "드래곤"));
        }

        // 조명 세트 3개 (L 로 바꿈)
        var rigs = new[] { BuildRig("촛불 석실", 0.25f, new Color(0.75f, 0.8f, 1f), new Color(1f, 0.55f, 0.25f), 4),
                           BuildRig("어두운 숲", 0.15f, new Color(0.6f, 0.75f, 0.6f), new Color(1f, 0.6f, 0.3f), 2),
                           BuildRig("달빛 얼음", 0.9f, new Color(0.8f, 0.88f, 1f), Color.white, 0) };

        // 카메라: 게임 Virtual Camera 와 같은 높이·각도
        var cam = new GameObject("Main Camera") { tag = "MainCamera" };
        var camComp = cam.AddComponent<Camera>();
        camComp.fieldOfView = 60f;
        cam.AddComponent<AudioListener>();
        cam.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = true;
        // 진열 두 줄의 가운데(z ≈ 1)를 보도록 게임 오프셋(0, 14.03, -10.33)을 z 1 만큼 옮김
        cam.transform.SetPositionAndRotation(new Vector3(0, 14.03f, -9.33f), Quaternion.Euler(51.6f, 0, 0));

        // 전역 볼륨(테마 프로필)
        var volGo = new GameObject("Global Volume");
        var vol = volGo.AddComponent<Volume>();
        vol.isGlobal = true;
        var profiles = Themes.Select(t => AssetDatabase.LoadAssetAtPath<VolumeProfile>(ShaderLookVolumeTool.ThemePath(t.scene))).ToArray();
        vol.sharedProfile = profiles[0];

        // 진열장 조작
        var show = new GameObject("ShaderLook Showroom").AddComponent<ShaderLookShowroom>();
        show.sceneVolume = vol;
        show.themeProfiles = profiles;
        show.themeNames = Themes.Select(t => t.label).ToArray();
        show.themeScenePaths = Themes.Select(t => $"Assets/Scenes/{t.scene}.unity").ToArray();
        show.lightRigs = rigs;
        show.lightRigNames = rigs.Select(r => r.name).ToArray();
        show.oldRowRenderers = oldRenderers.ToArray();
        show.labelTargets = labels.Select(l => l.Item1).ToArray();
        show.labelNames = labels.Select(l => l.Item2).ToArray();
        show.converted = toOld.Count > 0;

        ShaderLookMaterialTool.EnsureFolder("Assets/Scenes/DevTest");
        EditorSceneManager.SaveScene(scene, ScenePath);
        Debug.Log($"[ShaderLookTest] 진열장 만듦: {ScenePath} — 진열 {items.Count}종 × 2줄 + 드래곤, 옛 재질 렌더러 {oldRenderers.Count}개, 교체 {(show.converted ? "후" : "전")}");
    }

    /// 보이는 데 필요한 것만 남김: Transform·렌더러·MeshFilter·Animator·HitFlashEffect·LODGroup
    private static void StripToVisual(GameObject go)
    {
        for (int pass = 0; pass < 4; pass++)   // RequireComponent 순서 때문에 몇 번 돌림
            foreach (var comp in go.GetComponentsInChildren<Component>(true))
            {
                if (comp == null || comp is Transform || comp is Renderer || comp is MeshFilter || comp is Animator ||
                    comp is HitFlashEffect || comp is LODGroup) continue;
                Object.DestroyImmediate(comp);
            }
        // 이펙트(파티클)는 비교 대상이 아니라 통째로 뺌(L1)
        foreach (var ps in go.GetComponentsInChildren<ParticleSystemRenderer>(true))
            if (ps != null && ps.gameObject != go) Object.DestroyImmediate(ps.gameObject);
    }

    /// 그 재질을 쓰는 던전 팩 프리팹 중 의존 파일이 가장 적은 것
    private static GameObject FindPrefabUsing(string materialName)
    {
        string best = null; int bestCount = int.MaxValue;
        foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { DungeonPrefabs }))
        {
            string p = AssetDatabase.GUIDToAssetPath(guid);
            var deps = AssetDatabase.GetDependencies(p, true);
            if (!deps.Any(d => d.EndsWith("/" + materialName + ".mat"))) continue;
            if (deps.Length < bestCount) { best = p; bestCount = deps.Length; }
        }
        return best != null ? AssetDatabase.LoadAssetAtPath<GameObject>(best) : null;
    }

    private static GameObject BuildRig(string name, float sunIntensity, Color sunColor, Color pointColor, int points)
    {
        var rig = new GameObject(name);
        var sun = new GameObject("Directional").AddComponent<Light>();
        sun.type = LightType.Directional; sun.intensity = sunIntensity; sun.color = sunColor; sun.shadows = LightShadows.Soft;
        sun.transform.SetParent(rig.transform);
        sun.transform.rotation = Quaternion.Euler(50, -30, 0);
        for (int i = 0; i < points; i++)
        {
            var pl = new GameObject("Point " + (i + 1)).AddComponent<Light>();
            pl.type = LightType.Point; pl.color = pointColor; pl.intensity = 4f; pl.range = 8f;
            pl.transform.SetParent(rig.transform);
            pl.transform.position = new Vector3(-14f + i * 9f, 2.5f, 1f);
        }
        rig.SetActive(false);
        return rig;
    }
}
