using System.Globalization;
using UnityEngine;
#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
using UnityEngine.Rendering.Universal;
#endif

namespace DawnOfPlay.HitMaster
{
    /// <summary>
    /// Picture quality and smooth play in the web build. Compiled for the web player only: Android, iOS, desktop builds
    /// and the editor never run it (they keep their own quality levels, and MatchManager keeps its 60 fps setting there).
    ///  - Quality level (Project Settings > Quality, used by the web build only): computers get 'Web' (4x MSAA, soft
    ///    2048 px shadows, ambient occlusion), phones and tablets get 'Web Phone' (4x MSAA, soft shadows, no AO).
    ///  - Computers: on ordinary (1x) screens the 3D is drawn at up to 2x and scaled down (sharper edges and textures),
    ///    capped at ComputerMaxPixels so a big window stays light.
    ///  - Phones: renders at most at MaxPixelRatio x instead of the screen's 3x+.
    ///  - Frame pacing (every browser): the browser's own frame loop instead of Unity's timer; every second frame on
    ///    120/144 Hz screens.
    ///  - Slow devices (under 40 fps for 6 s): quality steps down. Computers: no 2x drawing, then the 'Web Phone' level.
    ///    Phones: pixel ratio FallbackPixelRatio and 2x MSAA.
    /// Test overrides in the page address: ?hmdpr=1.5 renders at that ratio, ?hmquality=phone / ?hmquality=computer
    /// picks the level.
    /// Needs Plugins/WebGL/HitMasterWeb.jslib.
    /// </summary>
    public static class WebMobileTuning
    {
        public const float MaxPixelRatio = 2f;
        public const float FallbackPixelRatio = 1.5f;
        /// <summary>Computers: 3D pixels per CSS pixel to aim for (on a 2x Retina screen that is the screen itself).</summary>
        public const float ComputerTargetRatio = 2f;
        /// <summary>Computers: at most this many 3D pixels per frame from the 2x drawing.</summary>
        public const float ComputerMaxPixels = 3000000f;
        public const string ComputerLevel = "Web";
        public const string PhoneLevel = "Web Phone";

        /// <summary>True once a slow device got a lower quality step.</summary>
        public static bool DroppedResolution { get; private set; }
        /// <summary>Name of the quality level in use.</summary>
        public static string Quality { get { return QualitySettings.names.Length > 0 ? QualitySettings.names[QualitySettings.GetQualityLevel()] : ""; } }

#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] static extern double HitMasterWeb_GetDevicePixelRatio();
        [DllImport("__Internal")] static extern void HitMasterWeb_SetDevicePixelRatio(double ratio);
        [DllImport("__Internal")] static extern double HitMasterWeb_ScreenPixelRatio();

        /// <summary>Pixels drawn per CSS pixel right now.</summary>
        public static float PixelRatio => (float)HitMasterWeb_GetDevicePixelRatio();
        /// <summary>The screen's own pixel ratio.</summary>
        public static float ScreenPixelRatio => (float)HitMasterWeb_ScreenPixelRatio();
        /// <summary>3D render scale on top of the pixel ratio.</summary>
        public static float RenderScale { get { var u = Urp; return u != null ? u.renderScale : 1f; } }

        static UniversalRenderPipelineAsset Urp => QualitySettings.renderPipeline as UniversalRenderPipelineAsset;
        static int s_VSync = 1;

        // After the first scene's Awake calls, so this wins over a frame rate set there.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Init()
        {
            bool mobile = Application.isMobilePlatform;   // iPads report a desktop browser and get the computer level
            string q = WebPlatform.UrlValue("hmquality");
            bool phoneLevel = q == "phone" || (q != "computer" && mobile);
            SetLevel(phoneLevel ? PhoneLevel : ComputerLevel);

            double current = HitMasterWeb_GetDevicePixelRatio();
            bool forcedRatio = false;
            string forced = WebPlatform.UrlValue("hmdpr");
            if (!string.IsNullOrEmpty(forced) && double.TryParse(forced, NumberStyles.Float, CultureInfo.InvariantCulture, out double ratio) && ratio > 0.25)
            {
                HitMasterWeb_SetDevicePixelRatio(ratio);
                current = ratio;
                forcedRatio = true;   // keep the tester's choice
            }
            else if (mobile && current > MaxPixelRatio)
            {
                HitMasterWeb_SetDevicePixelRatio(MaxPixelRatio);
                current = MaxPixelRatio;
            }

            var go = new GameObject("Web Tuning");
            go.hideFlags = HideFlags.HideInHierarchy;
            Object.DontDestroyOnLoad(go);
            var w = go.AddComponent<Watcher>();
            w.phone = mobile;
            w.supersample = !phoneLevel && !forcedRatio;
            w.canDrop = !forcedRatio && (!mobile || current > FallbackPixelRatio);
            w.UpdateRenderScale();

            Debug.Log("[WebTuning] " + (mobile ? "phone/tablet" : "computer") + " browser, quality '" + Quality + "', pixel ratio " +
                      current.ToString("0.##", CultureInfo.InvariantCulture) + " (screen " + ScreenPixelRatio.ToString("0.##", CultureInfo.InvariantCulture) +
                      "), 3D scale " + RenderScale.ToString("0.##", CultureInfo.InvariantCulture));
        }

