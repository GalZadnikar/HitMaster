using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace DawnOfPlay.HitMaster.EditorTools
{
    /// <summary>
    /// HitMaster > Web Build and Check: checks that the game is ready for web browsers (UI, performance, online play),
    /// builds the web version (phones get ASTC textures, computers DXT), packs a single-file HTML, switches back to
    /// Android, and serves the build on this computer for testing in a browser or on a phone on the same Wi-Fi.
    /// Output: Builds/WebGL (upload this folder), Builds/WebGL-SingleFile/HitMaster.html, Builds/WebGL/web-check-report.md.
    /// Everything it changes is web-only (web player settings, WebGL texture overrides); Android stays as it is.
    /// </summary>
    public class HitMasterWebTool : EditorWindow
    {
        public enum TextureChoice { PhonesAndComputers, PhonesOnly, ComputersOnly }
        public enum State { Ok, Info, Warn, Fail }

        public class Check
        {
            public string area, title, detail, fixLabel;
            public State state;
            public Action fix;
        }

        const string Menu = "HitMaster/Web/";
        const string TemplateName = "HitMaster";
        const string PrefTextures = "HitMasterWeb.Textures";
        const string PrefDev = "HitMasterWeb.Development";
        const string PrefSingle = "HitMasterWeb.SingleFile";
        const string PrefRestore = "HitMasterWeb.RestoreTarget";
        public const int WebTextureLimit = 1024;

        static string ProjectRoot => Path.GetDirectoryName(Application.dataPath);
        public static string BuildDir => Path.Combine(ProjectRoot, "Builds", "WebGL");
        static string AstcTempDir => Path.Combine(ProjectRoot, "Builds", "WebGL-astc-temp");
        public static string SingleFile => Path.Combine(ProjectRoot, "Builds", "WebGL-SingleFile", "HitMaster.html");
        static string InfoFile => Path.Combine(BuildDir, "hitmaster-build.json");
        static string ReportFile => Path.Combine(BuildDir, "web-check-report.md");
        static string ResultLine => Path.Combine(ProjectRoot, "Logs", "webgl_build_result.txt");

        static TextureChoice Textures { get => (TextureChoice)EditorPrefs.GetInt(PrefTextures, 0); set => EditorPrefs.SetInt(PrefTextures, (int)value); }
        static bool Development { get => EditorPrefs.GetBool(PrefDev, false); set => EditorPrefs.SetBool(PrefDev, value); }
        static bool MakeSingleFile { get => EditorPrefs.GetBool(PrefSingle, true); set => EditorPrefs.SetBool(PrefSingle, value); }
        static bool RestoreTarget { get => EditorPrefs.GetBool(PrefRestore, true); set => EditorPrefs.SetBool(PrefRestore, value); }

        List<Check> _checks;
        Vector2 _scroll;
        string _joinCode = "";
        static string _relayTest;

        // ================================================================== window

        [MenuItem("HitMaster/Web Build and Check", false, 200)]
        public static void Open()
        {
            var w = GetWindow<HitMasterWebTool>("HitMaster Web");
            w.minSize = new Vector2(420, 520);
            w._checks = RunChecks();
        }

        void OnEnable()
        {
            if (_checks == null) _checks = RunChecks();
        }

        void OnGUI()
        {
            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            GUILayout.Label("HitMaster: web build and checks", EditorStyles.boldLabel);
            EditorGUILayout.LabelField("Active platform", EditorUserBuildSettings.activeBuildTarget.ToString());
            EditorGUILayout.LabelField("Scenes in the build", string.Join(", ", EnabledScenes().Select(Path.GetFileNameWithoutExtension)));
            EditorGUILayout.LabelField("Last web build", LastBuildSummary());

            // ---------- checks
            EditorGUILayout.Space();
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label("Checks", EditorStyles.boldLabel);
                if (GUILayout.Button("Run checks", GUILayout.Width(110))) _checks = RunChecks();
            }
            if (_checks != null)
            {
                int fails = _checks.Count(c => c.state == State.Fail), warns = _checks.Count(c => c.state == State.Warn);
                EditorGUILayout.HelpBox(fails > 0 ? fails + " problem(s) to fix before building." : warns > 0 ? "Ready to build, " + warns + " thing(s) worth a look." : "Ready for the web.",
                    fails > 0 ? MessageType.Error : warns > 0 ? MessageType.Warning : MessageType.Info);
                string area = null;
                foreach (var c in _checks)
                {
                    if (c.area != area)
                    {
                        area = c.area;
                        GUILayout.Label(area, EditorStyles.miniBoldLabel);
                    }
                    DrawCheck(c);
                }
            }
            if (!string.IsNullOrEmpty(_relayTest)) EditorGUILayout.HelpBox("Relay test: " + _relayTest, _relayTest.StartsWith("OK") ? MessageType.Info : MessageType.Warning);
            if (GUILayout.Button("Test Relay now (asks Unity's online service for a join code over WebSockets)")) TestRelay();

            // ---------- build
            EditorGUILayout.Space();
            GUILayout.Label("Build", EditorStyles.boldLabel);
            Textures = (TextureChoice)EditorGUILayout.Popup(new GUIContent("Textures", "Phones read ASTC, computers DXT. Both = two builds, the page picks the right one (slower to build, best everywhere)."),
                (int)Textures, new[] { new GUIContent("Phones (ASTC) + computers (DXT)"), new GUIContent("Phones only (ASTC), quicker"), new GUIContent("Computers only (DXT), quicker") });
            Development = EditorGUILayout.Toggle(new GUIContent("Development build", "Slower, bigger; shows script errors with call stacks."), Development);
            MakeSingleFile = EditorGUILayout.Toggle(new GUIContent("Single-file HTML too", "One file that opens by double-click (computer textures)."), MakeSingleFile);
            RestoreTarget = EditorGUILayout.Toggle("Switch back to " + EditorUserBuildSettings.activeBuildTarget + " after", RestoreTarget);
            using (new EditorGUI.DisabledScope(!WebModuleInstalled() || EditorApplication.isPlaying))
                if (GUILayout.Button("Build web version", GUILayout.Height(32))) EditorApplication.delayCall += BuildFromMenu;

            // ---------- test
            EditorGUILayout.Space();
            GUILayout.Label("Test in a browser", EditorStyles.boldLabel);
            bool built = File.Exists(Path.Combine(BuildDir, "index.html"));
            if (!built) EditorGUILayout.HelpBox("Build the web version first.", MessageType.None);
            using (new EditorGUI.DisabledScope(!built))
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    if (!WebTestServer.Running)
                    {
                        if (GUILayout.Button("Start test server")) WebTestServer.Start(WebTestServer.Lan);
                    }
                    else if (GUILayout.Button("Stop test server")) WebTestServer.Stop();
                    bool lan = GUILayout.Toggle(WebTestServer.Lan, new GUIContent(" Phones on this Wi-Fi too", "Lets a phone on the same Wi-Fi open the game (macOS may ask to allow incoming connections for Unity)."));
                    if (lan != WebTestServer.Lan) { WebTestServer.Lan = lan; if (WebTestServer.Running) WebTestServer.Start(lan); }
                }
                if (WebTestServer.Running)
                {
                    EditorGUILayout.SelectableLabel(WebTestServer.LocalUrl, GUILayout.Height(18));
                    foreach (var u in WebTestServer.LanUrls()) EditorGUILayout.SelectableLabel(u + "   (phone, same Wi-Fi)", GUILayout.Height(18));
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        if (GUILayout.Button("Play")) OpenGame("");
                        if (GUILayout.Button("Play + FPS")) OpenGame("?hmperf&hmreport");
                        if (GUILayout.Button("Perf test (bot, 60 s)")) OpenGame("?hmbot&hmperf=60&hmreport");
                    }
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        if (GUILayout.Button("Host online (bot plays)")) OpenGame("?hmhost&hmbot&hmperf&hmreport");
                        _joinCode = EditorGUILayout.TextField(_joinCode, GUILayout.Width(90));
                        using (new EditorGUI.DisabledScope(_joinCode.Trim().Length < 4))
                            if (GUILayout.Button("Join code (bot plays)")) OpenGame("?hmjoin=" + Uri.EscapeDataString(_joinCode.Trim()) + "&hmbot&hmperf&hmreport");
                    }
                    EditorGUILayout.HelpBox("Online test: host in one place (browser, phone app or Play mode) and join with the code from another. " +
                                            "A browser tab in the background stops running, so use two windows or two devices.", MessageType.None);
                }
                if (File.Exists(SingleFile) && GUILayout.Button("Open single-file HTML")) Application.OpenURL("file://" + SingleFile);
            }

            var results = WebTestServer.RecentReports(8);
            if (results.Count > 0)
            {
                GUILayout.Label("Measured in browsers (newest last)", EditorStyles.miniBoldLabel);
                foreach (var r in results) EditorGUILayout.LabelField(r, EditorStyles.wordWrappedMiniLabel);
            }

            EditorGUILayout.Space();
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Save report")) { _checks = RunChecks(); EditorUtility.RevealInFinder(WriteReport(_checks)); }
                if (GUILayout.Button("Open Builds folder")) { Directory.CreateDirectory(BuildDir); EditorUtility.RevealInFinder(BuildDir); }
            }
            EditorGUILayout.EndScrollView();
        }

        static void DrawCheck(Check c)
        {
            using (new EditorGUILayout.HorizontalScope(EditorStyles.helpBox))
            {
                var icon = EditorGUIUtility.IconContent(c.state == State.Fail ? "console.erroricon.sml" : c.state == State.Warn ? "console.warnicon.sml" : c.state == State.Ok ? "TestPassed" : "console.infoicon.sml");
                GUILayout.Label(icon, GUILayout.Width(20), GUILayout.Height(18));
                using (new EditorGUILayout.VerticalScope())
                {
                    GUILayout.Label(c.title, EditorStyles.boldLabel);
                    if (!string.IsNullOrEmpty(c.detail)) GUILayout.Label(c.detail, EditorStyles.wordWrappedMiniLabel);
                }
                if (c.fix != null && GUILayout.Button(c.fixLabel ?? "Fix", GUILayout.Width(90)))
                {
                    c.fix();
                    var w = GetWindow<HitMasterWebTool>();
                    w._checks = RunChecks();
                }
            }
        }

        static void OpenGame(string query) => Application.OpenURL(WebTestServer.LocalUrl + query);

        // ================================================================== menu items (also for automation)

        [MenuItem(Menu + "Build Web (tool settings)", false, 210)]
        public static void BuildFromMenu() => BuildWeb(Textures, Development, MakeSingleFile, RestoreTarget);

        [MenuItem(Menu + "Run Checks and Save Report", false, 211)]
        public static void ChecksFromMenu()
        {
            string path = WriteReport(RunChecks());
            Debug.Log("[HitMasterWeb] report: " + path);
        }

        [MenuItem(Menu + "Start Test Server", false, 230)]
        public static void ServerFromMenu() => WebTestServer.Start(WebTestServer.Lan);

        [MenuItem(Menu + "Stop Test Server", false, 231)]
        public static void StopServerFromMenu() => WebTestServer.Stop();

        // ================================================================== checks

        public static List<Check> RunChecks()
        {
            var list = new List<Check>();
            void Add(string area, State s, string title, string detail = null, string fixLabel = null, Action fix = null) =>
                list.Add(new Check { area = area, state = s, title = title, detail = detail, fixLabel = fixLabel, fix = fix });

            // ---------------------------------------------------------- build
            const string B = "Build";
            if (WebModuleInstalled()) Add(B, State.Ok, "Web Build Support is installed");
            else Add(B, State.Fail, "Web Build Support is missing", "Unity Hub > Installs > " + Application.unityVersion + " > Add modules > Web Build Support.");
            var scenes = EnabledScenes();
            if (scenes.Length == 0) Add(B, State.Fail, "No scene in Build Settings");
            else Add(B, State.Info, "Scenes in the build: " + string.Join(", ", scenes.Select(Path.GetFileNameWithoutExtension)),
                scenes.Any(s => s.EndsWith("/Main.unity")) ? "Main.unity is the grey-box prototype; Breakwater is the art version." : null);
            if (UnityEditor.WebGL.UserBuildSettings.codeOptimization == UnityEditor.WebGL.WasmCodeOptimization.BuildTimes)
                Add(B, State.Info, "Code optimization: Build Times", "The tool builds with Runtime Speed (faster game code). Shorter builds only matter while testing.");
            else Add(B, State.Ok, "Code optimization: " + UnityEditor.WebGL.UserBuildSettings.codeOptimization);
            if (PlayerSettings.WebGL.compressionFormat == WebGLCompressionFormat.Brotli && PlayerSettings.WebGL.decompressionFallback)
                Add(B, State.Ok, "Brotli compression with fallback", "Works on any host (and from disk); the page unpacks files itself when the server doesn't.");
            else Add(B, State.Info, "Compression: " + PlayerSettings.WebGL.compressionFormat + (PlayerSettings.WebGL.decompressionFallback ? " + fallback" : ""),
                "The tool sets Brotli + fallback when it builds.", "Set now", ApplyWebSettings);

            // ---------------------------------------------------------- UI
            const string U = "UI";
            bool templateOk = PlayerSettings.WebGL.template == "PROJECT:" + TemplateName && File.Exists(Path.Combine(Application.dataPath, "WebGLTemplates", TemplateName, "index.html"));
            if (templateOk) Add(U, State.Ok, "Portrait web page (HitMaster template)", "Phones: whole screen, max 2x pixels. Computers: a 9:16 column. No pinch-zoom, scrolling or long-press menu.");
            else Add(U, State.Warn, "Web page template: " + PlayerSettings.WebGL.template, "Unity's default page is a landscape 960x600 box: the portrait game would be squashed. The tool sets the HitMaster template when it builds.", "Use HitMaster", ApplyWebSettings);
            CheckCanvases(Add);
            if (typeof(LobbyMenu).GetProperty("HostOnlinePreferred") != null && typeof(WebPlatform).GetProperty("LanAvailable") != null)
                Add(U, State.Ok, "No Wi-Fi buttons in the browser", "HOST is always online (code), JOIN takes codes only, no Wi-Fi list or IP address. The code copies through the browser.");
            else Add(U, State.Fail, "Wi-Fi play would show in the browser", "Browsers can't use the Wi-Fi (UDP). LobbyMenu must use WebPlatform.LanAvailable.");
            if (typeof(TwinStickInput).GetProperty("ComputerBrowser") != null)
                Add(U, State.Ok, "Computers: no sticks, WASD + mouse hint instead", "Hint at the bottom during matches and in Settings; Esc = menu. Phones and tablets keep the touch sticks (a touch on a touchscreen laptop brings them back).");
            else Add(U, State.Warn, "On-screen sticks also show on computers", "TwinStickInput should hide them in computer browsers.");

            // ---------------------------------------------------------- performance
            const string P = "Performance";
            CheckQuality(Add);
            bool tuning = Type.GetType("DawnOfPlay.HitMaster.WebMobileTuning, Assembly-CSharp") != null;
            var jslib = AssetImporter.GetAtPath("Assets/_Project/Plugins/WebGL/HitMasterWeb.jslib") as PluginImporter;
            if (tuning && jslib != null && jslib.GetCompatibleWithPlatform(BuildTarget.WebGL))
                Add(P, State.Ok, "Web frame pacing and phone resolution cap", "Browser frame loop (no 60 fps timer), at most 2x pixels on phones, 1.5x if a phone stays under 40 fps, every 2nd frame on 120 Hz screens.");
            else Add(P, State.Fail, "WebMobileTuning or HitMasterWeb.jslib missing", "Assets/_Project/Scripts/Runtime/Web and Assets/_Project/Plugins/WebGL.");
            CheckFrameRateCode(Add);
            CheckTextures(Add);
            CheckUncompressed(Add);
            CheckAudio(Add);
            Add(P, State.Info, "Texture formats: " + TextureLabel(Textures), Textures == TextureChoice.PhonesAndComputers
                ? "Two builds; the page loads ASTC on phones and DXT on computers, so neither has to unpack textures into memory."
                : "One build; devices without this format unpack textures at load (more memory).");
            CheckLastBuild(Add);

            // ---------------------------------------------------------- online
            const string O = "Online";
            if (!string.IsNullOrEmpty(CloudProjectSettings.projectId)) Add(O, State.Ok, "Linked to Unity Cloud project", CloudProjectSettings.projectName + " (" + CloudProjectSettings.projectId + ")");
            else Add(O, State.Fail, "Not linked to a Unity Cloud project", "Edit > Project Settings > Services: link the project, then turn on Relay in the Unity Dashboard.");
            if (RelayConnect.ConnectionTypeFor(true) == "wss" && RelayConnect.ConnectionTypeFor(false) == "dtls")
                Add(O, State.Ok, "Relay: WebSockets in the browser, UDP in the app", "Relay joins the two, so a browser can host and phones (APK) join, or the other way round.");
            else Add(O, State.Fail, "Relay connection type isn't wss in the browser", "RelayConnect.ConnectionTypeFor(true) must be \"wss\".");
            CheckTransport(Add);
            Add(O, State.Info, "Hosting the build for friends", "Put Builds/WebGL on an https address (your R2 / playgal page). https is needed for the clipboard and is what browsers expect; this tool's test server is fine for testing.");
            return list;
        }

        static void CheckCanvases(Action<string, State, string, string, string, Action> add)
        {
            int checkedScenes = 0;
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                var scene = SceneManager.GetSceneAt(i);
                if (!scene.isLoaded || !EnabledScenes().Contains(scene.path)) continue;
                checkedScenes++;
                var bad = new List<string>();
                int canvases = 0, safe = 0, inputs = 0;
                bool inputModule = false;
                foreach (var root in scene.GetRootGameObjects())
                {
                    foreach (var c in root.GetComponentsInChildren<Canvas>(true))
                    {
                        if (!c.isRootCanvas || c.renderMode == RenderMode.WorldSpace) continue;
                        canvases++;
                        var scaler = c.GetComponent<UnityEngine.UI.CanvasScaler>();
                        if (scaler == null || scaler.uiScaleMode != UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize) bad.Add(c.name);
                    }
                    safe += root.GetComponentsInChildren<SafeArea>(true).Length;
                    inputs += root.GetComponentsInChildren<UnityEngine.UI.InputField>(true).Length;
                    if (root.GetComponentsInChildren<UnityEngine.InputSystem.UI.InputSystemUIInputModule>(true).Length > 0) inputModule = true;
                }
                string name = Path.GetFileNameWithoutExtension(scene.path);
                if (bad.Count == 0) add("UI", State.Ok, name + ": " + canvases + " screen canvas(es) scale with the screen", "Same layout on any browser size; safe-area panels: " + safe + ".", null, null);
                else add("UI", State.Warn, name + ": canvas without Scale With Screen Size: " + string.Join(", ", bad), "These grow or shrink with the browser window's pixel size.", null, null);
                add("UI", inputModule ? State.Ok : State.Warn, inputModule ? "Touch and mouse go through the Input System UI module" : "No InputSystemUIInputModule found", null, null, null);
                if (inputs > 0) add("UI", State.Info, "Typing the join code", "Phones show their keyboard for the code box in the browser too; the code is letters and digits only.", null, null);
            }
            if (checkedScenes == 0) add("UI", State.Info, "Open the build scene to check its UI", string.Join(", ", EnabledScenes()), null, null);
        }

        static void CheckQuality(Action<string, State, string, string, string, Action> add)
        {
            // The web build has its own levels: 'Web' (computers, the WebGL default) and 'Web Phone' (WebMobileTuning picks it
            // in phone and tablet browsers). Android and iOS keep their own level.
            var so = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset")[0]);
            int webLevel = -1, androidLevel = -1;
            var ppd = so.FindProperty("m_PerPlatformDefaultQuality");
            for (int i = 0; i < ppd.arraySize; i++)
            {
                var e = ppd.GetArrayElementAtIndex(i);
                if (e.FindPropertyRelative("first").stringValue == "WebGL") webLevel = e.FindPropertyRelative("second").intValue;
                if (e.FindPropertyRelative("first").stringValue == "Android") androidLevel = e.FindPropertyRelative("second").intValue;
            }
            var levels = so.FindProperty("m_QualitySettings");
            if (webLevel < 0 || webLevel >= levels.arraySize) { add("Performance", State.Warn, "No default quality level for the web", null, null, null); return; }
            int phoneLevel = -1;
            for (int i = 0; i < levels.arraySize; i++)
                if (levels.GetArrayElementAtIndex(i).FindPropertyRelative("name").stringValue == "Web Phone") phoneLevel = i;

            var post = new List<string>();
            for (int s = 0; s < SceneManager.sceneCount; s++)
                foreach (var root in SceneManager.GetSceneAt(s).GetRootGameObjects())
                    foreach (var v in root.GetComponentsInChildren<Volume>(true))
                        if (v.sharedProfile != null)
                            foreach (var comp in v.sharedProfile.components)
                                if (comp.active && !post.Contains(comp.GetType().Name)) post.Add(comp.GetType().Name);

            string shared = webLevel == androidLevel ? " Same level as Android: changing it changes the phone app too." : "";
            string computerText = Describe(levels.GetArrayElementAtIndex(webLevel), out _, out string computerName);
            if (computerText == null) { add("Performance", State.Warn, "Web quality level '" + computerName + "' has no URP asset", null, null, null); return; }
            add("Performance", webLevel == androidLevel ? State.Warn : State.Ok, "Web graphics, computers: '" + computerName + "'",
                computerText + (post.Count > 0 ? ", post: " + string.Join(", ", post) : "") + ". On 1x screens the 3D is drawn at up to 2x." + shared, null, null);

            if (phoneLevel < 0) { add("Performance", State.Warn, "No 'Web Phone' quality level: phone browsers get the computer level", null, null, null); return; }
            string phoneText = Describe(levels.GetArrayElementAtIndex(phoneLevel), out List<string> heavy, out string phoneName);
            if (phoneText == null) { add("Performance", State.Warn, "Web quality level '" + phoneName + "' has no URP asset", null, null, null); return; }
            if (heavy.Count == 0) add("Performance", State.Ok, "Web graphics, phones: '" + phoneName + "'", phoneText + ". Phones render at most 2x pixels; slow phones drop to 1.5x and 2x MSAA.", null, null);
            else add("Performance", State.Warn, "Web graphics, phones: '" + phoneName + "' has costly parts: " + string.Join(", ", heavy), phoneText, null, null);
        }

        static string Describe(SerializedProperty level, out List<string> heavy, out string name)
        {
            heavy = new List<string>();
            name = level.FindPropertyRelative("name").stringValue;
            var rp = level.FindPropertyRelative("customRenderPipeline").objectReferenceValue as UniversalRenderPipelineAsset;
            if (rp == null) rp = GraphicsSettings.defaultRenderPipeline as UniversalRenderPipelineAsset;
            if (rp == null) return null;
            var sb = new StringBuilder();
            sb.Append("render scale ").Append(rp.renderScale.ToString("0.##")).Append(", MSAA ").Append(rp.msaaSampleCount).Append("x, HDR ").Append(rp.supportsHDR ? "on" : "off")
              .Append(", shadows ").Append(rp.supportsMainLightShadows ? rp.mainLightShadowmapResolution + " px / " + rp.shadowDistance + " m" + (rp.supportsSoftShadows ? " soft" : "") : "off");
            if (rp.renderScale > 1f) heavy.Add("render scale above 1");
            if (rp.msaaSampleCount > 4) heavy.Add(rp.msaaSampleCount + "x MSAA");
            if (rp.supportsCameraOpaqueTexture) heavy.Add("opaque texture");
            if (rp.mainLightShadowmapResolution > 2048) heavy.Add("4K shadow map");
            var features = new List<string>();
            var rendererList = new SerializedObject(rp).FindProperty("m_RendererDataList");
            for (int i = 0; i < rendererList.arraySize; i++)
                if (rendererList.GetArrayElementAtIndex(i).objectReferenceValue is ScriptableRendererData rd)
                    foreach (var f in rd.rendererFeatures)
                        if (f != null && f.isActive) { heavy.Add(f.GetType().Name); features.Add(f.GetType().Name); }
            if (features.Count > 0) sb.Append(", ").Append(string.Join(", ", features));
            return sb.ToString();
        }

        static void CheckFrameRateCode(Action<string, State, string, string, string, Action> add)
        {
            var offenders = new List<string>();
            foreach (var file in Directory.GetFiles(Path.Combine(Application.dataPath, "_Project", "Scripts", "Runtime"), "*.cs", SearchOption.AllDirectories))
            {
                if (file.EndsWith("WebMobileTuning.cs")) continue;
                var lines = File.ReadAllLines(file);
                for (int i = 0; i < lines.Length; i++)
                {
                    if (!Regex.IsMatch(lines[i], @"targetFrameRate\s*=") || lines[i].TrimStart().StartsWith("//")) continue;
                    bool guarded = false;
                    for (int k = Math.Max(0, i - 3); k < i; k++) if (lines[k].Contains("UNITY_WEBGL")) guarded = true;
                    if (!guarded) offenders.Add(Path.GetFileName(file) + ":" + (i + 1));
                }
            }
            if (offenders.Count == 0) add("Performance", State.Ok, "No fixed frame-rate cap in the web build", "MatchManager's 60 fps cap is for the app only.", null, null);
            else add("Performance", State.Warn, "targetFrameRate set outside a web guard: " + string.Join(", ", offenders),
                "WebMobileTuning overrides it after the scene loads, but a later change (e.g. on a scene reload) would make motion uneven in browsers.", null, null);
        }

        /// <summary>
        /// Textures used by the build scenes that are bigger than WebTextureLimit in the web build. UI sprites keep up to 2048
        /// (they are drawn near their full size, so they would look soft).
        /// </summary>
        public static List<string> BigWebTextures()
        {
            var big = new List<string>();
            foreach (var dep in AssetDatabase.GetDependencies(EnabledScenes(), true))
            {
                if (!(AssetImporter.GetAtPath(dep) is TextureImporter ti)) continue;
                var web = ti.GetPlatformTextureSettings("WebGL");
                int max = web.overridden ? web.maxTextureSize : ti.GetDefaultPlatformTextureSettings().maxTextureSize;
                int limit = ti.textureType == TextureImporterType.Sprite ? 2048 : WebTextureLimit;
                if (max <= limit) continue;
                ti.GetSourceTextureWidthAndHeight(out int w, out int h);
                if (Mathf.Max(w, h) > limit) big.Add(dep);
            }
            return big;
        }

        static void CheckTextures(Action<string, State, string, string, string, Action> add)
        {
            var big = BigWebTextures();
            if (big.Count == 0) add("Performance", State.Ok, "Textures: none above " + WebTextureLimit + " px in the web build", "Characters and props load quickly and fit in phone browser memory.", null, null);
            else add("Performance", State.Warn, big.Count + " texture(s) above " + WebTextureLimit + " px in the web build",
                string.Join(", ", big.Select(Path.GetFileName).Take(8)) + (big.Count > 8 ? "..." : "") + ". Each 2048 texture is 4x the download and memory of a 1024 one; on a phone screen the difference is hard to see.",
                "Limit (web)", () => LimitWebTextures(big));
        }

        /// <summary>Compressed formats work in 4x4 pixel blocks: a texture whose width or height isn't a multiple of 4 stays uncompressed.</summary>
        static void CheckUncompressed(Action<string, State, string, string, string, Action> add)
        {
            var odd = new List<string>();
            long bytes = 0;
            foreach (var dep in AssetDatabase.GetDependencies(EnabledScenes(), true))
            {
                if (!(AssetImporter.GetAtPath(dep) is TextureImporter ti) || ti.textureCompression == TextureImporterCompression.Uncompressed) continue;
                if (!string.IsNullOrEmpty(ti.spritePackingTag)) continue;
                ti.GetSourceTextureWidthAndHeight(out int w, out int h);
                if (ti.npotScale != TextureImporterNPOTScale.None) continue; // rounded to a power of two on import
                if (w % 4 == 0 && h % 4 == 0) continue;
                long size = (long)w * h * 4;
                if (size < 256 * 1024) continue;
                odd.Add(Path.GetFileName(dep) + " " + w + "x" + h);
                bytes += size;
            }
            if (odd.Count == 0) return;
            add("Performance", State.Info, odd.Count + " image(s) stay uncompressed (size not a multiple of 4): about " + (bytes / 1048576f).ToString("0.0") + " MB",
                string.Join(", ", odd.Take(8)) + ". Padding them to a multiple of 4 pixels (or a Sprite Atlas) lets them compress like the rest, in the app too.", null, null);
        }

        /// <summary>Gives each texture a WebGL-only import override with max size WebTextureLimit (sprites 2048). Android/iOS settings stay as they are.</summary>
        public static void LimitWebTextures(List<string> paths)
        {
            try
            {
                AssetDatabase.StartAssetEditing();
                foreach (var p in paths)
                {
                    if (!(AssetImporter.GetAtPath(p) is TextureImporter ti)) continue;
                    var s = ti.GetPlatformTextureSettings("WebGL");
                    if (!s.overridden)
                    {
                        var d = ti.GetDefaultPlatformTextureSettings();
                        s.format = TextureImporterFormat.Automatic;
                        s.textureCompression = d.textureCompression;
                        s.compressionQuality = d.compressionQuality;
                        s.crunchedCompression = d.crunchedCompression;
                        s.resizeAlgorithm = d.resizeAlgorithm;
                    }
                    s.overridden = true;
                    s.maxTextureSize = ti.textureType == TextureImporterType.Sprite ? 2048 : WebTextureLimit;
                    ti.SetPlatformTextureSettings(s);
                    ti.SaveAndReimport();
                }
            }
            finally { AssetDatabase.StopAssetEditing(); }
            Debug.Log("[HitMasterWeb] web-only max size " + WebTextureLimit + " on " + paths.Count + " texture(s)");
        }

        static void CheckAudio(Action<string, State, string, string, string, Action> add)
        {
            var clips = AssetDatabase.GetDependencies(EnabledScenes(), true).Where(p => AssetImporter.GetAtPath(p) is AudioImporter).ToList();
            if (clips.Count == 0) { add("Performance", State.Info, "No sounds in the build yet", "When music arrives: long tracks should load on demand in the web build (Chrome unpacks every preloaded sound into memory). Safari's sound-decoding popup is already guarded.", null, null); return; }
            var longOnes = new List<string>();
            foreach (var p in clips)
            {
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(p);
                var imp = (AudioImporter)AssetImporter.GetAtPath(p);
                var s = imp.ContainsSampleSettingsOverride("WebGL") ? imp.GetOverrideSampleSettings("WebGL") : imp.defaultSampleSettings;
                if (clip != null && clip.length > 20f && s.preloadAudioData) longOnes.Add(Path.GetFileName(p) + " (" + clip.length.ToString("0") + " s)");
            }
            if (longOnes.Count == 0) add("Performance", State.Ok, clips.Count + " sound(s), none long and preloaded", null, null, null);
            else add("Performance", State.Warn, "Long sounds preloaded in the web build: " + string.Join(", ", longOnes), "Chrome on phones unpacks each into raw audio at start (about 0.4 MB per second). Load music on demand on the web.", null, null);
        }

        static void CheckTransport(Action<string, State, string, string, string, Action> add)
        {
            int found = 0;
            for (int s = 0; s < SceneManager.sceneCount; s++)
                foreach (var root in SceneManager.GetSceneAt(s).GetRootGameObjects())
                    found += root.GetComponentsInChildren<Unity.Netcode.Transports.UTP.UnityTransport>(true).Length;
            if (found > 0) add("Online", State.Ok, "Network manager with Unity Transport in the scene", "WebSockets are switched on at runtime in the browser (NetSession).", null, null);
            else add("Online", State.Info, "Open the build scene to check its network manager", null, null, null);
        }

        static void CheckLastBuild(Action<string, State, string, string, string, Action> add)
        {
            if (!File.Exists(InfoFile)) { add("Performance", State.Info, "No web build yet", "Build to see the download size and the biggest assets.", null, null); return; }
            var info = JsonUtility.FromJson<BuildInfo>(File.ReadAllText(InfoFile));
            float mb = info.downloadBytes / 1048576f;
            string detail = "Download on a phone: " + mb.ToString("0.0") + " MB (" + info.textures + "). Biggest: " + string.Join(", ", info.biggestAssets.Take(5)) + ".";
            if (info.errors > 0) add("Performance", State.Fail, "Last build had " + info.errors + " error(s)", detail, null, null);
            else if (mb > 60f) add("Performance", State.Warn, "Last build: " + mb.ToString("0.0") + " MB to download", detail + " Over ~60 MB is a long wait on mobile data.", null, null);
            else add("Performance", State.Ok, "Last build: " + mb.ToString("0.0") + " MB to download, built " + info.time, detail, null, null);
        }

        // ================================================================== relay live test

        static async void TestRelay()
        {
            _relayTest = "asking Unity Relay...";
            try
            {
                await Unity.Services.Core.UnityServices.InitializeAsync();
                if (!Unity.Services.Authentication.AuthenticationService.Instance.IsSignedIn)
                    await Unity.Services.Authentication.AuthenticationService.Instance.SignInAnonymouslyAsync();
                var allocation = await Unity.Services.Relay.RelayService.Instance.CreateAllocationAsync(1);
                string code = await Unity.Services.Relay.RelayService.Instance.GetJoinCodeAsync(allocation.AllocationId);
                var wss = allocation.ServerEndpoints.FirstOrDefault(e => e.ConnectionType == "wss");
                _relayTest = wss != null
                    ? "OK - Relay is on for this project (test code " + code + ", WebSocket server " + wss.Host + ":" + wss.Port + ")."
                    : "Relay answered (code " + code + ") but offered no WebSocket server.";
            }
            catch (Exception e)
            {
                while (e is AggregateException a && a.InnerException != null) e = a.InnerException;
                _relayTest = "failed: " + e.Message + "  (Is Relay turned on for this project in the Unity Dashboard?)";
            }
            Debug.Log("[HitMasterWeb] Relay test: " + _relayTest);
            foreach (var w in Resources.FindObjectsOfTypeAll<HitMasterWebTool>()) w.Repaint();
        }

        // ================================================================== build

        [Serializable]
        public class BuildInfo
        {
            public string time, textures, unity, result;
            public bool development;
            public long downloadBytes;
            public float buildSeconds;
            public int errors, warnings;
            public List<string> files = new List<string>();
            public List<string> biggestAssets = new List<string>();
            public List<string> messages = new List<string>();
        }

        /// <summary>Applies the web-only player settings the build needs (template, compression, faster code). Android settings stay as they are.</summary>
        public static void ApplyWebSettings()
        {
            PlayerSettings.WebGL.template = "PROJECT:" + TemplateName;
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Brotli;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.WebGL.powerPreference = WebGLPowerPreference.HighPerformance;
            UnityEditor.WebGL.UserBuildSettings.codeOptimization = UnityEditor.WebGL.WasmCodeOptimization.RuntimeSpeed;
            AssetDatabase.SaveAssets();
        }

        public static void BuildWeb(TextureChoice textures, bool development, bool singleFile, bool restore)
        {
            var start = DateTime.Now;
            WriteResult("RUNNING " + start.ToString("HH:mm:ss"));
            if (!WebModuleInstalled() || EnabledScenes().Length == 0)
            {
                WriteResult("FAILED no web module or no scenes");
                EditorUtility.DisplayDialog("HitMaster web build", "Web Build Support must be installed and Build Settings need a scene.", "OK");
                return;
            }
            if (EditorApplication.isPlaying) { WriteResult("FAILED editor is in Play mode"); return; }
            var original = EditorUserBuildSettings.activeBuildTarget;
            var info = new BuildInfo { time = start.ToString("yyyy-MM-dd HH:mm"), textures = TextureLabel(textures), development = development, unity = Application.unityVersion };
            bool ok = false;
            try
            {
                ApplyWebSettings();
                // Build with the editor ON the Web platform: a web build made while the editor was on Android crashed at
                // start-up in the browser ("Maximum call stack size exceeded"); the same build made after switching ran fine.
                if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.WebGL &&
                    !EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.WebGL, BuildTarget.WebGL))
                    throw new Exception("couldn't switch the editor to the Web platform");
                if (Directory.Exists(BuildDir)) Directory.Delete(BuildDir, true);
                if (Directory.Exists(AstcTempDir)) Directory.Delete(AstcTempDir, true);

                var main = textures == TextureChoice.PhonesOnly ? WebGLTextureSubtarget.ASTC : WebGLTextureSubtarget.DXT;
                ok = BuildOnce(BuildDir, main, development, info);
                if (ok && textures == TextureChoice.PhonesAndComputers)
                {
                    ok = BuildOnce(AstcTempDir, WebGLTextureSubtarget.ASTC, development, info);
                    if (ok) ok = MergeAstcData(info);
                    if (Directory.Exists(AstcTempDir)) Directory.Delete(AstcTempDir, true);
                }
                if (ok)
                {
                    foreach (var f in Directory.GetFiles(Path.Combine(BuildDir, "Build")))
                    {
                        long bytes = new FileInfo(f).Length;
                        info.files.Add(Path.GetFileName(f) + " " + (bytes / 1048576f).ToString("0.0") + " MB");
                    }
                    // what a phone downloads: loader + framework + code + one data file
                    info.downloadBytes = Directory.GetFiles(Path.Combine(BuildDir, "Build"))
                        .Where(f => !(textures == TextureChoice.PhonesAndComputers && Path.GetFileName(f).Contains(".data") && !Path.GetFileName(f).Contains(".astc.")))
                        .Sum(f => new FileInfo(f).Length);
                    if (singleFile)
                    {
                        long size = PackSingleFile(BuildDir, SingleFile, textures == TextureChoice.PhonesOnly ? "astc" : "dxt");
                        info.files.Add("single file " + (size / 1048576f).ToString("0.0") + " MB");
                    }
                }
            }
            catch (Exception e)
            {
                ok = false;
                info.messages.Add("exception: " + e.Message);
                Debug.LogException(e);
            }
            info.result = ok ? "Succeeded" : "Failed";
            info.buildSeconds = (float)(DateTime.Now - start).TotalSeconds;
            Directory.CreateDirectory(BuildDir);
            File.WriteAllText(InfoFile, JsonUtility.ToJson(info, true));
            string line = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " " + (ok ? "SUCCEEDED" : "FAILED") + " " + info.textures + " " +
                          (info.downloadBytes / 1048576f).ToString("0.0") + " MB " + info.buildSeconds.ToString("0") + " s errors=" + info.errors;
            WriteResult(line);
            Debug.Log("[HitMasterWeb] " + line);

            if (restore && EditorUserBuildSettings.activeBuildTarget != original)
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildPipeline.GetBuildTargetGroup(original), original);
            if (ok) WriteReport(RunChecks());
        }

        static bool BuildOnce(string dir, WebGLTextureSubtarget subtarget, bool development, BuildInfo info)
        {
            var options = new BuildPlayerOptions
            {
                scenes = EnabledScenes(),
                target = BuildTarget.WebGL,
                targetGroup = BuildTargetGroup.WebGL,
                subtarget = (int)subtarget,
                locationPathName = dir,
                options = development ? BuildOptions.Development : BuildOptions.None
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            var s = report.summary;
            info.errors += s.totalErrors;
            info.warnings += s.totalWarnings;
            info.messages.Add(subtarget + ": " + s.result + ", " + s.totalTime.ToString(@"mm\:ss") + ", " + s.totalErrors + " errors, " + s.totalWarnings + " warnings");
            foreach (var step in report.steps)
                foreach (var m in step.messages)
                    if ((m.type == LogType.Error || m.type == LogType.Exception || (m.type == LogType.Warning && m.content.IndexOf("shader", StringComparison.OrdinalIgnoreCase) >= 0)) && info.messages.Count < 40)
                        info.messages.Add(m.type + ": " + m.content.Split('\n')[0]);
            if (info.biggestAssets.Count == 0 && s.result == BuildResult.Succeeded)
            {
                var sizes = new Dictionary<string, ulong>();
                foreach (var pack in report.packedAssets)
                    foreach (var a in pack.contents)
                    {
                        string key = string.IsNullOrEmpty(a.sourceAssetPath) ? "(built-in)" : a.sourceAssetPath;
                        sizes.TryGetValue(key, out ulong v);
                        sizes[key] = v + a.packedSize;
                    }
                info.biggestAssets = sizes.OrderByDescending(kv => kv.Value).Take(12)
                    .Select(kv => Path.GetFileName(kv.Key) + " " + (kv.Value / 1048576f).ToString("0.0") + " MB").ToList();
            }
            return s.result == BuildResult.Succeeded;
        }

        /// <summary>Copies the ASTC build's data file next to the DXT build and tells the page about it.</summary>
        static bool MergeAstcData(BuildInfo info)
        {
            var data = Directory.GetFiles(Path.Combine(AstcTempDir, "Build")).Where(f => Regex.IsMatch(Path.GetFileName(f), @"\.data(\.unityweb|\.br|\.gz)?$")).ToArray();
            var mainData = Directory.GetFiles(Path.Combine(BuildDir, "Build")).Where(f => Regex.IsMatch(Path.GetFileName(f), @"\.data(\.unityweb|\.br|\.gz)?$")).ToArray();
            if (data.Length != 1 || mainData.Length != 1) { info.messages.Add("ASTC merge: data files " + data.Length + "/" + mainData.Length); return false; }
            string mainName = Path.GetFileName(mainData[0]);
            int dot = mainName.IndexOf(".data", StringComparison.Ordinal);
            string astcName = mainName.Substring(0, dot) + ".astc" + mainName.Substring(dot);
            File.Copy(data[0], Path.Combine(BuildDir, "Build", astcName), true);
            string index = Path.Combine(BuildDir, "index.html");
            string html = File.ReadAllText(index);
            const string marker = "\"\" /*HM_DATA_ASTC*/";
            if (!html.Contains(marker)) { info.messages.Add("ASTC merge: index.html has no HM_DATA_ASTC marker (template not HitMaster?)"); return false; }
            File.WriteAllText(index, html.Replace(marker, "\"Build/" + astcName + "\" /*HM_DATA_ASTC*/"), new UTF8Encoding(false));
            return true;
        }

        /// <summary>One HTML file with everything inside (opens by double-click). Uses the HitMaster page.</summary>
        public static long PackSingleFile(string buildDir, string outFile, string format)
        {
            string b = Path.Combine(buildDir, "Build");
            string html = File.ReadAllText(Path.Combine(buildDir, "index.html"));
            string css = File.ReadAllText(Path.Combine(buildDir, "TemplateData", "style.css"));
            string loader = File.ReadAllText(Find(b, @"\.loader\.js$"));
            string data = Find(b, @"^(?!.*\.astc\.).*\.data(\.unityweb|\.br|\.gz)?$");
            if (format == "astc")
            {
                var astc = Directory.GetFiles(b).Where(f => Path.GetFileName(f).Contains(".astc.data")).ToArray();
                if (astc.Length == 1) data = astc[0];
            }
            string fw = Find(b, @"\.framework\.js(\.unityweb|\.br|\.gz)?$");
            string code = Find(b, @"\.wasm(\.unityweb|\.br|\.gz)?$");

            var inline = new StringBuilder();
            inline.Append("<script>window.HM_INLINE = { data: \"hm-data\", framework: \"hm-framework\", code: \"hm-code\", format: \"").Append(format).Append("\" };</script>\n");
            inline.Append("<script>\n").Append(loader).Append("\n</script>\n");
            inline.Append("<script id=\"hm-data\" type=\"application/octet-stream\">").Append(Convert.ToBase64String(File.ReadAllBytes(data))).Append("</script>\n");
            inline.Append("<script id=\"hm-framework\" type=\"application/octet-stream\">").Append(Convert.ToBase64String(File.ReadAllBytes(fw))).Append("</script>\n");
            inline.Append("<script id=\"hm-code\" type=\"application/octet-stream\">").Append(Convert.ToBase64String(File.ReadAllBytes(code))).Append("</script>\n");

            // StreamingAssets (Unity Services' project config, needed for online play) can't be fetched from disk next to a
            // single file: carry them inside and answer the game's requests for them from memory.
            string streaming = Path.Combine(buildDir, "StreamingAssets");
            if (Directory.Exists(streaming))
            {
                var entries = new List<string>();
                foreach (var f in Directory.GetFiles(streaming, "*", SearchOption.AllDirectories))
                {
                    string rel = f.Substring(streaming.Length + 1).Replace('\\', '/');
                    entries.Add("\"" + rel.Replace("\"", "\\\"") + "\": \"" + Convert.ToBase64String(File.ReadAllBytes(f)) + "\"");
                }
                inline.Append("<script>\n");
                inline.Append("window.HM_STREAMING = {").Append(string.Join(", ", entries)).Append("};\n");
                inline.Append(StreamingShim);
                inline.Append("</script>\n");
            }

            if (!html.Contains("<!--HM_INLINE-->")) throw new Exception("index.html has no <!--HM_INLINE--> marker (build with the HitMaster template)");
            html = html.Replace("<link rel=\"stylesheet\" href=\"TemplateData/style.css\">", "<style>\n" + css + "\n</style>");
            html = html.Replace("<!--HM_INLINE-->", inline.ToString());
            Directory.CreateDirectory(Path.GetDirectoryName(outFile));
            File.WriteAllText(outFile, html, new UTF8Encoding(false));
            return new FileInfo(outFile).Length;
        }

        const string StreamingShim = @"(function () {
  var original = window.fetch;
  function lookup(url) {
    var m = /StreamingAssets\/([^?#]+)/.exec(url || '');
    if (!m) return null;
    var name = decodeURIComponent(m[1]);
    return Object.prototype.hasOwnProperty.call(window.HM_STREAMING, name) ? window.HM_STREAMING[name] : null;
  }
  window.fetch = function (input, init) {
    var url = typeof input === 'string' ? input : (input && input.url) || '';
    var b64 = lookup(url);
    if (b64 === null) return original.apply(this, arguments);
    var bin = atob(b64), bytes = new Uint8Array(bin.length);
    for (var i = 0; i < bin.length; i++) bytes[i] = bin.charCodeAt(i);
    return Promise.resolve(new Response(bytes, { status: 200, headers: { 'Content-Type': 'application/octet-stream' } }));
  };
})();
";

        static string Find(string dir, string pattern)
        {
            var m = Directory.GetFiles(dir).Where(f => Regex.IsMatch(Path.GetFileName(f), pattern)).ToArray();
            if (m.Length != 1) throw new Exception("Expected 1 file for '" + pattern + "', found " + m.Length);
            return m[0];
        }

        // ================================================================== report

        public static string WriteReport(List<Check> checks)
        {
            var sb = new StringBuilder();
            sb.AppendLine("# HitMaster web check");
            sb.AppendLine();
            sb.AppendLine(DateTime.Now.ToString("yyyy-MM-dd HH:mm") + " | Unity " + Application.unityVersion + " | scenes: " + string.Join(", ", EnabledScenes().Select(Path.GetFileNameWithoutExtension)));
            string area = null;
            foreach (var c in checks)
            {
                if (c.area != area) { area = c.area; sb.AppendLine().AppendLine("## " + area).AppendLine(); }
                string mark = c.state == State.Ok ? "OK  " : c.state == State.Warn ? "WARN" : c.state == State.Fail ? "FAIL" : "info";
                sb.AppendLine("- **" + mark + "** " + c.title + (string.IsNullOrEmpty(c.detail) ? "" : " - " + c.detail));
            }
            if (File.Exists(InfoFile))
            {
                var info = JsonUtility.FromJson<BuildInfo>(File.ReadAllText(InfoFile));
                sb.AppendLine().AppendLine("## Last build").AppendLine();
                sb.AppendLine("- " + info.result + ", " + info.time + ", " + info.textures + (info.development ? ", development" : "") + ", " + info.buildSeconds.ToString("0") + " s");
                foreach (var f in info.files) sb.AppendLine("- file: " + f);
                foreach (var a in info.biggestAssets) sb.AppendLine("- asset: " + a);
                foreach (var m in info.messages) sb.AppendLine("- " + m);
            }
            var reports = WebTestServer.RecentReports(30);
            if (reports.Count > 0)
            {
                sb.AppendLine().AppendLine("## Measured in browsers").AppendLine();
                foreach (var r in reports) sb.AppendLine("- " + r);
            }
            Directory.CreateDirectory(BuildDir);
            File.WriteAllText(ReportFile, sb.ToString(), new UTF8Encoding(false));
            return ReportFile;
        }

        // ================================================================== helpers

        public static string[] EnabledScenes() => EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();

        static bool WebModuleInstalled() => BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.WebGL, BuildTarget.WebGL);

        static string TextureLabel(TextureChoice t) => t == TextureChoice.PhonesAndComputers ? "ASTC + DXT" : t == TextureChoice.PhonesOnly ? "ASTC only" : "DXT only";

        static void WriteResult(string line)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ResultLine));
            File.WriteAllText(ResultLine, line);
        }

        static string LastBuildSummary()
        {
            if (!File.Exists(InfoFile)) return "none";
            try
            {
                var info = JsonUtility.FromJson<BuildInfo>(File.ReadAllText(InfoFile));
                return info.result + ", " + info.time + ", " + (info.downloadBytes / 1048576f).ToString("0.0") + " MB, " + info.textures;
            }
            catch (Exception) { return "?"; }
        }
    }
}
