using System.Collections.Generic;
using UnityEngine;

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

            /// <summary>
            /// Puts the player's own progress aside (BringBack returns it) and plays from the first match to this league.
            /// Returns the days it took.
            /// </summary>
            public static int PlayTo(int league)
            {
                string name = D.name, flag = _d.flag;
                int goal = TrophiesAt[Mathf.Clamp(league, 0, TrophiesAt.Length - 1)];
                PutAside();
                int trophies = 0, best = 0, streak = 0, duels = 0, days = 1;
                _silent = true;
                try
                {
                    D.name = name;
                    _d.flag = flag;
                    _d.trapTip = true;
                    Roll();
                    FinishTutorial(FirstHero());
                    TakeGift();
                    while (trophies < goal && duels < 5000)
                    {
                        if (duels > 0 && duels % DuelsADay == 0) NextDay(++days);
                        duels++;
                        bool won = Random.value < WinShare;
                        trophies += PlayerRank.Preview(won, trophies, false);
                        best = Mathf.Max(best, trophies);
                        streak = won ? streak + 1 : 0;
                        Fight(won);
                        _d.bestStreak = Mathf.Max(_d.bestStreak, streak);
                        // the last few matches are fresh: something is left to claim and to upgrade
                        if (trophies < goal - 40) { Collect(best); Spend(); }
                    }
                    for (int i = 0; i < Champions.Count; i++) if (i != FocusHero) BoxLookedAt(i);
                    LateRewards = LateSeason = 0;
                }
                finally { _silent = false; }
                Champions.Selected = FocusHero;
                PlayerRank.ForceStreak(streak);
                PlayerRank.Force(best);
                PlayerRank.Set(trophies);
                Save();
                return days;
            }

            /// <summary>One of the heroes the tutorial offers.</summary>
            static int FirstHero()
            {
                var some = new List<int>();
                for (int i = 0; i < Champions.Count; i++) if (Champions.Visible(i) && Tutorial.ForBeginners(i)) some.Add(i);
                return some.Count > 0 ? some[Random.Range(0, some.Count)] : 0;
            }

            /// <summary>What a match brings, and what it counts for the quests.</summary>
            static void Fight(bool won)
            {
                foreach (var sheet in new[] { _d.daily, _d.weekly })
                {
                    Add(sheet, QuestGoal.Hits, Random.Range(9, 17));
                    Add(sheet, QuestGoal.Damage, Random.Range(180, 300));
                    Add(sheet, QuestGoal.Knockouts, won ? 2 : Random.Range(0, 2));
                    Add(sheet, QuestGoal.Bonuses, Random.Range(0, 4));
                    Add(sheet, QuestGoal.Breaks, Random.Range(0, 2));
                    Add(sheet, QuestGoal.Ultis, Level(FocusHero) >= UltiLevel ? Random.Range(1, 3) : 0);
                    Add(sheet, QuestGoal.Clean, Random.value < 0.6f ? 1 : 0);
                }
                GrantMatch(won, null, Random.value < 0.15f, FocusHero);
            }

            static void NextDay(int day)
            {
                _d.day = "";
                if (day % 7 == 1) _d.week = "";
                Roll();
                Deal(_d.daily, DailyPool, DailyAlways, DailyQuests, Random.Range(1, 1000000));
                if (day % 7 == 1) Deal(_d.weekly, WeeklyPool, WeeklyAlways, WeeklyQuests, Random.Range(1, 1000000));
                if (day % Season.Days == 1) _d.passXp = _d.passFree = _d.passPaid = 0;
                TakeGift();
            }

            /// <summary>Claims everything that waits, and opens the packs.</summary>
            static void Collect(int best)
            {
                for (int k = 0; k < 2; k++)
                    for (int i = 0; i < QuestCount(k == 1); i++) ClaimQuest(k == 1, i);
                ClaimDailyBonus();
                for (int tier = 1; tier <= PassTier; tier++) ClaimPass(tier, false, out _, out _);
                for (int i = 0; i < Road.Length; i++)
                {
                    if (best < Road[i].trophies || RoadTaken(i)) continue;
                    var step = RoadAt(i);
                    PlayerProfile.Give(step.kind, step.amount);
                    _d.roadTaken |= 1 << i;
                }
                while (_d.gems >= PackTrioGems) BuyPacks(PackTrio, PackTrioGems);
                while (_d.packs > 0) OpenPack(FocusHero, out _);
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
