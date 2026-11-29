using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// [역할] 화면 전체 UI 클릭 · 호버 감지: 매 프레임 마우스 아래 맨 위 UI(GraphicRaycaster)만 보고,
///        누른 곳과 뗀 곳이 같은 "클릭 받는 대상"이면 클릭음(꺼진 버튼이면 거부음), 새 대상에 들어가면 호버음을 SoundPlayer 에 요청한다.
/// [이유] 지금 클릭음은 Button 에 리스너를 붙이는 방식이라 슬롯 7종(Button 없음) · RemoveAllListeners 하는 버튼(시스템 팝업 · 그래픽 좌우)에서
///        소리가 새고, 나중에 만드는 UI 도 따로 붙여야 했다(조사 survey.md 3장). 화면 전체에서 보면 손대지 않아도 모두 덮인다.
///        판단은 UISoundRules(엔진 없음), 여기는 레이캐스트만. 월드 클릭(우클릭 이동 · 좌클릭 공격)은 UI 가 아니라 보지 않는다.
/// [근거] 사운드 전면 개편 명세 S17(1b-1), 첫 UI 설계 섹션 1(명세 "바뀐 옛 결정" — 1b 몫)
/// </summary>
public sealed class UIPointerSound
{
    private readonly List<RaycastResult> _hits = new List<RaycastResult>();
    private PointerEventData _pointer;
    private EventSystem _pointerOwner;
    // [L1] 대상 번호는 EntityId 의 64비트 값이라 ulong (결정 L1-18)
    private ulong _pressed;   // 왼쪽 버튼을 누른 순간의 대상(0 = 없음)
    private ulong _hover;     // 지난 프레임에 가리킨 대상

    /// SoundPlayer.LateUpdate 에서 부름 — 버튼 onClick(EventSystem.Update) 이 끝난 뒤라 같은 프레임의 결과 소리와 함께 하나로 고른다
    public void Tick(SoundPlayer player)
    {
        var es = EventSystem.current;
        if (es == null) { _pressed = 0; _hover = 0; return; }

        GameObject target = TopClickTarget(es, out var kind);
        // [L1] 6000.6 에서 GetInstanceID 가 오류 — EntityId 의 64비트 번호로, 0 = 없음 그대로 (결정 L1-18)
        ulong id = target != null ? EntityId.ToULong(target.GetEntityId()) : 0UL;
        bool held = Input.GetMouseButton(0);

        if (Input.GetMouseButtonDown(0)) _pressed = id;
        if (Input.GetMouseButtonUp(0))
        {
            var click = UISoundRules.ClickSound(_pressed, id, kind);
            if (click != SoundId.None) player.RequestUI(click);
            _pressed = 0;
        }
        if (UISoundRules.ShouldHover(_hover, id, kind, held)) player.RequestUI(SoundId.UIHover);
        _hover = id;
    }

    /// 마우스 아래 맨 위 UI 의 "클릭 받는 대상"(IPointerClickHandler 를 가진 가장 가까운 부모). 클릭만 막는 배경이면 null(소리 없음)
    private GameObject TopClickTarget(EventSystem es, out UISoundRules.PointerKind kind)
    {
        if (_pointer == null || _pointerOwner != es) { _pointer = new PointerEventData(es); _pointerOwner = es; }
        _pointer.position = Input.mousePosition;
        _hits.Clear();
        es.RaycastAll(_pointer, _hits);
        foreach (var h in _hits)
        {
            if (!(h.module is GraphicRaycaster)) continue;   // UI 만(3D 물체는 보지 않음)
            var handler = ExecuteEvents.GetEventHandler<IPointerClickHandler>(h.gameObject);
            var sel = handler != null ? handler.GetComponent<Selectable>() : null;
            kind = UISoundRules.Classify(handler != null, sel != null, sel == null || sel.IsInteractable());
            return handler;                                   // 맨 위 UI 하나만 — 그 아래로는 클릭이 가지 않음
        }
        kind = UISoundRules.PointerKind.Nothing;
        return null;
    }
}
