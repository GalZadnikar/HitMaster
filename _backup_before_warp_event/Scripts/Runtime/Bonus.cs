using UnityEngine;

namespace DawnOfPlay.HitMaster
{
    /// <summary>What a bonus box can give. Every bonus is timed; durations and strengths live on the Fighter.</summary>
    public enum BonusType
    {
        /// <summary>Every throw is followed by a second one in the same direction.</summary>
        DoubleThrow,
        /// <summary>Ammo reloads much faster.</summary>
        RapidFire,
        /// <summary>Health regenerates while it is active.</summary>
        Heal,
        /// <summary>Faster movement.</summary>
        Speed,
        /// <summary>Every throw becomes a three-way spread: one straight, one angled left, one angled right.</summary>
        TripleShot,
        /// <summary>The champion's own power-up (giant cleaver, inferno trail, four-way split, big boom...).</summary>
        Special,
        /// <summary>Every shot hits twice as hard (also the shards of a split bolt and a closing black hole).</summary>
        Damage,
        /// <summary>The hero grows: easier to hit, but only half of every hit gets through.</summary>
        Giant,
        /// <summary>The hero shrinks: hard to hit and quick on its feet.</summary>
        Tiny,
    }

    public static class Bonus
    {
        public const int Count = 9;

        /// <summary>Short text for the HUD chip and the tag over the box. The special bonus is named by the champion.</summary>
        public static string Label(BonusType type, ChampionDef champion = null)
        {
            switch (type)
            {
                case BonusType.DoubleThrow: return "x2";
                case BonusType.RapidFire: return "RAPID";
                case BonusType.Heal: return "HEAL";
                case BonusType.TripleShot: return "3-WAY";
                case BonusType.Damage: return "x2 DMG";
                case BonusType.Giant: return "GIANT";
                case BonusType.Tiny: return "TINY";
                case BonusType.Special:
                    return champion != null && !string.IsNullOrEmpty(champion.specialLabel) ? champion.specialLabel : "POWER";
                default: return "SPEED";
            }
        }

        /// <summary>Text for the popup when the bonus is collected.</summary>
        public static string Announcement(BonusType type, ChampionDef champion = null)
        {
            switch (type)
            {
                case BonusType.DoubleThrow: return "DOUBLE THROW!";
                case BonusType.RapidFire: return "RAPID FIRE!";
                case BonusType.Heal: return "HEALING!";
                case BonusType.TripleShot: return "TRIPLE SHOT!";
                case BonusType.Damage: return "DOUBLE DAMAGE!";
                case BonusType.Giant: return "GIANT!";
                case BonusType.Tiny: return "TINY & FAST!";
                case BonusType.Special:
                    return champion != null && !string.IsNullOrEmpty(champion.specialAnnouncement) ? champion.specialAnnouncement : "POWER UP!";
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
                case BonusType.Special: return new Color(0.74f, 0.52f, 1f);
                case BonusType.Damage: return new Color(1f, 0.3f, 0.26f);
                case BonusType.Giant: return new Color(0.46f, 0.55f, 1f);
                case BonusType.Tiny: return new Color(0.78f, 1f, 0.24f);
                default: return new Color(0.35f, 1f, 0.92f);
            }
        }
    }
}
