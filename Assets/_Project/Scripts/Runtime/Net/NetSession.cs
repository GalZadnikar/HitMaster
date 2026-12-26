using System;
using System.Collections;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using Unity.Collections;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;
using Random = UnityEngine.Random;

namespace DawnOfPlay.HitMaster
{
    /// <summary>Quick access to the multiplayer session from gameplay code.</summary>
    public static class NetGame
    {
        public static NetSession Session { get; internal set; }

        /// <summary>True while a match with friends' phones is running.</summary>
        public static bool Online => Session != null && Session.InMatch;

        /// <summary>
        /// Every phone shows its own team at the bottom, so a phone on the other team sees the arena turned half
        /// way round its centre. Positions and directions are flipped when they cross over.
        /// </summary>
        public static Vector3 Flip(Vector3 v) => new Vector3(-v.x, v.y, -v.z);
    }

    /// <summary>
    /// Multiplayer with friends' phones (Netcode for GameObjects used as the connection only), either on the same
    /// Wi-Fi / hotspot (direct, found by <see cref="LanDiscovery"/>) or online through Unity Relay for phones on
    /// different networks (the host gets a join code, see <see cref="RelayConnect"/>):
    /// 1v1 (two phones) or 2v2 (two to four phones; empty seats are played by bots on the host).
    ///
    /// Every fighter of the match is a "seat". Who decides what:
    ///  - each phone moves the fighter it plays and sends where it is ~30 times a second; the host also plays the bots;
    ///  - the phone that plays a fighter decides whether that fighter was hit, burned or trapped (so a dodge on your
    ///    screen is a dodge) and brings it back after a K.O. (with the champion its player picked);
    ///  - each phone creates its own fighter's projectiles (and splits its own bolts) and tells the others;
    ///  - the host runs traps and boxes, decides who broke a box, and has the final word on the result.
    /// Joined phones only talk to the host; the host passes their messages on to the other phones.
    /// Messages use the "shared map" where the blue team is at the bottom; a phone on the red team flips them.
    /// </summary>
    [RequireComponent(typeof(NetworkManager))]
    public partial class NetSession : MonoBehaviour
    {
        public const ushort GamePort = 7777;
        public const int MaxTeamPlayers = 4;
        const string EventsChannel = "hm.events";
        const string StateChannel = "hm.state";
        const string LastHostKey = "hm.lastHost";
        const byte NoSeat = 255;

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
            /// <summary>2v2 waiting room: who is connected (host to joined phones).</summary>
            Lobby,
            /// <summary>A friend left during a 2v2: a bot on the host plays their fighter now.</summary>
            SeatToBot,
            /// <summary>Quick chat: a fighter shows an emote or a phrase (catalogue index, see EmoteChat).</summary>
            Chat,
            /// <summary>Party: a friend picked another hero (friend to host).</summary>
            Hero,
            /// <summary>Party: the host went back to the main screen after a match and everyone comes along.</summary>
            ToParty,
            /// <summary>A box landed on a fighter: stunned (the push shows in its position).</summary>
            BoxCrush,
            /// <summary>1v1: the friend who joined gives up (to the host, who decides the match).</summary>
            Surrender,
            /// <summary>Somebody who hunts on her own (Buzzy's big sister) was hit: decided by the phone of the one who threw it.</summary>
            GuardHit,
            /// <summary>Frost's ulti hit a fighter: he sits in a block of ice (until it melts, or until the next Hit breaks it).</summary>
            Frozen,
            /// <summary>Everything that only the Arena mode has to say (see NetSession.Arena).</summary>
            Arena,
            /// <summary>Arena mode: a bubble took a shot, nobody was hurt.</summary>
            Blocked,
            /// <summary>Arena mode: thorns hurt the one who hit.</summary>
            Pricked,
            /// <summary>Arena mode: somebody was beaten and came back to life.</summary>
            Rose,
        }

        // Every "champion" in the messages, seats and party is a look: the hero and its skin in one number (see Skins).
        /// <summary>One player of the party on the main screen.</summary>
        public struct PartyMember
        {
            public string name, flag;
            public int champion;
            public bool host, you;
        }

        /// <summary>One fighter of the running match, for the screens before and after it.</summary>
        public struct SeatInfo
        {
            public string name, flag;
            public int champion, trophies, level;
            public bool bot, you, myTeam;
            /// <summary>This phone's fighter for the seat.</summary>
            public Fighter fighter;
        }

        /// <summary>One fighter of the match: who plays it, on which team, as which champion.</summary>
        class Seat
        {
            /// <summary>0 = blue (bottom of the shared map), 1 = red.</summary>
            public byte color;
            public bool bot;
            /// <summary>Network id of the phone that plays it (the host plays the bots).</summary>
            public ulong owner;
            public int champion;
            public string name = "", flag = "";
            /// <summary>Rank points, to show on the loading screen.</summary>
            public int trophies;
            /// <summary>The hero's level, only to show (friendly matches are even), and the boosts that were picked. See Loadout.Packed.</summary>
            public ushort level = 1;
            /// <summary>A pretend friend from the debug panel: shown like a friend, played by a bot here.</summary>
            public bool pretend;
            /// <summary>This phone's fighter for the seat.</summary>
            public Fighter fighter;
        }

        /// <summary>Host: a joined phone.</summary>
        class Peer
        {
            public ulong id;
            public bool ready;
            public int champion, trophies;
            public ushort level = 1;
            public string name = "", flag = "";
            /// <summary>No phone behind it: a pretend friend from the debug panel. Nothing is ever sent to it.</summary>
            public bool pretend;
            /// <summary>How new the friend's game is. 1 = from before it said so.</summary>
            public byte build = 1;
        }

        [Header("Scene")]
        public MatchManager match;
        public Fighter player;
        public Fighter enemy;
        public ArenaDirector director;
        public LanDiscovery discovery;
        [Tooltip("Red line shown while the opponent winds up a throw.")]
        public AimIndicator remoteTelegraph;

        [Header("Tuning")]
        public float snapshotRate = 30f;
        public float joinTimeout = 10f;
        [Tooltip("Upper limit for moving other players' projectiles forward to make up for network delay.")]
        public float maxLatencyCompensation = 0.15f;

        public bool IsHost { get; private set; }
        public bool InMatch { get; private set; }
        /// <summary>Joined phone: connected to the host. Host: at least one friend is connected.</summary>
        public bool Connected => IsHost ? _peers.Count > 0 : _connected;
        public string JoinAddress { get; private set; }
        public static string LastHost => PlayerPrefs.GetString(LastHostKey, "");
        /// <summary>This session goes through Unity Relay (friends on other networks) instead of the local Wi-Fi.</summary>
        public bool IsOnline { get; private set; }
        /// <summary>Online host: the code friends type in. Online friend: the code we joined with.</summary>
        public string JoinCode { get; private set; }
        /// <summary>Signing in to / getting a code from the online service.</summary>
        public bool GoingOnline { get; private set; }

        /// <summary>This session is a 2v2 (we host one, or the host we joined runs one).</summary>
        public bool Teams { get; private set; }
        /// <summary>2v2 waiting room: phones are connected but the host hasn't pressed START yet.</summary>
        public bool InLobby => Teams && !InMatch && (IsHost ? _hosting && _lobbyOpen : _connected);
        /// <summary>Players in the 2v2 waiting room, the host included.</summary>
        public int LobbyCount => IsHost ? 1 + ReadyPeers() : _lobbyNames.Count;
        /// <summary>Names of the players in the 2v2 waiting room (the host first).</summary>
        public IReadOnlyList<string> LobbyNames => IsHost ? HostLobbyNames() : _lobbyNames;
        /// <summary>Host: START can be pressed (2v2, at least one friend in the waiting room).</summary>
        public bool CanStart => IsHost && Teams && InLobby && LobbyCount >= 2;
        public static string LocalName => MyName();

        /// <summary>The first match starts (all phones).</summary>
        public event Action MatchBegan;
        /// <summary>Hosting or joining didn't work (reason for the player).</summary>
        public event Action<string> Failed;
        /// <summary>A running session ended (reason for the player).</summary>
        public event Action<string> Ended;
        /// <summary>Back from a match with the party still together: show the main screen.</summary>
        public event Action PartyReturned;
        /// <summary>The 2v2 waiting room changed (someone joined or left; for a joined phone also: we got in).</summary>
        public event Action LobbyChanged;

        NetworkManager _nm;
        UnityTransport _transport;
        bool _hosting, _connected, _joining, _handlersRegistered, _networkHooked, _helloSent, _lobbyOpen;
        float _joinStarted, _snapTimer, _cleanTimer;
        string _pendingEnd;
        bool _pendingIsFailure;
        Coroutine _starting;
        byte _netMatch;
        Seat[] _seats = new Seat[0];
        int _mySeat;
        readonly List<Peer> _peers = new List<Peer>();
        readonly List<ulong> _targets = new List<ulong>();
        readonly List<string> _lobbyNames = new List<string>();
        readonly List<PartyMember> _party = new List<PartyMember>();
        static readonly List<PartyMember> NoParty = new List<PartyMember>();
        bool _fromParty;

