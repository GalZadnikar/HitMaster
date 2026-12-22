using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace DawnOfPlay.HitMaster
{
    /// <summary>
    /// The screen after a match, in the style of the main menu: who won, the heroes, the numbers side by side,
    /// trophies, and what was earned. VictoryScreen shows it and owns its buttons.
    /// </summary>
    public class ResultView : UiView
    {
        public Color winBack = new Color(0.13f, 0.42f, 1f), loseBack = new Color(0.42f, 0.2f, 0.52f);
        public Sprite coinIcon, gemIcon, packIcon, cardIcon;
        const string Page = "Safe/Page/";
        const int Rows = 6;

        public void Show(bool won, int mine, int theirs, MatchStats stats, ChampionDef me, ChampionDef foe, TeamCourt teams,
                         bool ranked, int before, int delta, MatchReward reward)
        {
            var back = T("Back");
            if (back) back.GetComponent<HeroBackdrop>().color = won ? winBack : loseBack;
            Show(Page + "Title/Win", won);
            Show(Page + "Title/Lose", !won);
            Txt(Page + "Title/Text", won ? "VICTORY!" : "DEFEAT");
            Txt(Page + "Score/Mine", mine.ToString());
            Txt(Page + "Score/Theirs", theirs.ToString());

            bool pair = teams != null;
            var court = pair ? teams : null;
            Hero("Me0", me, "YOU", pair ? -404f : -262f, pair, won);
            Hero("Me1", pair ? court.ally.Champion : null, "TEAMMATE", -142f, pair, won);
            Hero("Foe0", foe, "ENEMY", pair ? 142f : 262f, pair, !won);
            Hero("Foe1", pair ? court.rival.Champion : null, "ENEMY", 404f, pair, !won);
            // four cards leave no room between them: the score goes underneath
            var score = R(Page + "Score");
            if (score) score.anchoredPosition = new Vector2(0f, pair ? -622f : -462f);

            // ---- trophies
            Show(Page + "Rank/Friendly", !ranked);
            Show(Page + "Rank/Ranked", ranked);
            int after = before + delta;
            Show(Page + "Rank/Ranked/Got", false);
            Show("Promo", false);
            Txt(Page + "Rank/Ranked/Delta", (delta > 0 ? "<color=#5CF07A>+" : delta == 0 ? "<color=#C9DCFF>" : "<color=#FF8A78>") + delta + "</color>");

            // ---- earned
            Show(Page + "Earned", reward.granted);
            Txt(Page + "Earned/Coins/Count", "+" + reward.coins);
            Txt(Page + "Earned/Xp/Count", "+" + reward.xp);
            bool pack = reward.packsEarned > 0 || (reward.goals ?? "").Contains("pack");
            Txt(Page + "Earned/Pack/Count", pack ? "PACK!" : reward.packProgress + "/" + PlayerProfile.PackEvery);
            Txt(Page + "Goals", reward.granted && !string.IsNullOrEmpty(reward.goals) ? reward.goals.Replace("\n", "    ") : "");

            int streak = PlayerRank.Streak;
            bool hot = ranked && won && streak >= PlayerRank.StreakShown;
            Show(Page + "Streak", hot);
            if (hot) Txt(Page + "Streak/Number", streak.ToString());

            var p = stats != null ? stats.player : new MatchStats.Side();
            var e = stats != null ? stats.enemy : new MatchStats.Side();
            StopAllCoroutines();
            StartCoroutine(Run(new[] { p.damage, p.hits, p.Accuracy, p.boosters, p.denies, p.stuns },
                               new[] { e.damage, e.hits, e.Accuracy, e.boosters, e.denies, e.stuns }, before, after, hot));
        }

        void Hero(string name, ChampionDef def, string who, float x, bool pair, bool won)
        {
            string path = Page + name;
            Show(path, def != null);
            var card = R(path);
            if (def == null || !card) return;
            card.anchoredPosition = new Vector2(x, pair ? -412f : -462f);
            card.localScale = Vector3.one * (pair ? 0.65f : 1f);
            Pic(path + "/Art/Face", Art(def));
            var rays = T(path + "/Art/Rays");
            if (rays) rays.GetComponent<HeroBackdrop>().color = HeroBackdrop.ColorOf(IndexOf(def));
            Txt(path + "/Name", def.displayName.ToUpperInvariant());
            Txt(path + "/Who", who);
            Show(path + "/Crown", won);
            Tint(path + "/Art/Face", won ? Color.white : new Color(0.62f, 0.66f, 0.8f));
        }

        static int IndexOf(ChampionDef def)
        {
            for (int i = 0; i < Champions.Count; i++) if (Champions.Get(i) == def) return i;
            return 0;
        }

        IEnumerator Run(float[] pv, float[] ev, int before, int after, bool hot)
        {
            float start = Time.unscaledTime;
            string[] heroes = { "Me0", "Me1", "Foe0", "Foe1" };
            var rest = new Vector2[heroes.Length];
            for (int i = 0; i < heroes.Length; i++) rest[i] = R(Page + heroes[i]).anchoredPosition;
            var title = R(Page + "Title");
            var streak = R(Page + "Streak");
            while (true)
            {
                float t = Time.unscaledTime - start;
                if (title) title.localScale = Vector3.one * Mathf.Max(0.01f, Pop(t / 0.35f));
                if (hot && streak) streak.localScale = Vector3.one * Mathf.Max(0.01f, Pop((t - 0.7f) / 0.35f));
                for (int i = 0; i < heroes.Length; i++)
                    R(Page + heroes[i]).anchoredPosition = rest[i] + Vector2.right * ((i < 2 ? -700f : 700f) * (1f - Ease((t - 0.1f) / 0.4f)));
                float n = Ease((t - 0.35f) / 0.9f);
                bool done = t > 1.3f;
                for (int i = 0; i < Rows; i++)
                {
                    // fewer traps is better; for everything else more is better
                    bool lower = i == 5, same = Mathf.Approximately(pv[i], ev[i]);
                    Value(i, "Mine", pv[i] * n, done && !same && (pv[i] > ev[i]) != lower);
                    Value(i, "Theirs", ev[i] * n, done && !same && (ev[i] > pv[i]) != lower);
                }
                PaintRank(Mathf.RoundToInt(Mathf.Lerp(before, after, Ease((t - 0.7f) / 0.9f))), before);
                if (t > 2f) break;
                yield return null;
            }
            if (PlayerRank.LeagueIndex(after) > PlayerRank.LeagueIndex(before)) yield return RankUp(PlayerRank.LeagueIndex(after));
        }

        /// <summary>The panel for this many trophies. While they count up the bar runs into the next reward.</summary>
        void PaintRank(int trophies, int before)
        {
            int league = PlayerRank.LeagueIndex(trophies);
            Pic(Page + "Rank/Ranked/Badge", PlayerRank.Icon(league));
            Txt(Page + "Rank/Ranked/Name", PlayerRank.Leagues[league].name.ToUpperInvariant());
            Tint(Page + "Rank/Ranked/Name", PlayerRank.Leagues[league].color);
            Txt(Page + "Rank/Ranked/Trophies", trophies.ToString("N0"));
            int next = PlayerProfile.RoadStep(trophies, out int from, out int to);
            Bar(Page + "Rank/Ranked/Bar/Fill", next < 0 ? 1f : (trophies - from) / (float)Mathf.Max(1, to - from));
            Txt(Page + "Rank/Ranked/Bar/Count", next < 0 ? "ALL REACHED" : trophies.ToString("N0") + " / " + to.ToString("N0"));
            // passed a milestone in this match that still has its reward: show that one
            int shown = next;
            for (int i = 0; i < PlayerProfile.Road.Length; i++)
                if (PlayerProfile.Road[i].trophies > before && PlayerProfile.Road[i].trophies <= trophies && PlayerProfile.RoadReady(i)) shown = i;
            bool got = shown != next;
            Show(Page + "Rank/Ranked/Got", got);
            Show(Page + "Rank/Ranked/Reward", shown >= 0);
            if (shown < 0) return;
            var step = PlayerProfile.Road[shown];
            Pic(Page + "Rank/Ranked/Reward/Icon", step.kind == PassRewardKind.Coins ? coinIcon : step.kind == PassRewardKind.Gems ? gemIcon : step.kind == PassRewardKind.Pack ? packIcon : cardIcon);
            Txt(Page + "Rank/Ranked/Reward/Amount", step.kind == PassRewardKind.Pack ? "x" + step.amount : step.amount.ToString());
        }

        /// <summary>A new league gets the whole screen for a moment; a tap goes on.</summary>
        IEnumerator RankUp(int league)
        {
            var l = PlayerRank.Leagues[league];
            Pic("Promo/Badge", PlayerRank.Icon(league));
            Txt("Promo/Name", l.name.ToUpperInvariant());
            Tint("Promo/Name", l.color);
            var back = T("Promo/Rays");
            back.GetComponent<HeroBackdrop>().color = Color.Lerp(new Color(0.14f, 0.2f, 0.46f), l.color, 0.28f);
            Show("Promo", true);
            Show("Promo/Tap", false);
            Haptics.Play(HapticKind.Medium);
            bool tapped = false;
            var button = back.GetComponent<Button>();
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => tapped = true);
            var badge = R("Promo/Badge");
            var title = R("Promo/Title");
            var name = R("Promo/Name");
            for (float t = 0f; !tapped || t < 0.8f; t += Time.unscaledDeltaTime)
            {
                badge.localScale = Vector3.one * (Mathf.Lerp(3.4f, 1f, Ease(t / 0.32f)) * (1f + 0.02f * Mathf.Sin(t * 2.6f)));
                title.localScale = Vector3.one * Mathf.Max(0.01f, Pop((t - 0.3f) / 0.35f));
                name.localScale = Vector3.one * Mathf.Max(0.01f, Pop((t - 0.45f) / 0.35f));
                Show("Promo/Tap", t > 0.9f);
                yield return null;
            }
            Show("Promo", false);
        }

        void Value(int row, string side, float value, bool better)
        {
            string path = Page + "Stats/R" + row + "/" + side;
            Txt(path, Mathf.RoundToInt(value) + (row == 2 ? "%" : ""));
            Tint(path, better ? new Color(1f, 0.84f, 0.23f) : Color.white);
        }
    }
}
