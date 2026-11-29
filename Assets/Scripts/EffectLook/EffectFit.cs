using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// [역할] 공격 이펙트 크기를 범위 표시에 맞추는 게임 쪽 부품: 보스 코드가 이펙트를 만들 때 "맞춘 배율 또는 옛 배율"을 받음.
///        켜고 끄기(조절 창 — 끄면 옛 배율) · 공격별 배율(눈으로 맞춘 값, 시작은 EffectFitMeasured.Correction) · 여러 공격이 함께 쓰는
///        이펙트 함수의 "다음 한 번은 맞춘 크기" 표시 · Console 한 줄(공격마다 Play 한 번에 처음 한 번, 미리 보기는 매번).
/// [이유] 범위 값을 바꾸면 이펙트도 따라가게(명세 E29 · E31). 계산은 엔진 없는 EffectFitRules(테스트), 여기서는 위치 → 바닥 거리 바꾸기와 상태만.
/// [근거] 이펙트 밝기·색 맞추기 명세 E31 · E32 · E33 · 3.10, 계획 부분 5b. 좌표 틀 = 이펙트를 돌린 앞 방향(재기 메뉴가 잰 틀과 같음 —
///        늑대왕 할퀴기류는 공격 방향, 용 날개 · 꼬리 · 내려찍기는 보스 앞 방향). 오른쪽 = Cross(위, 앞).
/// </summary>
public static class EffectFit
{
    public static bool Enabled = true;                      // 조절 창 "범위에 맞춘 크기" — 끄면 모든 대상 공격이 옛 배율
    public static FitAttack Picked = FitAttack.WolfClaw;    // 조절 창이 고른 공격(미리 보기 버튼)
    public static bool ForceLogNext;                        // 미리 보기: 다음 한 번은 처음이 아니어도 Console 에 남김

    private static readonly float[] Corr = (float[])EffectFitMeasured.Correction.Clone();
    private static readonly float[] ArmedUntil = new float[EffectFitMeasured.Correction.Length];
    private static readonly HashSet<FitAttack> Logged = new HashSet<FitAttack>();

    // Play 를 시작할 때마다 처음 값으로(도메인 다시 읽기를 끈 설정에서도 지난 Play 값이 남지 않게)
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSession()
    {
        Enabled = true; ForceLogNext = false; Picked = FitAttack.WolfClaw;
        ResetCorrections();
        for (int i = 0; i < ArmedUntil.Length; i++) ArmedUntil[i] = -1f;
        Logged.Clear();
    }

    public static float GetCorrection(FitAttack a) => Corr[(int)a];
    public static void SetCorrection(FitAttack a, float c) => Corr[(int)a] = EffectFitRules.ClampCorrection(c, EffectFitMeasured.CorrectionMin, EffectFitMeasured.CorrectionMax);
    public static void ResetCorrections() { for (int i = 0; i < Corr.Length; i++) Corr[i] = EffectFitMeasured.Correction[i]; }
    public static string Name(FitAttack a) => EffectFitMeasured.AttackNames[(int)a];

    /// 범위 표시를 띄운 코드가 "다음 한 번은 맞춘 크기"를 표시(여러 공격이 함께 쓰는 늑대왕 함수 셋 — E31 · R20)
    public static void Arm(FitAttack a) => ArmedUntil[(int)a] = Time.time + EffectFitMeasured.ArmSeconds;

    /// 표시가 있으면 쓰고 지움 — 없으면(범위 표시 없는 공격에서 부름) false
    public static bool Consume(FitAttack a)
    {
        int i = (int)a;
        if (ArmedUntil[i] < 0f || Time.time > ArmedUntil[i]) { ArmedUntil[i] = -1f; return false; }
        ArmedUntil[i] = -1f;
        return true;
    }

    /// 둘레 맞추기(원 · 부채꼴): 기준점 origin · 앞 방향 forward(이펙트를 돌린 방향) · 이펙트가 나오는 자리 spawn 에서 가장 먼 끝이 target 이 되는 배율 × 공격별 배율.
    /// 꺼져 있거나 못 맞추면 oldScale. 돌려주는 값은 코드가 쓰던 배율 자리에 그대로 넣음(늑대왕 = localScale 값, 용 = localScale 에 곱하는 값)
    public static float Scale(FitAttack a, FitUse u, float oldScale, float target, Vector3 origin, Vector3 forward, Vector3 spawn)
        => Compute(a, u, oldScale, target, origin, forward, spawn, false);

    /// 앞 끝 맞추기(삼각형): 기준점 = 삼각 시작점, 앞 끝이 target(삼각 길이)이 되는 배율 × 공격별 배율
    public static float ScaleFront(FitAttack a, FitUse u, float oldScale, float target, Vector3 origin, Vector3 forward, Vector3 spawn)
        => Compute(a, u, oldScale, target, origin, forward, spawn, true);

    private static float Compute(FitAttack a, FitUse u, float oldScale, float target, Vector3 origin, Vector3 forward, Vector3 spawn, bool front)
    {
        if (!Enabled) return oldScale;
        Vector3 f = forward; f.y = 0f;
        if (f.sqrMagnitude < 1e-6f) f = Vector3.forward;
        f.Normalize();
        Vector3 right = Vector3.Cross(Vector3.up, f);
        Vector3 d = spawn - origin; d.y = 0f;
        float ox = Vector3.Dot(d, right), oz = Vector3.Dot(d, f);
        var polar = EffectFitMeasured.Polar(u);
        float fit = front ? EffectFitRules.FitFront(polar, oz, target) : EffectFitRules.FitRadius(polar, ox, oz, target);
        float result = EffectFitRules.Final(fit, Corr[(int)a], oldScale);
        if (ForceLogNext || Logged.Add(a))
        {
            ForceLogNext = false;
            Debug.Log($"[EffectLook][크기] {Name(a)}: 범위 {target:0.00}{(front ? "(앞 끝)" : "")} · 나오는 자리 {Mathf.Sqrt(ox * ox + oz * oz):0.00} · " +
                      $"잰 시작값 {EffectFitRules.PolarMetrics(polar).radius:0.00} · 공격별 {Corr[(int)a]:0.00} → ×{result:0.00} (옛 ×{oldScale:0.00})" +
                      (fit > 0f ? "" : " — 맞추지 못해 옛 배율"));
        }
        return result;
    }
}
