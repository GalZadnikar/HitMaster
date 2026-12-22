using System.IO;
using System.Text;
using UnityEditor.Android; // the interface lives in the core editor, so this compiles for every platform

namespace DawnOfPlay.HitMaster.EditorTools
{
    /// <summary>
    /// Adds the Android permissions local multiplayer needs to the generated Gradle project:
    /// internet / network state for the connection, Wi-Fi state + multicast so the phone hears
    /// the host's "I'm hosting" broadcasts (some phones drop them otherwise).
    /// </summary>
    public class AndroidNetworkPermissions : IPostGenerateGradleAndroidProject
    {
        public int callbackOrder => 100;

        static readonly string[] Permissions =
        {
            "android.permission.INTERNET",
            "android.permission.ACCESS_NETWORK_STATE",
            "android.permission.ACCESS_WIFI_STATE",
            "android.permission.CHANGE_WIFI_MULTICAST_STATE",
            "android.permission.VIBRATE", // Haptics.cs
        };

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            string manifest = Path.Combine(path, "src", "main", "AndroidManifest.xml");
            if (!File.Exists(manifest))
            {
                UnityEngine.Debug.LogWarning("[HitMaster] AndroidManifest.xml not found at " + manifest + " - network permissions not added.");
                return;
            }
            string text = File.ReadAllText(manifest);
            int at = text.IndexOf("<application");
            if (at < 0) return;

            var add = new StringBuilder();
            foreach (string permission in Permissions)
                if (!text.Contains("\"" + permission + "\""))
                    add.Append("  <uses-permission android:name=\"").Append(permission).Append("\" />\n");
            if (add.Length == 0) return;

            File.WriteAllText(manifest, text.Insert(at, add.ToString()));
        }
    }
}
