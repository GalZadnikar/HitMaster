using System.Collections.Generic;
using UnityEngine;

namespace DawnOfPlay.HitMaster
{
    /// <summary>One of the two in a team of the Arena mode: who plays, on which body, and everything he collected in this match.</summary>
    public class BrawlHero
    {
        public struct Owned { public Perk perk; public PerkTier tier; public float Value => perk.v[(int)tier]; }

        public BrawlTeam team;
        public int seat;
        public bool you;
        /// <summary>He is played on another phone: this one only shows what he does.</summary>
        public bool remote;
        /// <summary>A player of flesh and blood, on this phone or on another one. (Also a pretend friend of the debug panel.)</summary>
        public bool human;
        /// <summary>Host: the phone he is played on (a pretend friend: 0, nobody).</summary>
        public ulong phone;
        /// <summary>A friend: the round he is ready for, and the last one for which everybody stood on his place on his phone (0 = his stage is built).</summary>
        public int readyFor, placedFor = -1;
        /// <summary>The last round in which he paid for a card. Whoever pays for none gets a little on top (BrawlMatch.SaveTokens).</summary>
        public int bought;
        public string name, flag;
        public Fighter body;
        /// <summary>null for the player of this phone.</summary>
        public EnemyAI brain;
        public BotPerson person;
        public FighterHud bar;
        public int look;
        public int Hero => Skins.HeroIn(look);
        public ChampionDef Def => Champions.Get(Hero);

        public int tokens;
        public bool ulti;
        public readonly List<Owned> owned = new List<Owned>();
        /// <summary>The three cards on his table in this round, null = none (any more).</summary>
        public PerkOffer[] cards;
        /// <summary>K.O.s in the whole match, and those since he is a trophy hunter.</summary>
        public int kos, hunted;
        /// <summary>The last round in which this bot took its cards.</summary>
        public int shopped;

        public int Count(Perk p)
        {
            int n = 0;
            foreach (var o in owned) if (o.perk == p) n++;
            return n;
        }

        /// <summary>All of its numbers added up. 0 = he doesn't have it.</summary>
        public float Sum(string id)
        {
            float v = 0f;
            foreach (var o in owned) if (o.perk.id == id) v += o.Value;
            return v;
        }

        /// <summary>For things that come every so many seconds: two of them come more often than one.</summary>
        public float Every(string id)
        {
            float rate = 0f;
            foreach (var o in owned) if (o.perk.id == id && o.Value > 0f) rate += 1f / o.Value;
            return rate > 0f ? 1f / rate : 0f;
        }

        /// <summary>Trophy hunter: how many percent stronger he is by now.</summary>
        public float Hunt => hunted > 0 ? Sum("hunter") * hunted : 0f;

        /// <summary>MONEY TALKS: how many percent harder he hits with the tokens he has kept. It counts whole hundreds.</summary>
        public float Money => Sum("money") * Mathf.Min(MostHundreds, tokens / 100);
        public const int MostHundreds = 5;

        public void Take(PerkOffer o)
        {
            owned.Add(new Owned { perk = o.perk, tier = o.tier });
            if (o.perk.ulti) ulti = true;
        }

        /// <summary>
        /// Only here, and only for heroes who stood out in 446 fights of bots (24 Dec 2026): a bomb finds somebody more easily when there are
        /// two of them (Bombo won 64%), and Volt's beam needs time nobody gives him (38%). 1 = as everywhere else.
        /// </summary>
        static float Handicap(ChampionDef d) => d.kind == ShotKind.Lob ? 0.92f : d.kind == ShotKind.Beam ? 1.1f : 1f;

        void Tune(ref BoostMods m)
        {
            float even = Handicap(Def);
            m.damage *= even;
            m.shardDamage *= even;
            foreach (var o in owned) o.perk.act?.Invoke(ref m, o.Value);
            float hunter = 1f + Hunt * 0.01f;
            m.damage *= hunter;
            m.shardDamage *= hunter;
            m.burn *= hunter;
            m.health *= hunter;
            float money = 1f + Money * 0.01f;
            m.damage *= money;
            m.shardDamage *= money;
            if (BrawlMatch.Now != null) m.health *= 1f + BrawlMatch.RoundHealth * (BrawlMatch.Now.round - 1);
            m.size = Mathf.Clamp(m.size, 0.55f, 1.9f);
            m.reload = Mathf.Max(0.3f, m.reload);
            m.speed = Mathf.Clamp(m.speed, 0.6f, 1.7f);
        }

        /// <summary>The hero as he is now: level 1, nothing from outside, and what he collected here.</summary>
        public void Dress()
        {
            body.perks = Tune;
            body.loadout = Loadout.Basic;
            body.ultiUnlocked = ulti;
            body.SetChampion(look);
        }
    }

    public class BrawlTeam
    {
        public const int Full = 100;

        public int index;
        public string name;
        public Color color;
        public readonly BrawlHero[] heroes = new BrawlHero[2];
        public int hp = Full;
        /// <summary>Wins in a row, and all of them.</summary>
        public int streak, wins;
        /// <summary>Round by round: 1 = won, -1 = lost, 0 = rested, or fought a team that was out already.</summary>
        public readonly List<int> results = new List<int>();
        /// <summary>1 to 4 once it is decided, 0 while the team is still in.</summary>
        public int place;
        public int rests;
        /// <summary>It was not beaten yet when the player's match ended.</summary>
        public bool stillIn;
        /// <summary>One of the two owns this card.</summary>
        public bool Has(string id) => heroes[0].Sum(id) > 0f || heroes[1].Sum(id) > 0f;
        public bool Out => hp <= 0;
        public bool Yours => heroes[0].you || heroes[1].you;
        /// <summary>At least one of the two is a player. The match goes on for as long as one of these teams is in.</summary>
        public bool Human => heroes[0].human || heroes[1].human;
        public BrawlHero Mate(BrawlHero of) => heroes[1 - of.seat];
        /// <summary>Two wins in a row or more: it burns, and every win pays more.</summary>
        public bool OnFire => streak >= 2;
    }
}
