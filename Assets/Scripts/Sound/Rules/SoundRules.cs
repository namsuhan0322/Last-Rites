using System;
using System.Collections.Generic;

/// <summary>
/// [역할] 소리가 어느 믹서 그룹으로 가는지(UI · 적 · 플레이어 · BGM).
/// [근거] 사운드 전면 개편 명세 S9(질문 9 "A") — SFX 아래 UI · 적 · 플레이어, BGM 은 따로
/// </summary>
public enum SoundGroup { UI = 0, Enemy = 1, Player = 2, Bgm = 3 }

/// <summary>
/// [역할] 2D(화면 소리) / 3D(위치 소리).
/// [근거] 명세 3.2 — SoundManager 줄은 2D, SFXManager 줄은 3D(지금과 같게)
/// </summary>
public enum SoundSpace { TwoD = 0, ThreeD = 1 }

/// <summary>
/// [역할] 소리 공통 틀의 판정 규칙(엔진 없음): 볼륨 칸(0~10) → dB, 언제 게임 소리를 멈추는지, 그룹별 일시정지 무시,
///        빈 BGM 이름, 같은 소리 동시 재생 수 · 최소 간격, 음높이 흔들림, 표 글자(그룹 · 2D/3D) 읽기,
///        새 소리 파일 이름(GenClip — L6 ElevenLabs 로 새로 만든 소리).
/// [이유] 재생기(SoundPlayer)는 엔진에 묶여 있어 엔진 밖에서 테스트할 수 없다. 판단만 여기 모아 dotnet 테스트로 확인한다(전역 8장).
/// [근거] 사운드 전면 개편 명세 S11 · S13 · 3.1 · 3.3 · game-pipeline L6-12 (새 소리 이름)
/// </summary>
public static class SoundRules
{
    public const int VolumeSteps = 10;     // 설정창 슬라이더 칸 수(SaveData 의 0~10 정수)
    public const float MinDb = -80f;       // 지금 MixerController 식 Log10(Max(0.0001, v)) × 20 의 0 칸 값과 같음

    /// 볼륨 칸(0~10) → 믹서 dB. 지금 MixerController.UpdateMixer 와 같은 값(0 → −80, 5 → 약 −6.02, 10 → 0)
    public static float StepToDb(int step)
    {
        if (step <= 0) return MinDb;
        if (step > VolumeSteps) step = VolumeSteps;
        return (float)(Math.Log10(step / (double)VolumeSteps) * 20.0);
    }

    /// 시간이 멈추면(timeScale 0) 게임 소리를 멈춘다. 슬로 모션(0.15 등)은 멈추지 않음(명세 3.3)
    public static bool ShouldPauseGame(float timeScale) => timeScale <= 0f;

    /// 게임 소리를 멈출 때도 계속 나는 그룹: UI(일시정지 창 클릭음) · BGM(음악은 끊기지 않음)
    public static bool IgnoresPause(SoundGroup group) => group == SoundGroup.UI || group == SoundGroup.Bgm;

    /// BGM 이름이 비면 "끄기"(로딩 씬의 PlayBGM("") — 예전엔 "사운드 :  없습니다" 경고가 났음)
    public static bool IsStopBgm(string name) => string.IsNullOrWhiteSpace(name);

    public enum VoiceAction { Play, RestartOldest }

    /// 같은 소리가 이미 voices 개 나고 있으면 가장 오래된 것을 다시 틂(voices 1 = 지금 SoundManager 처럼 "앞 소리 끊고 다시"),
    /// voices 0 = 제한 없음(재생기 풀 크기까지 — 지금 SFXManager 처럼)
    public static VoiceAction DecideVoice(int playingSameSound, int voices)
        => voices > 0 && playingSameSound >= voices ? VoiceAction.RestartOldest : VoiceAction.Play;

    /// 최소 간격이 지났는지(minInterval 0 = 늘 통과). lastTime 은 처음엔 음의 무한대
    public static bool IntervalPassed(float lastTime, float now, float minInterval)
        => minInterval <= 0f || now - lastTime >= minInterval;

