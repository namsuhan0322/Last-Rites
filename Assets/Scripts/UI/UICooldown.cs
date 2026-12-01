using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// [역할] 스킬 5칸·포션·회피의 쿨타임 가림막과 포션 개수·회피 남은 초를 화면에 보여 준다.
/// [이유] 스킬 5칸을 칸 순서(SkillSlot) 반복문으로 처리해 같은 줄 5번 반복을 없앤다.
/// [근거] 명세 3.5, 결정 R31 / Q10(_rollBg 비었을 때 오류)은 버그 수정 1단계에서 고침
///        game-pipeline 결정 L2-7: 회피 칸은 늘 보이고(시안 B — 스킬 줄 오른쪽 고정 칸), 쿨타임 동안만 가림막 · 남은 초
/// </summary>
public class UICooldown : MonoBehaviour
{
    [Header("플레이어 레퍼런스")]
    public PlayerController Player;

    [Header("쿨타임 가림막 이미지")]
    [SerializeField] private Image _QSkillImage;
    [SerializeField] private Image _WSkillImage;
    [SerializeField] private Image _ESkillImage;
    [SerializeField] private Image _RSkillImage;
    [SerializeField] private Image _VSkillImage;
    [SerializeField] private Image _PotionImage;
    [SerializeField] private Image _RollImage;

    [SerializeField] private GameObject _rollBg;

    [Header("아이템 텍스트")]
    [SerializeField] private TextMeshProUGUI _potionCountText;
    [SerializeField] private TextMeshProUGUI _rollCoolTimeText;

    [Header("쿨타임 색상 설정")]
    [SerializeField] private Color _normalCooldownColor = new Color(0f, 0f, 0f, 0.7f);
    [SerializeField] private Color _emptyPotionColor = new Color(1f, 0f, 0f, 0.5f);

    private Image[] _skillImages;   // Q/W/E/R/V 순서 (SkillSlot 값과 같은 순서)

    private void Awake()
    {
        // 인스펙터의 이미지 5개를 칸 순서대로 한 번 묶는다 (필드는 씬에 저장된 참조라 그대로 둔다)
        _skillImages = new[] { _QSkillImage, _WSkillImage, _ESkillImage, _RSkillImage, _VSkillImage };

        // [L2] 연결 바로잡기 — 남은 초 글이 회피 칸 밖을 가리키면 회피 칸 안 CoolTimeText 를 쓴다
        //      (TutorialScene 은 물약 칸 키 글자 "1" 을 가리켜, 회피 남은 초가 물약 키를 덮어썼다 — 씬은 고치지 않음, 결정 L2-7)
        if (_rollBg != null && _rollCoolTimeText != null && !_rollCoolTimeText.transform.IsChildOf(_rollBg.transform))
        {
            _rollCoolTimeText = null;
            foreach (var t in _rollBg.GetComponentsInChildren<TextMeshProUGUI>(true))
                if (t.name == "CoolTimeText") { _rollCoolTimeText = t; break; }
        }
    }

    private void Start()
    {
        ShowRollSlot();
    }

    // [L2] 회피 칸은 늘 보인다 — 예전에는 Start 에서 끄고 쿨타임 동안만 켰다 (결정 L2-7).
    //      처음에는 가림막 · 남은 초 없음 (프리팹에 미리 보기 값 "7s" 가 저장돼 있음 — 남은 시간 0 이면 UpdateSkillUI 가 가림막을 끔)
    private void ShowRollSlot()
    {
        if (_rollBg != null) _rollBg.SetActive(true);
        UpdateSkillUI(_RollImage, 0f, 1f);
        if (_rollCoolTimeText != null) _rollCoolTimeText.text = "";
    }

    private void Update()
    {
        // [L2] 플레이어를 잃으면 보일 회피 쿨타임이 없다 — 칸은 켜 둔 채 가림막 · 남은 초를 비움 (결정 L2-7).
        //      무기 검사는 스킬 칸에만 — 회피 표시는 무기와 상관없이 갱신
        if (Player == null)
        {
            ShowRollSlot();
            return;
        }

        UpdateUI();
    }

    private void UpdateUI()
    {
        if (Player == null) return;

        // [L2] 회피 칸은 늘 켜 두고, 쿨타임 동안만 가림막과 남은 초를 보인다 (결정 L2-7 — 칸 켜고 끄기는 Start 로 옮김).
        //      DashTimer · dashCooldown 은 플레이어 값이라 무기가 없어도 갱신한다.
        UpdateSkillUI(_RollImage, Player.DashTimer, Player.dashCooldown);
        if (_rollCoolTimeText != null)
        {
            _rollCoolTimeText.text = Player.DashTimer > 0f ? $"{Mathf.CeilToInt(Player.DashTimer)}s" : "";
        }

        if (Player.CurrentWeapon == null) return;   // 아래 스킬 · 물약 칸은 예전처럼 무기가 있을 때만

        // 스킬 5칸
        for (int i = 0; i < _skillImages.Length; i++)
        {
            SkillSlot slot = (SkillSlot)i;
            UpdateSkillUI(_skillImages[i], Player.GetSkillTimer(slot), Player.CurrentWeapon.GetSkill(slot).Cooldown);
        }

        UpdateSkillUI(_PotionImage, Player.Potion_Timer, Player.potionCooldown);

        if (_potionCountText != null && _PotionImage != null)
        {
            if (Player.currentPotionCount <= 0)
            {
                _potionCountText.text = "0";

                _PotionImage.color = _emptyPotionColor;
                _PotionImage.gameObject.SetActive(true);
                _PotionImage.fillAmount = 1f;
            }
            else
            {
                _potionCountText.text = Player.currentPotionCount.ToString();

                _PotionImage.color = _normalCooldownColor;
                UpdateSkillUI(_PotionImage, Player.Potion_Timer, Player.potionCooldown);
            }
        }
    }

    private void UpdateSkillUI(Image coolImage, float currentTimer, float maxCooldown)
    {
        if (coolImage == null) return;

        if (currentTimer > 0)
        {
            coolImage.gameObject.SetActive(true);

            coolImage.fillAmount = currentTimer / maxCooldown;
        }
        else
        {
            coolImage.gameObject.SetActive(false);
        }
    }
}