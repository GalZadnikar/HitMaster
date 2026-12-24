using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace DawnOfPlay.HitMaster
{
    /// <summary>
    /// The first thing players see: evening on the Breakwater beach, the heroes run at the camera, and behind them Bombo
    /// rides a giant bomb with a burning fuse. When everything is loaded the bomb goes off and the main menu is there.
    /// It sits in the small Opening scene, loads the game behind itself and shows every hero, page, shot and effect once out of
    /// sight (WarmUp), so neither the first look at a hero nor the first throw stutters.
    /// Built by HitMaster > Build Opening Scene; its parts are found by name.
    /// </summary>
    public class OpeningScreen : UiView
    {
        public string gameScene = "Breakwater";
        [Tooltip("Shown at least this long, so there is something to see on fast phones.")]
        public float minimumSeconds = 3f;
        [Tooltip("Seconds of one hop of the giant bomb, how high it goes and how far it tips over. Small and slow: the heroes are the show.")]
        public float hopTime = 1.3f, hopHeight = 16f, hopTilt = 1.5f;
        public CanvasGroup group;
        public string[] tips =
        {
            "Throw where they are going, not where they are",
            "Tap to throw fast, drag to aim yourself",
            "Break the boxes for boosters",
            "Knocked out? Come back as another hero",
            "Three wins in a row set you on fire",
        };

        const float Designed = 1920f, SceneWidth = 1560f;
        float _time, _shown, _goal = 0.05f;
        RectTransform _scene, _bomb, _logo;
        readonly RectTransform[] _clouds = new RectTransform[4];
        Vector2 _bombRest;

        /// <summary>The picture still hides everything behind it. A new player's first screen waits for that.</summary>
        public static bool Covering { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Fresh() => Covering = false;

        void Awake() => Covering = true;
        void OnDestroy() => Covering = false;

        IEnumerator Start()
        {
            DontDestroyOnLoad(gameObject);
            _scene = R("Scene");
            _bomb = R("Scene/Rider");
            _bombRest = _bomb.anchoredPosition;
            _logo = R("Front/Logo");
            for (int i = 0; i < _clouds.Length; i++) _clouds[i] = R("Scene/Cloud" + i);
            Txt("Front/Tip", tips.Length > 0 ? tips[Random.Range(0, tips.Length)] : "");
            Paint();
            yield return null;

            var load = SceneManager.LoadSceneAsync(gameScene);
            while (load != null && !load.isDone)
            {
                _goal = 0.05f + 0.65f * Mathf.Clamp01(load.progress / 0.9f);
                Paint();
                yield return null;
            }

            // every hero once, behind this screen
            var match = FindFirstObjectByType<MatchManager>();
            yield return null;
            for (int i = 0; match != null && i < Champions.Count; i++)
            {
                if (!Champions.Visible(i)) continue;
                match.player.SetChampion(i);
                _goal = 0.7f + 0.16f * (i + 1) / Champions.Count;
                for (int frame = 0; frame < 3; frame++)
                {
                    Paint();
                    yield return null;
                }
            }
            if (match != null) match.player.SetChampion(Skins.Mine);
            // the pages of the menu, and everything a fight brings: shots, hits, traps
            var menu = FindFirstObjectByType<MetaMenu>();
            if (menu != null && menu.AtHome)
            {
                var pages = menu.EveryPage();
                while (pages.MoveNext())
                {
                    Paint();
                    yield return null;
                }
            }
            var warm = WarmUp.Run(match, transform, part => _goal = 0.86f + 0.14f * part);
            while (warm.MoveNext())
            {
                Paint();
                yield return null;
            }
            _goal = 1f;
            while (_shown < 0.999f)
            {
                Paint();
                yield return null;
            }

            // boom: the bomb swells, everything turns white, and the white clears over the menu
            var flash = T("Flash").GetComponent<Graphic>();
            for (float t = 0f; t < 1f; t += Step / 0.3f)
            {
                Paint();
                _bomb.localScale = Vector3.one * (1f + 0.55f * t * t);
                flash.color = new Color(1f, 0.96f, 0.86f, Mathf.Clamp01((t - 0.35f) / 0.6f));
                yield return null;
            }
            flash.color = new Color(1f, 0.96f, 0.86f, 1f);
            yield return null;
            Show("Scene", false);
            Show("Front", false);
            Covering = false;
            for (float t = 0f; t < 1f; t += Step / 0.4f)
            {
                if (group != null)
                {
                    group.alpha = 1f - t * t;
                    group.blocksRaycasts = false;
                }
                yield return null;
            }
            Destroy(gameObject);
        }

        /// <summary>Loading can hold a frame for long; the animation goes on where it was instead of jumping.</summary>
        static float Step => Mathf.Min(Time.unscaledDeltaTime, 0.05f);

        void Paint()
        {
            _time += Step;
            var screen = ((RectTransform)transform).rect;
            // the picture stands on the bottom edge; taller phones see more sky, tablets see it smaller and wider
            float k = Mathf.Max(Mathf.Min(1f, screen.height / Designed), screen.width / SceneWidth);
            float closer = 1f + 0.05f * Mathf.SmoothStep(0f, 1f, _shown);
            // the bomb rolls along with gentle hops
            float hop = Mathf.Repeat(_time / hopTime, 1f), up = 4f * hop * (1f - hop), thud = Mathf.Exp(-hop * 7f);
            _scene.localScale = Vector3.one * (k * closer);
            _scene.anchoredPosition = Vector2.zero;
            _bomb.anchoredPosition = _bombRest + Vector2.up * (hopHeight * up);
            _bomb.localRotation = Quaternion.Euler(0f, 0f, hopTilt * Mathf.Sin(_time * Mathf.PI / hopTime));
            _bomb.localScale = new Vector3(1f + 0.018f * thud, 1f - 0.02f * thud, 1f);
            for (int i = 0; i < _clouds.Length; i++)
            {
                if (_clouds[i] == null) continue;
                var p = _clouds[i].anchoredPosition;
                p.x += Step * (10f + 5f * i);
                if (p.x > 1050f) p.x -= 2100f;
                _clouds[i].anchoredPosition = p;
            }
            float extra = Mathf.Max(0f, screen.height - Designed), size = Mathf.Min(1f, screen.height / Designed);
            _logo.anchoredPosition = new Vector2(0f, -250f * size - extra * 0.3f);
            _logo.localScale = Vector3.one * (size * Mathf.Max(0.01f, Pop((_time - 0.1f) / 0.45f)) * (1f + 0.012f * Mathf.Sin(_time * 2.4f)));

            // never faster than the minimum time, never backwards
            _shown = Mathf.Max(_shown, Mathf.MoveTowards(_shown, Mathf.Min(_goal, 0.04f + _time / Mathf.Max(0.1f, minimumSeconds)), Step * 1.6f));
            Bar("Front/Bar/Fill", _shown);
            Txt("Front/Bar/Count", Mathf.RoundToInt(_shown * 100f) + "%");
        }
    }
}
