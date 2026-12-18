using UnityEngine;

namespace DawnOfPlay.HitMaster
{
    /// <summary>What a bonus box can give. Every bonus is timed; durations and strengths live on the Fighter.</summary>
    public enum BonusType
    {
        /// <summary>Every throw is followed by a second projectile in the same direction.</summary>
        DoubleThrow,
        /// <summary>Much shorter cooldown between throws.</summary>
        RapidFire,
        /// <summary>Health regenerates while it is active.</summary>
        Heal,
        /// <summary>Faster movement.</summary>
        Speed,
        /// <summary>Every throw becomes a three-way spread: one straight, one angled left, one angled right.</summary>
        TripleShot,
    }

    public static class Bonus
    {
        public const int Count = 5;

        /// <summary>Short text for the HUD chip and the tag over the box.</summary>
        public static string Label(BonusType type)
        {
            switch (type)
            {
                case BonusType.DoubleThrow: return "x2";
                case BonusType.RapidFire: return "RAPID";
                case BonusType.Heal: return "HEAL";
                case BonusType.TripleShot: return "3-WAY";
                default: return "SPEED";
            }
        }

        /// <summary>Text for the popup when the bonus is collected.</summary>
        public static string Announcement(BonusType type)
        {
            switch (type)
            {
                case BonusType.DoubleThrow: return "DOUBLE THROW!";
                case BonusType.RapidFire: return "RAPID FIRE!";
                case BonusType.Heal: return "HEALING!";
                case BonusType.TripleShot: return "TRIPLE SHOT!";
                default: return "SPEED UP!";
            }
        }

        public static Color Color(BonusType type)
        {
            switch (type)
            {
                case BonusType.DoubleThrow: return new Color(1f, 0.55f, 0.12f);
                case BonusType.RapidFire: return new Color(1f, 0.88f, 0.2f);
                case BonusType.Heal: return new Color(0.35f, 0.92f, 0.4f);
                case BonusType.TripleShot: return new Color(1f, 0.42f, 0.72f);
                default: return new Color(0.35f, 1f, 0.92f);
            }
        }
    }
}
