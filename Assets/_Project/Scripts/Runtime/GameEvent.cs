using System;
using UnityEngine;

namespace DawnOfPlay.HitMaster
{
    /// <summary>
    /// The event mode and its timer. It is open for a week, then closed for a week, then open again, and so on. There is no
    /// server: the dates below are in the game and every phone works it out from its own clock (in world time, so it opens and
    /// closes at the same moment everywhere).
    /// The first and only event so far: WARP DUEL, a 1v1 in the arena with the warp gates (see Arena and WarpCourt).
    /// </summary>
    public static class GameEvent
    {
        public const string Name = "WARP DUEL", Line = "Throw backwards, hit from behind!";
        /// <summary>The skin that only its prizes bring (HeroSkin.id, see PlayerProfile.Event).</summary>
        public const string Skin = "boomer_astro";
        public static bool IsPrize(HeroSkin skin) => skin != null && skin.id == Skin;

        /// <summary>Somebody can have won it by now (the first time it takes a few days).</summary>
        public static bool PrizeAround => (DateTime.UtcNow - First).TotalDays > 2.5;

        /// <summary>A new player learns the ordinary duel first: it opens after this many.</summary>
        public const int FromDuels = 5;
        public static bool Unlocked => PlayerProfile.Matches >= FromDuels;

        /// <summary>The first time it opens, how long it stays open, and how long it is away after that (0 = it never is).</summary>
        static readonly DateTime First = new DateTime(2026, 12, 23, 12, 0, 0, DateTimeKind.Utc);
        public const int OpenDays = 7, AwayDays = 7;

        /// <summary>For the debug panel: the calendar, always open, about to close, closed.</summary>
        public enum Test { Calendar, Open, LastMinute, Closed }
        public static Test Pretend { get; private set; }
        static DateTime _pretendEnd;

        const string SeenKey = "hm.eventSeen", TipKey = "hm.eventTips";
        /// <summary>The first matches say in words what is special here.</summary>
        const int Tips = 3;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Fresh() => Pretend = Test.Calendar;

        public static void SetPretend(Test what)
        {
            Pretend = what;
            _pretendEnd = DateTime.UtcNow + (what == Test.LastMinute ? TimeSpan.FromSeconds(60) : what == Test.Open ? new TimeSpan(6, 23, 59, 59) : new TimeSpan(3, 4, 0, 0));
        }

        /// <summary>How often it has opened so far, this time included. 0 = not yet.</summary>
        static int Times
        {
            get
            {
                double days = (DateTime.UtcNow - First).TotalDays;
                return days < 0 ? 0 : 1 + (int)(days / (OpenDays + AwayDays));
            }
        }

        /// <summary>Which opening the stars and prizes of a player belong to.</summary>
        public static int Number => Mathf.Max(1, Times);

        static DateTime Opened => First.AddDays((Times - 1) * (OpenDays + AwayDays));

        public static bool Open
        {
            get
            {
                if (Pretend == Test.Closed || (Pretend == Test.LastMinute && DateTime.UtcNow >= _pretendEnd)) return false;
                if (Pretend != Test.Calendar) return true;
                return Times > 0 && DateTime.UtcNow < Opened.AddDays(OpenDays);
            }
        }

        /// <summary>Until it closes, or while it is closed: until it opens again.</summary>
        public static TimeSpan Left
        {
            get
            {
                var to = Pretend == Test.LastMinute && !Open ? _pretendEnd.AddDays(AwayDays)
                    : Pretend != Test.Calendar ? _pretendEnd
                    : Times == 0 ? First
                    : Opened.AddDays(Open ? OpenDays : OpenDays + AwayDays);
                var left = to - DateTime.UtcNow;
                return left < TimeSpan.Zero ? TimeSpan.Zero : left;
            }
        }

        /// <summary>6d 23h, then 23h 59m, and the last hour with its seconds.</summary>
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

        /// <summary>The last day: the clock turns red.</summary>
        public static bool Ending => Open && Left.TotalHours < 24;

        /// <summary>It opened and the player has not looked at it in the mode window yet.</summary>
        public static bool News => Open && Unlocked && PlayerPrefs.GetInt(SeenKey, 0) != Mathf.Max(1, Times);
        public static void Seen() => PlayerPrefs.SetInt(SeenKey, Mathf.Max(1, Times));
        public static void Unsee()
        {
            PlayerPrefs.DeleteKey(SeenKey);
            PlayerPrefs.DeleteKey(TipKey);
        }

        /// <summary>True for the first few matches of a player: explain the gates once more.</summary>
        public static bool TakeTip()
        {
            int given = PlayerPrefs.GetInt(TipKey, 0);
            if (given >= Tips) return false;
            PlayerPrefs.SetInt(TipKey, given + 1);
            return true;
        }
    }
}
