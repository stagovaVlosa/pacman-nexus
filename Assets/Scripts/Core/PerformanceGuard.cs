using System.Reflection;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Nexus
{
    /// <summary>
    /// Keeps the game smooth on weak integrated GPUs (e.g. the team laptop's Intel HD Graphics 620).
    /// Only rendering settings change - gameplay, levels and content stay exactly the same.
    /// On a weak GPU, while playing: Render Scale 0.75, main light shadows 1024 / 1 cascade, SSAO off.
    /// Strong PCs keep the full look. The original URP asset values are restored when Play stops,
    /// so the project files are not changed. (24 Nov)
    /// </summary>
    public static class PerformanceGuard
    {
        /// <summary>True while the lighter settings are in use (RealisticCity.SetSSAO checks this).</summary>
        public static bool Active { get; private set; }

        static UniversalRenderPipelineAsset urp;
        static float savedScale;
        static int savedShadowRes;
        static int savedCascades;
        static bool savedSSAO;

        static bool IsWeakGpu()
        {
            // 3-day plan 2.2: the browser build always uses the lighter settings - WebGL is much slower than the
            // editor or a Windows build, and the park (about 600 trees, 520k triangles) is the heaviest level
            if (Application.platform == RuntimePlatform.WebGLPlayer) return true;
            string gpu = SystemInfo.graphicsDeviceName ?? "";
            bool intelIntegrated = gpu.Contains("Intel") && !gpu.Contains("Arc");
            return intelIntegrated || SystemInfo.graphicsMemorySize < 1500;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Init()
        {
            // Same frame pacing in every level (3-day plan 1.3): before this nothing capped the frame rate,
            // so light levels ran far faster than heavy ones and felt different. WebGL is paced by the browser.
#if !UNITY_WEBGL
            QualitySettings.vSyncCount = 1;
            Application.targetFrameRate = 60;
#endif
            Active = false;
            if (!IsWeakGpu()) return;
            urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (urp == null) return;

            savedScale = urp.renderScale;
            savedShadowRes = urp.mainLightShadowmapResolution;
            savedCascades = urp.shadowCascadeCount;
            savedSSAO = GetSSAO();

            urp.renderScale = Mathf.Min(savedScale, 0.75f);
            urp.mainLightShadowmapResolution = Mathf.Min(savedShadowRes, 1024);
            urp.shadowCascadeCount = 1;
            Active = true;
            SetSSAOFeature(false);

            Application.quitting -= Restore;
            Application.quitting += Restore;   // also fires when Play mode stops in the editor
            Debug.Log("[Nexus] PerformanceGuard: weak GPU (" + SystemInfo.graphicsDeviceName + ") - Render Scale 0.75, shadows 1024/1, SSAO off while playing.");
        }

        static void Restore()
        {
            Application.quitting -= Restore;
            if (urp == null || !Active) return;
            urp.renderScale = savedScale;
            urp.mainLightShadowmapResolution = savedShadowRes;
            urp.shadowCascadeCount = savedCascades;
            Active = false;
            SetSSAOFeature(savedSSAO);
        }

        static ScriptableRendererData[] Renderers()
        {
            var field = typeof(UniversalRenderPipelineAsset).GetField("m_RendererDataList", BindingFlags.NonPublic | BindingFlags.Instance);
            return field?.GetValue(urp) as ScriptableRendererData[];
        }

        static bool GetSSAO()
        {
            var list = Renderers();
            if (list == null) return false;
            foreach (var rd in list)
            {
                if (rd == null) continue;
                foreach (var f in rd.rendererFeatures)
                    if (f != null && f.GetType().Name == "ScreenSpaceAmbientOcclusion") return f.isActive;
            }
            return false;
        }

        static void SetSSAOFeature(bool on)
        {
            var list = Renderers();
            if (list == null) return;
            foreach (var rd in list)
            {
                if (rd == null) continue;
                foreach (var f in rd.rendererFeatures)
                    if (f != null && f.GetType().Name == "ScreenSpaceAmbientOcclusion" && f.isActive != on) f.SetActive(on);
            }
        }
    }
}
