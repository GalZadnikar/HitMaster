using System;
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace DawnOfPlay.HitMaster.EditorTools
{
    /// <summary>
    /// An APK to try on a phone: a normal (fast) build that also has the DEBUG button. It goes next to the last APK with the
    /// next number in its name, and the version code becomes that number. The scene is not changed, so a store build made the
    /// usual way never has the button. The result is also written to Logs/android_build_result.txt.
    /// </summary>
    public static class AndroidTestBuild
    {
        const string Result = "Logs/android_build_result.txt";

        [MenuItem("HitMaster/Build Android Test APK (with Debug button)")]
        public static void Build()
        {
            if (Application.isPlaying) { Debug.LogWarning("Stop Play mode first."); return; }
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android) { Debug.LogWarning("Switch the platform to Android first (File > Build Profiles)."); return; }
            int before = PlayerSettings.Android.bundleVersionCode, code = before;
            string path;
            do path = PathFor(++code); while (File.Exists(path));
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            Directory.CreateDirectory("Logs");
            File.WriteAllText(Result, "BUILDING " + path + "\n");
            bool bundle = EditorUserBuildSettings.buildAppBundle;
            bool ok = false;
            try
            {
                PlayerSettings.Android.bundleVersionCode = code;
                EditorUserBuildSettings.buildAppBundle = false;
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = HitMasterWebTool.EnabledScenes(),
                    locationPathName = path,
                    target = BuildTarget.Android,
                    targetGroup = BuildTargetGroup.Android,
                    options = BuildOptions.None,
                    extraScriptingDefines = new[] { "HITMASTER_TEST" },
                });
                ok = report.summary.result == BuildResult.Succeeded;
                string line = (ok ? "OK " : "FAILED " + report.summary.result + " ") + path + " | version " + PlayerSettings.bundleVersion + " (" + code + ") | "
                    + (ok ? (new FileInfo(path).Length / 1048576f).ToString("F1") + " MB | " : "") + report.summary.totalErrors + " errors | " + report.summary.totalTime.TotalMinutes.ToString("F1") + " min";
                foreach (var step in report.steps)
                    foreach (var m in step.messages)
                        if (m.type == LogType.Error || m.type == LogType.Exception) line += "\n" + m.content;
                File.WriteAllText(Result, line + "\n");
                Debug.Log("[HitMaster] Android build: " + line);
            }
            catch (Exception e)
            {
                File.WriteAllText(Result, "FAILED " + e + "\n");
                Debug.LogException(e);
            }
            finally
            {
                EditorUserBuildSettings.buildAppBundle = bundle;
                if (ok) EditorUserBuildSettings.SetBuildLocation(BuildTarget.Android, path);
                else PlayerSettings.Android.bundleVersionCode = before;
                AssetDatabase.SaveAssets();
            }
        }

        /// <summary>The last APK's folder and name with this number at the end ("apk_game_v1b5.apk" becomes "...v1b6.apk").</summary>
        static string PathFor(int code)
        {
            string last = EditorUserBuildSettings.GetBuildLocation(BuildTarget.Android);
            string folder = string.IsNullOrEmpty(last) ? "Builds/Android" : Path.GetDirectoryName(last);
            string name = string.IsNullOrEmpty(last) ? "" : Path.GetFileNameWithoutExtension(last);
            var number = Regex.Match(name, @"\d+$");
            return folder + "/" + (number.Success ? name.Substring(0, number.Index) + code : "HitMaster_" + code) + ".apk";
        }
    }
}
