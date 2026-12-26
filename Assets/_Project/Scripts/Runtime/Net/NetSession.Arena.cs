using System;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

namespace DawnOfPlay.HitMaster
{
    // The Arena mode with one to three friends: two players are one team, three or four are two teams, and the host's phone plays all bots.
    // Shots, hits, boxes and traps travel as in every other match, with a seat for each of the eight heroes. Every phone shows its own team in
    // front, and there are three places at once (the base and two fights): how this phone sees each of them, BrawlMatch.places says.
    // What is special about the mode (rounds, cards, who fights whom) has messages of its own, which BrawlMatch.Online writes and reads.
    public partial class NetSession
    {
        /// <summary>What a message of the Arena mode is about.</summary>
        public enum ArenaWord : byte
        {
            /// <summary>Host: it begins, with these eight heroes.</summary>
            Start,
            /// <summary>Friend, to the host: everybody stands on his place here (and at the very beginning: my stage is built).</summary>
            Placed,
            /// <summary>Host: who fights whom in this round.</summary>
            Pairs,
            /// <summary>Host: to the arenas. Round, map and pairs.</summary>
            Fight,
            /// <summary>Host: the fights of this round begin now.</summary>
            Go,
            /// <summary>Host: one of them is over.</summary>
            Over,
            /// <summary>A hero took a card, from the phone that plays him.</summary>
            Card,
            /// <summary>The player is ready for the next round, or not any more.</summary>
            Ready,
            /// <summary>Host: a friend is gone, a bot plays his hero from now on.</summary>
            Left,
        }

        /// <summary>What a friend has to tell all the others, so the host passes it on.</summary>
        static bool PassedOn(ArenaWord word) => word == ArenaWord.Card || word == ArenaWord.Ready;

        /// <summary>One of the eight, as the host tells the friends at the start.</summary>
        public struct ArenaHero
        {
            public string name, flag;
            public int look;
            /// <summary>A player (not a bot), the one whose phone runs the match, and the one who plays on this phone.</summary>
            public bool human, host, you;
            /// <summary>Only on the host's phone: who plays him, 0 = nobody (a bot, a pretend friend, or the host himself).</summary>
            public ulong phone;
        }

        /// <summary>A part of the map: its middle in the messages, its middle on this phone, and how many quarter turns this phone sees it turned.</summary>
        public struct ArenaPlace
        {
            public Vector3 shared, here;
            public int turns;
        }

        /// <summary>
        /// Two phones can only play the Arena mode together when they have the same one: raise it whenever its cards or messages change
        /// (see Op.Hello). 1 = a game from before phones said it.
        /// </summary>
        const byte Build = 4;

        /// <summary>The party is in the Arena mode right now.</summary>
        public bool InArena { get; private set; }
        /// <summary>The host wants to play the Arena mode.</summary>
        public bool PartyArena { get; private set; }
        /// <summary>The Arena mode begins. On a friend's phone with the eight heroes, on the host's with null.</summary>
        public event Action<List<ArenaHero>> ArenaBegan;

        /// <summary>Host: a friend whose game has another version of it. Null when all have the same one.</summary>
        public string ArenaStranger => _peers.Find(p => p.ready && !p.pretend && p.build != Build)?.name;

        /// <summary>Host: everybody who comes along. (A pretend friend has no phone: a bot plays with his name.)</summary>
        public List<ArenaHero> ArenaFriends()
        {
            var list = new List<ArenaHero>();
            foreach (var p in _peers) if (p.ready) list.Add(new ArenaHero { name = p.name, flag = p.flag, look = p.champion, human = true, phone = p.pretend ? 0 : p.id });
            return list;
        }

        /// <summary>Host: takes the friends into the Arena mode, for the first time or once more after a match.</summary>
        public void HostStartArena()
        {
            if (!IsHost || !Teams || ReadyPeers() == 0) return;
            CloseRoom();
            EmptyArena();
            _netMatch++;
            InArena = InMatch = true;
            ArenaBegan?.Invoke(null);
        }

        /// <summary>Nobody has a seat until everybody has a body (ArenaSeats).</summary>
        void EmptyArena()
        {
            UnhookGame();
            _seats = new Seat[0];
            _seatOf.Clear();
            _shots.Clear();
        }

