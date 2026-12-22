using UnityEngine;

namespace DawnOfPlay.HitMaster
{
    /// <summary>The phone's own "share to..." window, to send a room code to a friend. Android only for now.</summary>
    public static class ShareSheet
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        public static bool Available => true;
#else
        public static bool Available => false;
#endif

        public static void Send(string title, string text)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                using (var intents = new AndroidJavaClass("android.content.Intent"))
                using (var intent = new AndroidJavaObject("android.content.Intent", "android.intent.action.SEND"))
                {
                    intent.Call<AndroidJavaObject>("setType", "text/plain");
                    intent.Call<AndroidJavaObject>("putExtra", "android.intent.extra.TEXT", text);
                    using (var chooser = intents.CallStatic<AndroidJavaObject>("createChooser", intent, title))
                        activity.Call("startActivity", chooser);
                }
            }
            catch (System.Exception e) { Debug.LogWarning("[ShareSheet] " + e.Message); }
#endif
        }
    }
}
