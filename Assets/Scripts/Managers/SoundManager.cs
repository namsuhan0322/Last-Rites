using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

#region 사운드 클래스
[System.Serializable]
public class Sound
{
    public string name;
    public AudioClip clip;

    [Range(0f, 1f)]
    public float volume = 1.0f;

    [Range(0.1f, 3f)]
    public float pitch = 1.0f;
    public bool loop;
    public AudioMixerGroup mixerGroup;

    [HideInInspector]
    public AudioSource source;
}

#endregion

/// <summary>
/// [역할] (사운드 개편 1a 부터 다리) 옛 글자 이름 호출 PlaySound · StopSound · PlayBGM 을 받아 새 공통 틀(SoundFx → SoundPlayer)로 넘긴다.
/// [이유] 코드 92곳과 애니메이션 이벤트가 이 이름으로 소리를 부른다. 1c · 1d 에서 코드 호출을 새 이름표로 옮기고, 다 옮기면 거둔다(명세 D4).
///        sounds 목록은 프리팹 · MainScene 에 남은 옛 데이터 — 이제 재생기를 만들지 않음(소리 표는 Assets/Sound/SoundTable.json).
/// [근거] 사운드 전면 개편 명세 S10 · S12 · 3.1
/// </summary>
public class SoundManager : SingletonMono<SoundManager>
{
    #region 레퍼런스
    protected override bool DontDestroy => true;

    [Header("References")]
    public List<Sound> sounds = new List<Sound>();
    public AudioMixer audioMixer;

    #endregion

    #region 초기화
    protected override void Awake()
    {
        base.Awake();

        // (사운드 개편 1a) 이 목록으로 재생기를 만들지 않음 — 소리는 SoundPlayer 가 소리 표로 낸다(명세 S10)

        Debug.Log($"SoundManager Awake {Time.realtimeSinceStartup}");
    }

    #endregion

    #region 사운드

    // 일반 효과음 재생용
    public void PlaySound(string name)
    {
        SoundFx.PlayLegacy(name);   // 다리(사운드 개편 1a) — 없는 이름은 지금과 같은 경고 "사운드 : 이름 없습니다."
    }

    // 특정 사운드 정지용
    public void StopSound(string name)
    {
        SoundFx.StopLegacy(name);   // 다리(사운드 개편 1a)
    }

    // BGM 전용 재생기 (기존 BGM을 다 끄고 새 BGM을 틉니다)
    public void PlayBGM(string name)
    {
        SoundFx.PlayBgmLegacy(name);   // 다리(사운드 개편 1a) — 지금처럼 반복 소리를 다 끄고 틂, 빈 이름은 끄기(명세 3.3)
    }

    #endregion
}