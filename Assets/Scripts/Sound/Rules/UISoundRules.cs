using System.Collections.Generic;

/// <summary>
/// [역할] UI 소리 판정 규칙(엔진 없음): 같은 프레임에 여러 UI 소리가 겹칠 때 하나만 고르기(우선순위),
///        마우스가 가리킨 대상에 따라 클릭음 / 거부음 / 소리 없음, 호버를 낼지, 슬라이더 눈금을 낼지.
/// [이유] 확인 버튼 한 번에 "클릭 + 성공 + 팝업 닫기"가 같은 프레임에 오고, 로비 확인 팝업은 매니저 3개가 같이 써서
///        닫기가 세 번 불린다(1b 조사 survey-1b.md 4장). 자리마다 막지 않고 한곳에서 "가장 중요한 소리 하나"만 낸다.
/// [근거] 사운드 전면 개편 명세 S16 ~ S19(1b-1 설계), 질문 1b-1 "A"
/// </summary>
public static class UISoundRules
{
    /// 우선순위(클수록 이김). 큰 화면 연출 > 결과 > 로딩 > 확인 · 취소 > 창 · 탭 > 클릭 > 눈금 > 호버
    public static int Priority(SoundId id)
    {
        switch (id)
        {
            case SoundId.UIBossClear:
            case SoundId.UIFail:
            case SoundId.UIFloorClear:
            case SoundId.UICountdown:
                return 90;
            case SoundId.UIEnhanceSuccess:
            case SoundId.UIEnhanceFail:
            case SoundId.UIPurchase:
            case SoundId.UIEquip:
            case SoundId.UIEnter:
            case SoundId.UIDeny:
                return 80;
            case SoundId.UILoading:
                return 75;   // 맵 이동 확인(입장)과 같은 프레임이면 입장이 이김, 메뉴 클릭과 같으면 로딩이 이김
            case SoundId.UIConfirm:
            case SoundId.UICancel:
                return 70;
            case SoundId.UIPopupOpen:
            case SoundId.UIPopupClose:
            case SoundId.UITab:
                return 60;
            case SoundId.UIClick:
                return 50;
            case SoundId.UISliderTick:
                return 40;
            case SoundId.UIHover:
                return 30;
            default:
                return 0;
        }
    }

    /// 한 프레임에 모인 UI 소리 중 낼 것 하나(우선순위가 가장 큰 것, 같으면 먼저 온 것). 없으면 None
    public static SoundId PickOne(IList<SoundId> requests)
    {
        SoundId best = SoundId.None;
        int bestP = int.MinValue;
        if (requests == null) return best;
        foreach (var id in requests)
        {
            if (id == SoundId.None) continue;
            int p = Priority(id);
            if (p > bestP) { best = id; bestP = p; }
        }
        return best;
    }

    public enum PointerKind { Nothing, Clickable, Disabled }

    /// 마우스 아래 대상의 종류: 클릭을 받는 것이 없으면 Nothing(배경 패널 — 소리 없음), 꺼진 버튼이면 Disabled(거부음)
    public static PointerKind Classify(bool hasClickHandler, bool hasSelectable, bool interactable)
    {
        if (!hasClickHandler) return PointerKind.Nothing;
        if (hasSelectable && !interactable) return PointerKind.Disabled;
        return PointerKind.Clickable;
    }

    /// 누른 대상과 뗀 대상이 같을 때만 클릭(버튼이 실제로 눌리는 조건과 같음). 대상 번호 0 = 없음
    /// [L1] 번호는 ulong — 유니티 6000.6 에서 EntityId.ToULong 으로 얻은 64비트 값을 받음(결정 L1-18)
    public static SoundId ClickSound(ulong pressedTarget, ulong releasedTarget, PointerKind releasedKind)
    {
        if (pressedTarget == 0 || pressedTarget != releasedTarget) return SoundId.None;
        switch (releasedKind)
        {
            case PointerKind.Clickable: return SoundId.UIClick;
            case PointerKind.Disabled: return SoundId.UIDeny;
            default: return SoundId.None;
        }
    }

    /// 호버: 버튼을 누르고 있지 않을 때, 클릭할 수 있는 새 대상에 들어갔을 때만
    /// [L1] 대상 번호는 ClickSound 와 같은 ulong(EntityId.ToULong), 0 = 없음(결정 L1-18)
    public static bool ShouldHover(ulong previousTarget, ulong currentTarget, PointerKind currentKind, bool mouseHeld)
        => !mouseHeld && currentTarget != 0 && currentTarget != previousTarget && currentKind == PointerKind.Clickable;

    public const int SliderSteps = 10;   // 볼륨 칸(0~10)과 같은 눈금 — 밝기 · 대비 같은 연속 값도 10칸으로 나눠 틱

    /// 슬라이더 값(0~1로 바꾼 것) → 눈금 칸 번호 0 ~ SliderSteps
    public static int SliderStep(float normalized)
    {
        if (normalized <= 0f) return 0;
        if (normalized >= 1f) return SliderSteps;
        return (int)(normalized * SliderSteps + 0.5f);
    }

    /// 눈금 소리: 사용자가 끌고 있을 때(마우스를 누른 채) 칸이 바뀌었을 때만 — 코드가 값을 넣을 때(설정 되돌리기)는 소리 없음
    public static bool ShouldTick(int previousStep, int currentStep, bool pointerHeld)
        => pointerHeld && currentStep != previousStep;
}
