using System;
using System.Linq;
using LineworkLite.Common.Utils;
using UnityEngine;
using UnityEngine.Rendering;
#if UNITY_6000_0_OR_NEWER
using System.Collections.Generic;
using UnityEngine.Rendering.RenderGraphModule;
#endif
using UnityEngine.Rendering.Universal;

namespace LineworkLite.FreeOutline
{
    [ExcludeFromPreset]
    [DisallowMultipleRendererFeature("Free Outline")]
#if UNITY_6000_0_OR_NEWER
    [SupportedOnRenderer(typeof(UniversalRendererData))]
#endif
    [Tooltip("Free Outline renders outlines by rendering an extruded version of an object behind the original object.")]
    [HelpURL("https://linework.ameye.dev/free-outline")]
    public class FreeOutline : ScriptableRendererFeature
    {
        private class FreeOutlinePass : ScriptableRenderPass
        {
            private FreeOutlineSettings settings;
            private Material mask, outlineBase, clear;
            private readonly ProfilingSampler maskSampler, outlineSampler;

            public FreeOutlinePass()
            {
                profilingSampler = new ProfilingSampler(nameof(FreeOutlinePass));
                maskSampler = new ProfilingSampler(ShaderPassName.Mask);
                outlineSampler = new ProfilingSampler(ShaderPassName.Outline);
            }
            
            public bool Setup(ref FreeOutlineSettings freeOutlineSettings, ref Material maskMaterial, ref Material outlineMaterial, ref Material clearMaterial)
            {
                settings = freeOutlineSettings;
                mask = maskMaterial;
                outlineBase = outlineMaterial;
                clear = clearMaterial;
                renderPassEvent = (RenderPassEvent) freeOutlineSettings.InjectionPoint;

                foreach (var outline in settings.Outlines)
                {
                    if (outline.material == null)
                    {
                        outline.AssignMaterials(outlineBase);
                    }
                }

                foreach (var outline in settings.Outlines)
                {
                    if (!outline.IsActive())
                    {
                        continue;
                    }
                    
                    var material = outline.material;

                    var (srcBlend, dstBlend) = RenderUtils.GetSrcDstBlend(outline.blendMode);
                    material.SetInt(CommonShaderPropertyId.BlendModeSource, srcBlend);
                    material.SetInt(CommonShaderPropertyId.BlendModeDestination, dstBlend);
                    switch (outline.maskingStrategy)
                    {
                        case MaskingStrategy.Stencil:
                            material.SetFloat(CommonShaderPropertyId.CullMode, (float) CullMode.Off);
                            break;
                        case MaskingStrategy.CullFrontFaces:
                            material.SetFloat(CommonShaderPropertyId.CullMode, (float) CullMode.Front);
                            break;
                    }
                    material.SetColor(CommonShaderPropertyId.OutlineColor, outline.color);
                    material.SetColor(ShaderPropertyId.OutlineOccludedColor, outline.occlusion == Occlusion.WhenOccluded ? outline.color : outline.occludedColor);
                    material.SetFloat(ShaderPropertyId.OutlineWidth, outline.width);
                    
                    // Scale with resolution.
                    if (outline.scaleWithResolution) material.EnableKeyword(ShaderFeature.ScaleWithResolution);
                    else material.DisableKeyword(ShaderFeature.ScaleWithResolution);
                    switch (outline.referenceResolution)
                    {
                        case Resolution._480:
                            material.SetFloat(ShaderPropertyId.ReferenceResolution, 480.0f);
                            break;
                        case Resolution._720:
                            material.SetFloat(ShaderPropertyId.ReferenceResolution, 720.0f);
                            break;
                        case Resolution._1080:
                            material.SetFloat(ShaderPropertyId.ReferenceResolution, 1080.0f);
                            break;
                        case Resolution.Custom:
                            material.SetFloat(ShaderPropertyId.ReferenceResolution, outline.customResolution);
                            break;
                    }
                    
                    if (outline.extrusionMethod == ExtrusionMethod.ClipSpaceNormalVector)
                    {
                        material.SetFloat(ShaderPropertyId.OutlineWidth, outline.width);
                        material.SetFloat(ShaderPropertyId.MinOutlineWidth, outline.minWidth);
                    }
                    else
                    {
                        material.SetFloat(ShaderPropertyId.OutlineWidth, outline.width * 0.015f);
                        material.SetFloat(ShaderPropertyId.MinOutlineWidth, outline.minWidth * 0.015f);
                    }
                    if (outline.enableOcclusion) material.EnableKeyword(ShaderFeature.Occlusion);
                    else material.DisableKeyword(ShaderFeature.Occlusion);
                    if (outline.scaling == Scaling.ScaleWithDistance) material.EnableKeyword(ShaderFeature.ScaleWithDistance);
                    else material.DisableKeyword(ShaderFeature.ScaleWithDistance);
                    switch (outline.occlusion)
                    {
                        case Occlusion.Always:
                            material.SetFloat(CommonShaderPropertyId.ZTest, (float) CompareFunction.Always);
                            break;
                        case Occlusion.WhenOccluded:
                            material.SetFloat(CommonShaderPropertyId.ZTest, (float) CompareFunction.GreaterEqual);
                            break;
                        case Occlusion.WhenNotOccluded:
                            material.SetFloat(CommonShaderPropertyId.ZTest, (float) CompareFunction.LessEqual);
                            break;
                        default:
                            throw new ArgumentOutOfRangeException();
                    }
                }

                return settings.Outlines.Any(ShouldRenderOutline);
            }
            
