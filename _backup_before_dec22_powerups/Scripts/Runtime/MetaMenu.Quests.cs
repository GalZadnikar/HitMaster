using System;
using System.Collections.Generic;
using UnityEngine;

namespace DawnOfPlay.HitMaster
{
    // The quests page: the day's progress with a bonus on top, then today's and this week's quests, one row each.
    // A finished quest turns gold and is claimed like a rank or season reward. PlayerProfile.Quests has the rules.
    public partial class MetaMenu
    {
        [Tooltip("One picture per QuestGoal, in the same order. A hero quest shows the hero instead.")]
        public Sprite[] questIcons;
        const string Log = "Quests/View/Content/", DayBonus = "Quests/Banner/Bonus";

        static string QuestRow(bool weekly, int index) => Log + (weekly ? "Week" : "Day") + index;

        /// <summary>One row per quest from the template; which quest it shows can change with the day.</summary>
        void BuildQuests()
        {
            var template = T(Log + "Row");
            if (!template) return;
            foreach (bool weekly in new[] { false, true })
                for (int i = 0; i < (weekly ? PlayerProfile.WeeklyQuests : PlayerProfile.DailyQuests); i++)
                {
                    int index = i;
                    bool week = weekly;
                    var row = Instantiate(template, template.parent);
                    row.name = (week ? "Week" : "Day") + i;
                    Click(QuestRow(week, i), () => TapQuest(week, index));
                }
            Click(DayBonus, () =>
            {
                if (PlayerProfile.DailyBonusReady) Claim(DayBonus, PassRewardKind.Gems, PlayerProfile.DailyBonusGems, PlayerProfile.ClaimDailyBonus);
                else if (PlayerProfile.DailyBonusTaken) Toast("Already claimed");
                else Refuse(DayBonus, "Finish all of today's quests first");
            });
            Click("Quests/Claim", ClaimQuests);
        }

        void TapQuest(bool weekly, int index)
        {
            string row = QuestRow(weekly, index);
            if (PlayerProfile.QuestReady(weekly, index))
            {
                var q = PlayerProfile.QuestAt(weekly, index);
                Claim(row, q.kind, q.amount, () => PlayerProfile.ClaimQuest(weekly, index));
                if (q.kind == PassRewardKind.Cards && q.hero >= 0) Toast("+" + q.amount + " " + Champions.Get(q.hero).displayName + " cards");
            }
            else if (PlayerProfile.QuestTaken(weekly, index)) Toast("Already claimed");
            else Toast("Play ranked duels, win or lose they count");
        }

        void ClaimQuests()
        {
            var got = new List<Claimed>();
            foreach (bool weekly in new[] { false, true })
                for (int i = 0; i < PlayerProfile.QuestCount(weekly); i++)
                {
                    if (!PlayerProfile.QuestReady(weekly, i)) continue;
                    int index = i;
                    bool week = weekly;
                    var q = PlayerProfile.QuestAt(week, index);
                    got.Add(new Claimed { cell = QuestRow(week, index), kind = q.kind, amount = q.amount, take = () => PlayerProfile.ClaimQuest(week, index) });
                }
            if (PlayerProfile.DailyBonusReady)
                got.Add(new Claimed { cell = DayBonus, kind = PassRewardKind.Gems, amount = PlayerProfile.DailyBonusGems, take = PlayerProfile.ClaimDailyBonus });
            ClaimMany(got, "Quests/View", "Play duels to finish a quest");
        }

        /// <summary>To claim first, then open, then done. Only when the page opens, so nothing jumps under a finger.</summary>
        void SortQuests()
        {
            foreach (bool weekly in new[] { false, true })
            {
                var head = T(Log + (weekly ? "WeekHead" : "TodayHead"));
                if (!head) return;
                head.SetAsLastSibling();
                for (int turn = 0; turn < 3; turn++)
                    for (int i = 0; i < PlayerProfile.QuestCount(weekly); i++)
                    {
                        int place = PlayerProfile.QuestReady(weekly, i) ? 0 : PlayerProfile.QuestTaken(weekly, i) ? 2 : 1;
                        var row = T(QuestRow(weekly, i));
                        if (place == turn && row) row.SetAsLastSibling();
                    }
            }
        }

