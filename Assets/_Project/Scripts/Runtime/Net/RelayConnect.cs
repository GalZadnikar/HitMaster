using System;
using System.Threading.Tasks;
using Unity.Networking.Transport.Relay;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Relay;
using Unity.Services.Relay.Models;
using UnityEngine;

namespace DawnOfPlay.HitMaster
{
    /// <summary>
    /// Online play through Unity Relay: phones on different networks (home Wi-Fi, work Wi-Fi, mobile data)
    /// both connect out to Unity's relay server, so nobody's router has to accept incoming connections.
    /// The host gets a short join code; the friend types it in. Players sign in anonymously (no account).
    /// Needs the project linked to a Unity Cloud project with Relay turned on in the Unity Dashboard.
    /// In a web browser the connection to Relay is a secure WebSocket (browsers can't send UDP); Relay still connects
    /// browsers with phones that use UDP, so web and app players can play each other.
    /// </summary>
    public static class RelayConnect
    {
        /// <summary>
        /// Encrypted UDP on Android, iOS and desktop; secure WebSockets in a browser, and in the editor while the Web platform
        /// is active (Relay's SDK only accepts "wss" there).
        /// </summary>
#if UNITY_WEBGL
        static string ConnectionType => ConnectionTypeFor(true);
#else
        static string ConnectionType => ConnectionTypeFor(false);
#endif

        /// <summary>The Relay connection type for a web build or an app build ("wss" or "dtls").</summary>
        public static string ConnectionTypeFor(bool web) => web ? "wss" : "dtls";

        /// <summary>The transport has to use WebSockets whenever the Relay connection type is "wss".</summary>
        public static bool UseWebSockets => ConnectionType == "wss";

        static Task _ready;

        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Fresh() => _ready = null;


        /// <summary>Starts Unity Services and signs in anonymously (once; later calls reuse it).</summary>
        public static Task Ready()
        {
            bool signedIn = UnityServices.State == ServicesInitializationState.Initialized && AuthenticationService.Instance.IsSignedIn;
            if (_ready == null || _ready.IsFaulted || _ready.IsCanceled || (_ready.IsCompleted && !signedIn))
                _ready = SignIn();
            return _ready;
        }

        static async Task SignIn()
        {
            if (UnityServices.State == ServicesInitializationState.Uninitialized)
                await UnityServices.InitializeAsync();
            while (UnityServices.State == ServicesInitializationState.Initializing)
                await Task.Yield();
            if (!AuthenticationService.Instance.IsSignedIn)
                await AuthenticationService.Instance.SignInAnonymouslyAsync();
        }

        /// <summary>Host: reserves room on a relay server for <paramref name="friends"/> phones and gets the join code.</summary>
        public static async Task<(RelayServerData data, string code)> Host(int friends)
        {
            await Ready();
            Allocation allocation = await RelayService.Instance.CreateAllocationAsync(Mathf.Max(1, friends));
            string code = await RelayService.Instance.GetJoinCodeAsync(allocation.AllocationId);
            return (allocation.ToRelayServerData(ConnectionType), code.ToUpperInvariant());
        }

        /// <summary>Friend: finds the host's relay server from the join code.</summary>
        public static async Task<RelayServerData> Join(string code)
        {
            await Ready();
            JoinAllocation allocation = await RelayService.Instance.JoinAllocationAsync(code);
            return allocation.ToRelayServerData(ConnectionType);
        }

        /// <summary>Join codes are short letters/digits (like K7QX2P). Spaces and dashes are dropped, letters made upper case.</summary>
        public static string CleanCode(string text)
        {
            var sb = new System.Text.StringBuilder();
            foreach (char c in text ?? "")
                if (char.IsLetterOrDigit(c)) sb.Append(char.ToUpperInvariant(c));
            return sb.ToString();
        }

        public static bool LooksLikeCode(string cleaned)
        {
            if (cleaned.Length < 4 || cleaned.Length > 12) return false;
            foreach (char c in cleaned)
                if (c > 127 || !char.IsLetterOrDigit(c)) return false;
            // a code always has a letter; digits only is probably a mistyped address
            foreach (char c in cleaned) if (char.IsLetter(c)) return true;
            return false;
        }

        /// <summary>A reason the player understands.</summary>
        public static string Describe(Exception e, bool joining, string code)
        {
            while (e is AggregateException agg && agg.InnerException != null) e = agg.InnerException;
            Debug.LogWarning("[RelayConnect] " + e);

            if (e is RelayServiceException relay)
            {
                switch (relay.Reason)
                {
                    case RelayExceptionReason.JoinCodeNotFound:
                    case RelayExceptionReason.EntityNotFound:
                    case RelayExceptionReason.InvalidRequest:
                    case RelayExceptionReason.AllocationNotFound:
                        if (joining) return "No online game with code " + code + ".\nCheck the code, or ask your friend to host again.";
                        break;
                    case RelayExceptionReason.NetworkError:
                        return NoInternet;
                }
            }
            if (e is RequestFailedException failed && failed.ErrorCode == CommonErrorCodes.TransportError)
                return NoInternet;
            string message = e.Message ?? "";
            if (message.IndexOf("project", StringComparison.OrdinalIgnoreCase) >= 0 &&
                (message.IndexOf("cloud", StringComparison.OrdinalIgnoreCase) >= 0 || message.IndexOf("link", StringComparison.OrdinalIgnoreCase) >= 0))
                return "Online play isn't set up in this build yet\n(Unity Cloud project / Relay).";
            return (joining ? "Couldn't join online." : "Couldn't start an online game.") + "\n<size=30>" + message + "</size>";
        }

        const string NoInternet = "Couldn't reach the online service.\nCheck your internet connection.";
    }
}