            private static bool ShouldRenderStencilMask(Outline outline)
            {
                return outline.IsActive() && (outline.maskingStrategy == MaskingStrategy.Stencil || outline.occlusion != Occlusion.WhenNotOccluded);
            }

            private static bool ShouldRenderOutline(Outline outline)
            {
                return outline.IsActive();
            }
            
#if UNITY_6000_0_OR_NEWER
            private class PassData
            {
                internal List<RendererListHandle> MaskRendererListHandles = new();
                internal readonly List<RendererListHandle> OutlineRendererListHandles = new();
                // [Last-Rites 수정] 아웃라인마다 테두리를 그리는지 (MaskRendererListHandles와 같은 순서) — BossOutline.md 결정 O2
                internal readonly List<bool> DrawsOutline = new();
                // [L1] 임시 깊이 (MSAA 없음) 를 붙였으면 마스크 전에 스텐실을 0 으로 지운다 — 결정 L1-21
                internal bool ClearStencilFirst;
            }

            // [Last-Rites 수정] 그리는 순서 — BossOutline.md 결정 O6 (테스트 후 추가)
            // 가려져도 보이는 테두리(Always·WhenOccluded)를 먼저, 보일 때만 그리는 테두리(WhenNotOccluded)를 뒤에 그린다. 같은 종류끼리는 목록 순서.
            // 앞에서 그린 테두리는 뒤 아웃라인의 마스크에 지워지지 않으므로, 커서를 올린 보스(WhenNotOccluded)가 그 뒤에 가려진 플레이어 테두리를 지우지 못한다.
            // 목록 순서에 맡기지 않는 이유: 인스펙터에서 끌어 옮길 수 없고 항목 이름이 모두 "Outline"이라 순서를 맞추기 어렵다.
            private readonly List<Outline> drawOrder = new();

            private void FillDrawOrder()
            {
                drawOrder.Clear();
                foreach (var outline in settings.Outlines)
                {
                    if (outline.occlusion != Occlusion.WhenNotOccluded) drawOrder.Add(outline);
                }
                foreach (var outline in settings.Outlines)
                {
                    if (outline.occlusion == Occlusion.WhenNotOccluded) drawOrder.Add(outline);
                }
            }

