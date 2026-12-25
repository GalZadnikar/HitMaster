using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DawnOfPlay.HitMaster
{
    /// <summary>
    /// The test panel: a small DEBUG button on the home screen and in a match opens a sheet with tabs (tutorial, player, money,
    /// heroes, friends, progress, match, system). It is there in the editor, in development builds and in the test APK
    /// (HitMaster > Build Android Test APK); other builds only have it when HitMaster > Debug Button In All Builds is ticked.
    /// Its look is built by HitMaster > Build Debug Menu. What is on the tabs is written in DebugMenu.Tabs.cs: one line per button.
    /// </summary>
    public partial class DebugMenu : UiView
    {
        [Tooltip("Also in builds that are not development builds. Untick before the game goes to a store.")]
        public bool inAllBuilds;
        public LobbyMenu lobby;
        public MetaMenu menu;
        public MatchManager match;
        [Tooltip("Button pictures by colour: blue, green, red, yellow, purple, gray.")]
        public Sprite[] looks = new Sprite[0];

        const string Content = "Panel/Safe/Page/Sheet/View/Content";
        enum Look { Blue, Green, Red, Yellow, Purple, Gray }

        /// <summary>One button on a tab.</summary>
        class Knob
        {
            public Func<string> text;
            public Func<Look> look;
            public Action act;
            /// <summary>Asks once more before it does it.</summary>
            public bool ask;
        }

        class Made
        {
            public Knob knob;
            public Image image;
            public TMP_Text label;
            public float sureUntil;
        }

        readonly List<Made> _knobs = new List<Made>();
        readonly List<(TMP_Text label, Func<string> text)> _notes = new List<(TMP_Text, Func<string>)>();
        RectTransform _content, _open;
        ScrollRect _scroll;
        int _tab = -1;
        float _y, _look, _saidUntil;
        bool _hidden;

        bool IsOpen => _content != null && _content.gameObject.activeInHierarchy;
        bool Cheating => _cantDie || _endless || _still;

        /// <summary>Built with HitMaster > Build Android Test APK: always has the button.</summary>
#if HITMASTER_TEST
        const string Kind = ", test build";
        static bool TestBuild => true;
#else
        const string Kind = "";
        static bool TestBuild => false;
#endif

        static int _here = -1;
        /// <summary>This build has the panel. Everything that is only for testing asks here first.</summary>
        public static bool Here
        {
            get
            {
                if (Application.isEditor || Debug.isDebugBuild || TestBuild) return true;
                if (_here < 0)
                {
                    var panel = FindFirstObjectByType<DebugMenu>(FindObjectsInactive.Include);
                    _here = panel != null && panel.inAllBuilds ? 1 : 0;
                }
                return _here == 1;
            }
        }

        void Awake()
        {
            if (inAllBuilds) _here = 1;
            if (!Here) { Destroy(gameObject); return; }
            if (menu == null) menu = FindFirstObjectByType<MetaMenu>(FindObjectsInactive.Include); // the menu was built anew since
            _content = R(Content);
            _open = R("Safe/Open");
            _scroll = T("Panel/Safe/Page/Sheet/View").GetComponent<ScrollRect>();
            On("Safe/Open", Open);
            On("Panel/Dim", Close);
            On("Panel/Safe/Page/Sheet/Close", Close);
            for (int i = 0; i < Tabs.Length; i++)
            {
                int tab = i;
                On("Panel/Safe/Page/Sheet/Tabs/T" + i, () => Go(tab));
                Txt("Panel/Safe/Page/Sheet/Tabs/T" + i + "/Label", Tabs[i]);
            }
            foreach (string template in new[] { "/Head", "/Note", "/Knob" }) Show(Content + template, false);
            Show("Panel", false);
            Show("Safe/Open", false);
        }

        void OnEnable()
        {
            // touches on the button or the open panel never move or throw
            if (_open == null) return;
            TwinStickInput.Blockers.Add(_open);
            TwinStickInput.Blockers.Add(R("Panel/Dim"));
        }

        void OnDisable()
        {
            TwinStickInput.Blockers.Remove(_open);
            TwinStickInput.Blockers.Remove(R("Panel/Dim"));
        }

        void On(string path, Action action)
        {
            var t = T(path);
            if (t && t.TryGetComponent<Button>(out var b)) b.onClick.AddListener(() => action());
        }

        // ------------------------------------------------------------------ open and close

        void Open()
        {
            Show("Panel", true);
            Show("Safe/Open", false);
            Go(Tutorial.Running ? 0 : match.InMatch ? MatchPage : Mathf.Max(0, _tab));
        }

        void Close()
        {
            Show("Panel", false);
            TwinStickInput.IgnoreNewTouches(0.25f);
        }

        void Go(int tab)
        {
            _tab = tab;
            for (int i = 0; i < Tabs.Length; i++)
                Pic("Panel/Safe/Page/Sheet/Tabs/T" + i, looks[(int)(i == tab ? Look.Yellow : Look.Blue)]);
            Build();
            _content.anchoredPosition = Vector2.zero;
        }

        void Update()
        {
            CountFrames();
            KeepCheats();
            float speed = IsOpen && match.InMatch && !NetGame.Online ? 0f : _speed;   // the fight waits while you look for a button
            if (GameFeel.Instance != null) GameFeel.Instance.speed = NetGame.Online ? 1f : speed;

            if (Time.unscaledTime < _look) return;
            _look = Time.unscaledTime + 0.15f;
            if (IsOpen)
            {
                if (Time.unscaledTime > _saidUntil) Txt("Panel/Safe/Page/Sheet/Said", Wallet());
                Paint();
                return;
            }
            bool arena = match.InMatch && match.Mode == MatchMode.Brawl;
            bool fight = Tutorial.Running || arena || (match.InMatch && match.MatchLive);
            bool on = !_hidden && !(arena && BrawlMatch.Now != null && BrawlMatch.Now.CardsOpen) && (fight || (menu != null && menu.AtHome && lobby.root.activeInHierarchy));
            Show("Safe/Open", on);
            if (!on) return;
            // home: under the buttons on the left. In a match, and in a fight of the Arena mode: across from the chat button. At the base of the Arena mode its keys are on the right, and the tokens lie further down
            bool atBase = arena && BrawlMatch.Now != null && BrawlMatch.Now.AtBase;
            _open.anchorMin = _open.anchorMax = new Vector2(fight && !atBase ? 1f : 0f, 0.5f);
            _open.anchoredPosition = atBase ? new Vector2(66f, 170f) : fight ? new Vector2(-66f, -150f) : new Vector2(70f, 76f);
            Txt("Safe/Open/Label", _fps ? _frames + " FPS\n<size=70%>worst " + _slowest.ToString("0") + " ms</size>" : Cheating ? "CHEATS" : "DEBUG");
        }

        static string Wallet() => PlayerProfile.Coins.ToString("N0") + " coins   ·   " + PlayerProfile.Gems.ToString("N0") + " gems   ·   "
            + PlayerProfile.Packs + " packs   ·   " + PlayerRank.Trophies.ToString("N0") + " trophies";

        /// <summary>What just happened, for a moment in the place of the wallet.</summary>
        void Said(string text)
        {
            Txt("Panel/Safe/Page/Sheet/Said", "<color=#FFD63A>" + text + "</color>");
            _saidUntil = Time.unscaledTime + 1.6f;
        }

        // ------------------------------------------------------------------ making a tab

        void Build()
        {
            for (int i = _content.childCount - 1; i >= 0; i--)
            {
                var child = _content.GetChild(i);
                if (child.name[0] == '+') { child.gameObject.SetActive(false); Destroy(child.gameObject); }
            }
            _knobs.Clear();
            _notes.Clear();
            _y = 0f;
            Fill(_tab);
            _content.sizeDelta = new Vector2(_content.sizeDelta.x, _y + 30f);
            Paint();
        }

        RectTransform Copy(string template, float x, float w, float h)
        {
            var from = R(Content + "/" + template);
            var r = Instantiate(from, _content);
            r.name = "+" + template;
            r.gameObject.SetActive(true);
            r.anchoredPosition = new Vector2(x + w * 0.5f, -_y - h * 0.5f);
            r.sizeDelta = new Vector2(w, h);
            return r;
        }

        float Width => _content.rect.width;

        void Head(string text)
        {
            _y += _y > 0f ? 22f : 4f;
            Copy("Head", 0f, Width, 46f).GetComponent<TMP_Text>().text = text;
            _y += 54f;
        }

        void Note(Func<string> text, int lines = 1)
        {
            float h = 40f * lines;
            _notes.Add((Copy("Note", 0f, Width, h).GetComponent<TMP_Text>(), text));
            _y += h + 10f;
        }

        void Row(params Knob[] knobs) => Row(0f, knobs.Length, 0, knobs);

        /// <summary>As many rows as needed, 'perRow' next to each other.</summary>
        void Rows(int perRow, List<Knob> knobs)
        {
            for (int i = 0; i < knobs.Count; i += perRow) Row(0f, perRow, i, knobs);
        }

        /// <summary>One row with room for 'perRow' buttons, from the list beginning at 'first'. 'left' = free space before it.</summary>
        void Row(float left, int perRow, int first, IList<Knob> knobs)
        {
            const float gap = 12f, h = 96f;
            float w = (Width - left - gap * (perRow - 1)) / perRow;
            for (int i = 0; i < perRow && first + i < knobs.Count; i++)
            {
                var r = Copy("Knob", left + i * (w + gap), w, h);
                var made = new Made { knob = knobs[first + i], image = r.GetComponent<Image>(), label = r.Find("Label").GetComponent<TMP_Text>() };
                r.GetComponent<Button>().onClick.AddListener(() => Press(made));
                _knobs.Add(made);
            }
            _y += h + gap;
        }

        static Knob B(string text, Action act, Look look = Look.Blue, bool ask = false) => new Knob { text = () => text, look = () => look, act = act, ask = ask };
        static Knob B(Func<string> text, Action act, Look look = Look.Blue) => new Knob { text = text, look = () => look, act = act };
        /// <summary>A switch: green while it is on.</summary>
        static Knob Switch(string text, Func<bool> on, Action<bool> set) =>
            new Knob { text = () => text + (text.Length > 0 ? ": " : "") + (on() ? "ON" : "OFF"), look = () => on() ? Look.Green : Look.Gray, act = () => set(!on()) };
        /// <summary>One of several: yellow when it is the chosen one.</summary>
        static Knob Choice(string text, Func<bool> chosen, Action act) => new Knob { text = () => text, look = () => chosen() ? Look.Yellow : Look.Blue, act = act };

        void Press(Made made)
        {
            if (made.knob.ask && Time.unscaledTime > made.sureUntil)
            {
                made.sureUntil = Time.unscaledTime + 2.5f;
                Paint();
                return;
            }
            made.sureUntil = 0f;
            made.knob.act();
            Haptics.Play(HapticKind.Light);
            if (IsOpen) Paint();
        }

        void Paint()
        {
            foreach (var made in _knobs)
            {
                bool sure = Time.unscaledTime < made.sureUntil;
                made.label.text = sure ? "SURE?" : made.knob.text();
                var sprite = looks[(int)(sure ? Look.Red : made.knob.look())];
                if (made.image.sprite != sprite) made.image.sprite = sprite;
            }
            foreach (var note in _notes) note.label.text = note.text();
        }
    }
}
