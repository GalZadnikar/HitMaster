using System;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DawnOfPlay.HitMaster
{
    // The player's own sheet: name, flag, picture and numbers. A tap on the name plate at the top opens it.
    public partial class MetaMenu
    {
        const string Sheet = "Player/Panel/";
        TMP_InputField _name;
        bool _flagsBuilt;

        void Flag(string path, string code)
        {
            var t = T(path);
            if (t && t.TryGetComponent<RawImage>(out var image)) Flags.Paint(image, code);
        }

        void WirePlayer()
        {
            Click("Player/Dim", () => Show("Player", false));
            Click(Sheet + "Close", () => Show("Player", false));
            Click(Sheet + "Done", () => Show("Player", false));
            Click(Sheet + "Card/Flag", OpenFlags);
            Click("Flags/Dim", () => Show("Flags", false));
            Click("Flags/Panel/Close", () => Show("Flags", false));
            var field = T(Sheet + "Card/Name");
            if (field && field.TryGetComponent(out _name)) _name.onEndEdit.AddListener(Rename);
            var search = T("Flags/Panel/Search");
            if (search && search.TryGetComponent<TMP_InputField>(out var find)) find.onValueChanged.AddListener(FindFlags);

            var face = T(Sheet + "Faces/Content/Face");
            if (!face) return;
            for (int i = 0; i < Champions.Count; i++)
            {
                int hero = i;
                var copy = Instantiate(face, face.parent);
                copy.name = "F" + i;
                copy.gameObject.SetActive(true);
                copy.Find("Picture").GetComponent<Image>().sprite = Champions.Get(i).portrait;
                copy.GetComponent<Button>().onClick.AddListener(() =>
                {
                    PlayerProfile.Avatar = hero;
                    if (RewardFly.Instance != null) RewardFly.Instance.Kick(T(Sheet + "Card/Avatar"), 0.15f);
                });
            }
        }

        void OpenPlayer()
        {
            Show("Player", true);
            PaintPlayer();
        }

        void PaintPlayer()
        {
            var page = T("Player");
            if (!page || !page.gameObject.activeSelf) return;
            if (_name != null && !_name.isFocused) _name.SetTextWithoutNotify(PlayerProfile.Name);
            Pic(Sheet + "Card/Avatar", Skins.Dress(Skins.Worn(PlayerProfile.AvatarHero)).portrait);
            Flag(Sheet + "Card/Flag/Picture", PlayerProfile.Flag);
            Show(Sheet + "Card/Flag/None", Flags.IndexOf(PlayerProfile.Flag) < 0);
            for (int i = 0; i < Champions.Count; i++)
            {
                Show(Sheet + "Faces/Content/F" + i, PlayerProfile.Owned(i));
                Show(Sheet + "Faces/Content/F" + i + "/On", i == PlayerProfile.AvatarHero);
            }

            int trophies = PlayerRank.Trophies, best = PlayerRank.Best;
            Pic(Sheet + "S0/Icon", PlayerRank.Icon(PlayerRank.LeagueIndex(trophies)));
            Pic(Sheet + "S1/Icon", PlayerRank.Icon(PlayerRank.LeagueIndex(best)));
            Txt(Sheet + "S0/Value", trophies.ToString("N0"));
            Txt(Sheet + "S1/Value", best.ToString("N0"));
            Txt(Sheet + "S2/Value", PlayerProfile.AccountLevel.ToString());
            Txt(Sheet + "S3/Value", PlayerProfile.Wins.ToString("N0"));
            Txt(Sheet + "S4/Value", PlayerProfile.Matches > 0 ? Mathf.RoundToInt(100f * PlayerProfile.Wins / PlayerProfile.Matches) + "%" : "-");
            Txt(Sheet + "S5/Value", Mathf.Max(PlayerProfile.BestStreak, PlayerRank.Streak).ToString());
        }

        void Rename(string typed)
        {
            if (PlayerProfile.CleanName(typed) == PlayerProfile.Name) { PaintPlayer(); return; }
            if (PlayerProfile.SetName(typed)) Toast("Hello, " + PlayerProfile.Name + "!");
            else Refuse(Sheet + "Card/Name", "A name has " + PlayerProfile.NameMin + " to " + PlayerProfile.NameMax + " letters or numbers");
            _name.SetTextWithoutNotify(PlayerProfile.Name);
        }

        // ---- flags

        void OpenFlags()
        {
            Show("Flags", true);
            if (!_flagsBuilt) BuildFlags();
            var search = T("Flags/Panel/Search");
            if (search) search.GetComponent<TMP_InputField>().text = "";
            MarkFlag();
            ScrollTo("Flags/Panel/View", 0, 10);
        }

        /// <summary>The phone's own country comes first, then no flag, then all others by name.</summary>
        void BuildFlags()
        {
            var cell = T("Flags/Panel/View/Content/Cell");
            if (!cell) return;
            _flagsBuilt = true;
            int home = Flags.IndexOf(Region().ToLowerInvariant());
            if (home >= 0) FlagCell(cell, home);
            FlagCell(cell, -1);
            for (int i = 0; i < Flags.Count; i++) if (i != home) FlagCell(cell, i);
        }

        /// <summary>The country the phone is set to ("SI"), as far as it tells.</summary>
        static string Region()
        {
            try
            {
#if UNITY_ANDROID && !UNITY_EDITOR
                using (var locales = new AndroidJavaClass("java.util.Locale"))
                using (var locale = locales.CallStatic<AndroidJavaObject>("getDefault"))
                    return locale.Call<string>("getCountry");
#else
                return RegionInfo.CurrentRegion.TwoLetterISORegionName;
#endif
            }
            catch (Exception) { return ""; }
        }

        void FlagCell(Transform template, int index)
        {
            var cell = Instantiate(template, template.parent);
            string code = index < 0 ? "" : Flags.Code(index);
            cell.name = "F-" + code;
            cell.gameObject.SetActive(true);
            cell.Find("Name").GetComponent<TMP_Text>().text = index < 0 ? "NO FLAG" : Flags.Name(index).ToUpperInvariant();
            cell.Find("None").gameObject.SetActive(index < 0);
            Flags.Paint(cell.Find("Picture").GetComponent<RawImage>(), code);
            cell.GetComponent<Button>().onClick.AddListener(() =>
            {
                PlayerProfile.Flag = code;
                MarkFlag();
                Show("Flags", false);
                if (RewardFly.Instance != null) RewardFly.Instance.Kick(T(Sheet + "Card/Flag/Picture"), 0.2f);
            });
        }

        void MarkFlag()
        {
            var content = T("Flags/Panel/View/Content");
            if (!content) return;
            string mine = "F-" + PlayerProfile.Flag;
            foreach (Transform cell in content)
            {
                var on = cell.Find("On");
                if (on && on.gameObject.activeSelf != (cell.name == mine)) on.gameObject.SetActive(cell.name == mine);
            }
        }

        void FindFlags(string typed)
        {
            var content = T("Flags/Panel/View/Content");
            if (!content) return;
            typed = typed.Trim().ToUpperInvariant();
            foreach (Transform cell in content)
            {
                if (cell.name == "Cell") continue;
                bool fits = typed.Length == 0 || cell.Find("Name").GetComponent<TMP_Text>().text.Contains(typed);
                if (cell.gameObject.activeSelf != fits) cell.gameObject.SetActive(fits);
            }
        }
    }
}
