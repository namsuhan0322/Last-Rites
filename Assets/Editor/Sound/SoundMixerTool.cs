using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;

/// <summary>
/// [역할] 메뉴 "SuHan/Sound/1 믹서 그룹 만들기": AudioMixer 의 SFX 아래에 UI · Enemy · Player 그룹을 만든다(이미 있으면 건너뜀).
/// [이유] 유니티는 믹서 그룹을 코드로 만드는 공개 기능이 없다. 믹서 창의 "+" 가 쓰는 에디터 내부 기능
///        (AudioMixerController.CreateNewGroup · AddChildToParent · AddGroupToCurrentView)을 리플렉션으로 부른다.
///        내부 기능을 못 찾으면 아무것도 바꾸지 않고 "믹서 창에서 손으로 만들어 주세요" 를 띄운다(명세 R1).
///        저장은 이 믹서 자산만(SaveAssetIfDirty) — 공용 저장이 다른 곳에서 바뀐 에셋까지 저장하지 않게(이펙트 단계 E20 과 같은 규칙).
/// [근거] 사운드 전면 개편 명세 S9 · S11 · R1
/// </summary>
public static class SoundMixerTool
{
    public const string MixerPath = "Assets/AudioMixer/AudioMixer.mixer";
    private static readonly string[] Children = { "UI", "Enemy", "Player" };

    [MenuItem("SuHan/Sound/1 믹서 그룹 만들기")]
    public static void Run()
    {
        if (EditorApplication.isPlaying) { EditorUtility.DisplayDialog("믹서 그룹", "Play 를 끄고 눌러 주세요.", "확인"); return; }
        var mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath);
        if (mixer == null) { EditorUtility.DisplayDialog("믹서 그룹", "믹서가 없습니다: " + MixerPath, "확인"); return; }
        var sfx = FindGroup(mixer, "SFX");
        if (sfx == null) { EditorUtility.DisplayDialog("믹서 그룹", "SFX 그룹이 없습니다.", "확인"); return; }

        var ctrlType = Type.GetType("UnityEditor.Audio.AudioMixerController, UnityEditor.CoreModule")
                    ?? Type.GetType("UnityEditor.Audio.AudioMixerController, UnityEditor");
        var groupType = Type.GetType("UnityEditor.Audio.AudioMixerGroupController, UnityEditor.CoreModule")
                     ?? Type.GetType("UnityEditor.Audio.AudioMixerGroupController, UnityEditor");
        const BindingFlags F = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        var create = ctrlType?.GetMethod("CreateNewGroup", F, null, new[] { typeof(string), typeof(bool) }, null);
        var addChild = groupType == null ? null : ctrlType?.GetMethod("AddChildToParent", F, null, new[] { groupType, groupType }, null);
        var addView = groupType == null ? null : ctrlType?.GetMethod("AddGroupToCurrentView", F, null, new[] { groupType }, null);
        if (create == null || addChild == null || addView == null || !ctrlType.IsInstanceOfType(mixer))
        {
            string msg = "유니티 내부 기능을 찾지 못해 바꾸지 않았습니다.\n믹서 창(Window > Audio > Audio Mixer)에서 SFX 를 고르고 + 로 UI · Enemy · Player 를 만들어 주세요.";
            Debug.LogWarning("[SoundMixerTool] " + msg.Replace('\n', ' '));
            EditorUtility.DisplayDialog("믹서 그룹", msg, "확인");
            return;
        }

        int made = 0, kept = 0;
        foreach (var name in Children)
        {
            if (FindGroup(mixer, name) != null) { kept++; continue; }
            var g = create.Invoke(mixer, new object[] { name, false });
            addChild.Invoke(mixer, new[] { g, (object)sfx });
            addView.Invoke(mixer, new[] { g });
            made++;
        }
        if (made > 0) { EditorUtility.SetDirty(mixer); AssetDatabase.SaveAssetIfDirty(mixer); }

        string tree = string.Join(" · ", Children.Select(n => n + (FindGroup(mixer, n) != null && IsUnder(mixer, n, "SFX") ? "(SFX 아래)" : "(없음)")));
        string report = $"새로 만듦 {made} · 이미 있음 {kept}\n{tree}";
        Debug.Log("[SoundMixerTool] " + report.Replace('\n', ' '));
        EditorUtility.DisplayDialog("믹서 그룹", report, "확인");
    }

    /// 이름이 정확히 같은 그룹. FindMatchingGroups 는 경로의 일부 글자로 찾으므로(모든 경로가 "Master" 로 시작) 모두 받은 뒤 이름으로 다시 거름
    public static AudioMixerGroup FindGroup(AudioMixer mixer, string name)
        => mixer.FindMatchingGroups("Master").FirstOrDefault(g => g.name == name);

    private static bool IsUnder(AudioMixer mixer, string child, string parent)
        => mixer.FindMatchingGroups(parent + "/" + child).Any(g => g.name == child);
}
