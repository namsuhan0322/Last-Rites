using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// [역할] 볼륨 프로필 값 복사 도우미: 한 프로필의 효과 값을 다른 프로필로 옮기고, "옛 기본 + 옛 씬" 을 합친 임시 프로필을 만든다.
/// [이유] F9·진열장의 "지금" 화면(옛 후처리)을 실행 중에만 만들고, 되돌리기 메뉴가 기본 프로필 값을 백업에서 되살리려고.
/// [근거] 셰이더 통일 명세 L17·L20, 3.5·3.6
/// </summary>
public static class ShaderLookVolumes
{
    /// 바탕(모든 값) 위에 덮개(덮어쓴 값만)를 올린 새 프로필 — 파일로 저장하지 않음
    public static VolumeProfile Merge(VolumeProfile baseProfile, VolumeProfile overlay)
    {
        var result = ScriptableObject.CreateInstance<VolumeProfile>();
        result.name = "ShaderLook 옛 볼륨(실행 중)";
        CopyInto(result, baseProfile, false);
        if (overlay != null) CopyInto(result, overlay, true);
        return result;
    }

    /// src 의 효과 값을 dst 로. onlyOverridden 이면 src 에서 덮어쓴 값만. 반환 = dst 에 새로 더한 효과 수
    public static int CopyInto(VolumeProfile dst, VolumeProfile src, bool onlyOverridden)
    {
        if (dst == null || src == null) return 0;
        int added = 0;
        foreach (var sc in src.components)
        {
            if (sc == null) continue;
            var type = sc.GetType();
            if (!dst.TryGet(type, out VolumeComponent dc)) { dc = dst.Add(type, false); added++; }
            dc.active = sc.active;
            for (int i = 0; i < sc.parameters.Count && i < dc.parameters.Count; i++)
            {
                var sp = sc.parameters[i];
                if (onlyOverridden && !sp.overrideState) continue;
                dc.parameters[i].SetValue(sp);
                dc.parameters[i].overrideState = sp.overrideState;
            }
        }
        return added;
    }
}
