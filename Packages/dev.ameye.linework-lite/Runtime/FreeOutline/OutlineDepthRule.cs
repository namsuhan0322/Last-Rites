namespace LineworkLite.FreeOutline
{
    // [L1] 아웃라인 패스가 붙일 깊이를 고르는 길 (결정 L1-21)
    internal enum OutlineDepthPath
    {
        CameraDepth,     // 색 · 깊이의 MSAA 수가 같음 — 카메라 깊이를 그대로 붙임
        CopyWithoutMsaa, // 색만 MSAA 없음 (깊이는 MSAA) — 카메라 깊이를 MSAA 없는 임시 깊이로 복사해 붙임
        Skip             // 그 밖의 어긋남 — 붙이지 않음
    }

    /// <summary>
    /// [역할] 화면 색 · 카메라 깊이의 MSAA 샘플 수로 아웃라인 패스의 깊이 길을 고른다 (엔진 참조 없음).
    /// [이유] 유니티 6000.6 (URP 17.6) 은 후처리 뒤 색을 MSAA 없이 만들 수 있어, MSAA 수가 다른 색 · 깊이를 한 패스에 붙이면
    ///        렌더 그래프 오류가 난다. 깊이 복사본은 늘 MSAA 없음이라 색이 MSAA 없음일 때만 맞출 수 있다.
    /// [근거] game-pipeline 결정 L1-21
    /// </summary>
    internal static class OutlineDepthRule
    {
        // [L1] 샘플 수 0 과 1 은 모두 "MSAA 없음" 이라 1 로 맞춘 뒤 비교한다 (결정 L1-21)
        public static OutlineDepthPath Choose(int colorSamples, int depthSamples)
        {
            var color = colorSamples <= 1 ? 1 : colorSamples;
            var depth = depthSamples <= 1 ? 1 : depthSamples;

            if (color == depth) return OutlineDepthPath.CameraDepth;
            if (color == 1) return OutlineDepthPath.CopyWithoutMsaa;
            return OutlineDepthPath.Skip;
        }
    }
}