        /// <summary>Host: the eight heroes are picked, so the friends can build their stages. Each of them hears which one is his.</summary>
        public void SendArenaStart(List<ArenaHero> heroes)
        {
            foreach (var p in _peers)
            {
                int yours = p.ready && !p.pretend ? heroes.FindIndex(h => h.phone == p.id) : -1;
                if (yours < 0) continue;
                var w = ArenaMessage(ArenaWord.Start);
                w.WriteValueSafe(_netMatch);
                w.WriteValueSafe((byte)yours);
                w.WriteValueSafe((byte)heroes.Count);
                foreach (var h in heroes)
                {
                    w.WriteValueSafe(h.name ?? "");
                    w.WriteValueSafe(h.flag ?? "");
                    w.WriteValueSafe((byte)h.look);
                    w.WriteValueSafe(h.human);
                    w.WriteValueSafe(h.host);
                }
                SendTo(w, p.id);
            }
        }

        /// <summary>The eight bodies stand: from now on everybody's phone tells the others what its heroes do. 'phones' = on the host's phone who plays them, 0 = this one.</summary>
        public void ArenaSeats(Fighter[] bodies, int mine, ulong[] phones, params ArenaDirector[] directors)
        {
            EmptyArena();
            _seats = new Seat[bodies.Length];
            for (int i = 0; i < bodies.Length; i++)
            {
                bool far = IsHost && phones[i] != 0;
                _seats[i] = new Seat { fighter = bodies[i], bot = i != mine && !far, owner = far ? phones[i] : IsHost ? _nm.LocalClientId : NetworkManager.ServerClientId };
                _seatOf[bodies[i]] = i;
            }
            _mySeat = mine;
            foreach (var s in _seats)
            {
                var f = s.fighter;
                f.isRemote = !Plays(s);
                Hook(f);
                f.Rose += OnRose;
                _unhook.Add(() => f.Rose -= OnRose);
            }
            if (IsHost) foreach (var d in directors) Hook(d);
        }

        /// <summary>The start of a message. Whoever asks for it writes the rest and gives it to SendArena.</summary>
        public FastBufferWriter ArenaMessage(ArenaWord word)
        {
            var w = Begin(Op.Arena);
            w.WriteValueSafe((byte)word);
            return w;
        }

        public void SendArena(FastBufferWriter w) => SendAll(w);

        void HearArena(ArenaWord word, FastBufferReader r)
        {
            if (word != ArenaWord.Start)
            {
                if (InArena && BrawlMatch.Now != null) BrawlMatch.Now.Hear(word, r);
                return;
            }
            if (IsHost) return;
            r.ReadValueSafe(out byte netMatch);
            r.ReadValueSafe(out byte yours);
            r.ReadValueSafe(out byte count);
            var heroes = new List<ArenaHero>();
            for (int i = 0; i < count; i++)
            {
                var h = new ArenaHero();
                r.ReadValueSafe(out h.name);
                r.ReadValueSafe(out h.flag);
                r.ReadValueSafe(out byte look);
                r.ReadValueSafe(out h.human);
                r.ReadValueSafe(out h.host);
                h.look = look;
                h.you = i == yours;
                heroes.Add(h);
            }
            EmptyArena();
            _netMatch = netMatch;
            Teams = true;
            _fromParty = true;
            InArena = InMatch = true;
            ArenaBegan?.Invoke(heroes);
        }

        /// <summary>Host: a friend left in the middle of it. A bot here plays his hero from now on; the others hear about it and stay.</summary>
        void ArenaLeft(Peer gone)
        {
            if (!_peers.Exists(p => p.ready && !p.pretend)) { ArenaAlone(); return; }
            var game = BrawlMatch.Now;
            int seat = game != null ? game.SeatOfPhone(gone.id) : -1;
            if (seat < 0) return;
            if (seat < _seats.Length)
            {
                _seats[seat].bot = true;
                _seats[seat].owner = _nm.LocalClientId;
                if (_seats[seat].fighter != null) _seats[seat].fighter.isRemote = false;
            }
            var w = ArenaMessage(ArenaWord.Left);
            w.WriteValueSafe((byte)seat);
            SendArena(w);
            game.FriendLeft(seat);
        }

