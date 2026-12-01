using System;

/// <summary>
/// [역할] 테스트 진입점. 테스트 파일마다 Register()를 부른 뒤 모두 실행한다.
/// [근거] 프로젝트 설정 결정 4
/// </summary>
public static class Program
{
    public static int Main()
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;
        SmokeTests.Register();
        SkillRuleTests.Register();
        DamageCalculatorTests.Register();
        CombatShieldPotionTests.Register();
        ResponsivenessRuleTests.Register();
        HitDetectionRuleTests.Register();
        BuildSizeRuleTests.Register();
        LoadingGaugeRuleTests.Register();
        LobbyTabRuleTests.Register();
        BreathChargeRulesTests.Register();
        ClickTargetRuleTests.Register();
        EffectBrightRulesTests.Register();
        EffectFitRulesTests.Register();
        EffectLookMeasuredTests.Register();
        EffectLookRulesTests.Register();
        ObstacleTargetRuleTests.Register();
        ShaderLookRulesTests.Register();
        SoundRulesTests.Register();
        UISoundRulesTests.Register();
        OutlineDepthRuleTests.Register();
        HudLayoutRuleTests.Register();
        ScreenLookRuleTests.Register();
        return T.RunAll();
    }
}
