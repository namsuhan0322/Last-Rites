using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// [역할] 메뉴 "SuHan/EffectLook/4 이펙트 크기 재기 (늑대왕 · 용)": 범위에 맞출 공격 이펙트(늑대왕 7 · 용 7, 쓰임 17가지)를 보이지 않는 임시 장면 원점에
///        게임과 같은 방향 · 코드 배율 1 로 꺼내, 파티클을 1/30초씩 보이는 시간 끝까지 흘려 보며 층(그리는 오브젝트)마다 바닥으로 퍼지는 크기를 잰다.
///        두 방법: 그리는 경계 상자(축 반지름 · 앞 · 뒤 · 옆 · 모서리 · 높이), 파티클 위치 · 크기로 만든 둘레 모양(방향마다 가장 먼 거리 → 둘레 · 앞 · 옆).
///        결과는 DevDocs/Tools/effect-look/measure/effect_size.json 과 Console(이펙트마다 한 줄).
/// [이유] 이펙트 하나의 실제 크기는 파일 값으로 알 수 없어(메시 모양 · 곡선 — 조사 survey/vfx_size.md) 에디터에서 재생해 잼. 에셋은 바꾸지 않음
///        (프리팹을 읽기만 하고 임시 장면은 닫음). 계산은 엔진 없는 EffectFitRules(테스트).
/// [근거] 이펙트 밝기·색 맞추기 명세 E29 · E30 · 3.10, 계획 부분 5a. 방향 · 배율 · 보이는 시간은 게임 코드 그대로:
///        늑대왕(WolfBoss.cs) 할퀴기 · 할퀴기(콤보 2) = 공격 방향 × 앞축 180° 돌림, 위에서 아래로(콤보 1) = 공격 방향 × 프리팹 방향, 그 밖 = 돌림 없음 ·
///        코드가 localScale = k 로 덮어쓰는 것은 크기 1, 크기를 안 건드리는 불 · 폭발은 프리팹 크기 그대로 · 보이는 시간 = Destroy 시간(할퀴기 1.5초, 그 밖 2초).
///        용(DragonBoss.cs) = localScale *= k 라 프리팹 크기 그대로 · 방향 = 프리팹 방향(날개 쓸기는 보스 방향 × 프리팹 방향 — 보스가 +z 를 보면 같음,
///        날개 내려찍기 = 앞 방향 × Y −90°) · 보이는 시간 = 프리팹에 저장된 lifeTime × 재생 속도(simulationSpeed). 파이어볼 = 돌림 없음 · 3초.
///        재는 부분 3a 의 재기 메뉴(EffectLookMeasureTool, 회오리 흘려 보기)와 같은 방식(임시 장면 · ParticleSystem.Simulate).
/// </summary>
public static class EffectSizeMeasureTool
{
    private const string WolfPrefab = "Assets/Prefabs/Enemy/Thema1Boss.prefab";
    private const string DragonPrefab = "Assets/Prefabs/Enemy/Theam2/Thema2Boss.prefab";   // 폴더 이름 "Theam2" 는 원래 철자
    private const float Step = 1f / 30f;
    public static string OutPath => Path.GetFullPath(Path.Combine(Application.dataPath, "../DevDocs/Tools/effect-look/measure/effect_size.json"));

    // 잴 쓰임 하나: 이름 · 이펙트 프리팹 · 꺼낼 방향 · 프리팹 크기를 그대로 둘지(아니면 1) · 흘려 볼 시간(초, 이펙트 안 시간)
    private class Use
    {
        public string key, label; public GameObject prefab; public Quaternion rot; public bool keepRootScale; public float simTime; public string note;
    }

    [MenuItem("SuHan/EffectLook/4 이펙트 크기 재기 (늑대왕 · 용)")]
    public static void Measure()
    {
        if (EditorApplication.isPlaying) { Debug.LogWarning("[EffectLook][이펙트 재기] Play 중에는 실행하지 않음"); return; }
        var uses = new List<Use>(); var log = new List<string>();
        CollectWolf(uses, log); CollectDragon(uses, log);
        var sb = new StringBuilder();
        sb.Append("{\n\"step\": ").Append(F(Step)).Append(",\n\"uses\": [\n");
        for (int i = 0; i < uses.Count; i++)
        {
            if (i > 0) sb.Append(",\n");
            sb.Append(MeasureOne(uses[i], log));
        }
        sb.Append("\n]\n}\n");
        Directory.CreateDirectory(Path.GetDirectoryName(OutPath));
        File.WriteAllText(OutPath, sb.ToString(), new UTF8Encoding(false));
        Debug.Log("[EffectLook][이펙트 재기] 끝 — 쓰임 " + uses.Count + "가지 · " + OutPath + "\n" + string.Join("\n", log));
    }

