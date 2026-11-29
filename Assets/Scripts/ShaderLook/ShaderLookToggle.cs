#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

/// <summary>
/// [역할] 에디터 Play 중 F9 로 "지금(옛 재질·옛 후처리) ↔ 새" 를 바꿔 본다. 씬 파일은 고치지 않는다(Play 를 끝내면 원래대로).
/// [이유] 실제 씬의 조명·적·전투 속에서 바뀐 모습을 비교하려고(질문 6 C).
/// [근거] 셰이더 통일 명세 L7·L20, 3.6. 대응표(ShaderLookMap)를 에디터에서 읽으므로 에디터 전용.
/// </summary>
public class ShaderLookToggle : MonoBehaviour
{
    public static ShaderLookToggle Instance { get; private set; }
    /// 진열장 위 줄처럼 늘 옛 재질로 둘 렌더러(F9 가 바꾸지 않음)
    public static readonly HashSet<Renderer> Excluded = new HashSet<Renderer>();

    public bool MaterialsOld { get; private set; }
    public bool VolumeOld { get; private set; }
    /// 진열장이 테마를 고르면 그 씬의 옛 프로필. null 이면 지금 씬의 대응표 값
    public VolumeProfile OldSceneProfileOverride { get; set; }
    public ShaderLookMap Map => _map;

    private ShaderLookMap _map;
    private readonly Dictionary<Material, Material> _toOld = new Dictionary<Material, Material>();
    private readonly Dictionary<Material, Material> _toNew = new Dictionary<Material, Material>();
    private Volume _oldVolume;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Spawn()
    {
        if (Instance != null) return;
        var go = new GameObject("[ShaderLook F9]");
        DontDestroyOnLoad(go);
        go.AddComponent<ShaderLookToggle>();
        go.AddComponent<ShaderLookTuner>();
    }

    private void Awake()
    {
        Instance = this;
        _map = AssetDatabase.LoadAssetAtPath<ShaderLookMap>(ShaderLookMap.AssetPath);
        if (_map != null)
            foreach (var p in _map.materials)
                if (p.current != null && p.backup != null) { _toOld[p.current] = p.backup; _toNew[p.backup] = p.current; }
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        if (Instance == this) Instance = null;
    }

    private void OnSceneLoaded(Scene s, LoadSceneMode m)
    {
        Excluded.RemoveWhere(r => r == null);
        if (MaterialsOld) SwapMaterials(_toOld);
        RefreshOldVolume();
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.F9)) SetAll(!MaterialsOld);
    }

    public void SetAll(bool old)
    {
        MaterialsOld = old;
        SwapMaterials(old ? _toOld : _toNew);
        SetVolumeOld(old);
    }

    public void SetVolumeOld(bool old)
    {
        VolumeOld = old;
        RefreshOldVolume();
    }

    private static void SwapMaterials(Dictionary<Material, Material> table)
    {
        foreach (var r in FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (Excluded.Contains(r)) continue;
            var mats = r.sharedMaterials;
            bool changed = false;
            for (int i = 0; i < mats.Length; i++)
                if (mats[i] != null && table.TryGetValue(mats[i], out var to)) { mats[i] = to; changed = true; }
            if (changed) r.sharedMaterials = mats;
        }
    }

    /// 옛 후처리 = 옛 기본 프로필 백업 + 옛 씬 프로필을 합친 임시 볼륨(우선순위 1000)
    public void RefreshOldVolume()
    {
        if (_oldVolume != null)
        {
            Destroy(_oldVolume.sharedProfile);
            Destroy(_oldVolume.gameObject);
            _oldVolume = null;
        }
        if (!VolumeOld || _map == null || _map.defaultProfileBackup == null) return;
        var oldScene = OldSceneProfileOverride;
        if (oldScene == null)
        {
            var pair = _map.FindScene(SceneManager.GetActiveScene().path);
            if (pair != null) oldScene = pair.oldProfile;
        }
        var go = new GameObject("[ShaderLook 옛 볼륨]");
        go.transform.SetParent(transform);
        _oldVolume = go.AddComponent<Volume>();
        _oldVolume.isGlobal = true;
        _oldVolume.priority = 1000f;
        _oldVolume.sharedProfile = ShaderLookVolumes.Merge(_map.defaultProfileBackup, oldScene);
    }
}
#endif
