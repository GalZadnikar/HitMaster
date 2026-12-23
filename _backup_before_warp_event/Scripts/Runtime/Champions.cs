using System;
using UnityEngine;

namespace DawnOfPlay.HitMaster
{
    /// <summary>How a champion's shot behaves.</summary>
    public enum ShotKind
    {
        /// <summary>Flies straight, stops at the first thing it hits.</summary>
        Straight,
        /// <summary>Slow shot that sets the ground on fire where it lands (small circle, other island only).</summary>
        Fire,
        /// <summary>Flies out, then comes back to the thrower. Can hit on both passes.</summary>
        Boomerang,
        /// <summary>Flies straight; pressing fire again splits it into shards flying left and right.</summary>
        Splitter,
        /// <summary>Lobbed over everything, explodes in an area where it lands.</summary>
        Lob,
        /// <summary>Flies straight and leaves a line of ice on the other island that slows whoever walks over it.</summary>
        Frost,
        /// <summary>Slow orb; pressing fire again (or a hit) opens a black hole that drags the other team in and snaps shut (see BlackHole).</summary>
        Void,
    }

    /// <summary>How special a hero is: what it costs to unlock and how rare its cards are. It never makes a hero stronger.</summary>
    public enum Rarity { Common, Rare, Epic, Legendary }

    /// <summary>Everything that depends on the rarity, in one place. All numbers are playtest values.</summary>
    public static class Rarities
    {
        public class Info
        {
            public string name;
            /// <summary>Colour of the frames and labels.</summary>
            public Color color, dark;
            /// <summary>Coins to unlock the hero.</summary>
            public int unlock;
            /// <summary>Cards of the selected hero in one pack (the rest of the pack goes to other heroes).</summary>
            public int packCards;
            /// <summary>Cards for each step from level 1 to 10.</summary>
            public int[] cards;
            /// <summary>How often this rarity comes up when a card or a bot's hero is drawn at random.</summary>
            public int weight;
        }

        static readonly Info[] All =
        {
            new Info { name = "COMMON", color = new Color(0.22f, 0.92f, 0.63f), dark = new Color(0.05f, 0.42f, 0.33f), unlock = 300, packCards = 6, weight = 8,
                cards = new[] { 5, 10, 15, 20, 30, 40, 60, 80, 100 } },     // 360
            new Info { name = "RARE", color = new Color(0.16f, 0.75f, 1f), dark = new Color(0.05f, 0.3f, 0.7f), unlock = 900, packCards = 4, weight = 5,
                cards = new[] { 4, 8, 12, 16, 23, 31, 46, 62, 78 } },       // 280
            new Info { name = "EPIC", color = new Color(0.82f, 0.35f, 1f), dark = new Color(0.36f, 0.1f, 0.62f), unlock = 2000, packCards = 2, weight = 3,
                cards = new[] { 2, 4, 6, 9, 13, 18, 27, 36, 45 } },         // 160
            new Info { name = "LEGENDARY", color = new Color(1f, 0.76f, 0.16f), dark = new Color(0.72f, 0.24f, 0.05f), unlock = 4500, packCards = 1, weight = 1,
                cards = new[] { 1, 2, 4, 5, 8, 11, 17, 22, 30 } },          // 100
        };

        public static Info Of(Rarity rarity) => All[Mathf.Clamp((int)rarity, 0, All.Length - 1)];
        public static Info Of(ChampionDef def) => Of(def != null ? def.rarity : Rarity.Common);
        public static Info Of(int hero) => Of(Champions.Get(hero));
    }

    /// <summary>One playable character: its look, its shot and its numbers.</summary>
    [Serializable]
    public class ChampionDef
    {
        public string displayName = "Champion";
        public Rarity rarity;
        public Sprite portrait;
        [Tooltip("Bigger picture with the weapon in hand, for the roster and the screens around a match.")]
        public Sprite cardArt;
        [Range(0.5f, 1f), Tooltip("Where the head ends in that picture (1 = its top edge). Measured by HitMaster > Build Main Menu.")]
        public float cardHead = 0.85f;
        public Sprite specialIcon;
        public AnimatorOverrideController animations;
        public string shotHint;
        public string specialHint;
        public string tagline = "";
        [TextArea] public string description = "";
        public Color color = Color.white;
        [Tooltip("Party Monster parts switched on for this champion (bodies, eyes, mouths, tails, head pieces). Gloves and added pieces are left alone.")]
        public string[] lookParts = new string[0];
        [Tooltip("Optional: a look of its own instead of the team materials (body and tail / face and belt / horns and ears). The collar and the ring keep the team's colour.")]
        public Material ownBody, ownDetail, ownHorns;
        [Tooltip("Optional: the body's own mesh, for a skin that is painted in the pose it was modelled in (HitMaster/Cosmic).")]
        public Mesh ownBodyMesh;
        [Tooltip("Optional: extra pieces worn on the body, e.g. the black hole in Gulp's belly (see HeroExtras).")]
        public HeroExtras extras;

        // ---- only set by a skin (see Wearing)
        [NonSerialized] public HeroSkin skin;
        [NonSerialized] public Mesh[] ownMeshes;
        [NonSerialized] public GameObject held;
        [NonSerialized] public HoldStyle hold;
        /// <summary>Hero and skin in one number (see Skins).</summary>
        [NonSerialized] public int look;

