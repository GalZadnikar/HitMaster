using System.Collections;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using Word = DawnOfPlay.HitMaster.NetSession.ArenaWord;

namespace DawnOfPlay.HitMaster
{
    // The Arena mode with a friend. Both phones run the whole match with the same eight heroes, and agree like this:
    //  - the host's phone decides who fights whom, on which map, when a fight begins and who won it. The friend's phone follows;
    //  - everybody's phone deals, pays and rerolls the cards of its own player (the host's also those of the bots) and tells what was taken;
    //  - health of the teams, tokens and streaks follow from who won, so every phone works them out for itself;
    //  - what happens in a fight (shots, hits, boxes) goes the same way as in every match with friends, see NetSession.
    // If one of them leaves, bots take whatever that phone played, and the other one goes on alone. The friend's phone then decides everything itself.
    public partial class BrawlMatch
    {
        NetSession _net;
        List<NetSession.ArenaHero> _told;

        /// <summary>The friend who plays the other hero of the team. Null when a bot does.</summary>
        public BrawlHero friend;
        /// <summary>There is another phone in this match.</summary>
        public bool Online => _net != null;
        /// <summary>A friend's phone runs this match, and this one follows.</summary>
        public bool Follows => _net != null && !_net.IsHost;
        /// <summary>The friend doesn't want to wait for the clock.</summary>
        public bool FriendReady => friend != null && _readyFor == round;
        int _readyFor;

        /// <summary>What the host said about a round.</summary>
        class Call { public int round, stage; public readonly List<BrawlTeam[]> pairs = new List<BrawlTeam[]>(); }
        Call _call, _next;
        /// <summary>The last round whose fights have begun, and the last one for which the friend stood on his place (0 = his stage is built).</summary>
        int _went, _placedFor = -1;
        /// <summary>A fight that was over before it was set up here.</summary>
        struct Early { public int round, index, winner, loser; }
        readonly List<Early> _early = new List<Early>();

        // ------------------------------------------------------------------ the heroes

        /// <summary>Host: the friend is the second one of the team.</summary>
        void Welcome(BrawlHero h)
        {
            var who = _net.ArenaFriend;
            h.name = Short(who.name);
            h.flag = who.flag;
            h.look = who.champion;
            h.remote = !_net.ArenaFriendPretends;
            if (h.remote) friend = h;
        }

        /// <summary>A phone's own name can be long.</summary>
        static string Short(string name) => string.IsNullOrEmpty(name) ? "FRIEND" : name.Length > 13 ? name.Substring(0, 12).TrimEnd() + "." : name;

        void TellHeroes()
        {
            var list = new List<NetSession.ArenaHero>();
            foreach (var h in _all) list.Add(new NetSession.ArenaHero { name = h.you ? NetSession.LocalName : h.name, flag = h.you ? PlayerProfile.Flag : h.flag, look = h.look });
            _net.SendArenaStart(list);
        }

        /// <summary>The friend's phone: the same eight, only that the second one is the player here.</summary>
        void Meet(List<NetSession.ArenaHero> told)
        {
            for (int t = 0; t < 4; t++)
            {
                var team = teams[t] = new BrawlTeam { index = t, name = Names[t], color = Colors[t] };
                for (int seat = 0; seat < 2; seat++)
                {
                    var who = told[t * 2 + seat];
                    var h = team.heroes[seat] = new BrawlHero { team = team, seat = seat, tokens = StartTokens, name = Short(who.name), flag = who.flag, look = who.look, remote = true };
                    _all.Add(h);
                }
            }
            me = teams[0].heroes[1];
            me.you = true;
            me.remote = false;
            friend = teams[0].heroes[0];
        }

        /// <summary>Everybody has a body: shots and hits can travel.</summary>
        void Connect()
        {
            var bodies = new Fighter[_all.Count];
            for (int i = 0; i < bodies.Length; i++) bodies[i] = _all[i].body;
            _net.ArenaSeats(bodies, _all.IndexOf(me), _all.IndexOf(me.team.Mate(me)), match.director, _director2);
        }

        public ArenaDirector DirectorAt(Vector3 p) => _second != null && _second.Has(p) ? _director2 : match.director;

        /// <summary>
        /// The other phone is gone. Bots play on for everybody it played: on the host's phone that is only the friend, on the friend's phone
        /// it is all the others, and this phone runs the match from now on.
        /// </summary>
        public void FriendLeft()
        {
            var h = friend;
            bool followed = Follows;
            _net = null;
            friend = null;
            _call = null;
            if (h == null) return;
            foreach (var hero in _all) if (hero.remote) TakeOver(hero);
            if (followed) foreach (var f in fights) f.Lead();
            if (AtBase && pairs.Count == 0 && _home != null && OtherFight == null && !ComingBack)
            {
                Pair();
                _home.Paint(teams, Next(me.team));
            }
            _ui.FriendGone(h.name);
            if (h.body != null && !_over) _ui.Banner(h.name + " LEFT", Color.white, 2f, "A BOT PLAYS ON FOR YOUR FRIEND");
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
                h.brain.enabled = !h.team.Out && (fight == null || !fight.done);
                h.brain.ResetTimers();
            }
            if (Free && h.owned.Count > 0) h.shopped = round;     // he took his present already
            if (AtBase && h.body.safe) ShopOnce(h);
        }

