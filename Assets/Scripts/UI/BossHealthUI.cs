using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class BossHealthUI : MonoBehaviour
{
    public GameObject bossUIPanel;

    public Slider hpSlider;

    public TMP_Text currentHpText;
    public TMP_Text maxHpText;

    public Actor bossActor;

    // [L2] 보스 이름 글 — 씬마다 연결하지 않아도 되게, 비어 있으면 보스 패널 아래 "HudBossName" 을 찾아 쓴다 (결정 L2-5)
    [SerializeField] private TMP_Text bossNameText;
    public const string BossNameObjectName = "HudBossName";

    private void Start()
    {
        if (bossUIPanel != null)
            bossUIPanel.SetActive(false);

        if (bossActor != null)
            UpdateBossReference(bossActor);
    }

    private void OnDisable()
    {
        if (bossActor != null)
            bossActor.OnHPChanged -= UpdateHealthBar;
    }

    private void UpdateHealthBar(int currentHp, int maxHp)
    {
        int displayHp = Mathf.Max(0, currentHp);

        if (hpSlider != null)
        {
            hpSlider.maxValue = maxHp;
            hpSlider.value = displayHp;
        }

        if (currentHpText != null)
            currentHpText.text = displayHp.ToString();

        if (maxHpText != null)
            maxHpText.text = maxHp.ToString();
    }

    public void ShowBossUI()
    {
        UpdateBossName();   // [L2] 패널을 켜기 전에 이름판을 지금 보스로 — 보스가 없으면 빈 이름이라 이름판이 꺼짐 (결정 L2-5)

        if (bossUIPanel != null)
            bossUIPanel.SetActive(true);

        if (bossActor != null)
            UpdateHealthBar(bossActor.CurrentHP, bossActor.MaxHP);
    }

    public void HideBossUI()
    {
        if (bossUIPanel != null)
            bossUIPanel.SetActive(false);
    }

    public void UpdateBossReference(Actor newBoss)
    {
        if (bossActor != null)
            bossActor.OnHPChanged -= UpdateHealthBar;

        bossActor = newBoss;

        if (bossActor != null)
        {
            bossActor.OnHPChanged += UpdateHealthBar;
            UpdateHealthBar(bossActor.CurrentHP, bossActor.MaxHP);
        }

        UpdateBossName();
    }

    // [L2] 보스 이름 — 적 데이터 이름으로 BossNameRule 이 정함. 모르는 보스면 이름 글을 끈다 (결정 L2-5)
    private void UpdateBossName()
    {
        if (bossNameText == null && bossUIPanel != null)
        {
            foreach (var t in bossUIPanel.GetComponentsInChildren<TMP_Text>(true))
            {
                if (t.gameObject.name == BossNameObjectName) { bossNameText = t; break; }
            }
        }
        if (bossNameText == null) return;

        // EnemyData 에는 따로 이름 칸이 없어 .name 은 UnityEngine.Object.name = 에셋 파일 이름 ("Thema1Boss" · "BR_DragonBoss" …)
        var enemy = bossActor as Enemy;
        string bossName = BossNameRule.DisplayName(enemy != null && enemy.data != null ? ((Object)enemy.data).name : null);
        bossNameText.text = bossName;
        bossNameText.gameObject.SetActive(bossName.Length > 0);
    }

    public void SetBossOnSpawn(Actor spawnedBoss)
    {
        UpdateBossReference(spawnedBoss);
        ShowBossUI();
    }
}