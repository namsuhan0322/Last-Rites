/// <summary>
/// [역할] 실행기 자체와 반올림 규칙이 기대대로 동작하는지 확인한다.
/// [이유] 2a 단계의 규칙 클래스가 쓸 반올림((int)Math.Round(float))이 Mathf.RoundToInt와 같은
///        짝수 쪽 반올림인지 먼저 못 박아 둔다.
/// [근거] 결정 R8
/// </summary>
public static class SmokeTests
{
    public static void Register()
    {
        T.Add("실행기: 같은 값 비교는 통과", () => T.Equal(3, 1 + 2, "1+2"));
        T.Add("반올림: x.5는 짝수 쪽 (Mathf.RoundToInt와 같음)", () =>
        {
            T.Equal(2, (int)System.Math.Round(2.5f), "2.5");
            T.Equal(4, (int)System.Math.Round(3.5f), "3.5");
            T.Equal(-2, (int)System.Math.Round(-2.5f), "-2.5");
        });
    }
}
