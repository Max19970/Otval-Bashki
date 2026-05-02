using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace Otval.Interaction
{
    public sealed class InteractionOutlineRendererFeature : ScriptableRendererFeature
    {
        [SerializeField] private RenderPassEvent passEvent = RenderPassEvent.AfterRenderingTransparents;
        [SerializeField] private Material maskMaterial;
        [SerializeField] private Material compositeMaterial;

        private OutlinePass outlinePass;

        public override void Create()
        {
            EnsureMaterials();
            outlinePass = new OutlinePass
            {
                renderPassEvent = passEvent
            };
        }

        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
        {
            if (renderingData.cameraData.cameraType == CameraType.Preview
                || renderingData.cameraData.cameraType == CameraType.Reflection)
            {
                return;
            }

            EnsureMaterials();
            InteractionOutlineController.Step(Application.isPlaying ? Time.deltaTime : 1f / 60f, Application.isPlaying ? Time.time : Time.realtimeSinceStartup);
            InteractionOutlineSnapshot snapshot = InteractionOutlineController.GetSnapshot();

            if (!snapshot.IsVisible || maskMaterial == null || compositeMaterial == null)
            {
                return;
            }

            outlinePass.Setup(maskMaterial, compositeMaterial, snapshot);
            renderer.EnqueuePass(outlinePass);
        }

        protected override void Dispose(bool disposing)
        {
            outlinePass?.Dispose();
            outlinePass = null;
        }

        private void EnsureMaterials()
        {
            if (maskMaterial == null)
            {
                Shader maskShader = Shader.Find("Otval/Interaction/Outline Mask");

                if (maskShader != null)
                {
                    maskMaterial = CoreUtils.CreateEngineMaterial(maskShader);
                }
            }

            if (compositeMaterial == null)
            {
                Shader compositeShader = Shader.Find("Otval/Interaction/Outline Composite");

                if (compositeShader != null)
                {
                    compositeMaterial = CoreUtils.CreateEngineMaterial(compositeShader);
                }
            }
        }

        private sealed class OutlinePass : ScriptableRenderPass
        {
            private static readonly int OutlineMaskId = Shader.PropertyToID("_OutlineMask");
            private static readonly int SilhouetteMaskId = Shader.PropertyToID("_SilhouetteMask");
            private static readonly int SceneDepthTextureId = Shader.PropertyToID("_SceneDepthTexture");
            private static readonly int OutlineColorId = Shader.PropertyToID("_OutlineColor");
            private static readonly int OutlineWidthId = Shader.PropertyToID("_OutlineWidth");
            private static readonly int OutlineIntensityId = Shader.PropertyToID("_OutlineIntensity");
            private static readonly int PulseStrengthId = Shader.PropertyToID("_PulseStrength");
            private static readonly int PulsePhaseId = Shader.PropertyToID("_PulsePhase");

            private Material maskMaterial;
            private Material compositeMaterial;
            private Material customCompositeSource;
            private Material customCompositeMaterial;
            private InteractionOutlineSnapshot snapshot;

            public void Setup(Material maskMaterial, Material compositeMaterial, InteractionOutlineSnapshot snapshot)
            {
                this.maskMaterial = maskMaterial;
                this.compositeMaterial = ResolveCompositeMaterial(compositeMaterial, snapshot.OutlineMaterial);
                this.snapshot = snapshot;
            }

            public void Dispose()
            {
                if (customCompositeMaterial != null)
                {
                    CoreUtils.Destroy(customCompositeMaterial);
                    customCompositeMaterial = null;
                    customCompositeSource = null;
                }
            }

            private Material ResolveCompositeMaterial(Material defaultMaterial, Material customMaterial)
            {
                if (customMaterial == null)
                {
                    return defaultMaterial;
                }

                if (customCompositeSource == customMaterial && customCompositeMaterial != null)
                {
                    return customCompositeMaterial;
                }

                if (customCompositeMaterial != null)
                {
                    CoreUtils.Destroy(customCompositeMaterial);
                }

                customCompositeSource = customMaterial;
                customCompositeMaterial = new Material(customMaterial)
                {
                    hideFlags = HideFlags.HideAndDontSave
                };
                return customCompositeMaterial;
            }

            public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
            {
                UniversalResourceData resourceData = frameData.Get<UniversalResourceData>();

                if (!resourceData.activeColorTexture.IsValid() || !resourceData.activeDepthTexture.IsValid())
                {
                    return;
                }

                TextureDesc maskDesc = resourceData.activeColorTexture.GetDescriptor(renderGraph);
                maskDesc.name = "_InteractionOutlineMask";
                maskDesc.colorFormat = GraphicsFormat.R8_UNorm;
                maskDesc.msaaSamples = MSAASamples.None;
                maskDesc.clearBuffer = true;
                maskDesc.clearColor = Color.clear;
                maskDesc.depthBufferBits = DepthBits.None;

                TextureHandle mask = renderGraph.CreateTexture(maskDesc);
                TextureDesc silhouetteDesc = maskDesc;
                silhouetteDesc.name = "_InteractionSilhouetteMask";
                TextureHandle silhouetteMask = renderGraph.CreateTexture(silhouetteDesc);

                using (var builder = renderGraph.AddUnsafePass<PassData>("Interaction Outline", out var passData))
                {
                    passData.mask = mask;
                    passData.silhouetteMask = silhouetteMask;
                    passData.depth = resourceData.activeDepthTexture;
                    passData.color = resourceData.activeColorTexture;
                    passData.renderers = snapshot.Renderers;
                    passData.maskMaterial = maskMaterial;
                    passData.compositeMaterial = compositeMaterial;
                    passData.colorValue = snapshot.Color;
                    passData.width = snapshot.Width;
                    passData.intensity = snapshot.Intensity;
                    passData.pulseStrength = snapshot.PulseStrength;
                    passData.pulsePhase = snapshot.PulsePhase;

                    builder.UseTexture(passData.mask, AccessFlags.ReadWrite);
                    builder.UseTexture(passData.silhouetteMask, AccessFlags.ReadWrite);
                    builder.UseTexture(passData.depth, AccessFlags.Read);
                    builder.UseTexture(passData.color, AccessFlags.ReadWrite);
                    builder.AllowPassCulling(false);
                    builder.SetRenderFunc(static (PassData data, UnsafeGraphContext context) => ExecutePass(data, context));
                }
            }

            private static void ExecutePass(PassData data, UnsafeGraphContext context)
            {
                if (data.maskMaterial == null || data.compositeMaterial == null || data.renderers == null || data.renderers.Length == 0)
                {
                    return;
                }

                CommandBuffer commandBuffer = CommandBufferHelpers.GetNativeCommandBuffer(context.cmd);
                context.cmd.SetRenderTarget(data.mask, data.depth);
                context.cmd.ClearRenderTarget(RTClearFlags.Color, Color.clear, 1f, 0);

                for (var i = 0; i < data.renderers.Length; i++)
                {
                    Renderer renderer = data.renderers[i];

                    if (renderer == null || !renderer.enabled || !renderer.gameObject.activeInHierarchy)
                    {
                        continue;
                    }

                    int subMeshCount = Mathf.Max(1, renderer.sharedMaterials != null ? renderer.sharedMaterials.Length : 1);

                    for (var subMesh = 0; subMesh < subMeshCount; subMesh++)
                    {
                        commandBuffer.DrawRenderer(renderer, data.maskMaterial, subMesh, 0);
                    }
                }

                context.cmd.SetRenderTarget(data.silhouetteMask);
                context.cmd.ClearRenderTarget(RTClearFlags.Color, Color.clear, 1f, 0);

                for (var i = 0; i < data.renderers.Length; i++)
                {
                    Renderer renderer = data.renderers[i];

                    if (renderer == null || !renderer.enabled || !renderer.gameObject.activeInHierarchy)
                    {
                        continue;
                    }

                    int subMeshCount = Mathf.Max(1, renderer.sharedMaterials != null ? renderer.sharedMaterials.Length : 1);

                    for (var subMesh = 0; subMesh < subMeshCount; subMesh++)
                    {
                        commandBuffer.DrawRenderer(renderer, data.maskMaterial, subMesh, 1);
                    }
                }

                SetTextureIfPresent(data.compositeMaterial, OutlineMaskId, data.mask);
                SetTextureIfPresent(data.compositeMaterial, SilhouetteMaskId, data.silhouetteMask);
                SetTextureIfPresent(data.compositeMaterial, SceneDepthTextureId, data.depth);
                SetColorIfPresent(data.compositeMaterial, OutlineColorId, data.colorValue);
                SetFloatIfPresent(data.compositeMaterial, OutlineWidthId, data.width);
                SetFloatIfPresent(data.compositeMaterial, OutlineIntensityId, data.intensity);
                SetFloatIfPresent(data.compositeMaterial, PulseStrengthId, data.pulseStrength);
                SetFloatIfPresent(data.compositeMaterial, PulsePhaseId, data.pulsePhase);

                context.cmd.SetRenderTarget(data.color);
                commandBuffer.DrawProcedural(Matrix4x4.identity, data.compositeMaterial, 0, MeshTopology.Triangles, 3, 1);
            }

            private static void SetTextureIfPresent(Material material, int propertyId, TextureHandle texture)
            {
                if (material.HasProperty(propertyId))
                {
                    material.SetTexture(propertyId, texture);
                }
            }

            private static void SetColorIfPresent(Material material, int propertyId, Color value)
            {
                if (material.HasProperty(propertyId))
                {
                    material.SetColor(propertyId, value);
                }
            }

            private static void SetFloatIfPresent(Material material, int propertyId, float value)
            {
                if (material.HasProperty(propertyId))
                {
                    material.SetFloat(propertyId, value);
                }
            }

            private sealed class PassData
            {
                public TextureHandle mask;
                public TextureHandle silhouetteMask;
                public TextureHandle depth;
                public TextureHandle color;
                public Renderer[] renderers;
                public Material maskMaterial;
                public Material compositeMaterial;
                public Color colorValue;
                public float width;
                public float intensity;
                public float pulseStrength;
                public float pulsePhase;
            }
        }
    }
}
