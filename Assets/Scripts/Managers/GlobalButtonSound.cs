using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

/// <summary>
/// [역할] (사운드 개편 1b 부터 쉼) 예전에는 씬마다 모든 Button 에 "ButtonClick" 을 붙였다.
/// [이유] 이제 클릭음은 화면 전체 감지(UIPointerSound)가 낸다 — 여기서도 붙이면 두 번 남. 오브젝트는 MainScene 에 남아 있고, 옛 매니저를 거둘 때 지운다(명세 D4).
/// [근거] 사운드 전면 개편 명세 S19
/// </summary>
public class GlobalButtonSound : SingletonMono<GlobalButtonSound>
{
    protected override bool DontDestroy => true;

    [Header("Sound Settings")]
    public string clickSoundName = "ButtonClick"; // SoundManager에 등록된 이름

    private void Start()
    {
        // 씬 로드 이벤트 연결
        SceneManager.sceneLoaded += OnSceneLoaded;
        // 첫 번째 씬 초기화 — (사운드 개편 1b) 버튼마다 붙이지 않음: 화면 전체 감지가 클릭음을 냄(명세 S19)
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // (사운드 개편 1b) 버튼마다 붙이지 않음 — 화면 전체 감지가 클릭음을 냄(명세 S19)
    }

    // 현재 씬의 모든 버튼을 찾아 리스너 추가
    public void AddButtonListeners()
    {
        Button[] buttons = Resources.FindObjectsOfTypeAll<Button>();

        foreach (Button btn in buttons)
        {
            // 중복 등록 방지를 위해 리스너 제거 후 추가
            btn.onClick.RemoveListener(PlayClickSound);
            btn.onClick.AddListener(PlayClickSound);
        }
    }

    private void PlayClickSound()
    {
        if (SoundManager.Instance != null)
        {
            SoundManager.Instance.PlaySound(clickSoundName);
        }
    }
}