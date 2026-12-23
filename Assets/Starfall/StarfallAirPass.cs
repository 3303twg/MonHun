using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.RenderGraphModule.Util;
using UnityEngine.Rendering.Universal;

namespace Starfall
{
    // Refract the combined scene and transparent fire before bloom, only on the spell camera.
    internal sealed class StarfallAirPass : ScriptableRenderPass
    {
        readonly MaterialPropertyBlock parameters = new();
        Material material;

        public StarfallAirPass()
        {
            renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing;
            requiresIntermediateTexture = true;
        }

        public void Enqueue(Camera camera, Material effect, Vector3 center, float radius, float age, float strength)
        {
            Vector3 viewport = camera.WorldToViewportPoint(center);
            if (viewport.z <= camera.nearClipPlane || !camera.TryGetComponent(out UniversalAdditionalCameraData data)) return;

            float size = camera.WorldToViewportPoint(center+camera.transform.up*radius).y-viewport.y;
            if (size <= 0) return;
            material = effect;
            parameters.Clear();
            parameters.SetVector("_Impact", new Vector4(viewport.x, viewport.y, size, age));
            parameters.SetFloat("_Strength", strength);
            data.scriptableRenderer.EnqueuePass(this);
        }

        public override void RecordRenderGraph(RenderGraph graph, ContextContainer frame)
        {
            var resources = frame.Get<UniversalResourceData>();
            if (resources.isActiveTargetBackBuffer) return;
            var source = resources.activeColorTexture;
            var desc = graph.GetTextureDesc(source);
            desc.name = "Starfall heat refraction";
            desc.clearBuffer = false;
            var result = graph.CreateTexture(desc);
            var blit = new RenderGraphUtils.BlitMaterialParameters(source, result, material, 0)
            {
                propertyBlock = parameters
            };
            graph.AddBlitPass(blit, passName: desc.name);
            resources.cameraColor = result;
        }
    }
}