        // ------------------------------------------------------------------ waiting for each other

        /// <summary>Before the first round: until the other phone has built its stage, too.</summary>
        IEnumerator Meet()
        {
            if (Follows)
            {
                TellPlaced(0);
                while (Follows && _next == null && _call == null) yield return null;
                if (Follows) FollowPairs();
                else if (pairs.Count == 0) Pair();
                _home.Paint(teams, Next(me.team));
            }
            else if (friend != null)
            {
                float until = Time.unscaledTime + 15f;
                while (friend != null && _placedFor < 0 && Time.unscaledTime < until) yield return null;
                TellPairs();
            }
        }

        /// <summary>Everybody stands on his place: the fights begin on both phones at the same time.</summary>
        IEnumerator Together()
        {
            if (Follows)
            {
                while (Follows && _went < round) yield return null;
                yield break;
            }
            float until = Time.unscaledTime + 5f;
            while (friend != null && _placedFor < round && Time.unscaledTime < until) yield return null;
            _went = round;
            if (friend == null) yield break;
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
            if (friend == null || Follows) return;
            var w = _net.ArenaMessage(Word.Pairs);
            Write(w);
            _net.SendArena(w);
        }

        void TellFight()
        {
            if (friend == null) return;
            var w = _net.ArenaMessage(Word.Fight);
            Write(w);
            _net.SendArena(w);
        }

        /// <summary>The friend: everybody stands on his place for this round (0 = the stage is built).</summary>
        void TellPlaced(int of)
        {
            if (!Follows) return;
            var w = _net.ArenaMessage(Word.Placed);
            w.WriteValueSafe((byte)of);
            _net.SendArena(w);
        }

        void TellReady()
        {
            if (friend == null) return;
            var w = _net.ArenaMessage(Word.Ready);
            w.WriteValueSafe((byte)round);
            w.WriteValueSafe(Ready);
            _net.SendArena(w);
        }

        /// <summary>A hero's own cards have numbers from here on, everybody's are numbered as they stand in the list.</summary>
        const int OwnCards = 128;

        void TellCard(BrawlHero h, PerkOffer o)
        {
            if (friend == null || h.remote) return;
            int n = System.Array.IndexOf(Perks.All, o.perk);
            if (n < 0) n = OwnCards + System.Array.IndexOf(Perks.Own(h.Hero), o.perk);
            var w = _net.ArenaMessage(Word.Card);
            w.WriteValueSafe((byte)_all.IndexOf(h));
            w.WriteValueSafe((byte)n);
            w.WriteValueSafe((byte)o.tier);
            w.WriteValueSafe(h.tokens);
            _net.SendArena(w);
        }

        void TellOver(BrawlFight f)
        {
            if (friend == null || Follows) return;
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
                    _home.Paint(teams, Next(me.team));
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
                    r.ReadValueSafe(out byte of);
                    _placedFor = of;
                    // he may have taken a card at the very last moment, after his hero was put here
                    var own = AtBase || friend == null ? null : FightOf(me.team);
                    if (own != null && !own.live && own.round == of) own.Place(friend);
                    break;
                }
                case Word.Ready:
                {
                    r.ReadValueSafe(out byte of);
                    r.ReadValueSafe(out bool ready);
                    _readyFor = ready ? of : 0;
                    _ui.FriendIsReady();
                    break;
                }
                case Word.Card:
                {
                    r.ReadValueSafe(out byte seat);
                    r.ReadValueSafe(out byte n);
                    r.ReadValueSafe(out byte tier);
                    r.ReadValueSafe(out int tokens);
                    var h = seat < _all.Count ? _all[seat] : null;
                    if (h == null || !h.remote) break;
                    var list = n < OwnCards ? Perks.All : Perks.Own(h.Hero);
                    if (n >= OwnCards) n -= OwnCards;
                    if (n < list.Length) Took(h, new PerkOffer { perk = list[n], tier = (PerkTier)tier }, tokens);
                    break;
                }
            }
        }

        /// <summary>A hero who is played on the other phone took a card.</summary>
        void Took(BrawlHero h, PerkOffer o, int tokens)
        {
            h.tokens = tokens;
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
            if (h.body == null || !h.body.safe || h.team.Out) return;
            h.Dress();
            h.body.Punch(0.3f, 0.45f);
            if (h != friend || GameFeel.Instance == null) return;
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
