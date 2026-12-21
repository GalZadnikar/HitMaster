using System;
using System.Collections.Generic;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using UnityEngine;

namespace DawnOfPlay.HitMaster
{
    /// <summary>
    /// Finds a hosted game on the same Wi-Fi / hotspot without typing an address.
    /// The host shouts "I'm hosting" (UDP broadcast) twice a second; a joining phone listens and lists who it heard.
    /// Some networks block this (guest / office Wi-Fi); typing the host's address still works there.
    /// Not in a web browser (no UDP there): web players use online codes instead (see WebPlatform).
    /// </summary>
    public class LanDiscovery : MonoBehaviour
    {
        public const string Magic = "HITMASTER1";

        public int discoveryPort = 47777;
        public float advertiseInterval = 0.5f;
        [Tooltip("A game not heard from for this long disappears from the list.")]
        public float forgetAfter = 3f;

        public struct FoundGame
        {
            public string address;
            public string name;
            public ushort port;
            public float lastSeen;
            /// <summary>Random per hosting session: the same host heard on two networks shows up once.</summary>
            public string token;
        }

        public readonly List<FoundGame> Found = new List<FoundGame>();
        public bool Advertising => _sender != null;
        public bool Listening => _listener != null;

        UdpClient _sender, _listener;
        byte[] _payload;
        float _nextSend;
        int _sends;
        List<IPAddress> _targets = new List<IPAddress>();
        AndroidJavaObject _multicastLock;

        // ------------------------------------------------------------------ host side

        public void StartAdvertising(ushort gamePort, string gameName)
        {
            StopAll();
            if (!WebPlatform.LanAvailable) return;
            try
            {
                _sender = new UdpClient();
                _sender.EnableBroadcast = true;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[LanDiscovery] Can't advertise: " + e.Message);
                _sender = null;
                return;
            }
            string token = UnityEngine.Random.Range(100000, 999999).ToString();
            _payload = Encoding.UTF8.GetBytes(Magic + "|" + gamePort + "|" + Clean(gameName) + "|" + token);
            _targets = BroadcastTargets();
            _nextSend = 0f;
            _sends = 0;
            AcquireMulticastLock();
        }

        // ------------------------------------------------------------------ joining side

        public void StartListening()
        {
            StopAll();
            Found.Clear();
            if (!WebPlatform.LanAvailable) return;
            try
            {
                _listener = new UdpClient();
                _listener.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
                _listener.EnableBroadcast = true;
                _listener.Client.Bind(new IPEndPoint(IPAddress.Any, discoveryPort));
            }
            catch (Exception e)
            {
                Debug.LogWarning("[LanDiscovery] Can't listen for games: " + e.Message);
                Close(ref _listener);
            }
            AcquireMulticastLock();
        }

        public void StopAll()
        {
            Close(ref _sender);
            Close(ref _listener);
            ReleaseMulticastLock();
        }

        void OnDisable() => StopAll();

        void Update()
        {
            float now = Time.unscaledTime;

            if (_sender != null && now >= _nextSend)
            {
                _nextSend = now + advertiseInterval;
                // networks change (hotspot switched on later...): refresh the targets now and then
                if (++_sends % 10 == 0) _targets = BroadcastTargets();
                foreach (var target in _targets)
                {
                    try { _sender.Send(_payload, _payload.Length, new IPEndPoint(target, discoveryPort)); }
                    catch (Exception) { /* that network may be gone; the others still get it */ }
                }
            }

            if (_listener != null)
            {
                try
                {
                    while (_listener != null && _listener.Available > 0)
                    {
                        var from = new IPEndPoint(IPAddress.Any, 0);
                        byte[] data = _listener.Receive(ref from);
                        Heard(data, from, now);
                    }
                }
                catch (Exception e)
                {
                    Debug.LogWarning("[LanDiscovery] " + e.Message);
                }
                for (int i = Found.Count - 1; i >= 0; i--)
                    if (now - Found[i].lastSeen > forgetAfter) Found.RemoveAt(i);
            }
        }

