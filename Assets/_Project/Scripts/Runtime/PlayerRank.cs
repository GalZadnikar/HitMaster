using System;
using UnityEngine;

namespace DawnOfPlay.HitMaster
{
    /// <summary>
    /// The player's rank: trophies won and lost in ranked matches, grouped into leagues.
    /// Kept on this device (PlayerPrefs) until there are accounts and a server to hold it.
    /// For now a ranked match is one against bots (1v1 or 2v2); the bots get better as the trophies go up.
    /// Matches with friends over a join code or Wi-Fi are friendly: no trophies either way.
    /// </summary>
    public static class PlayerRank
    {
        public struct League
        {
            public string name;
            /// <summary>Trophies needed to be in this league.</summary>
            public int from;
            public Color color;
        }

        public static readonly League[] Leagues =
        {
            new League { name = "Bronze", from = 0, color = new Color(0.86f, 0.55f, 0.3f) },
            new League { name = "Silver", from = 150, color = new Color(0.8f, 0.86f, 0.94f) },
            new League { name = "Gold", from = 400, color = new Color(1f, 0.81f, 0.2f) },
            new League { name = "Platinum", from = 800, color = new Color(0.4f, 0.95f, 0.88f) },
            new League { name = "Diamond", from = 1300, color = new Color(0.5f, 0.72f, 1f) },
            new League { name = "Master", from = 2000, color = new Color(0.93f, 0.45f, 1f) },
        };

        /// <summary>Trophies for a win: a duel pays less than a crew battle, where you also depend on a teammate.</summary>
        public const int DuelTrophies = 15, CrewTrophies = 20;
        public static int WinTrophies(bool teams) => teams ? CrewTrophies : DuelTrophies;
        /// <summary>Below this nothing is lost, so the first matches only go up.</summary>
        public const int SafeTrophies = 60;

        const string Key = "hm.trophies";
        const string BestKey = "hm.trophiesBest";
        const string StreakKey = "hm.streak", LossKey = "hm.losses";

        /// <summary>The menu shows the streak from this many wins in a row.</summary>
        public const int StreakShown = 3;
        /// <summary>Ranked wins in a row. A loss, or leaving a match, sets it back to 0.</summary>
        public static int Streak => Mathf.Max(0, PlayerPrefs.GetInt(StreakKey, 0));

        /// <summary>Ranked losses in a row. A win sets it back to 0.</summary>
        public static int Losses => Mathf.Max(0, PlayerPrefs.GetInt(LossKey, 0));

        /// <summary>Raised after the trophies changed.</summary>
        public static event Action Changed;

        public static int Trophies => Mathf.Max(0, PlayerPrefs.GetInt(Key, 0));
        public static int Best => Mathf.Max(Trophies, PlayerPrefs.GetInt(BestKey, 0));

        public static bool Counts(MatchMode mode) => mode == MatchMode.Bot || mode == MatchMode.TeamBots;

        public static int LeagueIndex(int trophies)
        {
            int index = 0;
            for (int i = 0; i < Leagues.Length; i++)
                if (trophies >= Leagues[i].from) index = i;
            return index;
        }

        static Sprite[] _icons;
        /// <summary>The league's badge (Art/Resources/Ranks, one picture per league name).</summary>
        public static Sprite Icon(int league)
        {
            if (_icons == null || _icons.Length != Leagues.Length || _icons[0] == null)
            {
                _icons = new Sprite[Leagues.Length];
                for (int i = 0; i < _icons.Length; i++) _icons[i] = Resources.Load<Sprite>("Ranks/" + Leagues[i].name);
            }
            return _icons[Mathf.Clamp(league, 0, _icons.Length - 1)];
        }

        public static League LeagueOf(int trophies) => Leagues[LeagueIndex(trophies)];

        /// <summary>The league's range. In the top league 'to' is the same as 'from'.</summary>
        public static void Range(int trophies, out int from, out int to)
        {
            int i = LeagueIndex(trophies);
            from = Leagues[i].from;
            to = i + 1 < Leagues.Length ? Leagues[i + 1].from : from;
        }

        /// <summary>How far through the current league, 0..1 (1 in the top league).</summary>
        public static float Progress01(int trophies)
        {
            Range(trophies, out int from, out int to);
            return to <= from ? 1f : Mathf.Clamp01((trophies - from) / (float)(to - from));
        }

