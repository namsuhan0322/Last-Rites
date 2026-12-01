/// <summary>
/// [역할] 보스 이름 규칙(엔진 없음): 보스의 적 데이터 이름(EnemyData 에셋 이름) → 보스 체력바 위에 보일 이름. 모르면 빈 글(이름판을 끔).
/// [이유] 보스 체력바(BossHealthUI)는 Actor 만 받고, 보스 이름은 보스 스테이지 데이터(BossStageSO.bossName)에만 있어 둘을 잇는 칸이 없다 —
///        보스 러시 · 테마 씬 · 웨이브 세 길이 모두 같은 이름을 쓰도록 한 곳에서 정한다.
/// [근거] game-pipeline 결정 L2-5 (Claude 제안 — 이름 글은 Assets/BossStage 의 bossName 그대로: "늑대의 왕" · "빙결의 용")
/// </summary>
public static class BossNameRule
{
    public const string WolfKing = "늑대의 왕";      // Assets/BossStage/Thema1 Boss Stage.asset bossName
    public const string FrostDragon = "빙결의 용";   // Assets/BossStage/Thema2 Boss Stage.asset bossName

    /// 적 데이터 이름 → 보스 이름 (보스 러시용 BR_ 머리는 같은 보스)
    public static string DisplayName(string enemyDataName)
    {
        if (string.IsNullOrEmpty(enemyDataName)) return "";
        string n = enemyDataName.StartsWith("BR_") ? enemyDataName.Substring(3) : enemyDataName;
        switch (n)
        {
            case "Thema1Boss": return WolfKing;
            case "DragonBoss": return FrostDragon;
            default: return "";
        }
    }
}
