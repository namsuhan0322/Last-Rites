using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// [역할] 메뉴 "SuHan/Setup Sound Test": 소리 테스트 씬 Assets/Scenes/DevTest/SoundTest.unity 를 새로 만든다(있으면 덮어씀).
///        카메라(듣는 위치) · 빛 · 바닥 · 3D 거리 확인용 큐브 · 확인 창(SoundTestPanel)만 둔다 — 소리 매니저는 넣지 않음
///        (SoundPlayer 가 스스로 생기고, 옛 매니저가 없으면 빈 다리를 만드는지도 이 씬에서 함께 확인, 명세 S14).
/// [이유] 전역 5장 — 테스트 씬은 에디터 메뉴 한 번으로 언제든 다시 만든다. 손으로 고치지 않는다(전역 9장).
/// [근거] 사운드 전면 개편 명세 S14 · 3.4. 다른 테스트 씬 메뉴(SuHan/Setup EffectLook Test 등)와 같은 방식
/// </summary>
public static class SoundTestSceneBuilder
{
    private const string ScenePath = "Assets/Scenes/DevTest/SoundTest.unity";

    [MenuItem("SuHan/Setup Sound Test")]
    public static void Build()
    {
        if (EditorApplication.isPlaying) return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var cam = new GameObject("Main Camera") { tag = "MainCamera" };
        cam.AddComponent<Camera>();
        cam.AddComponent<AudioListener>();   // 듣는 위치
        cam.transform.SetPositionAndRotation(new Vector3(0, 3, -6), Quaternion.Euler(15, 0, 0));

        var light = new GameObject("Directional Light").AddComponent<Light>();
        light.type = LightType.Directional;
        light.transform.rotation = Quaternion.Euler(50, -30, 0);

        var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
        floor.name = "Floor";
        floor.transform.localScale = new Vector3(8, 1, 8);

        var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cube.name = "SoundTestCube (3D 소리 위치)";
        cube.transform.position = new Vector3(0, 0.5f, 2);

        var panel = new GameObject("SoundTestPanel").AddComponent<SoundTestPanel>();
        panel.cube = cube.transform;

        EditorSceneManager.SaveScene(scene, ScenePath);
        Debug.Log("[SoundTestSceneBuilder] 만듦: " + ScenePath);
        EditorUtility.DisplayDialog("소리 테스트 씬", "만들었습니다: " + ScenePath + "\nPlay 를 누르면 왼쪽 위 창 · 오른쪽 위 상태 글씨가 보입니다.", "확인");
    }
}
