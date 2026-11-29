using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

/// <summary>
/// [역할] 실제 소리 표(Resources/Sound/SoundBank): 소리마다 이름표 · 옛 이름 · 클립 · 그룹 · 2D/3D · 크기 · 반복 · 동시 재생 수 · 간격,
///        그리고 믹서와 그룹 4개(UI · 적 · 플레이어 · BGM) 참조.
/// [이유] 소리 목록 원본은 Assets/Sound/SoundTable.json 이고, 에디터 메뉴 "SuHan/Sound/2 소리 표 만들기"가 이 자산을 다시 만든다(전역 9장).
///        Inspector 에서 크기를 맞췄으면 그 숫자를 json 으로 옮겨야 다음에 메뉴를 눌러도 남는다.
/// [근거] 사운드 전면 개편 명세 S11 · 3.1 · 3.2
/// </summary>
public class SoundBank : ScriptableObject
{
    public const string ResourcePath = "Sound/SoundBank";           // Resources.Load 경로
    public const string AssetPath = "Assets/Resources/Sound/SoundBank.asset";

    [System.Serializable]
    public class Entry
    {
        public SoundId id;
        public string[] legacy = new string[0];   // 옛 글자 이름(다리, 명세 S10)
        public AudioClip[] clips = new AudioClip[0];
        public SoundGroup group;
        public SoundSpace space;
        [Range(0f, 1f)] public float volume = 1f;
        public float pitch = 1f;
        public float pitchJitter;                 // 음높이 흔들림(0 = 없음)
        public bool loop;
        public int voices = 1;                    // 같은 소리 동시 재생 수(0 = 제한 없음)
        public float minInterval;                 // 같은 소리 최소 간격(초, 0 = 없음)
        public float minDistance = 5f;            // 3D 만
        public float maxDistance = 30f;
    }

    public AudioMixer mixer;
    public AudioMixerGroup uiGroup, enemyGroup, playerGroup, bgmGroup;
    public List<Entry> entries = new List<Entry>();

    public AudioMixerGroup GroupFor(SoundGroup g)
    {
        switch (g)
        {
            case SoundGroup.UI: return uiGroup;
            case SoundGroup.Enemy: return enemyGroup;
            case SoundGroup.Player: return playerGroup;
            default: return bgmGroup;
        }
    }
}