        void PaintQuests()
        {
            int ready = PlayerProfile.QuestsToClaim;
            Alert("Home/Quests/Alert", ready > 0 ? ready.ToString() : null);

            // ---- the day's bonus
            int done = PlayerProfile.DailyDone, all = PlayerProfile.QuestCount(false);
            bool bonus = PlayerProfile.DailyBonusReady, had = PlayerProfile.DailyBonusTaken;
            Txt("Quests/Banner/Note", had ? "ALL DONE FOR TODAY!" : bonus ? "CLAIM YOUR BONUS!" : "FINISH ALL " + all + " FOR A BONUS");
            Bar("Quests/Banner/Bar/Fill", done / (float)Mathf.Max(1, all));
            Txt("Quests/Banner/Bar/Count", done + " / " + all);
            Txt(DayBonus + "/Amount", PlayerProfile.DailyBonusGems.ToString());
            PaintClaim(DayBonus, bonus, had);
            Show(DayBonus + "/Name", !bonus);

            // ---- one row each
            var until = PlayerProfile.UntilTomorrow;
            int days = PlayerProfile.DaysLeftThisWeek;
            Txt(Log + "TodayHead/Timer/Text", "NEW IN " + (until.Hours > 0 ? until.Hours + "H " : "") + until.Minutes + "M");
            Txt(Log + "WeekHead/Timer/Text", days + (days == 1 ? " DAY LEFT" : " DAYS LEFT"));
            foreach (bool weekly in new[] { false, true })
                for (int i = 0; i < (weekly ? PlayerProfile.WeeklyQuests : PlayerProfile.DailyQuests); i++)
                {
                    string row = QuestRow(weekly, i);
                    bool on = i < PlayerProfile.QuestCount(weekly);
                    Show(row, on);
                    if (on) PaintQuest(row, PlayerProfile.QuestAt(weekly, i), PlayerProfile.QuestHave(weekly, i), PlayerProfile.QuestReady(weekly, i), PlayerProfile.QuestTaken(weekly, i));
                }
            Txt("Quests/Claim/Label", ready > 0 ? "CLAIM ALL  (" + ready + ")" : "CLAIM ALL");
            Pic("Quests/Claim", ready > 0 ? upgradeReady : upgradeMissing);
        }

        void PaintQuest(string row, Quest q, int have, bool ready, bool taken)
        {
            var hero = q.hero >= 0 && q.hero < Champions.Count ? Champions.Get(q.hero) : null;
            Pic(row + "/Tile/Picture", hero != null ? hero.portrait : questIcons != null && (int)q.goal < questIcons.Length ? questIcons[(int)q.goal] : null);
            Txt(row + "/Title", q.Title);
            Bar(row + "/Bar/Fill", have / (float)q.need);
            Txt(row + "/Bar/Count", taken ? "DONE" : Mathf.Min(have, q.need).ToString("N0") + " / " + q.need.ToString("N0"));
            Show(row + "/Bar", !ready);
            Pic(row + "/Icon", Icon(q.kind));
            Txt(row + "/Amount", (q.kind == PassRewardKind.Pack || q.kind == PassRewardKind.Cards ? "x" : "") + q.amount);
            PaintClaim(row, ready, taken);
        }

        /// <summary>A cell that can be claimed: gold with a CLAIM button, or stamped and faded once it is taken.</summary>
        void PaintClaim(string cell, bool ready, bool taken)
        {
            Pic(cell, ready ? goldCell : navyCell);
            Show(cell + "/Ready", ready);
            Show(cell + "/Claim", ready);
            // the check mark takes the reward's place
            bool gone = taken && !_stampLater.Contains(cell);
            Show(cell + "/Done", gone);
            Show(cell + "/Icon", !gone);
            Show(cell + "/Amount", !gone);
            var group = T(cell);
            if (group && group.TryGetComponent<CanvasGroup>(out var fade)) fade.alpha = taken ? 0.6f : 1f;
        }
    }
}
