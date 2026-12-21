using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace DawnOfPlay.HitMaster
{
    /// <summary>
    /// Frame-rate meter for the web build, switched on from the page address (does nothing without it):
    ///   ?hmperf          small overlay (fps, slowest frames, render size, memory) and a "[HMPERF]" console line every 10 s
    ///   ?hmperf=60       also measures 60 s of live match time and logs one "[HMPERF] RESULT ..." line
    ///   &amp;hmnooverlay     no overlay (console lines only)
    ///   &amp;hmreport        also send the lines back to the page's server (the Web Build &amp; Check tool's test server
    ///                    shows them in the editor, so a phone's numbers arrive without a cable)
    /// With ?hmbot the bot plays for you, so <c>?hmbot&amp;hmperf=60</c> is a hands-free performance run.
    /// Web build only. Open it on a phone through the Web Build &amp; Check tool's local server to test real devices.
    /// </summary>
    public class WebPerfProbe : MonoBehaviour
    {
        const float SlowFrame = 1f / 30f;

        float _measureSeconds;
        bool _overlay = true;
        readonly List<float> _window = new List<float>(256);
        float _windowTime;
        readonly List<float> _run = new List<float>(8192);
        float _runTime;
        bool _runDone;
        readonly List<float> _all = new List<float>(4096);
        float _allTime;
        float _nextLog = 10f;
        int _stalls;
        string _text = "measuring...";
        MatchManager _match;
        GUIStyle _style;
        Texture2D _bg;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Init()
        {
            if (!WebPlatform.IsWeb) return;
            string value = WebPlatform.UrlValue("hmperf");
            if (value == null) return;
            var go = new GameObject("Web Perf Probe");
            go.hideFlags = HideFlags.HideInHierarchy;
            DontDestroyOnLoad(go);
            var probe = go.AddComponent<WebPerfProbe>();
            if (float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out float seconds)) probe._measureSeconds = seconds;
            probe._overlay = WebPlatform.UrlValue("hmnooverlay") == null;
            Debug.Log("[HMPERF] on" + (probe._measureSeconds > 0f ? ", measuring " + probe._measureSeconds + " s of match time" : "") + " | " + Device());
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (dt <= 0f) return;
            if (dt > 0.5f) { _stalls++; return; }   // tab hidden or a long stall: counted, kept out of the averages

            _window.Add(dt);
            _windowTime += dt;
            if (_windowTime >= 1f)
            {
                _text = Line(_window, _windowTime);
                _window.Clear();
                _windowTime = 0f;
            }

            _all.Add(dt);
            _allTime += dt;
            if (Time.realtimeSinceStartup >= _nextLog)
            {
                _nextLog = Time.realtimeSinceStartup + 10f;
                Report("[HMPERF] t=" + Time.realtimeSinceStartup.ToString("0") + " " + Line(_all, _allTime) + Context());
                _all.Clear();
                _allTime = 0f;
            }

            if (_measureSeconds > 0f && !_runDone)
            {
                if (_match == null) _match = FindAnyObjectByType<MatchManager>();
                if (_match != null && _match.InMatch && _match.MatchLive)
                {
                    _run.Add(dt);
                    _runTime += dt;
                    if (_runTime >= _measureSeconds)
                    {
                        _runDone = true;
                        Report("[HMPERF] RESULT " + Line(_run, _runTime) + Context() + " | " + Device());
                    }
                }
            }
        }

        void Report(string line)
        {
            Debug.Log(line);
            if (WebPlatform.UrlValue("hmreport") != null) StartCoroutine(Send(line));
        }

        /// <summary>POSTs the line to hm-report next to the page (the editor's test server collects them).</summary>
        static IEnumerator Send(string line)
        {
            string url = Application.absoluteURL ?? "";
            int q = url.IndexOf('?');
            if (q >= 0) url = url.Substring(0, q);
            if (!url.StartsWith("http")) yield break;
            url = url.Substring(0, url.LastIndexOf('/') + 1) + "hm-report";
            using (var request = new UnityWebRequest(url, "POST"))
            {
                request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(line));
                request.downloadHandler = new DownloadHandlerBuffer();
                request.SetRequestHeader("Content-Type", "text/plain");
                yield return request.SendWebRequest();
            }
        }

        /// <summary>avg fps, 1% low fps (99th percentile frame), worst frame, share of frames slower than 30 fps.</summary>
        static string Line(List<float> frames, float seconds)
        {
            if (frames.Count == 0) return "no frames";
            var sorted = new List<float>(frames);
            sorted.Sort();
            float p99 = sorted[Mathf.Min(sorted.Count - 1, Mathf.FloorToInt(sorted.Count * 0.99f))];
            float worst = sorted[sorted.Count - 1];
            int slow = 0;
            foreach (float f in frames) if (f > SlowFrame) slow++;
            var c = CultureInfo.InvariantCulture;
            return "fps=" + (frames.Count / seconds).ToString("0.0", c) +
                   " low1%=" + (1f / p99).ToString("0", c) +
                   " worst=" + (worst * 1000f).ToString("0", c) + "ms" +
                   " slow=" + (100f * slow / frames.Count).ToString("0.0", c) + "%";
        }

        string Context()
        {
            var c = CultureInfo.InvariantCulture;
            return " res=" + Screen.width + "x" + Screen.height +
                   " dpr=" + WebMobileTuning.PixelRatio.ToString("0.##", c) + "/" + WebMobileTuning.ScreenPixelRatio.ToString("0.##", c) +
                   (WebMobileTuning.DroppedResolution ? "(dropped)" : "") +
                   " scale3d=" + WebMobileTuning.RenderScale.ToString("0.##", c) + " q=" + WebMobileTuning.Quality +
                   " heap=" + WebPlatform.HeapMB() + "MB stalls=" + _stalls +
                   " match=" + (_match != null && _match.InMatch ? _match.Mode.ToString() : "menu");
        }

        static string Device()
        {
            return "os=" + SystemInfo.operatingSystem + " gpu=" + SystemInfo.graphicsDeviceName + " api=" + SystemInfo.graphicsDeviceVersion +
                   " textures=" + WebPlatform.TextureFormat() + " mobile=" + Application.isMobilePlatform +
                   " quality=" + QualitySettings.names[QualitySettings.GetQualityLevel()];
        }

        void OnGUI()
        {
            if (!_overlay) return;
            if (_style == null)
            {
                _bg = new Texture2D(1, 1);
                _bg.SetPixel(0, 0, new Color(0f, 0f, 0f, 0.55f));
                _bg.Apply();
                _style = new GUIStyle(GUI.skin.label) { richText = false, wordWrap = false };
                _style.normal.textColor = Color.white;
                _style.normal.background = _bg;
                _style.padding = new RectOffset(8, 8, 4, 4);
            }
            _style.fontSize = Mathf.Max(12, Mathf.RoundToInt(Screen.height / 70f));
            var sb = new StringBuilder(_text);
            sb.Append("\n").Append(Screen.width).Append('x').Append(Screen.height)
              .Append("  dpr ").Append(WebMobileTuning.PixelRatio.ToString("0.##", CultureInfo.InvariantCulture))
              .Append("  3D x").Append(WebMobileTuning.RenderScale.ToString("0.##", CultureInfo.InvariantCulture))
              .Append("  ").Append(WebMobileTuning.Quality)
              .Append("  heap ").Append(WebPlatform.HeapMB()).Append("MB");
            if (_runDone) sb.Append("\nRESULT logged");
            else if (_measureSeconds > 0f) sb.Append("\nmeasuring ").Append(_runTime.ToString("0")).Append('/').Append(_measureSeconds.ToString("0")).Append(" s");
            var content = new GUIContent(sb.ToString());
            Vector2 size = _style.CalcSize(content);
            float top = Screen.height - Screen.safeArea.yMax;
            GUI.Label(new Rect(Screen.safeArea.x + 6f, top + 6f, size.x, size.y), content, _style);
        }
    }
}
