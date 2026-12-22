using System;
using System.Runtime.InteropServices;
using UnityEngine;

namespace DawnOfPlay.HitMaster
{
    public enum HapticKind
    {
        /// <summary>A tick: your own throw, a hit on a box, a burn tick.</summary>
        Light,
        /// <summary>Your shot landed, a box broke.</summary>
        Medium,
        /// <summary>You got hit or stunned.</summary>
        Heavy,
        /// <summary>Two quick taps: bonus collected, ulti ready, K.O. scored.</summary>
        Success,
        /// <summary>One long buzz: you were knocked out.</summary>
        Fail,
    }

    /// <summary>
    /// Phone vibration for the local player's own events. Android uses the system vibrator (with strength where
    /// the phone supports it), iPhone the Taptic Engine (Plugins/iOS/HitMasterHaptics.mm), and a browser the
    /// page's vibrate call (Android browsers only; iPhone Safari has none). Does nothing in the editor or on a computer.
    /// </summary>
    public static class Haptics
    {
        public const string EnabledKey = "hm.haptics";

        /// <summary>The player's setting (on by default).</summary>
        public static bool Enabled
        {
            get => PlayerPrefs.GetInt(EnabledKey, 1) == 1;
            set { PlayerPrefs.SetInt(EnabledKey, value ? 1 : 0); PlayerPrefs.Save(); }
        }

        /// <summary>Shortest time between two vibrations, so a triple hit doesn't turn into one long buzz.</summary>
        public static float minGap = 0.045f;

        /// <summary>How many vibrations were asked for since start-up (for tests; counts in the editor too).</summary>
        public static int Played { get; private set; }
        public static HapticKind Last { get; private set; }

        static float _next;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Fresh()
        {
            _next = 0f;
            Played = 0;
        }

        // milliseconds and strength (1..255) per kind, for Android and the browser
        static readonly int[] Millis = { 12, 22, 38, 0, 140 };
        static readonly int[] Strength = { 70, 140, 255, 0, 255 };
        static readonly long[] SuccessPattern = { 0, 18, 70, 28 };
        static readonly int[] SuccessStrength = { 0, 150, 0, 255 };

        public static void Play(HapticKind kind)
        {
            if (!Enabled) return;
            float now = Time.unscaledTime;
            // a stronger one may cut in; an equal or weaker one waits its turn
            if (now < _next && kind <= Last) return;
            _next = now + minGap;
            Last = kind;
            Played++;
            try
            {
#if UNITY_ANDROID && !UNITY_EDITOR
                VibrateAndroid(kind);
#elif UNITY_IOS && !UNITY_EDITOR
                HitMasterHaptic((int)kind);
#elif UNITY_WEBGL && !UNITY_EDITOR
                if (kind == HapticKind.Success) HitMasterWeb_Vibrate(18, 70, 28);
                else HitMasterWeb_Vibrate(Mathf.Max(10, Millis[(int)kind]), 0, 0);
#endif
            }
            catch (Exception e) { Debug.LogWarning("[Haptics] " + e.Message); }
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        static AndroidJavaObject _vibrator;
        static AndroidJavaClass _effect;
        static int _sdk;
        static bool _ready, _amplitude;

        static void Prepare()
        {
            _ready = true;
            using (var version = new AndroidJavaClass("android.os.Build$VERSION")) _sdk = version.GetStatic<int>("SDK_INT");
            using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                _vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
            if (_vibrator == null || !_vibrator.Call<bool>("hasVibrator")) { _vibrator = null; return; }
            if (_sdk >= 26)
            {
                _effect = new AndroidJavaClass("android.os.VibrationEffect");
                _amplitude = _vibrator.Call<bool>("hasAmplitudeControl");
            }
        }

        static void VibrateAndroid(HapticKind kind)
        {
            if (!_ready) Prepare();
            if (_vibrator == null) return;
            int i = (int)kind;
            if (kind == HapticKind.Success)
            {
                if (_sdk >= 26)
                {
                    using (var effect = _amplitude
                        ? _effect.CallStatic<AndroidJavaObject>("createWaveform", SuccessPattern, SuccessStrength, -1)
                        : _effect.CallStatic<AndroidJavaObject>("createWaveform", SuccessPattern, -1))
                        _vibrator.Call("vibrate", effect);
                }
                else _vibrator.Call("vibrate", SuccessPattern, -1);
                return;
            }
            // phones without strength control can only vary the length
            long ms = _amplitude ? Millis[i] : Mathf.Max(10, Millis[i] * Strength[i] / 255 + 6);
            if (_sdk >= 26)
            {
                using (var effect = _effect.CallStatic<AndroidJavaObject>("createOneShot", ms, _amplitude ? Strength[i] : -1))
                    _vibrator.Call("vibrate", effect);
            }
            else _vibrator.Call("vibrate", ms);
        }
#endif

#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")] static extern void HitMasterHaptic(int kind);
#endif

#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] static extern void HitMasterWeb_Vibrate(int a, int pause, int b);
#endif
    }
}
