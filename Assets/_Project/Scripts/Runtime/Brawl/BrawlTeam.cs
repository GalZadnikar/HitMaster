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
        public PerkOffer[] shop;
        public int kos;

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

        public void Take(PerkOffer o)
        {
            owned.Add(new Owned { perk = o.perk, tier = o.tier });
            if (o.perk.ulti) ulti = true;
        }

        void Tune(ref BoostMods m)
        {
            foreach (var o in owned) o.perk.act?.Invoke(ref m, o.Value);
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
        /// <summary>1 to 4 once it is decided, 0 while the team is still in.</summary>
        public int place;
        public int rests;
        public bool Out => hp <= 0;
        public bool Yours => heroes[0].you;
        /// <summary>Two wins in a row or more: it burns, and every win pays more.</summary>
        public bool OnFire => streak >= 2;
    }
}
