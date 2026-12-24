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
            if (skin == null || SkinOwned(skin) || Season.IsPrize(skin) || GameEvent.IsPrize(skin) || (SkinTickets <= 0 && Gems < skin.Price)) return false;
            if (_d.passSkins > 0) _d.passSkins--;
            else _d.gems -= skin.Price;
            AddSkin(skin);
            Save();
            return true;
        }

        // ---- the shop's skin of the day: one the player doesn't have yet for a hero he has, cheaper until midnight
        /// <summary>How much cheaper it is.</summary>
        public const float DaySkinOff = 0.2f;

        /// <summary>The look on offer today (see Skins), 0 = there is none. One that was bought today stays until tomorrow.</summary>
        public static int DaySkin
        {
            get
            {
                int look = Skins.Find(D.daySkin);
                if (look > 0 && Has(Skins.HeroIn(look))) return look;
                // counted from the day, so it is the same one whenever the shop opens
                int n = 0, day = DateTime.Now.DayOfYear;
                for (int turn = 0; turn < 2; turn++)
                {
                    int at = turn == 0 ? 0 : day * 7 % n;
                    for (int hero = 0; hero < Champions.Count; hero++)
                    {
                        if (!Has(hero)) continue;
                        var list = Skins.Of(hero);
                        for (int i = 0; i < list.Length; i++)
                        {
                            if (SkinOwned(list[i]) || Season.IsPrize(list[i]) || GameEvent.IsPrize(list[i])) continue;
                            if (turn == 0) { n++; continue; }
                            if (at-- > 0) continue;
                            _d.daySkin = list[i].id;    // kept with the next save
                            return Skins.Look(hero, i + 1);
                        }
                    }
                    if (n == 0) return 0;
                }
                return 0;
            }
        }

        public static int DaySkinPrice(HeroSkin skin) => skin == null ? 0 : Mathf.RoundToInt(skin.Price * (1f - DaySkinOff));

        public static bool BuyDaySkin()
        {
            var skin = Skins.Get(DaySkin);
            if (skin == null || SkinOwned(skin) || Gems < DaySkinPrice(skin)) return false;
            _d.gems -= DaySkinPrice(skin);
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
