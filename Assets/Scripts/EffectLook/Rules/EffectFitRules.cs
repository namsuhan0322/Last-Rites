using System;

/// <summary>
/// [역할] 공격 이펙트 크기를 범위 표시에 맞추는 계산(엔진 참조 없음). 부분 5a: 재기 메뉴가 잰 파티클 · 경계 상자를
///        바닥 값(둘레 · 앞 끝 · 뒤 끝 · 옆 폭)으로 바꿈. 부분 5b: 범위에 맞는 배율(둘레 맞추기 · 앞 끝 맞추기) × 공격별 배율 = 최종 배율.
/// [이유] 재기 메뉴(EffectSizeMeasureTool)와 나중 맞추는 식이 같은 계산을 쓰고, 엔진 밖에서 테스트하려고(작업 규칙 8장).
/// [근거] 이펙트 밝기·색 맞추기 명세 E28(이펙트 끝 = 범위 가장자리) · E30(재기 메뉴 — 층마다 경계 상자 + 파티클로 한 번 더) · 3.10.
///        좌표: 이펙트를 꺼낸 원점(보스가 정면 +z 를 볼 때) 기준 바닥 x(오른쪽 +) · z(정면 +).
///        각도: 정면 0° · 오른쪽 + (범위 표시 · EffectLookMeasured 와 같음).
/// </summary>
public static class EffectFitRules
{
    // 둘레 모양 = 방향마다 가장 먼 거리. 10° 칸 36개 — 부채꼴(70° · 91°)의 끝을 칸 7~9개로 잡을 만큼 촘촘하고, 표가 짧음
    public const int PolarBins = 36;
    public const float BinDegrees = 360f / PolarBins;

    // 두 재는 방법(경계 상자 · 파티클)이 이 배수보다 크게 다르면 메뉴가 "차이 큼"을 붙임 —
    // 둥근 이펙트는 상자 모서리가 √2(1.41) 배까지 넓게 잡히므로 그보다 조금 큰 1.5
    public const float FarApartRatio = 1.5f;

    /// 바닥 방향(x, z) → 칸 번호(정면 0 · 오른쪽으로 돌며 커짐)
    public static int Bin(float x, float z)
    {
        double deg = Math.Atan2(x, z) * 180.0 / Math.PI;
        if (deg < 0) deg += 360.0;
        int b = (int)(deg / BinDegrees);
        return b >= PolarBins ? 0 : b;   // 반올림으로 360 에 걸린 값은 정면 칸
    }

    public static float[] NewPolar() => new float[PolarBins];

    /// 파티클 하나(바닥 위치 x · z, 바닥 반지름 half)를 둘레 모양에 더함: 그 방향 칸 = 거리 + 반지름(더 크면).
    /// 파티클이 원점을 덮으면(반지름 > 거리) 모든 칸이 적어도 반지름 − 거리 — 원점에 둔 큰 빛 한 장이 모든 방향을 덮는 것
    public static void PolarAdd(float[] bins, float x, float z, float half)
    {
        float d = (float)Math.Sqrt(x * x + z * z);
        int b = Bin(x, z);
        if (d + half > bins[b]) bins[b] = d + half;
        float cover = half - d;
        if (cover > 0)
            for (int i = 0; i < bins.Length; i++)
                if (cover > bins[i]) bins[i] = cover;
    }

    /// 둘레 모양 둘을 합침(방향마다 큰 값) — 층 → 이펙트 전체
    public static void PolarMerge(float[] into, float[] from)
    {
        for (int i = 0; i < into.Length; i++)
            if (from[i] > into[i]) into[i] = from[i];
    }

    /// 둘레 모양 → (둘레 = 가장 먼 거리, 앞 끝 = 정면 쪽으로 가장 먼 값, 옆 폭 = 좌우로 가장 먼 값). 각도는 칸 가운데로 셈
    public static (float radius, float front, float side) PolarMetrics(float[] bins)
    {
        float r = 0f, f = 0f, s = 0f;
        for (int i = 0; i < bins.Length; i++)
        {
            double a = (i + 0.5) * BinDegrees * Math.PI / 180.0;
            float v = bins[i];
            if (v > r) r = v;
            float fv = (float)(v * Math.Cos(a)); if (fv > f) f = fv;
            float sv = (float)Math.Abs(v * Math.Sin(a)); if (sv > s) s = sv;
        }
        return (r, f, s);
    }

