using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace DawnOfPlay.HitMaster
{
    /// <summary>
    /// Smooth play on Android and iOS: 60 frames a second from the first screen on, with the best picture there is. A phone that can't
    /// hold that for a few seconds gets a lighter picture, one step at a time. Only the 3D gets lighter: words, buttons and sticks are
    /// always drawn as sharp as the screen allows.
    ///  - A step that doesn't help is taken back (then the picture was not what is slow), and nothing more is tried.
    ///  - The step is kept for the next start. Not when the phone only got slow after minutes of playing: that is heat.
    ///  - Very high resolutions (1440p phones) are drawn with MostPixels at most: nobody sees more, but the phone gets warm.
    /// The web build has its own rules (WebMobileTuning). In the editor nothing happens by itself; DEBUG > SYSTEM shows the steps and can
    /// set one anywhere.
    /// </summary>
    public static class PhoneTuning
    {
        /// <summary>Frames a second, everywhere in the game.</summary>
        public const int Frames = 60;
        /// <summary>Under this it counts as slow (average of a few seconds).</summary>
        const float Enough = 52f;
        /// <summary>3D pixels in a frame at most.</summary>
        const float MostPixelsAndroid = 3200000f, MostPixelsApple = 4600000f;

        class Step { public string name; public float scale; public int edges, shadow, lamps; public bool soft, glow; }
        static readonly Step[] Steps =
        {
            new Step { name = "best", scale = 1f, edges = 4, shadow = 2048, lamps = 4, soft = true, glow = true },
            // hardly to be seen: a coarser shadow, edges smoothed 2x, a tenth less resolution
            new Step { name = "light", scale = 0.88f, edges = 2, shadow = 1024, lamps = 2, soft = true, glow = true },
            // a little softer picture, shadows with a hard edge
            new Step { name = "lighter", scale = 0.76f, edges = 2, shadow = 1024, lamps = 1, soft = false, glow = true },
            // for the weakest phones: no glow around bright things
            new Step { name = "lightest", scale = 0.64f, edges = 2, shadow = 512, lamps = 0, soft = false, glow = false },
        };
        public static int Count => Steps.Length;
        public static string NameOf(int step) => Steps[Mathf.Clamp(step, 0, Steps.Length - 1)].name;

        const string StepKey = "hm.picture", ForKey = "hm.pictureFor";

        /// <summary>0 = the best picture.</summary>
        public static int Now { get; private set; }
        /// <summary>What happened so far, for the debug panel.</summary>
        public static string Story { get; private set; } = "";
        /// <summary>It watches the frame rate and may change the picture by itself.</summary>
        public static bool Watching => _watcher != null;

        static Watcher _watcher;
        static UniversalRenderPipelineAsset _asset;
        static float _scale;
        static int _edges, _shadow, _lamps;

        static UniversalRenderPipelineAsset Asset => QualitySettings.renderPipeline as UniversalRenderPipelineAsset;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Fresh()
        {
            Now = 0;
            Story = "";
            _watcher = null;
            _asset = null;
        }

#if !UNITY_WEBGL || UNITY_EDITOR
        /// <summary>Phones start at 30 frames a second unless they are told otherwise.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Begin()
        {
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = Frames;
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
            int step = 0;
            // what this phone needed the last time; a new build gets a chance to be faster
            string own = SystemInfo.graphicsDeviceName;
            string kept = PlayerPrefs.GetString(ForKey, "");
            if (kept == own + "|" + Application.buildGUID) step = PlayerPrefs.GetInt(StepKey, 0);
            else if (kept.StartsWith(own + "|")) step = Mathf.Max(0, PlayerPrefs.GetInt(StepKey, 0) - 1);
            Set(step);
            Story = step > 0 ? "started with '" + NameOf(step) + "'" : "";
            Watch();
#endif
        }
#endif

        /// <summary>From now on the frame rate decides.</summary>
        public static void Watch()
        {
            if (_watcher != null) return;
            var go = new GameObject("Phone Tuning") { hideFlags = HideFlags.HideInHierarchy };
            Object.DontDestroyOnLoad(go);
            _watcher = go.AddComponent<Watcher>();
        }

        /// <summary>Changes the picture to this step.</summary>
        public static void Set(int step)
        {
            var urp = Asset;
            if (urp == null) return;
            if (_asset == null)
            {
                _asset = urp;
                _scale = urp.renderScale;
                _edges = urp.msaaSampleCount;
                _shadow = urp.mainLightShadowmapResolution;
                _lamps = urp.maxAdditionalLightsCount;
                SceneManager.sceneLoaded += Arrived;
                Application.quitting += Restore;
            }
            Now = Mathf.Clamp(step, 0, Steps.Length - 1);
            var s = Steps[Now];
            urp.renderScale = Fit() * s.scale;
            urp.msaaSampleCount = Mathf.Min(_edges, s.edges);
            urp.mainLightShadowmapResolution = Mathf.Min(_shadow, s.shadow);
            urp.maxAdditionalLightsCount = Mathf.Min(_lamps, s.lamps);
            Dress();
        }

        /// <summary>So much of the screen's own resolution is worth drawing.</summary>
        static float Fit()
        {
            float most = Application.platform == RuntimePlatform.Android ? MostPixelsAndroid : MostPixelsApple;
            return Mathf.Min(1f, Mathf.Sqrt(most / Mathf.Max(1f, (float)Screen.width * Screen.height)));
        }

        static void Arrived(Scene scene, LoadSceneMode mode) { if (Now > 0) Dress(); }

        /// <summary>What belongs to the scene: the sun's shadow and the glow.</summary>
        static void Dress()
        {
            var s = Steps[Now];
            foreach (var light in Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (light.type == LightType.Directional && light.shadows != LightShadows.None) light.shadows = s.soft ? LightShadows.Soft : LightShadows.Hard;
            foreach (var volume in Object.FindObjectsByType<Volume>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (volume.sharedProfile == null || !volume.sharedProfile.Has<Bloom>() || (s.glow && !volume.HasInstantiatedProfile())) continue;
                if (volume.profile.TryGet(out Bloom bloom)) bloom.active = s.glow;
            }
        }

        /// <summary>The settings are a file of the project: in the editor a match must not change them.</summary>
        static void Restore()
        {
            SceneManager.sceneLoaded -= Arrived;
            Application.quitting -= Restore;
            if (_asset == null) return;
            _asset.renderScale = _scale;
            _asset.msaaSampleCount = _edges;
            _asset.mainLightShadowmapResolution = _shadow;
            _asset.maxAdditionalLightsCount = _lamps;
            _asset = null;
        }

        /// <summary>Looks at the frame rate in windows of a few seconds.</summary>
        class Watcher : MonoBehaviour
        {
            const float Window = 3f, Settle = 1.5f, Warmup = 6f;
            /// <summary>A phone that gets slow later than this is warm, not weak.</summary>
            const float Heat = 240f;

            float _from, _time, _before;
            int _frames, _slow, _width, _height;
            bool _checking, _done;

            void Awake()
            {
                _from = Time.realtimeSinceStartup + Warmup;
                _width = Screen.width;
                _height = Screen.height;
            }

            void OnApplicationPause(bool paused) => Again(Settle);
            void OnApplicationFocus(bool on) => Again(Settle);

            void Again(float after)
            {
                _from = Mathf.Max(_from, Time.realtimeSinceStartup + after);
                _time = 0f;
                _frames = _slow = 0;
            }

            void Update()
            {
                if (Screen.width != _width || Screen.height != _height)
                {
                    // a folding phone was opened or closed
                    _width = Screen.width;
                    _height = Screen.height;
                    Set(Now);
                    Again(Settle);
                }
                float dt = Time.unscaledDeltaTime;
                if (_done || dt > 0.25f || Time.realtimeSinceStartup < _from) return; // loading something is not slow play
                _time += dt;
                _frames++;
                if (_time < Window) return;
                float fps = _frames / _time;
                _time = 0f;
                _frames = 0;

                if (_checking)
                {
                    _checking = false;
                    if (fps < _before * 1.04f && fps < Enough)
                    {
                        // the picture was not what is slow
                        Tell("'" + NameOf(Now) + "' didn't help (" + fps.ToString("0") + " fps)");
                        Set(Now - 1);
                        _done = true;
                        return;
                    }
                    Keep();
                }
                _slow = fps < Enough ? _slow + 1 : 0;
                if (_slow < 2 || Now >= Steps.Length - 1) return;
                _before = fps;
                Set(Now + 1);
                Tell(fps.ToString("0") + " fps: '" + NameOf(Now) + "'");
                _checking = true;
                Again(Settle);
            }

            void Keep()
            {
                if (Time.realtimeSinceStartup > Heat) return;
                PlayerPrefs.SetInt(StepKey, Now);
                PlayerPrefs.SetString(ForKey, SystemInfo.graphicsDeviceName + "|" + Application.buildGUID);
            }

            static void Tell(string what)
            {
                Story += (Story.Length > 0 ? ", then " : "") + what;
                Debug.Log("[Picture] " + what);
            }
        }
    }
}
