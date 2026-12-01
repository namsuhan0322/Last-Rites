using TMPro;
using UnityEngine;

/// <summary>
/// [역할] 클리어 배너(위 작은 줄 · "클리어" · 장식 선) — 에디터 메뉴(HudLookPrefabTool 메뉴 3)가 Resources 에 만든 프리팹에 붙는다.
///        클리어 매니저가 ShowOn 을 부르면 씬의 ClearPanel 아래에 배너를 한 번 만들고, 옛 영어 글("Clear Text" — 두 겹)을 끈다.
/// [이유] 클리어 패널은 씬 셋(Thema1 · Thema2 · BossRush)에 따로 놓인 오브젝트라, 씬 파일을 저장해 고치지 않고(6000.6 이 씬을 다시 씀 — L2 위험)
///        실행 중에 붙인다. 프리팹이 없으면(메뉴를 아직 안 돌림) 아무것도 바꾸지 않아 옛 클리어 글이 그대로 보인다.
///        페이드 · 크기 연출은 클리어 매니저가 그대로 한다 (배너는 ClearPanel 자식이라 함께 커지고 Canvas 의 CanvasGroup 으로 함께 나타남).
/// [근거] game-pipeline 결정 L3-3 (클리어 글 — 사용자) · L3-5 (Resources 배너 — Claude 제안, EffectLook · ShaderLook 의 Resources.Load 꼴)
/// </summary>
public class HudClearBanner : MonoBehaviour
{
    public const string ResourceName = "HudClearBanner";   // Assets/HudLook/Resources/HudClearBanner.prefab
    public const string OldTextName = "Clear Text";         // 씬 ClearPanel 의 옛 글 ("GREAT ENEMY FELLED" — 자식 "Clear Text (1)" 과 두 겹)

    public TextMeshProUGUI subtitle;   // 위 작은 줄 (보스 이름 · "보스 러시")
    public TextMeshProUGUI title;      // "클리어"
    public TextMeshProUGUI titleGhost; // "클리어" 흐린 겹 — 글자 간격만 다른 같은 글 (옛 글의 두 겹 꼴)

    /// clearPanel 아래에 배너를 붙이고 위 작은 줄을 정한다. 프리팹이 없으면 false (아무것도 안 바꿈 — 옛 글 그대로)
    public static bool ShowOn(GameObject clearPanel, string subtitleText)
    {
        if (clearPanel == null) return false;
        var banner = clearPanel.GetComponentInChildren<HudClearBanner>(true);
        if (banner == null)
        {
            var prefab = Resources.Load<GameObject>(ResourceName);
            if (prefab == null || prefab.GetComponent<HudClearBanner>() == null) return false;
            banner = Instantiate(prefab, clearPanel.transform, false).GetComponent<HudClearBanner>();
        }
        var old = clearPanel.transform.Find(OldTextName);   // 바로 아래 자식만 (세 씬 모두 ClearPanel/Clear Text)
        if (old != null) old.gameObject.SetActive(false);
        banner.gameObject.SetActive(true);
        banner.SetSubtitle(subtitleText);
        return true;
    }

    /// 위 작은 줄 — 빈 글이면 줄을 끔 (모르는 보스)
    public void SetSubtitle(string text)
    {
        if (subtitle == null) return;
        subtitle.text = text ?? "";
        subtitle.gameObject.SetActive(!string.IsNullOrEmpty(text));
    }
}
