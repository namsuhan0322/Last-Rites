using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;

/// <summary>
/// [역할] 사운드 공통 틀 테스트: SoundRules(볼륨 dB · 일시정지 · 빈 BGM · 동시 재생 · 간격 · 표 글자) · SoundLegacyIndex(옛 이름 다리),
///        그리고 소리 표 원본(Assets/Sound/SoundTable.json) ↔ 이름표(SoundId) ↔ 코드 · 애니메이션 이벤트의 옛 이름 맞춰 보기.
/// [근거] 사운드 전면 개편 명세 S10 ~ S13 · 3.2 · 3.4 자동 검증 ②⑤
/// </summary>
public static class SoundRulesTests
{
    // 코드는 부르는데 표에 없는 이름 — 지금도 경고만 나는 것(명세 D1, 1c · 1e 에서 채움). 채우면 이 목록에서 빼야 테스트가 통과함
    private static readonly string[] KnownBlanks = { "DragonTornado", "DragonTailAttack", "DragonDie", "WolfDie", "TutorialBGM" };

    public static void Register()
    {
        T.Add("소리 볼륨: 칸 0 → −80dB, 10 → 0dB, 5 → 약 −6.02dB, 범위 밖은 끝값", () =>
        {
            T.Near(-80f, SoundRules.StepToDb(0), 0.0001f, "0칸");
            T.Near(0f, SoundRules.StepToDb(10), 0.0001f, "10칸");
            T.Near(-6.0206f, SoundRules.StepToDb(5), 0.001f, "5칸");
            T.Near(0f, SoundRules.StepToDb(11), 0.0001f, "11칸 → 10칸");
            T.Near(-80f, SoundRules.StepToDb(-1), 0.0001f, "−1칸 → 0칸");
        });
        T.Add("소리 볼륨: 0~10칸 모두 지금 MixerController 식 Log10(Max(0.0001, 칸/10)) × 20 과 같음", () =>
        {
            for (int s = 0; s <= 10; s++)
            {
                float old = (float)(Math.Log10(Math.Max(0.0001, s / 10f)) * 20.0);
                T.Near(old, SoundRules.StepToDb(s), 0.001f, $"{s}칸");
            }
        });
        T.Add("소리 일시정지: timeScale 0 이면 멈춤, 0.15(슬로 모션) · 1 은 안 멈춤", () =>
        {
            T.True(SoundRules.ShouldPauseGame(0f), "0");
            T.False(SoundRules.ShouldPauseGame(0.15f), "0.15");
            T.False(SoundRules.ShouldPauseGame(1f), "1");
        });
        T.Add("소리 일시정지: UI · BGM 은 계속, 적 · 플레이어는 멈춤", () =>
        {
            T.True(SoundRules.IgnoresPause(SoundGroup.UI), "UI");
            T.True(SoundRules.IgnoresPause(SoundGroup.Bgm), "BGM");
            T.False(SoundRules.IgnoresPause(SoundGroup.Enemy), "적");
            T.False(SoundRules.IgnoresPause(SoundGroup.Player), "플레이어");
        });
        T.Add("소리 BGM: 빈 이름(\"\" · null · 공백)은 끄기, 이름이 있으면 아님", () =>
        {
            T.True(SoundRules.IsStopBgm(""), "빈 글자");
            T.True(SoundRules.IsStopBgm(null), "null");
            T.True(SoundRules.IsStopBgm("  "), "공백");
            T.False(SoundRules.IsStopBgm("LobbyBGM"), "LobbyBGM");
        });
        T.Add("소리 동시 재생: voices 1 은 이미 하나 나면 다시 틂, 0 은 제한 없음", () =>
        {
            T.Equal(SoundRules.VoiceAction.Play, SoundRules.DecideVoice(0, 1), "1개 · 0개 남");
            T.Equal(SoundRules.VoiceAction.RestartOldest, SoundRules.DecideVoice(1, 1), "1개 · 1개 남");
            T.Equal(SoundRules.VoiceAction.Play, SoundRules.DecideVoice(1, 2), "2개 · 1개 남");
            T.Equal(SoundRules.VoiceAction.Play, SoundRules.DecideVoice(99, 0), "제한 없음");
        });
        T.Add("소리 간격 · 음높이 · 클립 고르기", () =>
        {
            T.True(SoundRules.IntervalPassed(float.NegativeInfinity, 0f, 0.1f), "처음");
            T.False(SoundRules.IntervalPassed(1f, 1.05f, 0.1f), "0.05초 뒤");
            T.True(SoundRules.IntervalPassed(1f, 1.1f, 0.1f), "0.1초 뒤");
            T.True(SoundRules.IntervalPassed(1f, 1f, 0f), "간격 0");
            T.Near(1f, SoundRules.PickPitch(1f, 0f, 0.9), 0.0001f, "흔들림 0");
            T.Near(0.95f, SoundRules.PickPitch(1f, 0.05f, 0.0), 0.0001f, "−5%");
            T.Near(1.05f, SoundRules.PickPitch(1f, 0.05f, 1.0), 0.0001f, "+5%");
            T.Equal(0, SoundRules.PickClip(1, 0.99), "1개");
            T.Equal(2, SoundRules.PickClip(3, 0.99), "3개 · 0.99");
            T.Equal(2, SoundRules.PickClip(3, 1.0), "3개 · 1.0 은 끝");
        });
        T.Add("소리 표 글자: 그룹 4가지 · 2D/3D, 모르는 글자는 거짓 · 번호대", () =>
        {
            T.True(SoundRules.TryParseGroup("Enemy", out var g) && g == SoundGroup.Enemy, "Enemy");
            T.True(SoundRules.TryParseGroup("Bgm", out g) && g == SoundGroup.Bgm, "Bgm");
            T.False(SoundRules.TryParseGroup("SFX", out g), "SFX");
            T.True(SoundRules.TryParseSpace("3D", out var s) && s == SoundSpace.ThreeD, "3D");
            T.False(SoundRules.TryParseSpace("3d", out s), "3d");
            T.True(SoundRules.NumberInGroup(247, SoundGroup.Enemy), "247 적");
            T.False(SoundRules.NumberInGroup(300, SoundGroup.Enemy), "300 은 플레이어");
        });
        T.Add("소리 다리: 옛 이름 찾기는 대소문자까지 같아야 맞음, 겹침 · 빈 이름은 문제로", () =>
        {
            var ix = new SoundLegacyIndex();
            ix.Add(200, new[] { "WolfBite" });
            ix.Add(201, new[] { "WolfBite", "" });
            T.True(ix.TryFind("WolfBite", out int n) && n == 200, "WolfBite → 200");
            T.False(ix.TryFind("wolfbite", out n), "소문자");
            T.False(ix.TryFind(null, out n), "null");
            T.Equal(2, ix.Problems.Count, "문제 수(겹침 1 · 빈 이름 1)");
        });

        T.Add("소리 표: 91줄(BGM 7 · UI 20 · 적 48 · 플레이어 16 — 1b-1 에서 UI 19종 더함), 이름표 · 번호 겹침 없음, 번호가 그룹 번호대 안", () =>
        {
            var rows = LoadTable();
            T.Equal(91, rows.Count, "줄 수");
            T.Equal(7, rows.Count(r => r.Group == "Bgm"), "BGM");
            T.Equal(20, rows.Count(r => r.Group == "UI"), "UI");
            T.Equal(48, rows.Count(r => r.Group == "Enemy"), "적");
            T.Equal(16, rows.Count(r => r.Group == "Player"), "플레이어");
            T.Equal(rows.Count, rows.Select(r => r.Id).Distinct().Count(), "이름표 겹침");
            T.Equal(rows.Count, rows.Select(r => r.Number).Distinct().Count(), "번호 겹침");
            foreach (var r in rows)
            {
                T.True(SoundRules.TryParseGroup(r.Group, out var g), $"{r.Id} 그룹 글자 {r.Group}");
                T.True(SoundRules.NumberInGroup(r.Number, g), $"{r.Id} 번호 {r.Number} 가 {r.Group} 번호대 밖");
                T.True(SoundRules.TryParseSpace(r.Space, out var sp), $"{r.Id} 2D/3D 글자 {r.Space}");
                T.True(r.Volume >= 0f && r.Volume <= 1f, $"{r.Id} 볼륨 {r.Volume}");
                T.True(r.Voices >= 0, $"{r.Id} voices");
                if (sp == SoundSpace.ThreeD) T.True(r.MinDistance > 0f && r.MinDistance < r.MaxDistance, $"{r.Id} 3D 거리");
            }
        });
        T.Add("소리 표 ↔ SoundId: 표 이름표마다 같은 번호의 SoundId, SoundId 마다 표 한 줄(None 빼고)", () =>
        {
            var rows = LoadTable();
            foreach (var r in rows)
            {
                T.True(Enum.TryParse<SoundId>(r.Id, out var id), $"SoundId 에 {r.Id} 없음");
                T.Equal(r.Number, (int)id, $"{r.Id} 번호");
            }
            var ids = new HashSet<string>(rows.Select(r => r.Id));
            foreach (SoundId id in Enum.GetValues(typeof(SoundId)))
                if (id != SoundId.None) T.True(ids.Contains(id.ToString()), $"표에 {id} 줄 없음");
        });
        T.Add("소리 표: 클립 파일이 Assets/Sound 에 모두 있음 · 옛 이름 겹침 0", () =>
        {
            var rows = LoadTable();
            string soundDir = Path.Combine(Root(), "Assets", "Sound");
            var ix = new SoundLegacyIndex();
            foreach (var r in rows)
            {
                T.True(r.Clips.Count > 0, $"{r.Id} 클립 없음");
                foreach (var c in r.Clips) T.True(File.Exists(Path.Combine(soundDir, c)), $"{r.Id} 클립 파일 없음: {c}");
                ix.Add(r.Number, r.Legacy);
            }
            T.Equal(0, ix.Problems.Count, "옛 이름 문제: " + string.Join(" / ", ix.Problems));
        });
        T.Add("소리 이름 규칙(L6): 새 소리는 Gen/<번호>_<id>.mp3 · Gen/ 밖 옛 파일은 규칙 밖", () =>
        {
            T.Equal("Gen/212_Tornado.mp3", SoundRules.GenClip(212, "Tornado"), "회오리");
            T.Equal("Gen/400_MainBGM.mp3", SoundRules.GenClip(400, "MainBGM"), "메인 곡");
            T.True(SoundRules.IsGenClipOk("Gen/212_Tornado.mp3", 212, "Tornado"), "맞는 이름");
            T.False(SoundRules.IsGenClipOk("Gen/205_WolfTornado.mp3", 212, "Tornado"), "다른 줄 이름");
            T.False(SoundRules.IsGenClipOk("Gen/212_Tornado.wav", 212, "Tornado"), "확장자 다름");
            T.True(SoundRules.IsGenClipOk("BossSFX/Thema1/회오리.wav", 212, "Tornado"), "옛 파일은 규칙 밖");
        });
        T.Add("소리 표(L6): Gen/ 클립은 모두 그 줄 이름 · 서로 겹치지 않음", () =>
        {
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var r in LoadTable())
                foreach (var c in r.Clips)
                {
                    T.True(SoundRules.IsGenClipOk(c, r.Number, r.Id), $"{r.Id} 새 소리 이름 틀림: {c} (규칙 {SoundRules.GenClip(r.Number, r.Id)})");
                    if (c.StartsWith(SoundRules.GenFolder, StringComparison.Ordinal)) T.True(seen.Add(c), $"새 소리 겹침: {c}");
                }
        });
        T.Add("소리 표(L6): 새 소리(Gen/) 아닌 줄은 탑 적 232 ~ 247 뿐", () =>
        {
            // [이유] 탑 적 16줄은 탑을 막아 둬서 이번에 새 소리를 받지 않음 (game-pipeline 결정 L6-17). 탑을 열 때 이 예외를 지운다.
            var old = LoadTable().Where(r => (r.Number < 232 || r.Number > 247) && r.Clips.Any(c => !c.StartsWith(SoundRules.GenFolder, StringComparison.Ordinal))).Select(r => r.Id).ToList();
            T.Equal(0, old.Count, "옛 클립 줄: " + string.Join(", ", old));
        });
        T.Add("소리 표: 지금 들리는 값 그대로 — WolfSlam 0.4(씬 실제), 빠졌던 17개 있음(0.4), 3D 는 5~30", () =>
        {
            var rows = LoadTable().ToDictionary(r => r.Id);
            T.Near(0.4f, rows["WolfSlam"].Volume, 0.0001f, "WolfSlam");
            foreach (var n in new[] { "WolfDash", "CatAttack", "EliteWolfAttack", "EliteWolfAttack2", "EliteWolfDie", "EliteWolfRoar", "MinionWolfAttack",
                                      "MinionSpiderAttack", "MinionBoneSpiderAttack", "EliteSpiderStomp", "BossSpiderAttack", "BossBoneSpiderAttack",
                                      "BossBoneSpiderUp", "BossBoneSpiderDown", "BossBoneSpiderDie", "BossBothSpiderRoar", "BossSpiderDie" })
            {
                T.True(rows.ContainsKey(n), $"빠졌던 {n}");
                T.Near(0.4f, rows[n].Volume, 0.0001f, $"{n} 볼륨");
            }
            T.Near(5f, rows["GreatSwordHit"].MinDistance, 0.0001f, "GS_002 가까이");
            T.Near(30f, rows["GreatSwordHit"].MaxDistance, 0.0001f, "GS_002 멀리");
            T.True(rows["DragonBreath"].Loop && rows["DragonWingFlap"].Loop, "반복 소리");
        });
        T.Add("소리 다리: 코드 · 애니메이션 이벤트의 옛 이름이 모두 표에 있음(알려진 빈칸 5개만 빠짐)", () =>
        {
            var ix = new SoundLegacyIndex();
            foreach (var r in LoadTable()) ix.Add(r.Number, r.Legacy);
            var used = UsedLegacyNames();
            T.True(used.Count >= 60, $"찾은 옛 이름 수 {used.Count}(너무 적음 — 찾기 식 확인)");
            var missing = used.Keys.Where(n => !ix.TryFind(n, out _)).OrderBy(n => n, StringComparer.Ordinal).ToList();
            var known = KnownBlanks.OrderBy(n => n, StringComparer.Ordinal).ToList();
            T.Equal(string.Join(",", known), string.Join(",", missing),
                    "표에 없는 옛 이름(어디: " + string.Join(" / ", missing.Select(m => m + "←" + used[m])) + ")");
        });
    }

    // ---- 표 읽기 ----
    private sealed class Row
    {
        public string Id; public int Number; public List<string> Legacy; public List<string> Clips;
        public string Group; public string Space; public float Volume; public bool Loop; public int Voices;
        public float MinDistance; public float MaxDistance;
    }

    private static List<Row> _table;
    private static List<Row> LoadTable()
    {
        if (_table != null) return _table;
        var doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(Root(), "Assets", "Sound", "SoundTable.json")));
        var list = new List<Row>();
        foreach (var e in doc.RootElement.GetProperty("rows").EnumerateArray())
            list.Add(new Row
            {
                Id = e.GetProperty("id").GetString(),
                Number = e.GetProperty("number").GetInt32(),
                Legacy = e.GetProperty("legacy").EnumerateArray().Select(x => x.GetString()).ToList(),
                Clips = e.GetProperty("clips").EnumerateArray().Select(x => x.GetString()).ToList(),
                Group = e.GetProperty("group").GetString(),
                Space = e.GetProperty("space").GetString(),
                Volume = e.GetProperty("volume").GetSingle(),
                Loop = e.GetProperty("loop").GetBoolean(),
                Voices = e.GetProperty("voices").GetInt32(),
                MinDistance = e.GetProperty("minDistance").GetSingle(),
                MaxDistance = e.GetProperty("maxDistance").GetSingle(),
            });
        return _table = list;
    }

    /// 저장소 루트: 실행 파일 위치에서 위로 올라가며 Assets 와 DevDocs 가 함께 있는 폴더
    private static string Root()
    {
        var d = new DirectoryInfo(AppContext.BaseDirectory);
        while (d != null && !(Directory.Exists(Path.Combine(d.FullName, "Assets")) && Directory.Exists(Path.Combine(d.FullName, "DevDocs")))) d = d.Parent;
        if (d == null) throw new Exception("저장소 루트를 못 찾음");
        return d.FullName;
    }

    /// 코드(Assets/Scripts, 새 Sound 폴더 제외)의 PlaySound/StopSound/PlayBGM/PlaySFX("이름") · clickSoundName = "이름",
    /// 애니메이션 이벤트(PlayWeaponSwingSound 의 data) — 빈 이름은 뺌(BGM 끄기 · 쌍검 빈 이벤트). 이름 → 처음 찾은 파일
    private static Dictionary<string, string> UsedLegacyNames()
    {
        var used = new Dictionary<string, string>(StringComparer.Ordinal);
        string root = Root();
        var call = new Regex("(?:PlaySound|StopSound|PlayBGM|PlaySFX)\\(\\s*\"([^\"]*)\"|clickSoundName\\s*=\\s*\"([^\"]*)\"");
        string scripts = Path.Combine(root, "Assets", "Scripts");
        string own = Path.Combine(scripts, "Sound") + Path.DirectorySeparatorChar;
        foreach (var f in Directory.EnumerateFiles(scripts, "*.cs", SearchOption.AllDirectories))
        {
            if (f.StartsWith(own, StringComparison.OrdinalIgnoreCase)) continue;
            foreach (Match m in call.Matches(File.ReadAllText(f)))
            {
                string n = m.Groups[1].Success ? m.Groups[1].Value : m.Groups[2].Value;
                if (n.Length > 0 && !used.ContainsKey(n)) used[n] = Path.GetFileName(f);
            }
        }
        var evt = new Regex("functionName: PlayWeaponSwingSound\\s*\\r?\\n\\s*data: *([^\\r\\n]*)");
        foreach (var f in Directory.EnumerateFiles(Path.Combine(root, "Assets"), "*", SearchOption.AllDirectories))
            {
                // 애니메이션 이벤트가 들어 있는 곳: FBX 설정(.fbx.meta, 대소문자 섞임) · 애니메이션 파일(.anim)
                if (!f.EndsWith(".fbx.meta", StringComparison.OrdinalIgnoreCase) && !f.EndsWith(".anim", StringComparison.OrdinalIgnoreCase)) continue;
                string text = File.ReadAllText(f);
                if (!text.Contains("PlayWeaponSwingSound")) continue;
                foreach (Match m in evt.Matches(text))
                {
                    string n = m.Groups[1].Value.Trim();
                    if (n.Length > 0 && !used.ContainsKey(n)) used[n] = Path.GetFileName(f);
                }
            }
        return used;
    }
}
