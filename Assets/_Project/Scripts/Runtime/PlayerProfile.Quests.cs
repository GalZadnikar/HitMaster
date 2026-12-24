using System;
using System.Collections.Generic;
using UnityEngine;

namespace DawnOfPlay.HitMaster
{
    /// <summary>What a quest counts. Saved by number: new ones go at the end.</summary>
    public enum QuestGoal { Duels, Wins, Hits, Damage, Knockouts, Bonuses, Breaks, Ultis, Crew, Clean, Hero }

    public struct Quest
    {
        public QuestGoal goal;
        public int need;
        public PassRewardKind kind;
        public int amount;
        /// <summary>The hero to play with, who also gets the cards (-1 = any).</summary>
        public int hero;

        public Quest(QuestGoal goal, int need, PassRewardKind kind, int amount)
        {
            this.goal = goal;
            this.need = need;
            this.kind = kind;
            this.amount = amount;
            hero = -1;
        }

        public string Title
        {
            get
            {
                string s = need == 1 ? "" : "S";
                switch (goal)
                {
                    case QuestGoal.Duels: return "FINISH " + need + " DUEL" + s;
                    case QuestGoal.Wins: return "WIN " + need + " DUEL" + s;
                    case QuestGoal.Hits: return "LAND " + need + " HIT" + s;
                    case QuestGoal.Damage: return "DEAL " + need.ToString("N0") + " DAMAGE";
                    case QuestGoal.Knockouts: return "SCORE " + need + " K.O." + (need == 1 ? "" : "s");
                    case QuestGoal.Bonuses: return "COLLECT " + need + " BONUS" + (need == 1 ? "" : "ES");
                    case QuestGoal.Breaks: return "BREAK " + need + " ENEMY BOX" + (need == 1 ? "" : "ES");
                    case QuestGoal.Ultis: return "THROW " + need + " ULTI" + s;
                    case QuestGoal.Crew: return "PLAY " + need + " CREW BATTLE" + s;
                    case QuestGoal.Clean: return need == 1 ? "FINISH A DUEL TRAP-FREE" : "FINISH " + need + " DUELS TRAP-FREE";
                    default:
                        var def = hero >= 0 && hero < Champions.Count ? Champions.Get(hero) : null;
                        return (need == 1 ? "FINISH A DUEL AS " : "FINISH " + need + " DUELS AS ") + (def != null ? def.displayName.ToUpperInvariant() : "A HERO");
                }
            }
        }
    }

    // Daily and weekly quests. Some are there every time, the rest are drawn from a pool when the day or week begins.
    // They count finished matches that count for rank, win or lose, and are claimed on the quests page. A finished quest
    // nobody claimed is paid when its day or week ends, so nothing is ever lost.
    public static partial class PlayerProfile
    {
        [Serializable]
        class QuestSheet
        {
            /// <summary>Which quests of the pool are on, what was counted so far (one number per QuestGoal), and a bit per claimed one.</summary>
            public int[] quests = new int[0], counts = new int[0];
            public int taken, hero = -1;
            public bool bonusTaken;
        }

        // ---- tuning: the first ones of a pool are always on
        const int DailyAlways = 2, WeeklyAlways = 1;
        public const int DailyQuests = 5, WeeklyQuests = 4;
        /// <summary>For finishing all quests of a day.</summary>
        public const int DailyBonusGems = 5;

        // The first two are done after one or two duels: there is always something to claim early. The others take four to six duels,
        // so the whole day is about a quarter of an hour.
        static readonly Quest[] DailyPool =
        {
            new Quest(QuestGoal.Duels, 2, PassRewardKind.Pack, 1),
            new Quest(QuestGoal.Hits, 8, PassRewardKind.Coins, 50),
            new Quest(QuestGoal.Wins, 3, PassRewardKind.Gems, 3),
            new Quest(QuestGoal.Knockouts, 6, PassRewardKind.Cards, 4),
            new Quest(QuestGoal.Damage, 800, PassRewardKind.Coins, 50),
            new Quest(QuestGoal.Bonuses, 3, PassRewardKind.Coins, 50),
            new Quest(QuestGoal.Breaks, 2, PassRewardKind.Coins, 40),
            new Quest(QuestGoal.Clean, 2, PassRewardKind.Gems, 3),
            new Quest(QuestGoal.Crew, 1, PassRewardKind.Cards, 4),
            new Quest(QuestGoal.Ultis, 3, PassRewardKind.Coins, 50),
            new Quest(QuestGoal.Hero, 1, PassRewardKind.Cards, 4),
        };
        // About 25 duels: four or five days for most, the whole week for somebody who plays four a day.
        static readonly Quest[] WeeklyPool =
        {
            new Quest(QuestGoal.Duels, 25, PassRewardKind.Pack, 3),
            new Quest(QuestGoal.Wins, 14, PassRewardKind.Gems, 12),
            new Quest(QuestGoal.Hits, 250, PassRewardKind.Coins, 300),
            new Quest(QuestGoal.Knockouts, 35, PassRewardKind.Cards, 15),
            new Quest(QuestGoal.Damage, 6000, PassRewardKind.Coins, 300),
            new Quest(QuestGoal.Bonuses, 18, PassRewardKind.Coins, 250),
            new Quest(QuestGoal.Crew, 6, PassRewardKind.Cards, 15),
            new Quest(QuestGoal.Clean, 14, PassRewardKind.Gems, 10),
        };

