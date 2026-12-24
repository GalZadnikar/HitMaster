using TMPro;
using UnityEditor;
using UnityEngine;

namespace DawnOfPlay.HitMaster.EditorTools
{
    internal static partial class ProLobby
    {
        const string OpeningPrefab = "Assets/_Project/Prefabs/RewardOpening.prefab", BackArt = "Assets/_Project/Art/Breakwater/CardBack.png";
        const string Effects = "Assets/Layer Lab/GUI Pro-CasualGame/ResourcesData/Particles/Texture/";

        /// <summary>Gives the pack and chest opening the menu's lettering and pictures. Build Main Menu runs it too.</summary>
        [MenuItem("HitMaster/Dress Pack Opening (GUI Pro)")]
        public static RewardOpening DressOpening()
        {
            AsSprite(PackArt);
            AsSprite(BackArt);
            HitMasterBuilder.CardMaterials();
            var opening = AssetDatabase.LoadAssetAtPath<RewardOpening>(OpeningPrefab);
            if (!opening) return null;
            var skin = opening.skin = new RewardOpening.Skin();
            skin.fontSizes = FontSizes;
            skin.fonts = new TMP_FontAsset[FontSizes.Length];
            for (int i = 0; i < FontSizes.Length; i++) skin.fonts[i] = Font(FontSizes[i]);
            skin.cardBack = Spr(BackArt);
            skin.plain = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Fonts.Replace(" Outline {0}", ""));
            skin.glow = Spr("Popup/Common_Popup_Glow");
            skin.rays = Spr(Effects + "fx_rotate_line.png");
            skin.ring = Spr(Effects + "fx_circle_blur.png");
            skin.star = Spr(Effects + "fx_star_white.png");
            skin.bar = Spr("Slider/Slider_Level01_Bg");
            skin.fill = Spr("Slider/Slider_Level01_Fill_Blue");
            skin.fillReady = Spr("Slider/Slider_Level01_Fill_Green");
            skin.fillBoost = Spr("Slider/Slider_Level01_Fill_White");
            skin.starBig = Spr("Icon_ItemIcons/256/Icon_Star");
            skin.cards = Spr("Icon_ItemIcons/256/Icon_Cards");
            skin.coins = Spr("Icon_ShopItems/ShopItem_Coin_3");
            skin.green = Spr("Button/Button01_175_Green");
            skin.blue = Spr("Button/Button01_175_Blue");
            skin.yellow = Spr("Button/Button01_175_Yellow");
            skin.back = Spr("IconMisc/Icon_PictoIcon_Back");
            skin.quiet = Spr("Button/Button_Square06_Navy");
            foreach (var field in typeof(RewardOpening.Skin).GetFields())
                if (field.FieldType == typeof(Sprite) && !(Sprite)field.GetValue(skin)) Debug.LogWarning("Pack opening: no picture for '" + field.Name + "'");
            EditorUtility.SetDirty(opening);
            AssetDatabase.SaveAssetIfDirty(opening);
            return opening;
        }

        /// <summary>Import settings for a drawn picture that is shown small in some places and large in others.</summary>
        static void AsSprite(string path)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (!importer || (importer.textureType == TextureImporterType.Sprite && importer.mipmapEnabled)) return;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.mipmapEnabled = true;
            importer.alphaIsTransparency = true;
            importer.maxTextureSize = 1024;
            importer.SaveAndReimport();
        }
    }
}