            // [L1] 깊이 복사 — URP 공개 CopyDepthPass 와 URP 자체 복사 셰이더 (UniversalRendererResources.copyDepthPS) 를 쓴다 (결정 L1-21).
            //      (public 클래스지만 네임스페이스가 UnityEngine.Rendering.Universal.Internal 이라 전체 이름으로 쓴다)
            private UnityEngine.Rendering.Universal.Internal.CopyDepthPass copyDepthPass;
            private bool warnedDepthSkip; // [L1] 깊이 길 Skip 경고를 한 번만 (결정 L1-21)

            // [L1] source (카메라 깊이, MSAA) 를 같은 크기 · 형식의 MSAA 없는 깊이로 복사한다. 복사 셰이더를 못 얻으면 false (결정 L1-21).
            private bool TryCopyDepthWithoutMsaa(RenderGraph renderGraph, ContextContainer frameData, TextureHandle source, out TextureHandle copy)
            {
                copy = TextureHandle.nullHandle;
                if (copyDepthPass == null)
                {
                    var resources = GraphicsSettings.GetRenderPipelineSettings<UniversalRendererResources>();
                    if (resources == null || resources.copyDepthPS == null) return false;
                    copyDepthPass = new UnityEngine.Rendering.Universal.Internal.CopyDepthPass(renderPassEvent, resources.copyDepthPS);
                }

                var desc = renderGraph.GetTextureDesc(source);
                desc.name = "_FreeOutlineDepth";
                desc.msaaSamples = MSAASamples.None;
                desc.bindTextureMS = false;
                desc.clearBuffer = false; // 복사가 깊이를 다 쓰고 (WriteAll), 스텐실은 아웃라인 패스가 지운다 (ClearStencilFirst)
                copy = renderGraph.CreateTexture(desc);
                copyDepthPass.Render(renderGraph, frameData, copy, source, false, "Copy Depth (Free Outline)");
                return true;
            }

