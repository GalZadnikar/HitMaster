using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace DawnOfPlay.HitMaster
{
    /// <summary>
    /// The main menu around the match. Home has the heroes of the party in the middle, a column of buttons on each
    /// side, and daily wins, mode, invite and PLAY at the thumb. The roster scrolls and takes any number of heroes; a tap on one
    /// opens its own page (numbers, boosts, skins, upgrade, select). Shop, quests and rank are full pages too.
    /// It only shows and spends what PlayerProfile and PlayerRank hold, and starts matches through the LobbyMenu,
    /// whose own start screen it replaces while it is on.
    /// The objects are created by the editor (HitMaster > Build Main Menu) and found here by name.
    /// </summary>
    public partial class MetaMenu : MonoBehaviour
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
        public PartyStage party;
        public InviteSheet invite;
        [Tooltip("Camera height for one hero on the home screen, and how much it rises per metre when it moves back for a party.")]
        public float homeHeight = 1.95f, homeRise = 0.16f;
        [Tooltip("How far below the middle of the hero the home camera looks, in degrees.")]
        public float homeLook = 0.9f;
        [Tooltip("The same with friends on the stage: they stand lower, so their names clear the buttons at the sides.")]
        public float partyLook = 3.9f, crowdLook = 2.4f;
        [Tooltip("Roster, shop, quests and rank: the camera looks up, so only the plain wall is behind the page.")]
        public float pagePitch = -38f;
        [Tooltip("Height of the view on a 9:16 screen, in degrees. Longer phones see more above and below, never less at the sides.")]
        public float viewAngle = 44f;
        [Tooltip("Locked \"coming soon\" cards at the end of the roster.")]
        public int comingSoon = 2;
        public Sprite coinIcon, gemIcon, packIcon, cardIcon, skinIcon;
        [Tooltip("The pictures of Boosts.Icons, in that order.")]
        public Sprite[] boostIcons = new Sprite[0];
        [Tooltip("The upgrade buttons: green when the hero can be upgraded, grey when cards or coins are missing.")]
        public Sprite upgradeReady, upgradeMissing, arrowReady, arrowMissing;
        [Tooltip("Gold = there is something to claim.")]
        public Sprite goldCell, navyCell, paidCell, seasonFrame, seasonGold;
        [Tooltip("The card pack that is torn open on screen. Without it the cards are listed in a window.")]
        public RewardOpening packOpening;
        public Color affordable = new Color(1f, 1f, 1f, 1f);
        public Color unavailable = new Color(1f, 1f, 1f, 0.4f);

        const int Shop = 0, Heroes = 1, Home = 2, Quests = 3, Rank = 4, HeroPage = 5, Pass = 6;
        static readonly string[] Pages = { "Shop", "Heroes", "Home", "Quests", "Rank", "Hero", "Pass" };
        static readonly string[] Titles = { "SHOP", "HEROES", "", "QUESTS", "RANK", "HERO", "PASS" };
        static readonly string[] Traits = { "CLEAN THROW", "FIRE POOL", "HITS TWICE", "SPLIT SHOT", "AREA BLAST", "ICE TRAIL", "BLACK HOLE" };
        const string TeamsKey = "hm.menuTeams";
        const string Roster = "Heroes/View/Content/";
        const string Tiers = "Pass/View/Content/", Miles = "Rank/View/Content/";
        const int Tags = 4;

        int _tab = Home;
        int _viewed;
        int _boost;
        Camera _view;
        Unity.Cinemachine.CinemachineCamera _lens;
        float _pitch;
        HeroTouch _homeTouch, _pageTouch;
        readonly List<int> _friends = new List<int>();
        bool _teams;
        bool _dimWas = true;
        Action _popupOk;
        float _toastUntil, _partyCheck;
        int _partySize = 1;

        Fighter Hero => lobby != null && lobby.match != null ? lobby.match.player : null;
        NetSession Net => lobby != null ? lobby.net : null;
        bool InParty => Net != null && Net.InParty;
        /// <summary>In somebody else's party: they choose the mode and start.</summary>
        bool Guest => Net != null && !Net.IsHost && Net.InLobby;
        int Selected => Champions.Selected;

        // ------------------------------------------------------------------ plumbing

        Transform T(string path) => transform.Find(path);
        void Txt(string path, string value) { var t = T(path); if (t && t.TryGetComponent<TMP_Text>(out var text)) text.text = value; }
        void Tint(string path, Color color) { var t = T(path); if (t && t.TryGetComponent<Graphic>(out var g)) { if (g is UiShape shape) shape.bottom = color; g.color = color; } }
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
            BuildRoster();
            Click("Top/Profile", OpenPlayer);
            Click("Top/Back", GoBack);
            Click("Top/Coins", () => ShowTab(Shop));
            Click("Top/Gems", () => ShowTab(Shop));
            Click("Top/Settings", () => { if (lobby.settingsButton) lobby.settingsButton.onClick.Invoke(); });
            Click("Home/Season", () => ShowTab(Pass));
            Click("Home/Shop", () => ShowTab(Shop));
            Click("Home/Heroes", () => ShowTab(Heroes));
            Click("Home/Quests", () => ShowTab(Quests));
            Click("Home/Pack", OpenPack);
            Click("Home/HeroLevel", () => ViewHero(Selected));
            Click("Home/Daily", () => Toast(PlayerProfile.DayWins >= PlayerProfile.DailyWinSteps ? "All daily wins done. New ones tomorrow!" : "Win duels to collect them. New in " + PlayerProfile.UntilTomorrow.Hours + "h " + PlayerProfile.UntilTomorrow.Minutes + "m"));
            Click("Home/Mode", () => { if (Guest) Toast("The host picks the mode"); else Show("Modes", true); });
            Click("Home/Invite", () => { if (invite) invite.Open(); });
            Click("Home/Play", Play);
            _homeTouch = Touch("Home/Touch", () => ShowTab(Heroes));
            _pageTouch = Touch("Hero/Touch", () => { if (_cheer == null) _cheer = StartCoroutine(Cheer()); });
            Click("Hero/Upgrade", Upgrade);
            Click("Hero/Select", SelectViewed);
            Click("Hero/Skins", OpenSkins);
            Click("Hero/Box", OpenBox);
            for (int i = 0; i < Boosts.Steps; i++)
            {
                int step = i;
                Click("Hero/Boosts/B" + i, () => OpenBoost(step));
                Click("Boost/Panel/B" + i, () => OpenBoost(step));
            }
            Click("Boost/Panel/O0", () => PickBoost(1));
            Click("Boost/Panel/O1", () => PickBoost(2));
            Click("Boost/Dim", () => Show("Boost", false));
            Click("Boost/Panel/Close", () => Show("Boost", false));
            WireBox();
            WireLevelUp();
            WireSkins();
            WireShop();
            BuildQuests();
            WirePlayer();
            Click("Home/Rank", () => ShowTab(Rank));
            Click("Rank/Claim", ClaimRoadAll);
            BuildRoad();
            Click("Pass/Claim", ClaimAll);
            Click("Pass/Premium", BuyPremium);
            Click("Pass/Heads/Premium", BuyPremium);
            BuildPass();
            Click("Modes/Dim", () => Show("Modes", false));
            Click("Modes/Panel/M0", () => SetMode(false));
            Click("Modes/Panel/M1", () => SetMode(true));
            Click("Modes/Panel/Close", () => Show("Modes", false));
            Click("Modes/Panel/Arena/Previous", () => Arenas(-1));
            Click("Modes/Panel/Arena/Next", () => Arenas(1));
            Click("Popup/Dim", () => { _popupOk = null; ClosePopup(); }); // tapping outside only closes
            Click("Popup/Panel/Ok", ClosePopup);
        }

        Coroutine _cheer;
        System.Collections.IEnumerator Cheer()
        {
            var animator = Hero != null ? Hero.animator : null;
            if (animator != null) animator.CrossFadeInFixedTime("Victory", 0.1f, 0, 0f);
            yield return new WaitForSecondsRealtime(1.5f);
            if (animator != null) animator.CrossFadeInFixedTime("Locomotion", 0.2f, 0);
            _cheer = null;
        }

        HeroTouch Touch(string path, Action tapped)
        {
            var t = T(path);
            var touch = t ? t.GetComponent<HeroTouch>() : null;
            if (touch != null) touch.Tapped += tapped;
            return touch;
        }

        /// <summary>One card per champion in the roster, common ones first, and a few "coming soon" ones after them.</summary>
        void BuildRoster()
        {
            var template = T(Roster + "Card");
            var soon = T(Roster + "Soon");
            if (!template) return;
            var order = new List<int>();
            for (int i = 0; i < Champions.Count; i++) order.Add(i);
            order.Sort((a, b) => Champions.Get(a).rarity != Champions.Get(b).rarity ? Champions.Get(a).rarity.CompareTo(Champions.Get(b).rarity) : a.CompareTo(b));
            foreach (int i in order)
            {
                int hero = i;
                var def = Champions.Get(i);
                var card = Instantiate(template, template.parent);
                card.name = "Card" + i;
                card.gameObject.SetActive(true);
                HeroBackdrop.On(card.Find("Art/Rays"), i);
                RarityFrame.On(card, i);
                HeroPop.On(card, def);
                card.GetComponent<Button>().onClick.AddListener(() => ViewHero(hero));
            }
            if (!soon) return;
            for (int i = 0; i < comingSoon; i++)
            {
                var card = Instantiate(soon, soon.parent);
                card.name = "Soon" + i;
                card.gameObject.SetActive(true);
                card.GetComponent<Button>().onClick.AddListener(() => Toast("A new hero is on the way"));
            }
        }

        void OnEnable()
        {
            // this menu stands in for the old start screen: its buttons stay (their code still runs) but are not shown
            foreach (Transform sibling in transform.parent)
                if (sibling != transform) sibling.gameObject.SetActive(false);
            if (lobby != null && lobby.dim != null) { _dimWas = lobby.dim.enabled; lobby.dim.enabled = false; }
            if (heroCamera != null) heroCamera.SetActive(true);
            if (stage != null) stage.gameObject.SetActive(true);
            if (party != null && Hero != null) party.Open(Hero, lobby.match.playerSpawn != null ? lobby.match.playerSpawn.position : Hero.transform.position);
            PlayerProfile.Changed += Refresh;
            PlayerRank.Changed += Refresh;
            if (Net != null) Net.LobbyChanged += PartyChanged;
            Show("Modes", false);
            Show("Boost", false);
            Show("Box", false);
            StopLevelUp();
            Show("Skins", false);
            Show("Invite", false);
            Show("Player", false);
            Show("Flags", false);
            Show("Popup", false);
            Show("Toast", false);
            if (Hero != null) ShowHero(Selected); // a match may have left other boosts on it
            _cheer = null;
            ShowTab(_tab == HeroPage ? Home : _tab);
            PartyChanged();
            PlaceCamera(true);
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
            if (Net != null) Net.LobbyChanged -= PartyChanged;
            ForgetClaims();
            StopTearing();
            StopLevelUp();
            _starting = false;
            if (party != null) party.Close();
            if (lobby != null && lobby.dim != null) lobby.dim.enabled = _dimWas;
            if (logo != null) logo.SetActive(true);
            if (opponent != null) opponent.SetActive(true);
            if (heroCamera != null) heroCamera.SetActive(false);
            if (stage != null) stage.gameObject.SetActive(false);
            if (Hero != null)
            {
                Hero.AimOverride = null;
                if (Hero.ChampionIndex != Selected) ShowHero(Selected);
            }
        }

        void Update()
        {
            var touch = SkinsOpen ? _skinTouch : _tab == HeroPage ? _pageTouch : _homeTouch;
            if (Hero != null) Hero.AimOverride = Quaternion.Euler(0f, touch != null ? touch.Heading : 0f, 0f) * (Arena.Forward(Hero.team) * -1f); // faces the player
            if (logo != null && logo.activeSelf) logo.SetActive(false);          // the old start screen switches it back on
            if (opponent != null && opponent.activeSelf) opponent.SetActive(false);
            PlaceCamera(false);
            if (_tab == HeroPage) FitPage(SkinsOpen ? "Skins" : "Hero", 1580f);
            _partyCheck -= Time.unscaledDeltaTime;
            if (_partyCheck <= 0f)
            {
                _partyCheck = 0.5f;
                PartyChanged(); // also notices a room that closed
            }
            var keys = Keyboard.current;
            if (keys != null && keys.escapeKey.wasPressedThisFrame) GoBack(); // also the phone's back button
            if (_toastUntil > 0f && Time.unscaledTime > _toastUntil)
            {
                _toastUntil = 0f;
                Show("Toast", false);
            }
        }

        void LateUpdate()
        {
            if (_tab == Home) PlaceTags();
        }

        /// <summary>Tablets: the panels at the bottom reach higher up the picture, so the heroes stand higher too (degrees).</summary>
        float Short => _view != null ? Mathf.Clamp(_view.aspect - 0.58f, 0f, 0.25f) * 19f : 0f;

        /// <summary>Glides the hero camera to the open page's view, and keeps the heroes' width the same on longer phones.</summary>
        void PlaceCamera(bool now)
        {
            if (heroCamera == null) return;
            var cam = heroCamera.transform;
            float blend = now ? 1f : 1f - Mathf.Exp(-9f * Time.unscaledDeltaTime);
            float distance = party != null && _tab != HeroPage ? party.Distance : 6.25f;
            float height = homeHeight + (distance - 6.25f) * homeRise;
            float middle = 0.8f, back = lobby != null && lobby.match != null && lobby.match.playerSpawn != null ? lobby.match.playerSpawn.position.z : -5.9f;
            var place = new Vector3(0f, height, back - distance);
            float pitch = _tab == Home || _tab == HeroPage
                ? Mathf.Atan2(height - middle, distance) * Mathf.Rad2Deg + Short * (_tab == Home && _partySize > 2 ? 1.3f : 1f) - (_tab != Home || _partySize == 1 ? homeLook : _partySize == 2 ? partyLook : crowdLook) : pagePitch;
            cam.localPosition = Vector3.Lerp(cam.localPosition, place, blend);
            _pitch = Mathf.LerpAngle(_pitch, pitch, blend);
            cam.localRotation = Quaternion.Euler(_pitch, 0f, 0f) * Jolt();
            if (_view == null) _view = Camera.main;
            if (_lens == null) heroCamera.TryGetComponent(out _lens);
            if (_view == null || _lens == null) return;
            float tall = Mathf.Max(1f, 0.5625f / Mathf.Max(0.1f, _view.aspect));
            _lens.Lens.FieldOfView = 2f * Mathf.Rad2Deg * Mathf.Atan(Mathf.Tan(viewAngle * 0.5f * Mathf.Deg2Rad) * tall * _zoom);
        }

        /// <summary>On short, wide screens (tablets) a full page is drawn smaller, so its parts never overlap.</summary>
        void FitPage(string name, float needed)
        {
            const float topBar = 155f;
            var page = T(name) as RectTransform;
            var screen = ((RectTransform)transform).rect;
            if (page == null || screen.height < 1f) return;
            float k = Mathf.Min(1f, (screen.height - topBar) / (needed - topBar));
            page.localScale = new Vector3(k, k, 1f);
            page.sizeDelta = new Vector2(screen.width / k - screen.width, (screen.height - topBar) / k + topBar - screen.height);
            page.anchoredPosition = new Vector2(0f, -topBar * (1f - k) * 0.5f);
        }

        // ------------------------------------------------------------------ the party on the stage

        void PartyChanged()
        {
            if (!isActiveAndEnabled || party == null) return;
            _friends.Clear();
            string newest = null;
            if (Net != null && Net.InLobby)
                foreach (var m in Net.Party)
                    if (!m.you) { _friends.Add(m.champion); newest = m.name; }
            int size = _friends.Count + 1;
            bool changed = size != _partySize;
            if (size > _partySize && newest != null) Toast(Guest ? "You are in the party!" : newest + " is here!");
            _partySize = size;
            party.Show(_tab == HeroPage ? NoFriends : _friends);
            if (changed) Refresh();
            else PaintParty();
        }
        static readonly List<int> NoFriends = new List<int>();

        static readonly string[] SideTiles = { "Shop", "Heroes", "Quests", "Pack" };
        readonly Dictionary<string, Vector2> _sideRest = new Dictionary<string, Vector2>();

        void PaintParty()
        {
            bool together = InParty, guest = Guest;
            bool open = Net != null && Net.InLobby;
            Txt("Home/Play/Label", guest ? "WAITING" : "PLAY");
            Tint("Home/Play", guest ? new Color(0.72f, 0.78f, 0.9f) : Color.white);
            Txt("Home/Invite/Label", together ? "PARTY " + _partySize + "/" + NetSession.MaxTeamPlayers : open ? "ROOM OPEN" : "INVITE");
            var label = T("Home/Invite/Label");
            if (label) label.GetComponent<TMP_Text>().fontSize = together || open ? 40 : 52;
            bool crew = together ? Net.PartyCrew || _partySize > 2 : _teams;
            Txt("Home/Mode/Name", crew ? "CREW BATTLE" : "QUICK DUEL");
            Txt("Home/Mode/Note", (crew ? "2v2" : "1v1") + "  \u00b7  " + ArenaName + (ArenaName == "RANDOM" ? " ARENA" : ""));
            // the friends in the back row have their names where the side buttons are otherwise
            foreach (string tile in SideTiles)
                if (T("Home/" + tile) is RectTransform side)
                {
                    if (!_sideRest.ContainsKey(tile)) _sideRest[tile] = side.anchoredPosition;
                    side.anchoredPosition = _sideRest[tile] + Vector2.up * (_partySize > 1 ? 76f : 0f);
                }
            Show("Home/Mode/Trophy", !together);
            Txt("Home/Mode/Reward", together ? (guest ? "HOST PICKS" : "FRIENDLY") : "+" + PlayerRank.WinTrophies(crew));
            for (int i = 0; i < 2; i++)
            {
                Show("Modes/Panel/M" + i + "/Trophy", !together);
                Show("Modes/Panel/M" + i + "/Reward", !together);
                Txt("Modes/Panel/M" + i + "/Reward", "+" + PlayerRank.WinTrophies(i == 1));
            }
            Show("Home/Mode/Change", !guest);
            Show("Modes/Panel/M0/On", !crew);
            Show("Modes/Panel/M1/On", crew);
            Txt("Modes/Panel/M0/Note", together ? "1v1 against your friend" : "1v1  \u00b7  first to 2 K.O.s");
            Txt("Modes/Panel/M1/Note", !together ? "2v2 with a bot, 2 respawns per team" : _partySize == 2 ? "You two against 2 bots" : "2v2, teams are mixed");
            Tint("Modes/Panel/M0", _partySize > 2 ? unavailable : affordable);
        }

        /// <summary>Names over the heads, only while friends are here.</summary>
        void PlaceTags()
        {
            var layer = T("Home/Tags") as RectTransform;
            if (layer == null || party == null || _view == null) return;
            bool on = _partySize > 1 && Net != null && Net.InLobby;
            int shown = 0;
            if (on)
            {
                // the stage order is you, then the others in party order
                int friend = 1;
                foreach (var m in Net.Party)
                {
                    var f = party.At(m.you ? 0 : friend++);
                    var tag = layer.Find("T" + shown);
                    if (f == null || tag == null) break;
                    if (!tag.gameObject.activeSelf) tag.gameObject.SetActive(true);
                    tag.GetComponent<TMP_Text>().text = (m.you ? PlayerProfile.Name : m.name.Length > 13 ? m.name.Substring(0, 12).TrimEnd() + "." : m.name).ToUpperInvariant();
                    var sub = tag.Find("Sub");
                    if (sub) sub.GetComponent<TMP_Text>().text = m.host ? "HOST" : m.you ? "YOU" : "READY";
                    // with a second row the front row has its names at the feet, so no two names meet
                    bool feet = party.Count > 2 && party.InFront(m.you ? 0 : friend - 1);
                    var at = f.transform.position + (feet ? new Vector3(0f, 0f, -0.75f) : Vector3.up * 2.05f);
                    if (UiUtil.WorldToOverlay(_view, layer, at, out var p)) ((RectTransform)tag).anchoredPosition = p + Vector2.up * (feet ? -26f : 34f);
                    shown++;
                }
            }
            for (int i = shown; i < Tags; i++)
            {
                var tag = layer.Find("T" + i);
                if (tag && tag.gameObject.activeSelf) tag.gameObject.SetActive(false);
            }
        }

        // ------------------------------------------------------------------ actions

        public void ShowTab(int tab)
        {
            CloseSkins(false);
            _tab = Mathf.Clamp(tab, 0, Pages.Length - 1);
            if (_tab != HeroPage && Hero != null && Hero.ChampionIndex != Selected) ShowHero(Selected);
            for (int i = 0; i < Pages.Length; i++) Show(Pages[i], i == _tab);
            Show("Top/Profile", _tab == Home);
            Show("Top/Back", _tab != Home);
            Txt("Top/Back/Title", Titles[_tab]);
            if (_tab == HeroPage) FitPage("Hero", 1580f);
            if (party != null) party.Show(_tab == HeroPage ? NoFriends : _friends);
            if (_tab == Quests) SortQuests();
            Refresh();
            // a list opens where you are, or at the first reward that waits
            if (_tab == Pass)
            {
                int at = PlayerProfile.PassTier - 1;
                for (int i = PlayerProfile.PassTiers; i >= 1; i--) if (PlayerProfile.PassReady(i, false) || PlayerProfile.PassReady(i, true)) at = i - 1;
                ScrollTo("Pass/View", at, PlayerProfile.PassTiers);
            }
            if (_tab == Rank)
            {
                int at = PlayerProfile.RoadStep(PlayerRank.Trophies, out _, out _);
                at = at < 0 ? PlayerProfile.Road.Length - 1 : at - 1;
                for (int i = PlayerProfile.Road.Length - 1; i >= 0; i--) if (PlayerProfile.RoadReady(i)) at = i;
                ScrollTo("Rank/View", at, PlayerProfile.Road.Length);
            }
            if (_tab == Shop) ScrollTo("Shop/View", 0, 10);
            if (_tab == Quests) ScrollTo("Quests/View", 0, 10);
        }

        void GoBack()
        {
            bool Open(string path) { var t = T(path); return t && t.gameObject.activeSelf; }
            if (_leveling) { _leave = _choosing; TapLevelUp(); return; }
            if (Open("Popup")) { _popupOk = null; ClosePopup(); }
            else if (Open("Invite")) invite.Close();
            else if (Open("Flags")) Show("Flags", false);
            else if (Open("Player")) Show("Player", false);
            else if (Open("Modes")) Show("Modes", false);
            else if (Open("Boost")) Show("Boost", false);
            else if (Open("Box")) CloseBox();
            else if (SkinsOpen) CloseSkins(true);
            else if (_tab == HeroPage) ShowTab(Heroes);
            else if (_tab != Home) ShowTab(Home);
        }

        /// <summary>The home screen with nothing on top of it.</summary>
        public bool AtHome => isActiveAndEnabled && _tab == Home && !_tearing && !IsOn("Popup") && !IsOn("Invite") && !IsOn("Player") && !IsOn("Modes");
        bool IsOn(string path) { var t = T(path); return t && t.gameObject.activeSelf; }

        /// <summary>Tears a pack open, as the button on the home screen does (debug panel).</summary>
        public void OpenOnePack() => OpenPack();

        /// <summary>Opens a hero's own page. Looking does not select it.</summary>
        public void ViewHero(int hero)
        {
            _viewed = Mathf.Clamp(hero, 0, Mathf.Max(0, Champions.Count - 1));
            if (Hero != null)
            {
                ShowHero(_viewed);
                Hero.Punch(0.22f, 0.4f);
            }
            ShowTab(HeroPage);
        }

        /// <summary>The hero on the stage, as big or small as its boosts make it.</summary>
        void ShowHero(int hero)
        {
            Hero.loadout = PlayerProfile.LoadoutOf(hero);
            Hero.SetChampion(Skins.Worn(hero));
        }

        void OpenBoost(int step)
        {
            _boost = step;
            PaintBoost();
            Show("Boost", true);
        }

        void PickBoost(int option)
        {
            if (_boost == Boosts.UltiStep) return;
            if (!PlayerProfile.Owned(_viewed)) { Toast("Unlock " + Champions.Get(_viewed).displayName + " first"); return; }
            if (!PlayerProfile.StepOpen(_viewed, _boost)) { Toast("Opens at power " + PlayerProfile.PowerAt(Boosts.Levels[_boost])); return; }
            if (PlayerProfile.LoadoutOf(_viewed).Option(_boost) == option) return;
            PlayerProfile.PickBoost(_viewed, _boost, option); // the page repaints itself
            if (Hero != null)
            {
                ShowHero(_viewed);
                Hero.Punch(0.22f, 0.4f);
            }
            if (Net != null && _viewed == Selected) Net.SendMyHero();
        }

        void SelectViewed()
        {
            if (!PlayerProfile.Owned(_viewed))
            {
                Refuse("Hero/Select", "Unlock " + Champions.Get(_viewed).displayName + " first");
                return;
            }
            if (_viewed != Selected)
            {
                Champions.Selected = _viewed;
                PlayerProfile.FocusHero = _viewed;
                if (Net != null) Net.SendMyHero();
            }
            ShowTab(Home);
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

        bool _starting;
        void Play()
        {
            if (Guest) { Toast("The host starts the match"); return; }
            if (_starting) return;
            var intro = lobby.match.intro;
            if (intro == null) { StartNow(); return; }
            // the loading screen closes over the resting menu first; only behind it the cameras change
            _starting = true;
            intro.Close(() =>
            {
                _starting = false;
                if (!StartNow()) intro.Hide();
            });
        }

        bool StartNow()
        {
            if (!isActiveAndEnabled) return true; // a match has begun by itself in the meantime
            if (InParty)
            {
                Net.HostStartParty();
                return lobby.match.InMatch;
            }
            if (Net != null) Net.Leave(); // an open room nobody joined
            lobby.SetTeams(_teams);
            lobby.PlayBot();
            return true;
        }

        void SetMode(bool teams)
        {
            if (InParty && !teams && _partySize > 2) { Toast("With 3 or more it's always 2v2"); return; }
            _teams = teams;
            PlayerPrefs.SetInt(TeamsKey, teams ? 1 : 0);
            if (Net != null) Net.SetPartyMode(teams);
            Show("Modes", false);
            Refresh();
        }

        void Upgrade()
        {
            int hero = _viewed;
            if (_leveling) return;
            if (!PlayerProfile.Owned(hero)) { AskUnlock(hero); return; }
            int waiting = PlayerProfile.StepToPick(hero);
            if (waiting >= 0) { OpenBoost(waiting); return; } // a power-up nobody picked yet comes first
            var before = NumbersOf(hero);
            if (!PlayerProfile.Upgrade(hero))
            {
                Refuse("Hero/Upgrade", PlayerProfile.Level(hero) >= PlayerProfile.MaxLevel ? "Already at the top level"
                    : !PlayerProfile.EnoughCards(hero) ? "Win packs to get more cards" : "Not enough coins");
                return;
            }
            StartCoroutine(LevelUp(hero, before));
        }

        // ---- a new hero

        void AskUnlock(int hero)
        {
            var def = Champions.Get(hero);
            int cost = PlayerProfile.UnlockCost(hero);
            if (PlayerProfile.Coins < cost)
            {
                Refuse("Hero/Upgrade", (cost - PlayerProfile.Coins).ToString("N0") + " more coins to unlock " + def.displayName);
                return;
            }
            var info = Rarities.Of(def);
            Popup("UNLOCK " + def.displayName.ToUpperInvariant() + "?", "<color=#" + ColorUtility.ToHtmlStringRGB(info.color) + ">" + info.name + " HERO</color>\n\nIt costs <color=#FFD63A>" + cost.ToString("N0") + " coins</color>.",
                "UNLOCK", () => { if (PlayerProfile.Unlock(hero)) ShowNewHero(hero, null); });
        }

        /// <summary>The hero's card turns over on the whole screen. Then the menu is back, on that hero's page.</summary>
        public void ShowNewHero(int hero, Action after)
        {
            if (packOpening == null || _tearing) { Refresh(); after?.Invoke(); return; }
            StartCoroutine(Reveal(hero, after));
        }

        System.Collections.IEnumerator Reveal(int hero, Action after)
        {
            _tearing = true;
            yield return null; // the tap that bought it must not turn it too
            PrepareOpening();
            ShowMenu(false);
            bool done = false;
            _opening.gameObject.SetActive(true);
            _opening.PresentHero(hero, () => done = true);
            while (!done && _opening != null && _opening.gameObject.activeSelf) yield return null;
            yield return null;
            StopTearing();
            if (_tab == HeroPage && _cheer == null) _cheer = StartCoroutine(Cheer());
            Refresh();
            after?.Invoke();
        }

        // ---- the season pass: one row per tier, free on the left, premium on the right

        /// <summary>One row per tier from the template, however many tiers a season has.</summary>
        void BuildPass()
        {
            var template = T(Tiers + "Row");
            if (!template) return;
            for (int i = 1; i <= PlayerProfile.PassTiers; i++)
            {
                int tier = i;
                var row = Instantiate(template, template.parent);
                row.name = "Tier" + i;
                row.gameObject.SetActive(true);
                Txt(Tiers + "Tier" + i + "/Badge/Number", i.ToString());
                foreach (bool premium in new[] { false, true })
                {
                    bool paid = premium;
                    string cell = Tiers + "Tier" + i + (paid ? "/Paid" : "/Free");
                    PlayerProfile.PassReward(tier, paid, out var kind, out _);
                    Pic(cell + "/Icon", Icon(kind));
                    Click(cell, () => ClaimTier(tier, paid));
                }
            }
        }

        /// <summary>Opens a list with this row near the top.</summary>
        void ScrollTo(string view, int row, int rows)
        {
            var t = T(view);
            if (!t) return;
            Canvas.ForceUpdateCanvases();
            t.GetComponent<ScrollRect>().verticalNormalizedPosition = 1f - Mathf.Clamp01((row - 1f) / Mathf.Max(1f, rows - 5f));
        }

        // ---- the rank road: a reward at every milestone, a badge at the start of every league

        void BuildRoad()
        {
            var template = T(Miles + "Row");
            if (!template) return;
            for (int i = 0; i < PlayerProfile.Road.Length; i++)
            {
                int index = i;
                var step = PlayerProfile.Road[i];
                var row = Instantiate(template, template.parent);
                row.name = "Mile" + i;
                row.gameObject.SetActive(true);
                string path = Miles + "Mile" + i;
                int league = PlayerRank.LeagueIndex(step.trophies);
                bool starts = PlayerRank.Leagues[league].from == step.trophies;
                Txt(path + "/Trophies", step.trophies.ToString("N0"));
                Show(path + "/League", starts);
                Show(path + "/Dot", !starts);
                Show(path + "/Cell/Name", starts);
                if (starts)
                {
                    Pic(path + "/League", PlayerRank.Icon(league));
                    Txt(path + "/Cell/Name", PlayerRank.Leagues[league].name.ToUpperInvariant());
                    Tint(path + "/Cell/Name", PlayerRank.Leagues[league].color);
                }
                Pic(path + "/Cell/Icon", Icon(step.kind));
                Click(path + "/Cell", () =>
                {
                    if (PlayerProfile.RoadReady(index)) Claim(path + "/Cell", step.kind, PlayerProfile.RoadAt(index).amount, () => PlayerProfile.ClaimRoad(index));
                    else if (PlayerProfile.RoadTaken(index)) Toast("Already claimed");
                    else Toast("Win duels to reach " + step.trophies + " trophies");
                });
            }
        }

        void ClaimRoadAll()
        {
            var got = new List<Claimed>();
            for (int i = 0; i < PlayerProfile.Road.Length; i++)
            {
                if (!PlayerProfile.RoadReady(i)) continue;
                var step = PlayerProfile.RoadAt(i);
                int index = i;
                got.Add(new Claimed { cell = Miles + "Mile" + i + "/Cell", kind = step.kind, amount = step.amount, take = () => PlayerProfile.ClaimRoad(index) });
            }
            ClaimMany(got, "Rank/View", "Win duels to reach the next reward");
        }

        void PaintRank(int trophies)
        {
            int league = PlayerRank.LeagueIndex(trophies), ready = PlayerProfile.RoadToClaim;
            var l = PlayerRank.Leagues[league];

            // ---- the panel on the home screen: badge, trophies, and the bar that ends in the next reward
            Pic("Home/Rank/Badge", PlayerRank.Icon(league));
            Txt("Home/Rank/Name", l.name.ToUpperInvariant());
            Tint("Home/Rank/Name", l.color);
            Txt("Home/Rank/Trophies", trophies.ToString("N0"));
            int next = PlayerProfile.RoadStep(trophies, out int from, out int to);
            Bar("Home/Rank/Bar/Fill", next < 0 ? 1f : (trophies - from) / (float)Mathf.Max(1, to - from));
            Txt("Home/Rank/Bar/Count", next < 0 ? "ALL REWARDS REACHED" : trophies.ToString("N0") + " / " + to.ToString("N0"));
            // a reward that waits comes first, otherwise the one at the end of the bar
            int shown = next;
            for (int i = PlayerProfile.Road.Length - 1; i >= 0; i--) if (PlayerProfile.RoadReady(i)) shown = i;
            Show("Home/Rank/Reward", shown >= 0);
            if (shown >= 0)
            {
                var step = PlayerProfile.RoadAt(shown);
                Pic("Home/Rank/Reward/Icon", Icon(step.kind));
                Txt("Home/Rank/Reward/Amount", step.kind == PassRewardKind.Pack ? "x" + step.amount : step.amount.ToString());
            }
            bool gold = ready > 0;
            Show("Home/Rank/Claim", gold);
            Show("Home/Rank/Bar", !gold);
            Show("Home/Rank/Shine", gold);
            Paint("Home/Rank", gold ? new Color(1f, 0.84f, 0.25f) : new Color(0.153f, 0.259f, 0.624f), gold ? new Color(0.96f, 0.56f, 0.08f) : new Color(0.078f, 0.145f, 0.4f));
            if (gold) Tint("Home/Rank/Name", Color.white);
            Tint("Home/Rank/Trophies", gold ? Color.white : new Color(1f, 0.84f, 0.23f));
            Alive("Home/Rank", gold);
            Alert("Home/Rank/Alert", ready > 0 ? ready.ToString() : null);

            // ---- the rank page
            Pic("Rank/Banner/Badge", PlayerRank.Icon(league));
            Txt("Rank/Banner/Name", l.name.ToUpperInvariant());
            Tint("Rank/Banner/Name", l.color);
            Txt("Rank/Banner/Trophies", trophies.ToString("N0"));
            bool top = league + 1 >= PlayerRank.Leagues.Length;
            Bar("Rank/Banner/Bar/Fill", PlayerRank.Progress01(trophies));
            Txt("Rank/Banner/Bar/Count", top ? "TOP RANK" : (PlayerRank.Leagues[league + 1].from - trophies) + " TO " + PlayerRank.Leagues[league + 1].name.ToUpperInvariant());
            Show("Rank/Banner/Next", !top);
            if (!top) Pic("Rank/Banner/Next", PlayerRank.Icon(league + 1));
            for (int i = 0; i < PlayerRank.Leagues.Length; i++)
            {
                Tint("Rank/Ladder/L" + i + "/Badge", trophies >= PlayerRank.Leagues[i].from ? Color.white : new Color(0.55f, 0.6f, 0.8f, 0.55f));
                Show("Rank/Ladder/L" + i + "/Here", i == league);
            }
            for (int i = 0; i < PlayerProfile.Road.Length; i++)
            {
                string row = Miles + "Mile" + i;
                bool taken = PlayerProfile.RoadTaken(i), can = PlayerProfile.RoadReady(i);
                var step = PlayerProfile.RoadAt(i);
                Txt(row + "/Cell/Amount", step.kind == PassRewardKind.Pack ? "x" + step.amount : step.amount.ToString("N0"));
                Show(row + "/Dot/On", trophies >= PlayerProfile.Road[i].trophies);
                Pic(row + "/Cell", can ? goldCell : navyCell);
                Show(row + "/Cell/Ready", can);
                Show(row + "/Cell/Claim", can);
                Show(row + "/Cell/Done", taken && !_stampLater.Contains(row + "/Cell"));
                var group = T(row + "/Cell");
                if (group) group.GetComponent<CanvasGroup>().alpha = taken ? 0.55f : can || i == next ? 1f : 0.8f;
            }
            var fill = T(Miles + "Track/Fill") as RectTransform;
            if (fill)
            {
                float at = next < 0 ? PlayerProfile.Road.Length - 1 : next - 1 + (trophies - from) / (float)Mathf.Max(1, to - from);
                fill.anchorMin = new Vector2(0f, 1f - Mathf.Clamp01(at / Mathf.Max(1f, PlayerProfile.Road.Length - 1f)));
            }
            Txt("Rank/Claim/Label", ready > 0 ? "CLAIM ALL  (" + ready + ")" : "CLAIM ALL");
            Pic("Rank/Claim", ready > 0 ? upgradeReady : upgradeMissing);
        }

        void ClaimTier(int tier, bool premium)
        {
            if (PlayerProfile.PassReady(tier, premium))
            {
                PlayerProfile.PassReward(tier, premium, out var kind, out int amount);
                Claim(Tiers + "Tier" + tier + (premium ? "/Paid" : "/Free"), kind, amount, () => PlayerProfile.ClaimPass(tier, premium, out _, out _));
            }
            else if (PlayerProfile.PassTaken(tier, premium)) Toast("Already claimed");
            else if (premium && !PlayerProfile.PremiumPass) BuyPremium();
            else Toast("Play duels to reach tier " + tier);
        }

        void ClaimAll()
        {
            var got = new List<Claimed>();
            for (int i = 1; i <= PlayerProfile.PassTiers; i++)
                foreach (bool paid in new[] { false, true })
                {
                    if (!PlayerProfile.PassReady(i, paid)) continue;
                    int tier = i;
                    bool premium = paid;
                    PlayerProfile.PassReward(tier, premium, out var kind, out int amount);
                    got.Add(new Claimed { cell = Tiers + "Tier" + tier + (premium ? "/Paid" : "/Free"), kind = kind, amount = amount, take = () => PlayerProfile.ClaimPass(tier, premium, out _, out _) });
                }
            ClaimMany(got, "Pass/View", "Play duels to reach the next tier");
        }

        /// <summary>The store goes here: on a confirmed purchase call PlayerProfile.UnlockPremium().</summary>
        void BuyPremium()
        {
            if (PlayerProfile.PremiumPass) { Toast("You have the premium pass"); return; }
            Popup("PREMIUM PASS", "Unlocks the whole right column,\nalso for tiers you already reached.\n\n<color=#FFD63A>COMING SOON</color>", "OK");
        }

        void PaintPass()
        {
            int tier = PlayerProfile.PassTier, ready = PlayerProfile.PassToClaim;
            bool all = tier >= PlayerProfile.PassTiers, premium = PlayerProfile.PremiumPass;
            Txt("Pass/Banner/Tier/Number", tier.ToString());
            Bar("Pass/Banner/Bar/Fill", PlayerProfile.PassProgress01);
            Txt("Pass/Banner/Bar/Count", all ? "COMPLETE" : PlayerProfile.PassXp % PlayerProfile.PassXpPerTier + " / " + PlayerProfile.PassXpPerTier + " XP");
            Show("Pass/Heads/Premium/Lock", !premium);
            for (int i = 1; i <= PlayerProfile.PassTiers; i++)
            {
                string row = Tiers + "Tier" + i;
                Show(row + "/Badge/On", i <= tier);
                PaintCell(row + "/Free", i, false, true);
                PaintCell(row + "/Paid", i, true, premium);
            }
            var fill = T(Tiers + "Track/Fill") as RectTransform;
            if (fill) fill.anchorMin = new Vector2(0f, 1f - Mathf.Clamp01((tier - 1f + (all ? 0f : PlayerProfile.PassProgress01)) / Mathf.Max(1f, PlayerProfile.PassTiers - 1f)));
            Txt("Pass/Claim/Label", ready > 0 ? "CLAIM ALL  (" + ready + ")" : "CLAIM ALL");
            Pic("Pass/Claim", ready > 0 ? upgradeReady : upgradeMissing);
            Show("Pass/Premium", !premium);
            var claim = T("Pass/Claim") as RectTransform;
            if (claim) claim.anchoredPosition = new Vector2(premium ? 0f : -262f, claim.anchoredPosition.y);
        }

        void PaintCell(string cell, int tier, bool premium, bool open)
        {
            bool taken = PlayerProfile.PassTaken(tier, premium), ready = PlayerProfile.PassReady(tier, premium);
            PlayerProfile.PassReward(tier, premium, out var kind, out int amount); // cards depend on the hero you play
            Txt(cell + "/Amount", kind == PassRewardKind.Skin ? "SKIN" : kind == PassRewardKind.Pack ? "x" + amount : amount.ToString("N0"));
            Pic(cell, ready ? goldCell : premium ? paidCell : navyCell);
            Show(cell + "/Ready", ready);
            Show(cell + "/Claim", ready);
            Show(cell + "/Done", taken && !_stampLater.Contains(cell));
            Show(cell + "/Lock", !open);
            var group = T(cell);
            if (group) group.GetComponent<CanvasGroup>().alpha = taken ? 0.55f : ready || (open && tier == PlayerProfile.PassTier + 1) ? 1f : 0.82f;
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
            kind == PassRewardKind.Coins ? coinIcon : kind == PassRewardKind.Gems ? gemIcon : kind == PassRewardKind.Pack ? packIcon : kind == PassRewardKind.Skin ? skinIcon : cardIcon;

        void Refresh()
        {
            if (!isActiveAndEnabled || Champions.Count == 0) return;
            int hero = Selected;
            var def = Champions.Get(hero);
            int trophies = PlayerRank.Trophies;

            // ---- top bar
            Txt("Top/Profile/Name", PlayerProfile.Name);
            Txt("Top/Profile/Level/Number", PlayerProfile.AccountLevel.ToString());
            Bar("Top/Profile/Xp/Fill", PlayerProfile.AccountProgress01);
            Txt("Top/Profile/Xp/Count", "LEVEL " + PlayerProfile.AccountLevel);
            Pic("Top/Profile/Avatar", Skins.Dress(Skins.Worn(PlayerProfile.AvatarHero)).portrait);
            Flag("Top/Profile/Flag", PlayerProfile.Flag);
            PaintWallet();

            if (stage != null)
            {
                stage.HeroPage = _tab == HeroPage;
                stage.SetHero(SkinsOpen ? _tryLook : Skins.Worn(_tab == HeroPage ? _viewed : hero));
            }
            PaintHome(hero, def);
            PaintRoster(hero);
            if (_tab == HeroPage) PaintHero(_viewed);
            if (SkinsOpen) PaintSkins();

            PaintShop(hero, def);
            PaintPlayer();

            PaintQuests();
            if (PlayerProfile.LateRewards > 0)
            {
                PlayerProfile.LateRewards = 0;
                Toast("Your unclaimed quest rewards were added");
            }
            PaintRank(trophies);
            PaintPass();
        }

        void PaintHome(int hero, ChampionDef def)
        {
            Txt("Home/HeroLevel/Name", def.displayName.ToUpperInvariant());
            Txt("Home/HeroLevel/Power/Number", PlayerProfile.Power(hero).ToString());
            bool boost = PlayerProfile.BoostWaits(hero);
            Show("Home/HeroLevel/Upgrade", PlayerProfile.CanUpgrade(hero) || boost);
            Pic("Home/HeroLevel/Upgrade", boost ? paidCell : arrowReady);

            // ---- the season badge
            int waiting = PlayerProfile.PassToClaim;
            bool gold = waiting > 0;
            Txt("Home/Season/Bar/Tier", "TIER " + PlayerProfile.PassTier);
            Bar("Home/Season/Bar/Fill", PlayerProfile.PassProgress01);
            Alert("Home/Season/Alert", gold ? waiting.ToString() : null);
            Pic("Home/Season", gold ? seasonGold : seasonFrame);
            Tint("Home/Season/Window/Rays", gold ? new Color(1f, 0.62f, 0.1f) : new Color(1f, 0.25f, 0.64f));
            Show("Home/Season/Band", !gold);
            Show("Home/Season/Bar", !gold);
            Show("Home/Season/Label", !gold);
            Show("Home/Season/Claim", gold);
            Alive("Home/Season", gold);

            int packs = PlayerProfile.Packs;
            // how many duels until the next one: "1/3" read as "you have 1 of 3 packs"
            int duels = PlayerProfile.PackEvery - PlayerProfile.PackProgress;
            Txt("Home/Pack/Label", packs > 0 ? "OPEN!" : duels == 1 ? "NEXT DUEL" : "IN " + duels + " DUELS");
            Tint("Home/Pack/Icon", packs > 0 ? Color.white : new Color(0.64f, 0.65f, 0.8f)); // not yours yet: in the shade, like a locked hero
            Alert("Home/Pack/Alert", packs > 0 ? packs.ToString() : null);
            Show("Home/Shop/Free", PlayerProfile.GiftReady);
            Alert("Home/Heroes/Alert", PlayerProfile.AnyUpgrade() || PlayerProfile.AnyUnlock() || PlayerProfile.AnyPick() ? "!" : null);
            // a power-up that waits for one tap is worth more than a red dot
            bool powerUp = PlayerProfile.AnyBoostWaits();
            Pic("Home/Heroes", powerUp ? paidCell : navyCell);
            Txt("Home/Heroes/Label", powerUp ? "POWER-UP!" : "HEROES");
            Alive("Home/Heroes", powerUp);

            // ---- daily wins
            int wins = PlayerProfile.DayWins;
            for (int i = 0; i < PlayerProfile.DailyWinSteps; i++)
            {
                string slot = "Home/Daily/D" + i;
                PlayerProfile.DailyWinReward(i, out var kind, out int amount);
                Pic(slot + "/Icon", Icon(kind));
                Txt(slot + "/Amount", kind == PassRewardKind.Pack ? "" : amount.ToString());
                Show(slot + "/Done", i < wins);
                Show(slot + "/Next", i == wins);
                Show(slot + "/Icon", i >= wins);
                Show(slot + "/Amount", i >= wins && kind != PassRewardKind.Pack);
                var box = T(slot);
                if (box) box.localScale = Vector3.one * (i == wins ? 1.22f : 1f); // the one you play for stands out
                if (box) ((RectTransform)box).anchoredPosition = new Vector2(((RectTransform)box).anchoredPosition.x, i == wins ? 10f : 0f); // upwards only: the bottom edge stays one line
                if (box && i == wins) box.SetAsLastSibling();
            }

            // ---- win streak
            int streak = PlayerRank.Streak;
            bool hot = streak >= PlayerRank.StreakShown;
            Show("Home/Streak", hot);
            var play = T("Home/Play/Label") as RectTransform;
            if (play) play.anchoredPosition = new Vector2(hot ? -52f : 0f, play.anchoredPosition.y); // the fire burns right of the word
            if (hot) Txt("Home/Streak/Number", streak.ToString());
            Txt("Modes/Panel/Arena/Name", ArenaName);
            PaintParty();
        }

        void PaintRoster(int hero)
        {
            for (int i = 0; i < Champions.Count; i++)
            {
                string card = Roster + "Card" + i;
                if (!T(card)) continue;
                int l = PlayerProfile.Level(i), c = PlayerProfile.Cards(i), need = PlayerProfile.CardCost(i, l);
                bool max = l >= PlayerProfile.MaxLevel, own = PlayerProfile.Owned(i);
                Show(card + "/Cards", own);
                Show(card + "/Power", own);
                Show(card + "/Lock", !own);
                Show(card + "/Price", !own);
                if (!own)
                {
                    Txt(card + "/Price/Amount", PlayerProfile.UnlockCost(i).ToString("N0"));
                    Pic(card + "/Price", PlayerProfile.CanUnlock(i) ? arrowReady : arrowMissing);
                }
                HeroPop.On(T(card), Skins.Dress(Skins.Worn(i)));
                HeroBackdrop.On(T(card + "/Art/Rays"), Skins.Worn(i));
                Tint(card + "/Pop/Face", own ? Color.white : new Color(0.64f, 0.65f, 0.8f)); // there, but in the shade
                Txt(card + "/Name", Champions.Get(i).displayName.ToUpperInvariant());
                Txt(card + "/Power/Number", PlayerProfile.Power(i).ToString());
                Txt(card + "/Cards/Count", max ? "MAX" : c + " / " + need);
                Bar(card + "/Cards/Fill", max ? 1f : c / (float)Mathf.Max(1, need));
                Show(card + "/Selected", i == hero);
                Show(card + "/Check", i == hero);
                bool boost = PlayerProfile.BoostWaits(i);
                Show(card + "/Upgrade", PlayerProfile.CanUpgrade(i) && !boost);
                Show(card + "/PowerUp", boost);
                Show(card + "/Saved", !own && c > 0);
                Txt(card + "/Saved/Number", c.ToString());
            }
        }

        void PaintHero(int hero)
        {
            var def = Champions.Get(hero);
            int level = PlayerProfile.Level(hero), cards = PlayerProfile.Cards(hero), cost = PlayerProfile.CardCost(hero, level);
            bool top = level >= PlayerProfile.MaxLevel;
            var mods = Boosts.Mods(def, PlayerProfile.LoadoutOf(hero)); // the numbers show what the picked boosts do
            float baseHp = def.health * mods.health, baseHit = def.damage * mods.damage;
            float now = PlayerProfile.StatScale(level), next = PlayerProfile.StatScale(level + 1);
            bool own = PlayerProfile.Owned(hero);
            Txt("Hero/Name", def.displayName.ToUpperInvariant());
            RarityFrame.On(T("Hero/Rarity"), hero);
            Txt("Hero/Trait", Traits[Mathf.Min((int)def.kind, Traits.Length - 1)]);
            Pic("Hero/Trait/Icon", def.specialIcon);
            var trait = T("Hero/Trait");
            if (trait) ((RectTransform)trait.Find("Icon")).anchoredPosition = new Vector2(trait.GetComponent<TMP_Text>().preferredWidth * -0.5f - 38f, 0f);
            Txt("Hero/Shot", def.shotHint);

            // ---- what matters most: power, stats, upgrade
            Txt("Hero/Power/Number", PlayerProfile.PowerAt(level) + (top ? "" : "<size=60%><color=#5CF07A>  +" + (PlayerProfile.PowerAt(level + 1) - PlayerProfile.PowerAt(level)) + "</color></size>"));
            Txt("Hero/Power/Level", !own ? (cards > 0 ? cards + (cards == 1 ? " CARD SAVED" : " CARDS SAVED") : "LOCKED") : top ? "MAX LEVEL" : "LEVEL " + level + " / " + PlayerProfile.MaxLevel);
            for (int i = 0; i < PlayerProfile.MaxLevel; i++)
            {
                Tint("Hero/Power/Pips/P" + i, i < level ? new Color(0.86f, 0.36f, 1f) : new Color(0.13f, 0.12f, 0.33f));
                Tint("Hero/Power/Pips/P" + i + "/Star", i < level ? Color.white : new Color(0.5f, 0.46f, 0.74f)); // a power-up at this level
            }
            float hp = Mathf.Round(baseHp * now), hpNext = Mathf.Round(baseHp * next);
            Stat(0, hp.ToString("0"), top ? null : (hpNext - hp).ToString("0"));
            Stat(1, (baseHit * now).ToString("0.#"), top ? null : (baseHit * (next - now)).ToString("0.#"));
            Stat(2, def.maxAmmo + mods.ammo + "<size=70%> x </size>" + (def.reloadTime * mods.reload).ToString("0.0#") + "s", null);

            bool enough = PlayerProfile.EnoughCards(hero), rich = PlayerProfile.Coins >= PlayerProfile.CoinCost(level);
            bool can = PlayerProfile.CanUpgrade(hero);
            if (!own)
            {
                // still locked: the same button unlocks it, for coins only
                rich = can = PlayerProfile.CanUnlock(hero);
            }
            Txt("Hero/Upgrade/Label", !own ? "UNLOCK" : top ? "MAX LEVEL" : "UPGRADE");
            Show("Hero/Upgrade/Cards", own && !top);
            Show("Hero/Upgrade/Coins", !own || !top);
            var price = T("Hero/Upgrade/Coins") as RectTransform;
            if (price) price.anchoredPosition = new Vector2(own ? 118f : 0f, price.anchoredPosition.y);
            Txt("Hero/Upgrade/Cards/Count", (enough ? "" : "<color=#FFB3A6>") + cards + "/" + cost);
            Txt("Hero/Upgrade/Coins/Count", (rich ? "" : "<color=#FFB3A6>") + (own ? PlayerProfile.CoinCost(level) : PlayerProfile.UnlockCost(hero)).ToString("N0"));
            // an upgrade that brings a power-up looks different from every other one, and says so before it can be paid
            int pick = PlayerProfile.StepToPick(hero);
            bool boost = PlayerProfile.BoostWaits(hero), soon = PlayerProfile.NextIsBoost(hero);
            Pic("Hero/Upgrade", boost && purpleButton != null ? purpleButton : can ? upgradeReady : upgradeMissing);
            Show("Hero/Upgrade/Shine", can || boost);
            Show("Hero/Upgrade/New", boost || soon);
            Txt("Hero/Upgrade/New/Label", pick >= 0 ? "PICK YOUR POWER-UP!" : boost ? "BRINGS A POWER-UP!" : "NEXT ONE: POWER-UP");
            Paint("Hero/Upgrade/New", boost ? new Color(1f, 0.86f, 0.28f) : new Color(0.18f, 0.2f, 0.46f), boost ? new Color(1f, 0.6f, 0.1f) : new Color(0.1f, 0.12f, 0.32f));
            Alive("Hero/Upgrade", boost);
            if (pick >= 0)
            {
                Txt("Hero/Upgrade/Label", "PICK ONE");
                Show("Hero/Upgrade/Cards", false);
                Show("Hero/Upgrade/Coins", false);
            }
            var word = T("Hero/Upgrade/Label") as RectTransform;
            if (word) word.anchoredPosition = new Vector2(0f, pick >= 0 ? 4f : boost || soon ? 27f : 36f);
            bool mine = hero == Selected;
            Txt("Hero/Select/Label", !own ? "LOCKED" : mine ? "SELECTED" : "SELECT");
            Pic("Hero/Select", own ? seasonGold : upgradeMissing);
            Tint("Hero/Select", mine ? new Color(0.72f, 0.78f, 0.9f) : Color.white);

            // ---- boosts: small badges, a tap tells more
            for (int i = 0; i < Boosts.Steps; i++) BoostBadge("Hero/Boosts/B" + i, i, def, hero);
            if (T("Boost") && T("Boost").gameObject.activeSelf) PaintBoost();
            int skins = Skins.Of(hero).Length;
            Show("Hero/Skins/Count", skins > 0);
            Txt("Hero/Skins/Count/Label", skins.ToString());
            Alert("Hero/Box/Alert", PlayerProfile.BoxNews(hero) ? "!" : null);
            if (T("Box") && T("Box").gameObject.activeSelf) PaintBox();
        }

        Sprite BoostIcon(BoostOption option)
        {
            int i = Array.IndexOf(Boosts.Icons, option.icon);
            return i >= 0 && i < boostIcons.Length ? boostIcons[i] : null;
        }

        /// <summary>One step: locked (the power it takes), open with nothing picked (a red dot), or the picture of what was picked.</summary>
        void BoostBadge(string path, int step, ChampionDef def, int hero)
        {
            bool open = PlayerProfile.StepOpen(hero, step);
            int option = PlayerProfile.LoadoutOf(hero).Option(step);
            Show(path + "/On", option > 0);
            Show(path + "/Need", !open);
            Show(path + "/Alert", open && option == 0 && PlayerProfile.Owned(hero));
            Txt(path + "/Need/Number", PlayerProfile.PowerAt(Boosts.Levels[step]).ToString());
            Pic(path + "/Icon", BoostIcon(Boosts.Of(def, step)[Mathf.Max(0, option - 1)]));
            Tint(path + "/Icon", option > 0 ? Color.white : new Color(0.5f, 0.55f, 0.72f, 0.8f));
        }

        void PaintBoost()
        {
            var def = Champions.Get(_viewed);
            for (int i = 0; i < Boosts.Steps; i++)
            {
                BoostBadge("Boost/Panel/B" + i, i, def, _viewed);
                Show("Boost/Panel/B" + i + "/Focus", i == _boost);
            }
            Txt("Boost/Panel/Title", def.displayName.ToUpperInvariant());
            var options = Boosts.Of(def, _boost);
            int picked = PlayerProfile.LoadoutOf(_viewed).Option(_boost);
            bool open = PlayerProfile.StepOpen(_viewed, _boost), own = PlayerProfile.Owned(_viewed);
            for (int i = 0; i < 2; i++)
            {
                string card = "Boost/Panel/O" + i;
                Show(card, i < options.Length);
                var box = T(card) as RectTransform;
                if (!box || i >= options.Length) continue;
                box.anchoredPosition = new Vector2(options.Length == 1 ? 0f : i == 0 ? -232f : 232f, box.anchoredPosition.y);
                PaintOption(card, options[i], picked == i + 1, open && own);
            }
            Show("Boost/Panel/State/Lock", !open);
            Txt("Boost/Panel/State/Label", !open ? "OPENS AT <color=#D98BFF>POWER " + PlayerProfile.PowerAt(Boosts.Levels[_boost]) + "</color>"
                : options.Length == 1 ? "<color=#5CF07A>UNLOCKED</color>" : picked == 0 ? "<color=#FFD63A>PICK ONE</color>" : "TAP THE OTHER ONE TO SWITCH");
        }

        /// <summary>One card of a choice: picture, name, what it does. 'option' null = only the card itself.</summary>
        void PaintOption(string card, BoostOption option, bool on, bool bright)
        {
            Show(card + "/Glow", on);
            Show(card + "/Check", on);
            Tint(card + "/Plate", on ? new Color(0.27f, 0.5f, 1f) : new Color(0.11f, 0.18f, 0.46f));
            if (option == null) return;
            Pic(card + "/Icon", BoostIcon(option));
            Tint(card + "/Icon", bright ? Color.white : new Color(0.62f, 0.66f, 0.82f));
            Txt(card + "/Name", option.name);
            Txt(card + "/Body", option.text);
        }

        void Stat(int row, string value, string gain)
        {
            Txt("Hero/Power/S" + row + "/Value", value + (string.IsNullOrEmpty(gain) || gain == "0" ? "" : "<size=80%><color=#5CF07A> +" + gain + "</color></size>"));
        }
    }
}
