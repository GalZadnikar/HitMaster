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

        public const int WinTrophies = 30;
        /// <summary>Below this nothing is lost, so the first matches only go up.</summary>
        public const int SafeTrophies = 60;
        /// <summary>The bots play at full strength from here on.</summary>
        public const int FullBotSkillTrophies = 1300;

        const string Key = "hm.trophies";
        const string BestKey = "hm.trophiesBest";
        const string StreakKey = "hm.streak";

        /// <summary>The menu shows the streak from this many wins in a row.</summary>
        public const int StreakShown = 3;
        /// <summary>Ranked wins in a row. A loss, or leaving a match, sets it back to 0.</summary>
        public static int Streak => Mathf.Max(0, PlayerPrefs.GetInt(StreakKey, 0));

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
                case 0: return 10;
                case 1: return 15;
                case 2: return 20;
                default: return 25;
            }
        }

        /// <summary>What a win or a loss would change, without changing anything.</summary>
        public static int Preview(bool won, int trophies) => won ? WinTrophies : -Mathf.Min(LossTrophies(trophies), trophies);

        /// <summary>Books the result of a ranked match. Returns the change.</summary>
        public static int Apply(bool won)
        {
            int before = Trophies;
            int delta = Preview(won, before);
            PlayerPrefs.SetInt(StreakKey, won ? Streak + 1 : 0);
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
            Set(Trophies);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Fresh() => Changed = null;

        /// <summary>How good the bots are for this player, 0 (beginner) .. 1 (full strength).</summary>
        public static float BotSkill => Mathf.Clamp01(Trophies / (float)FullBotSkillTrophies);
    }
}
