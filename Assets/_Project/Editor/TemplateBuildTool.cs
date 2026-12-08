using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Template.EditorTools
{
    /// <summary>
    /// 3D_Template_URP → Build Tool: build za Android (APK/AAB) in WebGL (+ single-file HTML).
    /// Izhod gre v mapo Builds/ v korenu projekta.
    /// </summary>
    public class TemplateBuildTool : EditorWindow
    {
        const string Menu = "3D_Template_URP/";
        const string PrefRestore = "TemplateBuildTool.RestoreTarget";
        const string PrefDev = "TemplateBuildTool.Development";
        const string PrefAspect = "TemplateBuildTool.Aspect";

        static string ProjectRoot => Path.GetDirectoryName(Application.dataPath);
        static string BuildsRoot => Path.Combine(ProjectRoot, "Builds");
        static string SafeName => Regex.Replace(PlayerSettings.productName, @"[^\w\-. ]", "").Trim();

        static readonly string[] AspectOptions = { "9/16", "16/9", "none" };

        // ---------- Window ----------

        [MenuItem(Menu + "Build Tool", false, 0)]
        public static void Open() => GetWindow<TemplateBuildTool>("Build Tool").minSize = new Vector2(320, 300);

        void OnGUI()
        {
            GUILayout.Label(PlayerSettings.productName, EditorStyles.boldLabel);
            EditorGUILayout.LabelField("Trenutna platforma", EditorUserBuildSettings.activeBuildTarget.ToString());
            EditorGUILayout.LabelField("Sceni v buildu", EnabledScenes().Length.ToString());

            EditorGUILayout.Space();
            bool dev = EditorPrefs.GetBool(PrefDev, false);
            bool newDev = EditorGUILayout.Toggle("Development build", dev);
            if (newDev != dev) EditorPrefs.SetBool(PrefDev, newDev);

            bool restore = EditorPrefs.GetBool(PrefRestore, true);
            bool newRestore = EditorGUILayout.Toggle("Po buildu vrni platformo", restore);
            if (newRestore != restore) EditorPrefs.SetBool(PrefRestore, newRestore);

            int aspect = EditorPrefs.GetInt(PrefAspect, 0);
            int newAspect = EditorGUILayout.Popup("Single-file razmerje", aspect, AspectOptions);
            if (newAspect != aspect) EditorPrefs.SetInt(PrefAspect, newAspect);

            EditorGUILayout.Space();
            GUILayout.Label("Android", EditorStyles.boldLabel);
            using (new EditorGUI.DisabledScope(!Supported(BuildTarget.Android)))
            {
                if (GUILayout.Button("Build Android (APK)", GUILayout.Height(28))) EditorApplication.delayCall += BuildAndroidApk;
                if (GUILayout.Button("Build Android (AAB – Google Play)", GUILayout.Height(28))) EditorApplication.delayCall += BuildAndroidAab;
            }
            if (!Supported(BuildTarget.Android)) EditorGUILayout.HelpBox("Android modul ni nameščen (Unity Hub → Installs → Add modules).", MessageType.Warning);

            EditorGUILayout.Space();
            GUILayout.Label("WebGL", EditorStyles.boldLabel);
            using (new EditorGUI.DisabledScope(!Supported(BuildTarget.WebGL)))
            {
                if (GUILayout.Button("Build WebGL", GUILayout.Height(28))) EditorApplication.delayCall += BuildWebGL;
                if (GUILayout.Button("Build WebGL + Single File HTML", GUILayout.Height(28))) EditorApplication.delayCall += BuildWebGLSingleFile;
            }
            if (!Supported(BuildTarget.WebGL)) EditorGUILayout.HelpBox("WebGL modul ni nameščen (Unity Hub → Installs → Add modules → Web Build Support).", MessageType.Warning);

            EditorGUILayout.Space();
            if (GUILayout.Button("Odpri mapo Builds")) { Directory.CreateDirectory(BuildsRoot); EditorUtility.RevealInFinder(BuildsRoot); }
        }

        // ---------- Menu items ----------

        [MenuItem(Menu + "Build Android (APK)", false, 20)]
        public static void BuildAndroidApk() => BuildAndroid(false);

        [MenuItem(Menu + "Build Android (AAB)", false, 21)]
        public static void BuildAndroidAab() => BuildAndroid(true);

        [MenuItem(Menu + "Build WebGL", false, 40)]
        public static void BuildWebGL() => BuildWeb(false);

        [MenuItem(Menu + "Build WebGL + Single File", false, 41)]
        public static void BuildWebGLSingleFile() => BuildWeb(true);

        // ---------- Builds ----------

        static void BuildAndroid(bool aab)
        {
            if (!Check(BuildTarget.Android)) return;
            var original = EditorUserBuildSettings.activeBuildTarget;
            bool prevAab = EditorUserBuildSettings.buildAppBundle;
            EditorUserBuildSettings.buildAppBundle = aab;

            string dir = Path.Combine(BuildsRoot, "Android");
            Directory.CreateDirectory(dir);
            string file = Path.Combine(dir, SafeName + (aab ? ".aab" : ".apk"));

            bool ok = Run(BuildTarget.Android, file);
            EditorUserBuildSettings.buildAppBundle = prevAab;
            Finish(ok, original, BuildTarget.Android, dir);
        }

        static void BuildWeb(bool singleFile)
        {
            if (!Check(BuildTarget.WebGL)) return;
            var original = EditorUserBuildSettings.activeBuildTarget;

            // Brotli + fallback: dela na strežniku in tudi kot single file z diska.
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Brotli;
            PlayerSettings.WebGL.decompressionFallback = true;

            string dir = Path.Combine(BuildsRoot, "WebGL");
            if (Directory.Exists(dir)) Directory.Delete(dir, true);

            bool ok = Run(BuildTarget.WebGL, dir);
            string reveal = dir;
            if (ok && singleFile)
            {
                try
                {
                    string outFile = Path.Combine(BuildsRoot, "WebGL-SingleFile", SafeName + ".html");
                    long size = SingleFilePacker.Pack(dir, outFile, PlayerSettings.productName,
                        AspectOptions[EditorPrefs.GetInt(PrefAspect, 0)]);
                    Debug.Log($"[BuildTool] Single file: {outFile} ({size / 1048576f:0.0} MB)");
                    reveal = outFile;
                }
                catch (Exception e)
                {
                    ok = false;
                    Debug.LogError("[BuildTool] Single-file pakiranje ni uspelo: " + e);
                }
            }
            Finish(ok, original, BuildTarget.WebGL, reveal);
        }

        static bool Run(BuildTarget target, string location)
        {
            var options = new BuildPlayerOptions
            {
                scenes = EnabledScenes(),
                target = target,
                targetGroup = BuildPipeline.GetBuildTargetGroup(target),
                locationPathName = location,
                options = EditorPrefs.GetBool(PrefDev, false) ? BuildOptions.Development : BuildOptions.None
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            var s = report.summary;
            string line = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {target} {s.result} {s.totalSize / 1048576f:0.0} MB {s.totalTime:mm\\:ss} -> {location}";
            Directory.CreateDirectory(Path.Combine(ProjectRoot, "Logs"));
            File.WriteAllText(Path.Combine(ProjectRoot, "Logs", "build_result.txt"), line);
            if (s.result == BuildResult.Succeeded) Debug.Log("[BuildTool] " + line);
            else Debug.LogError("[BuildTool] " + line);
            return s.result == BuildResult.Succeeded;
        }

        static void Finish(bool ok, BuildTarget original, BuildTarget built, string reveal)
        {
            if (EditorPrefs.GetBool(PrefRestore, true) && original != built)
            {
                var group = BuildPipeline.GetBuildTargetGroup(original);
                EditorUserBuildSettings.SwitchActiveBuildTarget(group, original);
            }
            if (ok && !Application.isBatchMode) EditorUtility.RevealInFinder(reveal);
        }

        // ---------- Helpers ----------

        static string[] EnabledScenes() => EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();

        static bool Supported(BuildTarget t) => BuildPipeline.IsBuildTargetSupported(BuildPipeline.GetBuildTargetGroup(t), t);

        static bool Check(BuildTarget t)
        {
            if (!Supported(t))
            {
                EditorUtility.DisplayDialog("Build Tool", $"Modul za {t} ni nameščen. Dodaj ga v Unity Hub → Installs → Add modules.", "OK");
                return false;
            }
            if (EnabledScenes().Length == 0)
            {
                EditorUtility.DisplayDialog("Build Tool", "V Build Settings ni vključene nobene scene.", "OK");
                return false;
            }
            return true;
        }
    }

    /// <summary>Zapakira WebGL build v en sam HTML, ki se odpre z dvoklikom z diska.</summary>
    public static class SingleFilePacker
    {
        public static long Pack(string src, string outFile, string title, string aspect)
        {
            string b = Path.Combine(src, "Build");
            string t = Path.Combine(src, "TemplateData");

            string loader = File.ReadAllText(Find(b, @"\.loader\.js$"));
            string data = Find(b, @"\.data(\.unityweb|\.br|\.gz)?$");
            string fw = Find(b, @"\.framework\.js(\.unityweb|\.br|\.gz)?$");
            string code = Find(b, @"\.wasm(\.unityweb|\.br|\.gz)?$");

            string css = File.Exists(Path.Combine(t, "style.css")) ? File.ReadAllText(Path.Combine(t, "style.css")) : "";
            css = Regex.Replace(css, @"url\('([^']+)'\)", m =>
            {
                string p = Path.Combine(t, m.Groups[1].Value);
                return File.Exists(p) ? $"url('data:image/png;base64,{B64(p)}')" : m.Value;
            });
            string iconPath = Path.Combine(t, "favicon.ico");
            string icon = File.Exists(iconPath) ? B64(iconPath) : "";

            string sizing = "#unity-container.unity-desktop { height:100vh; width:100vw }";
            if (aspect != "none")
            {
                var wh = aspect.Split('/');
                sizing = $"#unity-container.unity-desktop {{ height:100vh; width:calc(100vh * {wh[0]} / {wh[1]}) }}";
            }

            string safeTitle = System.Security.SecurityElement.Escape(title);
            string jsTitle = "\"" + title.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";

            var sb = new StringBuilder();
            sb.Append(@"<!DOCTYPE html>
<html lang=""en-us"">
<head>
<meta charset=""utf-8"">
<meta name=""viewport"" content=""width=device-width, height=device-height, initial-scale=1.0, user-scalable=no, shrink-to-fit=yes"">
<title>").Append(safeTitle).Append(@"</title>
<link rel=""shortcut icon"" href=""data:image/x-icon;base64,").Append(icon).Append(@""">
<style>
").Append(css).Append(@"
html, body { width:100%; height:100%; overflow:hidden; background:#231F20 }
").Append(sizing).Append(@"
#unity-container.unity-desktop #unity-canvas { width:100%; height:100% }
#unity-container.unity-desktop #unity-footer { display:none }
</style>
</head>
<body>
<div id=""unity-container"" class=""unity-desktop"">
  <canvas id=""unity-canvas"" tabindex=""-1""></canvas>
  <div id=""unity-loading-bar""><div id=""unity-logo""></div><div id=""unity-progress-bar-empty""><div id=""unity-progress-bar-full""></div></div></div>
  <div id=""unity-warning""> </div>
  <div id=""unity-footer""><div id=""unity-logo-title-footer""></div><div id=""unity-fullscreen-button""></div><div id=""unity-build-title"">").Append(safeTitle).Append(@"</div></div>
</div>
<script>
").Append(loader).Append(@"
</script>
<script id=""ud-data"" type=""application/octet-stream"">").Append(B64(data)).Append(@"</script>
<script id=""ud-framework"" type=""application/octet-stream"">").Append(B64(fw)).Append(@"</script>
<script id=""ud-code"" type=""application/octet-stream"">").Append(B64(code)).Append(@"</script>
<script>
(function () {
  var canvas = document.querySelector('#unity-canvas');
  function unityShowBanner(msg, type) {
    var b = document.querySelector('#unity-warning');
    function vis() { b.style.display = b.children.length ? 'block' : 'none'; }
    var div = document.createElement('div'); div.innerHTML = msg; b.appendChild(div);
    if (type == 'error') div.style = 'background: red; padding: 10px;';
    else { if (type == 'warning') div.style = 'background: yellow; padding: 10px;'; setTimeout(function () { b.removeChild(div); vis(); }, 5000); }
    vis();
  }
  function blobUrl(id, type) {
    var s = document.getElementById(id).textContent.trim();
    return fetch('data:' + type + ';base64,' + s).then(function (r) { return r.blob(); })
      .then(function (b) { document.getElementById(id).textContent = ''; return URL.createObjectURL(b); });
  }
  if (/iPhone|iPad|iPod|Android/i.test(navigator.userAgent)) {
    document.querySelector('#unity-container').className = 'unity-mobile';
    canvas.className = 'unity-mobile';
  }
  document.querySelector('#unity-loading-bar').style.display = 'block';
  Promise.all([
    blobUrl('ud-data', 'application/octet-stream'),
    blobUrl('ud-framework', 'application/javascript'),
    blobUrl('ud-code', 'application/wasm')
  ]).then(function (u) {
    var config = {
      arguments: [],
      dataUrl: u[0], frameworkUrl: u[1], codeUrl: u[2],
      streamingAssetsUrl: 'StreamingAssets',
      companyName: 'DefaultCompany', productName: ").Append(jsTitle).Append(@", productVersion: '0.1.0',
      showBanner: unityShowBanner,
      cacheControl: function () { return 'no-store'; }
    };
    return createUnityInstance(canvas, config, function (p) {
      document.querySelector('#unity-progress-bar-full').style.width = 100 * p + '%';
    });
  }).then(function (unityInstance) {
    window.unityInstance = unityInstance;
    document.querySelector('#unity-loading-bar').style.display = 'none';
    document.querySelector('#unity-fullscreen-button').onclick = function () { unityInstance.SetFullscreen(1); };
  }).catch(function (message) { unityShowBanner(String(message), 'error'); console.error(message); });
})();
</script>
</body>
</html>
");
            Directory.CreateDirectory(Path.GetDirectoryName(outFile));
            File.WriteAllText(outFile, sb.ToString(), new UTF8Encoding(false));
            return new FileInfo(outFile).Length;
        }

        static string B64(string path) => Convert.ToBase64String(File.ReadAllBytes(path));

        static string Find(string dir, string pattern)
        {
            var m = Directory.GetFiles(dir).Where(f => Regex.IsMatch(Path.GetFileName(f), pattern)).ToArray();
            if (m.Length != 1) throw new Exception($"Pričakoval sem 1 datoteko za '{pattern}', najdenih {m.Length}.");
            return m[0];
        }
    }
}
