using System;
using System.Collections;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using Unity.Collections;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;

namespace DawnOfPlay.HitMaster
{
    /// <summary>Quick access to the multiplayer session from gameplay code.</summary>
    public static class NetGame
    {
        public static NetSession Session { get; internal set; }

        /// <summary>True while a phone-vs-phone match is running.</summary>
        public static bool Online => Session != null && Session.InMatch;

        /// <summary>
        /// Both phones show their own player at the bottom, so the other phone's world is this one turned
        /// half way round the arena centre. Positions and directions are flipped when they cross over.
        /// </summary>
        public static Vector3 Flip(Vector3 v) => new Vector3(-v.x, v.y, -v.z);
    }

    /// <summary>
    /// Local phone-vs-phone multiplayer over Wi-Fi / hotspot (Netcode for GameObjects used as the connection).
    ///
    /// Who decides what:
    ///  - each phone moves its own fighter and sends where it is ~30 times a second;
    ///  - each phone decides whether ITS player was hit, burned or trapped (so a dodge on your screen is a dodge),
    ///    and brings its own fighter back after a K.O. (with the champion its player picked);
    ///  - each phone creates its own projectiles (and splits its own bolts) and tells the other one;
    ///  - the host runs traps and boxes, decides who broke a box, and has the final word on the result.
    /// Both phones see themselves at the bottom; the other phone's numbers are flipped on arrival.
    /// </summary>
    [RequireComponent(typeof(NetworkManager))]
    public class NetSession : MonoBehaviour
    {
        public const ushort GamePort = 7777;
        const string EventsChannel = "hm.events";
        const string StateChannel = "hm.state";
        const string LastHostKey = "hm.lastHost";

        enum Op : byte
        {
            Hello = 1,
            MatchStart,
            MatchEnd,
            Rematch,
            ThrowStart,
            Shot,
            ShotEnd,
            Hit,
            TrapSpawn,
            TrapHit,
            BoxSpawn,
            BoxHit,
            BoxState,
            Respawn,
            Bye,
        }

        [Header("Scene")]
        public MatchManager match;
        public Fighter player;
        public Fighter enemy;
        public ArenaDirector director;
        public LanDiscovery discovery;
        [Tooltip("Red line shown while the other player winds up a throw.")]
        public AimIndicator remoteTelegraph;

        [Header("Tuning")]
        public float snapshotRate = 30f;
        public float joinTimeout = 10f;
        [Tooltip("Upper limit for moving the other player's projectiles forward to make up for network delay.")]
        public float maxLatencyCompensation = 0.15f;

        public bool IsHost { get; private set; }
        public bool InMatch { get; private set; }
        public bool Connected => _hasRemote;
        public string JoinAddress { get; private set; }
        public static string LastHost => PlayerPrefs.GetString(LastHostKey, "");

        /// <summary>Both phones are connected and the first match starts.</summary>
        public event Action MatchBegan;
        /// <summary>Hosting or joining didn't work (reason for the player).</summary>
        public event Action<string> Failed;
        /// <summary>A running session ended (reason for the player).</summary>
        public event Action<string> Ended;

        NetworkManager _nm;
        UnityTransport _transport;
        ulong _remoteId;
        bool _hasRemote, _joining, _handlersRegistered, _networkHooked, _helloSent;
        float _joinStarted, _snapTimer, _cleanTimer;
        string _pendingEnd;
        bool _pendingIsFailure;
        Coroutine _starting;
        byte _netMatch;
        int _remoteChampion;
        readonly Dictionary<int, Projectile> _myShots = new Dictionary<int, Projectile>();
        readonly Dictionary<int, Projectile> _remoteShots = new Dictionary<int, Projectile>();

        void Awake()
        {
            _nm = GetComponent<NetworkManager>();
            _transport = GetComponent<UnityTransport>();
            NetGame.Session = this;
        }

        void OnDestroy()
        {
            if (NetGame.Session == this) NetGame.Session = null;
        }

        void OnApplicationQuit() => Leave();

        // ================================================================== starting / stopping

        public void Host()
        {
            Leave();
            _starting = StartCoroutine(StartWhenIdle(true, null));
        }

