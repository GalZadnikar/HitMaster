using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DawnOfPlay.HitMaster
{
    // Arena mode: the loading screen with all four teams, the result, and the way out.
    public partial class BrawlUi
    {
        RectTransform _loading, _result, _leave;
        CanvasGroup _loadingGroup;
        TMP_Text _leaveLine;
        class Bar { public RectTransform fill; public float speed, shown; }
        readonly List<Bar> _bars = new List<Bar>();
        bool _isLoading;
        Image _menu;

        void MakePages()
        {
            // the small way out, beside the bar with the rounds
            _menu = Key(_safe, "Menu", K.round, 84f, 84f, 486f, -246f, null, 0f, AskToLeave, Top);
            _menu.color = new Color(0.16f, 0.3f, 0.72f);
            Art(_menu.transform, "Cross", K.close, 40f, 40f, 0f, 0f, Color.white);
            TwinStickInput.Blockers.Add(_menu.rectTransform);

            // ---- leaving
            _leave = Stretch(Box(_root, "Leave", 0f, 0f, 0f, 0f));
            var dim = Art(_leave, "Dim", null, 4000f, 4000f, 0f, 0f, new Color(Deep.r, Deep.g, Deep.b, 0.8f));
            dim.raycastTarget = true;
            Art(_leave, "Window", K.plate, 860f, 520f, 0f, 0f, _m.teams[0].color);
            Art(_leave, "Inner", K.plate, 848f, 508f, 0f, 0f, Navy);
            Letters(_leave, "LEAVE THE ARENA?", 66f, 0f, 160f, 780f, Color.white, null, 0f, 40f);
            _leaveLine = Letters(_leave, "", 36f, 0f, 50f, 740f, Soft, null, 100f, 26f);
            Key(_leave, "Stay", K.skin.green, 370f, 140f, -200f, -130f, "STAY", 56f, () => _leave.gameObject.SetActive(false));
            Key(_leave, "Go", K.red, 370f, 140f, 200f, -130f, "LEAVE", 56f, () => _m.Leave());
            _leave.gameObject.SetActive(false);

            // ---- loading
            _loading = Stretch(Box(_root, "Loading", 0f, 0f, 0f, 0f));
            _loadingGroup = _loading.gameObject.AddComponent<CanvasGroup>();
            var back = Art(_loading, "Back", null, 4000f, 4000f, 0f, 0f, Deep);
            back.raycastTarget = true;
            Art(_loading, "Rays", K.ray, 3000f, 3000f, 0f, 0f, new Color(0.2f, 0.35f, 0.9f, 0.18f));
            Letters(_loading, "ARENA", 150f, 0f, 740f, 1000f, Gold);
            Letters(_loading, "FOUR TEAMS  \u00b7  THE LAST ONE STANDING WINS", 38f, 0f, 640f, 1000f, Soft, null, 0f, 24f);
            for (int t = 0; t < 4; t++)
            {
                var team = _m.teams[t];
                float y = 450f - t * 300f;
                var row = Box(_loading, team.name, 1000f, 272f, 0f, y);
                Art(row, "Edge", K.plate, 1000f, 272f, 0f, 0f, team.color);
                Art(row, "Inner", K.plate, 986f, 258f, 0f, 0f, Color.Lerp(Navy, team.color, 0.16f));
                Letters(row, team.Yours ? "YOUR TEAM" : team.name, 40f, 0f, 92f, 400f, Color.Lerp(team.color, Color.white, 0.35f));
                for (int s = 0; s < 2; s++)
                {
                    var h = team.heroes[s];
                    float x = s == 0 ? -350f : 350f;
                    Face(row, 206f, x, 4f, Color.Lerp(team.color, Color.white, 0.4f)).Show(Skins.Dress(h.look));
                    float inner = s == 0 ? -118f : 118f;
                    Letters(row, h.you ? "YOU" : h.name, 38f, inner, 30f, 230f, h.you ? Gold : Color.white, null, 0f, 20f);
                    Letters(row, h.Def.displayName.ToUpperInvariant(), 26f, inner, -10f, 230f, Soft, null, 0f, 16f);
                    Art(row, "Bar", K.plate, 216f, 28f, inner, -62f, Deep);
                    var fill = Art(row, "Fill", K.plate, 208f, 20f, inner - 104f, -62f, team.color);
                    fill.rectTransform.pivot = new Vector2(0f, 0.5f);
                    _bars.Add(new Bar { fill = fill.rectTransform, speed = Random.Range(0.34f, 0.62f) });
                }
            }
            Letters(_loading, Tips[Random.Range(0, Tips.Length)], 36f, 0f, -820f, 960f, Color.white, null, 110f, 24f);
            _loading.gameObject.SetActive(false);
        }

        static readonly string[] Tips =
        {
            "Every hero starts at level 1. What counts is the cards you take here.",
            "The first card is free. After that every card has its price.",
            "You can reroll every card once a round.",
            "Hide the cards and practise at the dummy. They wait for you.",
            "The bar on top shows what the cards of the next rounds are about.",
            "Lose a fight and your team loses health. At 0 you are out.",
            "A skull means: one more lost fight and that team is out.",
            "Two wins in a row? You burn, and every win pays more tokens.",
            "Cards with a hero's face are only for that hero.",
            "After " + BrawlGas.After + " seconds poison gas closes in. Get to the middle.",
            "Prism cards are the strongest. A purple gem on the bar means: prism round.",
            "Somebody in chains? Hit him before he is a giant.",
        };

        public void Loading(bool on)
        {
            _isLoading = on;
            if (on) { _loading.gameObject.SetActive(true); _loadingGroup.alpha = 1f; }
            else { foreach (var b in _bars) b.shown = 1f; Refresh(); }
        }

        void TickPages(float dt)
        {
            if (_loading.gameObject.activeSelf)
            {
                foreach (var b in _bars)
                {
                    b.shown = Mathf.Min(1f, b.shown + b.speed * dt * (0.4f + Random.value * 1.2f));
                    b.fill.sizeDelta = new Vector2(Mathf.Max(18f, 208f * b.shown), 20f);
                }
                if (!_isLoading)
                {
                    _loadingGroup.alpha -= dt / 0.3f;
                    if (_loadingGroup.alpha <= 0f) _loading.gameObject.SetActive(false);
                }
            }
            bool over = _result != null || _loading.gameObject.activeSelf;
            if (_menu.gameObject.activeSelf == over) { _menu.gameObject.SetActive(!over); _roundBar.gameObject.SetActive(!over); }
        }

        void AskToLeave()
        {
            if (_result != null || _loading.gameObject.activeSelf) return;
            _leaveLine.text = _m.friend == null ? "Your partner goes with you, and there is no reward." : "A bot plays on for you, and there is no reward.";
            _leave.SetAsLastSibling();
            _leave.gameObject.SetActive(!_leave.gameObject.activeSelf);
        }

        // ------------------------------------------------------------------ the end

        public void Result()
        {
            _leave.gameObject.SetActive(false);
            Home(false);
            StartCoroutine(ShowResult());
        }

        IEnumerator ShowResult()
        {
            var mine = _m.me.team;
            bool won = mine.place == 1;
            _result = Stretch(Box(_root, "Result", 0f, 0f, 0f, 0f));
            var group = _result.gameObject.AddComponent<CanvasGroup>();
            var back = Art(_result, "Back", null, 4000f, 4000f, 0f, 0f, new Color(Deep.r, Deep.g, Deep.b, 0.93f));
            back.raycastTarget = true;
            var rays = Art(_result, "Rays", K.ray, 2600f, 2600f, 0f, 520f, won ? new Color(1f, 0.75f, 0.2f, 0.32f) : new Color(0.3f, 0.45f, 1f, 0.22f));
            var title = Letters(_result, won ? "VICTORY!" : Place(mine.place) + " PLACE", 170f, 0f, 660f, 1040f, won ? Gold : Color.white, null, 0f, 80f);
            Letters(_result, won ? "THE LAST TEAM STANDING" : "ROUND " + Mathf.Max(1, _m.round - (mine.Out ? 0 : 1)), 42f, 0f, 540f, 1000f, Soft);
            var order = new List<BrawlTeam>(_m.teams);
            order.Sort((a, b) => a.place - b.place);
            var rows = new List<RectTransform>();
            for (int i = 0; i < order.Count; i++)
            {
                var t = order[i];
                var row = Box(_result, t.name, 980f, 176f, 0f, 370f - i * 194f);
                rows.Add(row);
                Art(row, "Edge", K.plate, 980f, 176f, 0f, 0f, t.Yours ? Gold : t.color);
                Art(row, "Inner", K.plate, 966f, 162f, 0f, 0f, Color.Lerp(Navy, t.color, t.Yours ? 0.3f : 0.12f));
                // the match goes on without the player: who is still in has no place yet
                if (t.stillIn && !t.Yours) Letters(row, "STILL\nIN", 36f, -400f, 0f, 170f, Soft, null, 100f, 24f);
                else Letters(row, Place(t.place), 66f, -400f, 0f, 170f, i == 0 ? Gold : Color.white, null, 0f, 40f);
                for (int s = 0; s < 2; s++)
                {
                    var h = t.heroes[s];
                    float x = -230f + s * 300f;
                    Face(row, 124f, x, 0f, Color.Lerp(t.color, Color.white, 0.3f)).Show(Skins.Dress(h.look));
                    var name = Letters(row, h.you ? "YOU" : h.name, 34f, x + 146f, 26f, 160f, h.you ? Gold : Color.white, null, 0f, 18f);
                    var kos = Letters(row, h.kos + (h.kos == 1 ? " K.O." : " K.O.s"), 28f, x + 146f, -20f, 160f, Soft, null, 0f, 16f);
                    name.alignment = kos.alignment = TextAlignmentOptions.Left;
                }
                Letters(row, t.wins + (t.wins == 1 ? " WIN" : " WINS"), 34f, 408f, 0f, 150f, Color.white, null, 0f, 20f);
                row.localScale = Vector3.one * 0.001f;
            }
            var pay = Box(_result, "Reward", 700f, 130f, 0f, -430f);
            Art(pay, "Back", K.plate, 620f, 120f, 0f, 0f, Navy);
            Art(pay, "Coins", K.coins, 84f, 84f, -230f, 0f, Color.white);
            Letters(pay, "+" + _m.Reward.coins, 56f, -120f, 0f, 170f, Gold);
            Art(pay, "XP", K.star, 84f, 84f, 60f, 0f, Color.white);
            Letters(pay, "+" + _m.Reward.xp + " XP", 50f, 190f, 0f, 220f, Color.white, null, 0f, 30f);
            var keys = Box(_result, "Keys", 0f, 0f, 0f, -640f);
            // the host starts the next one for both; the friend only has to stay here
            bool waits = _m.Follows;
            if (waits) _waitLine = Letters(keys, "PLAY AGAIN?  " + _m.friend.name + " STARTS IT", 36f, 0f, 116f, 1000f, Soft, null, 0f, 22f);
            else Key(keys, "Again", K.skin.blue, 420f, 160f, -230f, 0f, "PLAY AGAIN", 54f, Again);
            Key(keys, "Go on", K.skin.green, 420f, 160f, waits ? 0f : 230f, 0f, "CONTINUE", 58f, () => _m.Leave());
            Haptics.Play(won ? HapticKind.Success : HapticKind.Medium);
            for (float t = 0f; t < 1.6f; t += Time.unscaledDeltaTime)
            {
                group.alpha = Mathf.Clamp01(t / 0.25f);
                title.rectTransform.localScale = Vector3.one * (t < 0.3f ? Mathf.Lerp(2.4f, 1f, Ease(t / 0.3f)) : 1f);
                for (int i = 0; i < rows.Count; i++) rows[i].localScale = Vector3.one * Bounce((t - 0.3f - 0.12f * i) / 0.3f);
                pay.localScale = Vector3.one * Bounce((t - 0.9f) / 0.3f);
                keys.localScale = Vector3.one * Bounce((t - 1.1f) / 0.3f);
                yield return null;
            }
            group.alpha = 1f;
            while (rays != null) { rays.transform.Rotate(0f, 0f, -9f * Time.unscaledDeltaTime); yield return null; }
        }

        TMP_Text _waitLine;

        /// <summary>The other phone is gone.</summary>
        public void FriendGone(string name)
        {
            Refresh();
            _leave.gameObject.SetActive(false);
            if (_waitLine != null) _waitLine.text = name + " LEFT";
        }

        void Again()
        {
            var lobby = _m.lobby;
            if (_m.Online)
            {
                lobby.net.HostStartArena();     // on both phones (LobbyMenu opens it)
                return;
            }
            _m.Close();
            BrawlMatch.Open(lobby);
        }
    }
}
