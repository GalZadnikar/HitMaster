using System.Collections;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using Word = DawnOfPlay.HitMaster.NetSession.ArenaWord;

namespace DawnOfPlay.HitMaster
{
    // The Arena mode with friends: two players are one team, three or four are two teams (with three, somebody has a bot at his side).
    // All phones run the whole match with the same eight heroes, and agree like this:
    //  - the host's phone decides who fights whom, on which map, when a fight begins and who won it. The others follow;
    //  - everybody's phone deals, pays and rerolls the cards of its own player (the host's also those of the bots) and tells what was taken;
    //  - health of the teams, tokens and streaks follow from who won, so every phone works them out for itself;
    //  - what happens in a fight (shots, hits, boxes) goes the same way as in every match with friends, see NetSession;
    //  - everybody sees his own team in front at the base and at the bottom of its arena. Messages speak of one map for all, on which the
    //    teams stand in the order of their numbers; 'places' says how this phone sees the base and each of the two fights.
    // The match goes on until no team of players is in any more. Whoever is out before his friends stays as a ghost: he trains, fights when
    // there are three teams left, and watches the final.
    // If a friend leaves, a bot on the host's phone takes his hero. If the host leaves, everybody else goes on alone: his phone then decides
    // everything itself, and bots play all the others.
    public partial class BrawlMatch
    {
        NetSession _net;
        List<NetSession.ArenaHero> _told;

        /// <summary>The other players, wherever they are. One who left is a bot from then on.</summary>
        public readonly List<BrawlHero> friends = new List<BrawlHero>();
        /// <summary>On a friend's phone: the one whose phone runs the match.</summary>
        public BrawlHero host;
        /// <summary>There is another phone in this match.</summary>
        public bool Online => _net != null;
        /// <summary>A friend's phone runs this match, and this one follows.</summary>
        public bool Follows => _net != null && !_net.IsHost;
        /// <summary>This friend doesn't want to wait for the clock. (Nobody waits for one who is out, or who isn't there at all.)</summary>
        public bool ReadyFor(BrawlHero h) => h.readyFor == round || h.team.Out || !(h.remote || h.you) || (h.you && Ready);
        /// <summary>Everybody who has something to decide has decided.</summary>
        bool AllReady => (Ready || me.team.Out) && friends.TrueForAll(ReadyFor);

        /// <summary>What the host said about a round.</summary>
        class Call { public int round, stage; public readonly List<BrawlTeam[]> pairs = new List<BrawlTeam[]>(); }
        Call _call, _next;
        /// <summary>The last round whose fights have begun.</summary>
        int _went;
        /// <summary>A fight that was over before it was set up here.</summary>
        struct Early { public int round, index, winner, loser; }
        readonly List<Early> _early = new List<Early>();

        // ------------------------------------------------------------------ one map for all

        /// <summary>The base and the fights: where they are on the map that all phones share, where here, and how far this phone sees them turned.</summary>
        public readonly List<NetSession.ArenaPlace> places = new List<NetSession.ArenaPlace>();

        void Lay()
        {
            places.Clear();
            places.Add(new NetSession.ArenaPlace { shared = BaseAt, here = BaseAt, turns = me.team.index });
            foreach (var f in fights)
                places.Add(new NetSession.ArenaPlace { shared = f.index == 0 ? Arena.Instance.transform.position : SecondAt, here = f.arena.transform.position, turns = f.turned ? 2 : 0 });
        }

        // ------------------------------------------------------------------ the heroes

        /// <summary>Host: everybody from the party. Two are always one team, more are mixed anew for every match.</summary>
        void Welcome(List<BrawlHero> players)
        {
            foreach (var who in _net.ArenaFriends())
            {
                var h = new BrawlHero { human = true, name = Short(who.name), flag = who.flag, look = who.look, remote = who.phone != 0, phone = who.phone };
                players.Add(h);
                friends.Add(h);
            }
            if (players.Count < 3) return;
            for (int i = players.Count - 1; i > 0; i--)
            {
                int k = Random.Range(0, i + 1);
                var h = players[i];
                players[i] = players[k];
                players[k] = h;
            }
        }

        /// <summary>A phone's own name can be long.</summary>
        static string Short(string name) => string.IsNullOrEmpty(name) ? "FRIEND" : name.Length > 13 ? name.Substring(0, 12).TrimEnd() + "." : name;

        void TellHeroes()
        {
            var list = new List<NetSession.ArenaHero>();
            foreach (var h in _all) list.Add(new NetSession.ArenaHero { name = h.you ? NetSession.LocalName : h.name, flag = h.you ? PlayerProfile.Flag : h.flag, look = h.look, human = h.human, host = h.you, phone = h.phone });
            _net.SendArenaStart(list);
        }

