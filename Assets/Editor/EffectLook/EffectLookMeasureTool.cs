using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// [역할] 메뉴 "SuHan/EffectLook/3 공격 재기 (용 · 늑대왕)": 보스 프리팹을 보이지 않는 미리보기 씬에 하나 꺼내 애니메이션을 시간별로 돌려 보고,
///        새 범위 표시에 필요한 "뼈 위치에 달린 값"을 잰다 — 옆 브레스 입 방향, 날개 쓸기·꼬리 판정 상자 위치, 날개 내려찍기 지점, 회오리 시작 방향,
///        용 돌진 이동 속도, 판정 이벤트 시간. 늑대왕은 회오리 판정 반지름 · 암흑 구슬 크기.
///        (3a-2) 회오리 파티클을 실제로 흘려 본 위치(5갈래 방향 · 거리)와, 애니메이터를 직접 돌려 본 용 돌진 거리도 적음.
///        (3b 테스트 후) 판정 상자 점 · 입의 높이도 적음 — 플레이어 몸(높이 0~2)과 겹치는 부분만 맞는 자리로 세려고(사용자 "피격 범위 맞게").
///        (3c) 늑대왕: 암흑 구슬을 쏘는 순간의 입 높이 · 모래 회오리를 게임처럼 보스 자리로 옮긴 판정. 결과는 DevDocs/Tools/effect-look/measure/effectlook_measure.json 과 Console.
/// [이유] 이 값들은 애니메이션이 움직이는 뼈 위치라 파일만 읽어서는 알 수 없음. 재기만 하고 에셋·씬은 바꾸지 않음(미리보기 씬은 닫으면 사라짐).
///        잰 값은 계산 도구(analyze_measure.py)로 모양 값을 만든 뒤 규칙 상수로 옮김(출처 주석) — 명세 E11.
/// [근거] 이펙트 밝기·색 맞추기 명세 E11 · 3.4 · E16~E18, 계획 부분 3a · 3a-2. 클립은 이벤트 이름으로 찾음(상태 이름에 끝 공백이 섞여 있어서).
///        위치는 보스를 원점 · 정면 +z 에 두고 잰 월드 좌표(프리팹 크기 포함 = 게임 안 거리). 각도는 위에서 봐서 정면 0°, 오른쪽 +.
/// </summary>
public static class EffectLookMeasureTool
{
    private const string DragonPrefab = "Assets/Prefabs/Enemy/Theam2/Thema2Boss.prefab";   // 폴더 이름 "Theam2" 는 원래 철자
    private const string WolfPrefab = "Assets/Prefabs/Enemy/Thema1Boss.prefab";
    private const float Step = 1f / 30f;   // 시간 간격(30 프레임)

    public static string OutPath => Path.GetFullPath(Path.Combine(Application.dataPath, "../DevDocs/Tools/effect-look/measure/effectlook_measure.json"));

    [MenuItem("SuHan/EffectLook/3 공격 재기 (용 · 늑대왕)")]
    public static void Measure()
    {
        if (EditorApplication.isPlaying) { Debug.LogWarning("[EffectLook][재기] Play 중에는 실행하지 않음"); return; }
        var json = new Json();
        var log = new List<string>();
        json.Open();
        MeasureDragon(json, log);
        json.Comma();
        MeasureWolf(json, log);
        json.Close();
        Directory.CreateDirectory(Path.GetDirectoryName(OutPath));
        File.WriteAllText(OutPath, json.ToString(), new UTF8Encoding(false));
        Debug.Log("[EffectLook][재기] 끝 — " + OutPath + "\n" + string.Join("\n", log));
    }