            public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
            {
                var resourceData = frameData.Get<UniversalResourceData>();

                // [L1] 색 · 깊이의 MSAA 수가 다르면 한 패스에 붙일 수 없다 (렌더 그래프 오류 "Mismatch in number of MSAA samples").
                //      유니티 6000.6 (URP 17.6) 은 Uber 앞 후처리 (예: 로비의 피사계 심도) 가 돌면 후처리 뒤 색을 MSAA 없이 만들고
                //      카메라 깊이는 MSAA 그대로 둔다 (URP UberPostProcessPass 의 TODO 주석). 그때만 깊이를 MSAA 없는 임시 깊이로 복사해 붙인다.
                //      같으면 지금처럼 카메라 깊이. 어느 길인지는 엔진 없는 규칙 OutlineDepthRule 이 고른다 (결정 L1-21 — 테스트 후 추가).
                var colorSamples = renderGraph.GetRenderTargetInfo(resourceData.activeColorTexture).msaaSamples;
                var depthSamples = renderGraph.GetRenderTargetInfo(resourceData.activeDepthTexture).msaaSamples;
                var depthPath = OutlineDepthRule.Choose(colorSamples, depthSamples);
                if (depthPath == OutlineDepthPath.Skip)
                {
                    // 복사로도 맞출 수 없는 어긋남 — 붙이지 않고 이 프레임은 건너뜀 (렌더 그래프 오류보다 낫다). 콘솔에 한 번만 알림.
                    if (!warnedDepthSkip)
                    {
                        warnedDepthSkip = true;
                        Debug.LogWarning($"[FreeOutline] 색 MSAA {colorSamples} · 깊이 MSAA {depthSamples} — 맞는 깊이를 만들 수 없어 아웃라인을 그리지 않음 (결정 L1-21)");
                    }
                    return;
                }

                var usesDepthCopy = depthPath == OutlineDepthPath.CopyWithoutMsaa;
                var depthTexture = resourceData.activeDepthTexture;
                if (usesDepthCopy && !TryCopyDepthWithoutMsaa(renderGraph, frameData, resourceData.activeDepthTexture, out depthTexture))
                {
                    return; // 복사 셰이더를 못 얻으면 이 프레임은 아웃라인을 건너뜀 — 렌더 그래프 오류로 그 카메라가 안 그려지는 것보다 낫다
                }

                // [Last-Rites 수정] 1. Mask + Outline, per outline in draw order — BossOutline.md 결정 O1·O2·O6
                // 원래는 모든 아웃라인의 마스크를 먼저 칠한 뒤 모든 테두리를 그려서, 커서를 올린 보스의 마스크가
                // 그 뒤에 가려진 플레이어 테두리를 지웠다. 이제 아웃라인 i의 테두리는 그리는 순서에서 0..i 아웃라인의 마스크에만 가려진다.
                FillDrawOrder();
                using (var builder = renderGraph.AddRasterRenderPass<PassData>(ShaderPassName.Outline, out var passData))
                {
                    builder.SetRenderAttachment(resourceData.activeColorTexture, 0);
                    builder.SetRenderAttachmentDepth(depthTexture); // [L1] 카메라 깊이 또는 임시 깊이 (결정 L1-21)

                    InitMaskRendererList(renderGraph, frameData, ref passData);
                    InitOutlineRendererLists(renderGraph, frameData, ref passData);
                    passData.ClearStencilFirst = usesDepthCopy;
                    passData.DrawsOutline.Clear();
                    foreach (var outline in drawOrder)
                    {
                        passData.DrawsOutline.Add(ShouldRenderOutline(outline));
                    }

                    foreach (var rendererListHandle in passData.MaskRendererListHandles)
                    {
                        builder.UseRendererList(rendererListHandle);
                    }
                    foreach (var rendererListHandle in passData.OutlineRendererListHandles)
                    {
                        builder.UseRendererList(rendererListHandle);
                    }

                    builder.AllowPassCulling(false);

                    builder.SetRenderFunc((PassData data, RasterGraphContext context) =>
                    {
                        // [L1] 깊이 복사는 깊이만 써서 임시 깊이의 스텐실 값을 믿을 수 없음 — 마스크 (스텐실 1) 전에 스텐실만 0 으로 (결정 L1-21)
                        if (data.ClearStencilFirst)
                        {
                            context.cmd.ClearRenderTarget(RTClearFlags.Stencil, Color.clear, 1.0f, 0);
                        }

                        var outlineIndex = 0;
                        for (var i = 0; i < data.MaskRendererListHandles.Count; i++)
                        {
                            context.cmd.DrawRendererList(data.MaskRendererListHandles[i]);
                            if (data.DrawsOutline[i])
                            {
                                context.cmd.DrawRendererList(data.OutlineRendererListHandles[outlineIndex++]);
                            }
                        }
                    });
                }

                // 2. Clear stencil.
                // -> Clear the stencil buffer.
                // [L1] 임시 깊이를 썼으면 카메라 깊이의 스텐실은 건드리지 않았고, 이 지우기 패스도 같은 MSAA 어긋남이 나므로 건너뛴다 (결정 L1-21)
                if (!usesDepthCopy)
                {
                    RenderUtils.ClearStencil(renderGraph, resourceData, clear);
                }
            }