        /// <summary>A copy of this hero that looks like the skin and plays exactly like the hero (without a skin: the hero itself).</summary>
        public ChampionDef Wearing(HeroSkin s, int code)
        {
            if (s == null) { look = Skins.HeroIn(code); return this; }
            var d = (ChampionDef)MemberwiseClone();
            d.look = code;
            d.skin = s;
            if (s.portrait != null) d.portrait = s.portrait;
            if (s.cardArt != null) { d.cardArt = s.cardArt; d.cardHead = s.cardHead; }
            if (s.lookParts != null && s.lookParts.Length > 0) d.lookParts = s.lookParts;
            if (s.body != null) d.ownBody = s.body;
            if (s.detail != null) d.ownDetail = s.detail;
            if (s.horns != null) d.ownHorns = s.horns;
            if (s.extras != null) d.extras = s.extras;
            if (s.animations != null) d.animations = s.animations;
            if (s.shot != null) { d.projectile = s.shot; d.projectileEnemy = s.shotEnemy; }
            if (s.shards != null) d.childProjectile = s.shards;
            d.ownMeshes = s.meshes;
            d.held = s.held;
            d.hold = s.hold;
            return d;
        }

        [Header("Shot")]
        public ShotKind kind;
        public Projectile projectile;
        [Tooltip("Optional: a different-looking projectile when the enemy side plays this champion.")]
        public Projectile projectileEnemy;
        [Tooltip("Splitter only: the shards.")]
        public Projectile childProjectile;
        [Tooltip("Optional: the ulti is a shot of its own (a trap, a giant bomb) instead of the power shot.")]
        public Projectile ultiProjectile;
        public float damage = 25f;
        public float projectileSpeed = 15.5f;
        public float range = 14.5f;
        [Tooltip("Delay between pressing fire and the shot leaving the hand.")]
        public float windup = 0.12f;

        [Header("Ammo")]
        public int maxAmmo = 3;
        [Tooltip("Seconds to refill one ammo.")]
        public float reloadTime = 1.2f;
        [Tooltip("Shortest time between two throws.")]
        public float fireInterval = 0.3f;

        [Header("Body")]
        [Tooltip("Health at level 1.")]
        public float health = 100f;
        public float moveSpeed = 4.1f;

        [Header("Boomerang")]
        [Tooltip("How much of a throw comes back when the boomerang is caught (1 = it can be thrown again at once).")]
        public float catchAmmo;

        [Header("Splitter shards")]
        public float childDamage = 20f;
        public float childSpeed = 17f;
        public float childRange = 8f;

        [Header("Lob")]
        [Tooltip("Closest a lobbed shot can land.")]
        public float lobMinRange = 4f;

        [Header("Bonuses this champion can get from its boxes")]
        public BonusType[] bonuses = { BonusType.Heal, BonusType.Speed, BonusType.Special };
        public string specialLabel = "POWER";
        public string specialAnnouncement = "POWER UP!";

        public bool Allows(BonusType type) => bonuses != null && Array.IndexOf(bonuses, type) >= 0;

        /// <summary>Slot 0 = the main shot, slot 1 = the shards of a splitter.</summary>
        public Projectile GetProjectile(Team team, int slot)
        {
            if (slot == 1 && childProjectile != null) return childProjectile;
            return team == Team.Enemy && projectileEnemy != null ? projectileEnemy : projectile;
        }
    }

    /// <summary>The roster. Lives in the scene so everything can be tuned in the Inspector.</summary>
    [DefaultExecutionOrder(-200)]
    public class Champions : MonoBehaviour
    {
        const string SelectedKey = "hm.champion";

        public static Champions Instance { get; private set; }

        public ChampionDef[] list = new ChampionDef[0];

        void OnEnable() => Instance = this;

        void OnDisable()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>Tests may play heroes this player doesn't own.</summary>
        public static bool AnyHero;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Fresh() => AnyHero = false;

        public static int Count => Instance != null && Instance.list != null ? Instance.list.Length : 0;

        /// <summary>A hero by its index. A look (hero and skin, see Skins) gives its hero too.</summary>
        public static ChampionDef Get(int index)
        {
            int n = Count;
            return n == 0 ? null : Instance.list[Mathf.Clamp(Skins.HeroIn(index), 0, n - 1)];
        }

        /// <summary>The champion this player picked (remembered between sessions).</summary>
        public static int Selected
        {
            get
            {
                int hero = Mathf.Clamp(PlayerPrefs.GetInt(SelectedKey, 0), 0, Mathf.Max(0, Count - 1));
                return AnyHero || Count == 0 || PlayerProfile.Owned(hero) || PlayerProfile.OwnedCount == 0 ? hero : PlayerProfile.FirstOwned;
            }
            set => PlayerPrefs.SetInt(SelectedKey, Mathf.Max(0, value));
        }

        /// <summary>A hero for a bot: rare ones show up rarely, and a brand-new player only meets the simpler ones.</summary>
        public static int RandomForBot(int except = -1)
        {
            if (Count == 0) return 0;
            bool beginner = PlayerRank.Best < PlayerRank.SafeTrophies;
            int all = 0;
            for (int i = 0; i < Count; i++) if (i != except) all += BotWeight(i, beginner);
            int roll = UnityEngine.Random.Range(0, Mathf.Max(1, all));
            for (int i = 0; i < Count; i++)
            {
                if (i == except) continue;
                roll -= BotWeight(i, beginner);
                if (roll < 0) return i;
            }
            return 0;
        }

        static int BotWeight(int hero, bool beginner)
        {
            var rarity = Get(hero).rarity;
            return beginner && rarity >= Rarity.Epic ? 0 : Rarities.Of(rarity).weight;
        }
    }
}
