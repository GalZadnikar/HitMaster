using UnityEngine;

namespace DawnOfPlay.HitMaster
{
    // The event's own prizes (GameEvent): the reason to play it. Every finished duel in it brings stars, won or lost, and the first
    // win of a day brings more. The stars open eight prizes; the last one is a skin that can't be had anywhere else.
    // They start over whenever the event opens again.
    public static partial class PlayerProfile
    {
        // ---- tuning
        public const int WinStars = 3, LossStars = 1, FirstWinStars = 3;
        /// <summary>
        /// Stars for each prize, counted from the start. All of them take about 28 duels with a win every day: four a day while the
        /// event is open, on top of everything a normal duel pays.
        /// </summary>
        static readonly int[] EventAt = { 5, 11, 18, 26, 36, 48, 61, 75 };
        static readonly Prize[] EventTrack =
        {
            Coin(50), Pack(1), Coin(100), Gem(10), Pack(2), Coin(200), Pack(3), Star(PassRewardKind.Look),
        };
        /// <summary>Gems for players who won the skin the last time.</summary>
        const int EventSkinInstead = 40;

        public static int EventSteps => EventTrack.Length;
        public static int EventStars => D.eventStars;
        public static int EventNeed(int step) => EventAt[Mathf.Clamp(step, 0, EventAt.Length - 1)];
        /// <summary>The next win today brings more.</summary>
        public static bool EventFirstWin => D.eventDay != _d.day;

        /// <summary>The first prize that is still out of reach, -1 when there is none.</summary>
        public static int EventNext
        {
            get
            {
                for (int i = 0; i < EventAt.Length; i++) if (EventStars < EventAt[i]) return i;
                return -1;
            }
        }

        public static void EventReward(int step, out PassRewardKind kind, out int amount) => EventReward(step, EventTaken(step), out kind, out amount);

        static void EventReward(int step, bool taken, out PassRewardKind kind, out int amount)
        {
            var prize = EventTrack[Mathf.Clamp(step, 0, EventTrack.Length - 1)];
            kind = prize.kind;
            amount = prize.amount;
            if (kind == PassRewardKind.Cards) amount = CardAmount(amount, FocusHero);
            if (kind != PassRewardKind.Look) return;
            amount = Skins.Find(GameEvent.Skin);
            if (amount > 0 && (taken || !SkinOwned(Skins.Get(amount)))) return;
            kind = PassRewardKind.Gems;
            amount = EventSkinInstead;
        }

        public static bool EventTaken(int step) => (D.eventTaken >> step & 1) == 1;
        public static bool EventReady(int step) => step >= 0 && step < EventAt.Length && EventStars >= EventAt[step] && !EventTaken(step);
        public static int EventToClaim
        {
            get
            {
                int n = 0;
                for (int i = 0; i < EventAt.Length; i++) if (EventReady(i)) n++;
                return n;
            }
        }

        public static bool ClaimEvent(int step)
        {
            if (!EventReady(step)) return false;
            EventReward(step, out var kind, out int amount);
            Give(kind, amount);
            _d.eventTaken |= 1 << step;
            Save();
            return true;
        }

        /// <summary>A duel of the event is over. The line for the result screen.</summary>
        static RewardLine AddStars(bool won)
        {
            bool first = won && _d.eventDay != _d.day;
            int stars = (won ? WinStars : LossStars) + (first ? FirstWinStars : 0);
            if (first) _d.eventDay = _d.day;
            _d.eventStars += stars;
            return new RewardLine { name = first ? "FIRST WIN TODAY" : "WARP STARS", kind = PassRewardKind.Stars, amount = stars, later = true };
        }

        /// <summary>The event closed, or it opened again: what was reached and not claimed is given out, and a new one starts from nothing.</summary>
        static void RollEvent()
        {
            if (_silent || Champions.Count == 0) return;
            int now = GameEvent.Number;
            bool again = _d.eventNumber != now;
            if (!again && GameEvent.Open) return;
            int stars = _d.eventStars, taken = _d.eventTaken, reached = 0;
            for (int i = 0; i < EventAt.Length; i++) if (stars >= EventAt[i]) reached |= 1 << i;
            if (!again && (reached & ~taken) == 0) return;
            // first, because what follows reads the profile again
            _d.eventNumber = now;
            _d.eventStars = again ? 0 : stars;
            _d.eventTaken = again ? 0 : reached;
            for (int i = 0; i < EventAt.Length; i++)
            {
                if ((reached >> i & 1) == 0 || (taken >> i & 1) == 1) continue;
                EventReward(i, false, out var kind, out int amount);
                Give(kind, amount);
                LateEvent++;
            }
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(_d));
        }

        /// <summary>Prizes of the event that were given out because nobody had claimed them. The menu says so once.</summary>
        public static int LateEvent;
    }
}
