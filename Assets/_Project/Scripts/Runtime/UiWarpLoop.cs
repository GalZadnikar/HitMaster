using UnityEngine;
using UnityEngine.UI;

namespace DawnOfPlay.HitMaster
{
    /// <summary>
    /// The event's rule as a little film on its card: your hero throws down through the gate at the bottom, the shot comes out of
    /// the gate at the top and hits the other one from behind. Everything follows from the clock; it plays while it is enabled.
    /// </summary>
    public class UiWarpLoop : MonoBehaviour
    {
        public RectTransform you, foe, shot;
        [Tooltip("The two gates (their glow flares when the shot passes) and the star at the hit.")]
        public Graphic lower, upper;
        public RectTransform star;
        [Tooltip("Seconds of one round.")]
        public float round = 2.5f;

        Vector2 _you, _foe;
        bool _known;
        float _time;
        ChampionDef _mine, _his;

        void Know()
        {
            if (_known) return;
            _known = true;
            _you = you.anchoredPosition;
            _foe = foe.anchoredPosition;
        }

        /// <summary>Whose faces: the player's hero and somebody to hit.</summary>
        public void Dress(ChampionDef mine, ChampionDef his)
        {
            if (mine == _mine && his == _his) return;
            _mine = mine;
            _his = his;
            Face(you, mine);
            Face(foe, his);
        }

        static void Face(RectTransform where, ChampionDef def)
        {
            if (where == null || def == null || !where.TryGetComponent<Image>(out var image)) return;
            image.sprite = def.portrait;
            image.enabled = def.portrait != null;
        }

        void OnEnable()
        {
            Know();
            _time = round - 0.35f; // starts with a short breath
        }

        void OnDisable()
        {
            if (!_known) return;
            you.anchoredPosition = _you;
            foe.anchoredPosition = _foe;
            you.localRotation = foe.localRotation = Quaternion.identity;
            you.localScale = foe.localScale = Vector3.one;
            shot.gameObject.SetActive(false);
            star.gameObject.SetActive(false);
            Flare(lower, 0f);
            Flare(upper, 0f);
        }

        static float Part(float t, float from, float to) => Mathf.Clamp01((t - from) / (to - from));

        static void Flare(Graphic gate, float light)
        {
            var c = gate.color;
            c.a = 0.55f + 0.45f * light;
            gate.color = c;
            gate.rectTransform.localScale = new Vector3(1f, 1f + 1.1f * light, 1f);
        }

        void Update()
        {
            _time = Mathf.Repeat(_time + Time.unscaledDeltaTime, round);
            float t = _time;
            const float wind = 0.42f, gone = 0.72f, back = 1.02f, hit = 1.3f;
            float down = lower.rectTransform.anchoredPosition.y, up = upper.rectTransform.anchoredPosition.y;

            // you lean forward, then throw behind yourself
            float lean = Part(t, 0f, wind) * (1f - Part(t, wind, wind + 0.12f)), thrown = Part(t, wind, wind + 0.1f) * (1f - Part(t, wind + 0.1f, wind + 0.4f));
            you.anchoredPosition = _you + Vector2.up * (10f * lean - 12f * thrown);
            you.localScale = new Vector3(1f + 0.06f * thrown, 1f - 0.08f * thrown + 0.03f * lean, 1f);

            bool first = t >= wind && t < gone, second = t >= back && t < hit;
            if (shot.gameObject.activeSelf != (first || second)) shot.gameObject.SetActive(first || second);
            if (first) shot.anchoredPosition = new Vector2(_you.x, Mathf.Lerp(_you.y - 30f, down, Part(t, wind, gone)));
            if (second) shot.anchoredPosition = new Vector2(_foe.x, Mathf.Lerp(up, _foe.y + 44f, Part(t, back, hit)));
            shot.localRotation = Quaternion.Euler(0f, 0f, -t * 1000f);

            Flare(lower, Mathf.Sin(Part(t, gone - 0.08f, gone + 0.26f) * Mathf.PI));
            Flare(upper, Mathf.Sin(Part(t, back - 0.24f, back + 0.12f) * Mathf.PI));

            // hit from behind: he is pushed towards you and shakes
            float ouch = 1f - Part(t, hit, hit + 0.55f);
            bool struck = t >= hit && ouch > 0f;
            foe.anchoredPosition = _foe + (struck ? new Vector2(Mathf.Sin(t * 70f) * 7f * ouch, -20f * ouch) : Vector2.zero);
            foe.localRotation = Quaternion.Euler(0f, 0f, struck ? Mathf.Sin(t * 45f) * 9f * ouch : 0f);
            foe.localScale = struck ? new Vector3(1f + 0.14f * ouch, 1f - 0.16f * ouch, 1f) : Vector3.one;
            bool shine = t >= hit && t < hit + 0.42f;
            if (star.gameObject.activeSelf != shine) star.gameObject.SetActive(shine);
            if (!shine) return;
            float s = Part(t, hit, hit + 0.42f);
            star.localScale = Vector3.one * (s < 0.35f ? Mathf.Lerp(0.3f, 1.15f, s / 0.35f) : Mathf.Lerp(1.15f, 0.2f, (s - 0.35f) / 0.65f));
            star.localRotation = Quaternion.Euler(0f, 0f, s * 50f);
        }
    }
}
