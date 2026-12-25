using System;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

namespace DawnOfPlay.HitMaster
{
    // The Arena mode with a friend: the two phones are the blue team, and the host's phone plays the bots of all teams.
    // Shots, hits, boxes and traps travel as in every other match, with a seat for each of the eight heroes. Nobody turns the map: both
    // players stand on the same side. What is special about the mode (rounds, cards, who fights whom) has messages of its own, which
    // BrawlMatch.Online writes and reads.
    public partial class NetSession
    {
        /// <summary>What a message of the Arena mode is about.</summary>
        public enum ArenaWord : byte
        {
            /// <summary>Host: it begins, with these eight heroes.</summary>
            Start,
            /// <summary>Friend: everybody stands on his place here (and at the very beginning: my stage is built).</summary>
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
        }

        /// <summary>One of the eight, as the host tells the friend at the start.</summary>
        public struct ArenaHero
        {
            public string name, flag;
            public int look;
        }

        /// <summary>
        /// Two phones can only play the Arena mode together when they have the same one: raise it whenever its cards or messages change
        /// (see Op.Hello). 1 = a game from before phones said it.
        /// </summary>
        const byte Build = 2;

        /// <summary>The party is in the Arena mode right now.</summary>
        public bool InArena { get; private set; }
        /// <summary>The host wants to play the Arena mode (for two; with more it's a crew battle).</summary>
        public bool PartyArena { get; private set; }
        /// <summary>The Arena mode begins. On the friend's phone with the eight heroes, on the host's with null.</summary>
        public event Action<List<ArenaHero>> ArenaBegan;

        Peer ArenaPeer => _peers.Find(p => p.ready);
        /// <summary>The friend has the same version of it.</summary>
        public bool FriendKnowsArena => ArenaPeer != null && (ArenaPeer.pretend || ArenaPeer.build == Build);
        /// <summary>Host: the friend who comes along.</summary>
        public PartyMember ArenaFriend => ArenaPeer == null ? default : new PartyMember { name = ArenaPeer.name, flag = ArenaPeer.flag, champion = ArenaPeer.champion };
        /// <summary>There is no phone behind him (debug panel): a bot plays with his name.</summary>
        public bool ArenaFriendPretends => ArenaPeer != null && ArenaPeer.pretend;

        /// <summary>Host: takes the friend into the Arena mode, for the first time or once more after a match.</summary>
        public void HostStartArena()
        {
            if (!IsHost || !Teams || ArenaPeer == null) return;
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

        /// <summary>Host: the eight heroes are picked, so the friend can build his stage.</summary>
        public void SendArenaStart(List<ArenaHero> heroes)
        {
            var w = ArenaMessage(ArenaWord.Start);
            w.WriteValueSafe(_netMatch);
            w.WriteValueSafe((byte)heroes.Count);
            foreach (var h in heroes)
            {
                w.WriteValueSafe(h.name ?? "");
                w.WriteValueSafe(h.flag ?? "");
                w.WriteValueSafe((byte)h.look);
            }
            SendAll(w);
        }

        /// <summary>The eight bodies stand: from now on everybody's phone tells the others what its heroes do.</summary>
        public void ArenaSeats(Fighter[] bodies, int mine, int friend, params ArenaDirector[] directors)
        {
            EmptyArena();
            _seats = new Seat[bodies.Length];
            bool pretend = ArenaFriendPretends;
            for (int i = 0; i < bodies.Length; i++)
            {
                bool far = i == friend && !pretend;
                _seats[i] = new Seat { fighter = bodies[i], bot = i != mine && !far, owner = IsHost && !far ? _nm.LocalClientId : IsHost ? ArenaPeer.id : NetworkManager.ServerClientId };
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
            r.ReadValueSafe(out byte count);
            var heroes = new List<ArenaHero>();
            for (int i = 0; i < count; i++)
            {
                var h = new ArenaHero();
                r.ReadValueSafe(out h.name);
                r.ReadValueSafe(out h.flag);
                r.ReadValueSafe(out byte look);
                h.look = look;
                heroes.Add(h);
            }
            EmptyArena();
            _netMatch = netMatch;
            Teams = true;
            _fromParty = true;
            InArena = InMatch = true;
            ArenaBegan?.Invoke(heroes);
        }

        /// <summary>The other phone left in the middle of it. Bots play on for it (BrawlMatch.FriendLeft), and there is nobody to tell any more.</summary>
        void ArenaAlone()
        {
            foreach (var s in _seats) if (s.fighter != null) s.fighter.isRemote = false;
            EmptyArena();
            InArena = InMatch = _fromParty = false;
            if (BrawlMatch.Now != null) BrawlMatch.Now.FriendLeft();
        }

        /// <summary>A place in the other arena, or still at the base: whoever sent it hasn't come along yet, or is there already.</summary>
        bool Elsewhere(Fighter f, Vector3 position) => InArena && (position - f.transform.position).sqrMagnitude > 400f;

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