        /// <summary>Everyone in the party, the host first. Empty when alone.</summary>
        public IReadOnlyList<PartyMember> Party
        {
            get
            {
                if (IsHost && InLobby) FillHostParty();
                return InLobby ? _party : NoParty;
            }
        }
        /// <summary>At least two players are together on the main screen.</summary>
        public bool InParty => InLobby && LobbyCount >= 2;
        /// <summary>What the host wants to play: 2v2 (with three or more it's that or the Arena mode), or a duel against each other.</summary>
        public bool PartyCrew { get; private set; }
        /// <summary>The host wants the event's duel (two players only; the StageSelector knows its arena).</summary>
        public bool PartyEvent { get; private set; }
        /// <summary>The running match was started by a party, which stays together afterwards.</summary>
        public bool FromParty => _fromParty && InMatch;

        void FillHostParty()
        {
            _party.Clear();
            _party.Add(new PartyMember { name = MyName(), flag = PlayerProfile.Flag, champion = Skins.Mine, host = true, you = true });
            foreach (var p in _peers)
                if (p.ready) _party.Add(new PartyMember { name = p.name, flag = p.flag, champion = p.champion });
        }

        /// <summary>Host: duel, crew battle, event or Arena, shown to everyone in the party.</summary>
        public void SetPartyMode(bool crew, bool special = false, bool arena = false)
        {
            PartyCrew = crew;
            PartyEvent = special && !crew;
            PartyArena = arena && !crew && !special;
            if (IsHost && InLobby) BroadcastLobby();
        }

        /// <summary>This player picked another hero while in a party.</summary>
        public void SendMyHero()
        {
            if (!InLobby) return;
            if (IsHost) { BroadcastLobby(); return; }
            var w = Begin(Op.Hero);
            w.WriteValueSafe((byte)Skins.Mine);
            w.WriteValueSafe(PlayerProfile.LoadoutOf(Champions.Selected).Packed);
            SendAll(w);
        }

        /// <summary>Host: starts what the party chose. Two players can duel; more play 2v2 or the Arena mode.</summary>
        public void HostStartParty()
        {
            if (!CanStart) return;
            if (PartyArena) { HostStartArena(); return; }
            Teams = PartyCrew || LobbyCount > 2;
            StartWithEveryone();
        }

        /// <summary>
        /// After a match: back to the main screen with the party still together. The host takes everyone along;
        /// a friend goes back alone and is picked up again by the next match.
        /// </summary>
        public void ReturnToParty()
        {
            if (!FromParty) return;
            if (IsHost) SendAll(Begin(Op.ToParty));
            BackToParty();
        }

        void BackToParty()
        {
            UnhookGame();
            InMatch = InArena = false;
            if (BrawlMatch.Now != null) BrawlMatch.Now.Close();
            Teams = true;
            _seats = new Seat[0];
            _seatOf.Clear();
            _shots.Clear();
            _lobbyOpen = IsHost;
            if (match != null) match.StopMatch();
            PartyReturned?.Invoke();
            if (IsHost) BroadcastLobby();
            else SendMyHero();
        }

        /// <summary>Who plays in this match, blue team first (empty offline).</summary>
        public List<SeatInfo> Seats()
        {
            var list = new List<SeatInfo>();
            for (int i = 0; i < _seats.Length; i++)
                list.Add(new SeatInfo { name = _seats[i].name, flag = _seats[i].flag, trophies = _seats[i].trophies, level = Loadout.LevelIn(_seats[i].level), champion = _seats[i].champion, bot = _seats[i].bot && !_seats[i].pretend, you = i == _mySeat, myTeam = _seats[i].color == MyColor, fighter = _seats[i].fighter });
            return list;
        }
        readonly Dictionary<Fighter, int> _seatOf = new Dictionary<Fighter, int>();
        readonly Dictionary<long, Projectile> _shots = new Dictionary<long, Projectile>();
        readonly List<Action> _unhook = new List<Action>();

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

        /// <summary>Starts hosting: a 1v1 (the match starts when a friend joins) or a 2v2 waiting room.</summary>
        public void Host(bool teams = false)
        {
            Leave();
            _starting = StartCoroutine(StartWhenIdle(true, null, teams, false));
        }

        /// <summary>Starts hosting online through Unity Relay: friends on any network join with <see cref="JoinCode"/>.</summary>
        public void HostOnline(bool teams = false)
        {
            Leave();
            _starting = StartCoroutine(StartWhenIdle(true, null, teams, true));
        }

        /// <summary>
        /// Joins a game on this Wi-Fi by its address (192.168.1.23) or an online game by its code (K7QX2P).
        /// False when the text is neither (nothing is started then).
        /// </summary>
        public bool Join(string address)
        {
            address = (address ?? "").Trim();
            bool lan = IPAddress.TryParse(address, out IPAddress ip) && ip.AddressFamily == AddressFamily.InterNetwork && address.Split('.').Length == 4;
            string code = RelayConnect.CleanCode(address);
            if (lan && !WebPlatform.LanAvailable)
            {
                Failed?.Invoke("Wi-Fi addresses don't work here.\nAsk your friend to tap GO ONLINE and send you the code.");
                return false;
            }
            if (!lan && !RelayConnect.LooksLikeCode(code))
            {
                Failed?.Invoke("\"" + address + "\" isn't an address like 192.168.1.23\nor an online code like K7QX2P");
                return false;
            }
            Leave();
            _starting = StartCoroutine(lan ? StartWhenIdle(false, address, false, false) : StartWhenIdle(false, code, false, true));
            return true;
        }

        public void StartBrowsing()
        {
            if (!WebPlatform.LanAvailable) return; // a browser can't listen on the Wi-Fi
            if (discovery != null && !discovery.Listening) discovery.StartListening();
        }

        /// <summary>Leaves the match / stops hosting or joining. Tells the other phones first.</summary>
        public void Leave()
        {
            if (_starting != null) StopCoroutine(_starting);
            _starting = null;
            if (Connected) SendAll(Begin(Op.Bye));
            EndSessionNow();
        }

        /// <summary>Host, 2v2 waiting room: start the match with everyone who is connected (bots fill the rest).</summary>
        public void HostStartTeams()
        {
            if (CanStart) StartWithEveryone();
        }

        void StartWithEveryone()
        {
            CloseRoom();
            BuildSeats();
            HostStartMatch();
        }

        /// <summary>Host: nobody comes in any more, everybody who is there plays.</summary>
        void CloseRoom()
        {
            _lobbyOpen = false;
            _fromParty = true;
            if (discovery != null) discovery.StopAll();
            // phones that connected but never said hello can't play: let them go
            for (int i = _peers.Count - 1; i >= 0; i--)
            {
                if (_peers[i].ready) continue;
                try { _nm.DisconnectClient(_peers[i].id, "The game started without you."); } catch (Exception) { }
                _peers.RemoveAt(i);
            }
        }

        /// <summary>After a match: play again with the same people. Anyone can ask; the host starts it.</summary>
        public void RequestRematch()
        {
            if (!InMatch || match.MatchLive || match.Starting) return;
            if (IsHost)
            {
                HostStartMatch();
                return;
            }
            if (!_connected) return;
            var w = Begin(Op.Rematch);
            w.WriteValueSafe((byte)Skins.Mine);
            w.WriteValueSafe(PlayerProfile.LoadoutOf(Champions.Selected).Packed);
            SendAll(w);
        }

        IEnumerator StartWhenIdle(bool host, string address, bool teams, bool online)
        {
            EndSessionNow();
            // a previous session may still be shutting down
            float waited = 0f;
            while (_nm.ShutdownInProgress || _nm.IsListening)
            {
                if ((waited += Time.unscaledDeltaTime) > 3f) break;
                yield return null;
            }
            // browsers reach Relay over secure WebSockets, apps over UDP (see RelayConnect)
            if (_transport != null) _transport.UseWebSockets = online && RelayConnect.UseWebSockets;
            if (online)
            {
                // ask Unity Relay for a server (host) or find the host's server from the code (friend)
                IsOnline = true;
                GoingOnline = true;
                IsHost = host;
                Teams = teams && host;
                JoinCode = host ? null : address;
                JoinAddress = host ? null : address;
                Exception error = null;
                if (host)
                {
                    var task = RelayConnect.Host(teams ? MaxTeamPlayers - 1 : 1);
                    while (!task.IsCompleted) yield return null;
                    if (task.IsFaulted || task.IsCanceled) error = task.Exception ?? (Exception)new OperationCanceledException();
                    else
                    {
                        JoinCode = task.Result.code;
                        _transport.SetRelayServerData(task.Result.data);
                    }
                }
                else
                {
                    var task = RelayConnect.Join(address);
                    while (!task.IsCompleted) yield return null;
                    if (task.IsFaulted || task.IsCanceled) error = task.Exception ?? (Exception)new OperationCanceledException();
                    else _transport.SetRelayServerData(task.Result);
                }
                GoingOnline = false;
                if (error != null)
                {
                    _starting = null;
                    EndSessionNow();
                    Failed?.Invoke(RelayConnect.Describe(error, !host, address));
                    yield break;
                }
            }
            _starting = null;
            if (host) StartHost(teams);
            else StartClient(address);
        }