    /// 경계 상자(바닥 x · z 의 최소 · 최대) → (축 반지름 = 앞 · 뒤 · 왼 · 오 가운데 가장 먼 값, 앞 끝 = 최대 z, 뒤 끝 = 원점 뒤로 나간 거리,
    /// 옆 폭 = 좌우 가운데 큰 값, 모서리 = 상자 모서리까지 가장 먼 거리). 가운데 둔 둥근 이펙트는 축 반지름이 맞고 모서리는 √2 배까지 넓게 잡힘,
    /// 한쪽으로 치우친 이펙트는 모서리 쪽이 가까움 — 둘 다 적고 재기 결과를 보고 고름(명세 3.10, 위험 R18)
    public static (float axisRadius, float front, float back, float side, float corner) BoxMetrics(float minX, float minZ, float maxX, float maxZ)
    {
        float side = Math.Max(Math.Abs(minX), Math.Abs(maxX));
        float front = maxZ;
        float back = Math.Max(0f, -minZ);
        float axis = Math.Max(side, Math.Max(Math.Abs(minZ), Math.Abs(maxZ)));
        float cx = side, cz = Math.Max(Math.Abs(minZ), Math.Abs(maxZ));
        float corner = (float)Math.Sqrt(cx * cx + cz * cz);
        return (axis, front, back, side, corner);
    }

    /// 두 값이 크게 다른지 — 큰 값이 작은 값의 FarApartRatio 배를 넘으면. 한쪽만 0 이면 다름(한 방법으로만 잡힌 층)
    public static bool FarApart(float a, float b)
    {
        if (a <= 0f || b <= 0f) return (a > 0f) != (b > 0f);
        return Math.Max(a, b) / Math.Min(a, b) > FarApartRatio;
    }

    // ── 부분 5b: 맞추는 식(명세 E31 · E33) ──
    // 좌표: 범위 표시 기준점(원 = 가운데, 부채꼴 = 보스, 삼각형 = 시작점)에서 이펙트가 나오는 자리까지(ox 오른쪽 · oz 앞),
    //       앞 방향 = 이펙트를 돌린 방향(재기 메뉴가 잰 방향과 같은 틀). 둘레 모양 = 배율 1 의 이펙트(EffectFitMeasured.Polar).

    /// 배율 k 일 때 기준점에서 이펙트의 가장 먼 끝까지 거리 — 칸마다 (나오는 자리 + k × 그 방향 끝) 의 길이 중 가장 큰 값
    public static float FarthestAt(float[] polar, float ox, float oz, float k)
    {
        float best = (float)Math.Sqrt(ox * ox + oz * oz);
        for (int i = 0; i < polar.Length; i++)
        {
            double a = (i + 0.5) * BinDegrees * Math.PI / 180.0;
            double x = ox + k * polar[i] * Math.Sin(a), z = oz + k * polar[i] * Math.Cos(a);
            float dist = (float)Math.Sqrt(x * x + z * z);
            if (dist > best) best = dist;
        }
        return best;
    }

    /// 가장 먼 끝이 target 과 같아지는 배율 k(둘레 맞추기 — 원 · 부채꼴). 못 하면 −1(나오는 자리가 이미 target 밖 · 잰 값이 비어 있음).
    /// 가장 먼 거리는 k 에 대해 아래로 볼록해서 k = 0 일 때 target 안이면 넘는 곳이 한 번뿐 — 반씩 나눠 찾음(40번 ≈ 1e-12 배)
    public static float FitRadius(float[] polar, float ox, float oz, float target)
    {
        if (target <= 0f || polar == null) return -1f;
        if ((float)Math.Sqrt(ox * ox + oz * oz) >= target) return -1f;
        float most = 0f; foreach (float v in polar) if (v > most) most = v;
        if (most <= 0f) return -1f;
        float lo = 0f, hi = 1f;
        while (FarthestAt(polar, ox, oz, hi) < target) { hi *= 2f; if (hi > 1e4f) return -1f; }
        for (int i = 0; i < 40; i++)
        {
            float mid = (lo + hi) * 0.5f;
            if (FarthestAt(polar, ox, oz, mid) < target) lo = mid; else hi = mid;
        }
        return (lo + hi) * 0.5f;
    }

    /// 앞 끝이 target 과 같아지는 배율 k(앞 끝 맞추기 — 삼각형, E31): (target − 나오는 자리의 앞 거리) ÷ 이펙트 앞 끝. 못 하면 −1
    public static float FitFront(float[] polar, float oz, float target)
    {
        if (polar == null || oz >= target) return -1f;
        float front = PolarMetrics(polar).front;
        return front > 0f ? (target - oz) / front : -1f;
    }

    /// 최종 배율 = 맞춘 배율 × 공격별 배율(E33). 맞추지 못했으면(−1) 옛 배율 그대로(E31)
    public static float Final(float fit, float correction, float oldScale) => fit > 0f ? fit * correction : oldScale;

    /// 공격별 배율을 슬라이더 범위 안으로
    public static float ClampCorrection(float c, float min, float max) => c < min ? min : c > max ? max : c;
}
