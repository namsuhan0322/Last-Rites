using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

public enum PauseOption
{
    Continue,   // 계속하기
    Settings,   // 설정
    MainMenu,   // 메인 메뉴
    Lobby,      // 로비
    QuitGame    // 게임 종료
}

/// <summary>
/// [역할] 일시정지 버튼 하나 — 마우스를 올리면 고른 그림(Select_Bg)을 켜고, 누르면 매니저에 자기 기능(myOption)을 알린다.
///        [L3] 글자(label)가 채워져 있으면 고른 칸 글자를 금색으로 바꾼다 (비어 있으면 옛 동작 그대로).
/// [근거] game-pipeline 결정 L3-2 (일시정지 새 배치 B — 고른 칸 금빛 · 금색 글자, 메뉴 3 이 label · 색을 채움)
/// </summary>
public class PopupPauseUI : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
{
    [Header("UI References")]
    public GameObject Select_Bg;
    public GameObject UnSelect_Bg;

    [Header("글자 색 (L3 — 메뉴 3 이 채움 · 비어 있으면 옛 동작)")]
    public TMP_Text label;
    public Color labelNormal = Color.white;
    public Color labelSelected = Color.white;

    [Header("버튼 기능 설정")]
    public PauseOption myOption;

    private System.Action<PauseOption> onClickCallback;

    public void Initialize(System.Action<PauseOption> callback)
    {
        onClickCallback = callback;
        SetSelectedState(false);
    }

    public void SetSelectedState(bool isSelected)
    {
        if (Select_Bg != null) Select_Bg.SetActive(isSelected);
        if (UnSelect_Bg != null) UnSelect_Bg.SetActive(!isSelected);
        if (label != null) label.color = isSelected ? labelSelected : labelNormal;   // [L3] 고른 칸 글자는 금색 (결정 L3-2)
    }

    public void OnPointerEnter(PointerEventData eventData) => SetSelectedState(true);
    public void OnPointerExit(PointerEventData eventData) => SetSelectedState(false);

    public void OnPointerClick(PointerEventData eventData)
    {
        onClickCallback?.Invoke(myOption);
    }
}