using UnityEngine;
using System.Collections;
using UnityEngine.UI;

public class BossClearManager : MonoBehaviour
{
    [Header("클리어 패널 UI")]
    public GameObject clearPanel;
    public CanvasGroup canvasGroup;       // 투명도 조절용
    public RectTransform panelTransform;  // 크기 조절용
    public GameObject bossHp;

    [Header("타이밍 설정")]
    [Tooltip("보스가 죽고 텍스트가 뜨기 전까지의 대기 시간 (초)")]
    public float startDelay = 2.0f;

    [Tooltip("텍스트가 서서히 나타나는 시간 (초)")]
    public float fadeDuration = 2.5f;

    [Tooltip("나타날 때의 시작 크기 (0.8~0.9 정도로 하면 서서히 다가오는 느낌이 납니다)")]
    public float startScale = 0.85f;
    [Tooltip("최종 크기")]
    public float endScale = 1.0f;

    [Tooltip("글자가 완전히 나타난 후 로비로 가기 전까지의 대기 시간 (초)")]
    public float stayDuration = 3.0f;

    private void Start()
    {
        if (clearPanel != null) clearPanel.SetActive(false);
    }

    // [L3] 클리어 배너 위 작은 줄 — 부를 때 그 보스로 바로 정해 루틴에 넘김 (대기 중에 보스가 지워져도 그대로, 결정 L3-3)
    // 클리어 연출은 한 번만 — 연출 중에 다시 불리면 루틴을 더 시작하지 않음 (첫 부름의 이름이 그대로 · 로비 이동도 한 번, 관문 1 판 2 지적)
    private bool _clearing;

    public void ShowClearSequence() => ShowClearSequence(null);   // 옛 부름 (인자 없음) 그대로 — 보스 이름 줄만 끔

    public void ShowClearSequence(Enemy boss)
    {
        if (_clearing) return;
        _clearing = true;
        // EnemyData 의 .name = 에셋 파일 이름 (L2 BossHealthUI 와 같음) — 테마 씬에서 이 부름에 닿는 적은 보스뿐 (씬에 보스 하나 · 적을 만드는 부품 없음)
        string subtitle = ScreenLookRule.ClearSubtitle(false, boss != null && boss.data != null ? ((Object)boss.data).name : null);
        StartCoroutine(ClearRoutine(subtitle));
    }

    private IEnumerator ClearRoutine(string subtitle)
    {
        yield return new WaitForSeconds(startDelay);

        bossHp.SetActive(false);

        SoundFx.PlayUI(SoundId.UIBossClear);
        clearPanel.SetActive(true);
        // [L3] 새 클리어 배너 — 메뉴 3 이 만든 Resources 프리팹 (없으면 옛 글 그대로, 결정 L3-5)
        HudClearBanner.ShowOn(clearPanel, subtitle);
        canvasGroup.alpha = 0f;
        panelTransform.localScale = Vector3.one * startScale;

        float timer = 0f;
        while (timer < fadeDuration)
        {
            timer += Time.deltaTime;

            float progress = timer / fadeDuration;
            float smoothProgress = Mathf.SmoothStep(0f, 1f, progress);

            canvasGroup.alpha = smoothProgress;
            panelTransform.localScale = Vector3.Lerp(Vector3.one * startScale, Vector3.one * endScale, smoothProgress);

            yield return null;
        }

        canvasGroup.alpha = 1f;
        panelTransform.localScale = Vector3.one * endScale;

        yield return new WaitForSeconds(stayDuration);

        if (DataManager.Instance != null)
        {
            DataManager.Instance.SaveAllData();
        }

        if (ScenesManager.Instance != null)
        {
            ScenesManager.Instance.LoadLobbyScene();
        }
        else
        {
            UnityEngine.SceneManagement.SceneManager.LoadScene("LobbyScene");
        }
    }
}