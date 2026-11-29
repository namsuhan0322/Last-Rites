using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// [역할] 범위 표시 통일 대응표: 메뉴 1 이 바꾼 "프리팹의 표시 칸"마다 옛 값과 새 값(범위 표시 프리팹)을 적어 둔다.
/// [이유] 메뉴 2 되돌리기가 이 표대로 옛 표시를 다시 연결하려고. 옛 표시 프리팹은 지우지 않는다(E8).
/// [근거] 이펙트 밝기·색 맞추기 명세 E8, 3.1. 파일 Assets/EffectLook/Backup/EffectLookMap.asset(아무도 참조하지 않아 빌드에 안 들어감).
/// </summary>
public class EffectLookMap : ScriptableObject
{
    public const string AssetPath = "Assets/EffectLook/Backup/EffectLookMap.asset";

    [Serializable]
    public class FieldLink
    {
        public string prefabPath;     // 바꾼 프리팹
        public string component;      // 컴포넌트 형식 이름(예: WolfBoss)
        public string field;          // 직렬화 칸 이름(예: slashIndicatorPrefab)
        public GameObject oldValue;   // 바꾸기 전 값(되돌리기용)
        public GameObject newValue;   // 넣은 범위 표시 프리팹
    }

    public List<FieldLink> links = new List<FieldLink>();

    public FieldLink Find(string prefabPath, string component, string field)
        => links.Find(l => l.prefabPath == prefabPath && l.component == component && l.field == field);
}
