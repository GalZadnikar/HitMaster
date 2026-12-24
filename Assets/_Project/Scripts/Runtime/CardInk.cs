using System;
using UnityEngine;

namespace DawnOfPlay.HitMaster
{
    /// <summary>The six colours of a hero card: its frame, the blade across it and the field with the name.</summary>
    [Serializable]
    public struct CardInk
    {
        [Tooltip("Light along the top, the frame above and below the blade, and its lower lip.")]
        public Color hi, a, b, lip;
        [Tooltip("The field with the name: its lower and its upper end.")]
        public Color deep, deep2;

        static CardInk Of(uint hi, uint a, uint b, uint lip, uint deep, uint deep2) =>
            new CardInk { hi = Hex(hi), a = Hex(a), b = Hex(b), lip = Hex(lip), deep = Hex(deep), deep2 = Hex(deep2) };
        static Color Hex(uint v) => new Color32((byte)(v >> 16), (byte)(v >> 8), (byte)v, 255);

        /// <summary>The dark line around everything.</summary>
        public static readonly Color Line = Hex(0x110d29);

        /// <summary>Common, rare, epic, legendary.</summary>
        static readonly CardInk[] Steps =
        {
            Of(0x8dfbd0, 0x38eba1, 0x17b57c, 0x0d6b54, 0x0a4a45, 0x0f7a63),
            Of(0x9be6ff, 0x29bfff, 0x1583ea, 0x0d4db3, 0x0b2c7d, 0x1557c4),
            Of(0xf0b4ff, 0xd159ff, 0x9126e0, 0x5c1a9e, 0x3a0f78, 0x6a1fc0),
            Of(0xfff0a0, 0xffc229, 0xf58a12, 0xb83d0d, 0x6b1f0c, 0xc4520f),
        };

        /// <summary>Nothing rare about it: coins, and heroes without a skin.</summary>
        public static readonly CardInk Silver = Of(0xffffff, 0xdde6ff, 0xa9b8ea, 0x6474b8, 0x1d2660, 0x34438f);
        /// <summary>A hero the player does not have: dark steel, so that the cards in colour come first.</summary>
        public static readonly CardInk Grey = Of(0xc6cdd9, 0x848d9e, 0x5d6779, 0x363d4c, 0x252b39, 0x40485a);
        /// <summary>Not there yet.</summary>
        public static readonly CardInk Shade = Of(0x8ea2e6, 0x5f74c8, 0x4254a4, 0x27316e, 0x141a47, 0x222d6b);
        /// <summary>Your team and the other one.</summary>
        public static readonly CardInk Mine = Of(0xa9d6ff, 0x3f93ff, 0x1f5fe6, 0x123a9e, 0x0c2069, 0x17399f);
        public static readonly CardInk Theirs = Of(0xffbcae, 0xff5f55, 0xd62c42, 0x8e1535, 0x560c2b, 0x8c183b);

        public static CardInk Step(int step) => Steps[Mathf.Clamp(step, 0, Steps.Length - 1)];
        public static CardInk Of(Rarity rarity) => Step((int)rarity);
    }
}