        /// <summary>False when the address isn't a valid IPv4 address (nothing is started then).</summary>
        public bool Join(string address)
        {
            address = (address ?? "").Trim();
            if (!IPAddress.TryParse(address, out IPAddress ip) || ip.AddressFamily != AddressFamily.InterNetwork || address.Split('.').Length != 4)
            {
                Failed?.Invoke("\"" + address + "\" isn't an address like 192.168.1.23");
                return false;
            }
            Leave();
            _starting = StartCoroutine(StartWhenIdle(false, address));
            return true;
        }

        public void StartBrowsing()
        {
            if (discovery != null && !discovery.Listening) discovery.StartListening();
        }

        /// <summary>Leaves the match / stops hosting or joining. Tells the other phone first.</summary>
        public void Leave()
        {
            if (_starting != null) StopCoroutine(_starting);
            _starting = null;
            if (_hasRemote) SendSimple(Op.Bye);
            EndSessionNow();
        }

        /// <summary>After a match: play again with the same friend. Either player can ask; the host starts it.</summary>
        public void RequestRematch()
        {
            if (!InMatch || !_hasRemote || match.MatchLive) return;
            if (IsHost)
            {
                HostStartMatch();
                return;
            }
            var w = Begin(Op.Rematch);
            w.WriteValueSafe((byte)Champions.Selected);
            Send(w);
        }

        IEnumerator StartWhenIdle(bool host, string address)
        {
            EndSessionNow();
            // a previous session may still be shutting down
            float waited = 0f;
            while (_nm.ShutdownInProgress || _nm.IsListening)
            {
                if ((waited += Time.unscaledDeltaTime) > 3f) break;
                yield return null;
            }
            _starting = null;
            if (host) StartHost();
            else StartClient(address);
        }

        void StartHost()
        {
            IsHost = true;
            _transport.SetConnectionData("127.0.0.1", GamePort, "0.0.0.0");
            HookNetwork();
            bool ok;
            try { ok = _nm.StartHost(); }
            catch (Exception e) { Debug.LogException(e); ok = false; }
            if (!ok)
            {
                EndSessionNow();
                Failed?.Invoke("Couldn't start hosting. Is the game already hosting somewhere else?");
                return;
            }
            RegisterHandlers();
            if (discovery != null) discovery.StartAdvertising(GamePort, DeviceName());
            Debug.Log("[NetSession] Hosting on port " + GamePort + " (" + string.Join(", ", LanDiscovery.LocalAddresses()) + ")");
        }

        void StartClient(string address)
        {
            IsHost = false;
            JoinAddress = address;
            PlayerPrefs.SetString(LastHostKey, address);
            _transport.SetConnectionData(address, GamePort);
            HookNetwork();
            bool ok;
            try { ok = _nm.StartClient(); }
            catch (Exception e) { Debug.LogException(e); ok = false; }
            if (!ok)
            {
                EndSessionNow();
                Failed?.Invoke("Couldn't start joining.");
                return;
            }
            RegisterHandlers();
            _joining = true;
            _joinStarted = Time.unscaledTime;
            Debug.Log("[NetSession] Joining " + address + ":" + GamePort);
        }

        void EndSessionNow()
        {
            if (discovery != null) discovery.StopAll();
            UnhookGame();
            InMatch = false;
            _hasRemote = false;
            _joining = false;
            _helloSent = false;
            _myShots.Clear();
            _remoteShots.Clear();

            if (_handlersRegistered && _nm.CustomMessagingManager != null)
            {
                _nm.CustomMessagingManager.UnregisterNamedMessageHandler(EventsChannel);
                _nm.CustomMessagingManager.UnregisterNamedMessageHandler(StateChannel);
            }
            _handlersRegistered = false;
            UnhookNetwork();
            if (_nm != null && _nm.IsListening && !_nm.ShutdownInProgress) _nm.Shutdown();
        }

        void RequestEnd(string reason, bool failure)
        {
            if (_pendingEnd != null) return;
            _pendingEnd = reason;
            _pendingIsFailure = failure;
        }

