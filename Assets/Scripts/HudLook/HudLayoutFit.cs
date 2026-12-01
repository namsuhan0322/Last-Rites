using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// [역할] HUD 프리팹(뿌리 + 메뉴가 배치한 자식 칸)을 켜질 때 정해진 자리(기준점 · 피벗 · 위치 · 크기 · 배율 1 · 회전 없음)로 다시 맞춘다.
/// [이유] 씬들이 프리팹 값을 덮어쓴다 — PlayerState 뿌리 위치는 씬마다 다르고(-33,-144 · -33,-130 · 0,-135 · 5.2,-198),
///        Thema2Scene 은 보스바의 Slider · 테두리 · 숫자 묶음 · HP_Current 자리까지 덮어쓴다. 씬 파일은 고치지 않고
///        (Assets/Scenes/SuHanTestScene.unity 는 건드리지 않음) 실행 중에 메뉴가 정한 자리로 이긴다.
///        목록은 에디터 메뉴(HudLookPrefabTool)가 배치 규칙(HudLayoutRule)대로 채운다. 켜질 때 한 번만 넣으므로
///        그 뒤 다른 코드의 움직임(튜토리얼의 크기 맥동 등)은 막지 않는다.
/// [근거] game-pipeline 결정 L2-3 (Claude 제안 — 씬 덮어쓰기를 실행 중에 이김, 관문 1 지적으로 뿌리 → 자식 칸까지 넓힘)
/// </summary>
[DisallowMultipleComponent]
public class HudLayoutFit : MonoBehaviour
{
    [System.Serializable]
    public struct Entry
    {
        public RectTransform target;
        public bool stretch;        // true = 부모를 가득 채움 (offsetMin · offsetMax), false = 한 점 기준 (anchor · pivot · position · size)
        public Vector2 anchor;      // 한 점 기준일 때 기준점 (min = max)
        public Vector2 pivot;
        public Vector2 position;    // 한 점 기준: anchoredPosition · 가득: offsetMin
        public Vector2 size;        // 한 점 기준: sizeDelta · 가득: offsetMax
    }

    public List<Entry> entries = new List<Entry>();

    private void OnEnable() => Apply();   // 처음 켜질 때와 (보스 체력바처럼) 다시 켜질 때마다 한 번씩

    public void Apply()
    {
        foreach (var e in entries)
        {
            var rt = e.target;
            if (rt == null) continue;
            if (e.stretch)
            {
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.offsetMin = e.position;
                rt.offsetMax = e.size;
            }
            else
            {
                rt.anchorMin = e.anchor;
                rt.anchorMax = e.anchor;
                rt.pivot = e.pivot;
                rt.anchoredPosition = e.position;
                rt.sizeDelta = e.size;
            }
            rt.localScale = Vector3.one;
            rt.localRotation = Quaternion.identity;   // 메뉴(Anchor · Stretch)와 같이 — 씬의 회전 덮어쓰기도 이김
        }
    }
}