        void StartHost(bool teams)
        {
            IsHost = true;
            Teams = teams;
            if (!IsOnline) _transport.SetConnectionData("127.0.0.1", GamePort, "0.0.0.0");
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
            _hosting = true;
            _lobbyOpen = true;
            RegisterHandlers();
            Advertise();
            if (IsOnline) Debug.Log("[NetSession] Hosting " + (teams ? "2v2" : "1v1") + " online, join code " + JoinCode);
            else Debug.Log("[NetSession] Hosting " + (teams ? "2v2" : "1v1") + " on port " + GamePort + " (" + string.Join(", ", LanDiscovery.LocalAddresses()) + ")");
            if (teams) LobbyChanged?.Invoke();
            while (_pretendWaiting > 0 && InLobby)
            {
                _pretendWaiting--;
                SeatPretendFriend();
            }
        }

        void Advertise()
        {
            if (IsOnline) return; // online games are joined by code, not found on the Wi-Fi
            if (discovery != null && !discovery.Advertising)
                discovery.StartAdvertising(GamePort, DeviceName() + (Teams ? "  (2v2)" : ""));
        }

        void StartClient(string address)
        {
            IsHost = false;
            JoinAddress = address;
            if (!IsOnline)
            {
                PlayerPrefs.SetString(LastHostKey, address);
                _transport.SetConnectionData(address, GamePort);
            }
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
            Debug.Log("[NetSession] Joining " + (IsOnline ? "online game " + address : address + ":" + GamePort));
        }

        void EndSessionNow()
        {
            if (discovery != null) discovery.StopAll();
            UnhookGame();
            InMatch = InArena = PartyArena = false;
            Teams = false;
            IsOnline = GoingOnline = false;
            JoinCode = null;
            _hosting = _connected = _joining = _helloSent = _lobbyOpen = _fromParty = false;
            _party.Clear();
            _peers.Clear();
            _pretendWaiting = 0;
            _pretendRoom = false;
            _lobbyNames.Clear();
            _seats = new Seat[0];
            _seatOf.Clear();
            _shots.Clear();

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
                if (InArena && BrawlMatch.Now != null)
                {
                    // the Arena goes on without the other phone, and this one runs it
                    Debug.Log("[NetSession] Session ended, the Arena goes on: " + reason);
                    ArenaAlone();
                    EndSessionNow();
                    return;
                }
                EndSessionNow();
                if (wasInMatch && match != null) match.StopMatch();
                Debug.Log("[NetSession] Session ended: " + reason);
                if (failure) Failed?.Invoke(reason);
                else Ended?.Invoke(reason);
                return;
            }

            if (_joining && Time.unscaledTime - _joinStarted > (IsOnline ? Mathf.Max(joinTimeout, 20f) : joinTimeout))
                RequestEnd(CantReach(), true);

