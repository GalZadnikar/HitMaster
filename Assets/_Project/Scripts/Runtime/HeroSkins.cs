using System;
using System.Collections.Generic;
using UnityEngine;

namespace DawnOfPlay.HitMaster
{
    /// <summary>What kind of skin it is, from cheap to special. It only sets the price and the colour of its frame.</summary>
    public enum SkinTier
    {
        /// <summary>The same hero with other accessories and colours.</summary>
        Style,
        /// <summary>A whole outfit, and something else to throw.</summary>
        Deluxe,
        /// <summary>A joke, all the way to what it throws.</summary>
        Funny,
        /// <summary>A shader of its own.</summary>
        Ultra,
    }

    /// <summary>How the thing a hero throws sits in its hand.</summary>
    public enum HoldStyle
    {
        /// <summary>The way that fits the shot (see HeldWeapon).</summary>
        Default,
        Blade, Handle, Cup, Hover,
        /// <summary>A box or a keg that stands on the palm and turns with it.</summary>
        Crate,
    }

    public static class SkinTiers
    {
        public class Info
        {
            public string name;
            public Color color, dark;
            /// <summary>Price in gems for skins without one of their own.</summary>
            public int gems;
        }

        // Playtest values.
        static readonly Info[] All =
        {
            new Info { name = "STYLE", gems = 40, color = new Color(0.22f, 0.92f, 0.63f), dark = new Color(0.05f, 0.42f, 0.33f) },
            new Info { name = "DELUXE", gems = 120, color = new Color(0.16f, 0.75f, 1f), dark = new Color(0.05f, 0.3f, 0.7f) },
            new Info { name = "FUNNY", gems = 150, color = new Color(0.82f, 0.35f, 1f), dark = new Color(0.36f, 0.1f, 0.62f) },
            new Info { name = "ULTRA", gems = 300, color = new Color(1f, 0.76f, 0.16f), dark = new Color(0.72f, 0.24f, 0.05f) },
        };

        public static Info Of(SkinTier tier) => All[Mathf.Clamp((int)tier, 0, All.Length - 1)];
    }

    /// <summary>
    /// Another look for a hero. It never changes how the hero plays. Everything that is left empty stays as the hero has it.
    /// The list is Resources/Skins/SkinBook, made by HitMaster > Skins > Build hero skins (HitMasterBuilder.Skins.cs).
    /// </summary>
    [Serializable]
    public class HeroSkin
    {
        [Tooltip("Saved with the player's progress: never change it once players have it.")]
        public string id;
        [Tooltip("ChampionDef.displayName of the hero that can wear it.")]
        public string hero;
        public string displayName;
        public SkinTier tier;
        [Tooltip("Price in gems. 0 = the price of its kind.")]
        public int gems;
        [TextArea] public string note = "";
        [Tooltip("Light and rays around the hero while he wears it.")]
        public Color color = Color.white;

        [Header("Pictures (HitMaster > Skins > Photograph skins)")]
        public Sprite portrait;
        public Sprite cardArt;
        [Range(0.5f, 1f)] public float cardHead = 0.85f, faceHead = 0.95f;
        public Vector2 cardSides = new Vector2(0f, 1f);

        [Header("Body")]
        [Tooltip("Party Monster parts instead of the hero's own.")]
        public string[] lookParts = new string[0];
        public Material body, detail, horns;
        [Tooltip("Meshes of their own for parts of the same name, e.g. for shaders that paint in the modelled pose.")]
        public Mesh[] meshes = new Mesh[0];
        public HeroExtras extras;
        public AnimatorOverrideController animations;

        [Header("What it throws")]
        [Tooltip("In the hand. Empty = the hero's own prop, or for straight shots what the projectile shows.")]
        public GameObject held;
        public HoldStyle hold;
        [Tooltip("Variants of the hero's own projectiles: same numbers, other looks.")]
        public Projectile shot, shotEnemy, shards, ulti;

        public int Price => gems > 0 ? gems : SkinTiers.Of(tier).gems;
    }

    /// <summary>
    /// Finds skins and dresses heroes. A "look" is a hero and its skin in one number (hero in the lower four bits, skin above),
    /// so it fits where only a hero was before: a plain hero index is that hero in its default skin. It travels between phones as one byte.
    /// </summary>
    public static class Skins
    {
        /// <summary>Room for 16 heroes and 15 skins each.</summary>
        const int Bits = 4, Mask = 15;

        static SkinBook _book;
        static readonly Dictionary<string, HeroSkin[]> _of = new Dictionary<string, HeroSkin[]>();
        static readonly HeroSkin[] None = new HeroSkin[0];

        /// <summary>Debug panel: every bot wears a skin if its hero has one.</summary>
        public static bool BotsAlways;
        /// <summary>How often a bot wears a skin.</summary>
        public const float BotChance = 0.3f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Fresh()
        {
            _book = null;
            _of.Clear();
            BotsAlways = false;
        }

        /// <summary>The skins of a hero (or look), without the default one. Skin number 1 is the first of them.</summary>
        public static HeroSkin[] Of(int hero)
        {
            var def = Champions.Get(hero);
            if (def == null) return None;
            if (_of.TryGetValue(def.displayName, out var list) && list != null) return list;
            if (_book == null) _book = Resources.Load<SkinBook>("Skins/SkinBook");
            list = _book == null ? None : Array.FindAll(_book.list, s => s.hero == def.displayName);
            return _of[def.displayName] = list;
        }

        public static int Look(int hero, int skin) => (hero & Mask) | (Mathf.Clamp(skin, 0, Mask) << Bits);
        public static int HeroIn(int look) => look < 0 ? 0 : look & Mask;
        public static int SkinIn(int look) => look < 0 ? 0 : (look >> Bits) & Mask;

        /// <summary>The skin of a look, null for the default one (or one this build doesn't know).</summary>
        public static HeroSkin Get(int look)
        {
            int skin = SkinIn(look);
            if (skin == 0) return null;
            var list = Of(look);
            return skin <= list.Length ? list[skin - 1] : null;
        }

        /// <summary>The look with the skin of this id, 0 when this build doesn't know it.</summary>
        public static int Find(string id)
        {
            for (int hero = 0; hero < Champions.Count && !string.IsNullOrEmpty(id); hero++)
            {
                var list = Of(hero);
                for (int i = 0; i < list.Length; i++) if (list[i].id == id) return Look(hero, i + 1);
            }
            return 0;
        }

        /// <summary>The hero of a look, with the skin's looks and the hero's own numbers.</summary>
        public static ChampionDef Dress(int look)
        {
            var def = Champions.Get(look);
            return def == null ? null : def.Wearing(Get(look), look);
        }

        /// <summary>A hero as this player dressed it.</summary>
        public static int Worn(int hero) => Look(hero, PlayerProfile.WornSkin(hero));
        /// <summary>The hero this player plays, dressed.</summary>
        public static int Mine => Worn(Champions.Selected);

        /// <summary>A bot's hero, now and then in a skin.</summary>
        public static int ForBot(int hero)
        {
            int n = Of(hero).Length;
            return n > 0 && (BotsAlways || UnityEngine.Random.value < BotChance) ? Look(hero, UnityEngine.Random.Range(1, n + 1)) : Look(hero, 0);
        }
    }
}