            private void InitMaskRendererList(RenderGraph renderGraph, ContextContainer frameData, ref PassData passData)
            {
                passData.MaskRendererListHandles.Clear();
                
                var renderingData = frameData.Get<UniversalRenderingData>();
                var cameraData = frameData.Get<UniversalCameraData>();
                var lightData = frameData.Get<UniversalLightData>();
                
                var sortingCriteria = cameraData.defaultOpaqueSortFlags;

                // [Last-Rites 수정] 목록 대신 그리는 순서 — 결정 O6
                foreach (var outline in drawOrder)
                {
                    var drawingSettings = RenderingUtils.CreateDrawingSettings(RenderUtils.DefaultShaderTagIds, renderingData, cameraData, lightData, sortingCriteria);
                    drawingSettings.overrideMaterial = mask;
                    
                    var renderQueueRange = outline.renderQueue switch
                    {
                        OutlineRenderQueue.Opaque => RenderQueueRange.opaque,
                        OutlineRenderQueue.Transparent => RenderQueueRange.transparent,
                        OutlineRenderQueue.OpaqueAndTransparent => RenderQueueRange.all,
                        _ => throw new ArgumentOutOfRangeException()
                    };
                    
                    var filteringSettings = new FilteringSettings(renderQueueRange, outline.layerMask, outline.RenderingLayer);
                    var renderStateBlock = new RenderStateBlock(RenderStateMask.Nothing);

                    var blendState = BlendState.defaultValue;
                    blendState.blendState0 = new RenderTargetBlendState(0);
                    renderStateBlock.blendState = blendState;
                    
                    // Set stencil state.
                    var stencilState = StencilState.defaultValue;
                    stencilState.enabled = true;
                    stencilState.SetCompareFunction(CompareFunction.Always);
                    stencilState.SetPassOperation(StencilOp.Replace);
                    stencilState.SetFailOperation(StencilOp.Replace);
                    stencilState.SetZFailOperation(StencilOp.Replace);
                    renderStateBlock.mask |= RenderStateMask.Stencil;
                    renderStateBlock.stencilReference = 1;
                    renderStateBlock.stencilState = stencilState;
                    
                    var handle = new RendererListHandle();
                    RenderUtils.CreateRendererListWithRenderStateBlock(renderGraph, ref renderingData.cullResults, drawingSettings, filteringSettings, renderStateBlock,
                        ref handle);
                    passData.MaskRendererListHandles.Add(handle);
                }
            }

            private void InitOutlineRendererLists(RenderGraph renderGraph, ContextContainer frameData, ref PassData passData)
            {
                passData.OutlineRendererListHandles.Clear();

                var renderingData = frameData.Get<UniversalRenderingData>();
                var cameraData = frameData.Get<UniversalCameraData>();
                var lightData = frameData.Get<UniversalLightData>();

                var sortingCriteria = cameraData.defaultOpaqueSortFlags;

                // [Last-Rites 수정] 목록 대신 그리는 순서 — 결정 O6
                foreach (var outline in drawOrder)
                {
                    if (!ShouldRenderOutline(outline))
                    {
                        continue;
                    }
                    
                    var drawingSettings = RenderingUtils.CreateDrawingSettings(RenderUtils.DefaultShaderTagIds, renderingData, cameraData, lightData, sortingCriteria);
                    switch (outline.materialType)
                    {
                        case MaterialType.Basic:
                            drawingSettings.overrideMaterial = outline.material;
                            drawingSettings.overrideMaterialPassIndex = (int) outline.extrusionMethod;
                            drawingSettings.enableInstancing = false;
                            break;
                        case MaterialType.Custom when outline.customMaterial != null:
                            drawingSettings.overrideMaterial = outline.customMaterial;
                            break;
                    }
                    
                    var renderQueueRange = outline.renderQueue switch
                    {
                        OutlineRenderQueue.Opaque => RenderQueueRange.opaque,
                        OutlineRenderQueue.Transparent => RenderQueueRange.transparent,
                        OutlineRenderQueue.OpaqueAndTransparent => RenderQueueRange.all,
                        _ => throw new ArgumentOutOfRangeException()
                    };
         
                    var filteringSettings = new FilteringSettings(renderQueueRange, outline.layerMask, outline.RenderingLayer);

                    // Override stencil state.
                    var renderStateBlock = new RenderStateBlock(RenderStateMask.Nothing);
                    if (ShouldRenderStencilMask(outline))
                    {
                        var stencilState = StencilState.defaultValue;
                        stencilState.enabled = true;
                        stencilState.SetCompareFunction(CompareFunction.NotEqual);
                        stencilState.SetPassOperation(StencilOp.Zero);
                        stencilState.SetFailOperation(StencilOp.Keep); // Why is Zero not possible here?
                        renderStateBlock.mask |= RenderStateMask.Stencil;
                        renderStateBlock.stencilReference = 1;
                        renderStateBlock.stencilState = stencilState;
                    }

                    var handle = new RendererListHandle();
                    RenderUtils.CreateRendererListWithRenderStateBlock(renderGraph, ref renderingData.cullResults, drawingSettings, filteringSettings, renderStateBlock,
                        ref handle);
                    passData.OutlineRendererListHandles.Add(handle);

                }
            }
#endif
            private RTHandle cameraDepthRTHandle;
            
