using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace DawnOfPlay.HitMaster
{
    /// <summary>
    /// The screen after a match, from top to bottom, one thing at a time: who won and the score, the rank, then the numbers
    /// row by row (yours on the left, theirs on the right, the better one jumps out in gold), what was earned, and what else
    /// was finished. A tap jumps to the end. VictoryScreen shows it and owns its buttons.
    /// </summary>
    public class ResultView : UiView
    {
        public Color winBack = new Color(0.13f, 0.42f, 1f), loseBack = new Color(0.42f, 0.2f, 0.52f);
        public Sprite coinIcon, gemIcon, packIcon, cardIcon, starIcon;
        [Tooltip("How fast the whole screen builds up. 1 = the first version (about 6 s for a ranked win), 1.6 = about 4 s. The order stays the same.")]
        public float pace = 1.6f;
        const string Page = "Safe/Page/";
        const int Rows = 6, Bonuses = 4;
        static readonly string[] Heroes = { "Me0", "Me1", "Foe0", "Foe1" };

        MatchReward _reward;
        MatchStats.Side _mine, _theirs;
        int _before, _after, _coins, _landed;
        bool _won, _ranked, _hot, _skip;
        readonly Vector2[] _rest = new Vector2[4];
        string _mate, _foe, _second;

        /// <summary>The names of the others, for the next Show. null = there is none to show.</summary>
        public void Called(string mate, string foe, string second)
        {
            _mate = mate;
            _foe = foe;
            _second = second;
        }

        public void Show(bool won, int mine, int theirs, MatchStats stats, ChampionDef me, ChampionDef foe, TeamCourt teams,
                         bool ranked, int before, int delta, MatchReward reward)
        {
            StopAllCoroutines();
            _won = won;
            _ranked = ranked;
            _reward = reward;
            _before = before;
            _after = before + delta;
            _mine = stats != null ? stats.player : new MatchStats.Side();
            _theirs = stats != null ? stats.enemy : new MatchStats.Side();
            _hot = ranked && won && PlayerRank.Streak >= PlayerRank.StreakShown;

            var back = T("Back");
            if (back) back.GetComponent<HeroBackdrop>().color = won ? winBack : loseBack;
            Show(Page + "Title/Win", won);
            Show(Page + "Title/Lose", !won);
            Txt(Page + "Title/Text", won ? "VICTORY!" : "DEFEAT");
            Txt(Page + "Score/Mine", mine.ToString());
            Txt(Page + "Score/Theirs", theirs.ToString());

            bool pair = teams != null;
            Hero("Me0", me, "YOU", pair ? -404f : -262f, pair, won);
            Hero("Me1", pair ? teams.ally.Champion : null, _mate ?? "TEAMMATE", -142f, pair, won);
            Hero("Foe0", foe, _foe ?? "ENEMY", pair ? 142f : 262f, pair, !won);
            Hero("Foe1", pair ? teams.rival.Champion : null, _second ?? "ENEMY", 404f, pair, !won);
            for (int i = 0; i < Heroes.Length; i++) _rest[i] = R(Page + Heroes[i]).anchoredPosition;
            // four cards leave no room between them: the score goes underneath
            R(Page + "Score").anchoredPosition = new Vector2(0f, pair ? -618f : -462f);

            // ---- rank
            Show(Page + "Rank/Friendly", !ranked);
            Show(Page + "Rank/Ranked", ranked);
            Txt(Page + "Rank/Ranked/Delta", (delta > 0 ? "<color=#5CF07A>+" : delta == 0 ? "<color=#C9DCFF>" : "<color=#FF8A78>") + delta + "</color>");
            Txt(Page + "Streak/Number", PlayerRank.Streak.ToString());
            Show("Promo", false);

            // ---- earned, and one plate for everything on top of it
            int lines = reward.bonus != null ? Mathf.Min(reward.bonus.Length, Bonuses) : 0;
            for (int i = 0; i < Bonuses; i++)
            {
                Show(Page + "Bonus/B" + i, i < lines);
                if (i >= lines) continue;
                var line = reward.bonus[i];
                float width = lines <= 3 ? 330f : 250f, step = lines <= 3 ? 348f : 262f;
                var plate = R(Page + "Bonus/B" + i);
                plate.sizeDelta = new Vector2(width, plate.sizeDelta.y);
                plate.anchoredPosition = new Vector2((i - (lines - 1) * 0.5f) * step, 0f);
                ((RectTransform)plate.Find("Icon")).anchoredPosition = new Vector2(width * -0.5f + 50f, 0f);
                Txt(Page + "Bonus/B" + i + "/Name", line.name);
                Txt(Page + "Bonus/B" + i + "/Amount", (line.kind == PassRewardKind.Pack ? "x" : "+") + line.amount + (line.kind == PassRewardKind.Xp ? " XP" : ""));
                Pic(Page + "Bonus/B" + i + "/Icon", Icon(line.kind));
            }
            _coins = _landed = 0;
            Show(Page + "Earned", reward.granted);

            var skip = T("Skip");
            skip.gameObject.SetActive(true);
            var button = skip.GetComponent<Button>();
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => _skip = true);
            StartCoroutine(Run());
        }

        void Hero(string name, ChampionDef def, string who, float x, bool pair, bool won)
        {
            string path = Page + name;
            Show(path, def != null);
            var card = R(path);
            if (def == null || !card) return;
            card.anchoredPosition = new Vector2(x, pair ? -412f : -462f);
            card.localScale = Vector3.one * (pair ? 0.65f : 1f);
            HeroPop.On(card, def);
            HeroBackdrop.On(T(path + "/Art/Rays"), IndexOf(def));
            RarityFrame.On(card, IndexOf(def));
            Txt(path + "/Name", def.displayName.ToUpperInvariant());
            Txt(path + "/Who", who);
            Show(path + "/Crown", won);
            Tint(path + "/Pop/Face", won ? Color.white : new Color(0.62f, 0.66f, 0.8f));
        }

        static int IndexOf(ChampionDef def) => def.look;

        Sprite Icon(PassRewardKind kind) => kind == PassRewardKind.Coins ? coinIcon : kind == PassRewardKind.Gems ? gemIcon : kind == PassRewardKind.Pack ? packIcon : kind == PassRewardKind.Stars ? starIcon : kind == PassRewardKind.Xp ? XpIcon : cardIcon;
        /// <summary>The picture of the XP cell above.</summary>
        Sprite XpIcon => T(Page + "Earned/Xp/Icon") is Transform t && t.TryGetComponent<Image>(out var image) ? image.sprite : starIcon;

        // ------------------------------------------------------------------ the show

        /// <summary>Runs 'step' from 0 to 1 over this many seconds; after a tap it is at 1 at once.</summary>
        IEnumerator Over(float seconds, Action<float> step)
        {
            for (float t = 0f; t < 1f && !_skip; t += Time.unscaledDeltaTime * Mathf.Max(0.1f, pace) / seconds)
            {
                step(t);
                yield return null;
            }
            step(1f);
        }

        IEnumerator Wait(float seconds)
        {
            for (float t = 0f; t < seconds && !_skip; t += Time.unscaledDeltaTime * Mathf.Max(0.1f, pace)) yield return null;
        }

        void Scale(string path, float scale)
        {
            var t = T(path);
            if (t) t.localScale = Vector3.one * Mathf.Max(0.001f, scale);
        }

        /// <summary>Comes down from big, with a small bump: for what matters.</summary>
        static float Slam(float t) => t < 0.6f ? Mathf.Lerp(2.6f, 0.92f, (t / 0.6f) * (t / 0.6f)) : Mathf.Lerp(0.92f, 1f, (t - 0.6f) / 0.4f);

        void Hit(HapticKind kind) { if (!_skip) Haptics.Play(kind); }

        IEnumerator Run()
        {
            _skip = false;
            foreach (string part in new[] { "Title", "Score", "Rank", "Stats", "Earned/Coins", "Earned/Xp", "Earned/Pack", "Streak" }) Scale(Page + part, 0f);
            Show(Page + "Menu", false);
            Show(Page + "Again", false);
            for (int i = 0; i < Heroes.Length; i++) R(Page + Heroes[i]).anchoredPosition = _rest[i] + Vector2.right * (i < 2 ? -900f : 900f);
            for (int i = 0; i < Bonuses; i++) Scale(Page + "Bonus/B" + i, 0f);
            Scale(Page + "Rank/Ranked/Delta", 0f);
            Show(Page + "Streak", _hot);
            Show(Page + "Hurry", true);
            PaintRank(_before);
            for (int i = 0; i < Rows; i++) { Value(i, "Mine", 0f, false); Value(i, "Theirs", 0f, false); Scale(Page + "Stats/R" + i, 0f); }
            yield return null;

            // ---- 1. who won
            StartCoroutine(Over(0.3f, t => { for (int i = 0; i < Heroes.Length; i++) R(Page + Heroes[i]).anchoredPosition = _rest[i] + Vector2.right * ((i < 2 ? -900f : 900f) * (1f - Ease(t))); }));
            yield return Over(0.34f, t => Scale(Page + "Title", Pop(t)));
            Hit(HapticKind.Medium);
            yield return Over(0.26f, t => Scale(Page + "Score", Slam(t)));
            Hit(HapticKind.Light);
            if (_hot) StartCoroutine(Over(0.35f, t => Scale(Page + "Streak", Pop(t))));
            yield return Wait(0.2f);

            // ---- 2. the rank
            yield return Over(0.26f, t => Scale(Page + "Rank", Pop(t)));
            if (_ranked)
            {
                yield return Over(0.24f, t => Scale(Page + "Rank/Ranked/Delta", Slam(t)));
                Hit(HapticKind.Medium);
                yield return Wait(0.1f);
                yield return Over(_after == _before ? 0.1f : 0.6f, t => PaintRank(Mathf.RoundToInt(Mathf.Lerp(_before, _after, Ease(t)))));
                bool got = NewReward() >= 0;
                if (got)
                {
                    Hit(HapticKind.Medium);
                    yield return Over(0.3f, t => Scale(Page + "Rank/Ranked/Reward", 1f + 0.35f * Mathf.Sin(t * Mathf.PI)));
                }
                if (PlayerRank.LeagueIndex(_after) > PlayerRank.LeagueIndex(_before)) yield return RankUp(PlayerRank.LeagueIndex(_after));
                yield return Wait(0.15f);
            }

            // ---- 3. the numbers, row by row
            yield return Over(0.22f, t => Scale(Page + "Stats", Pop(t)));
            float[] mine = { _mine.damage, _mine.hits, _mine.Accuracy, _mine.boosters, _mine.denies, _mine.stuns };
            float[] theirs = { _theirs.damage, _theirs.hits, _theirs.Accuracy, _theirs.boosters, _theirs.denies, _theirs.stuns };
            _landed = 0;
            for (int i = 0; i < Rows; i++)
            {
                StartCoroutine(Compare(i, mine[i], theirs[i]));
                yield return Wait(0.15f);
            }
            while (_landed < Rows) yield return null;
            yield return Wait(0.12f);

            // ---- 4. what it paid
            if (_reward.granted) yield return Earned();

            // ---- 5. on to the next match
            Show(Page + "Menu", true);
            Show(Page + "Again", true);
            StartCoroutine(Over(0.3f, t => { Lift("Again", t); Lift("Menu", t); }));
            Show(Page + "Hurry", false);
            Show("Skip", false);
        }

        /// <summary>One row: it snaps open, both numbers come in from their side and count up, then the better one jumps out.</summary>
        IEnumerator Compare(int row, float mine, float theirs)
        {
            string path = Page + "Stats/R" + row;
            var left = R(path + "/Mine");
            var right = R(path + "/Theirs");
            var icon = R(path + "/Icon");
            float x = Mathf.Abs(right.anchoredPosition.x), y = left.anchoredPosition.y;
            // fewer traps is better; for everything else more is better
            bool lower = row == 5, same = Mathf.Approximately(mine, theirs), won = !same && (mine > theirs) != lower;
            yield return Over(0.16f, t => R(path).localScale = new Vector3(Mathf.Max(0.001f, Pop(t)), Mathf.Clamp01(t * 2f), 1f));
            Hit(HapticKind.Light);
            yield return Over(0.34f, t =>
            {
                float k = Ease(t), slide = 90f * (1f - k);
                left.anchoredPosition = new Vector2(-x - slide, y);
                right.anchoredPosition = new Vector2(x + slide, y);
                icon.localScale = Vector3.one * (1f + 0.35f * Mathf.Sin(t * Mathf.PI));
                Value(row, "Mine", mine * k, false);
                Value(row, "Theirs", theirs * k, false);
            });
            if (!same)
            {
                Value(row, "Mine", mine, won);
                Value(row, "Theirs", theirs, !won);
                if (won) Hit(HapticKind.Medium);
                var best = won ? left : right;
                yield return Over(0.26f, t => best.localScale = Vector3.one * (1f + 0.6f * Mathf.Sin(t * Mathf.PI)));
                best.localScale = Vector3.one;
            }
            _landed++;
        }

        /// <summary>The buttons come up from the bottom edge (their size belongs to the press effect).</summary>
        void Lift(string button, float t)
        {
            var r = R(Page + button);
            r.anchoredPosition = new Vector2(r.anchoredPosition.x, Mathf.LerpUnclamped(-160f, 138f, Pop(t)));
        }

        /// <summary>Coins, XP and pack progress slam in one after the other, then the plates; a daily win's coins fly into the coins.</summary>
        IEnumerator Earned()
        {
            const string cells = Page + "Earned/";
            PaintEarned(0, 0);
            Txt(cells + "Pack/Count", _reward.packsEarned > 0 ? "+" + _reward.packsEarned : _reward.packProgress + "/" + PlayerProfile.PackEvery);
            yield return Over(0.22f, t => Scale(cells + "Coins", Slam(t)));
            Hit(HapticKind.Medium);
            Pour(_reward.coins, T(Page + "Score"));
            StartCoroutine(Over(0.22f, t => Scale(cells + "Xp", t <= 0f ? 0f : Slam(t))));
            yield return Wait(0.2f);
            Hit(HapticKind.Light);
            yield return Over(0.3f, t => PaintXp(Mathf.RoundToInt(_reward.xp * Ease(t))));
            yield return Over(0.22f, t => Scale(cells + "Pack", Slam(t)));
            Hit(_reward.packsEarned > 0 ? HapticKind.Success : HapticKind.Light);
            if (_reward.packsEarned > 0) yield return Over(0.3f, t => Scale(cells + "Pack", 1f + 0.22f * Mathf.Sin(t * Mathf.PI)));
            yield return Wait(0.15f);

            int lines = _reward.bonus != null ? Mathf.Min(_reward.bonus.Length, Bonuses) : 0;
            for (int i = 0; i < lines; i++)
            {
                string plate = Page + "Bonus/B" + i;
                var line = _reward.bonus[i];
                yield return Over(0.26f, t => Scale(plate, Slam(t)));
                Hit(HapticKind.Medium);
                // a finished quest waits on its page to be claimed, a daily win is paid at once
                if (line.kind == PassRewardKind.Coins && !line.later) Pour(line.amount, T(plate + "/Icon"));
                if (line.kind == PassRewardKind.Xp)
                {
                    // the win streak: the fire on top flares up, and its XP goes into the cell
                    StartCoroutine(Over(0.4f, t => Scale(Page + "Streak", 1f + 0.3f * Mathf.Sin(t * Mathf.PI))));
                    StartCoroutine(Over(0.4f, t =>
                    {
                        PaintXp(_reward.xp + Mathf.RoundToInt(line.amount * Ease(t)));
                        Scale(cells + "Xp", 1f + 0.18f * Mathf.Sin(t * Mathf.PI));
                    }));
                }
                yield return Wait(0.3f);
            }
            yield return Wait(0.2f);
        }

        /// <summary>Coins fly from a place into the coins cell, which counts up as they land.</summary>
        void Pour(int amount, Transform from)
        {
            var fly = RewardFly.Instance;
            if (fly == null || _skip || from == null) { PaintEarned(_coins + amount, -1); return; }
            int count = RewardFly.CountFor(amount), rest = amount;
            fly.Send(coinIcon, from.position, T(Page + "Earned/Coins/Icon"), count, 96f, left =>
            {
                if (this == null) return;
                int part = left == 0 ? rest : Mathf.Min(rest, Mathf.CeilToInt(amount / (float)count));
                rest -= part;
                PaintEarned(_coins + part, -1);
            });
        }

        void PaintEarned(int coins, int xp)
        {
            _coins = coins;
            Txt(Page + "Earned/Coins/Count", "+" + coins);
            if (xp >= 0) PaintXp(xp);
        }

        void PaintXp(int xp) => Txt(Page + "Earned/Xp/Count", "+" + xp);

        /// <summary>A milestone passed in this match whose reward still waits on the rank road, or -1.</summary>
        int NewReward()
        {
            int found = -1;
            for (int i = 0; i < PlayerProfile.Road.Length; i++)
                if (PlayerProfile.Road[i].trophies > _before && PlayerProfile.Road[i].trophies <= _after && PlayerProfile.RoadReady(i)) found = i;
            return found;
        }

        /// <summary>The panel for this many trophies. While they count up the bar runs into the next reward.</summary>
        void PaintRank(int trophies)
        {
            int league = PlayerRank.LeagueIndex(trophies);
            Pic(Page + "Rank/Ranked/Badge", PlayerRank.Icon(league));
            Txt(Page + "Rank/Ranked/Name", PlayerRank.Leagues[league].name.ToUpperInvariant());
            Tint(Page + "Rank/Ranked/Name", PlayerRank.Leagues[league].color);
            Txt(Page + "Rank/Ranked/Trophies", trophies.ToString("N0"));
            int next = PlayerProfile.RoadStep(trophies, out int from, out int to);
            Bar(Page + "Rank/Ranked/Bar/Fill", next < 0 ? 1f : (trophies - from) / (float)Mathf.Max(1, to - from));
            Txt(Page + "Rank/Ranked/Bar/Count", next < 0 ? "ALL REACHED" : trophies.ToString("N0") + " / " + to.ToString("N0"));
            int waiting = NewReward();
            bool got = waiting >= 0 && trophies >= PlayerProfile.Road[waiting].trophies;
            int shown = got ? waiting : next;
            Show(Page + "Rank/Ranked/Got", got);
            Show(Page + "Rank/Ranked/Reward", shown >= 0);
            Show(Page + "Rank/Ranked/Reward/Gold", got);
            if (shown < 0) return;
            var step = PlayerProfile.RoadAt(shown);
            Pic(Page + "Rank/Ranked/Reward/Icon", Icon(step.kind));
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
            _skip = false; // what follows deserves to be seen
        }

        void Value(int row, string side, float value, bool better)
        {
            string path = Page + "Stats/R" + row + "/" + side;
            Txt(path, Mathf.RoundToInt(value) + (row == 2 ? "%" : ""));
            Tint(path, better ? new Color(1f, 0.84f, 0.23f) : Color.white);
        }
    }
}
