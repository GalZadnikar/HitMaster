using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace DawnOfPlay.HitMaster
{
    /// <summary>
    /// The main menu around the match. Home has the hero in the middle, a column of buttons on each side, and
    /// mode, invite and PLAY at the thumb; heroes, shop, quests and rank are full pages with a back button.
    /// It only shows and spends what PlayerProfile and PlayerRank hold, and starts
    /// matches through the LobbyMenu, whose own start screen it replaces while it is on.
    /// The objects are created by the editor (HitMaster > Build Main Menu) and found here by name.
    /// </summary>
    public class MetaMenu : MonoBehaviour
    {
        public LobbyMenu lobby;
        [Tooltip("Camera that frames the player's hero while the menu is open.")]
        public GameObject heroCamera;
        [Tooltip("The game logo of the old start screen: hidden while this menu is open.")]
        public GameObject logo;
        [Tooltip("The other fighter: hidden while this menu is open so the hero stands alone.")]
        public GameObject opponent;
        [Tooltip("The clean stage behind the hero while the menu is open.")]
        public MenuStage stage;
        public InviteSheet invite;
        [Tooltip("Camera on the home screen (hero in the middle) and on the heroes page (hero top left, above the cards).")]
        public Vector3 homeCamera = new Vector3(0f, 1.95f, -12.15f), heroesCamera = new Vector3(1.2f, 2.8f, -17.1f);
        public float homePitch = 9.6f, heroesPitch = 21.1f;
        [Tooltip("Shop, quests and rank: the camera looks up, so only the plain wall is behind the page.")]
        public float pagePitch = -38f;
        [Tooltip("Height of the view on a 9:16 screen, in degrees. Longer phones see more above and below, never less at the sides.")]
        public float viewAngle = 44f;
        public Sprite coinIcon, gemIcon, packIcon, cardIcon;
        public Color affordable = new Color(1f, 1f, 1f, 1f);
        public Color unavailable = new Color(1f, 1f, 1f, 0.4f);

        const int Shop = 0, Heroes = 1, Home = 2, Quests = 3, Rank = 4;
        static readonly string[] Pages = { "Shop", "Heroes", "Home", "Quests", "Rank" };
        static readonly string[] Titles = { "SHOP", "HEROES", "", "QUESTS", "RANK" };
        static readonly string[] Traits = { "RAPID FIRE", "FIRE POOL", "HITS TWICE", "SPLIT SHOT", "AREA BLAST", "ICE TRAIL" };
        const string TeamsKey = "hm.menuTeams";
        const int PassRows = 5;

        int _tab = Home;
        Camera _view;
        Unity.Cinemachine.CinemachineCamera _lens;
        bool _teams;
        bool _dimWas = true;
        Action _popupOk;
        float _toastUntil;

        Fighter Hero => lobby != null && lobby.match != null ? lobby.match.player : null;
        int Selected => Champions.Selected;

        // ------------------------------------------------------------------ plumbing

        Transform T(string path) => transform.Find(path);
        void Txt(string path, string value) { var t = T(path); if (t && t.TryGetComponent<TMP_Text>(out var text)) text.text = value; }
        void Tint(string path, Color color) { var t = T(path); if (t && t.TryGetComponent<Graphic>(out var g)) g.color = color; }
        void Show(string path, bool on) { var t = T(path); if (t && t.gameObject.activeSelf != on) t.gameObject.SetActive(on); }
        void Pic(string path, Sprite sprite) { var t = T(path); if (t && t.TryGetComponent<Image>(out var i)) { i.sprite = sprite; i.enabled = sprite != null; } }
        void Bar(string path, float amount)
        {
            var t = T(path) as RectTransform;
            if (!t) return;
            if (t.gameObject.activeSelf != amount > 0f) t.gameObject.SetActive(amount > 0f);
            t.anchorMax = new Vector2(Mathf.Clamp(amount, 0.08f, 1f), t.anchorMax.y);
        }
        void Click(string path, Action action)
        {
            var t = T(path);
            if (t && t.TryGetComponent<Button>(out var b)) b.onClick.AddListener(() => action());
        }
        void Alert(string path, string count)
        {
            Show(path, count != null);
            if (count != null) Txt(path + "/Count", count);
        }

        void Awake()
        {
            _teams = PlayerPrefs.GetInt(TeamsKey, 0) == 1;
            Click("Top/Profile", () => ShowTab(Rank));
            Click("Top/Back", () => ShowTab(Home));
            Click("Top/Coins", () => ShowTab(Shop));
            Click("Top/Gems", () => ShowTab(Shop));
            Click("Top/Settings", () => { if (lobby.settingsButton) lobby.settingsButton.onClick.Invoke(); });
            Click("Home/Shop", () => ShowTab(Shop));
            Click("Home/Heroes", () => ShowTab(Heroes));
            Click("Home/Quests", () => ShowTab(Quests));
            Click("Home/Rank", () => ShowTab(Rank));
            Click("Home/Pack", OpenPack);
            Click("Home/Gift", TakeGift);
            Click("Home/HeroLevel", () => ShowTab(Heroes));
            Click("Home/Mode", () => Show("Modes", true));
            Click("Home/Invite", () => { if (invite) invite.Open(_teams); });
            Click("Home/Play", Play);
            for (int i = 0; i < 6; i++) { int hero = i; Click("Heroes/Card" + i, () => SelectHero(hero)); }
            Click("Heroes/Detail/Upgrade", Upgrade);
            Click("Shop/Gift", TakeGift);
            Click("Shop/Bundle", BuyBundle);
            Click("Shop/Pack", () => Toast(PlayerProfile.BuyPack() ? "Pack added. Open it on the home screen." : "Not enough gems"));
            Click("Shop/CoinPile", () => Toast(PlayerProfile.BuyCoins() ? "+" + PlayerProfile.CoinPile + " coins" : "Not enough gems"));
            Click("Rank/Pass/Claim", ClaimPass);
            Click("Modes/Dim", () => Show("Modes", false));
            Click("Modes/Panel/M0", () => SetMode(false));
            Click("Modes/Panel/M1", () => SetMode(true));
            Click("Modes/Panel/Close", () => Show("Modes", false));
            Click("Modes/Panel/Arena/Previous", () => Arenas(-1));
            Click("Modes/Panel/Arena/Next", () => Arenas(1));
            Click("Popup/Dim", () => { _popupOk = null; ClosePopup(); }); // tapping outside only closes
            Click("Popup/Panel/Ok", ClosePopup);
        }

        void OnEnable()
        {
            // this menu stands in for the old start screen: its buttons stay (their code still runs) but are not shown
            foreach (Transform sibling in transform.parent)
                if (sibling != transform) sibling.gameObject.SetActive(false);
            if (lobby != null && lobby.dim != null) { _dimWas = lobby.dim.enabled; lobby.dim.enabled = false; }
            if (heroCamera != null) heroCamera.SetActive(true);
            if (stage != null) stage.gameObject.SetActive(true);
            PlaceCamera(true);
            PlayerProfile.Changed += Refresh;
            PlayerRank.Changed += Refresh;
            Show("Modes", false);
            Show("Invite", false);
            Show("Popup", false);
            Show("Toast", false);
            if (Hero != null && Hero.ChampionIndex != Selected) Hero.SetChampion(Selected);
            ShowTab(_tab);
        }

        System.Collections.IEnumerator Start()
        {
            yield return null; // the arena names its stage in the same first frame
            Refresh();
        }

        void OnDisable()
        {
            PlayerProfile.Changed -= Refresh;
            PlayerRank.Changed -= Refresh;
            if (lobby != null && lobby.dim != null) lobby.dim.enabled = _dimWas;
            if (logo != null) logo.SetActive(true);
            if (opponent != null) opponent.SetActive(true);
            if (heroCamera != null) heroCamera.SetActive(false);
            if (stage != null) stage.gameObject.SetActive(false);
            if (Hero != null) Hero.AimOverride = null;
        }

        void Update()
        {
            if (Hero != null) Hero.AimOverride = Arena.Forward(Hero.team) * -1f; // the hero looks at the player
            if (logo != null && logo.activeSelf) logo.SetActive(false);          // the old start screen switches it back on
            if (opponent != null && opponent.activeSelf) opponent.SetActive(false);
            PlaceCamera(false);
            if (_tab == Heroes) FitHeroes();
            var keys = Keyboard.current;
            if (keys != null && keys.escapeKey.wasPressedThisFrame) GoBack(); // also the phone's back button
            if (_toastUntil > 0f && Time.unscaledTime > _toastUntil)
            {
                _toastUntil = 0f;
                Show("Toast", false);
            }
        }

        /// <summary>Glides the hero camera to the open page's view, and keeps the hero's width the same on longer phones.</summary>
        void PlaceCamera(bool now)
        {
            if (heroCamera == null) return;
            var cam = heroCamera.transform;
            float blend = now ? 1f : 1f - Mathf.Exp(-9f * Time.unscaledDeltaTime);
            cam.localPosition = Vector3.Lerp(cam.localPosition, _tab == Heroes ? heroesCamera : homeCamera, blend);
            float pitch = _tab == Heroes ? heroesPitch : _tab == Home ? homePitch : pagePitch;
            cam.localRotation = Quaternion.Euler(Mathf.LerpAngle(cam.localEulerAngles.x, pitch, blend), 0f, 0f);
            if (_view == null) _view = Camera.main;
            if (_lens == null) heroCamera.TryGetComponent(out _lens);
            if (_view == null || _lens == null) return;
            float tall = Mathf.Max(1f, 0.5625f / Mathf.Max(0.1f, _view.aspect));
            _lens.Lens.FieldOfView = 2f * Mathf.Rad2Deg * Mathf.Atan(Mathf.Tan(viewAngle * 0.5f * Mathf.Deg2Rad) * tall);
        }

        /// <summary>On short, wide screens (tablets) the heroes page is drawn smaller, so its parts never overlap.</summary>
        void FitHeroes()
        {
            const float topBar = 155f, needed = 1720f;
            var page = T("Heroes") as RectTransform;
            var screen = ((RectTransform)transform).rect;
            if (page == null || screen.height < 1f) return;
            float k = Mathf.Min(1f, (screen.height - topBar) / (needed - topBar));
            page.localScale = new Vector3(k, k, 1f);
            page.sizeDelta = new Vector2(screen.width / k - screen.width, (screen.height - topBar) / k + topBar - screen.height);
            page.anchoredPosition = new Vector2(0f, -topBar * (1f - k) * 0.5f);
        }

        // ------------------------------------------------------------------ actions

        public void ShowTab(int tab)
        {
            _tab = Mathf.Clamp(tab, 0, Pages.Length - 1);
            for (int i = 0; i < Pages.Length; i++) Show(Pages[i], i == _tab);
            Show("Top/Profile", _tab == Home);
            Show("Top/Back", _tab != Home);
            Txt("Top/Back/Title", Titles[_tab]);
            if (_tab == Heroes) FitHeroes();
            Refresh();
        }

        void GoBack()
        {
            bool Open(string path) { var t = T(path); return t && t.gameObject.activeSelf; }
            if (Open("Popup")) { _popupOk = null; ClosePopup(); }
            else if (Open("Invite")) invite.Close();
            else if (Open("Modes")) Show("Modes", false);
            else if (_tab != Home) ShowTab(Home);
        }

        void TakeGift()
        {
            if (PlayerProfile.TakeGift()) Toast("+" + PlayerProfile.GiftCoins + " coins");
            else Toast("Next gift in " + PlayerProfile.UntilTomorrow.Hours + "h " + PlayerProfile.UntilTomorrow.Minutes + "m");
        }

        StageSelector Stages => Arena.Instance != null && Arena.Instance.TryGetComponent<StageSelector>(out var s) ? s : null;
        string ArenaName { get { var s = Stages; return s != null && s.caption != null ? s.caption.text : ""; } }

        void Arenas(int step)
        {
            var s = Stages;
            if (s == null) return;
            (step < 0 ? s.previous : s.next).onClick.Invoke();
            Refresh();
        }

        void Play()
        {
            lobby.SetTeams(_teams);
            lobby.PlayBot();
        }

        void SetMode(bool teams)
        {
            _teams = teams;
            PlayerPrefs.SetInt(TeamsKey, teams ? 1 : 0);
            Show("Modes", false);
            Refresh();
        }

        void SelectHero(int hero)
        {
            if (hero >= Champions.Count) return;
            Champions.Selected = hero;
            if (Hero != null) Hero.SetChampion(hero);
            PlayerProfile.FocusHero = hero; // refreshes
        }

        void Upgrade()
        {
            int hero = Selected;
            if (!PlayerProfile.Upgrade(hero))
            {
                Toast(PlayerProfile.Level(hero) >= PlayerProfile.MaxLevel ? "Already at the top level"
                    : !PlayerProfile.EnoughCards(hero) ? "Win packs to get more cards" : "Not enough coins");
                return;
            }
            int level = PlayerProfile.Level(hero);
            string name = Champions.Get(hero).displayName.ToUpperInvariant();
            Popup("LEVEL " + level + "!", name + " hits harder and has more health." +
                  (level == PlayerProfile.UltiLevel ? "\n\n<color=#C98BFF>ULTI UNLOCKED</color>\nLand hits to charge it." : ""), "NICE");
        }

        void BuyBundle()
        {
            int hero = Selected;
            if (PlayerProfile.BuyBundle(hero)) Toast("+" + PlayerProfile.BundleCards + " " + Champions.Get(hero).displayName + " cards");
            else Toast(PlayerProfile.BundlesLeft <= 0 ? "Sold out for today" : PlayerProfile.Coins < PlayerProfile.BundleCoins ? "Not enough coins" : "This hero needs no more cards");
        }

        void OpenPack()
        {
            if (PlayerProfile.Packs <= 0)
            {
                int left = PlayerProfile.PackEvery - PlayerProfile.PackProgress;
                Toast("Finish " + left + " more duel" + (left == 1 ? "" : "s") + " for a pack");
                return;
            }
            var got = PlayerProfile.OpenPack(Selected, out int spare);
            string body = "";
            for (int i = 0; i < got.Length && i < Champions.Count; i++)
                if (got[i] > 0)
                    body += Champions.Get(i).displayName.ToUpperInvariant() + "   <color=#6FE3FF>+" + got[i] + " cards</color>" +
                            (PlayerProfile.EnoughCards(i) ? "   <color=#4BE06A>UPGRADE!</color>" : "") + "\n";
            if (spare > 0) body += "Spare cards   <color=#FFD63A>+" + spare + " coins</color>\n";
            bool more = PlayerProfile.Packs > 0;
            Popup("PACK OPENED", body.TrimEnd('\n'), more ? "OPEN NEXT" : "GREAT", more ? (Action)OpenPack : null);
        }

        void ClaimPass()
        {
            if (!PlayerProfile.ClaimPass(out var kind, out int amount))
            {
                Toast("Play duels to reach the next tier");
                return;
            }
            Toast("+" + amount + " " + (kind == PassRewardKind.Coins ? "coins" : kind == PassRewardKind.Gems ? "gems"
                : kind == PassRewardKind.Pack ? "pack" : Champions.Get(PlayerProfile.FocusHero).displayName + " cards"));
        }

        void Popup(string title, string body, string ok, Action onOk = null)
        {
            _popupOk = onOk;
            Txt("Popup/Panel/Title", title);
            Txt("Popup/Panel/Body", body);
            Txt("Popup/Panel/Ok/Label", ok);
            Show("Popup", true);
        }

        void ClosePopup()
        {
            Show("Popup", false);
            var next = _popupOk;
            _popupOk = null;
            next?.Invoke();
        }

        void Toast(string message)
        {
            Txt("Toast/Text", message);
            Show("Toast", true);
            _toastUntil = Time.unscaledTime + 2.2f;
        }

        // ------------------------------------------------------------------ painting

        Sprite Icon(PassRewardKind kind) =>
            kind == PassRewardKind.Coins ? coinIcon : kind == PassRewardKind.Gems ? gemIcon : kind == PassRewardKind.Pack ? packIcon : cardIcon;

        void Refresh()
        {
            if (!isActiveAndEnabled || Champions.Count == 0) return;
            int hero = Selected;
            var def = Champions.Get(hero);
            int level = PlayerProfile.Level(hero);
            int cards = PlayerProfile.Cards(hero);
            int cost = PlayerProfile.CardCost(level);
            bool top = level >= PlayerProfile.MaxLevel;
            int trophies = PlayerRank.Trophies;
            var league = PlayerRank.LeagueOf(trophies);

            // ---- top bar
            Txt("Top/Profile/Name", PlayerProfile.Name);
            Txt("Top/Profile/Level/Number", PlayerProfile.AccountLevel.ToString());
            Txt("Top/Profile/Trophies", trophies.ToString("N0"));
            Txt("Top/Profile/League/Name", league.name.ToUpperInvariant());
            Bar("Top/Profile/League/Fill", PlayerRank.Progress01(trophies));
            Pic("Top/Profile/Avatar", def.portrait);
            Txt("Top/Coins/Amount", PlayerProfile.Coins.ToString("N0"));
            Txt("Top/Gems/Amount", PlayerProfile.Gems.ToString("N0"));

            // ---- home
            int packs = PlayerProfile.Packs;
            Txt("Home/Pack/Label", packs > 0 ? "OPEN!" : "PACK  " + PlayerProfile.PackProgress + "/" + PlayerProfile.PackEvery);
            Alert("Home/Pack/Alert", packs > 0 ? packs.ToString() : null);
            Txt("Home/HeroName/Name", def.displayName.ToUpperInvariant());
            if (stage != null) stage.SetHero(hero);
            Txt("Home/HeroLevel/Level/Number", level.ToString());
            Txt("Home/HeroLevel/Cards/Count", top ? "MAX" : cards + " / " + cost);
            Bar("Home/HeroLevel/Cards/Fill", top ? 1f : cards / (float)Mathf.Max(1, cost));
            Tint("Home/HeroLevel/Upgrade", PlayerProfile.CanUpgrade(hero) ? affordable : unavailable);
            Txt("Home/Mode/Name", _teams ? "CREW BATTLE" : "QUICK DUEL");
            Txt("Home/Mode/Note", (_teams ? "2v2" : "1v1") + "  \u00b7  " + ArenaName + (ArenaName == "RANDOM" ? " ARENA" : ""));
            Txt("Home/Mode/Reward", "+" + PlayerRank.WinTrophies);
            var wait = PlayerProfile.UntilTomorrow;
            Txt("Home/Gift/Label", PlayerProfile.GiftReady ? "FREE!" : wait.Hours > 0 ? wait.Hours + "H" : wait.Minutes + "M");
            Show("Modes/Panel/M0/On", !_teams);
            Show("Modes/Panel/M1/On", _teams);
            Txt("Modes/Panel/Arena/Name", ArenaName);

            // ---- heroes
            for (int i = 0; i < 6; i++)
            {
                string card = "Heroes/Card" + i;
                bool exists = i < Champions.Count;
                Show(card, exists);
                if (!exists) continue;
                var d = Champions.Get(i);
                int l = PlayerProfile.Level(i), c = PlayerProfile.Cards(i), need = PlayerProfile.CardCost(l);
                Txt(card + "/Name", d.displayName.ToUpperInvariant());
                Txt(card + "/Level/Number", l.ToString());
                Txt(card + "/Cards/Count", l >= PlayerProfile.MaxLevel ? "MAX" : c + " / " + need);
                Bar(card + "/Cards/Fill", l >= PlayerProfile.MaxLevel ? 1f : c / (float)Mathf.Max(1, need));
                Show(card + "/Selected", i == hero);
                Show(card + "/Upgrade", PlayerProfile.CanUpgrade(i));
            }
            float baseHp = Hero != null ? Hero.maxHealth / PlayerProfile.StatScale(Hero.powerLevel) : 100f;
            float now = PlayerProfile.StatScale(level), next = PlayerProfile.StatScale(level + 1);
            Txt("Heroes/Info/Name", def.displayName.ToUpperInvariant());
            Txt("Heroes/Info/Trait", Traits[Mathf.Min((int)def.kind, Traits.Length - 1)]);
            Pic("Heroes/Info/Ability", def.specialIcon);
            Stat(0, Mathf.RoundToInt(baseHp * now).ToString(), top ? null : Mathf.RoundToInt(baseHp * next).ToString());
            Stat(1, (def.damage * now).ToString("0.#"), top ? null : (def.damage * next).ToString("0.#"));
            Stat(2, def.maxAmmo.ToString(), null);
            Stat(3, def.reloadTime.ToString("0.0") + "s", null);
            Txt("Heroes/Info/Shot", def.shotHint);
            Txt("Heroes/Detail/Level/Number", level.ToString());
            Txt("Heroes/Detail/Cards/Count", top ? "MAX" : cards + " / " + cost);
            Bar("Heroes/Detail/Cards/Fill", top ? 1f : cards / (float)Mathf.Max(1, cost));
            Txt("Heroes/Detail/Ulti", PlayerProfile.HasUlti(hero) ? "ULTI UNLOCKED" : "ULTI UNLOCKS AT LEVEL " + PlayerProfile.UltiLevel);
            Txt("Heroes/Detail/Upgrade/Label", top ? "MAX LEVEL" : PlayerProfile.EnoughCards(hero) ? "UPGRADE" : (cost - cards) + " MORE CARDS");
            Txt("Heroes/Detail/Upgrade/Cost", top ? "" : PlayerProfile.CoinCost(level).ToString());
            Show("Heroes/Detail/Upgrade/Coin", !top);
            Tint("Heroes/Detail/Upgrade", PlayerProfile.CanUpgrade(hero) ? affordable : unavailable);

            // ---- shop
            Txt("Shop/Gift/State", PlayerProfile.GiftReady ? "CLAIM" : "TOMORROW");
            Tint("Shop/Gift", PlayerProfile.GiftReady ? affordable : unavailable);
            Txt("Shop/Bundle/Title", PlayerProfile.BundleCards + " " + def.displayName.ToUpperInvariant() + " CARDS");
            Txt("Shop/Bundle/Left", PlayerProfile.BundlesLeft + " LEFT TODAY");
            Pic("Shop/Bundle/Face", def.portrait);
            Tint("Shop/Bundle", PlayerProfile.BundlesLeft > 0 && PlayerProfile.Coins >= PlayerProfile.BundleCoins ? affordable : unavailable);
            Tint("Shop/Pack", PlayerProfile.Gems >= PlayerProfile.PackGems ? affordable : unavailable);
            Tint("Shop/CoinPile", PlayerProfile.Gems >= PlayerProfile.CoinPileGems ? affordable : unavailable);

            // ---- quests
            var until = PlayerProfile.UntilTomorrow;
            Txt("Quests/Daily", "TODAY   <color=#C9DCFF><size=80%>new in " + until.Hours + "h " + until.Minutes + "m</size></color>");
            Txt("Quests/Weekly", "THIS WEEK   <color=#C9DCFF><size=80%>" + PlayerProfile.DaysLeftThisWeek + " days left</size></color>");
            Quest(0, PlayerProfile.DayFinishes, PlayerProfile.DailyFinishGoal, PlayerProfile.DayFinishPaid);
            Quest(1, PlayerProfile.DayHits, PlayerProfile.DailyHitGoal, PlayerProfile.DayHitsPaid);
            Quest(2, PlayerProfile.WeekFinishes, PlayerProfile.WeeklyFinishGoal, PlayerProfile.WeekPaid);

            // ---- rank and pass
            PlayerRank.Range(trophies, out int from, out int to);
            Txt("Rank/League/Name", league.name.ToUpperInvariant());
            Tint("Rank/League/Name", league.color);
            Txt("Rank/League/Bar/Count", to > from ? trophies.ToString("N0") + " / " + to.ToString("N0") : trophies.ToString("N0"));
            Bar("Rank/League/Bar/Fill", PlayerRank.Progress01(trophies));
            Txt("Rank/League/Next", to > from ? (to - trophies) + " to " + PlayerRank.Leagues[PlayerRank.LeagueIndex(trophies) + 1].name : "Top league");
            for (int i = 0; i < PlayerRank.Leagues.Length; i++)
            {
                bool reached = trophies >= PlayerRank.Leagues[i].from;
                Tint("Rank/Ladder/L" + i + "/Cup", reached ? Color.white : new Color(1f, 1f, 1f, 0.3f));
                Show("Rank/Ladder/L" + i + "/Here", i == PlayerRank.LeagueIndex(trophies));
            }
            int tier = PlayerProfile.PassTier, claimed = PlayerProfile.PassClaimed;
            Txt("Rank/Pass/Tier", "TIER " + tier + " / " + PlayerProfile.PassTiers);
            Bar("Rank/Pass/Bar/Fill", PlayerProfile.PassProgress01);
            Txt("Rank/Pass/Bar/Count", tier >= PlayerProfile.PassTiers ? "COMPLETE" : PlayerProfile.PassXp % PlayerProfile.PassXpPerTier + " / " + PlayerProfile.PassXpPerTier + " XP");
            int first = Mathf.Clamp(claimed + 1, 1, PlayerProfile.PassTiers - PassRows + 1);
            for (int i = 0; i < PassRows; i++)
            {
                int t = first + i;
                string row = "Rank/Pass/T" + i;
                PlayerProfile.PassReward(t, out var kind, out int amount);
                Txt(row + "/Number", t.ToString());
                Pic(row + "/Icon", Icon(kind));
                Txt(row + "/Amount", kind == PassRewardKind.Cards ? amount + " cards" : kind == PassRewardKind.Pack ? "Pack" : amount.ToString("N0"));
                Txt(row + "/State", t <= claimed ? "<color=#4BE06A>CLAIMED</color>" : t <= tier ? "<color=#FFD63A>READY</color>" : "LOCKED");
            }
            Txt("Rank/Pass/Claim/Label", PlayerProfile.PassToClaim > 0 ? "CLAIM  (" + PlayerProfile.PassToClaim + ")" : "CLAIM");
            Tint("Rank/Pass/Claim", PlayerProfile.PassToClaim > 0 ? affordable : unavailable);

            // ---- alerts on the home buttons: only what the player can act on right now
            Alert("Home/Gift/Alert", PlayerProfile.GiftReady ? "!" : null);
            Alert("Home/Heroes/Alert", PlayerProfile.AnyUpgrade() ? "!" : null);
            Alert("Home/Rank/Alert", PlayerProfile.PassToClaim > 0 ? PlayerProfile.PassToClaim.ToString() : null);
        }

        void Stat(int row, string value, string after)
        {
            Txt("Heroes/Info/S" + row + "/Value", after == null || after == value ? value : value + " <size=80%><color=#4BE06A>> " + after + "</color></size>");
        }

        void Quest(int index, int have, int goal, bool paid)
        {
            string row = "Quests/Q" + index;
            Txt(row + "/Bar/Count", paid ? "DONE" : Mathf.Min(have, goal) + " / " + goal);
            Bar(row + "/Bar/Fill", paid ? 1f : have / (float)goal);
            Show(row + "/Done", paid);
        }
    }
}