            // [L1] 유니티 6000.4 부터 URP 가 옛 패스 함수 (OnCameraSetup · Execute) 를 없앰 — 렌더 그래프 길 (RecordRenderGraph) 만 남김.
            //      모션 블러 패키지 (MotionBlurRenderPass) 와 같은 막기 (결정 L1-13).
#if !UNITY_6000_4_OR_NEWER
            #pragma warning disable 618, 672
            public override void OnCameraSetup(CommandBuffer cmd, ref RenderingData renderingData)
            {
                ConfigureTarget(cameraDepthRTHandle);
            }
            
            public override void Execute(ScriptableRenderContext context, ref RenderingData renderingData)
            {
                // 1. Mask.
                // -> Render a mask to the stencil buffer.
                var maskCmd = CommandBufferPool.Get();

                using (new ProfilingScope(maskCmd, maskSampler))
                {
                    context.ExecuteCommandBuffer(maskCmd);
                    maskCmd.Clear();

                    var sortingCriteria = renderingData.cameraData.defaultOpaqueSortFlags;

                    foreach (var outline in settings.Outlines)
                    {
                        var renderQueueRange = outline.renderQueue switch
                        {
                            OutlineRenderQueue.Opaque => RenderQueueRange.opaque,
                            OutlineRenderQueue.Transparent => RenderQueueRange.transparent,
                            OutlineRenderQueue.OpaqueAndTransparent => RenderQueueRange.all,
                            _ => throw new ArgumentOutOfRangeException()
                        };

                        var drawingSettings = RenderingUtils.CreateDrawingSettings(RenderUtils.DefaultShaderTagIds, ref renderingData, sortingCriteria);
                        drawingSettings.overrideMaterial = mask;

                        var filteringSettings = new FilteringSettings(renderQueueRange, outline.layerMask, outline.RenderingLayer);
                        var renderStateBlock = new RenderStateBlock(RenderStateMask.Nothing);

                        var blendState = BlendState.defaultValue;
                        blendState.blendState0 = new RenderTargetBlendState(0);
                        renderStateBlock.blendState = blendState;

                        var stencilState = StencilState.defaultValue;
                        stencilState.enabled = true;
                        stencilState.SetCompareFunction(CompareFunction.Always);
                        stencilState.SetPassOperation(StencilOp.Replace);
                        stencilState.SetFailOperation(StencilOp.Replace);
                        stencilState.SetZFailOperation(StencilOp.Replace);
                        renderStateBlock.mask |= RenderStateMask.Stencil;
                        renderStateBlock.stencilReference = 1;
                        renderStateBlock.stencilState = stencilState;

                        context.DrawRenderers(renderingData.cullResults, ref drawingSettings, ref filteringSettings, ref renderStateBlock);
                    }
                }

                context.ExecuteCommandBuffer(maskCmd);
                CommandBufferPool.Release(maskCmd);

                // 2. Outline.
                // -> Render an outline.
                var outlineCmd = CommandBufferPool.Get();

                using (new ProfilingScope(outlineCmd, outlineSampler))
                {
                    CoreUtils.SetRenderTarget(outlineCmd, renderingData.cameraData.renderer.cameraColorTargetHandle, cameraDepthRTHandle); // if using cameraColorRTHandle this does not render in scene view when rendering after post processing with post processing enabled
                    context.ExecuteCommandBuffer(outlineCmd);
                    outlineCmd.Clear();
                    
                    var sortingCriteria = renderingData.cameraData.defaultOpaqueSortFlags;
                    var renderQueueRange = RenderQueueRange.opaque;

                    foreach (var outline in settings.Outlines)
                    {
                        if (!ShouldRenderOutline(outline))
                        {
                            continue;
                        }
                        
                        renderQueueRange = outline.renderQueue switch
                        {
                            OutlineRenderQueue.Opaque => RenderQueueRange.opaque,
                            OutlineRenderQueue.Transparent => RenderQueueRange.transparent,
                            OutlineRenderQueue.OpaqueAndTransparent => RenderQueueRange.all,
                            _ => throw new ArgumentOutOfRangeException()
                        };

                        var drawingSettings = RenderingUtils.CreateDrawingSettings(RenderUtils.DefaultShaderTagIds, ref renderingData, sortingCriteria);
                        drawingSettings.overrideMaterial = outline.material;
                        drawingSettings.overrideMaterialPassIndex = (int) outline.extrusionMethod;
                        drawingSettings.perObjectData = PerObjectData.None;
                        drawingSettings.enableInstancing = false;

                        var filteringSettings = new FilteringSettings(renderQueueRange, outline.layerMask, outline.RenderingLayer);
                        
                        var renderStateBlock = new RenderStateBlock(RenderStateMask.Nothing);
                        if (ShouldRenderStencilMask(outline))
                        {
                            var stencilState = StencilState.defaultValue;
                            stencilState.enabled = true;
                            stencilState.SetCompareFunction(CompareFunction.NotEqual);
                            stencilState.SetPassOperation(StencilOp.Zero);
                            stencilState.SetFailOperation(StencilOp.Keep);
                            renderStateBlock.mask |= RenderStateMask.Stencil;
                            renderStateBlock.stencilReference = 1;
                            renderStateBlock.stencilState = stencilState;
                        }
                        
                        context.DrawRenderers(renderingData.cullResults, ref drawingSettings, ref filteringSettings, ref renderStateBlock);
                    }
                }

                context.ExecuteCommandBuffer(outlineCmd);
                CommandBufferPool.Release(outlineCmd);
                
                // 3. Clear stencil.
                // -> Clear the stencil buffer.
                var clearStencilCmd = CommandBufferPool.Get();
                
                using (new ProfilingScope(clearStencilCmd, outlineSampler))
                {
                    context.ExecuteCommandBuffer(clearStencilCmd);
                    clearStencilCmd.Clear();
                
                    CoreUtils.SetRenderTarget(clearStencilCmd, renderingData.cameraData.renderer.cameraColorTargetHandle, cameraDepthRTHandle); // if using cameraColorRTHandle this does not render in scene view when rendering after post processing with post processing enabled
                    clearStencilCmd.DrawProcedural(Matrix4x4.identity, clear, 0, MeshTopology.Triangles, 3, 1); 
                }
                
                context.ExecuteCommandBuffer(clearStencilCmd);
                CommandBufferPool.Release(clearStencilCmd);
            }
            #pragma warning restore 618, 672
#endif

