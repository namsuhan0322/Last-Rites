// [역할] 캐릭터·보스·적·던전을 한 화풍(유화풍)으로 그리는 공통 셰이더.
// [이유] 팩마다 다른 셰이더(URP Lit·Piloto·Malbers·RGBRecolor)가 따로 노는 것을 하나로 묶으려고.
// [근거] 셰이더 통일 명세 L2·L8·L11~L15, 3.2·3.3. 속성 이름은 원본 팩과 같게 둔 것이 많음(피격 속성은 바꾸면 안 됨, L14)
Shader "Last-Rites/Painted Lit"
{
    Properties
    {
        [Header(Base)]
        [MainTexture] _BaseMap("바탕 텍스처", 2D) = "white" {}
        [MainColor] _BaseColor("바탕 색", Color) = (1,1,1,1)
        [Toggle(_ALPHATEST_ON)] _AlphaClip("알파 잘라내기", Float) = 0
        _Cutoff("잘라낼 알파", Range(0, 1)) = 0.5
        [Toggle(_NORMALMAP)] _NormalMapOn("노멀 맵", Float) = 0
        [Normal] _BumpMap("노멀", 2D) = "bump" {}
        _BumpScale("노멀 세기 (원래 × 0.2)", Float) = 0.2
        _MaskMap("마스크", 2D) = "white" {}
        [Enum(None,0,URP Metal Smooth,1,Piloto ORM,2,Malbers RMA,3)] _MaskLayout("마스크 배치", Float) = 0
        _Smoothness("매끈함", Range(0, 1)) = 0.5
        _Metallic("금속", Range(0, 1)) = 0
        _OcclusionStrength("가림 세기", Range(0, 1)) = 1

        [Header(Painted)]
        _PaintSaturation("채도", Range(0, 2)) = 1.25
        _BrushScale("붓 자국 크기", Float) = 8
        [Toggle] _RimOn("흰 테두리", Float) = 0

        [Header(Emission)]
        [Toggle(_EMISSION)] _EmissionOn("발광", Float) = 0
        _EmissionMap("발광 맵", 2D) = "white" {}
        [HDR] _EmissionColor("발광 색", Color) = (0,0,0,1)
        _EmissionPower("발광 세기 (드래곤)", Float) = 1
        _Emission_Hue("발광 색상 이동 (드래곤)", Range(-1, 1)) = 0

        [Header(RGB Recolor)]
        [Toggle(_RGB_RECOLOR)] _RgbRecolor("RGB 색 바꾸기 (플레이어·AI)", Float) = 0
        _Color1("색 1 (R)", Color) = (1,1,1,1)
        _Color2("색 2 (G)", Color) = (1,1,1,1)
        _Color3("색 3 (B)", Color) = (1,1,1,1)
        _EyeWhiteColor("흰자", Color) = (1,1,1,1)
        _CorneaColor("각막", Color) = (0,0,0,1)
        _LipColor("입술", Color) = (1,0,0,1)
        _FlashColor("플래시 색 (알파 = 양)", Color) = (1,1,1,0)
        _R_Smoothness("R 매끈함", Range(0, 1)) = 0
        _G_Smoothness("G 매끈함", Range(0, 1)) = 0
        _B_Smoothness("B 매끈함", Range(0, 1)) = 0
        _R_Metallic("R 금속", Range(0, 1)) = 0
        _G_Metallic("G 금속", Range(0, 1)) = 0
        _B_Metallic("B 금속", Range(0, 1)) = 0

        [Header(Color Adjust Malbers)]
        [Toggle(_COLOR_ADJUST)] _ColorAdjust("색 조정 (드래곤)", Float) = 0
        _Tint("틴트", Color) = (1,1,1,1)
        _Hue("색상 이동", Range(-1, 1)) = 0
        _Saturation("채도 (드래곤 원본)", Float) = 1
        _Soft_Light_Tint("소프트 라이트 색", Color) = (0.5,0.5,0.5,1)
        _Soft_Mult("소프트 라이트 세기", Range(0, 1)) = 0

        [Header(Hit Flash)]
        [HDR] _BaseColorTint("피격 색 (Piloto)", Color) = (1,1,1,1)
        _Self_Ilumination_Intensity("피격 양 (Piloto)", Float) = 0
        [HDR] _HitFlashColor("피격 색 (드래곤)", Color) = (0,0,0,1)
        _HitFlashAmount("피격 양 (드래곤)", Float) = 0
        [HDR] _WarnColor("기 모으기 경고 색 (EffectLook)", Color) = (0,0,0,1)
        _WarnAmount("기 모으기 경고 양 (EffectLook)", Float) = 0

        [Enum(UnityEngine.Rendering.CullMode)] _Cull("면 그리기", Float) = 2
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        LOD 300

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull [_Cull]
            ZWrite On

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex PaintedVertex
            #pragma fragment PaintedFragment

            #pragma shader_feature_local _NORMALMAP
            #pragma shader_feature_local_fragment _ALPHATEST_ON
            #pragma shader_feature_local_fragment _EMISSION
            #pragma shader_feature_local_fragment _RGB_RECOLOR
            #pragma shader_feature_local_fragment _COLOR_ADJUST

            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile _ _LIGHT_LAYERS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile _ LIGHTMAP_SHADOW_MIXING
            #pragma multi_compile _ SHADOWS_SHADOWMASK
            #pragma multi_compile _ LIGHTMAP_ON
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #define PAINTED_FORWARD
            #include "PaintedLitInput.hlsl"
            #include "PaintedLitPasses.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex ShadowPassVertex
            #pragma fragment ShadowPassFragment
            #pragma shader_feature_local _ALPHATEST_ON
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "PaintedLitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/ShadowCasterPass.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex DepthOnlyVertex
            #pragma fragment DepthOnlyFragment
            #pragma shader_feature_local _ALPHATEST_ON
            #pragma multi_compile_instancing
            #include "PaintedLitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/DepthOnlyPass.hlsl"
            ENDHLSL
        }

        Pass
        {
            // SSAO 가 쓰는 깊이·노멀 (명세 3.2-5)
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex DepthNormalsVertex
            #pragma fragment DepthNormalsFragment
            #pragma shader_feature_local _ALPHATEST_ON
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
            #pragma multi_compile_instancing
            #include "PaintedLitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/DepthNormalsPass.hlsl"
            ENDHLSL
        }

        Pass
        {
            // 라이트맵 굽기(로비)
            Name "Meta"
            Tags { "LightMode" = "Meta" }
            Cull Off

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex UniversalVertexMeta
            #pragma fragment PaintedFragmentMeta
            #pragma shader_feature_local_fragment _EMISSION
            #pragma shader_feature_local_fragment _RGB_RECOLOR
            #pragma shader_feature_local_fragment _COLOR_ADJUST
            #pragma shader_feature EDITOR_VISUALIZATION
            #define PAINTED_META
            #include "PaintedLitInput.hlsl"
            #include "PaintedLitPasses.hlsl"
            ENDHLSL
        }
    }

    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
