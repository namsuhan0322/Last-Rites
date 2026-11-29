using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.EventSystems;

public class SliderOptionItem : MonoBehaviour, IPointerEnterHandler, IPointerClickHandler
{
    [Header("Settings Info")]
    public string optionName;
    [TextArea] public string optionDescription;

    [Header("UI References")]
    public GameObject selectBg;
    public GameObject noSelectBg;
    public TextMeshProUGUI labelText;

    [Header("Slider Control")]
    public Slider targetSlider;

    public System.Action<float> onValueChanged;
    public System.Action<SliderOptionItem> onSelected;

    public void Initialize(float initialValue, System.Action<float> callback)
    {
        targetSlider.value = initialValue;
        onValueChanged = callback;

        targetSlider.onValueChanged.RemoveAllListeners();
        targetSlider.onValueChanged.AddListener(OnSliderValueChanged);
        _tickStep = UISoundRules.SliderStep(Mathf.InverseLerp(targetSlider.minValue, targetSlider.maxValue, targetSlider.value));
    }

    private int _tickStep = -1;   // (사운드 개편 1b) 눈금 소리용 — 지난 10칸 눈금

    void OnSliderValueChanged(float value)
    {
        // 사용자가 끌고 있을 때 10칸 눈금이 바뀌면 틱. 코드가 값을 넣을 때(설정 "아니요" 되돌리기)는 마우스를 안 눌러 소리 없음(명세 S18)
        int step = UISoundRules.SliderStep(Mathf.InverseLerp(targetSlider.minValue, targetSlider.maxValue, value));
        if (UISoundRules.ShouldTick(_tickStep, step, Input.GetMouseButton(0))) SoundFx.PlayUI(SoundId.UISliderTick);
        _tickStep = step;
        onValueChanged?.Invoke(value);
        onSelected?.Invoke(this);
    }

    // 선택 상태 변경
    public void SetSelectedState(bool isSelected)
    {
        if (selectBg != null) selectBg.SetActive(isSelected);
        if (noSelectBg != null) noSelectBg.SetActive(!isSelected);
    }

    // 마우스 올리거나 클릭 시 선택 처리
    public void OnPointerEnter(PointerEventData eventData) => onSelected?.Invoke(this);
    public void OnPointerClick(PointerEventData eventData) => onSelected?.Invoke(this);
}