        /// <summary>A friend's phone: the same eight, only that the player here is another one of them.</summary>
        void Meet(List<NetSession.ArenaHero> told)
        {
            for (int t = 0; t < 4; t++)
            {
                var team = teams[t] = new BrawlTeam { index = t, name = Names[t], color = Colors[t] };
                for (int seat = 0; seat < 2; seat++)
                {
                    var who = told[t * 2 + seat];
                    var h = team.heroes[seat] = new BrawlHero { team = team, seat = seat, tokens = StartTokens, name = Short(who.name), flag = who.flag, look = who.look, human = who.human, you = who.you, remote = !who.you };
                    _all.Add(h);
                    if (who.you) me = h;
                    else if (who.human) friends.Add(h);
                    if (who.host) host = h;
                }
            }
        }

        /// <summary>Everybody has a body: shots and hits can travel.</summary>
        void Connect()
        {
            var bodies = new Fighter[_all.Count];
            var phones = new ulong[_all.Count];
            for (int i = 0; i < bodies.Length; i++)
            {
                bodies[i] = _all[i].body;
                phones[i] = _all[i].remote ? _all[i].phone : 0;
            }
            _net.ArenaSeats(bodies, _all.IndexOf(me), phones, match.director, _director2);
        }

        public ArenaDirector DirectorAt(Vector3 p) => _second != null && _second.Has(p) ? _director2 : match.director;

        // ------------------------------------------------------------------ somebody leaves

        /// <summary>Host: the hero who is played on this phone, -1 = none.</summary>
        public int SeatOfPhone(ulong phone) => _all.FindIndex(h => h.remote && h.phone == phone);

        /// <summary>One of several friends is gone. A bot on the host's phone plays his hero from now on, and all the others stay.</summary>
        public void FriendLeft(int seat)
        {
            var h = seat >= 0 && seat < _all.Count ? _all[seat] : null;
            if (h == null || !h.human || h.you) return;
            h.human = false;
            friends.Remove(h);
            if (!Follows) TakeOver(h);
            Gone(h.name, "A BOT PLAYS ON");
        }

        /// <summary>
        /// There is no other phone any more. Bots play on for everybody who was played elsewhere: on the host's phone that is only the last
        /// friend, on a friend's phone it is all the others, and this phone runs the match from now on.
        /// </summary>
        public void Alone()
        {
            bool followed = Follows;
            string who = followed ? host != null ? host.name : "THE HOST" : friends.Count > 0 ? friends[friends.Count - 1].name : null;
            bool several = followed && friends.Count > 1;
            _net = null;
            _call = null;
            foreach (var h in friends) h.human = false;
            friends.Clear();
            foreach (var h in _all) if (h.remote) TakeOver(h);
            if (followed) foreach (var f in fights) f.Lead();
            if (AtBase && pairs.Count == 0 && _home != null && OtherFight == null && !ComingBack && !Over)
            {
                Pair();
                _home.Paint(order, Next(me.team));
            }
            if (who != null) Gone(who, several ? "BOTS PLAY ON FOR YOUR FRIENDS" : "A BOT PLAYS ON FOR YOUR FRIEND");
        }

        void Gone(string who, string under)
        {
            _ui.FriendGone(who);
            if (me.body != null && !_over) _ui.Banner(who + " LEFT", Color.white, 2f, under);
        }

        void TakeOver(BrawlHero h)
        {
            h.remote = false;
            if (h.body == null || _over) return;     // (still being built: it gets its bot there)
            h.body.isRemote = false;
            h.brain = h.body.GetComponent<EnemyAI>();
            if (h.brain != null)
            {
                var fight = h.body.safe ? null : FightOf(h.team);
                h.brain.Meet(null, PlayerRank.BotSkill);
                h.brain.calm = h.body.safe ? 3f : 1f;
                h.brain.enabled = h.body.gameObject.activeSelf && (fight == null || !fight.done);
                h.brain.ResetTimers();
            }
            if (Free && h.owned.Count > 0) h.shopped = round;     // he took his present already
            if (AtBase && h.body.safe) ShopOnce(h);
        }

        // ------------------------------------------------------------------ waiting for each other

        /// <summary>Host: on every friend's phone everybody stands on his place for this round.</summary>
        bool AllPlaced(int of) => friends.TrueForAll(h => !h.remote || h.placedFor >= of);

