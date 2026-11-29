using System;
using System.Collections.Generic;

/// <summary>
/// [역할] 아주 작은 테스트 실행기. 테스트를 등록하고 한꺼번에 돌려 통과·실패 수를 출력한다.
/// [이유] NuGet 테스트 프레임워크 없이도(오프라인) dotnet run 한 번으로 결과를 보기 위해.
/// [근거] 프로젝트 설정 결정 4
/// </summary>
public static class T
{
    private static readonly List<(string name, Action body)> _tests = new List<(string name, Action body)>();

    public static void Add(string name, Action body) => _tests.Add((name, body));

    public static void Equal<TV>(TV expected, TV actual, string what)
    {
        if (!EqualityComparer<TV>.Default.Equals(expected, actual))
            throw new Exception($"{what}: 기대값 {expected}, 실제값 {actual}");
    }

    public static void True(bool condition, string what)
    {
        if (!condition) throw new Exception($"{what}: 참이어야 함");
    }

    public static void False(bool condition, string what)
    {
        if (condition) throw new Exception($"{what}: 거짓이어야 함");
    }

    public static void Near(float expected, float actual, float eps, string what)
    {
        if (Math.Abs(expected - actual) > eps)
            throw new Exception($"{what}: 기대값 {expected}, 실제값 {actual} (허용 오차 {eps})");
    }

    /// 모든 테스트를 실행한다. 실패가 하나라도 있으면 1을 돌려준다(종료 코드).
    public static int RunAll()
    {
        int pass = 0, fail = 0;
        foreach (var (name, body) in _tests)
        {
            try { body(); pass++; }
            catch (Exception e) { fail++; Console.WriteLine($"[실패] {name} — {e.Message}"); }
        }
        Console.WriteLine($"테스트 결과: 통과 {pass} / 실패 {fail} / 전체 {pass + fail}");
        return fail == 0 ? 0 : 1;
    }
}