        void Update()
        {
            if (_pendingEnd != null)
            {
                string reason = _pendingEnd;
                bool failure = _pendingIsFailure;
                _pendingEnd = null;
                bool wasInMatch = InMatch;
                EndSessionNow();
                if (wasInMatch && match != null) match.StopMatch();
                Debug.Log("[NetSession] Session ended: " + reason);
                if (failure) Failed?.Invoke(reason);
                else Ended?.Invoke(reason);
                return;
            }

            if (_joining && Time.unscaledTime - _joinStarted > joinTimeout)
                RequestEnd(CantReach(), true);

            if (!InMatch || !_hasRemote) return;

            _snapTimer -= Time.unscaledDeltaTime;
            if (_snapTimer <= 0f)
            {
                _snapTimer = 1f / Mathf.Max(1f, snapshotRate);
                SendSnapshot();
            }

            _cleanTimer -= Time.unscaledDeltaTime;
            if (_cleanTimer <= 0f)
            {
                _cleanTimer = 2f;
                Prune(_myShots);
                Prune(_remoteShots);
            }
        }

        static void Prune(Dictionary<int, Projectile> shots)
        {
            List<int> dead = null;
            foreach (var kv in shots)
                if (kv.Value == null) (dead ?? (dead = new List<int>())).Add(kv.Key);
            if (dead != null) foreach (int id in dead) shots.Remove(id);
        }

        string CantReach() => "Couldn't reach " + JoinAddress + ".\nAre both phones on the same Wi-Fi or hotspot?";

        static string DeviceName()
        {
            string n = SystemInfo.deviceName;
            if (string.IsNullOrEmpty(n) || n == SystemInfo.unsupportedIdentifier || n.ToLowerInvariant().Contains("unknown"))
                n = SystemInfo.deviceModel;
            return n;
        }

        // ================================================================== connection events

        void HookNetwork()
        {
            if (_networkHooked) return;
            _networkHooked = true;
            _nm.OnClientConnectedCallback += OnClientConnected;
            _nm.OnClientDisconnectCallback += OnClientDisconnected;
            _nm.OnTransportFailure += OnTransportFailure;
        }

        void UnhookNetwork()
        {
            if (!_networkHooked || _nm == null) return;
            _networkHooked = false;
            _nm.OnClientConnectedCallback -= OnClientConnected;
            _nm.OnClientDisconnectCallback -= OnClientDisconnected;
            _nm.OnTransportFailure -= OnTransportFailure;
        }

        void OnClientConnected(ulong clientId)
        {
            if (IsHost)
            {
                if (clientId == _nm.LocalClientId) return;
                if (_hasRemote)
                {
                    _nm.DisconnectClient(clientId, "This game already has two players.");
                    return;
                }
                _remoteId = clientId;
                _hasRemote = true;
                if (discovery != null) discovery.StopAll();
                // the match starts when the friend's phone says hello (with the champion they picked)
                Debug.Log("[NetSession] Friend joined (client " + clientId + ")");
            }
            else if (clientId == _nm.LocalClientId)
            {
                MarkConnectedToHost();
            }
        }

        void MarkConnectedToHost()
        {
            if (!_hasRemote)
            {
                _joining = false;
                _hasRemote = true;
                _remoteId = NetworkManager.ServerClientId;
                if (discovery != null) discovery.StopAll();
                Debug.Log("[NetSession] Connected to host " + JoinAddress);
            }
            if (_helloSent) return;
            _helloSent = true;
            var w = Begin(Op.Hello);
            w.WriteValueSafe((byte)Champions.Selected);
            Send(w);
        }

        void OnClientDisconnected(ulong clientId)
        {
            if (IsHost)
            {
                if (_hasRemote && clientId == _remoteId) RequestEnd("Your friend left the game.", false);
                return;
            }
            if (InMatch) RequestEnd("Lost the connection to the host.", false);
            else if (_hasRemote) RequestEnd("The host closed the game.", false);
            else RequestEnd(CantReach(), true);
        }

        void OnTransportFailure()
        {
            RequestEnd("Network error.", !InMatch);
        }

        // ================================================================== match wiring

        /// <summary>Host: starts a match (the first one, or a rematch) on both phones.</summary>
        void HostStartMatch()
        {
            _netMatch++;
            _myShots.Clear();
            _remoteShots.Clear();

            var start = Begin(Op.MatchStart);
            start.WriteValueSafe(_netMatch);
            var stages = Arena.Instance != null ? Arena.Instance.GetComponent<StageSelector>() : null;
            start.WriteValueSafe((byte)(stages != null ? stages.BeginMatch() : 0));
            start.WriteValueSafe((byte)Champions.Selected);
            Send(start);

            HookGame();
            match.StartMatch(MatchMode.Host, _remoteChampion);
        }