    // ───────────── 용 ─────────────
    private static void MeasureDragon(Json j, List<string> log)
    {
        j.Key("dragon"); j.Open();
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(DragonPrefab);
        if (asset == null) { j.Str("error", "프리팹 없음 " + DragonPrefab); j.Close(); log.Add("용 프리팹 없음"); return; }
        var scene = EditorSceneManager.NewPreviewScene();
        try
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(asset, scene);
            go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            var boss = go.GetComponentInChildren<DragonBoss>(true);
            var anim = go.GetComponentInChildren<Animator>(true);
            var so = new SerializedObject(boss);
            Transform T(string f) => so.FindProperty(f)?.objectReferenceValue as Transform;
            Component C(string f) => so.FindProperty(f)?.objectReferenceValue as Component;
            GameObject G(string f) => so.FindProperty(f)?.objectReferenceValue as GameObject;
            var clips = ControllerClips(anim);
            j.Num("rootScale", go.transform.lossyScale.x); j.Comma();
            j.Num("pointsHaveY", 1); j.Comma();   // (3b 테스트 후) 충돌체 점이 [x, y, z, r] — 높이로 플레이어 몸과 겹치는지 보려고
            j.Str("animatorObject", anim != null ? anim.name : "(없음)"); j.Comma();

            // 클립마다 판정 이벤트 시간(파일을 읽은 값과 맞춰 보기용)
            j.Key("events"); j.Open();
            bool first = true;
            foreach (var (state, clip) in clips)
            {
                var ev = AnimationUtility.GetAnimationEvents(clip);
                if (ev.Length == 0) continue;
                if (!first) j.Comma(); first = false;
                j.Key(state.Trim()); j.Open(); j.Str("clip", clip.name); j.Comma(); j.Num("length", clip.length); j.Comma();
                j.Key("list"); j.OpenArr();
                for (int i = 0; i < ev.Length; i++) { if (i > 0) j.Comma(); j.Open(); j.Str("fn", ev[i].functionName); j.Comma(); j.Num("t", ev[i].time); j.Close(); }
                j.CloseArr(); j.Close();
            }
            j.Close(); j.Comma();

            // 앞 브레스: SpawnBreath 순간의 입 위치 + 브레스 판정 상자
            var mouth = T("breathSpawnPoint");
            Sample(j, log, "frontBreath", anim, clips, "SpawnBreath", null, t =>
            {
                j.Arr("mouth", Flat(mouth.position)); j.Comma(); j.Num("mouthY", mouth.position.y); j.Comma(); j.Num("mouthYaw", Yaw(mouth.forward));
            });
            j.Comma();
            var breath = G("breathPrefab");
            j.Key("breathBox"); j.Open();
            var box = breath != null ? breath.GetComponentInChildren<BoxCollider>(true) : null;
            if (box != null) { j.Arr("center", box.center); j.Comma(); j.Arr("size", box.size); j.Comma(); j.Arr("scale", box.transform.lossyScale); }
            else j.Str("error", "브레스 판정 상자 없음");
            j.Close(); j.Comma();

            // 옆 브레스: SpawnAttachedBreath ~ StopAttachedBreath 동안 입 위치와 브레스 방향(입 방향 + 90°, BreathFollowMouth 와 같은 계산)
            Sample(j, log, "sideBreath", anim, clips, "SpawnAttachedBreath", "StopAttachedBreath", t =>
            {
                j.Arr("mouth", Flat(mouth.position)); j.Comma(); j.Num("mouthY", mouth.position.y); j.Comma(); j.Num("breathYaw", Yaw(mouth.forward) + 90f);
            });
            j.Comma();

            // 날개 쓸기 · 꼬리: 판정 켬 ~ 끔 동안 판정 상자(바닥에 비춘 점 + 반지름)
            foreach (var (key, field, on, off) in new[] {
                ("wingSlamLeft", "leftWingHitbox", "EnableLeftWingHitbox", "DisableLeftWingHitbox"),
                ("wingSlamRight", "rightWingHitbox", "EnableRightWingHitbox", "DisableRightWingHitbox"),
                ("tailLeft", "leftTailHitbox", "EnableLeftTailHitbox", "DisableLeftTailHitbox"),
                ("tailRight", "rightTailHitbox", "EnableRightTailHitbox", "DisableRightTailHitbox") })
            {
                var hb = C(field);
                // (3b 테스트 후 ②) 판정 부품 자기 오브젝트의 충돌체만 — 용에 Rigidbody 가 없어 OnTriggerEnter 는 자기 충돌체로만 불림.
                //   날개 칸(L/R Hand) 아래 약점 상자 · 손가락 상자는 판정이 아님(옛 판은 자식까지 세어 범위가 커짐)
                var cols = hb != null ? hb.GetComponents<Collider>() : new Collider[0];
                Sample(j, log, key, anim, clips, on, off, t => { j.Key("pts"); ColliderPoints(j, cols); });
                j.Comma();
            }

            // 날개 내려찍기: 그 순간의 날개 지점(삼각이 여기서 앞으로 뻗음)
            var lp = T("leftWingCrushPoint"); var rp = T("rightWingCrushPoint");
            Sample(j, log, "wingCrushLeft", anim, clips, "DoLeftWingCrushImpact", null, t => j.Arr("point", Flat(lp.position)));
            j.Comma();
            Sample(j, log, "wingCrushRight", anim, clips, "DoRightWingCrushImpact", null, t => j.Arr("point", Flat(rp.position)));
            j.Comma();

            // 회오리 5개: 쏘는 순간의 시작 지점·방향 + 이펙트 프리팹의 파티클(방향·속도·수명·판정 반지름)
            var tsp = T("tornadoSpawnPoint");
            Sample(j, log, "tornado", anim, clips, "ShootFiveWayTornado", null, t =>
            {
                j.Arr("spawn", Flat(tsp.position)); j.Comma(); j.Num("spawnYaw", Yaw(tsp.forward));
            });
            j.Comma();
            TornadoEmitters(j, log, G("tornadoFiveWayVfxPrefab"), boss.tornadoProjectileLifeTime);
            j.Comma();
            // (3a-2) 회오리 파티클을 실제로 흘려 보며 위치를 적음 — 5갈래 방향 · 날아가는 거리 · 크기
            TornadoSim(j, log, G("tornadoFiveWayVfxPrefab"));
            j.Comma();

            // 돌진: 달리기 클립의 루트 모션 속도(애니메이션이 용을 움직임) × 돌진 시간 — 검증 기록 V9
            var run = clips.FirstOrDefault(c => c.state.Trim() == "용대쉬").clip;
            j.Key("charge"); j.Open();
            if (run != null)
            {
                j.Str("clip", run.name); j.Comma(); j.Num("length", run.length); j.Comma(); j.Arr("averageSpeed", run.averageSpeed); j.Comma();
                j.Num("chargeDuration", boss.chargeDuration); j.Comma(); j.Num("chargeDistanceField", boss.chargeDistance); j.Comma();
                j.Arr("animatorLossyScale", anim.transform.lossyScale); j.Comma();
                // (3a-2) 애니메이터를 직접 돌려 루트 모션으로 실제 움직인 거리(클립 평균 속도는 모델 축이라 해석이 불확실해서)
                ChargeSim(j, log, go, anim, boss.chargeDuration);
            }
            else { j.Str("error", "용대쉬 상태 없음"); log.Add("용 돌진: 용대쉬 상태 없음"); }
            j.Close(); j.Comma();

            // 파이어볼: 날아가는 속도 · 폭발 반지름(프리팹 값)
            j.Key("fireball"); j.Open();
            var fb = G("fireballPrefab");
            var fp = fb != null ? fb.GetComponent<DragonFireballProjectile>() : null;
            if (fp != null)
            {
                var fso = new SerializedObject(fp);
                j.Num("speed", fso.FindProperty("speed").floatValue); j.Comma(); j.Num("explosionRadius", fso.FindProperty("explosionRadius").floatValue);
            }
            else j.Str("error", "파이어볼 프리팹 없음");
            j.Close();
        }
        finally { EditorSceneManager.ClosePreviewScene(scene); }
        j.Close();
    }

    private static void TornadoEmitters(Json j, List<string> log, GameObject vfx, float destroyAfter)
    {
        j.Key("tornadoEmitters"); j.Open();
        j.Num("destroyAfter", destroyAfter); j.Comma();
        j.Key("list"); j.OpenArr();
        int n = 0;
        if (vfx != null)
        {
            foreach (var d in vfx.GetComponentsInChildren<DragonTornadoParticleDamage>(true))
            {
                var ps = d.GetComponent<ParticleSystem>();
                if (ps == null) continue;
                if (n++ > 0) j.Comma();
                var main = ps.main; var shape = ps.shape;
                Quaternion rel = Quaternion.Inverse(vfx.transform.rotation) * d.transform.rotation;
                Vector3 dir = rel * (shape.enabled ? Quaternion.Euler(shape.rotation) : Quaternion.identity) * Vector3.forward;
                j.Open();
                j.Str("name", d.name); j.Comma();
                j.Num("yaw", Yaw(dir)); j.Comma();
                j.Arr("localPos", vfx.transform.InverseTransformPoint(d.transform.position)); j.Comma();
                j.Num("speed", main.startSpeed.constantMax); j.Comma();
                j.Num("lifetime", main.startLifetime.constantMax); j.Comma();
                j.Str("space", main.simulationSpace.ToString()); j.Comma();
                j.Str("shape", shape.enabled ? shape.shapeType + " 각도 " + shape.angle.ToString("0.##", CultureInfo.InvariantCulture) : "(꺼짐)"); j.Comma();
                j.Num("velocityOverLifetime", ps.velocityOverLifetime.enabled ? 1 : 0); j.Comma();
                j.Num("damageRadius", new SerializedObject(d).FindProperty("damageRadius").floatValue);
                j.Close();
            }
        }
        j.CloseArr(); j.Close();
        log.Add($"용 회오리: 파티클 {n}개" + (vfx == null ? " (이펙트 프리팹 없음)" : ""));
    }

    /// (3a-2) 회오리 이펙트를 미리보기 씬에 원점 · 정면 +z 로 꺼내, 판정 파티클을 0.15~2.1초 동안 0.05초마다 처음부터 흘려 보고 파티클 위치 · 크기를 적음
    private static void TornadoSim(Json j, List<string> log, GameObject vfxAsset)
    {
        j.Key("tornadoSim"); j.Open();
        var dmgAsset = vfxAsset != null ? vfxAsset.GetComponentInChildren<DragonTornadoParticleDamage>(true) : null;
        if (dmgAsset == null) { j.Str("error", "회오리 판정 파티클 없음"); j.Close(); log.Add("회오리 흘려 보기: 판정 파티클 없음"); return; }
        var scene = EditorSceneManager.NewPreviewScene();
        try
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(vfxAsset, scene);
            go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            var ps = go.GetComponentInChildren<DragonTornadoParticleDamage>(true).GetComponent<ParticleSystem>();
            var buf = new ParticleSystem.Particle[Mathf.Max(16, ps.main.maxParticles)];
            j.Num("startSize", ps.main.startSize.constantMax); j.Comma();
            j.Arr("lossyScale", ps.transform.lossyScale); j.Comma();
            j.Str("scalingMode", ps.main.scalingMode.ToString()); j.Comma();
            j.Num("triggerRadiusScale", ps.trigger.radiusScale); j.Comma();
            j.Key("samples"); j.OpenArr();
            int n = 0, most = 0;
            for (float t = 0.15f; t <= 2.1f + 1e-4f; t += 0.05f)
            {
                ps.Simulate(t, false, true, false);
                int c = ps.GetParticles(buf);
                most = Mathf.Max(most, c);
                if (n++ > 0) j.Comma();
                j.Open(); j.Num("t", t); j.Comma(); j.Key("pts"); j.OpenArr();
                for (int i = 0; i < c; i++)
                {
                    if (i > 0) j.Comma();
                    Vector3 p = buf[i].position;
                    j.Raw($"[{F(p.x)}, {F(p.z)}, {F(buf[i].GetCurrentSize(ps))}]");
                }
                j.CloseArr(); j.Close();
            }
            j.CloseArr();
            log.Add($"회오리 흘려 보기: 표본 {n} · 파티클 최대 {most}개");
        }
        finally { EditorSceneManager.ClosePreviewScene(scene); }
        j.Close();
    }

    /// (3a-2) 같은 용을 원점으로 되돌려 "용대쉬" 상태를 재생하고 애니메이터를 1/30초씩 직접 돌려 루트 모션으로 움직인 거리를 적음
    private static void ChargeSim(Json j, List<string> log, GameObject go, Animator anim, float duration)
    {
        go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        anim.applyRootMotion = true;
        anim.Rebind();
        anim.Play("용대쉬", 0, 0f);
        anim.Update(0f);
        Vector3 p0 = anim.transform.position;
        int steps = Mathf.RoundToInt(duration / Step);
        for (int i = 0; i < steps; i++) anim.Update(Step);
        Vector3 d = anim.transform.position - p0;
        j.Arr("simMoved", d); j.Comma();
        j.Num("simForward", Vector3.Dot(d, Vector3.forward)); j.Comma();
        j.Num("simSeconds", steps * Step);
        log.Add($"용 돌진 흘려 보기: {steps * Step:0.##}초 동안 정면 {Vector3.Dot(d, Vector3.forward):0.##} · 옆 {d.x:0.##} 움직임 (칸 chargeDistance 와 비교)");
    }

    // ───────────── 늑대왕 ─────────────
    private static void MeasureWolf(Json j, List<string> log)
    {
        j.Key("wolf"); j.Open();
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(WolfPrefab);
        if (asset == null) { j.Str("error", "프리팹 없음 " + WolfPrefab); j.Close(); log.Add("늑대왕 프리팹 없음"); return; }
        var scene = EditorSceneManager.NewPreviewScene();
        try
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(asset, scene);
            go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            var boss = go.GetComponentInChildren<WolfBoss>(true);
            j.Num("rootScale", go.transform.lossyScale.x); j.Comma();
            j.Num("pointsHaveY", 1); j.Comma();   // (3b 테스트 후) 충돌체 점이 [x, y, z, r] — 높이로 플레이어 몸과 겹치는지 보려고
            // (3c) 암흑 구슬을 쏘는 순간(FireDarkShot)의 쏘는 지점(혀 뼈 firePoint) 위치 — 구슬은 중력 없이 수평으로 날아가므로,
            //   이 높이가 플레이어 키(0~2) + 구슬 반지름보다 높으면 닿지 않음
            var wanim = go.GetComponentInChildren<Animator>(true);
            var wclips = ControllerClips(wanim);
            var fp = boss.firePoint;
            Sample(j, log, "darkShotFire", wanim, wclips, "FireDarkShot", null, t => j.Arr("firePoint3", fp != null ? fp.position : Vector3.zero));
            j.Comma();
            // 모래 회오리: 회오리 이펙트의 판정(TornadoDamage) 충돌체
            j.Key("tornado"); j.Open();
            var tv = boss.tornadoVFX;
            // (3c) 게임에서처럼 이펙트를 보스 자리로 옮긴 뒤 잼 — WolfBoss.OnTornadoTransform 이 localPosition 을 0 으로 둠
            if (tv != null) tv.transform.localPosition = Vector3.zero;
            j.Num("vfxAtRoot", 1); j.Comma();
            // (3b 테스트 후 ②) 판정 부품(TornadoDamage) 자기 오브젝트의 트리거만 — 용과 같은 까닭
            var td = tv != null ? tv.GetComponentInChildren<TornadoDamage>(true) : null;
            var cols = td != null ? td.GetComponents<Collider>().Where(c => c.isTrigger).ToArray() : new Collider[0];
            j.Num("hasTornadoDamage", td != null ? 1 : 0); j.Comma();
            j.Key("pts"); ColliderPoints(j, cols);
            j.Close(); j.Comma();
            log.Add($"늑대왕 회오리: 판정 충돌체 {cols.Length}개");
            // 암흑 구슬: 구슬 충돌체 반지름 · 속도 · 수명 · 벌어지는 각도 · 쏘는 지점
            j.Key("darkShot"); j.Open();
            var pj = boss.darkProjectilePrefab;
            var sc = pj != null ? pj.GetComponentInChildren<SphereCollider>(true) : null;
            j.Num("radius", sc != null ? sc.radius * MaxAbs(sc.transform.lossyScale) : -1f); j.Comma();
            j.Num("speed", boss.projectileSpeed); j.Comma(); j.Num("lifeTime", boss.projectileLifeTime); j.Comma(); j.Num("spreadAngle", boss.spreadAngle); j.Comma();
            j.Arr("firePoint", boss.firePoint != null ? Flat(boss.firePoint.position) : new Vector2(float.NaN, float.NaN));
            j.Close();
            log.Add($"늑대왕 암흑 구슬: 반지름 {(sc != null ? sc.radius * MaxAbs(sc.transform.lossyScale) : -1f):0.##} · 속도 {boss.projectileSpeed:0.##} × 수명 {boss.projectileLifeTime:0.##} · 각도 {boss.spreadAngle:0.##}");
        }
        finally { EditorSceneManager.ClosePreviewScene(scene); }
        j.Close();
    }

    // ───────────── 돕는 함수 ─────────────
    /// 컨트롤러의 모든 상태(하위 상태 기계 포함)와 클립
    private static List<(string state, AnimationClip clip)> ControllerClips(Animator anim)
    {
        var list = new List<(string, AnimationClip)>();
        var ctrl = anim != null ? anim.runtimeAnimatorController as AnimatorController : null;
        if (ctrl == null) return list;
        void Walk(AnimatorStateMachine sm)
        {
            foreach (var s in sm.states) if (s.state.motion is AnimationClip c) list.Add((s.state.name, c));
            foreach (var sub in sm.stateMachines) Walk(sub.stateMachine);
        }
        foreach (var layer in ctrl.layers) Walk(layer.stateMachine);
        return list;
    }

    /// 이벤트 이름으로 클립을 찾아, 시작 이벤트(끝 이벤트가 있으면 그때까지) 시점에 애니메이션을 놓고 write 로 값을 적음
    private static void Sample(Json j, List<string> log, string key, Animator anim, List<(string state, AnimationClip clip)> clips,
                               string startEvent, string endEvent, System.Action<float> write)
    {
        j.Key(key); j.Open();
        var hit = clips.FirstOrDefault(c => AnimationUtility.GetAnimationEvents(c.clip).Any(e => e.functionName == startEvent));
        if (hit.clip == null) { j.Str("error", "이벤트 " + startEvent + " 를 가진 클립 없음"); j.Close(); log.Add($"{key}: 이벤트 {startEvent} 없음"); return; }
        var ev = AnimationUtility.GetAnimationEvents(hit.clip);
        float t0 = ev.First(e => e.functionName == startEvent).time;
        float t1 = endEvent != null && ev.Any(e => e.functionName == endEvent) ? ev.First(e => e.functionName == endEvent).time : t0;
        j.Str("state", hit.state.Trim()); j.Comma(); j.Str("clip", hit.clip.name); j.Comma(); j.Num("t0", t0); j.Comma(); j.Num("t1", t1); j.Comma();
        j.Key("samples"); j.OpenArr();
        int n = 0;
        for (float t = t0; t <= t1 + 1e-4f; t += Step)
        {
            hit.clip.SampleAnimation(anim.gameObject, t);
            if (n++ > 0) j.Comma();
            j.Open(); j.Num("t", t); j.Comma(); write(t); j.Close();
            if (t1 <= t0) break;
        }
        j.CloseArr(); j.Close();
        log.Add($"{key}: {hit.state.Trim()} {t0:0.00}~{t1:0.00}초, 표본 {n}");
    }

    /// 충돌체 점 + 반지름 목록 [[x, y, z, r], …] (상자는 꼭짓점 8개를 반지름 0 으로, 구·캡슐은 가운데·양 끝을 반지름으로).
    /// (3b 테스트 후) 높이 y 도 적음 — 바닥에 비추기만 하면 머리 위로 높이 떠 플레이어에 닿지 않는 구간까지 맞는 자리로 셈
    private static void ColliderPoints(Json j, Collider[] cols)
    {
        j.OpenArr();
        int n = 0;
        void P(Vector3 w, float r) { if (n++ > 0) j.Comma(); j.Raw($"[{F(w.x)}, {F(w.y)}, {F(w.z)}, {F(r)}]"); }
        foreach (var c in cols)
        {
            var tr = c.transform; float s = MaxAbs(tr.lossyScale);
            switch (c)
            {
                case SphereCollider sp: P(tr.TransformPoint(sp.center), sp.radius * s); break;
                case CapsuleCollider cp:
                {
                    Vector3 axis = cp.direction == 0 ? Vector3.right : cp.direction == 1 ? Vector3.up : Vector3.forward;
                    float half = Mathf.Max(0f, cp.height * 0.5f - cp.radius);
                    P(tr.TransformPoint(cp.center + axis * half), cp.radius * s);
                    P(tr.TransformPoint(cp.center - axis * half), cp.radius * s);
                    break;
                }
                case BoxCollider bx:
                    for (int k = 0; k < 8; k++)
                    {
                        Vector3 o = new Vector3((k & 1) == 0 ? -0.5f : 0.5f, (k & 2) == 0 ? -0.5f : 0.5f, (k & 4) == 0 ? -0.5f : 0.5f);
                        P(tr.TransformPoint(bx.center + Vector3.Scale(o, bx.size)), 0f);
                    }
                    break;
                default: P(c.bounds.center, c.bounds.extents.magnitude); break;
            }
        }
        j.CloseArr();
    }

    private static Vector2 Flat(Vector3 w) => new Vector2(w.x, w.z);
    private static float Yaw(Vector3 dir) => Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;   // 정면(+z) 0°, 오른쪽 +
    private static float MaxAbs(Vector3 v) => Mathf.Max(Mathf.Abs(v.x), Mathf.Max(Mathf.Abs(v.y), Mathf.Abs(v.z)));
    private static string F(float v) => float.IsNaN(v) ? "null" : v.ToString("0.####", CultureInfo.InvariantCulture);

    /// 작은 JSON 쓰개(문화권과 상관없이 소수점 '.')
    private class Json
    {
        private readonly StringBuilder sb = new StringBuilder();
        public void Open() => sb.Append('{');
        public void Close() => sb.Append('}');
        public void OpenArr() => sb.Append('[');
        public void CloseArr() => sb.Append(']');
        public void Comma() => sb.Append(",\n");
        public void Key(string k) => sb.Append('"').Append(Esc(k)).Append("\": ");
        public void Raw(string s) => sb.Append(s);
        public void Str(string k, string v) { Key(k); sb.Append('"').Append(Esc(v)).Append('"'); }
        public void Num(string k, float v) { Key(k); sb.Append(F(v)); }
        public void Arr(string k, Vector2 v) { Key(k); sb.Append($"[{F(v.x)}, {F(v.y)}]"); }
        public void Arr(string k, Vector3 v) { Key(k); sb.Append($"[{F(v.x)}, {F(v.y)}, {F(v.z)}]"); }
        private static string Esc(string s) => s.Replace("\\", "\\\\").Replace("\"", "\\\"");
        public override string ToString() => sb.ToString();
    }
}