        /// <summary>Before the first round: until all phones have built their stage.</summary>
        IEnumerator Meet()
        {
            if (Follows)
            {
                TellPlaced(0);
                while (Follows && _next == null && _call == null) yield return null;
                if (Follows) FollowPairs();
                else if (pairs.Count == 0) Pair();
                _home.Paint(order, Next(me.team));
            }
            else if (Online)
            {
                float until = Time.unscaledTime + 15f;
                while (Online && !AllPlaced(0) && Time.unscaledTime < until) yield return null;
                TellPairs();
            }
        }

        /// <summary>Everybody stands on his place: the fights begin on all phones at the same time.</summary>
        IEnumerator Together()
        {
            if (Follows)
            {
                while (Follows && _went < round) yield return null;
                yield break;
            }
            float until = Time.unscaledTime + 5f;
            while (Online && !AllPlaced(round) && Time.unscaledTime < until) yield return null;
            _went = round;
            if (!Online) yield break;
            var w = _net.ArenaMessage(Word.Go);
            w.WriteValueSafe((byte)round);
            _net.SendArena(w);
        }

        // ------------------------------------------------------------------ what is said

        void Write(FastBufferWriter w)
        {
            w.WriteValueSafe((byte)round);
            w.WriteValueSafe((byte)_nextStage);
            w.WriteValueSafe((byte)pairs.Count);
            foreach (var p in pairs)
            {
                w.WriteValueSafe((byte)p[0].index);
                w.WriteValueSafe((byte)p[1].index);
            }
        }

        Call Read(FastBufferReader r)
        {
            r.ReadValueSafe(out byte of);
            r.ReadValueSafe(out byte stage);
            r.ReadValueSafe(out byte count);
            var call = new Call { round = of, stage = stage };
            for (int i = 0; i < count; i++)
            {
                r.ReadValueSafe(out byte a);
                r.ReadValueSafe(out byte b);
                call.pairs.Add(new[] { teams[a], teams[b] });
            }
            return call;
        }

        void TellPairs()
        {
            if (!Online || Follows) return;
            var w = _net.ArenaMessage(Word.Pairs);
            Write(w);
            _net.SendArena(w);
        }

        void TellFight()
        {
            if (!Online) return;
            var w = _net.ArenaMessage(Word.Fight);
            Write(w);
            _net.SendArena(w);
        }

        /// <summary>A friend: everybody stands on his place here for this round (0 = the stage is built).</summary>
        void TellPlaced(int of)
        {
            if (!Follows) return;
            var w = _net.ArenaMessage(Word.Placed);
            w.WriteValueSafe((byte)_all.IndexOf(me));
            w.WriteValueSafe((byte)of);
            _net.SendArena(w);
        }

        void TellReady()
        {
            if (!Online) return;
            var w = _net.ArenaMessage(Word.Ready);
            w.WriteValueSafe((byte)_all.IndexOf(me));
            w.WriteValueSafe((byte)round);
            w.WriteValueSafe(Ready);
            _net.SendArena(w);
        }

        /// <summary>A hero's own cards have numbers from here on, everybody's are numbered as they stand in the list.</summary>
        const int OwnCards = 128;

        void TellCard(BrawlHero h, PerkOffer o)
        {
            if (!Online || h.remote) return;
            int n = System.Array.IndexOf(Perks.All, o.perk);
            if (n < 0) n = OwnCards + System.Array.IndexOf(Perks.Own(h.Hero), o.perk);
            var w = _net.ArenaMessage(Word.Card);
            w.WriteValueSafe((byte)_all.IndexOf(h));
            w.WriteValueSafe((byte)round);
            w.WriteValueSafe((byte)n);
            w.WriteValueSafe((byte)o.tier);
            w.WriteValueSafe(h.tokens);
            _net.SendArena(w);
        }

        void TellOver(BrawlFight f)
        {
            if (!Online || Follows) return;
            var w = _net.ArenaMessage(Word.Over);
            w.WriteValueSafe((byte)f.round);
            w.WriteValueSafe((byte)f.index);
            w.WriteValueSafe((byte)f.winner.index);
            w.WriteValueSafe((byte)f.loser.index);
            _net.SendArena(w);
        }

        // ------------------------------------------------------------------ what is heard

