using System;
using System.Collections.Generic;
using UnityEngine;

namespace DawnOfPlay.HitMaster
{
    // The quests page: the day's progress with a bonus on top, then today's, this week's and this month's quests, one row each.
    // A finished quest turns gold and is claimed like a rank or season reward. PlayerProfile.Quests has the rules.
    public partial class MetaMenu
    {
        [Tooltip("One picture per QuestGoal, in the same order. A hero quest shows the hero instead.")]
        public Sprite[] questIcons;
        const string Log = "Quests/View/Content/", DayBonus = "Quests/Banner/Bonus";

        /// <summary>"Day0", "Week0", "Month0" ...</summary>
        static string QuestRow(QuestSpan span, int index) => Log + span + index;
        static string QuestHead(QuestSpan span) => Log + (span == QuestSpan.Day ? "Today" : span.ToString()) + "Head";

        /// <summary>One row per quest from the template; which quest it shows can change with the day.</summary>
        void BuildQuests()
        {
            var template = T(Log + "Row");
            if (!template) return;
            foreach (var every in PlayerProfile.QuestSpans)
                for (int i = 0; i < PlayerProfile.QuestsPer(every); i++)
                {
                    int index = i;
                    var span = every;
                    var row = Instantiate(template, template.parent);
                    row.name = span.ToString() + i;
                    Click(QuestRow(span, i), () => TapQuest(span, index));
                }
            Click(DayBonus, () =>
            {
                if (PlayerProfile.DailyBonusReady) Claim(DayBonus, PassRewardKind.Gems, PlayerProfile.DailyBonusGems, PlayerProfile.ClaimDailyBonus);
                else if (PlayerProfile.DailyBonusTaken) Toast("Already claimed");
                else Refuse(DayBonus, "Finish all of today's quests first");
            });
            Click("Quests/Claim", ClaimQuests);
        }

        void TapQuest(QuestSpan span, int index)
        {
            string row = QuestRow(span, index);
            if (PlayerProfile.QuestReady(span, index))
            {
                var q = PlayerProfile.QuestAt(span, index);
                Claim(row, q.kind, q.amount, () => PlayerProfile.ClaimQuest(span, index));
                if (q.kind == PassRewardKind.Cards && q.hero >= 0) Toast("+" + q.amount + " " + Champions.Get(q.hero).displayName + " cards");
            }
            else if (PlayerProfile.QuestTaken(span, index)) Toast("Already claimed");
            else Toast("Play ranked duels, win or lose they count");
        }

        void ClaimQuests()
        {
            var got = new List<Claimed>();
            foreach (var every in PlayerProfile.QuestSpans)
                for (int i = 0; i < PlayerProfile.QuestCount(every); i++)
                {
                    if (!PlayerProfile.QuestReady(every, i)) continue;
                    int index = i;
                    var span = every;
                    var q = PlayerProfile.QuestAt(span, index);
                    got.Add(new Claimed { cell = QuestRow(span, index), kind = q.kind, amount = q.amount, take = () => PlayerProfile.ClaimQuest(span, index) });
                }
            if (PlayerProfile.DailyBonusReady)
                got.Add(new Claimed { cell = DayBonus, kind = PassRewardKind.Gems, amount = PlayerProfile.DailyBonusGems, take = PlayerProfile.ClaimDailyBonus });
            ClaimMany(got, "Quests/View", "Play duels to finish a quest");
        }

        /// <summary>To claim first, then open, then done. Only when the page opens, so nothing jumps under a finger.</summary>
        void SortQuests()
        {
            foreach (var span in PlayerProfile.QuestSpans)
            {
                var head = T(QuestHead(span));
                if (!head) return;
                head.SetAsLastSibling();
                for (int turn = 0; turn < 3; turn++)
                    for (int i = 0; i < PlayerProfile.QuestCount(span); i++)
                    {
                        int place = PlayerProfile.QuestReady(span, i) ? 0 : PlayerProfile.QuestTaken(span, i) ? 2 : 1;
                        var row = T(QuestRow(span, i));
                        if (place == turn && row) row.SetAsLastSibling();
                    }
            }
        }