        void HookGame()
        {
            if (InMatch) return;
            InMatch = true;
            player.ThrowStarted += OnPlayerThrowStarted;
            player.ProjectileFired += OnPlayerProjectileFired;
            player.ShotEnded += OnPlayerShotEnded;
            match.FighterRespawned += OnFighterRespawned;
            if (IsHost)
            {
                if (director != null)
                {
                    director.TrapSpawned += OnTrapSpawned;
                    director.BoxSpawned += OnBoxSpawned;
                }
                match.MatchEnded += OnMatchEnded;
            }
            MatchBegan?.Invoke();
        }

        void UnhookGame()
        {
            if (player != null)
            {
                player.ThrowStarted -= OnPlayerThrowStarted;
                player.ProjectileFired -= OnPlayerProjectileFired;
                player.ShotEnded -= OnPlayerShotEnded;
            }
            if (director != null)
            {
                director.TrapSpawned -= OnTrapSpawned;
                director.BoxSpawned -= OnBoxSpawned;
            }
            if (match != null)
            {
                match.FighterRespawned -= OnFighterRespawned;
                match.MatchEnded -= OnMatchEnded;
            }
        }

        // ---- things this phone did, sent to the other one (all in this phone's coordinates)

        void OnPlayerThrowStarted(Vector3 dir)
        {
            var w = Begin(Op.ThrowStart);
            w.WriteValueSafe(dir);
            Send(w);
        }

        void OnPlayerProjectileFired(Projectile p, ShotSpec spec)
        {
            _myShots[p.NetId] = p;
            var w = Begin(Op.Shot);
            w.WriteValueSafe(p.NetId);
            w.WriteValueSafe(spec.slot);
            w.WriteValueSafe(spec.origin);
            w.WriteValueSafe(spec.direction);
            w.WriteValueSafe(spec.target);
            w.WriteValueSafe(spec.speed);
            w.WriteValueSafe(spec.range);
            w.WriteValueSafe(spec.damage);
            w.WriteValueSafe(spec.power);
            w.WriteValueSafe(spec.volleyStart);
            w.WriteValueSafe(spec.iceTrail);
            Send(w);
        }

        void OnPlayerShotEnded(Projectile p)
        {
            var w = Begin(Op.ShotEnd);
            w.WriteValueSafe(p.NetId);
            w.WriteValueSafe(p.transform.position);
            Send(w);
            _myShots.Remove(p.NetId);
        }

        void OnFighterRespawned(Fighter f, Vector3 position)
        {
            if (f != player) return;
            var w = Begin(Op.Respawn);
            w.WriteValueSafe(position);
            w.WriteValueSafe((byte)f.ChampionIndex);
            Send(w);
        }

        /// <summary>
        /// This phone's player took damage: a projectile hit (shotId) or a burn tick (light, shotId 0).
        /// Projectile hits are sent before they are applied, burns after; either way with the health that results.
        /// </summary>
        public void OnLocalPlayerHit(int shotId, Fighter victim, float damage, Vector3 direction, float healthAfter, bool light)
        {
            if (victim != player) return;
            var w = Begin(Op.Hit);
            w.WriteValueSafe(shotId);
            w.WriteValueSafe(damage);
            w.WriteValueSafe(direction);
            w.WriteValueSafe(healthAfter);
            w.WriteValueSafe(light);
            Send(w);
        }

        /// <summary>This phone's projectile hit a box: the host decides what that does.</summary>
        public void OnLocalShotHitBox(BonusBox box, float damage)
        {
            if (IsHost)
            {
                HostDamageBox(box, damage, true);
                return;
            }
            var w = Begin(Op.BoxHit);
            w.WriteValueSafe(box.NetId);
            w.WriteValueSafe(damage);
            Send(w);
        }

        public void OnLocalTrapTriggered(Trap trap)
        {
            var w = Begin(Op.TrapHit);
            w.WriteValueSafe(trap.NetId);
            Send(w);
        }

