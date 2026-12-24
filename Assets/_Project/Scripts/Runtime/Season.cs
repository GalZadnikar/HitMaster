using System;
using UnityEngine;

namespace DawnOfPlay.HitMaster
{
    /// <summary>
    /// The season: a month with a pass of its own (see PlayerProfile.Pass). At its end waits a hero nobody can buy while the season
    /// runs, and with the premium pass a skin for him. There is no server: the dates are in the game, and every phone works them out
    /// from its own clock (in world time). When a season ends the next one starts at once.
    ///
    /// A new season: one more entry in All, before the running one is over (and its hero on the home button: Photograph the season hero). Without a new entry the last one simply comes again;
    /// whoever has its prizes already gets coins and gems instead.
    /// </summary>
    public static class Season
    {
        public class Info
        {
            /// <summary>Shown on the pass and on the home screen.</summary>
            public string name;
            /// <summary>The prize at the end of the free track (ChampionDef.displayName).</summary>
            public string hero;
            /// <summary>Ids of the two skins of the premium track: one right at the start, and the one at the end, for the prize hero.</summary>
            public string firstSkin, lastSkin;
        }

        static readonly Info[] All =
        {
            new Info { name = "HEAT WAVE", hero = "Blaze", firstSkin = "prism_disco", lastSkin = "blaze_magma" },
        };

        public const int Days = 30;
        /// <summary>When season 1 begins.</summary>
        static readonly DateTime First = new DateTime(2026, 12, 23, 12, 0, 0, DateTimeKind.Utc);

        /// <summary>For the debug panel: seconds added to the clock.</summary>
        static double _shift;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Fresh() => _shift = 0;

        static DateTime Now => DateTime.UtcNow.AddSeconds(_shift);

        /// <summary>1 = the first season (also before it begins).</summary>
        public static int Number => 1 + Mathf.Max(0, (int)Math.Floor((Now - First).TotalDays / Days));

        public static Info Of(int number) => All[Mathf.Clamp(number - 1, 0, All.Length - 1)];
        public static Info Current => Of(Number);

        public static TimeSpan Left
        {
            get
            {
                var left = First.AddDays(Number * Days) - Now;
                return left < TimeSpan.Zero ? TimeSpan.Zero : left;
            }
        }

        /// <summary>29d 11h, then 11h 05m, and the last hour with its seconds.</summary>
        public static string Clock
        {
            get
            {
                var t = Left;
                if (t.TotalDays >= 1) return (int)t.TotalDays + "d " + t.Hours + "h";
                if (t.TotalHours >= 1) return t.Hours + "h " + t.Minutes.ToString("00") + "m";
                return t.Minutes + "m " + t.Seconds.ToString("00") + "s";
            }
        }

        /// <summary>The last three days: the clock turns red.</summary>
        public static bool Ending => Left.TotalDays < 3;

        /// <summary>Debug panel: one minute before the end, or the real time again.</summary>
        public static void Pretend(bool lastMinute) => _shift = lastMinute ? _shift + Math.Max(0, Left.TotalSeconds - 60) : 0;

        // ---- the prizes

        /// <summary>The prize hero of a season as an index into the roster, -1 when this build doesn't have him.</summary>
        public static int HeroOf(int number)
        {
            string name = Of(number).hero;
            for (int i = 0; i < Champions.Count; i++) if (Champions.Get(i).displayName == name) return i;
            return -1;
        }

        /// <summary>A skin of a season as a look (hero and skin, see Skins), -1 when there is no such skin.</summary>
        public static int SkinOf(int number, bool last)
        {
            string id = last ? Of(number).lastSkin : Of(number).firstSkin;
            for (int hero = 0; hero < Champions.Count; hero++)
            {
                var skins = Skins.Of(hero);
                for (int i = 0; i < skins.Length; i++) if (skins[i].id == id) return Skins.Look(hero, i + 1);
            }
            return -1;
        }

        public static int Hero => HeroOf(Number);

        /// <summary>This hero can only be won in the running season's pass: not bought, and not in packs.</summary>
        public static bool IsPrize(int hero) => hero >= 0 && hero == Hero;

        /// <summary>This skin only comes with the running season's premium pass.</summary>
        public static bool IsPrize(HeroSkin skin) => skin != null && (skin.id == Current.firstSkin || skin.id == Current.lastSkin);
    }
}