        /// <summary>There is no other phone left. Bots play on for everybody who was played there (BrawlMatch.Alone), and there is nobody to tell any more.</summary>
        void ArenaAlone()
        {
            foreach (var s in _seats) if (s.fighter != null) s.fighter.isRemote = false;
            EmptyArena();
            InArena = InMatch = _fromParty = false;
            if (BrawlMatch.Now != null) BrawlMatch.Now.Alone();
        }

        /// <summary>A place in the other arena, or still at the base: whoever sent it hasn't come along yet, or is there already.</summary>
        bool Elsewhere(Fighter f, Vector3 position) => InArena && (position - f.transform.position).sqrMagnitude > 400f;

        // ---- the map in the messages, and the map on this phone

        /// <summary>To the right by so many quarters of a circle, seen from above.</summary>
        static Vector3 Turn(Vector3 v, int quarters)
        {
            switch (quarters & 3)
            {
                case 1: return new Vector3(v.z, v.y, -v.x);
                case 2: return new Vector3(-v.x, v.y, -v.z);
                case 3: return new Vector3(-v.z, v.y, v.x);
                default: return v;
            }
        }

        /// <summary>
        /// The part of the map around a point. In every other match the map is one place, and a phone on the red team sees it turned half round.
        /// In the Arena mode there are three, and each can be turned in its own way. 'told' = the point comes from a message.
        /// </summary>
        ArenaPlace Around(Vector3 p, bool told)
        {
            if (!InArena || BrawlMatch.Now == null) return new ArenaPlace { turns = Flipped ? 2 : 0 };
            foreach (var place in BrawlMatch.Now.places)
            {
                Vector3 o = p - (told ? place.shared : place.here);
                if (o.x * o.x + o.z * o.z < 900f) return place;
            }
            return default;     // nowhere: it stays as it is
        }

        static Vector3 Tell(ArenaPlace at, Vector3 here) => at.shared + Turn(here - at.here, -at.turns);
        static Vector3 Hear(ArenaPlace at, Vector3 told) => at.here + Turn(told - at.shared, at.turns);
        /// <summary>For messages: a place on this phone's map.</summary>
        Vector3 Tell(Vector3 here) => Tell(Around(here, false), here);
        /// <summary>From a message: a place on this phone's map.</summary>
        Vector3 Hear(Vector3 told) => Hear(Around(told, true), told);
        /// <summary>The same for a direction, at the place where this fighter stands.</summary>
        Vector3 TellWay(Vector3 way, Fighter of) => Turn(way, -Around(of.transform.position, false).turns);
        Vector3 HearWay(Vector3 way, Fighter of) => Turn(way, Around(of.transform.position, false).turns);

        /// <summary>Whose side of an arena it is, as a colour in the messages: 0 = the lower one on the map that all share, 1 = the upper one.</summary>
        static byte ColorOf(Team side, ArenaPlace at) => (byte)((side == Team.Player) != (at.turns == 2) ? 0 : 1);
        static Team SideOf(byte color, ArenaPlace at) => (color == 0) != (at.turns == 2) ? Team.Player : Team.Enemy;

        // ---- cards that change what a hit does

        /// <summary>A hero this phone plays was beaten and is back (REVIVE).</summary>
        void OnRose(Fighter f)
        {
            byte seat = SeatOf(f);
            if (f.isRemote || seat == NoSeat) return;
            var w = Begin(Op.Rose);
            w.WriteValueSafe(seat);
            SendAll(w);
        }

        /// <summary>The bubble of a hero this phone plays took a shot (0 = something without a number) that would have hit him.</summary>
        public void OnLocalBlock(Fighter attacker, int shotId, Fighter victim)
        {
            byte seat = SeatOf(victim);
            if (seat == NoSeat || victim.isRemote) return;
            var w = Begin(Op.Blocked);
            w.WriteValueSafe(seat);
            w.WriteValueSafe(SeatOf(attacker));
            w.WriteValueSafe(shotId);
            SendAll(w);
        }

        /// <summary>Thorns of a hero this phone plays hurt one that another phone plays: only that one can say how much he has left.</summary>
        public void OnLocalPrick(Fighter hurt, float amount)
        {
            byte seat = SeatOf(hurt);
            if (seat == NoSeat) return;
            var w = Begin(Op.Pricked);
            w.WriteValueSafe(seat);
            w.WriteValueSafe(amount);
            SendAll(w);
        }
    }
}