            if (!InMatch || !Connected) return;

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
                List<long> dead = null;
                foreach (var kv in _shots)
                    if (kv.Value == null) (dead ?? (dead = new List<long>())).Add(kv.Key);
                if (dead != null) foreach (long key in dead) _shots.Remove(key);
            }
        }

        string CantReach() => IsOnline
            ? "Couldn't connect to online game " + JoinAddress + ".\nCheck your internet, and that your friend is still hosting."
            : "Couldn't reach " + JoinAddress + ".\nAre both phones on the same Wi-Fi or hotspot?";

        /// <summary>The name the player chose; until then their device's name, so friends can tell who is who.</summary>
        static string MyName() => PlayerProfile.Name == PlayerProfile.DefaultName ? DeviceName() : PlayerProfile.Name;

        static string DeviceName()
        {
            if (WebPlatform.IsWeb) return BrowserName();
            string n = SystemInfo.deviceName;
            if (string.IsNullOrEmpty(n) || n == SystemInfo.unsupportedIdentifier || n.ToLowerInvariant().Contains("unknown"))
                n = SystemInfo.deviceModel;
            if (n.Length > 24) n = n.Substring(0, 24);
            return n;
        }

        /// <summary>A browser doesn't tell the device's name: "Android browser", "iPhone browser", "Mac browser"...</summary>
        static string BrowserName()
        {
            string os = SystemInfo.operatingSystem ?? "";
            string kind = os.StartsWith("Android") ? "Android" : os.StartsWith("iPad") ? "iPad" : os.StartsWith("iPhone") || os.StartsWith("iOS") ? "iPhone"
                : os.StartsWith("Mac") ? "Mac" : os.StartsWith("Windows") ? "Windows" : os.StartsWith("Linux") ? "Linux" : "Web";
            return kind + " browser";
        }

        int ReadyPeers()
        {
            int n = 0;
            foreach (var p in _peers) if (p.ready) n++;
            return n;
        }

        List<string> HostLobbyNames()
        {
            var names = new List<string> { MyName() };
            foreach (var p in _peers) if (p.ready) names.Add(p.name);
            return names;
        }

        /// <summary>One line per seat, for test logs.</summary>
        public string DebugSeats()
        {
            if (_seats.Length == 0) return "no seats";
            var parts = new List<string>();
            for (int i = 0; i < _seats.Length; i++)
            {
                var s = _seats[i];
                var f = s.fighter;
                parts.Add(i + (i == _mySeat ? "*" : "") + (s.color == 0 ? "B" : "R") + (s.bot ? "bot" : "") + ":" +
                          (f != null ? f.name + "/" + (f.Champion != null ? f.Champion.displayName : "-") + " hp" + f.Health.ToString("F0") +
                                       (f.isRemote ? " remote" : " local") : "none"));
            }
            return string.Join(" | ", parts);
        }

        // ================================================================== shared map <-> this phone

        // (Tell and Hear do it, see NetSession.Arena: there the map has several parts, and this phone sees each of them its own way)
        byte MyColor => _seats.Length > _mySeat ? _seats[_mySeat].color : (byte)(IsHost ? 0 : 1);
        bool Flipped => MyColor == 1;
        Fighter FighterOf(int seat) => seat >= 0 && seat < _seats.Length ? _seats[seat].fighter : null;
        byte SeatOf(Fighter f) => f != null && _seatOf.TryGetValue(f, out int s) ? (byte)s : NoSeat;
        static long ShotKey(int seat, int id) => ((long)seat << 32) | (uint)id;

        /// <summary>This phone plays the seat (its own player, or a bot on the host).</summary>
        bool Plays(Seat s) => IsHost ? s.bot || s.owner == _nm.LocalClientId : _seats.Length > _mySeat && s == _seats[_mySeat];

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
            if (!IsHost)
            {
                if (clientId == _nm.LocalClientId) MarkConnectedToHost();
                return;
            }
            if (clientId == _nm.LocalClientId) return;
            int max = Teams ? MaxTeamPlayers - 1 : 1;
            string refuse = InMatch || !_lobbyOpen ? "This game has already started." : _peers.Count >= max ? "This game is full." : null;
            if (refuse != null)
            {
                try { _nm.DisconnectClient(clientId, refuse); } catch (Exception) { }
                return;
            }
            _peers.Add(new Peer { id = clientId });
            if (_peers.Count >= max && discovery != null) discovery.StopAll();
            // the friend is in once their phone says hello (with the champion they picked)
            Debug.Log("[NetSession] Friend joined (client " + clientId + ", " + _peers.Count + "/" + max + ")");
        }

        void MarkConnectedToHost()
        {
            if (!_connected)
            {
                _joining = false;
                _connected = true;
                if (discovery != null) discovery.StopAll();
                Debug.Log("[NetSession] Connected to host " + JoinAddress);
            }
            if (_helloSent) return;
            _helloSent = true;
            var w = Begin(Op.Hello);
            w.WriteValueSafe((byte)Skins.Mine);
            w.WriteValueSafe(MyName());
            w.WriteValueSafe(PlayerProfile.Flag);
            w.WriteValueSafe(PlayerRank.Trophies);
            w.WriteValueSafe(PlayerProfile.LoadoutOf(Champions.Selected).Packed);
            w.WriteValueSafe(Build); // at the end: older games don't read it
            SendAll(w);
        }

        void OnClientDisconnected(ulong clientId)
        {
            if (IsHost)
            {
                if (clientId != _nm.LocalClientId) PeerLeft(clientId);
                return;
            }
            string reason = _nm != null ? _nm.DisconnectReason : null;
            if (!string.IsNullOrEmpty(reason)) RequestEnd(reason, !_connected || !InMatch);
            else if (InMatch) RequestEnd("Lost the connection to the host.", false);
            else if (_connected) RequestEnd("The host closed the game.", false);
            else RequestEnd(CantReach(), true);
        }

        void OnTransportFailure()
        {
            RequestEnd("Network error.", !InMatch);
        }

        /// <summary>Host: a joined phone left (or said bye).</summary>
        void PeerLeft(ulong clientId)
        {
            int index = _peers.FindIndex(p => p.id == clientId);
            if (index < 0) return;
            var peer = _peers[index];
            _peers.RemoveAt(index);
            Debug.Log("[NetSession] Client " + clientId + " left");

            if (!Teams)
            {
                RequestEnd("Your friend left the game.", false);
                return;
            }
            if (InArena) { ArenaLeft(peer); return; }
            if (InMatch)
            {
                // a bot plays their fighter from now on
                for (int i = 0; i < _seats.Length; i++)
                {
                    var s = _seats[i];
                    if (s.bot || s.owner != clientId) continue;
                    s.bot = true;
                    s.owner = _nm.LocalClientId;
                    match.TakeOverAsBot(s.fighter);
                    ShowSeatNotice(s.fighter, (peer.name.Length > 0 ? peer.name.ToUpperInvariant() : "A PLAYER") + " LEFT - BOT IN");
                    var w = Begin(Op.SeatToBot);
                    w.WriteValueSafe((byte)i);
                    SendAll(w);
                }
                return;
            }
            if (_lobbyOpen)
            {
                Advertise();
                BroadcastLobby();
            }
        }

        static void ShowSeatNotice(Fighter f, string text)
        {
            if (f == null || GameFeel.Instance == null) return;
            GameFeel.Instance.Popup(text, f.transform.position + Vector3.up * 2.6f, new Color(1f, 0.85f, 0.3f), 0.75f);
        }

        // ================================================================== a pretend friend, to test a party alone (debug panel)

        static readonly string[] PretendNames = { "Bot Mia", "Bot Luka", "Bot Zoe" }, PretendFlags = { "si", "jp", "br" };
        /// <summary>Far away from the ids the network gives to phones (it counts up from 0).</summary>
        const ulong PretendId = ulong.MaxValue - 100;
        int _pretendWaiting;
        bool _pretendRoom;

        public int PretendFriends => _peers.FindAll(p => p.pretend).Count;

        /// <summary>
        /// Somebody who isn't there comes into the party, as if they had typed the code. Without a room it opens one on this
        /// device first. In a match a bot plays their fighter. Null when it worked, otherwise why not.
        /// </summary>
        public string AddPretendFriend()
        {
            if (InMatch) return "Go back to the main screen first";
            if (_joining || (!IsHost && _connected)) return "You are in somebody else's party";
            if (_peers.Count + _pretendWaiting >= MaxTeamPlayers - 1) return "The party is full";
            if (InLobby) { SeatPretendFriend(); return null; }
            if (!GoingOnline && _pretendWaiting == 0)
            {
                if (WebPlatform.LanAvailable) Host(true);   // works without internet
                else HostOnline(true);
                _pretendRoom = true;
                if (InLobby) { SeatPretendFriend(); return null; }
            }
            _pretendWaiting++;  // the room is still being made
            return null;
        }

        /// <summary>The last pretend friend leaves. False when there is none.</summary>
        public bool RemovePretendFriend()
        {
            int index = _peers.FindLastIndex(p => p.pretend);
            if (index < 0 || InMatch) return false;
            _peers.RemoveAt(index);
            Debug.Log("[NetSession] Pretend friend left");
            // a room that was only made for them closes with the last one
            if (_pretendRoom && _peers.Count == 0)
            {
                Leave();
                LobbyChanged?.Invoke();
                return true;
            }
            Advertise();
            BroadcastLobby();
            return true;
        }

        void SeatPretendFriend()
        {
            int n = 0;
            while (_peers.Exists(p => p.id == PretendId + (ulong)n)) n++;
            var taken = new List<int> { Champions.Selected };
            foreach (var p in _peers) taken.Add(Skins.HeroIn(p.champion));
            var free = new List<int>();
            for (int i = 0; i < Champions.Count; i++) if (!taken.Contains(i)) free.Add(i);
            _peers.Add(new Peer
            {
                id = PretendId + (ulong)n, pretend = true, ready = true,
                name = PretendNames[n % PretendNames.Length], flag = PretendFlags[n % PretendFlags.Length],
                champion = Skins.ForBot(free.Count > 0 ? free[Random.Range(0, free.Count)] : 0),
                trophies = Mathf.Max(0, PlayerRank.Trophies + Random.Range(-40, 80)), level = Loadout.Pack(Random.Range(1, 5), Random.Range(0, 16), BoxBonuses.RandomCode()),
            });
            if (_peers.Count >= MaxTeamPlayers - 1 && discovery != null) discovery.StopAll();
            Debug.Log("[NetSession] Pretend friend joined (" + _peers.Count + "/" + (MaxTeamPlayers - 1) + ")");
            BroadcastLobby();
        }

        // ================================================================== 2v2 waiting room

        void BroadcastLobby()
        {
            if (!IsHost || !Teams) return;
            FillHostParty();
            int place = 0;
            foreach (var p in _peers)
            {
                if (!p.ready) continue;
                place++;
                if (p.pretend) continue;
                var w = Begin(Op.Lobby);
                w.WriteValueSafe((byte)_party.Count);
                foreach (var m in _party)
                {
                    w.WriteValueSafe(m.name);
                    w.WriteValueSafe((byte)m.champion);
                    w.WriteValueSafe(m.flag ?? "");
                }
                w.WriteValueSafe((byte)place);
                w.WriteValueSafe(PartyCrew || (_party.Count > 2 && !PartyArena));
                w.WriteValueSafe(PartyEvent && _party.Count == 2); // at the end: older builds don't read it
                w.WriteValueSafe(PartyArena);
                SendTo(w, p.id);
            }
            LobbyChanged?.Invoke();
        }

        /// <summary>Host: who plays which fighter. 2v2: the players are shuffled; bots fill the empty seats.</summary>
        void BuildSeats()
        {
            var humans = new List<Seat>
            {
                new Seat { owner = _nm.LocalClientId, champion = Skins.Mine, name = MyName(), flag = PlayerProfile.Flag, trophies = PlayerRank.Trophies, level = PlayerProfile.LoadoutOf(Champions.Selected).Packed }
            };
            foreach (var p in _peers)
                if (p.ready) humans.Add(new Seat { owner = p.pretend ? _nm.LocalClientId : p.id, bot = p.pretend, pretend = p.pretend, champion = p.champion, name = p.name, flag = p.flag, trophies = p.trophies, level = p.level });

            if (!Teams)
            {
                humans[0].color = 0;
                if (humans.Count > 1) humans[1].color = 1;
                _seats = humans.GetRange(0, Mathf.Min(2, humans.Count)).ToArray();
                return;
            }

            // two players are always one team (against two bots); three or four are shuffled
            if (humans.Count >= 3)
            {
                for (int i = humans.Count - 1; i > 0; i--)
                {
                    int j = Random.Range(0, i + 1);
                    var t = humans[i];
                    humans[i] = humans[j];
                    humans[j] = t;
                }
            }
            _seats = new Seat[MaxTeamPlayers];
            for (int i = 0; i < MaxTeamPlayers; i++)
            {
                var s = i < humans.Count ? humans[i] : new Seat { bot = true, owner = _nm.LocalClientId, name = "BOT" };
                s.color = (byte)(i < 2 ? 0 : 1);
                _seats[i] = s;
            }
            PickBotChampions();
        }

        void PickBotChampions()
        {
            for (int i = 0; i < _seats.Length; i++)
                if (_seats[i].bot && !_seats[i].pretend)
                {
                    _seats[i].level = Loadout.Pack(1, Random.Range(0, 16), BoxBonuses.RandomCode());
                    _seats[i].champion = Skins.ForBot(Champions.RandomForBot((i ^ 1) < _seats.Length ? Skins.HeroIn(_seats[i ^ 1].champion) : -1)); // not the same as the mate
                }
        }

        /// <summary>Which of this phone's fighters plays each seat: you, your teammate, the two opponents.</summary>
        void AssignFighters()
        {
            _seatOf.Clear();
            var court = match.court;
            var me = _seats[_mySeat];
            int foes = 0;
            for (int i = 0; i < _seats.Length; i++)
            {
                var s = _seats[i];
                if (i == _mySeat) s.fighter = player;
                else if (s.color == me.color) s.fighter = court != null ? court.ally : null;
                else s.fighter = foes++ == 0 ? enemy : court != null ? court.rival : null;
                if (s.fighter != null) _seatOf[s.fighter] = i;
            }
        }

        /// <summary>After MatchManager.StartMatch: champions, who is played here, bots, and 2v2 starting spots.</summary>
        void ConfigureFighters()
        {
            for (int i = 0; i < _seats.Length; i++)
            {
                var s = _seats[i];
                var f = s.fighter;
                if (f == null) continue;
                bool here = Plays(s);
                f.isRemote = !here;
                // every phone uses the host's list, so all of them agree on every champion (yours included)
                if (Champions.Count > 0)
                {
                    int look = Skins.HeroIn(s.champion) < Champions.Count ? s.champion : 0;
                    f.loadout = Loadout.Friendly(Loadout.SecondsIn(s.level), Loadout.BoxesIn(s.level));
                    f.SetChampion(look);
                    if (f == player) Champions.Selected = Skins.HeroIn(look);
                }
                if (f != player)
                {
                    bool bot = here && s.bot;
                    if (f.TryGetComponent<EnemyAI>(out var ai))
                    {
                        ai.enabled = bot;
                        if (bot)
                        {
                            ai.Meet(null, PlayerRank.BotSkill);
                            ai.ResetTimers();
                        }
                    }
                    f.extraWindup = 0f;
                }
                if (Teams) f.ResetForRound(Hear(SharedSpawn(i)));
            }
        }

        /// <summary>2v2 starting spot of a seat on the shared map (blue at the bottom).</summary>
        Vector3 SharedSpawn(int seat)
        {
            var arena = Arena.Instance;
            int slot = 0;
            for (int i = 0; i < seat; i++) if (_seats[i].color == _seats[seat].color) slot++;
            Vector3 bottom = (arena != null ? arena.ZoneCenter(Team.Player) : new Vector3(0f, 0f, -6f)) + Vector3.right * (slot == 0 ? -3f : 3f);
            return _seats[seat].color == 0 ? bottom : NetGame.Flip(bottom);
        }

        // ================================================================== match wiring

        /// <summary>Host: starts a match (the first one, or a rematch) on all phones.</summary>
        void HostStartMatch()
        {
            if (_seats.Length == 0) BuildSeats();
            else
            {
                // rematch: same seats, latest champions; bots may come back as someone else
                foreach (var s in _seats)
                {
                    if (s.bot) continue;
                    if (s.owner == _nm.LocalClientId)
                    {
                        s.champion = Skins.Mine;
                        s.level = PlayerProfile.LoadoutOf(Champions.Selected).Packed;
                    }
                    else foreach (var p in _peers) if (p.id == s.owner) { s.champion = p.champion; s.level = p.level; }
                }
                PickBotChampions();
            }
            _netMatch++;
            _shots.Clear();
            for (int i = 0; i < _seats.Length; i++)
                if (!_seats[i].bot && _seats[i].owner == _nm.LocalClientId) _mySeat = i;

            var stages = Arena.Instance != null ? Arena.Instance.GetComponent<StageSelector>() : null;
            byte stage = (byte)(stages != null ? stages.BeginMatch(Teams) : 0);
            // everyone sees the host's version of the loading screen: they don't all take the same time
            byte version = (byte)(match.intro != null ? match.intro.Decide() : 'A');
            for (int i = 0; i < _seats.Length; i++)
            {
                var s = _seats[i];
                if (s.bot || s.owner == _nm.LocalClientId) continue;
                var w = Begin(Op.MatchStart);
                w.WriteValueSafe(_netMatch);
                w.WriteValueSafe(stage);
                w.WriteValueSafe(version);
                w.WriteValueSafe(Teams);
                w.WriteValueSafe((byte)i);
                w.WriteValueSafe((byte)_seats.Length);
                foreach (var seat in _seats)
                {
                    w.WriteValueSafe(seat.color);
                    w.WriteValueSafe(seat.bot);
                    w.WriteValueSafe((byte)seat.champion);
                    w.WriteValueSafe(seat.name ?? "");
                    w.WriteValueSafe(seat.flag ?? "");
                    w.WriteValueSafe(seat.trophies);
                    w.WriteValueSafe(seat.level);
                }
                SendTo(w, s.owner);
            }
            BeginLocalMatch(MatchMode.Host);
        }

        void BeginLocalMatch(MatchMode mode)
        {
            AssignFighters();
            HookGame();
            var foe = FighterOf(FirstFoeSeat());
            int foeChampion = foe != null ? _seats[SeatOf(foe)].champion : -1;
            match.StartMatch(mode, foeChampion, Teams);
            ConfigureFighters();
            Debug.Log("[NetSession] Match " + _netMatch + " (" + (Teams ? "2v2" : "1v1") + "): " + DebugSeats());
        }

        int FirstFoeSeat()
        {
            for (int i = 0; i < _seats.Length; i++) if (_seats[i].fighter == enemy) return i;
            return NoSeat;
        }

        void HookGame()
        {
            if (InMatch) return;
            InMatch = true;
            var court = match.court;
            foreach (var f in new[] { player, enemy, court != null ? court.ally : null, court != null ? court.rival : null }) Hook(f);
            match.FighterRespawned += OnFighterRespawned;
            _unhook.Add(() => match.FighterRespawned -= OnFighterRespawned);
            if (IsHost)
            {
                Hook(director);
                match.MatchEnded += OnMatchEnded;
                _unhook.Add(() => match.MatchEnded -= OnMatchEnded);
            }
            MatchBegan?.Invoke();
        }

        /// <summary>From now on the others hear about every throw and shot of this fighter, if this phone plays it.</summary>
        void Hook(Fighter fighter)
        {
            if (fighter == null) return;
            Action<Vector3> started = dir => OnThrowStarted(fighter, dir);
            Action<Projectile, ShotSpec> fired = (p, spec) => OnProjectileFired(fighter, p, spec);
            Action<Projectile> ended = p => OnShotEnded(fighter, p);
            fighter.ThrowStarted += started;
            fighter.ProjectileFired += fired;
            fighter.ShotEnded += ended;
            _unhook.Add(() =>
            {
                fighter.ThrowStarted -= started;
                fighter.ProjectileFired -= fired;
                fighter.ShotEnded -= ended;
            });
        }

        /// <summary>Host: the others hear about every trap and box this one lets fall.</summary>
        void Hook(ArenaDirector from)
        {
            if (from == null) return;
            from.TrapSpawned += OnTrapSpawned;
            from.BoxSpawned += OnBoxSpawned;
            _unhook.Add(() =>
            {
                from.TrapSpawned -= OnTrapSpawned;
                from.BoxSpawned -= OnBoxSpawned;
            });
        }

        void UnhookGame()
        {
            foreach (var undo in _unhook)
            {
                try { undo(); } catch (Exception) { }
            }
            _unhook.Clear();
        }

        // ---- things the fighters this phone plays did, sent to the others (in shared-map coordinates)

        void OnThrowStarted(Fighter f, Vector3 dir)
        {
            byte seat = SeatOf(f);
            if (f.isRemote || seat == NoSeat) return;
            var w = Begin(Op.ThrowStart);
            w.WriteValueSafe(seat);
            w.WriteValueSafe(TellWay(dir, f));
            SendAll(w);
        }

        void OnProjectileFired(Fighter f, Projectile p, ShotSpec spec)
        {
            byte seat = SeatOf(f);
            if (f.isRemote || seat == NoSeat) return;
            _shots[ShotKey(seat, p.NetId)] = p;
            var at = Around(spec.origin, false);
            var w = Begin(Op.Shot);
            w.WriteValueSafe(seat);
            w.WriteValueSafe(p.NetId);
            w.WriteValueSafe(spec.slot);
            w.WriteValueSafe(Tell(at, spec.origin));
            w.WriteValueSafe(Turn(spec.direction, -at.turns));
            w.WriteValueSafe(Tell(at, spec.target));
            w.WriteValueSafe(spec.speed);
            w.WriteValueSafe(spec.range);
            w.WriteValueSafe(spec.damage);
            w.WriteValueSafe(spec.power);
            w.WriteValueSafe(spec.volleyStart);
            w.WriteValueSafe(spec.marksGround);
            w.WriteValueSafe(spec.ulti);
            SendAll(w);
        }

        void OnShotEnded(Fighter f, Projectile p)
        {
            byte seat = SeatOf(f);
            if (f.isRemote || seat == NoSeat) return;
            var w = Begin(Op.ShotEnd);
            w.WriteValueSafe(seat);
            w.WriteValueSafe(p.NetId);
            w.WriteValueSafe(Tell(p.transform.position));
            SendAll(w);
            _shots.Remove(ShotKey(seat, p.NetId));
        }

        void OnFighterRespawned(Fighter f, Vector3 position)
        {
            byte seat = SeatOf(f);
            if (f.isRemote || seat == NoSeat) return;
            _seats[seat].champion = f.Look;
            var w = Begin(Op.Respawn);
            w.WriteValueSafe(seat);
            w.WriteValueSafe(Tell(position));
            w.WriteValueSafe((byte)f.Look);
            w.WriteValueSafe((byte)f.loadout.Seconds);
            w.WriteValueSafe((byte)f.loadout.boxes);
            SendAll(w);
        }

        /// <summary>
        /// A fighter this phone plays took damage: a projectile hit (shotId) or a burn tick (light, shotId 0).
        /// Projectile hits are sent before they are applied, burns after; either way with the health that results.
        /// </summary>
        public void OnLocalHit(Fighter attacker, int shotId, Fighter victim, float damage, Vector3 direction, float healthAfter, bool light, bool ulti = false)
        {
            byte seat = SeatOf(victim);
            if (victim == null || victim.isRemote || seat == NoSeat) return;
            var w = Begin(Op.Hit);
            w.WriteValueSafe(seat);
            w.WriteValueSafe(SeatOf(attacker));
            w.WriteValueSafe(shotId);
            w.WriteValueSafe(damage);
            w.WriteValueSafe(TellWay(direction, victim));
            w.WriteValueSafe(healthAfter);
            w.WriteValueSafe((byte)((light ? 1 : 0) | (ulti ? 2 : 0)));
            SendAll(w);
        }

        /// <summary>A projectile of a fighter this phone plays hit a box: the host decides what that does.</summary>
        public void OnLocalShotHitBox(Fighter attacker, BonusBox box, float damage)
        {
            if (IsHost)
            {
                HostDamageBox(box, damage, SeatOf(attacker));
                return;
            }
            var w = Begin(Op.BoxHit);
            w.WriteValueSafe(box.NetId);
            w.WriteValueSafe(damage);
            w.WriteValueSafe(SeatOf(attacker));
            SendAll(w);
        }

        /// <summary>A shot of a fighter this phone plays hit somebody who was sent out ('shot' 0 = a black hole).</summary>
        public void OnLocalGuardHit(Fighter owner, int id, Fighter by, int shot, float damage)
        {
            byte seat = SeatOf(owner), thrower = SeatOf(by);
            if (seat == NoSeat || thrower == NoSeat) return;
            var w = Begin(Op.GuardHit);
            w.WriteValueSafe(seat);
            w.WriteValueSafe(id);
            w.WriteValueSafe(thrower);
            w.WriteValueSafe(shot);
            w.WriteValueSafe(damage);
            SendAll(w);
        }

        /// <summary>The number of a trap that a fighter threw with this shot (below 0, so it never meets one of the arena's).</summary>
        public int ThrownTrapId(Fighter owner, int shot) => -((SeatOf(owner) + 1) * 100000 + shot);

        /// <summary>A fighter this phone plays stepped on a trap.</summary>
        public void OnLocalTrapTriggered(Trap trap, Fighter victim)
        {
            byte seat = SeatOf(victim);
            if (seat == NoSeat) return;
            var w = Begin(Op.TrapHit);
            w.WriteValueSafe(seat);
            w.WriteValueSafe(trap.NetId);
            SendAll(w);
        }

        /// <summary>A box landed on a fighter this phone plays.</summary>
        public void OnLocalBoxCrush(BonusBox box, Fighter victim)
        {
            byte seat = SeatOf(victim);
            if (seat == NoSeat) return;
            var w = Begin(Op.BoxCrush);
            w.WriteValueSafe(seat);
            w.WriteValueSafe(box.crushStun);
            SendAll(w);
        }

        /// <summary>A fighter this phone plays was frozen in a block of ice.</summary>
        public void OnLocalFreeze(Fighter victim, float seconds)
        {
            byte seat = SeatOf(victim);
            if (seat == NoSeat) return;
            var w = Begin(Op.Frozen);
            w.WriteValueSafe(seat);
            w.WriteValueSafe(seconds);
            SendAll(w);
        }

        /// <summary>Quick chat from a fighter this phone plays (its player, or a bot on the host).</summary>
        public void SendChat(Fighter from, byte kind, byte index)
        {
            byte seat = SeatOf(from);
            if (!InMatch || from == null || from.isRemote || seat == NoSeat) return;
            var w = Begin(Op.Chat);
            w.WriteValueSafe(seat);
            w.WriteValueSafe(kind);
            w.WriteValueSafe(index);
            SendAll(w);
        }

        // ---- host only

        void OnTrapSpawned(Trap trap)
        {
            var at = Around(trap.transform.position, false);
            var w = Begin(Op.TrapSpawn);
            w.WriteValueSafe(trap.NetId);
            w.WriteValueSafe(Tell(at, trap.transform.position));
            w.WriteValueSafe(ColorOf(trap.Island, at));
            SendAll(w);
        }

        void OnBoxSpawned(BonusBox box)
        {
            var at = Around(box.transform.position, false);
            var w = Begin(Op.BoxSpawn);
            w.WriteValueSafe(box.NetId);
            w.WriteValueSafe(Tell(at, box.transform.position));
            w.WriteValueSafe((byte)box.Type);
            w.WriteValueSafe(ColorOf(box.Island, at));
            w.WriteValueSafe(box.transform.eulerAngles.y - 90f * at.turns);
            SendAll(w);
        }

        /// <summary>Joined phone, 1v1: give up. The host ends the match and tells everyone.</summary>
        public void SendSurrender()
        {
            if (!InMatch || IsHost || Teams) return;
            SendAll(Begin(Op.Surrender));
        }

        void OnMatchEnded(bool hostWon, int hostScore, int otherScore)
        {
            bool hostBlue = MyColor == 0;
            var w = Begin(Op.MatchEnd);
            w.WriteValueSafe((byte)(hostBlue ? hostScore : otherScore));
            w.WriteValueSafe((byte)(hostBlue ? otherScore : hostScore));
            w.WriteValueSafe(hostBlue == hostWon);
            SendAll(w);
        }

        void HostDamageBox(BonusBox box, float damage, byte breakerSeat)
        {
            float before = box.Health;
            bool broken = box.ApplyDamage(damage);
            float removed = before - box.Health;
            var at = Around(box.transform.position, false);
            var w = Begin(Op.BoxState);
            w.WriteValueSafe(box.NetId);
            w.WriteValueSafe(box.Health);
            w.WriteValueSafe(broken);
            w.WriteValueSafe(breakerSeat);
            w.WriteValueSafe((byte)box.Type);
            w.WriteValueSafe(ColorOf(box.Island, at));
            w.WriteValueSafe(Tell(at, box.transform.position));
            SendAll(w);
            box.HealFor(FighterOf(breakerSeat), removed);
            if (broken) box.Break(FighterOf(breakerSeat) ?? player);
        }

        // ================================================================== sending

        void SendSnapshot()
        {
            var w = new FastBufferWriter(64, Allocator.Temp, 1024);
            w.WriteValueSafe(_netMatch);
            byte count = 0;
            foreach (var s in _seats) if (s.fighter != null && Plays(s)) count++;
            w.WriteValueSafe(count);
            for (int i = 0; i < _seats.Length; i++)
            {
                var s = _seats[i];
                var f = s.fighter;
                if (f == null || !Plays(s)) continue;
                var at = Around(f.transform.position, false);
                w.WriteValueSafe((byte)i);
                w.WriteValueSafe(Tell(at, f.transform.position));
                w.WriteValueSafe(f.transform.eulerAngles.y - 90f * at.turns);
                w.WriteValueSafe(Turn(f.Velocity, -at.turns));
                w.WriteValueSafe(f.Health);
                w.WriteValueSafe(f.Ammo);
            }
            SendAll(w, StateChannel, NetworkDelivery.UnreliableSequenced);
        }

        static FastBufferWriter Begin(Op op)
        {
            var w = new FastBufferWriter(96, Allocator.Temp, 1024);
            w.WriteValueSafe((byte)op);
            return w;
        }

        /// <summary>Joined phone: to the host. Host: to every joined phone (but 'except').</summary>
        void SendAll(FastBufferWriter w, string channel = EventsChannel, NetworkDelivery delivery = NetworkDelivery.ReliableSequenced,
                     ulong except = ulong.MaxValue)
        {
            try
            {
                if (_nm == null || !_nm.IsListening || _nm.CustomMessagingManager == null) return;
                if (!IsHost)
                {
                    if (_connected) _nm.CustomMessagingManager.SendNamedMessage(channel, NetworkManager.ServerClientId, w, delivery);
                    return;
                }
                _targets.Clear();
                foreach (var p in _peers) if (p.id != except && !p.pretend) _targets.Add(p.id);
                if (_targets.Count > 0) _nm.CustomMessagingManager.SendNamedMessage(channel, _targets, w, delivery);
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

        void SendTo(FastBufferWriter w, ulong clientId)
        {
            try
            {
                if (_nm != null && _nm.IsListening && _nm.CustomMessagingManager != null)
                    _nm.CustomMessagingManager.SendNamedMessage(EventsChannel, clientId, w, NetworkDelivery.ReliableSequenced);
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

        /// <summary>Host: passes a joined phone's message on to the other joined phones, unchanged.</summary>
        void Relay(byte[] raw, ulong from, string channel, NetworkDelivery delivery)
        {
            if (raw == null || raw.Length == 0) return;
            var w = new FastBufferWriter(raw.Length, Allocator.Temp);
            w.WriteBytesSafe(raw);
            SendAll(w, channel, delivery, from);
        }

        static byte[] Remaining(FastBufferReader r)
        {
            int start = r.Position;
            int length = r.Length - start;
            if (length <= 0) return null;
            var raw = new byte[length];
            r.ReadBytesSafe(ref raw, length);
            r.Seek(start);
            return raw;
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

        bool FromKnownPhone(ulong sender)
        {
            if (IsHost) return _peers.Exists(p => p.id == sender);
            if (sender != NetworkManager.ServerClientId) return false;
            MarkConnectedToHost();
            return true;
        }

        void OnStateMessage(ulong sender, FastBufferReader r)
        {
            if (!FromKnownPhone(sender) || !InMatch) return;
            try
            {
                byte[] raw = IsHost && _peers.Count > 1 ? Remaining(r) : null;
                r.ReadValueSafe(out byte netMatch);
                r.ReadValueSafe(out byte count);
                for (int n = 0; n < count; n++)
                {
                    r.ReadValueSafe(out byte seat);
                    r.ReadValueSafe(out Vector3 position);
                    r.ReadValueSafe(out float yaw);
                    r.ReadValueSafe(out Vector3 velocity);
                    r.ReadValueSafe(out float health);
                    r.ReadValueSafe(out float ammo);
                    if (netMatch != _netMatch) continue; // from the previous match
                    var f = FighterOf(seat);
                    var at = Around(position, true);
                    position = Hear(at, position);
                    if (f == null || !f.isRemote || !f.IsAlive || Elsewhere(f, position)) continue; // we play it, or it is down
                    f.SetRemoteState(position, yaw + 90f * at.turns, Turn(velocity, at.turns));
                    f.SetNetworkHealth(health);
                    f.SetNetworkAmmo(ammo);
                }
                if (raw != null && netMatch == _netMatch) Relay(raw, sender, StateChannel, NetworkDelivery.Unreliable);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[NetSession] Bad state message: " + e.Message);
            }
        }

        void OnEventMessage(ulong sender, FastBufferReader r)
        {
            if (!FromKnownPhone(sender)) return;
            try
            {
                byte[] raw = IsHost && _peers.Count > 1 ? Remaining(r) : null;
                r.ReadValueSafe(out byte op);
                Handle((Op)op, r, sender);
                if (raw != null && (PassedOn((Op)op) || ((Op)op == Op.Arena && raw.Length > 1 && PassedOn((ArenaWord)raw[1])))) Relay(raw, sender, EventsChannel, NetworkDelivery.ReliableSequenced);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
        }

        /// <summary>Messages about a fighter that every phone needs, so the host passes them on.</summary>
        static bool PassedOn(Op op) =>
            op == Op.ThrowStart || op == Op.Shot || op == Op.ShotEnd || op == Op.Hit || op == Op.Respawn || op == Op.TrapHit || op == Op.Chat || op == Op.BoxCrush || op == Op.Frozen ||
            op == Op.GuardHit || op == Op.Blocked || op == Op.Pricked || op == Op.Rose;

        void Handle(Op op, FastBufferReader r, ulong sender)
        {
            switch (op)
            {
                case Op.Hello:
                {
                    r.ReadValueSafe(out byte champion);
                    string name = "";
                    if (r.Position < r.Length) r.ReadValueSafe(out name);
                    string flag = "";
                    int trophies = 0;
                    ushort level = 1;
                    if (r.Position < r.Length)
                    {
                        r.ReadValueSafe(out flag);
                        r.ReadValueSafe(out trophies);
                        r.ReadValueSafe(out level);
                    }
                    byte build = 1;
                    if (r.Position < r.Length) r.ReadValueSafe(out build);
                    if (!IsHost) return;
                    var peer = _peers.Find(p => p.id == sender);
                    if (peer == null) return;
                    peer.ready = true;
                    peer.champion = champion;
                    peer.flag = flag;
                    peer.trophies = trophies;
                    peer.level = level;
                    peer.build = build;
                    peer.name = string.IsNullOrEmpty(name) ? "PLAYER " + (_peers.IndexOf(peer) + 2) : name;
                    if (!Teams)
                    {
                        if (!InMatch)
                        {
                            _lobbyOpen = false;
                            BuildSeats();
                            HostStartMatch();
                        }
                    }
                    else if (!InMatch) BroadcastLobby();
                    return;
                }
                case Op.Lobby:
                {
                    r.ReadValueSafe(out byte count);
                    _lobbyNames.Clear();
                    _party.Clear();
                    for (int i = 0; i < count; i++)
                    {
                        r.ReadValueSafe(out string name);
                        r.ReadValueSafe(out byte champion);
                        r.ReadValueSafe(out string flag);
                        _lobbyNames.Add(name);
                        _party.Add(new PartyMember { name = name, flag = flag, champion = champion, host = i == 0 });
                    }
                    r.ReadValueSafe(out byte place);
                    r.ReadValueSafe(out bool crew);
                    bool special = false, arena = false;
                    if (r.Position < r.Length) r.ReadValueSafe(out special);
                    if (r.Position < r.Length) r.ReadValueSafe(out arena);
                    if (place < _party.Count)
                    {
                        var me = _party[place];
                        me.you = true;
                        _party[place] = me;
                    }
                    if (IsHost || InMatch) return;
                    PartyCrew = crew;
                    PartyEvent = special;
                    PartyArena = arena;
                    Teams = true;
                    _fromParty = true;
                    LobbyChanged?.Invoke();
                    return;
                }
                case Op.Hero:
                {
                    r.ReadValueSafe(out byte champion);
                    r.ReadValueSafe(out ushort level);
                    var peer = IsHost ? _peers.Find(p => p.id == sender) : null;
                    if (peer == null) return;
                    peer.champion = champion;
                    peer.level = level;
                    if (InLobby) BroadcastLobby();
                    return;
                }
                case Op.ToParty:
                {
                    if (!IsHost && InMatch) BackToParty();
                    return;
                }
                case Op.MatchStart:
                {
                    r.ReadValueSafe(out byte netMatch);
                    r.ReadValueSafe(out byte stage);
                    r.ReadValueSafe(out byte version);
                    r.ReadValueSafe(out bool teams);
                    r.ReadValueSafe(out byte mySeat);
                    r.ReadValueSafe(out byte seatCount);
                    var seats = new Seat[seatCount];
                    for (int i = 0; i < seatCount; i++)
                    {
                        var s = new Seat();
                        r.ReadValueSafe(out s.color);
                        r.ReadValueSafe(out s.bot);
                        r.ReadValueSafe(out byte champion);
                        r.ReadValueSafe(out s.name);
                        r.ReadValueSafe(out s.flag);
                        r.ReadValueSafe(out s.trophies);
                        r.ReadValueSafe(out s.level);
                        s.champion = champion;
                        seats[i] = s;
                    }
                    if (IsHost || mySeat >= seatCount) return;
                    _netMatch = netMatch;
                    Teams = teams;
                    _seats = seats;
                    _mySeat = mySeat;
                    _shots.Clear();
                    var stages = Arena.Instance != null ? Arena.Instance.GetComponent<StageSelector>() : null;
                    if (stages != null) stages.Apply(stage);
                    if (match.intro != null) match.intro.Decide((char)version);
                    BeginLocalMatch(MatchMode.Client);
                    return;
                }
                case Op.MatchEnd:
                {
                    r.ReadValueSafe(out byte blueScore);
                    r.ReadValueSafe(out byte redScore);
                    r.ReadValueSafe(out bool blueWon);
                    if (IsHost) return;
                    bool blue = MyColor == 0;
                    match.ApplyRemoteMatchEnd(blue == blueWon, blue ? blueScore : redScore, blue ? redScore : blueScore);
                    return;
                }
                case Op.Surrender:
                {
                    if (IsHost && InMatch && !Teams) match.FriendGaveUp();
                    return;
                }
                case Op.Rematch:
                {
                    r.ReadValueSafe(out byte champion);
                    if (!IsHost) return;
                    var peer = _peers.Find(p => p.id == sender);
                    if (peer != null)
                    {
                        peer.champion = champion;
                        if (r.Position < r.Length) r.ReadValueSafe(out peer.level);
                    }
                    if (InMatch && !match.MatchLive && !match.Starting) HostStartMatch();
                    return;
                }
                case Op.ThrowStart:
                {
                    r.ReadValueSafe(out byte seat);
                    r.ReadValueSafe(out Vector3 dir);
                    var f = FighterOf(seat);
                    if (!InMatch || f == null || !f.isRemote) return;
                    Vector3 d = HearWay(dir, f);
                    // (how long the direction is says what comes: 1 = a throw, 2 = the ulti, 3 = a throw with three at once)
                    float says = dir.magnitude;
                    bool ulti = says > 1.5f && says < 2.5f;
                    f.ToldThree(says > 2.5f);
                    f.PlayRemoteThrowStart(d);
                    var telegraph = f.team == Team.Enemy ? TelegraphOf(f) : null;
                    if (telegraph != null && !f.Lobs(ulti) && !f.Charges && !(ulti && f.SecondUlti))
                    {
                        telegraph.SetFan(f, ulti);
                        telegraph.Flash(f.transform, d, f.Reach(f.range), Mathf.Max(0.15f, f.windup + 0.08f));
                    }
                    return;
                }
                case Op.Shot:
                {
                    var spec = new ShotSpec();
                    r.ReadValueSafe(out byte seat);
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
                    r.ReadValueSafe(out spec.marksGround);
                    r.ReadValueSafe(out spec.ulti);
                    var f = FighterOf(seat);
                    if (!InMatch || f == null || !f.isRemote) return;
                    var at = Around(spec.origin, true);
                    spec.origin = Hear(at, spec.origin);
                    spec.direction = Turn(spec.direction, at.turns);
                    spec.target = Hear(at, spec.target);
                    var shot = f.SpawnRemoteShot(spec, id, LatencyCompensation(seat));
                    if (shot != null) _shots[ShotKey(seat, id)] = shot;
                    return;
                }
                case Op.ShotEnd:
                {
                    r.ReadValueSafe(out byte seat);
                    r.ReadValueSafe(out int id);
                    r.ReadValueSafe(out Vector3 position);
                    long key = ShotKey(seat, id);
                    if (_shots.TryGetValue(key, out Projectile shot) && shot != null) shot.EndFromNetwork(Hear(position));
                    _shots.Remove(key);
                    return;
                }
                case Op.Hit:
                {
                    // a fighter another phone plays took damage (that phone decided)
                    r.ReadValueSafe(out byte victimSeat);
                    r.ReadValueSafe(out byte attackerSeat);
                    r.ReadValueSafe(out int id);
                    r.ReadValueSafe(out float damage);
                    r.ReadValueSafe(out Vector3 dir);
                    r.ReadValueSafe(out float healthAfter);
                    r.ReadValueSafe(out byte how);
                    bool light = (how & 1) != 0;
                    var victim = FighterOf(victimSeat);
                    if (!InMatch || victim == null || !victim.isRemote) return;
                    var attacker = FighterOf(attackerSeat);
                    Vector3 d = HearWay(dir, victim);
                    victim.HurtByGround = light && attacker == null;
                    if (!light && attacker != null) victim.lastHitBy = attacker;    // whoever gets the K.O. in the Arena mode
                    victim.ApplyNetworkHit(damage, d, healthAfter, light);
                    if (!light && attacker != null) attacker.LandedHit(damage, (how & 2) != 0); // our hit landed: it fills our ulti
                    if (light)
                    {
                        if (GameFeel.Instance == null) return;
                        if (attacker == null && BrawlGas.At(victim.transform.position)) GameFeel.Instance.PlayPoison(victim, damage);
                        else GameFeel.Instance.PlayBurn(victim, damage);
                        return;
                    }
                    if (_shots.TryGetValue(ShotKey(attackerSeat, id), out Projectile shot) && shot != null) shot.ConfirmHit(victim, damage);
                    else if (GameFeel.Instance != null) GameFeel.Instance.PlayHit(victim, attacker, victim.transform.position + Vector3.up, d, damage);
                    return;
                }
                case Op.GuardHit:
                {
                    r.ReadValueSafe(out byte seat);
                    r.ReadValueSafe(out int id);
                    r.ReadValueSafe(out byte throwerSeat);
                    r.ReadValueSafe(out int shotId);
                    r.ReadValueSafe(out float damage);
                    var by = FighterOf(throwerSeat);
                    if (!InMatch || by == null || !by.isRemote) return;
                    if (_shots.TryGetValue(ShotKey(seat, id), out Projectile guard) && guard != null) guard.GuardStruck(damage, by, guard.transform.position);
                    if (shotId != 0 && _shots.TryGetValue(ShotKey(throwerSeat, shotId), out Projectile thrown) && thrown != null) thrown.StopAtGuard();
                    return;
                }
                case Op.Respawn:
                {
                    r.ReadValueSafe(out byte seat);
                    r.ReadValueSafe(out Vector3 position);
                    r.ReadValueSafe(out byte champion);
                    byte picks = 0, boxes = 0;
                    if (r.Position < r.Length) r.ReadValueSafe(out picks);
                    if (r.Position < r.Length) r.ReadValueSafe(out boxes);
                    var f = FighterOf(seat);
                    if (!InMatch || f == null || !f.isRemote) return;
                    _seats[seat].champion = champion;
                    if (IsHost)
                    {
                        var peer = _peers.Find(p => p.id == sender);
                        if (peer != null) peer.champion = champion;
                    }
                    match.ApplyRemoteRespawn(f, Hear(position), champion, picks, boxes);
                    return;
                }
                case Op.TrapSpawn:
                {
                    r.ReadValueSafe(out int id);
                    r.ReadValueSafe(out Vector3 position);
                    r.ReadValueSafe(out byte color);
                    if (IsHost || !InMatch || director == null) return;
                    var at = Around(position, true);
                    position = Hear(at, position);
                    if (InArena) { if (BrawlMatch.Now != null) BrawlMatch.Now.DirectorAt(position).PutTrap(SideOf(color, at), position, id); }
                    else director.CreateTrap(SideOf(color, at), position, id);
                    return;
                }
                case Op.TrapHit:
                {
                    r.ReadValueSafe(out byte seat);
                    r.ReadValueSafe(out int id);
                    var f = FighterOf(seat);
                    if (!InMatch || f == null || !f.isRemote) return;
                    Trap trap = null;
                    foreach (var t in Trap.All) if (t.NetId == id) { trap = t; break; }
                    float stun = trap != null ? trap.stunDuration : (director != null && director.trapPrefab != null ? director.trapPrefab.stunDuration : 2f);
                    f.Stun(stun);
                    if (GameFeel.Instance != null) GameFeel.Instance.PlayTrap(f, trap != null ? trap.transform.position : f.transform.position, trap != null ? trap.kind : HazardKind.Spikes);
                    if (trap != null) trap.Spring(f);
                    return;
                }
                case Op.BoxCrush:
                {
                    r.ReadValueSafe(out byte seat);
                    r.ReadValueSafe(out float stun);
                    var f = FighterOf(seat);
                    if (!InMatch || f == null || !f.isRemote) return;
                    f.Stun(stun, false);
                    if (GameFeel.Instance != null) GameFeel.Instance.PlayCrush(f, f.transform.position);
                    return;
                }
                case Op.Frozen:
                {
                    r.ReadValueSafe(out byte seat);
                    r.ReadValueSafe(out float seconds);
                    var f = FighterOf(seat);
                    if (InMatch && f != null && f.isRemote) f.Freeze(seconds);
                    return;
                }
                case Op.BoxSpawn:
                {
                    r.ReadValueSafe(out int id);
                    r.ReadValueSafe(out Vector3 position);
                    r.ReadValueSafe(out byte type);
                    r.ReadValueSafe(out byte color);
                    r.ReadValueSafe(out float yaw);
                    if (IsHost || !InMatch || director == null) return;
                    var at = Around(position, true);
                    position = Hear(at, position);
                    var from = InArena && BrawlMatch.Now != null ? BrawlMatch.Now.DirectorAt(position) : director;
                    from.CreateBox(SideOf(color, at), position, (BonusType)type, id, yaw + 90f * at.turns);
                    return;
                }
                case Op.Arena:
                {
                    r.ReadValueSafe(out byte word);
                    HearArena((ArenaWord)word, r);
                    return;
                }
                case Op.Blocked:
                {
                    r.ReadValueSafe(out byte seat);
                    r.ReadValueSafe(out byte attackerSeat);
                    r.ReadValueSafe(out int id);
                    var f = FighterOf(seat);
                    if (!InMatch || f == null || !f.isRemote) return;
                    f.PopBubble();
                    if (id != 0 && _shots.TryGetValue(ShotKey(attackerSeat, id), out Projectile shot) && shot != null) shot.StopAtGuard();
                    return;
                }
                case Op.Pricked:
                {
                    r.ReadValueSafe(out byte seat);
                    r.ReadValueSafe(out float amount);
                    var f = FighterOf(seat);
                    if (InMatch && f != null && !f.isRemote) f.Prick(amount);
                    return;
                }
                case Op.Rose:
                {
                    r.ReadValueSafe(out byte seat);
                    var f = FighterOf(seat);
                    if (InMatch && f != null && f.isRemote) f.RiseFromNetwork();
                    return;
                }
                case Op.BoxHit:
                {
                    r.ReadValueSafe(out int id);
                    r.ReadValueSafe(out float damage);
                    r.ReadValueSafe(out byte attackerSeat);
                    if (!IsHost || !InMatch) return;
                    var hit = BonusBox.Find(id);
                    if (hit != null) HostDamageBox(hit, damage, attackerSeat);
                    return;
                }
                case Op.BoxState:
                {
                    r.ReadValueSafe(out int id);
                    r.ReadValueSafe(out float health);
                    r.ReadValueSafe(out bool broken);
                    r.ReadValueSafe(out byte breakerSeat);
                    r.ReadValueSafe(out byte type);
                    r.ReadValueSafe(out byte color);
                    r.ReadValueSafe(out Vector3 position);
                    if (IsHost || !InMatch) return;
                    var box = BonusBox.Find(id);
                    Fighter breaker = FighterOf(breakerSeat) ?? enemy;
                    if (box != null) box.HealFor(FighterOf(breakerSeat), box.Health - Mathf.Max(0f, health));
                    if (!broken) { if (box != null) box.SetHealth(health); }
                    else if (box != null) box.Break(breaker);
                    else BonusBox.Resolve(breaker, SideOf(color, Around(position, true)), (BonusType)type, Hear(position));
                    return;
                }
                case Op.SeatToBot:
                {
                    r.ReadValueSafe(out byte seat);
                    if (IsHost || seat >= _seats.Length) return;
                    _seats[seat].bot = true;
                    string who = _seats[seat].name;
                    ShowSeatNotice(_seats[seat].fighter, (string.IsNullOrEmpty(who) ? "A PLAYER" : who.ToUpperInvariant()) + " LEFT - BOT IN");
                    return;
                }
                case Op.Chat:
                {
                    r.ReadValueSafe(out byte seat);
                    r.ReadValueSafe(out byte kind);
                    r.ReadValueSafe(out byte index);
                    var from = FighterOf(seat);
                    if (!InMatch || from == null || !from.isRemote || EmoteChat.Instance == null) return;
                    EmoteChat.Instance.Receive(from, kind, index);
                    return;
                }
                case Op.Bye:
                    if (IsHost) PeerLeft(sender);
                    else RequestEnd("The host left the game.", false);
                    return;
            }
        }

        AimIndicator TelegraphOf(Fighter f)
        {
            if (f == enemy) return remoteTelegraph;
            return f.TryGetComponent<EnemyAI>(out var ai) ? ai.telegraph : null;
        }

        /// <summary>Half the round trip to the phone that plays the seat (bots on the host: none).</summary>
        float LatencyCompensation(int seat)
        {
            try
            {
                ulong peer;
                if (!IsHost) peer = NetworkManager.ServerClientId;
                else if (seat < _seats.Length && !_seats[seat].bot && _seats[seat].owner != _nm.LocalClientId) peer = _seats[seat].owner;
                else return 0f;
                ulong rtt = _transport.GetCurrentRtt(peer);
                return Mathf.Min(rtt / 2000f, maxLatencyCompensation);
            }
            catch (Exception)
            {
                return 0f;
            }
        }
    }
}