        /// <summary>Trophies a loss costs at this rank (more in higher leagues, nothing at the very start).</summary>
        public static int LossTrophies(int trophies)
        {
            if (trophies < SafeTrophies) return 0;
            switch (LeagueIndex(trophies))
            {
                case 0: return 5;
                case 1: return 7;
                case 2: return 10;
                default: return 12;
            }
        }

        /// <summary>What a win or a loss would change, without changing anything.</summary>
        public static int Preview(bool won, int trophies, bool teams) => won ? WinTrophies(teams) : -Mathf.Min(LossTrophies(trophies), trophies);

        /// <summary>Books the result of a ranked match. Returns the change.</summary>
        public static int Apply(bool won, bool teams)
        {
            int before = Trophies;
            int delta = Preview(won, before, teams);
            PlayerPrefs.SetInt(StreakKey, won ? Streak + 1 : 0);
            PlayerPrefs.SetInt(LossKey, won ? 0 : Losses + 1);
            Set(before + delta);
            return delta;
        }

        public static void Set(int trophies)
        {
            trophies = Mathf.Max(0, trophies);
            int best = Mathf.Max(PlayerPrefs.GetInt(BestKey, 0), trophies);
            PlayerPrefs.SetInt(Key, trophies);
            PlayerPrefs.SetInt(BestKey, best);
            PlayerPrefs.Save();
            Changed?.Invoke();
        }

        // ---- for the debug panel

        /// <summary>These trophies, also as the most ever: a lower rank than before is possible.</summary>
        public static void Force(int trophies)
        {
            PlayerPrefs.SetInt(BestKey, Mathf.Max(0, trophies));
            Set(trophies);
        }

        public static void ForceStreak(int wins)
        {
            PlayerPrefs.SetInt(StreakKey, Mathf.Max(0, wins));
            PlayerPrefs.SetInt(LossKey, 0);
            Set(Trophies);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Fresh() => Changed = null;

        // ---- who the bots are at this rank. X = trophies, Y = value; in between it goes up evenly.

        /// <summary>How well they play, 0 (beginner) .. 1 (master). A league is worth about 0.15 to 0.2.</summary>
        static readonly Vector2[] SkillAt = { new Vector2(0, 0.04f), new Vector2(60, 0.12f), new Vector2(150, 0.25f), new Vector2(400, 0.4f), new Vector2(800, 0.58f), new Vector2(1300, 0.76f), new Vector2(2000, 0.95f) };
        /// <summary>The hero level that belongs to this rank.</summary>
        static readonly Vector2[] LevelAt = { new Vector2(0, 1), new Vector2(150, 3), new Vector2(400, 5), new Vector2(800, 7), new Vector2(1300, 9), new Vector2(2000, 10) };
        /// <summary>No bot is further than this from the player's own hero level, so an upgrade helps but never decides.</summary>
        const int MostLevelsApart = 2;

        static float Along(Vector2[] curve, float x)
        {
            for (int i = 1; i < curve.Length; i++)
                if (x <= curve[i].x) return Mathf.Lerp(curve[i - 1].y, curve[i].y, Mathf.InverseLerp(curve[i - 1].x, curve[i].x, x));
            return curve[curve.Length - 1].y;
        }

        /// <summary>
        /// How good the bots are for this player right now, 0 (beginner) .. 1 (master). After two losses in a row the next
        /// opponents are a little easier, after three wins a little harder.
        /// </summary>
        public static float BotSkill
        {
            get
            {
                float run = Losses >= 2 ? -0.05f * Mathf.Min(3, Losses - 1) : Streak >= StreakShown ? 0.03f * Mathf.Min(4, Streak - StreakShown + 1) : 0f;
                return Mathf.Clamp01(Along(SkillAt, Trophies) + run);
            }
        }

        /// <summary>
        /// Hero level for a bot against a hero of level 'mine': between that level and what this rank asks for, one more or less
        /// by chance. So an upgrade makes the next matches easier, and a higher rank brings stronger heroes.
        /// </summary>
        public static int BotLevel(int mine)
        {
            int level = Mathf.RoundToInt((mine + Along(LevelAt, Trophies)) * 0.5f) + UnityEngine.Random.Range(-1, 2);
            int most = Trophies < SafeTrophies ? mine : mine + MostLevelsApart;
            return Mathf.Clamp(Mathf.Clamp(level, mine - MostLevelsApart, most), 1, PlayerProfile.MaxLevel);
        }
    }
}
