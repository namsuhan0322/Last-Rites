using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;

/// <summary>
/// [역할] 메뉴 "SuHan/Sound/2 소리 표 만들기": 소리 목록 원본 Assets/Sound/SoundTable.json 을 읽어
///        실제 소리 표 Assets/Resources/Sound/SoundBank.asset 를 만든다(이미 있으면 내용을 새로 채움 — 자산 guid 는 그대로).
///        믹서 그룹 UI · Enemy · Player 가 아직 없으면 SFX 로 대신 넣고 알린다(메뉴 1 을 먼저 누르면 됨).
/// [이유] 숫자 원본을 json 한곳에 두고 메뉴 한 번으로 다시 만든다(전역 9장). 저장은 이 자산만(SaveAssetIfDirty).
///        L6 부터 소리 표 원본은 이 json 이다 — 새 소리(Gen/) 경로 · 값은 json 을 고친다.
///        DevDocs/Tools/sound/make_sound_table.py 로 json 을 다시 만들면 새 소리 경로가 옛 파일로 돌아가니 돌리지 말 것.
/// [근거] 사운드 전면 개편 명세 S11 · S12 · 3.2 · game-pipeline L6-3 · L6-12
/// </summary>
public static class SoundBankBuilder
{
    public const string TablePath = "Assets/Sound/SoundTable.json";

    // json 읽기용(JsonUtility) — public 이라야 "할당 안 됨" 경고(CS0649)가 안 남
    [Serializable] public class TableJson { public RowJson[] rows; }
    [Serializable]
    public class RowJson
    {
        public string id; public int number; public string[] legacy; public string[] clips; public string group; public string space;
        public float volume = 1f; public float pitch = 1f; public float pitchJitter; public bool loop; public int voices = 1;
        public float minInterval; public float minDistance; public float maxDistance; public string note;
    }

    [MenuItem("SuHan/Sound/2 소리 표 만들기")]
    public static void Run()
    {
        if (EditorApplication.isPlaying) { EditorUtility.DisplayDialog("소리 표", "Play 를 끄고 눌러 주세요.", "확인"); return; }
        if (!File.Exists(TablePath)) { EditorUtility.DisplayDialog("소리 표", "소리 목록이 없습니다: " + TablePath, "확인"); return; }
        var table = JsonUtility.FromJson<TableJson>(File.ReadAllText(TablePath));
        var problems = new List<string>();

        var mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(SoundMixerTool.MixerPath);
        AudioMixerGroup sfx = mixer != null ? SoundMixerTool.FindGroup(mixer, "SFX") : null;
        AudioMixerGroup bgm = mixer != null ? SoundMixerTool.FindGroup(mixer, "BGM") : null;
        AudioMixerGroup Child(string name)
        {
            var g = mixer != null ? SoundMixerTool.FindGroup(mixer, name) : null;
            if (g == null) { problems.Add($"믹서 그룹 {name} 없음 → SFX 로 대신(메뉴 1 먼저)"); g = sfx; }
            return g;
        }
        if (mixer == null) problems.Add("믹서 없음: " + SoundMixerTool.MixerPath);

        var bank = AssetDatabase.LoadAssetAtPath<SoundBank>(SoundBank.AssetPath);
        bool created = bank == null;
        if (created)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(SoundBank.AssetPath));
            bank = ScriptableObject.CreateInstance<SoundBank>();
            AssetDatabase.CreateAsset(bank, SoundBank.AssetPath);
        }
        bank.mixer = mixer;
        bank.uiGroup = Child("UI");
        bank.enemyGroup = Child("Enemy");
        bank.playerGroup = Child("Player");
        bank.bgmGroup = bgm;
        if (bgm == null) problems.Add("믹서 그룹 BGM 없음");

        bank.entries.Clear();
        int clipCount = 0, missingClips = 0;
        foreach (var r in table.rows)
        {
            if (!Enum.TryParse<SoundId>(r.id, out var id) || (int)id != r.number) { problems.Add($"이름표 · 번호가 SoundId 와 다름: {r.id} {r.number}"); continue; }
            if (!SoundRules.TryParseGroup(r.group, out var group)) { problems.Add($"{r.id} 그룹 글자 {r.group}"); continue; }
            if (!SoundRules.TryParseSpace(r.space, out var space)) { problems.Add($"{r.id} 2D/3D 글자 {r.space}"); continue; }
            var clips = new List<AudioClip>();
            foreach (var c in r.clips ?? new string[0])
            {
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sound/" + c);
                if (clip == null) { problems.Add($"{r.id} 클립 없음: {c}"); missingClips++; } else { clips.Add(clip); clipCount++; }
            }
            bank.entries.Add(new SoundBank.Entry
            {
                id = id, legacy = r.legacy ?? new string[0], clips = clips.ToArray(), group = group, space = space,
                volume = r.volume, pitch = r.pitch, pitchJitter = r.pitchJitter, loop = r.loop, voices = r.voices,
                minInterval = r.minInterval, minDistance = r.minDistance, maxDistance = r.maxDistance,
            });
        }
        EditorUtility.SetDirty(bank);
        AssetDatabase.SaveAssetIfDirty(bank);

        var by = new Dictionary<SoundGroup, int>();
        foreach (var e in bank.entries) by[e.group] = (by.TryGetValue(e.group, out var n) ? n : 0) + 1;
        string groups = string.Join(" · ", new[] { SoundGroup.UI, SoundGroup.Enemy, SoundGroup.Player, SoundGroup.Bgm }
                                             .Select(g => $"{g} {(by.TryGetValue(g, out var n) ? n : 0)}"));
        string report = $"{(created ? "새로 만듦" : "다시 채움")} — 줄 {bank.entries.Count} / 표 {table.rows.Length} · 클립 {clipCount} · 없는 클립 {missingClips}\n" +
                        $"그룹: {groups}\n믹서 연결: UI {Name(bank.uiGroup)} · 적 {Name(bank.enemyGroup)} · 플레이어 {Name(bank.playerGroup)} · BGM {Name(bank.bgmGroup)}\n" +
                        (problems.Count == 0 ? "문제 0" : "문제 " + problems.Count + ":\n- " + string.Join("\n- ", problems));
        Debug.Log("[SoundBankBuilder] " + report.Replace("\n", " | "));
        EditorUtility.DisplayDialog("소리 표", report, "확인");
    }

    private static string Name(AudioMixerGroup g) => g != null ? g.name : "(없음)";
}
