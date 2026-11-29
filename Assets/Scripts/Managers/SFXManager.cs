using UnityEngine;
using System.Collections.Generic;
using UnityEngine.Audio;

/// <summary>
/// [역할] (사운드 개편 1a 부터 다리) 옛 위치 소리 호출 PlaySFX("GS_001", 위치) 를 받아 새 공통 틀(SoundFx → SoundPlayer 3D 풀)로 넘긴다.
/// [이유] 무기 소리가 애니메이션 이벤트(PlayWeaponSwingSound)로 이 이름을 넘긴다. 1d 에서 코드 호출을 새 이름표로 옮기고, 다 옮기면 거둔다(명세 D4).
///        soundDataList · poolSize 는 프리팹에 남은 옛 데이터 — 이제 풀을 만들지 않음(3D 풀은 SoundPlayer, 크기 15 · 거리 5 ~ 30 그대로).
/// [근거] 사운드 전면 개편 명세 S10 · S12 · 3.1
/// </summary>
public class SFXManager : SingletonMono<SFXManager>
{
    protected override bool DontDestroy => true;

    [Header("사운드 풀 세팅 (옛 데이터, 사운드 개편 1a 부터 안 씀)")]
    public int poolSize = 15;

    [Header("사운드 클립 딕셔너리 (옛 데이터, 사운드 개편 1a 부터 안 씀)")]
    public List<SoundData> soundDataList;

    protected override void Awake()
    {
        base.Awake();
    }

    public void PlaySFX(string soundID, Vector3 position, float volume = 1f)
    {
        SoundFx.PlayLegacyAt(soundID, position, volume);   // 다리 — 없는 이름은 지금과 같은 경고 "[SFXManager] 이름 클립을 찾을 수 없습니다!"
    }
}

[System.Serializable]
public class SoundData
{
    public string soundID;
    public AudioClip clip;
    public AudioMixerGroup mixerGroup;
}