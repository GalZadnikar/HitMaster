using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace DawnOfPlay.HitMaster
{
    /// <summary>
    /// Poison gas in every match (the user's wish, 25 Dec 2026: no match should last too long). A duel, a crew battle or an event duel
    /// that is not decided 'After' seconds after FIGHT! gets the gas of the Arena mode (BrawlGas): it closes in from all sides and
    /// pushes everybody to the shore. Here it comes much later and closes more slowly than there, because people come back after a
    /// K.O.. In the end nothing is free, so the longest match is decided about two minutes after FIGHT!. Whoever comes back lands in
    /// the part that is still free.
    /// It depends on nothing but the time since FIGHT! and the kind of match, so both phones of a match with friends see the same; each
    /// phone only hurts the fighters it plays itself and tells the other one, like fire on the ground.
    /// In the event arena, up in space, it is a storm of light instead of green clouds. The rule is the same one.
    /// The MatchManager owns one and calls it. The look and the edge of the gas are BrawlGas, its pictures are on GameFeel.
    /// </summary>
    public class MatchGas
    {
        /// <summary>
        /// Seconds after FIGHT! until it comes, and from then on until only a small place at the shore is left. A duel is decided sooner than a
        /// crew battle, so there it comes earlier (the user's wish, 26 Dec 2026), and closes more slowly: with 20 seconds the gas
        /// decided up to 18% of the duels, with 30 it is 3 to 9% (24000 duels of bots for each setting).
        /// </summary>
        const float DuelAfter = 60f, DuelClosing = 30f, CrewAfter = 90f, CrewClosing = 20f;
        public float After => _match.Teams ? CrewAfter : DuelAfter;
        public float Closing => _match.Teams ? CrewClosing : DuelClosing;
        /// <summary>How long before it comes the line on top counts down.</summary>
        public const float Warn = 8f;
        /// <summary>How much of his health a hero in it loses every second, in percent: at first, and how much more with every second that goes by.</summary>
        public const float Hurts = 6f, HurtsMore = 0.8f;
        const float Step = 0.5f, LineY = -238f;

        readonly MatchManager _match;
        BrawlGas _gas;
        float _time, _hurtAt;
        bool _on;
        TMP_Text _line;
        CanvasGroup _edge;
        Color _edgeInk;
        static readonly Color StormLight = new Color(0.72f, 0.2f, 1f);
        readonly List<Fighter> _inIt = new List<Fighter>();

        public MatchGas(MatchManager match) { _match = match; }

        /// <summary>The event arena floats in space: no green clouds there, but a storm.</summary>
        public static bool Storm => Arena.Instance != null && Arena.Instance.Warps;
        /// <summary>The colour of its words and numbers.</summary>
        public static Color Ink => Storm ? GameFeel.StormColor : GameFeel.PoisonColor;

        /// <summary>Seconds since FIGHT! of the match that runs.</summary>
        public float Seconds => _time;
        /// <summary>It is there.</summary>
        public bool Out => _gas != null;

        /// <summary>FIGHT!: the clock starts.</summary>
        public void Begin()
        {
            Clear();
            _time = 0f;
            _on = true;
        }

        /// <summary>The match is decided: it blows away.</summary>
        public void End()
        {
            _on = false;
            if (_gas != null) _gas.Leave();
            _gas = null;
            Show(null);
        }

        /// <summary>Nothing of it is left (back to the menu, or a new match).</summary>
        public void Clear()
        {
            _on = false;
            if (_gas != null) Object.Destroy(_gas.gameObject);
            _gas = null;
            Show(null);
            if (_edge != null) _edge.alpha = 0f;
        }

        /// <summary>For tests: the gas comes in so many seconds.</summary>
        public void Hurry(float secondsLeft) { if (_on && _gas == null) _time = Mathf.Max(_time, After - secondsLeft); }

        public void Tick(float dt)
        {
            if (_edge != null && (!_on || _gas == null) && _edge.alpha > 0f) _edge.alpha = Mathf.MoveTowards(_edge.alpha, 0f, dt * 4f);
            if (!_on || dt <= 0f) return;
            _time += dt;
            float left = After - _time;
            if (left > Warn) return;
            if (left > 0f)
            {
                Show((Storm ? "SPACE STORM IN " : "POISON GAS IN ") + Mathf.CeilToInt(left));
                float beat = Mathf.Repeat(left, 1f);
                _line.rectTransform.localScale = Vector3.one * (1f + 0.22f * beat * beat);
                return;
            }
            var arena = Arena.Instance;
            var feel = GameFeel.Instance;
            if (arena == null) return;
            if (_gas == null)
            {
                _gas = feel == null ? BrawlGas.Over(arena, null, null, null, After, Closing)
                    : Storm && feel.stormGround != null ? BrawlGas.Over(arena, feel.stormGround, feel.stormAbove, feel.stormClouds, After, Closing)
                    : BrawlGas.Over(arena, feel.gasGround, feel.gasAbove, feel.gasClouds, After, Closing);
                _hurtAt = _time + 1f;
                _match.Say(Storm ? "SPACE STORM!" : "POISON GAS!", Ink, 1.6f, Storm ? "GET TO THE MIDDLE!" : "GET TO THE SHORE!");
                Haptics.Play(HapticKind.Medium);
            }
            _gas.Close(_time);
            Show(Storm ? "STAY OUT OF THE STORM!" : "STAY OUT OF THE GAS!");
            _line.rectTransform.localScale = Vector3.one * (1f + 0.05f * Mathf.Sin(Time.unscaledTime * 5f));

            var me = _match.player;
            bool inside = me != null && me.IsAlive && _gas.Hits(me.transform.position);
            if (inside && (_edge == null || _edgeInk != Ink))
            {
                if (_edge != null) Object.Destroy(_edge.gameObject);
                _edgeInk = Ink;
                _edge = PoisonEdge.On(_match.hudRoot.transform, Storm ? StormLight : PoisonEdge.Green);
            }
            if (_edge != null) _edge.alpha = Mathf.MoveTowards(_edge.alpha, inside ? 0.72f + 0.28f * Mathf.Sin(Time.unscaledTime * 7f) : 0f, dt * 4f);

            if (_time < _hurtAt) return;
            _hurtAt = _time + Step;
            float amount = (Hurts + HurtsMore * (_time - After)) * Step;
            // whoever has less left falls first: two who fall in the same moment must not be decided by their place in a list
            _inIt.Clear();
            foreach (var f in Fighter.All)
                if (f != null && f.isActiveAndEnabled && f.IsAlive && !f.isRemote && _gas.Hits(f.transform.position)) _inIt.Add(f);
            _inIt.Sort((a, b) => (a.Health / a.maxHealth).CompareTo(b.Health / b.maxHealth));
            foreach (var f in _inIt)
            {
                if (!_match.MatchLive) break;
                // everybody loses the same share, however much health he has
                float now = amount * f.maxHealth * 0.01f;
                if (!f.TryBurn(now, 0.1f, null)) continue;
                if (feel != null) feel.PlayPoison(f, now);
                if (NetGame.Online) NetGame.Session.OnLocalHit(null, 0, f, now, Vector3.zero, f.Health, true);
            }
        }

        /// <summary>The line under the score, null = none.</summary>
        void Show(string text)
        {
            if (text == null)
            {
                if (_line != null && _line.gameObject.activeSelf) _line.gameObject.SetActive(false);
                return;
            }
            if (_line == null)
            {
                if (_match.notice == null) return;
                _line = Object.Instantiate(_match.notice, _match.hudRoot.transform);
                _line.name = "Gas";
                var r = _line.rectTransform;
                r.anchorMin = r.anchorMax = new Vector2(0.5f, 1f);
                r.pivot = new Vector2(0.5f, 0.5f);
                r.anchoredPosition = new Vector2(0f, LineY);
                r.sizeDelta = new Vector2(900f, 60f);
                _line.enableAutoSizing = false;
                _line.fontSize = 40f;
                _line.raycastTarget = false;
            }
            if (!_line.gameObject.activeSelf) _line.gameObject.SetActive(true);
            if (_line.text == text) return;
            _line.text = text;
            _line.color = Ink;
        }
    }

    /// <summary>Green light along the edge of the screen, for as long as the player stands in poison gas. (Violet in the storm of the event arena.)</summary>
    public static class PoisonEdge
    {
        public static readonly Color Green = new Color(0.4f, 0.95f, 0.12f);

        /// <summary>Builds it behind everything else in 'parent' (which fills the screen). It shows as far as its alpha says.</summary>
        public static CanvasGroup On(Transform parent, Color light)
        {
            var box = Part(parent, "Poison", new Vector2(0.5f, 0.5f));
            box.anchorMin = Vector2.zero;
            box.anchorMax = Vector2.one;
            box.offsetMin = box.offsetMax = Vector2.zero;
            box.SetAsFirstSibling();
            var group = box.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;
            group.alpha = 0f;
            for (int i = 0; i < 4; i++)
            {
                // a plate fades towards its lower edge: each is turned so that this edge looks to the middle
                bool side = i > 1;
                var r = Part(box, "Edge", i == 0 ? new Vector2(0.5f, 1f) : i == 1 ? new Vector2(0.5f, 0f) : new Vector2(i == 2 ? 0f : 1f, 0.5f));
                r.sizeDelta = new Vector2(3000f, side ? 210f : 330f);
                r.pivot = new Vector2(0.5f, 1f);
                r.anchoredPosition = Vector2.zero;
                r.localRotation = Quaternion.Euler(0f, 0f, i == 0 ? 0f : i == 1 ? 180f : i == 2 ? 90f : -90f);
                var edge = r.gameObject.AddComponent<UiShape>();
                edge.color = new Color(light.r, light.g, light.b, 0.9f);
                edge.bottom = new Color(light.r, light.g, light.b, 0f);
                edge.outline = 0f;
                edge.raycastTarget = false;
            }
            return group;
        }

        static RectTransform Part(Transform parent, string name, Vector2 anchor)
        {
            var r = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            r.gameObject.layer = parent.gameObject.layer;
            r.SetParent(parent, false);
            r.anchorMin = r.anchorMax = anchor;
            return r;
        }
    }
}
