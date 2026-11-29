using UnityEngine;

/// <summary>
/// [역할] 유화풍 전역 스타일 값(그림자 색·경계 색·램프 위치·붓 자국 세기·무늬·테두리·환경광·하이라이트) 한 벌.
/// [이유] 그림자 색·경계 색을 한곳에 두어 맵마다 따로 놀지 않게 하고(통일감), Play 중 조절 창에서 바로 바꾸려고.
/// [근거] 셰이더 통일 명세 L11·L21, 3.2. 게임 시작 때 읽어야 해서 Resources 폴더에 둔다(보충 B1).
/// </summary>
[CreateAssetMenu(menuName = "SuHan/ShaderLook Style", fileName = "ShaderLookStyle")]
public class ShaderLookStyle : ScriptableObject
{
    public const string ResourceName = "ShaderLookStyle";                         // Resources.Load 이름
    public const string AssetPath = "Assets/ShaderLook/Resources/ShaderLookStyle.asset";

    [Header("빛 램프 (그림자 → 경계 → 흰색)")]
    public Color shadowColor = new Color(0.52f, 0.46f, 0.60f);   // 밝은 보랏빛 그림자(질문 1-2 시안)
    public Color midColor = new Color(0.80f, 0.64f, 0.62f);      // 경계의 따뜻한 색
    [Range(0f, 1f)] public float rampShadow = 0.05f;
    [Range(0f, 1f)] public float rampMid = 0.22f;
    [Range(0f, 1f)] public float rampLit = 0.50f;

    [Header("붓 자국")]
    [Range(0f, 1f)] public float brushStrength = 0.35f;
    public Texture2D brushTexture;                                // T_BrushStrokes.png

    [Header("흰 테두리 (캐릭터)")]
    public Color rimColor = new Color(1.0f, 0.95f, 0.85f);
    [Range(0f, 1f)] public float rimStart = 0.80f;
    [Range(0f, 1f)] public float rimEnd = 0.93f;

    [Header("환경광 · 하이라이트")]
    [Range(0f, 2f)] public float ambientStrength = 1.0f;
    [Range(0f, 1f)] public float highlightStrength = 0.3f;

    private void OnValidate() => ShaderLookGlobals.Apply(this);   // 인스펙터에서 바꾸면 바로 반영
}