        // ---- host only

        void OnTrapSpawned(Trap trap)
        {
            var w = Begin(Op.TrapSpawn);
            w.WriteValueSafe(trap.NetId);
            w.WriteValueSafe(trap.transform.position);
            w.WriteValueSafe(trap.Island == Team.Player);
            Send(w);
        }

        void OnBoxSpawned(BonusBox box)
        {
            var w = Begin(Op.BoxSpawn);
            w.WriteValueSafe(box.NetId);
            w.WriteValueSafe(box.transform.position);
            w.WriteValueSafe((byte)box.Type);
            w.WriteValueSafe(box.Island == Team.Player);
            w.WriteValueSafe(box.transform.eulerAngles.y);
            Send(w);
        }

        void OnMatchEnded(bool hostWon, int hostScore, int clientScore)
        {
            var w = Begin(Op.MatchEnd);
            w.WriteValueSafe(hostWon);
            w.WriteValueSafe((byte)hostScore);
            w.WriteValueSafe((byte)clientScore);
            Send(w);
        }

        void HostDamageBox(BonusBox box, float damage, bool byHostPlayer)
        {
            bool broken = box.ApplyDamage(damage);
            var w = Begin(Op.BoxState);
            w.WriteValueSafe(box.NetId);
            w.WriteValueSafe(box.Health);
            w.WriteValueSafe(broken);
            w.WriteValueSafe(byHostPlayer);
            w.WriteValueSafe((byte)box.Type);
            w.WriteValueSafe(box.Island == Team.Player);
            w.WriteValueSafe(box.transform.position);
            Send(w);
            if (broken) box.Break(byHostPlayer ? player : enemy);
        }

        // ================================================================== sending

        void SendSnapshot()
        {
            var w = new FastBufferWriter(64, Allocator.Temp);
            w.WriteValueSafe(_netMatch);
            w.WriteValueSafe(player.transform.position);
            w.WriteValueSafe(player.transform.eulerAngles.y);
            w.WriteValueSafe(player.Velocity);
            w.WriteValueSafe(player.Health);
            w.WriteValueSafe(player.Ammo);
            Send(w, StateChannel, NetworkDelivery.UnreliableSequenced);
        }

        static FastBufferWriter Begin(Op op)
        {
            var w = new FastBufferWriter(96, Allocator.Temp, 1024);
            w.WriteValueSafe((byte)op);
            return w;
        }

        void SendSimple(Op op) => Send(Begin(op));

        void Send(FastBufferWriter w, string channel = EventsChannel, NetworkDelivery delivery = NetworkDelivery.ReliableSequenced)
        {
            try
            {
                if (_hasRemote && _nm != null && _nm.IsListening && _nm.CustomMessagingManager != null)
                    _nm.CustomMessagingManager.SendNamedMessage(channel, _remoteId, w, delivery);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[NetSession] Send failed: " + e.Message);
            }
            finally
            {
                w.Dispose();
            }
        }

        // ================================================================== receiving

        void RegisterHandlers()
        {
            var cmm = _nm.CustomMessagingManager;
            if (cmm == null) return;
            cmm.RegisterNamedMessageHandler(EventsChannel, OnEventMessage);
            cmm.RegisterNamedMessageHandler(StateChannel, OnStateMessage);
            _handlersRegistered = true;
        }

        bool FromOtherPhone(ulong sender)
        {
            if (IsHost) return _hasRemote && sender == _remoteId;
            if (sender != NetworkManager.ServerClientId) return false;
            MarkConnectedToHost();
            return true;
        }

        void OnStateMessage(ulong sender, FastBufferReader r)
        {
            if (!FromOtherPhone(sender) || !InMatch) return;
            try
            {
                r.ReadValueSafe(out byte netMatch);
                r.ReadValueSafe(out Vector3 position);
                r.ReadValueSafe(out float yaw);
                r.ReadValueSafe(out Vector3 velocity);
                r.ReadValueSafe(out float health);
                r.ReadValueSafe(out float ammo);
                if (netMatch != _netMatch || !enemy.IsAlive) return; // from the previous match, or they are down
                enemy.SetRemoteState(NetGame.Flip(position), yaw + 180f, NetGame.Flip(velocity));
                enemy.SetNetworkHealth(health);
                enemy.SetNetworkAmmo(ammo);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[NetSession] Bad state message: " + e.Message);
            }
        }

