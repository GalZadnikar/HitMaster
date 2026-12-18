using System.Globalization;
using UnityEngine;
#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace DawnOfPlay.HitMaster
{
    /// <summary>
    /// Smooth play in the web build. Compiled for the web player only: Android, iOS, desktop builds and the editor
    /// never run it (MatchManager keeps its 60 fps setting there).
    ///  - Frame pacing (every browser): the browser's own frame loop instead of Unity's timer (a fixed 60 fps cap
    ///    makes motion uneven in a browser); every second frame on 120/144 Hz screens.
    ///  - Resolution (phones and tablets): renders at most at MaxPixelRatio x instead of the screen's 3x+.
    ///  - Weak phones: if it stays under 40 fps after the start, the resolution drops once more to FallbackPixelRatio.
    /// Test override in the page address: ?hmdpr=1.5 renders at that ratio.
    /// Needs Plugins/WebGL/HitMasterWeb.jslib.
    /// </summary>
    public static class WebMobileTuning
    {
        public const float MaxPixelRatio = 2f;
        public const float FallbackPixelRatio = 1.5f;

        /// <summary>True once a slow phone got the lower resolution.</summary>
        public static bool DroppedResolution { get; private set; }

#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] static extern double HitMasterWeb_GetDevicePixelRatio();
        [DllImport("__Internal")] static extern void HitMasterWeb_SetDevicePixelRatio(double ratio);
        [DllImport("__Internal")] static extern double HitMasterWeb_ScreenPixelRatio();

        /// <summary>Pixels drawn per CSS pixel right now.</summary>
        public static float PixelRatio => (float)HitMasterWeb_GetDevicePixelRatio();
        /// <summary>The screen's own pixel ratio.</summary>
        public static float ScreenPixelRatio => (float)HitMasterWeb_ScreenPixelRatio();

        // After the first scene's Awake calls, so this wins over a frame rate set there.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Init()
        {
            // Browser-driven frame loop. With vSyncCount set, the web player ignores targetFrameRate.
            Application.targetFrameRate = -1;
            QualitySettings.vSyncCount = 1;

            bool mobile = Application.isMobilePlatform;   // iPads report a desktop browser and keep full resolution
            double current = HitMasterWeb_GetDevicePixelRatio();
            string forced = WebPlatform.UrlValue("hmdpr");
            if (!string.IsNullOrEmpty(forced) && double.TryParse(forced, NumberStyles.Float, CultureInfo.InvariantCulture, out double ratio) && ratio > 0.25)
            {
                HitMasterWeb_SetDevicePixelRatio(ratio);
                current = ratio;
                mobile = false;   // keep the tester's choice
            }
            else if (mobile && current > MaxPixelRatio)
            {
                HitMasterWeb_SetDevicePixelRatio(MaxPixelRatio);
                current = MaxPixelRatio;
            }
            Debug.Log("[WebTuning] " + (Application.isMobilePlatform ? "phone/tablet" : "computer") + " browser, pixel ratio " +
                      current.ToString("0.##", CultureInfo.InvariantCulture) + " (screen " + ScreenPixelRatio.ToString("0.##", CultureInfo.InvariantCulture) + ")");

            var go = new GameObject("Web Tuning");
            go.hideFlags = HideFlags.HideInHierarchy;
            Object.DontDestroyOnLoad(go);
            go.AddComponent<Watcher>().canDrop = mobile && current > FallbackPixelRatio;
        }

        /// <summary>Frame rate in 3 s windows: spots 120 Hz screens and phones that can't keep up.</summary>
        class Watcher : MonoBehaviour
        {
            const float Warmup = 3f;
            const float Window = 3f;
            const float HighRefresh = 100f;
            const float Slow = 40f;

            public bool canDrop;
            float m_Time;
            int m_Frames;
            int m_SlowWindows;
            bool m_RateChecked;

            void Update()
            {
                float dt = Time.unscaledDeltaTime;
                if (Time.realtimeSinceStartup < Warmup || dt > 0.25f) return;   // start-up, or the tab was hidden
                m_Time += dt;
                m_Frames++;
                if (m_Time < Window) return;
                float fps = m_Frames / m_Time;
                m_Time = 0f;
                m_Frames = 0;

                if (!m_RateChecked)
                {
                    m_RateChecked = true;
                    if (fps > HighRefresh)
                    {
                        QualitySettings.vSyncCount = 2;   // 120 Hz -> steady 60
                        Debug.Log("[WebTuning] high refresh screen (" + fps.ToString("0") + " fps): every second frame");
                        return;
                    }
                }
                if (!canDrop) { enabled = false; return; }
                m_SlowWindows = fps < Slow ? m_SlowWindows + 1 : 0;
                if (m_SlowWindows < 2) return;
                HitMasterWeb_SetDevicePixelRatio(FallbackPixelRatio);
                DroppedResolution = true;
                Debug.Log("[WebTuning] slow phone (" + fps.ToString("0") + " fps): pixel ratio " + FallbackPixelRatio);
                enabled = false;
            }
        }
#else
        /// <summary>Pixels drawn per CSS pixel right now (1 outside the browser).</summary>
        public static float PixelRatio => 1f;
        /// <summary>The screen's own pixel ratio (1 outside the browser).</summary>
        public static float ScreenPixelRatio => 1f;
#endif
    }
}
