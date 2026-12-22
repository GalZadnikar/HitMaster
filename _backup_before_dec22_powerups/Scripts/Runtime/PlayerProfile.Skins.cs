using System;
using UnityEngine;

namespace DawnOfPlay.HitMaster
{
    // Which skins the player has, and what each hero wears. Skins are saved by their id, so the list may grow in any build.
    public static partial class PlayerProfile
    {
        /// <summary>Skins from the season pass: each one pays for a skin of the player's choice.</summary>
        public static int SkinTickets => D.passSkins;

        public static bool SkinOwned(HeroSkin skin) => skin == null || Array.IndexOf(D.skins, skin.id) >= 0;

        /// <summary>Number of the skin a hero wears, 0 = the default one.</summary>
        public static int WornSkin(int hero)
        {
            if (hero < 0 || D.worn == null || hero >= _d.worn.Length || string.IsNullOrEmpty(_d.worn[hero])) return 0;
            string id = _d.worn[hero];
            var skins = Skins.Of(hero);
            for (int i = 0; i < skins.Length; i++) if (skins[i].id == id && SkinOwned(skins[i])) return i + 1;
            return 0;
        }

        /// <summary>Puts a skin on (0 = the default one). False when the player doesn't have it.</summary>
        public static bool WearSkin(int hero, int skin)
        {
            var which = Skins.Get(Skins.Look(hero, skin));
            if (!SkinOwned(which)) return false;
            if (D.worn == null || _d.worn.Length <= hero) Array.Resize(ref _d.worn, Mathf.Max(hero + 1, Champions.Count));
            _d.worn[hero] = which != null ? which.id : "";
            Save();
            return true;
        }

        /// <summary>Buys a skin with a ticket from the season pass, or for gems.</summary>
        public static bool BuySkin(HeroSkin skin)
        {
            if (skin == null || SkinOwned(skin) || (SkinTickets <= 0 && Gems < skin.Price)) return false;
            if (_d.passSkins > 0) _d.passSkins--;
            else _d.gems -= skin.Price;
            AddSkin(skin);
            Save();
            return true;
        }

        static void AddSkin(HeroSkin skin)
        {
            Array.Resize(ref _d.skins, _d.skins.Length + 1);
            _d.skins[_d.skins.Length - 1] = skin.id;
        }

        static void AllSkins(bool own)
        {
            D.skins = new string[0];
            if (own)
                for (int hero = 0; hero < Champions.Count; hero++)
                    foreach (var skin in Skins.Of(hero)) AddSkin(skin);
            else _d.worn = new string[0];
            Save();
        }
    }
}