        void Heard(byte[] data, IPEndPoint from, float now)
        {
            string text = Encoding.UTF8.GetString(data);
            string[] parts = text.Split('|');
            if (parts.Length < 3 || parts[0] != Magic || !ushort.TryParse(parts[1], out ushort port)) return;

            var game = new FoundGame
            {
                address = from.Address.ToString(), port = port, name = parts[2], lastSeen = now,
                token = parts.Length > 3 ? parts[3] : from.Address.ToString(),
            };
            for (int i = 0; i < Found.Count; i++)
            {
                if (Found[i].token != game.token) continue;
                // same host: keep the address we heard first, just refresh it
                game.address = Found[i].address;
                Found[i] = game;
                return;
            }
            Found.Add(game);
        }

        static void Close(ref UdpClient client)
        {
            if (client == null) return;
            try { client.Close(); } catch (Exception) { }
            client = null;
        }

        static string Clean(string s)
        {
            if (string.IsNullOrEmpty(s)) return "Phone";
            s = s.Replace("|", " ");
            return s.Length > 24 ? s.Substring(0, 24) : s;
        }

        // ------------------------------------------------------------------ this device's addresses

        struct LocalInterface
        {
            public IPAddress address;
            public IPAddress broadcast;
            public string name;
        }

        /// <summary>This device's IPv4 addresses, the likely Wi-Fi / hotspot one first.</summary>
        public static List<string> LocalAddresses()
        {
            if (!WebPlatform.LanAvailable) return new List<string>();
            var interfaces = Interfaces();
            interfaces.Sort((a, b) => Rank(a).CompareTo(Rank(b)));
            var list = new List<string>();
            foreach (var i in interfaces)
            {
                string s = i.address.ToString();
                if (!list.Contains(s)) list.Add(s);
            }
            return list;
        }

        static List<IPAddress> BroadcastTargets()
        {
            var targets = new List<IPAddress> { IPAddress.Broadcast };
            foreach (var i in Interfaces())
                if (i.broadcast != null && !targets.Contains(i.broadcast)) targets.Add(i.broadcast);
            return targets;
        }

        /// <summary>Lower = more likely the network the other phone is on.</summary>
        static int Rank(LocalInterface i)
        {
            string n = (i.name ?? "").ToLowerInvariant();
            int rank = IsPrivate(i.address) ? 0 : 10;
            if (n.StartsWith("wlan") || n.StartsWith("ap") || n.StartsWith("swlan") || n.StartsWith("en") || n.StartsWith("eth")) rank += 0;
            else if (n.StartsWith("rmnet") || n.StartsWith("ccmni") || n.StartsWith("utun") || n.StartsWith("tun") || n.StartsWith("pdp")) rank += 5;
            else rank += 2;
            return rank;
        }

        static bool IsPrivate(IPAddress ip)
        {
            byte[] b = ip.GetAddressBytes();
            return b[0] == 10 || (b[0] == 172 && b[1] >= 16 && b[1] <= 31) || (b[0] == 192 && b[1] == 168);
        }

        static List<LocalInterface> Interfaces()
        {
            var list = new List<LocalInterface>();
            if (Application.platform == RuntimePlatform.Android)
            {
                try { AndroidInterfaces(list); }
                catch (Exception e) { Debug.LogWarning("[LanDiscovery] Android interfaces: " + e.Message); }
            }
            if (list.Count == 0)
            {
                try { DotNetInterfaces(list); }
                catch (Exception e) { Debug.LogWarning("[LanDiscovery] Interfaces: " + e.Message); }
            }
            if (list.Count == 0)
            {
                var guess = DefaultRouteAddress();
                if (guess != null) list.Add(new LocalInterface { address = guess, broadcast = Slash24Broadcast(guess), name = "default" });
            }
            return list;
        }