        void OnEventMessage(ulong sender, FastBufferReader r)
        {
            if (!FromOtherPhone(sender)) return;
            try
            {
                r.ReadValueSafe(out byte op);
                Handle((Op)op, r);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
        }

        void Handle(Op op, FastBufferReader r)
        {
            switch (op)
            {
                case Op.Hello:
                {
                    r.ReadValueSafe(out byte champion);
                    if (!IsHost) return;
                    _remoteChampion = champion;
                    if (!InMatch) HostStartMatch();
                    return;
                }
                case Op.MatchStart:
                {
                    r.ReadValueSafe(out byte netMatch);
                    r.ReadValueSafe(out byte stage);
                    r.ReadValueSafe(out byte hostChampion);
                    if (IsHost) return;
                    _netMatch = netMatch;
                    _remoteChampion = hostChampion;
                    _myShots.Clear();
                    _remoteShots.Clear();
                    var stages = Arena.Instance != null ? Arena.Instance.GetComponent<StageSelector>() : null;
                    if (stages != null) stages.Apply(stage);
                    HookGame();
                    match.StartMatch(MatchMode.Client, hostChampion);
                    return;
                }
                case Op.MatchEnd:
                {
                    r.ReadValueSafe(out bool hostWon);
                    r.ReadValueSafe(out byte hostScore);
                    r.ReadValueSafe(out byte clientScore);
                    if (IsHost) return;
                    match.ApplyRemoteMatchEnd(!hostWon, clientScore, hostScore);
                    return;
                }
                case Op.Rematch:
                {
                    r.ReadValueSafe(out byte champion);
                    if (!IsHost || !InMatch || match.MatchLive) return;
                    _remoteChampion = champion;
                    HostStartMatch();
                    return;
                }
                case Op.ThrowStart:
                {
                    r.ReadValueSafe(out Vector3 dir);
                    if (!InMatch) return;
                    Vector3 d = NetGame.Flip(dir);
                    enemy.PlayRemoteThrowStart(d);
                    if (remoteTelegraph != null && enemy.Kind != ShotKind.Lob)
                        remoteTelegraph.Flash(enemy.transform, d, enemy.range, Mathf.Max(0.15f, enemy.windup + 0.08f));
                    return;
                }
                case Op.Shot:
                {
                    var spec = new ShotSpec();
                    r.ReadValueSafe(out int id);
                    r.ReadValueSafe(out spec.slot);
                    r.ReadValueSafe(out spec.origin);
                    r.ReadValueSafe(out spec.direction);
                    r.ReadValueSafe(out spec.target);
                    r.ReadValueSafe(out spec.speed);
                    r.ReadValueSafe(out spec.range);
                    r.ReadValueSafe(out spec.damage);
                    r.ReadValueSafe(out spec.power);
                    r.ReadValueSafe(out spec.volleyStart);
                    if (r.Position < r.Length) r.ReadValueSafe(out spec.iceTrail);
                    if (!InMatch) return;
                    spec.origin = NetGame.Flip(spec.origin);
                    spec.direction = NetGame.Flip(spec.direction);
                    spec.target = NetGame.Flip(spec.target);
                    var shot = enemy.SpawnRemoteShot(spec, id, LatencyCompensation());
                    if (shot != null) _remoteShots[id] = shot;
                    return;
                }
                case Op.ShotEnd:
                {
                    r.ReadValueSafe(out int id);
                    r.ReadValueSafe(out Vector3 position);
                    if (_remoteShots.TryGetValue(id, out Projectile shot) && shot != null) shot.EndFromNetwork(NetGame.Flip(position));
                    _remoteShots.Remove(id);
                    return;
                }
                case Op.Hit:
                {
                    // the other player took damage (their phone decided): one of MY projectiles, or my fire
                    r.ReadValueSafe(out int id);
                    r.ReadValueSafe(out float damage);
                    r.ReadValueSafe(out Vector3 dir);
                    r.ReadValueSafe(out float healthAfter);
                    r.ReadValueSafe(out bool light);
                    if (!InMatch) return;
                    Vector3 d = NetGame.Flip(dir);
                    enemy.ApplyNetworkHit(damage, d, healthAfter, light);
                    if (light)
                    {
                        if (GameFeel.Instance != null) GameFeel.Instance.PlayBurn(enemy, damage);
                        return;
                    }
                    if (_myShots.TryGetValue(id, out Projectile shot) && shot != null) shot.ConfirmHit(enemy);
                    else if (GameFeel.Instance != null) GameFeel.Instance.PlayHit(enemy, player, enemy.transform.position + Vector3.up, d, damage);
                    return;
                }
                case Op.Respawn:
                {
                    r.ReadValueSafe(out Vector3 position);
                    r.ReadValueSafe(out byte champion);
                    if (!InMatch) return;
                    _remoteChampion = champion;
                    match.ApplyRemoteRespawn(NetGame.Flip(position), champion);
                    return;
                }
                case Op.TrapSpawn:
                {
                    r.ReadValueSafe(out int id);
                    r.ReadValueSafe(out Vector3 position);
                    r.ReadValueSafe(out bool onSendersIsland);
                    if (IsHost || !InMatch || director == null) return;
                    director.CreateTrap(onSendersIsland ? Team.Enemy : Team.Player, NetGame.Flip(position), id);
                    return;
                }
                case Op.TrapHit:
                {
                    r.ReadValueSafe(out int id);
                    if (!InMatch) return;
                    Trap trap = null;
                    foreach (var t in Trap.All) if (t.NetId == id) { trap = t; break; }
                    float stun = trap != null ? trap.stunDuration : (director != null && director.trapPrefab != null ? director.trapPrefab.stunDuration : 2f);
                    enemy.Stun(stun);
                    if (GameFeel.Instance != null) GameFeel.Instance.PlayTrap(enemy, trap != null ? trap.transform.position : enemy.transform.position);
                    if (trap != null) trap.Remove();
                    return;
                }
                case Op.BoxSpawn:
                {
                    r.ReadValueSafe(out int id);
                    r.ReadValueSafe(out Vector3 position);
                    r.ReadValueSafe(out byte type);
                    r.ReadValueSafe(out bool onSendersIsland);
                    r.ReadValueSafe(out float yaw);
                    if (IsHost || !InMatch || director == null) return;
                    director.CreateBox(onSendersIsland ? Team.Enemy : Team.Player, NetGame.Flip(position), (BonusType)type, id, yaw + 180f);
                    return;
                }
                case Op.BoxHit:
                {
                    r.ReadValueSafe(out int id);
                    r.ReadValueSafe(out float damage);
                    if (!IsHost || !InMatch) return;
                    foreach (var b in BonusBox.All)
                        if (b.NetId == id) { HostDamageBox(b, damage, false); break; }
                    return;
                }
                case Op.BoxState:
                {
                    r.ReadValueSafe(out int id);
                    r.ReadValueSafe(out float health);
                    r.ReadValueSafe(out bool broken);
                    r.ReadValueSafe(out bool byHostPlayer);
                    r.ReadValueSafe(out byte type);
                    r.ReadValueSafe(out bool onHostIsland);
                    r.ReadValueSafe(out Vector3 position);
                    if (IsHost || !InMatch) return;
                    BonusBox box = null;
                    foreach (var b in BonusBox.All) if (b.NetId == id) { box = b; break; }
                    Fighter breaker = byHostPlayer ? enemy : player;
                    if (!broken) { if (box != null) box.SetHealth(health); }
                    else if (box != null) box.Break(breaker);
                    else BonusBox.Resolve(breaker, onHostIsland ? Team.Enemy : Team.Player, (BonusType)type, NetGame.Flip(position));
                    return;
                }
                case Op.Bye:
                    RequestEnd(IsHost ? "Your friend left the game." : "The host left the game.", false);
                    return;
            }
        }

        float LatencyCompensation()
        {
            try
            {
                ulong rtt = _transport.GetCurrentRtt(IsHost ? _remoteId : NetworkManager.ServerClientId);
                return Mathf.Min(rtt / 2000f, maxLatencyCompensation);
            }
            catch (Exception)
            {
                return 0f;
            }
        }
    }
}