        static void SetLevel(string name)
        {
            int i = System.Array.IndexOf(QualitySettings.names, name);
            if (i >= 0 && i != QualitySettings.GetQualityLevel()) QualitySettings.SetQualityLevel(i, true);
            // Browser-driven frame loop (a level change resets these). With vSyncCount set, the web player ignores targetFrameRate.
            Application.targetFrameRate = -1;
            QualitySettings.vSyncCount = s_VSync;
        }

        /// <summary>Frame rate in 3 s windows: spots 120 Hz screens and devices that can't keep up; keeps the 3D scale fitted to the canvas.</summary>
        class Watcher : MonoBehaviour
        {
            const float Warmup = 3f;
            const float Window = 3f;
            const float HighRefresh = 100f;
            const float Slow = 40f;

            public bool phone;
            public bool supersample;
            public bool canDrop;
            float m_Time;
            int m_Frames;
            int m_SlowWindows;
            int m_Step;
            bool m_RateChecked;
            int m_Width, m_Height;

            public void UpdateRenderScale()
            {
                m_Width = Screen.width;
                m_Height = Screen.height;
                var urp = Urp;
                if (urp == null) return;
                float scale = 1f;
                if (supersample)
                {
                    float ratio = Mathf.Max(0.5f, PixelRatio);
                    float pixels = Mathf.Max(1f, (float)m_Width * m_Height);
                    scale = Mathf.Min(ComputerTargetRatio / ratio, Mathf.Sqrt(ComputerMaxPixels / pixels));
                    scale = Mathf.Clamp(scale, 1f, 2f);
                    scale = Mathf.Round(scale * 20f) / 20f;
                }
                if (!Mathf.Approximately(urp.renderScale, scale)) urp.renderScale = scale;
            }

            void Update()
            {
                if (Screen.width != m_Width || Screen.height != m_Height) UpdateRenderScale();   // window resized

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
                        s_VSync = 2;   // 120 Hz -> steady 60
                        QualitySettings.vSyncCount = 2;
                        Debug.Log("[WebTuning] high refresh screen (" + fps.ToString("0") + " fps): every second frame");
                        return;
                    }
                }
                if (!canDrop) return;
                m_SlowWindows = fps < Slow ? m_SlowWindows + 1 : 0;
                if (m_SlowWindows < 2) return;
                m_SlowWindows = 0;
                StepDown(fps);
            }

            void StepDown(float fps)
            {
                m_Step++;
                DroppedResolution = true;
                string what;
                if (phone)
                {
                    HitMasterWeb_SetDevicePixelRatio(FallbackPixelRatio);
                    var urp = Urp;
                    if (urp != null && urp.msaaSampleCount > 2) urp.msaaSampleCount = 2;
                    what = "pixel ratio " + FallbackPixelRatio + ", 2x MSAA";
                    canDrop = false;
                }
                else if (supersample && RenderScale > 1f)
                {
                    supersample = false;
                    UpdateRenderScale();
                    what = "3D scale 1";
                }
                else
                {
                    SetLevel(PhoneLevel);
                    supersample = false;
                    UpdateRenderScale();
                    what = "quality '" + PhoneLevel + "'";
                    canDrop = false;
                }
                Debug.Log("[WebTuning] slow (" + fps.ToString("0") + " fps), step " + m_Step + ": " + what);
            }
        }
#else
        /// <summary>Pixels drawn per CSS pixel right now (1 outside the browser).</summary>
        public static float PixelRatio => 1f;
        /// <summary>The screen's own pixel ratio (1 outside the browser).</summary>
        public static float ScreenPixelRatio => 1f;
        /// <summary>3D render scale on top of the pixel ratio (1 outside the browser).</summary>
        public static float RenderScale => 1f;
#endif
    }
}
