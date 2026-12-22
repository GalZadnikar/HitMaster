using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace DawnOfPlay.HitMaster
{
    /// <summary>
    /// Every country's flag on one picture (Art/Resources/Flags, made by Tools/build_flags.py from the free flag-icons set).
    /// A flag is named by its two-letter country code ("si"); empty means none chosen.
    /// </summary>
    public static class Flags
    {
        const int Columns = 16, CellWidth = 100, CellHeight = 76, Pad = 2;
        static Texture2D _sheet;
        static readonly List<string> Codes = new List<string>(), Names = new List<string>();
        static readonly Dictionary<string, int> ByCode = new Dictionary<string, int>();

        static void Load()
        {
            if (Codes.Count > 0) return;
            var list = Resources.Load<TextAsset>("Flags/Flags");
            _sheet = Resources.Load<Texture2D>("Flags/Flags");
            if (list == null) return;
            foreach (string line in list.text.Split('\n'))
            {
                int bar = line.IndexOf('|');
                if (bar <= 0) continue;
                ByCode[line.Substring(0, bar)] = Codes.Count;
                Codes.Add(line.Substring(0, bar));
                Names.Add(line.Substring(bar + 1).Trim());
            }
        }

        public static int Count { get { Load(); return Codes.Count; } }
        public static string Code(int index) => Codes[index];
        public static string Name(int index) => Names[index];
        public static int IndexOf(string code)
        {
            Load();
            return !string.IsNullOrEmpty(code) && ByCode.TryGetValue(code, out int i) ? i : -1;
        }

        /// <summary>Shows a flag on a RawImage (hides it when there is none).</summary>
        public static void Paint(RawImage image, string code)
        {
            if (image == null) return;
            int i = IndexOf(code);
            image.enabled = i >= 0 && _sheet != null;
            if (!image.enabled) return;
            image.texture = _sheet;
            float w = _sheet.width, h = _sheet.height;
            image.uvRect = new Rect((i % Columns * CellWidth + Pad) / w, 1f - (i / Columns * CellHeight + CellHeight - Pad) / h,
                                    (CellWidth - 2 * Pad) / w, (CellHeight - 2 * Pad) / h);
        }
    }
}