    private static void CollectWolf(List<Use> uses, List<string> log)
    {
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(WolfPrefab);
        var wolf = asset != null ? asset.GetComponent<WolfBoss>() : null;
        if (wolf == null) { log.Add("늑대왕 프리팹 · WolfBoss 없음: " + WolfPrefab); return; }
        Quaternion claw = Quaternion.AngleAxis(180f, Vector3.forward);   // LookRotation(+z) × 앞축 180°(SpawnClawVFX · SpawnClawDdongVFX)
        Add(uses, log, "wolf_claw", "늑대왕 할퀴기", wolf.clawVFXPrefab, claw, false, 1.5f, "clawVFXPrefab · Destroy 1.5초");
        Add(uses, log, "wolf_combo2", "늑대왕 2단 콤보 2(할퀴기)", wolf.clawDdongVFXPrefab, claw, false, 2f, "clawDdongVFXPrefab");
        Add(uses, log, "wolf_combo1", "늑대왕 2단 콤보 1(위에서 아래로)", wolf.updownVFXPrefab, wolf.updownVFXPrefab != null ? wolf.updownVFXPrefab.transform.rotation : Quaternion.identity, false, 2f, "updownVFXPrefab · 공격 방향 × 프리팹 방향");
        Add(uses, log, "wolf_spin", "늑대왕 휘두르기", wolf.spinVFXPrefab, Quaternion.identity, false, 2f, "spinVFXPrefab");
        Add(uses, log, "wolf_jump", "늑대왕 점프", wolf.jumpVFXPrefab, Quaternion.identity, false, 2f, "jumpVFXPrefab");
        Add(uses, log, "wolf_fire", "늑대왕 불 장판", wolf.fireVFX, Quaternion.identity, true, 2f, "fireVFX · 코드가 크기를 안 건드림");
        Add(uses, log, "wolf_explosion", "늑대왕 폭발 · 강화 돌진 장판", wolf.explosionVFXPrefab, Quaternion.identity, true, 2f, "explosionVFXPrefab · 코드가 크기를 안 건드림");
    }

