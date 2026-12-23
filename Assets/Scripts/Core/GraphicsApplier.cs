using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace USR
{
    /// <summary>Menerapkan kualitas grafis: render scale, bayangan, MSAA, dan refleksi.</summary>
    public static class GraphicsApplier
    {
        public static readonly string[] Names = { "Rendah", "Sedang", "Tinggi" };

        public static void Apply()
        {
            int q = Mathf.Clamp(SaveSystem.Data.settings.quality, 0, 2);
            QualitySettings.vSyncCount = 0;
            QualitySettings.realtimeReflectionProbes = q > 0;

            UniversalRenderPipelineAsset urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (urp == null) return;
            urp.renderScale = q == 0 ? 0.7f : q == 1 ? 0.9f : 1f;
            urp.shadowDistance = q == 0 ? 25f : q == 1 ? 60f : 110f;
            urp.msaaSampleCount = q == 2 ? 4 : q == 1 ? 2 : 1;
        }
    }
}
