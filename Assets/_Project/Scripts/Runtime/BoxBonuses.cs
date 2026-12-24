using UnityEngine;

namespace DawnOfPlay.HitMaster
{
    /// <summary>
    /// What the bonus boxes of a hero can hold. The player sets up three boxes, one bonus each, and every box that falls on
    /// their side is one of the three, all equally likely. The hero's own special is a choice like the others. Four choices are
    /// there from the start, hero levels open the rest. There is nothing to upgrade here: it is about which bonuses you like,
    /// not about being stronger. All numbers are playtest values.
    /// </summary>
    public static class BoxBonuses
    {
        /// <summary>Boxes to set up.</summary>
        public const int Slots = 3;
        /// <summary>Hero level that opens each choice.</summary>
        static readonly int[] OpensAt = { 1, 1, 1, 1, 4, 7 };
        /// <summary>How many choices are open from the first level.</summary>
        public const int AtStart = 4;
        public const int Most = 6;

        /// <summary>
        /// Everything this hero can choose from, in the order it opens (the order of ChampionDef.bonuses; the special and healing
        /// always come first). The first three are in the boxes until the player changes them.
        /// </summary>
        public static BonusType[] Choices(ChampionDef hero)
        {
            var list = new System.Collections.Generic.List<BonusType> { BonusType.Special, BonusType.Heal };
            if (hero != null && hero.bonuses != null)
                foreach (var type in hero.bonuses)
                    if (!list.Contains(type) && list.Count < Most) list.Add(type);
            return list.ToArray();
        }

        public static int OpenLevel(int choice) => OpensAt[Mathf.Clamp(choice, 0, OpensAt.Length - 1)];
        public static bool IsOpen(int choice, Loadout with) => with.everything || with.level >= OpenLevel(choice);

        /// <summary>The choice that this level opens, or -1.</summary>
        public static int NewAt(ChampionDef hero, int level)
        {
            int all = Choices(hero).Length;
            for (int i = AtStart; i < all; i++) if (OpenLevel(i) == level) return i;
            return -1;
        }

        /// <summary>How many choices are open.</summary>
        public static int Open(ChampionDef hero, Loadout with)
        {
            int n = 0, all = Choices(hero).Length;
            for (int i = 0; i < all; i++) if (IsOpen(i, with)) n++;
            return n;
        }

        // ---- the three boxes as one small number (it fits in a byte): 0 = nothing picked yet

        public static int Code(int a, int b, int c) => a == b || b == c || a == c ? 0 : 1 + a + Most * b + Most * Most * c;

        /// <summary>The choice in each of the three boxes. When one of them is not open (any more), the first three.</summary>
        public static void Picked(ChampionDef hero, Loadout with, int[] into)
        {
            int rest = with.boxes - 1, all = Choices(hero).Length;
            bool fine = rest >= 0;
            for (int i = 0; i < Slots; i++, rest /= Most)
            {
                into[i] = rest % Most;
                fine &= into[i] >= 0 && into[i] < all && IsOpen(into[i], with);
            }
            if (fine && into[0] != into[1] && into[1] != into[2] && into[0] != into[2]) return;
            for (int i = 0; i < Slots; i++) into[i] = i;
        }

        static readonly int[] _picked = new int[Slots];

        /// <summary>What the next box holds. A heal nobody needs becomes one of the other two.</summary>
        public static BonusType Draw(ChampionDef hero, Loadout with, bool healthy)
        {
            var all = Choices(hero);
            Picked(hero, with, _picked);
            int box = Random.Range(0, Slots);
            if (all[_picked[box]] == BonusType.Heal && healthy) box = (box + Random.Range(1, Slots)) % Slots;
            return all[_picked[box]];
        }

        /// <summary>For bots: any three. When one of them is not open at their level they have the first three.</summary>
        public static int RandomCode()
        {
            int a = Random.Range(0, Most), b = (a + Random.Range(1, Most)) % Most, c;
            do c = Random.Range(0, Most); while (c == a || c == b);
            return Code(a, b, c);
        }

        // ---- words

        public static string Name(BonusType type, ChampionDef hero) => Bonus.Announcement(type, hero).TrimEnd('!');

        /// <summary>One line about it, with the numbers of a real fighter.</summary>
        public static string Text(BonusType type, ChampionDef hero, Fighter f)
        {
            string time = " for " + f.BonusDuration(type).ToString("0.#") + "\u00a0s."; // the number and its unit stay on one line
            switch (type)
            {
                case BonusType.Heal: return "Every hit on the box heals you. Breaking it heals " + f.healOnBreak.ToString("0") + " more.";
                case BonusType.Speed: return "Run " + Percent(f.speedMultiplier) + " faster" + time;
                case BonusType.RapidFire: return "Reload " + (1f / Mathf.Max(0.05f, f.rapidFireCooldownMultiplier)).ToString("0") + " times as fast" + time;
                case BonusType.DoubleThrow: return "Every throw comes twice" + time;
                case BonusType.TripleShot: return "Throw three at once" + time;
                case BonusType.Damage: return "Every hit does " + (Mathf.Approximately(f.damageBonusMultiplier, 2f) ? "double" : f.damageBonusMultiplier.ToString("0.#") + " times the") + " damage" + time;
                case BonusType.Giant: return "Grow big: hits do " + Mathf.RoundToInt((1f - f.giantToughness) * 100f) + "% less damage to you" + time;
                case BonusType.Tiny: return "Shrink: hard to hit, and " + Percent(f.tinySpeed) + " faster" + time;
                default: return (hero != null && !string.IsNullOrEmpty(hero.specialHint) ? hero.specialHint : "Stronger throws") + time;
            }
        }

        static string Percent(float factor) => Mathf.RoundToInt((factor - 1f) * 100f) + "%";
    }
}
