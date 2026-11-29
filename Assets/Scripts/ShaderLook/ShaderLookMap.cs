using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// [역할] 재질 교체 전후 대응표: 바뀐 재질 ↔ 원본 백업 재질, 씬 ↔ 옛·새 볼륨 프로필, 기본 프로필 백업.
/// [이유] 되돌리기 메뉴와 F9(지금 ↔ 새)가 원래 모습을 찾으려고. 이 파일과 백업은 아무 씬도 참조하지 않아 빌드에 안 들어감.
/// [근거] 셰이더 통일 명세 L8·L17·L20, 3.1
/// </summary>
public class ShaderLookMap : ScriptableObject
{
    public const string AssetPath = "Assets/ShaderLook/Backup/ShaderLookMap.asset";

    [System.Serializable]
    public class MaterialPair
    {
        public Material current;   // 프로젝트에서 쓰는 재질(셰이더·값이 바뀜)
        public Material backup;    // 바뀌기 전 복사본
    }

    [System.Serializable]
    public class ScenePair
    {
        public string scenePath;
        public VolumeProfile oldProfile;   // 원래 씬 Volume 프로필(파일은 그대로 둠)
        public VolumeProfile newProfile;   // Theme_<씬>
    }

    public List<MaterialPair> materials = new List<MaterialPair>();
    public List<ScenePair> scenes = new List<ScenePair>();
    public VolumeProfile defaultProfileBackup;

    public MaterialPair FindByCurrent(Material m) => materials.Find(p => p.current == m);
    public ScenePair FindScene(string path) => scenes.Find(p => p.scenePath == path);
}
