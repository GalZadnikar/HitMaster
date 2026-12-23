using System;
using System.Collections.Generic;
using UnityEngine;
#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace DawnOfPlay.HitMaster
{
    /// <summary>
    /// What is different when the game runs in a web browser (the Unity Web / WebGL build):
    ///  - no Wi-Fi (LAN) play: browsers can't send UDP, so web players host and join ONLINE with a code (Unity Relay
    ///    over secure WebSockets; phones on UDP and browsers on WebSockets still play together through Relay);
    ///  - the clipboard goes through the browser (<see cref="CopyText"/>);
    ///  - test flags come from the page address instead of the command line (<see cref="UrlArgs"/>).
    /// Everything else in the game runs the same. Needs Plugins/WebGL/HitMasterWeb.jslib in web builds.
    /// </summary>
    public static class WebPlatform
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] static extern void HitMasterWeb_CopyText(string text);
        [DllImport("__Internal")] static extern int HitMasterWeb_WasCopied(string text);
        [DllImport("__Internal")] static extern int HitMasterWeb_HeapMB();
        [DllImport("__Internal")] static extern string HitMasterWeb_TextureFormat();

        /// <summary>True in the web build (never in the editor).</summary>
        public static bool IsWeb => true;
#else
        /// <summary>True in the web build (never in the editor).</summary>
        public static bool IsWeb => false;
#endif

        /// <summary>
        /// Wi-Fi play (host address, finding games on the network). Not in a browser, and not on iPhone and iPad: finding rooms
        /// needs UDP broadcast, which iOS only allows with Apple's multicast entitlement. Codes (Unity Relay) work everywhere.
        /// </summary>
#if UNITY_IOS && !UNITY_EDITOR
        public static bool LanAvailable => false;
#else
        public static bool LanAvailable => !IsWeb;
#endif

        /// <summary>Puts text on the clipboard. In a browser that wants a tap first, the next tap copies it.</summary>
        public static void CopyText(string text)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            HitMasterWeb_CopyText(text ?? "");
#else
            GUIUtility.systemCopyBuffer = text ?? "";
#endif
        }

        /// <summary>Whether <paramref name="text"/> really reached the clipboard (always true outside the browser).</summary>
        public static bool WasCopied(string text)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            return HitMasterWeb_WasCopied(text ?? "") == 1;
#else
            return true;
#endif
        }

        /// <summary>Size of the game's memory in a browser, in MB (0 elsewhere).</summary>
        public static int HeapMB()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            return HitMasterWeb_HeapMB();
#else
            return 0;
#endif
        }

        /// <summary>Texture data the page picked: "astc" (phones), "dxt" (computers) or "single" (only one in the build).</summary>
        public static string TextureFormat()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            return HitMasterWeb_TextureFormat();
#else
            return "-";
#endif
        }

        static string[] _urlArgs;

        /// <summary>
        /// The page address's query as command-line style arguments: <c>index.html?hmbot&amp;hmchamp=2</c> gives
        /// <c>-hmbot -hmchamp 2</c>. Empty outside the browser.
        /// </summary>
        public static string[] UrlArgs()
        {
            if (_urlArgs != null) return _urlArgs;
            var list = new List<string>();
            string url = IsWeb ? Application.absoluteURL ?? "" : "";
            int q = url.IndexOf('?');
            if (q >= 0)
            {
                string query = url.Substring(q + 1);
                int hash = query.IndexOf('#');
                if (hash >= 0) query = query.Substring(0, hash);
                foreach (string part in query.Split('&'))
                {
                    if (part.Length == 0) continue;
                    int eq = part.IndexOf('=');
                    string key = Unescape(eq < 0 ? part : part.Substring(0, eq));
                    if (key.Length == 0) continue;
                    list.Add("-" + key);
                    if (eq >= 0)
                    {
                        string value = Unescape(part.Substring(eq + 1));
                        if (value.Length > 0) list.Add(value);
                    }
                }
            }
            _urlArgs = list.ToArray();
            return _urlArgs;
        }

        /// <summary>The value after a page-address flag (<c>?hmperf=60</c> gives "60"), "" for a flag without one, null when absent.</summary>
        public static string UrlValue(string flag)
        {
            var args = UrlArgs();
            int i = Array.IndexOf(args, "-" + flag);
            if (i < 0) return null;
            return i + 1 < args.Length && !args[i + 1].StartsWith("-") ? args[i + 1] : "";
        }

        static string Unescape(string s)
        {
            try { return Uri.UnescapeDataString(s.Replace('+', ' ')); }
            catch (Exception) { return s; }
        }
    }
}