        static readonly int Goals = Enum.GetValues(typeof(QuestGoal)).Length;

        /// <summary>Rewards of an earlier day or week that were paid just now because nobody claimed them. Set to 0 once shown.</summary>
        public static int LateRewards;

        static QuestSheet Sheet(bool weekly) => weekly ? D.weekly : D.daily;

        /// <summary>New day or week, or a save from before there was a pool. 'late' = what was finished but not claimed.</summary>
        static void RollQuests(bool newDay, bool newWeek)
        {
            var late = new List<Quest>();
            if (newDay) Leftovers(_d.daily, DailyPool, true, late);
            if (newWeek) Leftovers(_d.weekly, WeeklyPool, false, late);
            if (newDay || _d.daily.quests.Length == 0)
            {
                Deal(_d.daily, DailyPool, DailyAlways, DailyQuests, DateTime.Now.Year * 400 + DateTime.Now.DayOfYear);
                Add(_d.daily, QuestGoal.Duels, _d.dayFinishes);
                Add(_d.daily, QuestGoal.Hits, _d.dayHits);
                _d.daily.taken = (_d.dayFinishPaid ? 1 : 0) | (_d.dayHitsPaid ? 2 : 0);
            }
            if (newWeek || _d.weekly.quests.Length == 0)
            {
                Deal(_d.weekly, WeeklyPool, WeeklyAlways, WeeklyQuests, DateTime.Now.Year * 400 + DateTime.Now.DayOfYear + 7919);
                Add(_d.weekly, QuestGoal.Duels, _d.weekFinishes);
                _d.weekly.taken = _d.weekPaid ? 1 : 0;
            }
            foreach (var q in late) Pay(q);
            LateRewards += late.Count;
        }

        static void Leftovers(QuestSheet sheet, Quest[] pool, bool withBonus, List<Quest> late)
        {
            bool all = sheet.quests.Length > 0;
            for (int i = 0; i < sheet.quests.Length; i++)
            {
                var q = Read(sheet, pool, i);
                bool done = Have(sheet, q.goal) >= q.need;
                if (done && (sheet.taken >> i & 1) == 0) late.Add(q);
                all &= done;
            }
            if (withBonus && all && !sheet.bonusTaken) late.Add(new Quest(QuestGoal.Duels, 0, PassRewardKind.Gems, DailyBonusGems));
        }

        static void Deal(QuestSheet sheet, Quest[] pool, int always, int count, int seed)
        {
            var picked = new List<int>();
            var rest = new List<int>();
            bool ulti = false;
            int heroes = 0;
            for (int i = 0; i < _d.heroOwned.Length; i++)
            {
                if (!Has(i)) continue;
                heroes++;
                ulti |= _d.heroLevel[i] >= UltiLevel;
            }
            for (int i = 0; i < pool.Length; i++)
            {
                if (i < always) picked.Add(i);
                else if (pool[i].goal == QuestGoal.Ultis && !ulti) continue;      // nobody can throw one yet
                else if (pool[i].goal == QuestGoal.Hero && heroes < 2) continue;  // no other hero to play
                else rest.Add(i);
            }
            var dice = new System.Random(seed);
            while (picked.Count < count && rest.Count > 0)
            {
                int k = dice.Next(rest.Count);
                picked.Add(rest[k]);
                rest.RemoveAt(k);
            }
            sheet.quests = picked.ToArray();
            sheet.counts = new int[Goals];
            sheet.taken = 0;
            sheet.hero = -1;
            sheet.bonusTaken = false;
        }

        static Quest Read(QuestSheet sheet, Quest[] pool, int index)
        {
            var q = pool[Mathf.Clamp(sheet.quests[index], 0, pool.Length - 1)];
            if (q.goal != QuestGoal.Hero)
            {
                if (q.kind == PassRewardKind.Cards) q.amount = CardAmount(q.amount, FocusHero);
                return q;
            }
            // one of your heroes other than the one you play: a reason to try them
            if (sheet.hero < 0 && Champions.Count > 0) sheet.hero = HeroOfDay(DateTime.Now.DayOfYear * 5 + 2, Champions.Selected);
            q.hero = sheet.hero;
            if (q.kind == PassRewardKind.Cards && q.hero >= 0) q.amount = CardAmount(q.amount, q.hero);
            return q;
        }

