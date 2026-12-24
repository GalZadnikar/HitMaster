using UnityEngine;

namespace DawnOfPlay.HitMaster
{
    /// <summary>How the bonus box looks: a cube of glass in the bonus's colour with its sign inside (shader HitMaster/Power Cube).</summary>
    public static class PowerCube
    {
        /// <summary>The middle of the cube over the ground.</summary>
        public const float Middle = 0.7f;

        /// <summary>How the signs lie in their texture (CubeSigns.png): the bonuses in the order of BonusType, from FirstHero on the heroes' own.</summary>
        public const int Across = 8, Down = 4, FirstHero = 10;

        static readonly int BaseId = Shader.PropertyToID("_BaseColor"), DeepId = Shader.PropertyToID("_Deep"), RectId = Shader.PropertyToID("_SignRect"),
            CrackId = Shader.PropertyToID("_Crack"), FlashId = Shader.PropertyToID("_Flash"), MatchId = Shader.PropertyToID("_Match");

        /// <summary>'sign' comes from SignOf; 'crack' and 'flash' from 0 to 1. The colour grading of a match needs brighter glass.</summary>
        public static void Dress(MaterialPropertyBlock block, Color color, Color deep, int sign, float crack, float flash, bool inMatch)
        {
            block.SetColor(BaseId, color);
            block.SetColor(DeepId, deep);
            block.SetVector(RectId, new Vector4(sign % Across / (float)Across, sign / Across / (float)Down, 1f / Across, 1f / Down));
            block.SetFloat(CrackId, crack);
            block.SetFloat(FlashId, flash);
            block.SetFloat(MatchId, inMatch ? 1f : 0f);
        }

        /// <summary>The bonus made for this hero, with a picture of its own.</summary>
        static bool Own(BonusType type, ChampionDef champion) => type == BonusType.Special && champion != null && champion.specialIcon != null;

        /// <summary>Which sign in the texture belongs to a bonus.</summary>
        public static int SignOf(BonusType type, ChampionDef champion)
        {
            if (Own(type, champion))
                for (int i = 0; i < Champions.Count && FirstHero + i < Across * Down; i++)
                    if (Champions.Get(i).specialIcon == champion.specialIcon) return FirstHero + i;     // not the hero itself: a skin has a copy
            return Mathf.Clamp((int)type, 0, FirstHero - 1);
        }

        public static Color ColorOf(BonusType type, ChampionDef champion) => Own(type, champion) ? champion.color : Bonus.Color(type);

        /// <summary>The colour in the depth of the glass: darker and stronger, never muddy.</summary>
        public static Color DeepOf(BonusType type, ChampionDef champion)
        {
            if (Own(type, champion)) return Night(champion.color);
            switch (type)
            {
                case BonusType.DoubleThrow: return new Color32(221, 61, 12, 255);
                case BonusType.RapidFire: return new Color32(245, 160, 20, 255);
                case BonusType.Heal: return new Color32(18, 173, 92, 255);
                case BonusType.TripleShot: return new Color32(196, 43, 180, 255);
                case BonusType.Special: return new Color32(106, 44, 245, 255);
                case BonusType.Damage: return new Color32(179, 15, 69, 255);
                case BonusType.Giant: return new Color32(48, 64, 216, 255);
                case BonusType.Tiny: return new Color32(86, 189, 18, 255);
                default: return new Color32(22, 155, 224, 255);
            }
        }

        static Color Night(Color c)
        {
            Color.RGBToHSV(c, out float h, out float s, out _);
            float d = h * 360f;
            d += d > 75f && d < 150f ? 26f : d <= 75f || d > 330f ? -24f : 24f;
            return Color.HSVToRGB(Mathf.Repeat(d / 360f, 1f), Mathf.Max(s, 0.92f), 0.8f);
        }
    }
}
