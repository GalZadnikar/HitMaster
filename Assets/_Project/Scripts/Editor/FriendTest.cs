using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace DawnOfPlay.HitMaster.EditorTools
{
    /// <summary>
    /// A friend for tests at one computer: the same game in a small Windows window. It joins the party that is open in the editor
    /// (INVITE, Wi-Fi room) and plays by itself. The editor goes to Windows for the build and back again, so it takes a few minutes, the
    /// first time more. What the window does stands in hm-test.txt beside it (flags: NetTestDriver); it reads that file again whenever it changes.
    /// </summary>
    public static class FriendTest
    {
        const string Step = "hm.friend.step", From = "hm.friend.from", Flags = "hm.friend.flags";
        const string Usual = "-hmjoin 127.0.0.1 -hmplay -hmsize 432x768";

        public static string Folder => Path.Combine(Path.GetTempPath(), "KazonkFriend");
        public static string FlagsFile => Path.Combine(Folder, "hm-test.txt");
        const string Result = "Logs/friend_build_result.txt";

        [MenuItem("HitMaster/Test With a Second Player (Windows window)")]
        public static void Start() => Start(Usual);

        public static void Start(string flags)
        {
            if (Application.isPlaying) { Debug.LogWarning("Stop Play mode first."); return; }
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64)) { Debug.LogWarning("Windows Build Support is not installed (Unity Hub > Installs > Add modules)."); return; }
            SessionState.SetString(Flags, flags);
            SessionState.SetInt(From, (int)EditorUserBuildSettings.activeBuildTarget);
            SessionState.SetInt(Step, 1);
            Directory.CreateDirectory("Logs");
            File.WriteAllText(Result, "SWITCHING\n");
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.StandaloneWindows64)
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64);
            GoOn();
        }

        /// <summary>Changing the platform loads all scripts again: here it goes on afterwards.</summary>
        [InitializeOnLoadMethod]
        static void GoOn()
        {
            if (SessionState.GetInt(Step, 0) == 0) return;
            EditorApplication.update -= Wait;
            EditorApplication.update += Wait;
        }

        static void Wait()
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating || Application.isPlaying) return;
            EditorApplication.update -= Wait;
            int step = SessionState.GetInt(Step, 0);
            if (step == 1)
            {
                SessionState.SetInt(Step, 2);
                Build();
                var from = (BuildTarget)SessionState.GetInt(From, (int)BuildTarget.Android);
                if (from != EditorUserBuildSettings.activeBuildTarget) EditorUserBuildSettings.SwitchActiveBuildTarget(BuildPipeline.GetBuildTargetGroup(from), from);
                GoOn();
            }
            else if (step == 2)
            {
                SessionState.SetInt(Step, 0);
                File.AppendAllText(Result, "BACK ON " + EditorUserBuildSettings.activeBuildTarget + "\n");
                Debug.Log("[HitMaster] Second player: the editor is back on " + EditorUserBuildSettings.activeBuildTarget + ". Press Play, INVITE, and the window joins.");
            }
        }

        static void Build()
        {
            var mode = PlayerSettings.fullScreenMode;
            int wide = PlayerSettings.defaultScreenWidth, high = PlayerSettings.defaultScreenHeight;
            bool behind = PlayerSettings.runInBackground;
            try
            {
                Directory.CreateDirectory(Folder);
                File.WriteAllText(FlagsFile, SessionState.GetString(Flags, Usual));
                PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
                PlayerSettings.defaultScreenWidth = 432;
                PlayerSettings.defaultScreenHeight = 768;
                PlayerSettings.runInBackground = true;
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = HitMasterWebTool.EnabledScenes(),
                    locationPathName = Path.Combine(Folder, "KazonkFriend.exe"),
                    target = BuildTarget.StandaloneWindows64,
                    targetGroup = BuildTargetGroup.Standalone,
                    options = BuildOptions.Development | BuildOptions.AutoRunPlayer,
                });
                string line = report.summary.result + " " + report.summary.outputPath + " | " + report.summary.totalErrors + " errors | " + report.summary.totalTime.TotalMinutes.ToString("F1") + " min";
                foreach (var step in report.steps)
                    foreach (var m in step.messages)
                        if (m.type == LogType.Error || m.type == LogType.Exception) line += "\n" + m.content;
                File.WriteAllText(Result, line + "\n");
                Debug.Log("[HitMaster] Second player: " + line);
            }
            catch (Exception e)
            {
                File.WriteAllText(Result, "FAILED " + e + "\n");
                Debug.LogException(e);
            }
            finally
            {
                PlayerSettings.fullScreenMode = mode;
                PlayerSettings.defaultScreenWidth = wide;
                PlayerSettings.defaultScreenHeight = high;
                PlayerSettings.runInBackground = behind;
                AssetDatabase.SaveAssets();
            }
        }
    }
}