    private static void CollectDragon(List<Use> uses, List<string> log)
    {
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(DragonPrefab);
        var dragon = asset != null ? asset.GetComponent<DragonBoss>() : null;
        if (dragon == null) { log.Add("용 프리팹 · DragonBoss 없음: " + DragonPrefab); return; }
        var so = new SerializedObject(dragon);   // 숨긴 칸(private SerializeField)도 이름으로 읽음
        GameObject Obj(string n) => so.FindProperty(n)?.objectReferenceValue as GameObject;
        float Num(string n) { var p = so.FindProperty(n); return p != null ? p.floatValue : 0f; }
        Quaternion PrefabRot(GameObject g) => g != null ? g.transform.rotation : Quaternion.identity;
        float landLife = Num("jumpLandImpactEffectLifeTime");
        var land = Obj("jumpLandImpactEffectPrefab");
        Add(uses, log, "dragon_jump", "용 점프 착지", land, PrefabRot(land), true, landLife * Num("jumpLandImpactEffectSpeed"), "jumpLandImpactEffectPrefab · lifeTime × speed");
        Add(uses, log, "dragon_meteor_wave", "용 메테오 충격파(1 · 2 · 3 같은 이펙트)", land, PrefabRot(land), true, landLife * Num("meteorComboImpactEffectSpeed"), "같은 프리팹 · 재생 속도 meteorComboImpactEffectSpeed");
        var rain = Obj("meteorImpactEffectPrefab");
        Add(uses, log, "dragon_meteor_rain", "용 메테오 비(한 곳)", rain, PrefabRot(rain), true, Num("meteorImpactEffectLifeTime") * Num("meteorImpactEffectSpeed"), "meteorImpactEffectPrefab");
        float slam = Num("wingSlamEffectLifeTime") * Num("wingSlamEffectSpeed");
        var wl = Obj("leftWingSlamEffectPrefab"); var wr = Obj("rightWingSlamEffectPrefab");
        Add(uses, log, "dragon_wing_left", "용 날개 쓸기 왼", wl, PrefabRot(wl), true, slam, "leftWingSlamEffectPrefab · 보스 방향 × 프리팹 방향");
        Add(uses, log, "dragon_wing_right", "용 날개 쓸기 오", wr, PrefabRot(wr), true, slam, "rightWingSlamEffectPrefab");
        float tail = Num("tailAttackEffectLifeTime") * Num("tailAttackEffectSpeed");
        var tl = Obj("leftTailAttackEffectPrefab"); var tr = Obj("rightTailAttackEffectPrefab");
        Add(uses, log, "dragon_tail_left", "용 꼬리 왼", tl, PrefabRot(tl), true, tail, "leftTailAttackEffectPrefab · 지금은 프리팹 방향 그대로(설계: 보스 방향 × 프리팹 방향 — 보스가 +z 면 같음)");
        Add(uses, log, "dragon_tail_right", "용 꼬리 오", tr, PrefabRot(tr), true, tail, "rightTailAttackEffectPrefab");
        float crush = Num("wingCrushEffectLifeTime") * Num("wingCrushEffectSpeed");
        Quaternion crushRot = Quaternion.LookRotation(Vector3.forward) * Quaternion.Euler(0f, -90f, 0f);   // SpawnWingCrushEffect
        Add(uses, log, "dragon_crush_left", "용 날개 내려찍기 왼", Obj("leftWingCrushEffectPrefab"), crushRot, true, crush, "leftWingCrushEffectPrefab");
        Add(uses, log, "dragon_crush_right", "용 날개 내려찍기 오", Obj("rightWingCrushEffectPrefab"), crushRot, true, crush, "rightWingCrushEffectPrefab");
        var ball = Obj("fireballPrefab");
        var proj = ball != null ? ball.GetComponent<DragonFireballProjectile>() : null;
        var boom = proj != null ? new SerializedObject(proj).FindProperty("explosionEffect")?.objectReferenceValue as GameObject : null;
        Add(uses, log, "dragon_fireball", "용 파이어볼", boom, Quaternion.identity, true, 3f, "fireballPrefab → explosionEffect · Destroy 3초 · 돌림 없음");
    }

    private static void Add(List<Use> uses, List<string> log, string key, string label, GameObject prefab, Quaternion rot, bool keepRootScale, float simTime, string note)
    {
        if (prefab == null) { log.Add($"{label}: 이펙트 프리팹이 비어 있음 — 건너뜀"); return; }
        if (simTime <= 0f) { log.Add($"{label}: 보이는 시간이 0 — 프리팹 값 확인"); return; }
        uses.Add(new Use { key = key, label = label, prefab = prefab, rot = rot, keepRootScale = keepRootScale, simTime = simTime, note = note });
    }

    // 층 하나(그리는 오브젝트)의 재기 값
    private class Layer
    {
        public string path, kind; public bool hasBox; public float minX = float.MaxValue, minZ = float.MaxValue, maxX = float.MinValue, maxZ = float.MinValue, maxY = float.MinValue;
        public float[] polar = EffectFitRules.NewPolar(); public int maxCount;
        public void AddBox(Bounds b)
        {
            hasBox = true;
            minX = Mathf.Min(minX, b.min.x); minZ = Mathf.Min(minZ, b.min.z); maxX = Mathf.Max(maxX, b.max.x); maxZ = Mathf.Max(maxZ, b.max.z); maxY = Mathf.Max(maxY, b.max.y);
        }
    }

