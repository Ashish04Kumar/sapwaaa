using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Sapuwa
{
    /// <summary>
    /// Keeps the frame rate steady. At the start it picks Low, Medium or High for this phone. While playing it watches
    /// how long the graphics chip needs, and draws the 3D picture a little smaller before frames would be dropped, for
    /// example when the phone gets hot. Writing and buttons always stay sharp. First the costly beauty goes (Looks.cs), then
    /// size. Android also tells how warm the phone is: then it does less at once, and from "severe" on 30 pictures a second.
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
        float _most = 1f, _wait = 3f, _good, _slow, _ask = 10f, _calm;
        int _full;
        bool _half;
        AndroidJavaObject _power;

        public int Heat { get; private set; }     // Android's own steps: 0 none, 1 light, 2 moderate, 3 severe, and worse
        bool Hot => Heat >= 2;

        void Awake()
        {
            QualitySettings.vSyncCount = 0;
            _full = frameRate;
            Application.targetFrameRate = frameRate;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            if (Application.isMobilePlatform) QualitySettings.SetQualityLevel(Tier(), true);
            else if (Asked() is int asked) QualitySettings.SetQualityLevel(asked, true);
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

        /// on the computer, to look at a level:  -tier 0
        static int? Asked()
        {
            var a = System.Environment.GetCommandLineArgs();
            int i = System.Array.IndexOf(a, "-tier");
            return i >= 0 && i + 1 < a.Length && int.TryParse(a[i + 1], out int t) ? t : null;
        }

        /// Android 10 and later; older phones only have the clock of the graphics chip
        void Feel()
        {
            _ask -= Time.unscaledDeltaTime;
            if (_ask > 0f) return;
            _ask = 10f;
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                if (_power == null)
                {
                    using var version = new AndroidJavaClass("android.os.Build$VERSION");
                    if (version.GetStatic<int>("SDK_INT") < 29) { _ask = float.MaxValue; return; }
                    using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                    using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                    _power = activity.Call<AndroidJavaObject>("getSystemService", "power");
                }
                Warm(_power.Call<int>("getCurrentThermalStatus"));
            }
            catch (System.Exception e) { Debug.LogWarning("no heat reading: " + e.Message); _ask = float.MaxValue; }
#endif
        }

        /// every ten seconds
        public void Warm(int heat)
        {
            Heat = heat;
            if (Hot)
            {
                _calm = 0f;
                if (!(Looks.I && Looks.I.Less()) && _urp) Set(Scale - 2f * Step);
                if (heat >= 3) Half(true);
            }
            else if (_half && heat == 0 && (_calm += 10f) >= 120f) Half(false);
        }

        /// 30 even pictures look calmer than 45 uneven ones, and the phone gets less warm
        void Half(bool on)
        {
            _half = on; _slow = _calm = 0f;
            frameRate = on ? _full / 2 : _full;
            Application.targetFrameRate = frameRate;
        }

        void OnApplicationFocus(bool _) => _wait = 3f;

        void Update()
        {
            Feel();
            FrameTimingManager.CaptureFrameTimings();
            if (FrameTimingManager.GetLatestTimings(1, _timing) == 0) return;
            float k = 1f - Mathf.Exp(-Time.unscaledDeltaTime * 3f);
            Gpu = Mathf.Lerp(Gpu, (float)_timing[0].gpuFrameTime, k);
            Cpu = Mathf.Lerp(Cpu, (float)_timing[0].cpuFrameTime, k);
            if (!_urp || Gpu <= 0f) return;
            _wait -= Time.unscaledDeltaTime;
            if (_wait > 0f) return;
            float room = 1000f / frameRate;
            bool late = Gpu > room * 0.92f;
            _slow = Application.isMobilePlatform && !_half && (late && Scale <= Least || Cpu > room * 1.25f) ? _slow + Time.unscaledDeltaTime : 0f;
            if (_slow > 8f) { Half(true); _wait = 2f; return; }
            if (late && Looks.I && (Looks.I.Level > 1 || Scale < 0.8f) && Looks.I.Less()) { _wait = 2f; _good = 0f; }
            else if (late && Scale > Least) { Set(Scale - Step); _wait = 0.6f; _good = 0f; }
            else if (Gpu < room * 0.68f && Scale < _most && Heat < 2 && !_half)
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
