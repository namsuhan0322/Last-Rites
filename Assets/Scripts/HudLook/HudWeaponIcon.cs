using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// [역할] HUD 초상 틀 안 그림을 플레이어의 지금 무기 아이콘(WeaponSO.weaponIcon)으로 보여 준다. 무기가 바뀌면 따라 바뀐다.
///        플레이어가 없거나(아직 안 생김 · 사라짐) 무기 · 아이콘이 없으면 그림을 끈다 — 프리팹의 미리 보기 그림이 남지 않게.
/// [이유] PlayerController.CurrentWeapon 은 바뀜 알림이 없는 칸이라, 프레임마다 지난 무기와 견줘 바뀐 때만 그림을 바꾼다.
///        플레이어 찾기는 못 찾았을 때만 0.5초마다 (프레임마다 찾지 않음).
/// [근거] game-pipeline 결정 L2-1 (시안 B — 왼쪽 아래 초상 틀에 지금 무기) · L2-6 (Claude 제안 — 무기 아이콘 = WeaponSO.weaponIcon)
/// </summary>
[RequireComponent(typeof(Image))]
public class HudWeaponIcon : MonoBehaviour
{
    private const float FindInterval = 0.5f;

    private Image _image;
    private PlayerController _player;
    private float _nextFind;
    private WeaponSO _shown;
    private bool _first = true;

    private void Awake()
    {
        _image = GetComponent<Image>();
    }

    private void Update()
    {
        if (_player == null && Time.unscaledTime >= _nextFind)
        {
            _player = FindFirstObjectByType<PlayerController>();
            _nextFind = Time.unscaledTime + FindInterval;
        }

        WeaponSO weapon = _player != null ? _player.CurrentWeapon : null;   // 플레이어가 없으면 무기 없음으로 다룸
        if (!_first && weapon == _shown) return;
        _first = false;
        _shown = weapon;

        Sprite icon = weapon != null ? weapon.weaponIcon : null;
        _image.sprite = icon;
        _image.enabled = icon != null;   // 무기 · 아이콘이 없으면 빈 틀만 (미리 보기 그림 · 흰 사각형을 그리지 않음)
    }
}
