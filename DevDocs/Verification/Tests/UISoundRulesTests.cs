using System.Collections.Generic;

/// <summary>
/// [역할] UI 소리 판정 규칙 테스트: UISoundRules(같은 프레임 하나 고르기 · 클릭 / 거부 / 없음 · 호버 · 슬라이더 눈금).
/// [근거] 사운드 전면 개편 명세 S16 ~ S19(1b-1)
/// </summary>
public static class UISoundRulesTests
{
    public static void Register()
    {
        T.Add("UI 소리 겹침: 확인 클릭 + 구매 성공 + 팝업 닫기 → 구매 성공 하나", () =>
        {
            T.Equal(SoundId.UIPurchase, UISoundRules.PickOne(new List<SoundId> { SoundId.UIClick, SoundId.UIPurchase, SoundId.UIPopupClose }), "구매");
        });
        T.Add("UI 소리 겹침: 시스템 팝업 예 → 클릭 · 확인 · 닫기 중 확인, 아니요 → 취소", () =>
        {
            T.Equal(SoundId.UIConfirm, UISoundRules.PickOne(new List<SoundId> { SoundId.UIClick, SoundId.UIConfirm, SoundId.UIPopupClose }), "예");
            T.Equal(SoundId.UICancel, UISoundRules.PickOne(new List<SoundId> { SoundId.UIClick, SoundId.UICancel, SoundId.UIPopupClose }), "아니요");
        });
        T.Add("UI 소리 겹침: 같이 쓰는 확인 팝업 취소(취소 3번 + 닫기 3번 + 클릭) → 취소 하나", () =>
        {
            var r = new List<SoundId> { SoundId.UIClick, SoundId.UICancel, SoundId.UIPopupClose, SoundId.UICancel, SoundId.UIPopupClose, SoundId.UICancel, SoundId.UIPopupClose };
            T.Equal(SoundId.UICancel, UISoundRules.PickOne(r), "취소");
        });
        T.Add("UI 소리 겹침: 입장 확정 + 로딩 → 입장, 메뉴 클릭 + 로딩 → 로딩, 잠긴 층 클릭 → 거부", () =>
        {
            T.Equal(SoundId.UIEnter, UISoundRules.PickOne(new List<SoundId> { SoundId.UIClick, SoundId.UIEnter, SoundId.UILoading, SoundId.UIPopupClose }), "입장");
            T.Equal(SoundId.UILoading, UISoundRules.PickOne(new List<SoundId> { SoundId.UIClick, SoundId.UILoading }), "로딩");
            T.Equal(SoundId.UIDeny, UISoundRules.PickOne(new List<SoundId> { SoundId.UIClick, SoundId.UIDeny }), "거부");
        });
        T.Add("UI 소리 겹침: 같은 우선순위면 먼저 온 것, 빈 목록 · null 은 None", () =>
        {
            T.Equal(SoundId.UIPopupOpen, UISoundRules.PickOne(new List<SoundId> { SoundId.UIPopupOpen, SoundId.UITab }), "먼저 온 것");
            T.Equal(SoundId.None, UISoundRules.PickOne(new List<SoundId>()), "빈 목록");
            T.Equal(SoundId.None, UISoundRules.PickOne(null), "null");
        });
        T.Add("UI 소리 우선순위: 큰 화면 > 결과 > 로딩 > 확인 · 취소 > 창 · 탭 > 클릭 > 눈금 > 호버, UI 19종 모두 0 보다 큼", () =>
        {
            T.True(UISoundRules.Priority(SoundId.UIBossClear) > UISoundRules.Priority(SoundId.UIPurchase), "클리어 > 구매");
            T.True(UISoundRules.Priority(SoundId.UIPurchase) > UISoundRules.Priority(SoundId.UILoading), "구매 > 로딩");
            T.True(UISoundRules.Priority(SoundId.UILoading) > UISoundRules.Priority(SoundId.UIConfirm), "로딩 > 확인");
            T.True(UISoundRules.Priority(SoundId.UIConfirm) > UISoundRules.Priority(SoundId.UIPopupOpen), "확인 > 열기");
            T.True(UISoundRules.Priority(SoundId.UIPopupOpen) > UISoundRules.Priority(SoundId.UIClick), "열기 > 클릭");
            T.True(UISoundRules.Priority(SoundId.UIClick) > UISoundRules.Priority(SoundId.UISliderTick), "클릭 > 눈금");
            T.True(UISoundRules.Priority(SoundId.UISliderTick) > UISoundRules.Priority(SoundId.UIHover), "눈금 > 호버");
            for (int n = 101; n <= 119; n++) T.True(UISoundRules.Priority((SoundId)n) > 0, $"{(SoundId)n} 우선순위");
            T.Equal(0, UISoundRules.Priority(SoundId.WolfBite), "UI 아닌 소리");
        });
        T.Add("UI 클릭 판정: 클릭 받는 것이 없으면(배경 패널) 소리 없음, 꺼진 버튼은 거부, 누른 곳과 뗀 곳이 달라도 없음", () =>
        {
            var click = UISoundRules.Classify(true, true, true);
            var off = UISoundRules.Classify(true, true, false);
            var bg = UISoundRules.Classify(false, false, false);
            var slot = UISoundRules.Classify(true, false, false);   // 슬롯(IPointerClickHandler, Button 없음)
            T.Equal(UISoundRules.PointerKind.Clickable, click, "켜진 버튼");
            T.Equal(UISoundRules.PointerKind.Disabled, off, "꺼진 버튼");
            T.Equal(UISoundRules.PointerKind.Nothing, bg, "배경");
            T.Equal(UISoundRules.PointerKind.Clickable, slot, "슬롯");
            T.Equal(SoundId.UIClick, UISoundRules.ClickSound(7, 7, click), "같은 대상");
            T.Equal(SoundId.UIDeny, UISoundRules.ClickSound(7, 7, off), "꺼진 버튼 → 거부");
            T.Equal(SoundId.None, UISoundRules.ClickSound(7, 8, click), "다른 대상");
            T.Equal(SoundId.None, UISoundRules.ClickSound(0, 0, bg), "배경");
        });
        T.Add("UI 호버: 새 대상 · 클릭 가능 · 버튼을 안 누를 때만", () =>
        {
            T.True(UISoundRules.ShouldHover(0, 5, UISoundRules.PointerKind.Clickable, false), "새 대상");
            T.False(UISoundRules.ShouldHover(5, 5, UISoundRules.PointerKind.Clickable, false), "같은 대상");
            T.False(UISoundRules.ShouldHover(0, 5, UISoundRules.PointerKind.Disabled, false), "꺼진 버튼");
            T.False(UISoundRules.ShouldHover(0, 5, UISoundRules.PointerKind.Clickable, true), "누르는 중");
            T.False(UISoundRules.ShouldHover(5, 0, UISoundRules.PointerKind.Nothing, false), "빈 곳");
        });
        // [L1] 유니티 6000.6 EntityId 의 64비트 대상 번호도 잘리지 않고 구별되는지 (결정 L1-18)
        T.Add("E1 UI 클릭 판정(L1-18): int 범위 밖 번호의 같은 대상 → 클릭음", () =>
        {
            T.Equal(SoundId.UIClick, UISoundRules.ClickSound(4294967296UL, 4294967296UL, UISoundRules.PointerKind.Clickable), "int 범위 밖 같은 대상");
        });
        T.Add("E2 UI 클릭 판정(L1-18): 아래 32비트가 0 · 1 로 다른 두 대상 → 소리 없음", () =>
        {
            T.Equal(SoundId.None, UISoundRules.ClickSound(4294967296UL, 4294967297UL, UISoundRules.PointerKind.Clickable), "다른 대상");
        });
        T.Add("E3 UI 호버(L1-18): 아래 32비트가 같은 두 대상 → 새 대상으로 보고 호버", () =>
        {
            T.Equal(true, UISoundRules.ShouldHover(4294967296UL, 8589934592UL, UISoundRules.PointerKind.Clickable, false), "위 32비트만 다른 새 대상");
        });
        T.Add("E6 UI 클릭 판정(L1-18): 번호 0UL 은 클릭 가능이어도 없음", () =>
        {
            T.Equal(SoundId.None, UISoundRules.ClickSound(0UL, 0UL, UISoundRules.PointerKind.Clickable), "0 = 없음");
        });
        T.Add("UI 슬라이더 눈금: 10칸, 끌고 있을 때 칸이 바뀌면만(코드가 값을 넣을 때는 없음)", () =>
        {
            T.Equal(0, UISoundRules.SliderStep(0f), "0");
            T.Equal(5, UISoundRules.SliderStep(0.5f), "0.5");
            T.Equal(10, UISoundRules.SliderStep(1f), "1");
            T.Equal(3, UISoundRules.SliderStep(0.3f), "0.3(볼륨 3칸)");
            T.Equal(10, UISoundRules.SliderStep(1.5f), "범위 밖");
            T.True(UISoundRules.ShouldTick(3, 4, true), "끌며 칸 바뀜");
            T.False(UISoundRules.ShouldTick(4, 4, true), "같은 칸");
            T.False(UISoundRules.ShouldTick(3, 7, false), "코드가 넣음(설정 되돌리기)");
        });
    }
}