    private static string MeasureOne(Use u, List<string> log)
    {
        var scene = EditorSceneManager.NewPreviewScene();
        try
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(u.prefab, scene);
            go.transform.SetPositionAndRotation(Vector3.zero, u.rot);
            if (!u.keepRootScale) go.transform.localScale = Vector3.one;
            var all = go.GetComponentsInChildren<ParticleSystem>(true).Where(p => p.gameObject.activeInHierarchy).ToArray();
            // 맨 위 파티클만 흘림(아래 파티클 · 하위 내보내기는 withChildren 으로 함께) — 각각 흘리면 하위 내보내기가 따로 내보냄
            var roots = all.Where(p => p.transform == go.transform || p.transform.parent.GetComponentInParent<ParticleSystem>(true) == null).ToArray();
            var renderers = go.GetComponentsInChildren<Renderer>(true).Where(r => r.enabled && r.gameObject.activeInHierarchy).ToArray();
            var layers = renderers.Select(r => new Layer { path = PathOf(go.transform, r.transform), kind = r.GetType().Name }).ToArray();
            var buf = new ParticleSystem.Particle[4096];
            foreach (var p in roots) p.Simulate(0f, true, true, false);
            int steps = Mathf.CeilToInt(u.simTime / Step);
            for (int s = 1; s <= steps; s++)
            {
                foreach (var p in roots) p.Simulate(Step, true, false, false);
                for (int i = 0; i < renderers.Length; i++)
                {
                    var r = renderers[i]; var L = layers[i];
                    var ps = r is ParticleSystemRenderer ? r.GetComponent<ParticleSystem>() : null;
                    if (ps == null) { L.AddBox(r.bounds); continue; }   // 메시 · 꼬리 선 같은 파티클 아닌 그림
                    if (ps.particleCount == 0) continue;
                    L.AddBox(r.bounds);
                    int c = ps.GetParticles(buf);
                    L.maxCount = Mathf.Max(L.maxCount, c);
                    float half = HalfSizeScale(ps, (ParticleSystemRenderer)r);
                    for (int k = 0; k < c; k++)
                    {
                        Vector3 wp = ToWorld(ps, buf[k].position);
                        Vector3 sz = buf[k].GetCurrentSize3D(ps);
                        EffectFitRules.PolarAdd(L.polar, wp.x, wp.z, Mathf.Max(sz.x, Mathf.Max(sz.y, sz.z)) * half);
                    }
                }
            }
            return Report(u, layers, log);
        }
        finally { EditorSceneManager.ClosePreviewScene(scene); }
    }

    /// 파티클 크기 1 이 바닥에서 반지름 몇이 되는지: 크기 방식(Hierarchy = 부모 크기까지 · Local = 자기 크기 · Shape = 크기 안 바뀜) × 그리는 모양
    /// (빌보드 = 크기의 반, 메시 = 메시 경계의 가장 큰 반 길이, 늘인 빌보드 = 늘인 배수까지 — 속도로 늘어나는 몫은 빼서 조금 작게 잡힐 수 있음)
    private static float HalfSizeScale(ParticleSystem ps, ParticleSystemRenderer r)
    {
        var mode = ps.main.scalingMode;
        Vector3 sc = mode == ParticleSystemScalingMode.Hierarchy ? ps.transform.lossyScale : mode == ParticleSystemScalingMode.Local ? ps.transform.localScale : Vector3.one;
        float s = Mathf.Max(Mathf.Abs(sc.x), Mathf.Max(Mathf.Abs(sc.y), Mathf.Abs(sc.z)));
        switch (r.renderMode)
        {
            case ParticleSystemRenderMode.Mesh:
                var m = r.mesh;
                if (m == null) return s * 0.5f;
                var e = m.bounds.extents; return s * Mathf.Max(e.x, Mathf.Max(e.y, e.z));
            case ParticleSystemRenderMode.Stretch:
                return s * 0.5f * Mathf.Max(1f, Mathf.Abs(r.lengthScale));
            default:
                return s * 0.5f;
        }
    }

    private static Vector3 ToWorld(ParticleSystem ps, Vector3 p)
    {
        var main = ps.main;
        if (main.simulationSpace == ParticleSystemSimulationSpace.World) return p;
        if (main.simulationSpace == ParticleSystemSimulationSpace.Custom && main.customSimulationSpace != null) return main.customSimulationSpace.TransformPoint(p);
        return ps.transform.TransformPoint(p);
    }

    private static string PathOf(Transform root, Transform t)
    {
        var parts = new List<string>();
        for (var x = t; x != null && x != root.parent; x = x.parent)
        {
            string n = x.name;
            if (x.parent != null && x != root && x.parent.Cast<Transform>().Count(c => c.name == x.name) > 1) n += "#" + x.GetSiblingIndex();   // 같은 이름 형제(B58)
            parts.Insert(0, n);
            if (x == root) break;
        }
        return string.Join("/", parts);
    }

    private static string Report(Use u, Layer[] layers, List<string> log)
    {
        var total = EffectFitRules.NewPolar(); bool anyBox = false;
        float minX = float.MaxValue, minZ = float.MaxValue, maxX = float.MinValue, maxZ = float.MinValue, maxY = float.MinValue;
        foreach (var L in layers)
        {
            EffectFitRules.PolarMerge(total, L.polar);
            if (!L.hasBox) continue;
            anyBox = true; minX = Mathf.Min(minX, L.minX); minZ = Mathf.Min(minZ, L.minZ); maxX = Mathf.Max(maxX, L.maxX); maxZ = Mathf.Max(maxZ, L.maxZ); maxY = Mathf.Max(maxY, L.maxY);
        }
        var p = EffectFitRules.PolarMetrics(total);
        var b = anyBox ? EffectFitRules.BoxMetrics(minX, minZ, maxX, maxZ) : default;
        var big = layers.OrderByDescending(L => EffectFitRules.PolarMetrics(L.polar).radius).FirstOrDefault();
        bool far = EffectFitRules.FarApart(p.radius, b.axisRadius);
        string line = $"{u.label}({u.prefab.name}): 둘레 {F2(p.radius)}(파티클) / {F2(b.axisRadius)}(상자 축) · 앞 {F2(p.front)} / {F2(b.front)} · 옆 {F2(p.side)} / {F2(b.side)} · 높이 {F2(anyBox ? maxY : 0f)}"
                      + (big != null ? $" — 가장 큰 층 {big.path} {F2(EffectFitRules.PolarMetrics(big.polar).radius)}" : "") + (far ? " · 두 방법 차이 큼" : "");
        log.Add(line);

        var sb = new StringBuilder();
        sb.Append("{\"key\": ").Append(Q(u.key)).Append(", \"label\": ").Append(Q(u.label)).Append(", \"prefab\": ").Append(Q(AssetDatabase.GetAssetPath(u.prefab)))
          .Append(", \"keepRootScale\": ").Append(u.keepRootScale ? "true" : "false").Append(", \"rootScale\": ").Append(F(u.keepRootScale ? u.prefab.transform.localScale.x : 1f))
          .Append(", \"rot\": ").Append(V(u.rot.eulerAngles)).Append(", \"simTime\": ").Append(F(u.simTime)).Append(", \"note\": ").Append(Q(u.note))
          .Append(",\n \"particle\": {\"radius\": ").Append(F(p.radius)).Append(", \"front\": ").Append(F(p.front)).Append(", \"side\": ").Append(F(p.side)).Append(", \"polar\": ").Append(Arr(total)).Append('}')
          .Append(",\n \"box\": ").Append(anyBox ? BoxJson(minX, minZ, maxX, maxZ, maxY) : "null").Append(", \"farApart\": ").Append(far ? "true" : "false")
          .Append(",\n \"layers\": [");
        for (int i = 0; i < layers.Length; i++)
        {
            var L = layers[i]; var lp = EffectFitRules.PolarMetrics(L.polar);
            sb.Append(i > 0 ? ",\n  " : "\n  ").Append("{\"path\": ").Append(Q(L.path)).Append(", \"kind\": ").Append(Q(L.kind)).Append(", \"maxParticles\": ").Append(L.maxCount)
              .Append(", \"particle\": {\"radius\": ").Append(F(lp.radius)).Append(", \"front\": ").Append(F(lp.front)).Append(", \"side\": ").Append(F(lp.side)).Append(", \"polar\": ").Append(Arr(L.polar)).Append('}')
              .Append(", \"box\": ").Append(L.hasBox ? BoxJson(L.minX, L.minZ, L.maxX, L.maxZ, L.maxY) : "null").Append('}');
        }
        sb.Append("]}");
        return sb.ToString();
    }

    private static string BoxJson(float minX, float minZ, float maxX, float maxZ, float maxY)
    {
        var m = EffectFitRules.BoxMetrics(minX, minZ, maxX, maxZ);
        return $"{{\"min\": [{F(minX)}, {F(minZ)}], \"max\": [{F(maxX)}, {F(maxZ)}], \"height\": {F(maxY)}, \"axisRadius\": {F(m.axisRadius)}, \"front\": {F(m.front)}, \"back\": {F(m.back)}, \"side\": {F(m.side)}, \"corner\": {F(m.corner)}}}";
    }

    private static string F(float v) => float.IsNaN(v) || float.IsInfinity(v) ? "null" : v.ToString("0.####", CultureInfo.InvariantCulture);
    private static string F2(float v) => v.ToString("0.00", CultureInfo.InvariantCulture);
    private static string V(Vector3 v) => $"[{F(v.x)}, {F(v.y)}, {F(v.z)}]";
    private static string Arr(float[] a) => "[" + string.Join(", ", a.Select(F)) + "]";
    private static string Q(string s) => "\"" + (s ?? "").Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";
}