    /// 음높이: 기본값 × (1 ± 흔들림). random01 은 0~1
    public static float PickPitch(float basePitch, float jitter, double random01)
        => basePitch * (1f + (float)((random01 * 2.0 - 1.0) * jitter));

    /// 클립 여러 개 중 하나(random01 0~1 → 0 ~ count-1)
    public static int PickClip(int count, double random01)
    {
        if (count <= 1) return 0;
        int i = (int)(random01 * count);
        return i >= count ? count - 1 : (i < 0 ? 0 : i);
    }

    /// 표의 그룹 글자 → 그룹("UI" · "Enemy" · "Player" · "Bgm")
    public static bool TryParseGroup(string text, out SoundGroup group)
    {
        switch (text)
        {
            case "UI": group = SoundGroup.UI; return true;
            case "Enemy": group = SoundGroup.Enemy; return true;
            case "Player": group = SoundGroup.Player; return true;
            case "Bgm": group = SoundGroup.Bgm; return true;
            default: group = SoundGroup.UI; return false;
        }
    }

    /// 표의 2D/3D 글자 → SoundSpace("2D" · "3D")
    public static bool TryParseSpace(string text, out SoundSpace space)
    {
        switch (text)
        {
            case "2D": space = SoundSpace.TwoD; return true;
            case "3D": space = SoundSpace.ThreeD; return true;
            default: space = SoundSpace.TwoD; return false;
        }
    }

    /// 그룹별 이름표 번호대(UI 100 · 적 200 · 플레이어 300 · BGM 400, 각 100칸)
    public static int GroupBase(SoundGroup group) => 100 + 100 * (int)group;
    public static bool NumberInGroup(int number, SoundGroup group) => number >= GroupBase(group) && number < GroupBase(group) + 100;

    /// 새 소리 폴더(Assets/Sound 아래) — L6 에 ElevenLabs 로 새로 만든 소리는 줄마다 파일 하나 "Gen/<번호>_<id>.mp3"
    public const string GenFolder = "Gen/";

    /// 줄의 새 소리 파일 이름(표 clips 칸 꼴 — Assets/Sound 기준). 예: 212 · Tornado → "Gen/212_Tornado.mp3"
    public static string GenClip(int number, string id) => GenFolder + number + "_" + id + ".mp3";

    /// 표 클립이 새 소리 이름 규칙에 맞는지: Gen/ 밖(옛 파일)은 이 규칙 밖이라 참, Gen/ 안이면 그 줄의 GenClip 과 같아야 참
    public static bool IsGenClipOk(string clip, int number, string id)
        => clip == null || !clip.StartsWith(GenFolder, StringComparison.Ordinal) || clip == GenClip(number, id);
}

/// <summary>
/// [역할] 옛 글자 이름 → 이름표 번호 찾기(다리). 겹치는 옛 이름 · 빈 이름을 문제로 모은다.
/// [이유] 코드 92곳과 애니메이션 이벤트가 옛 글자 이름으로 소리를 부른다(명세 S10). 예전 SoundManager 처럼 대소문자까지 같아야 맞음.
/// [근거] 명세 S10 · 3.1
/// </summary>
public sealed class SoundLegacyIndex
{
    private readonly Dictionary<string, int> _map = new Dictionary<string, int>(StringComparer.Ordinal);
    public readonly List<string> Problems = new List<string>();

    public int Count => _map.Count;

    public void Add(int number, IEnumerable<string> legacyNames)
    {
        if (legacyNames == null) return;
        foreach (var name in legacyNames)
        {
            if (string.IsNullOrWhiteSpace(name)) { Problems.Add($"빈 옛 이름(번호 {number})"); continue; }
            if (_map.TryGetValue(name, out int other)) { Problems.Add($"옛 이름 겹침: {name} (번호 {other} · {number})"); continue; }
            _map.Add(name, number);
        }
    }

    public bool TryFind(string name, out int number)
    {
        number = 0;
        return name != null && _map.TryGetValue(name, out number);
    }
}
