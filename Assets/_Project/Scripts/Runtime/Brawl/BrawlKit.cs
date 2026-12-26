using System.Collections.Generic;
using UnityEngine;

namespace DawnOfPlay.HitMaster
{
    /// <summary>
    /// Everything the Arena mode needs besides the match itself: the base, pictures, letters and the chain. Loaded from Resources when
    /// somebody starts the mode, so it costs nothing before. Filled by HitMaster > Art > Build the base of the Arena mode.
    /// </summary>
    public class BrawlKit : ScriptableObject
    {
        public const string Path = "Brawl/BrawlKit";

        public BrawlBase stage;
        public Mesh chainLink, chainPeg, ringMesh;
        public Material chainMaterial, ringMaterial;
        [Tooltip("The bodies of a team that is out and fights once more as ghosts.")]
        public Material ghostMaterial;
        [Header("Poison gas (HitMaster > Art > Build the poison gas)")]
        public Material gasGround;
        public Material gasAbove;
        public ParticleSystem gasClouds;

        [Header("Letters and pictures of the menu")]
        public RewardOpening.Skin skin = new RewardOpening.Skin();
        public Sprite plate, round, faceField, faceRing, window, glow, ray, check, close, back, next;
        public Sprite token, fire, skull, swap, eye, shop, dummy, crown, lockIcon, star, trophy, coins, xp;
        [Tooltip("At the health bar of somebody who still has his REVIVE, and next to the tokens for a round without buying.")]
        public Sprite heart, piggy;
        public Sprite red, gray, purple, sky;
        [Tooltip("The match menu: the gear on its key, the white flag on LEAVE, the vibration row.")]
        public Sprite navy, gear, flag, haptic;
        [Tooltip("The flame of a win streak, as a sheet of pictures.")]
        public Texture2D flames;

        [Tooltip("Pictures of the cards, found by name (Perk.icon).")]
        public Sprite[] icons = new Sprite[0];
        Dictionary<string, Sprite> _byName;

        public Sprite Icon(string name)
        {
            if (_byName == null)
            {
                _byName = new Dictionary<string, Sprite>();
                foreach (var s in icons) if (s != null) _byName[s.name] = s;
            }
            return _byName.TryGetValue(name, out var found) ? found : star;
        }
    }
}
