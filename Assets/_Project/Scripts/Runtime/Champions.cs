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
    }

    /// <summary>One playable character: its look, its shot and its numbers.</summary>
    [Serializable]
    public class ChampionDef
    {
        public string displayName = "Champion";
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

        [Header("Shot")]
        public ShotKind kind;
        public Projectile projectile;
        [Tooltip("Optional: a different-looking projectile when the enemy side plays this champion.")]
        public Projectile projectileEnemy;
        [Tooltip("Splitter only: the shards.")]
        public Projectile childProjectile;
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
        public float moveSpeed = 4.6f;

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

        public static int Count => Instance != null && Instance.list != null ? Instance.list.Length : 0;

        public static ChampionDef Get(int index)
        {
            int n = Count;
            return n == 0 ? null : Instance.list[Mathf.Clamp(index, 0, n - 1)];
        }

        /// <summary>The champion this player picked (remembered between sessions).</summary>
        public static int Selected
        {
            get => Mathf.Clamp(PlayerPrefs.GetInt(SelectedKey, 0), 0, Mathf.Max(0, Count - 1));
            set => PlayerPrefs.SetInt(SelectedKey, Mathf.Max(0, value));
        }
    }
}
