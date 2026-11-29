using UnityEngine;

/// <summary>
/// [역할] 소리를 부르는 입구(어디서나 한 줄): 새 이름표로 부르기(1b ~) · 옛 글자 이름으로 부르기(다리).
/// [이유] 부르는 쪽이 재생기(SoundPlayer)가 있는지 신경 쓰지 않게 — 처음 부르면 재생기가 스스로 생기고, 게임이 끝나는 중이면 조용히 넘어감.
/// [근거] 사운드 전면 개편 명세 S10 · S11 · 3.1
/// </summary>
public static class SoundFx
{
    public static void Play(SoundId id) { var p = SoundPlayer.Instance; if (p != null) p.Play(id); }
    public static void PlayAt(SoundId id, Vector3 position, float volumeScale = 1f) { var p = SoundPlayer.Instance; if (p != null) p.PlayAt(id, position, volumeScale); }
    public static void Stop(SoundId id) { var p = SoundPlayer.Instance; if (p != null) p.Stop(id); }
    public static void PlayBgm(SoundId id) { var p = SoundPlayer.Instance; if (p != null) p.PlayBgm(id); }
    public static void StopBgm() { var p = SoundPlayer.Instance; if (p != null) p.StopBgm(); }
    /// UI 소리(1b): 같은 프레임에 여럿이면 하나만 남(확인 클릭 + 성공 + 닫기 → 성공, 명세 S16)
    public static void PlayUI(SoundId id) { var p = SoundPlayer.Instance; if (p != null) p.RequestUI(id); }

    // ── 다리: 옛 SoundManager · SFXManager 가 부름(명세 S10). 1c · 1d 에서 코드 호출을 새 이름표로 옮긴다 ──
    public static void PlayLegacy(string name) { var p = SoundPlayer.Instance; if (p != null) p.PlayLegacy(name); }
    public static void StopLegacy(string name) { var p = SoundPlayer.Instance; if (p != null) p.StopLegacy(name); }
    public static void PlayLegacyAt(string name, Vector3 position, float volumeScale) { var p = SoundPlayer.Instance; if (p != null) p.PlayLegacyAt(name, position, volumeScale); }
    public static void PlayBgmLegacy(string name) { var p = SoundPlayer.Instance; if (p != null) p.PlayBgmLegacy(name); }
}