        static void DotNetInterfaces(List<LocalInterface> list)
        {
            foreach (var ni in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (ni.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
                if (ni.OperationalStatus != OperationalStatus.Up && ni.OperationalStatus != OperationalStatus.Unknown) continue;
                IPInterfaceProperties props;
                try { props = ni.GetIPProperties(); }
                catch (Exception) { continue; }
                foreach (var ua in props.UnicastAddresses)
                {
                    var ip = ua.Address;
                    if (ip.AddressFamily != AddressFamily.InterNetwork || IPAddress.IsLoopback(ip)) continue;
                    IPAddress mask = null;
                    try { mask = ua.IPv4Mask; } catch (Exception) { }
                    list.Add(new LocalInterface { address = ip, broadcast = BroadcastOf(ip, mask), name = ni.Name });
                }
            }
        }

        static void AndroidInterfaces(List<LocalInterface> list)
        {
            using (var niClass = new AndroidJavaClass("java.net.NetworkInterface"))
            using (var all = niClass.CallStatic<AndroidJavaObject>("getNetworkInterfaces"))
            {
                if (all == null) return;
                while (all.Call<bool>("hasMoreElements"))
                {
                    using (var ni = all.Call<AndroidJavaObject>("nextElement"))
                    {
                        if (ni == null || !ni.Call<bool>("isUp") || ni.Call<bool>("isLoopback")) continue;
                        string name = ni.Call<string>("getName");
                        using (var addresses = ni.Call<AndroidJavaObject>("getInterfaceAddresses"))
                        {
                            int count = addresses.Call<int>("size");
                            for (int i = 0; i < count; i++)
                            {
                                using (var ia = addresses.Call<AndroidJavaObject>("get", i))
                                using (var address = ia.Call<AndroidJavaObject>("getAddress"))
                                using (var broadcast = ia.Call<AndroidJavaObject>("getBroadcast"))
                                {
                                    string host = address != null ? address.Call<string>("getHostAddress") : null;
                                    if (string.IsNullOrEmpty(host) || host.Contains(":") || !IPAddress.TryParse(host, out IPAddress ip)) continue;
                                    IPAddress bcast = null;
                                    if (broadcast != null) IPAddress.TryParse(broadcast.Call<string>("getHostAddress"), out bcast);
                                    list.Add(new LocalInterface { address = ip, broadcast = bcast ?? Slash24Broadcast(ip), name = name });
                                }
                            }
                        }
                    }
                }
            }
        }

        /// <summary>The address used for the internet (no packet is sent). Last-resort guess.</summary>
        static IPAddress DefaultRouteAddress()
        {
            try
            {
                using (var s = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp))
                {
                    s.Connect("8.8.8.8", 65530);
                    return (s.LocalEndPoint as IPEndPoint)?.Address;
                }
            }
            catch (Exception) { return null; }
        }

        static IPAddress BroadcastOf(IPAddress ip, IPAddress mask)
        {
            if (mask == null) return Slash24Broadcast(ip);
            byte[] a = ip.GetAddressBytes(), m = mask.GetAddressBytes();
            if (m.Length != 4 || (m[0] | m[1] | m[2] | m[3]) == 0) return Slash24Broadcast(ip);
            var b = new byte[4];
            for (int i = 0; i < 4; i++) b[i] = (byte)(a[i] | ~m[i]);
            return new IPAddress(b);
        }

        static IPAddress Slash24Broadcast(IPAddress ip)
        {
            byte[] a = ip.GetAddressBytes();
            return new IPAddress(new byte[] { a[0], a[1], a[2], 255 });
        }

        // ------------------------------------------------------------------ Android: let broadcasts in

        void AcquireMulticastLock()
        {
            if (Application.platform != RuntimePlatform.Android || _multicastLock != null) return;
            try
            {
                using (var unity = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = unity.GetStatic<AndroidJavaObject>("currentActivity"))
                using (var context = activity.Call<AndroidJavaObject>("getApplicationContext"))
                using (var wifi = context.Call<AndroidJavaObject>("getSystemService", "wifi"))
                {
                    _multicastLock = wifi.Call<AndroidJavaObject>("createMulticastLock", "hitmaster-discovery");
                    _multicastLock.Call("setReferenceCounted", false);
                    _multicastLock.Call("acquire");
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[LanDiscovery] Multicast lock: " + e.Message);
                _multicastLock = null;
            }
        }

        void ReleaseMulticastLock()
        {
            if (_multicastLock == null) return;
            try { _multicastLock.Call("release"); } catch (Exception) { }
            _multicastLock.Dispose();
            _multicastLock = null;
        }
    }
}
