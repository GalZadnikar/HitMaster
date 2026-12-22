using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace DawnOfPlay.HitMaster
{
    /// <summary>
    /// The screen after a match, told one thing at a time: who won and the score, then the rank, then the money (the big
    /// moment), then what else was finished, and the match's numbers small at the end. A tap jumps to the end.
    /// VictoryScreen shows it and owns its buttons.
    /// </summary>
    public class ResultView : UiView
    {
        public Color winBack = new Color(0.13f, 0.42f, 1f), loseBack = new Color(0.42f, 0.2f, 0.52f);
        public Sprite coinIcon, gemIcon, packIcon, cardIcon;
        const string Page = "Safe/Page/";
        const int Rows = 6, Bonuses = 4;
        static readonly string[] Heroes = { "Me0", "Me1", "Foe0", "Foe1" };

        MatchReward _reward;
        MatchStats.Side _mine, _theirs;
        int _before, _after, _coins, _purse;
        bool _won, _ranked, _hot, _skip;
        readonly Vector2[] _rest = new Vector2[4];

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
            Hero("Me1", pair ? teams.ally.Champion : null, "TEAMMATE", -142f, pair, won);
            Hero("Foe0", foe, "ENEMY", pair ? 142f : 262f, pair, !won);
            Hero("Foe1", pair ? teams.rival.Champion : null, "ENEMY", 404f, pair, !won);
            for (int i = 0; i < Heroes.Length; i++) _rest[i] = R(Page + Heroes[i]).anchoredPosition;
            // four cards leave no room between them: the score goes underneath
            R(Page + "Score").anchoredPosition = new Vector2(0f, pair ? -616f : -462f);

            // ---- rank
            Show(Page + "Rank/Friendly", !ranked);
            Show(Page + "Rank/Ranked", ranked);
            Txt(Page + "Rank/Ranked/Delta", (delta > 0 ? "<color=#5CF07A>+" : delta == 0 ? "<color=#C9DCFF>" : "<color=#FF8A78>") + delta + "</color>");
            Txt(Page + "Streak/Number", PlayerRank.Streak.ToString());
            Show("Promo", false);

            // ---- money: the total starts at what the player had before this match
            int bonus = 0, lines = reward.bonus != null ? Mathf.Min(reward.bonus.Length, Bonuses) : 0;
            for (int i = 0; i < Bonuses; i++)
            {
                Show(Page + "Bonus/B" + i, i < lines);
                if (i >= lines) continue;
                var line = reward.bonus[i];
                if (line.kind == PassRewardKind.Coins) bonus += line.amount;
                float width = lines <= 3 ? 330f : 250f, step = lines <= 3 ? 348f : 262f;
                var plate = R(Page + "Bonus/B" + i);
                plate.sizeDelta = new Vector2(width, plate.sizeDelta.y);
                plate.anchoredPosition = new Vector2((i - (lines - 1) * 0.5f) * step, 0f);
                ((RectTransform)plate.Find("Icon")).anchoredPosition = new Vector2(width * -0.5f + 50f, 0f);
                Txt(Page + "Bonus/B" + i + "/Name", line.name);
                Txt(Page + "Bonus/B" + i + "/Amount", (line.kind == PassRewardKind.Pack ? "x" : "+") + line.amount);
                Pic(Page + "Bonus/B" + i + "/Icon", Icon(line.kind));
            }
            _coins = 0;
            _purse = PlayerProfile.Coins - reward.coins - bonus;
            Show(Page + "Money", reward.granted);
            Txt(Page + "Money/Xp/Count", "+" + reward.xp);
            Txt(Page + "Money/Pack/Count", reward.packsEarned > 0 ? "+" + reward.packsEarned : reward.packProgress + "/" + PlayerProfile.PackEvery);
            Txt(Page + "Money/Pack/Note", reward.packsEarned > 0 ? "NEW PACK" : "TO A PACK");
            PaintMoney();

            // ---- numbers move up into the space that is not needed
            float under = !reward.granted ? -1010f : lines == 0 ? -1386f : -1466f;
            R(Page + "Stats").anchoredPosition = new Vector2(0f, under);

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

        Sprite Icon(PassRewardKind kind) => kind == PassRewardKind.Coins ? coinIcon : kind == PassRewardKind.Gems ? gemIcon : kind == PassRewardKind.Pack ? packIcon : cardIcon;

        // ------------------------------------------------------------------ the show

        /// <summary>Runs 'step' from 0 to 1 over this many seconds; after a tap it is at 1 at once.</summary>
        IEnumerator Over(float seconds, Action<float> step)
        {
            for (float t = 0f; t < 1f && !_skip; t += Time.unscaledDeltaTime / seconds)
            {
                step(t);
                yield return null;
            }
            step(1f);
        }

        IEnumerator Wait(float seconds)
        {
            for (float t = 0f; t < seconds && !_skip; t += Time.unscaledDeltaTime) yield return null;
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
            foreach (string part in new[] { "Title", "Score", "Rank", "Money", "Stats", "Streak" }) Scale(Page + part, 0f);
            Show(Page + "Menu", false);
            Show(Page + "Again", false);
            for (int i = 0; i < Heroes.Length; i++) R(Page + Heroes[i]).anchoredPosition = _rest[i] + Vector2.right * (i < 2 ? -900f : 900f);
            for (int i = 0; i < Bonuses; i++) Scale(Page + "Bonus/B" + i, 0f);
            foreach (string part in new[] { "Pile", "Amount", "Purse", "Xp", "Pack" }) Scale(Page + "Money/" + part, 0f);
            Scale(Page + "Rank/Ranked/Delta", 0f);
            Show(Page + "Streak", _hot);
            Show(Page + "Hurry", true);
            PaintRank(_before);
            for (int i = 0; i < Rows; i++) { Value(i, "Mine", 0f, false); Value(i, "Theirs", 0f, false); }
            yield return null;

            // ---- 1. who won
            StartCoroutine(Over(0.3f, t => { for (int i = 0; i < Heroes.Length; i++) R(Page + Heroes[i]).anchoredPosition = _rest[i] + Vector2.right * ((i < 2 ? -900f : 900f) * (1f - Ease(t))); }));
            yield return Over(0.34f, t => Scale(Page + "Title", Pop(t)));
            Hit(HapticKind.Medium);
            yield return Over(0.26f, t => Scale(Page + "Score", Slam(t)));
            Hit(HapticKind.Light);
            if (_hot) StartCoroutine(Over(0.35f, t => Scale(Page + "Streak", Pop(t))));
            yield return Wait(0.35f);

            // ---- 2. the rank
            yield return Over(0.26f, t => Scale(Page + "Rank", Pop(t)));
            if (_ranked)
            {
                yield return Over(0.24f, t => Scale(Page + "Rank/Ranked/Delta", Slam(t)));
                Hit(HapticKind.Medium);
                yield return Wait(0.1f);
                yield return Over(_after == _before ? 0.1f : 0.75f, t => PaintRank(Mathf.RoundToInt(Mathf.Lerp(_before, _after, Ease(t)))));
                bool got = NewReward() >= 0;
                if (got)
                {
                    Hit(HapticKind.Medium);
                    yield return Over(0.3f, t => Scale(Page + "Rank/Ranked/Reward", 1f + 0.35f * Mathf.Sin(t * Mathf.PI)));
                }
                if (PlayerRank.LeagueIndex(_after) > PlayerRank.LeagueIndex(_before)) yield return RankUp(PlayerRank.LeagueIndex(_after));
                yield return Wait(0.3f);
            }

            // ---- 3. the money
            if (_reward.granted) yield return Money();

            // ---- 4. the numbers, and on to the next match
            StartCoroutine(Over(0.3f, t => Scale(Page + "Stats", Ease(t))));
            Show(Page + "Menu", true);
            Show(Page + "Again", true);
            StartCoroutine(Over(0.3f, t => { Lift("Again", t); Lift("Menu", t); }));
            Show(Page + "Hurry", false);
            Show("Skip", false);
            float[] mine = { _mine.damage, _mine.hits, _mine.Accuracy, _mine.boosters, _mine.denies, _mine.stuns };
            float[] theirs = { _theirs.damage, _theirs.hits, _theirs.Accuracy, _theirs.boosters, _theirs.denies, _theirs.stuns };
            yield return Over(0.7f, t =>
            {
                for (int i = 0; i < Rows; i++)
                {
                    // fewer traps is better; for everything else more is better
                    bool lower = i == 5, same = Mathf.Approximately(mine[i], theirs[i]), done = t >= 1f;
                    Value(i, "Mine", mine[i] * Ease(t), done && !same && (mine[i] > theirs[i]) != lower);
                    Value(i, "Theirs", theirs[i] * Ease(t), done && !same && (theirs[i] > mine[i]) != lower);
                }
            });
        }

        /// <summary>The buttons come up from the bottom edge (their size belongs to the press effect).</summary>
        void Lift(string button, float t)
        {
            var r = R(Page + button);
            r.anchoredPosition = new Vector2(r.anchoredPosition.x, Mathf.LerpUnclamped(-160f, 138f, Pop(t)));
        }

        IEnumerator Money()
        {
            yield return Over(0.3f, t => Scale(Page + "Money", Pop(t)));
            Hit(HapticKind.Medium);
            StartCoroutine(Over(0.3f, t => Scale(Page + "Money/Pile", Pop(t))));
            yield return Over(0.2f, t => Scale(Page + "Money/Purse", Pop(t)));
            // it counts up big, then the coins run into the purse
            StartCoroutine(Over(0.26f, t => Scale(Page + "Money/Amount", Slam(t))));
            yield return Over(0.6f, t => { _coins = Mathf.RoundToInt(_reward.coins * Ease(t)); PaintMoney(); });
            Hit(HapticKind.Medium);
            Pour(PassRewardKind.Coins, _reward.coins, T(Page + "Money/Pile"));
            yield return Wait(0.35f);
            yield return Over(0.22f, t => Scale(Page + "Money/Xp", Pop(t)));
            Hit(HapticKind.Light);
            yield return Over(0.22f, t => Scale(Page + "Money/Pack", Pop(t)));
            Hit(HapticKind.Light);
            yield return Wait(0.45f);

            // ---- goals and daily wins one by one; their coins join the big number
            int lines = _reward.bonus != null ? Mathf.Min(_reward.bonus.Length, Bonuses) : 0;
            for (int i = 0; i < lines; i++)
            {
                string plate = Page + "Bonus/B" + i;
                var line = _reward.bonus[i];
                yield return Over(0.28f, t => Scale(plate, Pop(t)));
                Hit(HapticKind.Medium);
                if (line.kind == PassRewardKind.Coins)
                {
                    int from = _coins;
                    Pour(PassRewardKind.Coins, line.amount, T(plate + "/Icon"));
                    yield return Wait(0.3f);
                    yield return Over(0.3f, t => { _coins = from + Mathf.RoundToInt(line.amount * t); PaintMoney(); Scale(Page + "Money/Amount", 1f + 0.14f * Mathf.Sin(t * Mathf.PI)); });
                }
                yield return Wait(0.2f);
            }
            yield return Wait(0.15f);
        }

        /// <summary>Coins fly from a picture into the purse, which counts up as they land.</summary>
        void Pour(PassRewardKind kind, int amount, Transform from)
        {
            var fly = RewardFly.Instance;
            if (fly == null || _skip || from == null) { _purse += amount; PaintMoney(); return; }
            int count = RewardFly.CountFor(amount), rest = amount;
            fly.Send(Icon(kind), from.position, T(Page + "Money/Purse/Icon"), count, 96f, left =>
            {
                if (this == null) return;
                int part = left == 0 ? rest : Mathf.Min(rest, Mathf.CeilToInt(amount / (float)count));
                rest -= part;
                _purse += part;
                PaintMoney();
            });
        }

        void PaintMoney()
        {
            Txt(Page + "Money/Amount", "+" + _coins);
            Txt(Page + "Money/Purse/Total", _purse.ToString("N0"));
        }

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
            var step = PlayerProfile.Road[shown];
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
            _skip = false; // the money that follows deserves to be seen
        }

        void Value(int row, string side, float value, bool better)
        {
            string path = Page + "Stats/R" + row + "/" + side;
            Txt(path, Mathf.RoundToInt(value) + (row == 2 ? "%" : ""));
            Tint(path, better ? new Color(1f, 0.84f, 0.23f) : side == "Mine" ? new Color(0.55f, 0.9f, 1f) : new Color(1f, 0.66f, 0.6f));
        }
    }
}