        public void Hear(Word word, FastBufferReader r)
        {
            switch (word)
            {
                case Word.Pairs:
                    _next = Read(r);
                    if (pairs.Count > 0 || _next.round != round || _home == null) break;
                    FollowPairs();
                    _home.Paint(order, Next(me.team));
                    _ui.Refresh();
                    break;
                case Word.Fight:
                    _call = Read(r);
                    break;
                case Word.Go:
                    r.ReadValueSafe(out byte went);
                    _went = went;
                    break;
                case Word.Over:
                {
                    r.ReadValueSafe(out byte of);
                    r.ReadValueSafe(out byte index);
                    r.ReadValueSafe(out byte winner);
                    r.ReadValueSafe(out byte loser);
                    var over = new Early { round = of, index = index, winner = winner, loser = loser };
                    if (!Settle(over)) _early.Add(over);
                    break;
                }
                case Word.Placed:
                {
                    var h = Who(r);
                    r.ReadValueSafe(out byte of);
                    if (h == null) break;
                    h.placedFor = of;
                    break;
                }
                case Word.Ready:
                {
                    var h = Who(r);
                    r.ReadValueSafe(out byte of);
                    r.ReadValueSafe(out bool ready);
                    if (h == null) break;
                    h.readyFor = ready ? of : 0;
                    _ui.FriendIsReady(h);
                    break;
                }
                case Word.Card:
                {
                    var h = Who(r);
                    r.ReadValueSafe(out byte of);
                    r.ReadValueSafe(out byte n);
                    r.ReadValueSafe(out byte tier);
                    r.ReadValueSafe(out int tokens);
                    if (h == null) break;
                    var list = n < OwnCards ? Perks.All : Perks.Own(h.Hero);
                    if (n >= OwnCards) n -= OwnCards;
                    if (n < list.Length) Took(h, new PerkOffer { perk = list[n], tier = (PerkTier)tier }, tokens, of);
                    break;
                }
                case Word.Left:
                {
                    r.ReadValueSafe(out byte seat);
                    FriendLeft(seat);
                    break;
                }
            }
        }

        /// <summary>The hero a message is about: one who is played on another phone.</summary>
        BrawlHero Who(FastBufferReader r)
        {
            r.ReadValueSafe(out byte seat);
            return seat < _all.Count && _all[seat].remote ? _all[seat] : null;
        }

        /// <summary>A hero who is played on another phone took a card, in this round.</summary>
        void Took(BrawlHero h, PerkOffer o, int tokens, int of)
        {
            h.tokens = tokens;
            if (of > 1) h.bought = of;
            h.Take(o);
            // there is only one of these in a match: it can't stay on the player's table, either
            if (o.perk.id == "beast" && me.cards != null)
                for (int i = 0; i < me.cards.Length; i++)
                {
                    if (me.cards[i].perk != o.perk) continue;
                    bool swapped = me.cards[i].swapped;
                    me.cards[i] = Perks.Draw(me, null, round, me.cards);
                    me.cards[i].swapped = swapped;
                    _ui.Changed(i);
                }
            if (h.body == null || h.team.Out) return;
            if (!h.body.safe)
            {
                // he took it at the very last moment, after his hero was put on his place here
                var fight = FightOf(h.team);
                if (fight != null && !fight.live && !fight.done && fight.round == of) fight.Place(h);
                return;
            }
            h.Dress();
            h.body.Punch(0.3f, 0.45f);
            if (h != me.team.Mate(me) || !h.human || GameFeel.Instance == null) return;
            GameFeel.Instance.Popup(o.perk.name, h.body.transform.position + Vector3.up * 2.6f, BrawlUi.TierColor(o.tier), 0.9f);
        }

        /// <summary>The host's word about a fight. False when it is not set up here yet.</summary>
        bool Settle(Early over)
        {
            foreach (var f in fights)
            {
                if (f.round != over.round || f.index != over.index) continue;
                f.Finish(teams[over.winner]);
                Settle(f);
                return true;
            }
            return false;
        }

        /// <summary>Fights that were over on the host's phone before they were set up here. One that this phone missed altogether (it was asleep) only counts.</summary>
        void CatchUp()
        {
            for (int i = 0; i < _early.Count; i++)
            {
                var over = _early[i];
                if (over.round > round) continue;
                _early.RemoveAt(i--);
                if (!Settle(over)) Book(teams[over.winner], teams[over.loser], over.round);
            }
        }

        /// <summary>The next pairs, if the host has named them already.</summary>
        void FollowPairs()
        {
            pairs.Clear();
            if (_next != null && _next.round == round) pairs.AddRange(_next.pairs);
        }

        /// <summary>To the arenas, as the host said.</summary>
        void FollowCall()
        {
            round = _call.round;
            _nextStage = _call.stage;
            pairs.Clear();
            pairs.AddRange(_call.pairs);
            _call = null;
        }
    }
}
