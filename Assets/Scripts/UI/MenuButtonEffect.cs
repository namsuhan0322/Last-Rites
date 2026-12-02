using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System.Collections;
using TMPro;

/// <summary>
/// [역할] 메인 메뉴 버튼 하나 — 마우스를 올리면 고른 빛(selectedLine)을 켜서 깜빡이고, 내리면 끈다.
///        [L4] 글자(label)가 채워져 있으면 고른 칸 글자를 labelSelected(금색)로, 아니면 labelNormal 로 바꾼다 (비어 있으면 옛 동작 그대로).
/// [이유] 일시정지 버튼(PopupPauseUI — L3)과 같은 고른 칸 꼴. 색은 메뉴 4 가 씬에 채워 코드에 박지 않는다.
/// [근거] game-pipeline 결정 L4-3 (메인 메뉴 시안 B — 고른 칸 = 빛 + 금색 글 + 금장식 선, 사용자 "B") · L4-7 (글자 색 칸 — Claude 제안)
/// </summary>
public class MenuButtonEffect : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [Header("Target Object")]
    public GameObject selectedLine; // 켜질 밑줄 오브젝트

    [Header("Animation Settings")]
    public float blinkSpeed = 4f;   // 깜빡이는 속도 (높을수록 빠름)
    public float minAlpha = 0.2f;   // 가장 투명할 때의 알파값 (0~1)
    public float maxAlpha = 1.0f;   // 가장 진할 때의 알파값 (0~1)

    [Header("글자 색 (L4 — 메뉴 4 가 채움 · 비어 있으면 옛 동작)")]
    public TMP_Text label;
    public Color labelNormal = Color.white;
    public Color labelSelected = Color.white;

    private Image _lineImage;       // 이미지 컴포넌트 캐싱
    private Coroutine _blinkCoroutine;

    private void Awake()
    {
        if (selectedLine == null)
        {
            Transform find = transform.Find("Selected_line");
            if (find != null) selectedLine = find.gameObject;
        }

        if (selectedLine != null)
        {
            _lineImage = selectedLine.GetComponent<Image>();
            selectedLine.SetActive(false);
        }
    }

    // 마우스가 들어왔을 때
    public void OnPointerEnter(PointerEventData eventData)
    {
        if (label != null) label.color = labelSelected;   // [L4] 고른 칸 글자는 금색 (결정 L4-3)
        if (selectedLine != null)
        {
            selectedLine.SetActive(true);

            if (_blinkCoroutine != null) StopCoroutine(_blinkCoroutine);
            _blinkCoroutine = StartCoroutine(BlinkEffect());
        }
    }

    // 마우스가 나갔을 때
    public void OnPointerExit(PointerEventData eventData)
    {
        if (label != null) label.color = labelNormal;     // [L4]
        if (selectedLine != null)
        {
            if (_blinkCoroutine != null) StopCoroutine(_blinkCoroutine);
            ResetAlpha();
            selectedLine.SetActive(false);
        }
    }

    private void OnDisable()
    {
        if (label != null) label.color = labelNormal;     // [L4] 설정을 열어 메인 메뉴가 꺼질 때도 원래 색으로
        if (selectedLine != null)
        {
            ResetAlpha();
            selectedLine.SetActive(false);
        }
    }

    IEnumerator BlinkEffect()
    {
        float time = 0f;

        while (true)
        {
            time += Time.unscaledDeltaTime * blinkSpeed;

            float alpha = Mathf.Lerp(minAlpha, maxAlpha, (Mathf.Sin(time) + 1f) * 0.5f);

            if (_lineImage != null)
            {
                Color color = _lineImage.color;
                color.a = alpha;
                _lineImage.color = color;
            }

            yield return null;
        }
    }

    void ResetAlpha()
    {
        if (_lineImage != null)
        {
            Color color = _lineImage.color;
            color.a = maxAlpha;
            _lineImage.color = color;
        }
    }
}