            public void SetTarget(RTHandle depth)
            {
                cameraDepthRTHandle = depth;
            }

            public override void OnCameraCleanup(CommandBuffer cmd)
            {
                if (cmd == null)
                {
                    throw new ArgumentNullException(nameof(cmd));
                }
                
                cameraDepthRTHandle = null;
            }

            public void Dispose()
            {
                settings = null; // de-reference settings to allow them to be freed from memory
#if UNITY_6000_0_OR_NEWER
                copyDepthPass?.Dispose(); // [L1] 깊이 복사 재질 정리 (결정 L1-21)
                copyDepthPass = null;
#endif
            }
        }

        [SerializeField] private FreeOutlineSettings settings;
        [SerializeField] private ShaderResources shaders;
        private Material maskMaterial, outlineMaterial, clearMaterial;
        private FreeOutlinePass freeOutlinePass;

        /// <summary>
        /// Called
        /// - When the Scriptable Renderer Feature loads the first time.
        /// - When you enable or disable the Scriptable Renderer Feature.
        /// - When you change a property in the Inspector window of the Renderer Feature.
        /// </summary>
        public override void Create()
        {
            if (settings == null) return;
            settings.OnSettingsChanged = null;
            settings.OnSettingsChanged += Create;

            shaders = new ShaderResources().Load();
            freeOutlinePass ??= new FreeOutlinePass();
        }

