using System;
using System.Collections.Generic;
using UnityEngine;

namespace DawnOfPlay.HitMaster
{
    /// <summary>What a quest counts. Saved by number: new ones go at the end.</summary>
    public enum QuestGoal { Duels, Wins, Hits, Damage, Knockouts, Bonuses, Breaks, Ultis, Crew, Clean, Hero, Days }

    /// <summary>How long a quest runs: until midnight, until Sunday, until the last day of the month.</summary>
    public enum QuestSpan { Day, Week, Month }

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
                    case QuestGoal.Days: return "PLAY ON " + need + " DAY" + s;
                    case QuestGoal.Duels: return "FINISH " + need + " DUEL" + s;
                    case QuestGoal.Wins: return "WIN " + need + " DUEL" + s;
                    case QuestGoal.Hits: return "LAND " + need.ToString("N0") + " HIT" + s;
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

    // Daily, weekly and monthly quests. Some are there every time, the rest are drawn from a pool when the day, week or month begins.
    // They count finished matches that count for rank, win or lose, and are claimed on the quests page. A finished quest
    // nobody claimed is paid when its day, week or month ends, so nothing is ever lost.
    public static partial class PlayerProfile
    {
        [Serializable]
        class QuestSheet
        {
            /// <summary>Which quests of the pool are on, what was counted so far (one number per QuestGoal), and a bit per claimed one.</summary>
            public int[] quests = new int[0], counts = new int[0];
            public int taken, hero = -1;
            public bool bonusTaken;
            /// <summary>Percent of a full set, in what there is to do and in what it brings. Less for whoever begins late in a month.</summary>
            public int share = 100;
        }

        // ---- tuning: the first ones of a pool are always on
        const int DailyAlways = 2, WeeklyAlways = 1, MonthlyAlways = 2;
        const int DailyQuests = 5, WeeklyQuests = 4, MonthlyQuests = 4;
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
        // About 100 duels: three or four a day. The first two are the reason to come back all month long.
        static readonly Quest[] MonthlyPool =
        {
            new Quest(QuestGoal.Days, 15, PassRewardKind.Gems, 40),
            new Quest(QuestGoal.Duels, 100, PassRewardKind.Pack, 8),
            new Quest(QuestGoal.Wins, 55, PassRewardKind.Gems, 25),
            new Quest(QuestGoal.Hits, 1000, PassRewardKind.Coins, 600),
            new Quest(QuestGoal.Knockouts, 130, PassRewardKind.Cards, 30),
            new Quest(QuestGoal.Damage, 25000, PassRewardKind.Coins, 600),
            new Quest(QuestGoal.Bonuses, 75, PassRewardKind.Coins, 500),
            new Quest(QuestGoal.Crew, 20, PassRewardKind.Cards, 30),
            new Quest(QuestGoal.Clean, 55, PassRewardKind.Gems, 25),
            new Quest(QuestGoal.Ultis, 80, PassRewardKind.Coins, 500),
        };

        static readonly int Goals = Enum.GetValues(typeof(QuestGoal)).Length;

        /// <summary>Rewards of an earlier day, week or month that were paid just now because nobody claimed them. Set to 0 once shown.</summary>
        public static int LateRewards;

        /// <summary>In the order they stand on the quests page.</summary>
        public static readonly QuestSpan[] QuestSpans = { QuestSpan.Day, QuestSpan.Week, QuestSpan.Month };

        static QuestSheet Sheet(QuestSpan span) => SheetIn(D, span);
        static QuestSheet SheetIn(Data d, QuestSpan span) => span == QuestSpan.Day ? d.daily : span == QuestSpan.Week ? d.weekly : d.monthly;
        static Quest[] Pool(QuestSpan span) => span == QuestSpan.Day ? DailyPool : span == QuestSpan.Week ? WeeklyPool : MonthlyPool;
        static int Always(QuestSpan span) => span == QuestSpan.Day ? DailyAlways : span == QuestSpan.Week ? WeeklyAlways : MonthlyAlways;
        /// <summary>How many quests there are at a time.</summary>
        public static int QuestsPer(QuestSpan span) => span == QuestSpan.Day ? DailyQuests : span == QuestSpan.Week ? WeeklyQuests : MonthlyQuests;

        /// <summary>
        /// A new player in the last week of a month could never finish 100 duels: his first set is as small as what is left of the month,
        /// and so are its rewards. The next month is a full one. (Never more than the days that are left, see Read.)
        /// </summary>
        static int MonthShare
        {
            get
            {
                int all = DateTime.DaysInMonth(DateTime.Now.Year, DateTime.Now.Month), left = DaysLeftThisMonth;
                return left * 4 >= all * 3 ? 100 : Mathf.CeilToInt(left * 10f / all) * 10;
            }
        }

