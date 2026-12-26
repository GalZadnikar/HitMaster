using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace DawnOfPlay.HitMaster
{
    // For the debug panel (DEBUG > PLAYER): a whole history of normal playing in one go, up to a rank. It uses the game's own rewards,
    // packs, quests, prices and upgrades, so whatever is changed there also changes what a player has at a rank.
    public static partial class PlayerProfile
    {
        public static partial class Cheat
        {
            /// <summary>Where in each league the player ends up: a while after getting there.</summary>
            static readonly int[] TrophiesAt = { 75, 250, 560, 1000, 1600, 2300 };
            /// <summary>How a normal player plays: duels a day, and how many of them he wins.</summary>
            const int DuelsADay = 6;
            const float WinShare = 0.58f;
            /// <summary>How many of his duels he plays in the event while it is open.</summary>
            const float EventShare = 0.5f;

            /// <summary>
            /// Puts the player's own progress aside (BringBack returns it) and plays from the first match to this league.
            /// Returns the days it took.
            /// </summary>
            public static int PlayTo(int league)
            {
                string name = D.name, flag = _d.flag;
                int goal = TrophiesAt[Mathf.Clamp(league, 0, TrophiesAt.Length - 1)];
                PutAside();
                var life = new Life();
                _silent = true;
                try
                {
                    D.name = name;
                    _d.flag = flag;
                    Live(life, DuelsADay, WinShare, goal, int.MaxValue, null);
                    for (int i = 0; i < Champions.Count; i++) if (i != FocusHero) BoxLookedAt(i);
                    LateRewards = LateSeason = LateEvent = 0;
                }
                finally { _silent = false; }
                Champions.Selected = FocusHero;
                PlayerRank.ForceStreak(life.streak);
                PlayerRank.Force(life.best);
                PlayerRank.Set(life.trophies);
                Save();
                return life.day;
            }

            /// <summary>Where such a player is, and what he has earned and spent so far.</summary>
            public class Life
            {
                public int day = 1, duels, trophies, best, streak, spent;
                /// <summary>Everything that was ever in his purse.</summary>
                public int Earned => _d.coins + spent;
            }

            /// <summary>
            /// Plays from the first match on, day by day, until he has this many trophies or the last day is over.
            /// 'evening' is called at the end of every day.
            /// </summary>
            static void Live(Life life, int duelsADay, float wins, int goal, int lastDay, Action<Life> evening)
            {
                D.trapTip = true;
                Roll();
                Deal(QuestSpan.Month, Random.Range(1, 1000000));    // a full month, whatever the date is today
                FinishTutorial(FirstHero());
                TakeGift();
                TakeFreePack();
                while (life.trophies < goal && life.duels < 20000)
                {
                    if (life.duels > 0 && life.duels % duelsADay == 0)
                    {
                        evening?.Invoke(life);
                        if (life.day >= lastDay) return;
                        NextDay(++life.day);
                    }
                    life.duels++;
                    bool won = Random.value < wins;
                    life.trophies += PlayerRank.Preview(won, life.trophies, false);
                    life.best = Mathf.Max(life.best, life.trophies);
                    life.streak = won ? life.streak + 1 : 0;
                    Fight(won, EventDay(life.day) && _d.matches >= GameEvent.FromDuels && Random.value < EventShare, life.streak);
                    _d.bestStreak = Mathf.Max(_d.bestStreak, life.streak);
                    // the last few matches are fresh: something is left to claim and to upgrade
                    if (goal < int.MaxValue && life.trophies >= goal - 40) continue;
                    Collect(life.best);
                    int before = _d.coins;
                    Spend();
                    life.spent += Mathf.Max(0, before - _d.coins);
                }
            }

#if UNITY_EDITOR
            /// <summary>
            /// For balancing (HitMaster > Balance > Progression report): the averages of some players who play like this from their first
            /// day on, as a table. Uses the real rewards and prices. The player's own progress is put aside and comes back.
            /// </summary>
            public static string Report(int duelsADay, float wins, int days, int players, int[] shown)
            {
                bool aside = HasAside;
                if (aside) return "Bring back your own progress first (DEBUG > PLAYER).";
                PutAside();
                var sum = new Dictionary<int, float[]>();
                var when = new Dictionary<string, List<int>>();
                void Note(string what, int day)
                {
                    if (!when.TryGetValue(what, out var list)) when[what] = list = new List<int>();
                    list.Add(day);
                }
                try
                {
                    for (int k = 0; k < players; k++)
                    {
                        _d = null;
                        _silent = true;
                        PlayerPrefs.DeleteKey(Key);
                        var seen = new HashSet<string>();
                        int first = -1;
                        void Once(string what, bool now, int day) { if (now && seen.Add(what)) Note(what, day); }
                        Live(new Life(), duelsADay, wins, int.MaxValue, days, life =>
                        {
                            if (first < 0) first = _d.focusHero;
                            int own = 0, top = 0, levels = 0;
                            for (int i = 0; i < Champions.Count; i++)
                            {
                                if (!Has(i)) continue;
                                own++;
                                levels += _d.heroLevel[i];
                                if (_d.heroLevel[i] >= MaxLevel) top++;
                            }
                            for (int l = 2; l <= MaxLevel; l++) Once("first hero level " + l, _d.heroLevel[first] >= l, life.day);
                            for (int n = 2; n <= 7; n++) Once("hero " + n, own >= n, life.day);
                            for (int n = 1; n <= 7; n++) Once("heroes at the top: " + n, top >= n, life.day);
                            for (int i = 1; i < PlayerRank.Leagues.Length; i++) Once(PlayerRank.Leagues[i].name, life.best >= PlayerRank.Leagues[i].from, life.day);
                            Once("season pass finished", PassTier >= PlayerProfile.PassTiers, life.day);
                            Once("first skin", _d.skins.Length > 0, life.day);
                            Once("event finished", _d.eventStars >= EventAt[EventAt.Length - 1], life.day);
                            if (Array.IndexOf(shown, life.day) < 0) return;
                            if (!sum.TryGetValue(life.day, out var row)) sum[life.day] = row = new float[9];
                            float[] now = { own, _d.heroLevel[first], levels, top, _d.coins, life.Earned, _d.gems, _d.skins.Length, life.best };
                            for (int i = 0; i < row.Length; i++) row[i] += now[i] / players;
                        });
                    }
                }
                finally
                {
                    _silent = false;
                    LateRewards = LateSeason = LateEvent = 0;
                    BringBack();
                }
                var text = new System.Text.StringBuilder();
                text.AppendLine(duelsADay + " duels a day, " + Mathf.RoundToInt(wins * 100f) + "% won (" + players + " players)");
                text.AppendLine("  day   heroes   first hero   all levels   at the top   coins left   coins so far   gems left   skins   best trophies");
                foreach (int day in shown)
                    if (sum.TryGetValue(day, out var r))
                        text.AppendLine(string.Format("  {0,3}   {1,6:0.0}   {2,10:0.0}   {3,10:0}   {4,10:0.0}   {5,10:0}   {6,12:0}   {7,9:0}   {8,5:0.0}   {9,13:0}", day, r[0], r[1], r[2], r[3], r[4], r[5], r[6], r[7], r[8]));
                foreach (var pair in when)
                {
                    pair.Value.Sort();
                    text.Append("  " + pair.Key + ": " + (pair.Value.Count * 2 > players ? "day " + pair.Value[players / 2] : "-") + ";");
                }
                return text.AppendLine().ToString();
            }
#endif

            /// <summary>One of the heroes the tutorial offers.</summary>
            static int FirstHero()
            {
                var some = new List<int>();
                for (int i = 0; i < Champions.Count; i++) if (Champions.Visible(i) && Tutorial.ForBeginners(i)) some.Add(i);
                return some.Count > 0 ? some[Random.Range(0, some.Count)] : 0;
            }

            /// <summary>What a match brings, and what it counts for the quests.</summary>
            static void Fight(bool won, bool inEvent, int streak)
            {
                foreach (var span in QuestSpans)
                {
                    var sheet = SheetIn(_d, span);
                    Add(sheet, QuestGoal.Hits, Random.Range(9, 17));
                    Add(sheet, QuestGoal.Damage, Random.Range(180, 300));
                    Add(sheet, QuestGoal.Knockouts, won ? 2 : Random.Range(0, 2));
                    Add(sheet, QuestGoal.Bonuses, Random.Range(0, 4));
                    Add(sheet, QuestGoal.Breaks, Random.Range(0, 2));
                    Add(sheet, QuestGoal.Ultis, Level(FocusHero) >= UltiLevel ? Random.Range(1, 3) : 0);
                    Add(sheet, QuestGoal.Clean, Random.value < 0.6f ? 1 : 0);
                }
                GrantMatch(won, null, !inEvent && Random.value < 0.15f, FocusHero, inEvent, streak);
            }

            /// <summary>The event is open: a week, then away for a week.</summary>
            static bool EventDay(int day) => (day - 1) % (GameEvent.OpenDays + GameEvent.AwayDays) < GameEvent.OpenDays;

            static void NextDay(int day)
            {
                if ((day - 1) % (GameEvent.OpenDays + GameEvent.AwayDays) == 0) _d.eventStars = _d.eventTaken = 0;
                _d.eventDay = "";
                _d.day = "";
                if (day % 7 == 1) _d.week = "";
                if (day % 30 == 1) _d.month = "";
                Roll();
                Deal(QuestSpan.Day, Random.Range(1, 1000000));
                if (day % 7 == 1) Deal(QuestSpan.Week, Random.Range(1, 1000000));
                if (day % 30 == 1) Deal(QuestSpan.Month, Random.Range(1, 1000000));
                if (day % Season.Days == 1) _d.passXp = _d.passFree = _d.passPaid = 0;
                TakeGift();
                TakeFreePack();
            }

            /// <summary>Claims everything that waits, and opens the packs.</summary>
            static void Collect(int best)
            {
                foreach (var span in QuestSpans)
                    for (int i = 0; i < QuestCount(span); i++) ClaimQuest(span, i);
                ClaimDailyBonus();
                for (int tier = 1; tier <= PassTier; tier++) ClaimPass(tier, false, out _, out _);
                for (int step = 0; step < EventSteps; step++) ClaimEvent(step);
                for (int i = 0; i < Road.Length; i++)
                {
                    if (best < Road[i].trophies || RoadTaken(i)) continue;
                    var step = RoadAt(i);
                    PlayerProfile.Give(step.kind, step.amount);
                    _d.roadTaken |= 1 << i;
                }
                // gems: now and then a skin for a hero he has, otherwise packs
                while (_d.gems >= 120)
                    if (Random.value < 0.5f || !BuyDaySkin()) BuyPacks(PackTrio, PackTrioGems);
                    else _d.daySkin = "";
                while (_d.packs > 0) OpenPacks(FocusHero, 1, out _);
            }

            /// <summary>The hero he plays comes first, then a new hero, then the others.</summary>
            static void Spend()
            {
                Raise(FocusHero, 0);
                int cheapest = -1;
                for (int i = 0; i < Champions.Count; i++)
                    if (CanUnlock(i) && (cheapest < 0 || UnlockCost(i) < UnlockCost(cheapest))) cheapest = i;
                if (cheapest >= 0 && Unlock(cheapest) && Random.value < 0.4f) FocusHero = cheapest;
                for (int i = 0; i < Champions.Count; i++) if (Owned(i) && i != FocusHero) Raise(i, 150);
                // rich: cards from the shop. And whoever has a hero at the top plays another one
                while (_d.coins > 1200 && BuyBundle(FocusHero)) { }
                if (_d.coins > 1200) BuyDeal();
                if (Level(FocusHero) < MaxLevel || Random.value > 0.25f) return;
                int next = Random.Range(0, Champions.Count);
                if (Owned(next) && Level(next) < MaxLevel) FocusHero = next;
            }

            /// <summary>Upgrades while cards and coins last, keeps some coins, and picks power-ups.</summary>
            static void Raise(int hero, int keep)
            {
                while (CanUpgrade(hero) && _d.coins - CoinCost(Level(hero)) >= keep) Upgrade(hero);
                for (int step = StepToPick(hero); step >= 0; step = StepToPick(hero))
                    if (!PickBoost(hero, step, Random.Range(1, 3))) break;
            }
        }
    }
}