        /// <summary>
        /// Called
        /// - Every frame, once for each camera.
        /// </summary>
        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
        {
            if (settings == null || freeOutlinePass == null) return;

            // Don't render for some views.
            if (renderingData.cameraData.cameraType == CameraType.Preview
                || renderingData.cameraData.cameraType == CameraType.Reflection
                || renderingData.cameraData.cameraType == CameraType.SceneView && !settings.ShowInSceneView
#if UNITY_6000_0_OR_NEWER
                || UniversalRenderer.IsOffscreenDepthTexture(ref renderingData.cameraData))
#else
                )
#endif
                return;

            if (!CreateMaterials())
            {
                Debug.LogWarning("Not all required materials could be created. Free Outline will not render.");
                return;
            }
            
            var render = freeOutlinePass.Setup(ref settings, ref maskMaterial, ref outlineMaterial, ref clearMaterial);
            if (render) renderer.EnqueuePass(freeOutlinePass);
        }
        
        // [L1] SetupRenderPasses 도 유니티 6000.4 부터 없음 — 렌더 그래프 길은 깊이 대상을 frameData 에서 받음 (결정 L1-13).
#if !UNITY_6000_4_OR_NEWER
        #pragma warning disable 618, 672
        public override void SetupRenderPasses(ScriptableRenderer renderer, in RenderingData renderingData)
        {
            if (settings == null || freeOutlinePass == null || renderingData.cameraData.cameraType == CameraType.SceneView && !settings.ShowInSceneView) return;
            if (renderingData.cameraData.cameraType is CameraType.Preview or CameraType.Reflection) return;

            freeOutlinePass.SetTarget(renderer.cameraDepthTargetHandle);
        }
        #pragma warning restore 618, 672
#endif
        
        /// <summary>
        /// Clean up resources allocated to the Scriptable Renderer Feature such as materials.
        /// </summary>
        override protected void Dispose(bool disposing)
        {
            freeOutlinePass?.Dispose();
            freeOutlinePass = null;
            DestroyMaterials();
        }
        
        private void OnDestroy()
        {
            settings = null; // de-reference settings to allow them to be freed from memory
            freeOutlinePass?.Dispose();
        }

        private void DestroyMaterials()
        {
            CoreUtils.Destroy(maskMaterial);
            CoreUtils.Destroy(outlineMaterial);
            CoreUtils.Destroy(clearMaterial);
        }

        private bool CreateMaterials()
        {
            if (maskMaterial == null)
            {
                maskMaterial = CoreUtils.CreateEngineMaterial(shaders.mask);
            }
            
            if (outlineMaterial == null)
            {
                outlineMaterial = CoreUtils.CreateEngineMaterial(shaders.outline);
            }
            
            if (clearMaterial == null)
            {
                clearMaterial = CoreUtils.CreateEngineMaterial(shaders.clear);
            }

            return maskMaterial != null && outlineMaterial != null && clearMaterial != null;
        }
    }
}