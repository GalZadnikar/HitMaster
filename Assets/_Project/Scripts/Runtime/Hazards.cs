using UnityEngine;

namespace DawnOfPlay.HitMaster
{
    /// <summary>What the arena itself throws at both sides during a match. Every arena has its own.</summary>
    public enum HazardKind
    {
        /// <summary>The old spikes (prototype scene, or an arena without its own hazard).</summary>
        Spikes,
        /// <summary>Forest: roots that grab and hold whoever steps in.</summary>
        Roots,
        /// <summary>Snow: patches of ice that slow whoever is on them.</summary>
        Ice,
        /// <summary>Volcano: pools of lava that burn whoever stands in them.</summary>
        Lava,
        /// <summary>Beach: stones and pineapples that fall down and stay in the way until somebody shoots them (BonusBox.Blocker).</summary>
        Blockers,
    }

    /// <summary>The words and colours of the hazards.</summary>
    public static class Hazards
    {
        public static string Title(HazardKind kind)
        {
            switch (kind)
            {
                case HazardKind.Roots: return "GRABBING ROOTS!";
                case HazardKind.Ice: return "THIN ICE!";
                case HazardKind.Lava: return "LAVA SPOTS!";
                case HazardKind.Blockers: return "HEADS UP!";
                default: return "LOOK OUT!";
            }
        }

        public static string Line(HazardKind kind)
        {
            switch (kind)
            {
                case HazardKind.Roots: return "STEP IN AND THEY HOLD YOU";
                case HazardKind.Ice: return "IT SLOWS YOU DOWN";
                case HazardKind.Lava: return "THEY BURN WHILE YOU STAND IN THEM";
                case HazardKind.Blockers: return "THEY BLOCK YOUR WAY: SHOOT THEM";
                default: return "SPIKES STUN YOU: RUN AROUND THEM";
            }
        }

        public static Color Tint(HazardKind kind)
        {
            switch (kind)
            {
                case HazardKind.Roots: return new Color(0.86f, 0.5f, 1f);
                case HazardKind.Ice: return new Color(0.56f, 0.93f, 1f);
                case HazardKind.Lava: return new Color(1f, 0.6f, 0.16f);
                default: return new Color(1f, 0.85f, 0.2f);
            }
        }
    }
}