        static int Have(QuestSheet sheet, QuestGoal goal) => (int)goal < sheet.counts.Length ? sheet.counts[(int)goal] : 0;

        static void Add(QuestSheet sheet, QuestGoal goal, int count)
        {
            if (sheet.counts.Length < Goals) Array.Resize(ref sheet.counts, Goals);
            sheet.counts[(int)goal] += Mathf.Max(0, count);
        }

        static void Pay(Quest q)
        {
            if (q.kind != PassRewardKind.Cards || q.hero < 0) { Give(q.kind, q.amount); return; }
            int spare = 0;
            AddCards(q.hero, q.amount, ref spare);
            _d.coins += spare;
        }

        // ---- for the quests page

        public static int QuestCount(bool weekly) => Sheet(weekly).quests.Length;
        public static Quest QuestAt(bool weekly, int index) => Read(Sheet(weekly), weekly ? WeeklyPool : DailyPool, index);
        public static int QuestHave(bool weekly, int index) => Have(Sheet(weekly), QuestAt(weekly, index).goal);
        public static bool QuestDone(bool weekly, int index) => QuestHave(weekly, index) >= QuestAt(weekly, index).need;
        public static bool QuestTaken(bool weekly, int index) => (Sheet(weekly).taken >> index & 1) == 1;
        public static bool QuestReady(bool weekly, int index) => index >= 0 && index < QuestCount(weekly) && QuestDone(weekly, index) && !QuestTaken(weekly, index);

        /// <summary>Quests of today that are finished, claimed or not.</summary>
        public static int DailyDone
        {
            get
            {
                int n = 0;
                for (int i = 0; i < QuestCount(false); i++) if (QuestDone(false, i)) n++;
                return n;
            }
        }
        public static bool DailyBonusTaken => D.daily.bonusTaken;
        public static bool DailyBonusReady => !DailyBonusTaken && DailyDone >= QuestCount(false);

        public static int QuestsToClaim
        {
            get
            {
                int n = DailyBonusReady ? 1 : 0;
                for (int i = 0; i < QuestCount(false); i++) if (QuestReady(false, i)) n++;
                for (int i = 0; i < QuestCount(true); i++) if (QuestReady(true, i)) n++;
                return n;
            }
        }

        public static bool ClaimQuest(bool weekly, int index)
        {
            if (!QuestReady(weekly, index)) return false;
            Pay(QuestAt(weekly, index));
            Sheet(weekly).taken |= 1 << index;
            Save();
            return true;
        }

        public static bool ClaimDailyBonus()
        {
            if (!DailyBonusReady) return false;
            Give(PassRewardKind.Gems, DailyBonusGems);
            _d.daily.bonusTaken = true;
            Save();
            return true;
        }

        /// <summary>Counts a finished match for all quests and lists the ones it completed.</summary>
        static void CountQuests(bool won, MatchStats stats, bool crew, int hero, List<RewardLine> lines)
        {
            var before = new HashSet<int>();
            for (int k = 0; k < 2; k++)
                for (int i = 0; i < QuestCount(k == 1); i++) if (QuestDone(k == 1, i)) before.Add(k * 100 + i);

            foreach (var sheet in new[] { _d.daily, _d.weekly })
            {
                Add(sheet, QuestGoal.Duels, 1);
                Add(sheet, QuestGoal.Wins, won ? 1 : 0);
                Add(sheet, QuestGoal.Crew, crew ? 1 : 0);
                Add(sheet, QuestGoal.Hero, hero >= 0 && hero == sheet.hero ? 1 : 0);
                if (stats == null) continue;
                Add(sheet, QuestGoal.Hits, stats.player.hits);
                Add(sheet, QuestGoal.Damage, Mathf.RoundToInt(stats.player.damage));
                Add(sheet, QuestGoal.Knockouts, stats.player.kills);
                Add(sheet, QuestGoal.Bonuses, stats.player.boosters);
                Add(sheet, QuestGoal.Breaks, stats.player.denies);
                Add(sheet, QuestGoal.Ultis, stats.ownUltis);
                Add(sheet, QuestGoal.Clean, stats.ownTraps == 0 ? 1 : 0);
            }

            for (int k = 0; k < 2; k++)
                for (int i = 0; i < QuestCount(k == 1); i++)
                    if (QuestReady(k == 1, i) && !before.Contains(k * 100 + i))
                    {
                        var q = QuestAt(k == 1, i);
                        lines.Add(new RewardLine { name = "QUEST DONE", kind = q.kind, amount = q.amount, later = true });
                    }
        }
    }
}