        void PaintQuests()
        {
            int ready = PlayerProfile.QuestsToClaim;
            Alert("Home/Quests/Alert", ready > 0 ? ready.ToString() : null);

            // ---- the day's bonus
            int done = PlayerProfile.DailyDone, all = PlayerProfile.QuestCount(QuestSpan.Day);
            bool bonus = PlayerProfile.DailyBonusReady, had = PlayerProfile.DailyBonusTaken;
            Txt("Quests/Banner/Note", had ? "ALL DONE FOR TODAY!" : bonus ? "CLAIM YOUR BONUS!" : "FINISH ALL " + all + " FOR A BONUS");
            Bar("Quests/Banner/Bar/Fill", done / (float)Mathf.Max(1, all));
            Txt("Quests/Banner/Bar/Count", done + " / " + all);
            Txt(DayBonus + "/Amount", PlayerProfile.DailyBonusGems.ToString());
            PaintClaim(DayBonus, bonus, had);
            Show(DayBonus + "/Name", !bonus);

            // ---- one row each
            var until = PlayerProfile.UntilTomorrow;
            foreach (var span in PlayerProfile.QuestSpans)
            {
                int days = span == QuestSpan.Week ? PlayerProfile.DaysLeftThisWeek : PlayerProfile.DaysLeftThisMonth;
                Txt(QuestHead(span) + "/Timer/Text", span == QuestSpan.Day ? "NEW IN " + (until.Hours > 0 ? until.Hours + "H " : "") + until.Minutes + "M"
                    : days == 1 ? "LAST DAY" : days + " DAYS LEFT");
                for (int i = 0; i < PlayerProfile.QuestsPer(span); i++)
                {
                    string row = QuestRow(span, i);
                    bool on = i < PlayerProfile.QuestCount(span);
                    Show(row, on);
                    if (on) PaintQuest(row, PlayerProfile.QuestAt(span, i), PlayerProfile.QuestHave(span, i), PlayerProfile.QuestReady(span, i), PlayerProfile.QuestTaken(span, i));
                }
            }
            Txt("Quests/Claim/Label", ready > 0 ? "CLAIM ALL  (" + ready + ")" : "CLAIM ALL");
            Pic("Quests/Claim", ready > 0 ? upgradeReady : upgradeMissing);
        }

        void PaintQuest(string row, Quest q, int have, bool ready, bool taken)
        {
            var hero = q.hero >= 0 && q.hero < Champions.Count ? Champions.Get(q.hero) : null;
            Pic(row + "/Tile/Picture", hero != null ? hero.portrait : questIcons != null && (int)q.goal < questIcons.Length ? questIcons[(int)q.goal] : null);
            Txt(row + "/Title", q.Title);
            Bar(row + "/Bar/Fill", taken ? 1f : have / (float)q.need);      // an update can ask for more than was needed when it was claimed
            Txt(row + "/Bar/Count", taken ? "DONE" : Mathf.Min(have, q.need).ToString("N0") + " / " + q.need.ToString("N0"));
            Show(row + "/Bar", !ready);
            Pic(row + "/Icon", Icon(q.kind));
            Txt(row + "/Amount", (q.kind == PassRewardKind.Pack || q.kind == PassRewardKind.Cards ? "x" : "") + q.amount);
            PaintClaim(row, ready, taken);
        }

        /// <summary>A cell that can be claimed: gold with a CLAIM button, or dark with a check mark once it is taken.</summary>
        void PaintClaim(string cell, bool ready, bool taken)
        {
            Pic(cell, ready ? goldCell : navyCell);
            Show(cell + "/Ready", ready);
            Show(cell + "/Claim", ready);
            // the check mark takes the reward's place
            bool gone = Taken(cell, taken);
            Show(cell + "/Icon", !gone);
            Show(cell + "/Amount", !gone);
        }

        /// <summary>
        /// A reward that was collected, on every page the same way: its cell goes dark as a whole but stays solid, so nothing shines through,
        /// and a bright check mark stands beside or instead of the reward, never over it (the user's wish, 24 Dec 2026). True once it looks so.
        /// </summary>
        bool Taken(string cell, bool taken)
        {
            bool gone = taken && !_stampLater.Contains(cell);
            Show(cell + "/Shade", gone);
            Show(cell + "/Done", gone);
            return gone;
        }
    }
}
