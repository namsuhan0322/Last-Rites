using UnityEditor;

/// <summary>
/// [역할] 에디터가 켜지거나 스크립트를 다시 불러올 때 전역 스타일을 셰이더에 넣는다(씬 뷰도 같은 모습).
/// [이유] 게임 시작 때만 넣으면(ShaderLookGlobals) 에디터 씬 뷰에서는 기본값으로 보여서.
/// [근거] 셰이더 통일 명세 L11 "에디터·게임 시작 때 자동 적용"
/// </summary>
[InitializeOnLoad]
public static class ShaderLookStyleLoader
{
    static ShaderLookStyleLoader()
    {
        EditorApplication.delayCall += () =>
        {
            var s = AssetDatabase.LoadAssetAtPath<ShaderLookStyle>(ShaderLookStyle.AssetPath);
            if (s != null) ShaderLookGlobals.Apply(s);
        };
    }
}
