using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Sapuwa
{
    /// <summary>
    /// Keeps the frame rate steady. At the start it picks Low, Medium or High for this phone. While playing it watches
    /// how long the graphics chip needs, and draws the 3D picture a little smaller before frames would be dropped, for
    /// example when the phone gets hot. Writing and buttons always stay sharp.
    /// </summary>
    public class Quality : MonoBehaviour
    {
        const float Least = 0.6f, Step = 0.05f;
        public int frameRate = 60;

        public float Scale { get; private set; } = 1f;
        public float Gpu { get; private set; }    // milliseconds, smoothed
        public float Cpu { get; private set; }

        readonly FrameTiming[] _timing = new FrameTiming[1];
        UniversalRenderPipelineAsset _urp;
        float _most = 1f, _wait, _good;

        void Awake()
        {
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = frameRate;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            if (Application.isMobilePlatform) QualitySettings.SetQualityLevel(Tier(), true);
            // in the editor the asset on disk must stay as it is
            _urp = Application.isEditor ? null : QualitySettings.renderPipeline as UniversalRenderPipelineAsset ?? GraphicsSettings.defaultRenderPipeline as UniversalRenderPipelineAsset;
            if (_urp) _most = Scale = _urp.renderScale;
        }

        /// 0 = Low, 1 = Medium, 2 = High
        static int Tier()
        {
            int ram = SystemInfo.systemMemorySize, cores = SystemInfo.processorCount;
            bool vulkan = SystemInfo.graphicsDeviceType == GraphicsDeviceType.Vulkan;
            if (ram < 4200 || cores < 6 || !vulkan && ram < 5500) return 0;
            return ram > 7200 && vulkan && SystemInfo.processorFrequency > 2600 ? 2 : 1;
        }

        void Update()
        {
            FrameTimingManager.CaptureFrameTimings();
            if (FrameTimingManager.GetLatestTimings(1, _timing) == 0) return;
            float k = 1f - Mathf.Exp(-Time.unscaledDeltaTime * 3f);
            Gpu = Mathf.Lerp(Gpu, (float)_timing[0].gpuFrameTime, k);
            Cpu = Mathf.Lerp(Cpu, (float)_timing[0].cpuFrameTime, k);
            if (!_urp || Gpu <= 0f) return;
            _wait -= Time.unscaledDeltaTime;
            if (_wait > 0f) return;
            float room = 1000f / frameRate;
            if (Gpu > room * 0.92f && Scale > Least) { Set(Scale - Step); _wait = 0.6f; _good = 0f; }
            else if (Gpu < room * 0.68f && Scale < _most)
            {
                _good += Time.unscaledDeltaTime;                      // back up only after some calm seconds, so it never swings
                if (_good > 4f) { Set(Scale + Step); _good = 0f; _wait = 1f; }
            }
            else _good = 0f;
        }

        void Set(float s) { Scale = Mathf.Clamp(s, Least, _most); _urp.renderScale = Scale; }
        void OnDestroy() { if (_urp) _urp.renderScale = _most; }
    }
}
