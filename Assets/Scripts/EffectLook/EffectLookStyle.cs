using TMPro;
using UnityEngine;

/// <summary>
/// [역할] 이펙트 밝기·색 맞추기가 실행 중에 쓰는 에셋 묶음(Resources): 기 모으기 화면 가장자리 재질 · 약점 글자 한글 글꼴.
/// [이유] 기 모으기 경고는 코드가 그때그때 만드는 화면 UI 라 프리팹 칸으로 연결할 곳이 없음 → Resources 에 하나 두고 읽음
///        (빌드에 재질 · 셰이더 · 글꼴이 함께 들어가게). TMP 기본 글꼴(LiberationSans)에는 한글이 없어 글꼴을 따로 연결함.
/// [근거] 이펙트 밝기·색 맞추기 명세 3.1 · 3.5 · 계획 부분 4a. 셰이더 통일의 Resources 스타일 자산(ShaderLookStyle)과 같은 방식.
///        메뉴 "SuHan/EffectLook/1 범위 표시 만들기 + 연결" 이 Assets/EffectLook/Resources/EffectLookStyle.asset 을 만들고 채움.
/// </summary>
public class EffectLookStyle : ScriptableObject
{
    public const string ResourceName = "EffectLookStyle";
    public const string AssetPath = "Assets/EffectLook/Resources/EffectLookStyle.asset";

    [Tooltip("기 모으기 화면 가장자리 재질(Last-Rites/UI/EdgeWarning)")]
    public Material edgeWarningMaterial;
    [Tooltip("약점 글자 한글 글꼴(TMP)")]
    public TMP_FontAsset labelFont;

    private static EffectLookStyle _cached;

    /// Resources 에서 한 번 읽어 둠(없으면 null — 부품이 대신 할 것을 정함)
    public static EffectLookStyle Load()
    {
        if (_cached == null) _cached = Resources.Load<EffectLookStyle>(ResourceName);
        return _cached;
    }
}
