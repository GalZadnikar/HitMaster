using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace DawnOfPlay.HitMaster.EditorTools
{
    internal static partial class ProLobby
    {
        /// <summary>Letters and pictures of the Arena mode's screens (ArenaStage.Build calls it).</summary>
        internal const string WhiteFlag = "Assets/_Project/Art/Breakwater/Controls/WhiteFlag.png";

        internal static void DressArena(BrawlKit kit)
        {
            const string token = "Assets/_Project/Art/Breakwater/ArenaToken.png";
            AsSprite(token);
            var skin = kit.skin = new RewardOpening.Skin();
            skin.fontSizes = FontSizes;
            skin.fonts = new TMP_FontAsset[FontSizes.Length];
            for (int i = 0; i < FontSizes.Length; i++) skin.fonts[i] = Font(FontSizes[i]);
            skin.plain = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Fonts.Replace(" Outline {0}", ""));
            skin.green = Spr("Button/Button01_175_Green");
            skin.blue = Spr("Button/Button01_175_Blue");
            skin.yellow = Spr("Button/Button01_175_Yellow");
            kit.red = Spr("Button/Button01_175_Red");
            kit.gray = Spr("Button/Button01_175_Gray");
            kit.purple = Spr("Button/Button01_175_Purple");
            kit.sky = Spr("Button/Button01_175_Sky");
            kit.plate = Spr("Frame/BasicFrame_Round20");
            kit.round = Spr("Frame/BasicFrame_Circle77");
            kit.faceField = Spr("Frame/ProfileFrame01_Inner_Blue");
            kit.faceRing = Spr("Frame/ProfileFrame01_Border");
            kit.window = Spr("Frame/PanelFrame01_Round_Bg");
            kit.glow = Spr("Popup/Common_Popup_Glow");
            kit.ray = Spr(Effects + "fx_rotate_line.png");
            kit.check = Spr("UI_Etc/Toggle01_Check_Green");
            kit.close = Spr("IconMisc/Icon_PictoIcon_Close");
            kit.back = Spr("IconMisc/Icon_PictoIcon_Back");
            kit.next = Spr("IconMisc/Icon_PictoIcon_Next01");
            kit.lockIcon = Spr("IconMisc/Icon_ImageIcon_Lock01_m");
            kit.token = Spr(token);
            kit.fire = Spr("Icon_PictoIcons/128/Pictoicon_Fire");
            kit.skull = Spr("Icon_PictoIcons/128/Pictoicon_Skull");
            kit.flames = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Art/Breakwater/WinStreak.png");
            kit.swap = Spr("Icon_PictoIcons/128/Pictoicon_Refresh");
            kit.eye = Spr("Icon_PictoIcons/128/Pictoicon_Eyeball");
            kit.shop = Spr("Icon_ItemIcons/128/Icon_Shop");
            kit.dummy = Spr("Icon_ItemIcons/128/Icon_Target");
            kit.crown = Spr("Icon_ItemIcons/128/Icon_Crown");
            kit.star = Spr("Icon_ItemIcons/128/Icon_Star");
            kit.trophy = Spr("IconMisc/Icon_ImageIcon_Trophy_m");
            kit.coins = Spr("UI_Etc/ResourceBar_Icon_Coin");
            kit.xp = Spr("Icon_ItemIcons/128/Icon_Star");
            kit.heart = Spr("Icon_ItemIcons/128/Icon_Heart");
            kit.piggy = Spr("Icon_PictoIcons/128/Pictoicon_Piggy");
            // the match menu: the gear of the home screen, and the white flag on LEAVE (Tools/draw_white_flag.py)
            AsSprite(WhiteFlag);
            kit.navy = Spr("Button/Button_Square03_Navy");
            kit.gear = Spr("IconMisc/Icon_PictoIcon_Setting");
            kit.haptic = Spr("IconMisc/Icon_PictoIcon_Haptic");
            kit.flag = Spr(WhiteFlag);
            foreach (var field in typeof(BrawlKit).GetFields())
                if (field.FieldType == typeof(Sprite) && !(Sprite)field.GetValue(kit)) Debug.LogWarning("Arena mode: no picture for '" + field.Name + "'");

            var names = new HashSet<string>(Boosts.Icons);
            foreach (var p in Perks.All) names.Add(p.icon);
            foreach (string name in Perks.HeroIcons) names.Add(name);
            var icons = new List<Sprite>();
            foreach (string name in names)
            {
                var s = Spr(name.StartsWith("PU_") ? "Assets/_Project/Art/Breakwater/PowerUps/" + name + ".png" : "Icon_ItemIcons/128/" + name);
                if (s) icons.Add(s); else Debug.LogWarning("Arena mode: no picture " + name);
            }
            kit.icons = icons.ToArray();
        }
    }
}