        /// <summary>New day, week or month, or a save from before there was a pool. 'late' = what was finished but not claimed.</summary>
        static void RollQuests(bool newDay, bool newWeek, bool newMonth, bool firstMonth)
        {
            var late = new List<Quest>();
            if (newDay) Leftovers(QuestSpan.Day, late);
            if (newWeek) Leftovers(QuestSpan.Week, late);
            if (newMonth) Leftovers(QuestSpan.Month, late);
            if (newDay || _d.daily.quests.Length == 0)
            {
                Deal(QuestSpan.Day, DateTime.Now.Year * 400 + DateTime.Now.DayOfYear);
                Add(_d.daily, QuestGoal.Duels, _d.dayFinishes);
                Add(_d.daily, QuestGoal.Hits, _d.dayHits);
                _d.daily.taken = (_d.dayFinishPaid ? 1 : 0) | (_d.dayHitsPaid ? 2 : 0);
            }
            if (newWeek || _d.weekly.quests.Length == 0)
            {
                Deal(QuestSpan.Week, DateTime.Now.Year * 400 + DateTime.Now.DayOfYear + 7919);
                Add(_d.weekly, QuestGoal.Duels, _d.weekFinishes);
                _d.weekly.taken = _d.weekPaid ? 1 : 0;
            }
            if (newMonth || _d.monthly.quests.Length == 0)
            {
                Deal(QuestSpan.Month, DateTime.Now.Year * 12 + DateTime.Now.Month + 104729);
                _d.monthly.share = MonthShare;
                // whoever played before there were monthly quests: this week counts already
                if (firstMonth)
                    for (int i = 0; i < _d.weekly.counts.Length; i++) Add(_d.monthly, (QuestGoal)i, _d.weekly.counts[i]);
                if (Have(_d.daily, QuestGoal.Duels) > 0 && Have(_d.monthly, QuestGoal.Days) == 0) Add(_d.monthly, QuestGoal.Days, 1);
            }
            foreach (var q in late) Pay(q);
            LateRewards += late.Count;
        }

        static void Leftovers(QuestSpan span, List<Quest> late)
        {
            var sheet = SheetIn(_d, span);
            bool all = sheet.quests.Length > 0;
            for (int i = 0; i < sheet.quests.Length; i++)
            {
                var q = Read(sheet, Pool(span), i);
                bool done = Have(sheet, q.goal) >= q.need;
                if (done && (sheet.taken >> i & 1) == 0) late.Add(q);
                all &= done;
            }
            if (span == QuestSpan.Day && all && !sheet.bonusTaken) late.Add(new Quest(QuestGoal.Duels, 0, PassRewardKind.Gems, DailyBonusGems));
        }

        static void Deal(QuestSpan span, int seed)
        {
            var sheet = SheetIn(_d, span);
            var pool = Pool(span);
            int always = Always(span), count = QuestsPer(span);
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
            sheet.share = 100;
        }

        /// <summary>A part of a quest in numbers that are easy to read: 40 K.O.s, not 39. The reward is rounded up.</summary>
        static Quest Smaller(Quest q, int percent)
        {
            float k = percent * 0.01f;
            float need = q.need * k;
            int step = need >= 1000f ? 100 : need >= 100f ? 10 : need >= 12f ? 5 : 1;
            q.need = Mathf.Max(1, q.goal == QuestGoal.Days ? Mathf.FloorToInt(need) : Mathf.RoundToInt(need / step) * step);
            int round = q.kind == PassRewardKind.Coins ? 50 : q.kind == PassRewardKind.Gems ? 5 : 1;
            q.amount = Mathf.Max(1, Mathf.CeilToInt(q.amount * k / round - 0.001f) * round);
            return q;
        }

        static Quest Read(QuestSheet sheet, Quest[] pool, int index)
        {
            var q = pool[Mathf.Clamp(sheet.quests[index], 0, pool.Length - 1)];
            if (sheet.share > 0 && sheet.share < 100) q = Smaller(q, sheet.share);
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

        public static int QuestCount(QuestSpan span) => Sheet(span).quests.Length;
        public static Quest QuestAt(QuestSpan span, int index) => Read(Sheet(span), Pool(span), index);
        public static int QuestHave(QuestSpan span, int index) => Have(Sheet(span), QuestAt(span, index).goal);
        public static bool QuestDone(QuestSpan span, int index) => QuestHave(span, index) >= QuestAt(span, index).need;
        public static bool QuestTaken(QuestSpan span, int index) => (Sheet(span).taken >> index & 1) == 1;
        public static bool QuestReady(QuestSpan span, int index) => index >= 0 && index < QuestCount(span) && QuestDone(span, index) && !QuestTaken(span, index);

        /// <summary>Quests of today that are finished, claimed or not.</summary>
        public static int DailyDone
        {
            get
            {
                int n = 0;
                for (int i = 0; i < QuestCount(QuestSpan.Day); i++) if (QuestDone(QuestSpan.Day, i)) n++;
                return n;
            }
        }
        public static bool DailyBonusTaken => D.daily.bonusTaken;
        public static bool DailyBonusReady => !DailyBonusTaken && DailyDone >= QuestCount(QuestSpan.Day);

        public static int QuestsToClaim
        {
            get
            {
                int n = DailyBonusReady ? 1 : 0;
                foreach (var span in QuestSpans)
                    for (int i = 0; i < QuestCount(span); i++) if (QuestReady(span, i)) n++;
                return n;
            }
        }

        public static bool ClaimQuest(QuestSpan span, int index)
        {
            if (!QuestReady(span, index)) return false;
            Pay(QuestAt(span, index));
            Sheet(span).taken |= 1 << index;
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
            foreach (var span in QuestSpans)
                for (int i = 0; i < QuestCount(span); i++) if (QuestDone(span, i)) before.Add((int)span * 100 + i);

            bool firstToday = Have(_d.daily, QuestGoal.Duels) == 0;
            foreach (var span in QuestSpans)
            {
                var sheet = SheetIn(_d, span);
                Add(sheet, QuestGoal.Days, firstToday ? 1 : 0);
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

            foreach (var span in QuestSpans)
                for (int i = 0; i < QuestCount(span); i++)
                    if (QuestReady(span, i) && !before.Contains((int)span * 100 + i))
                    {
                        var q = QuestAt(span, i);
                        lines.Add(new RewardLine { name = "QUEST DONE", kind = q.kind, amount = q.amount, later = true });
                    }
        }
    }
}
