using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DawnOfPlay.HitMaster
{
    /// <summary>
    /// The bar of a hero whose next upgrade brings a power-up, the biggest thing a card can have to say. The star at its left end crouches,
    /// jumps, turns over and lands: the bar gives way, sparks fly, and a light runs along the bar that lifts the letters one after the other.
    /// Stripes of light flow through the bar all the time. This is what lies over the bar's fill, and it moves the star, the word and the bar.
    /// Everything follows from the clock, nothing is simulated.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class UiPowerUp : MaskableGraphic
    {
        [Tooltip("The bar itself, which gives way under the star, and the star.")]
        public RectTransform bar, star;
        [Tooltip("The word on the bar.")]
        public TMP_Text word;
        [Tooltip("Seconds from one jump to the next.")]
        public float every = 2.6f;
        [Tooltip("How high the star jumps, and how high the letters hop.")]
        public float high = 28f, hop = 9f;

        const float Crouch = 0.15f, Air = 0.44f, Land = Crouch + Air, Run = 0.6f;
        /// <summary>From one stripe to the next, how broad they are, and how far they move in a second.</summary>
        const float Step = 38f, Wide = 16f, Speed = 34f;
        static readonly Color Gold = new Color32(255, 222, 84, 255), Spark = new Color32(255, 240, 160, 255);
        static readonly List<Vector2> P = new List<Vector2>(32), Q = new List<Vector2>(32); // scratch paper, emptied before every use
        static readonly Vector2[] Four = new Vector2[4];

        float _time, _flow;
        Vector2 _starRest, _barRest;
        bool _known, _lifted;
        Vector3[] _letters = new Vector3[0];
        Color32[] _inks = new Color32[0];

        protected override void OnEnable()
        {
            base.OnEnable();
            if (!Application.isPlaying) return;
            if (!_known && star != null && bar != null)
            {
                _known = true;
                _starRest = star.anchoredPosition;
                _barRest = bar.anchoredPosition;
            }
            // the cards of a page jump one after the other
            int place = bar != null && bar.parent != null ? bar.parent.GetSiblingIndex() : 0;
            _time = -0.3f - Mathf.Repeat(place * 0.23f, every);
            if (word == null) return;
            word.OnPreRenderText += Keep;
            word.ForceMeshUpdate(true);
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            if (!Application.isPlaying) return;
            if (word != null)
            {
                word.OnPreRenderText -= Keep;
                Lift(false, 0f);
            }
            if (!_known) return;
            star.anchoredPosition = _starRest;
            star.localScale = Vector3.one;
            star.localRotation = Quaternion.identity;
            bar.anchoredPosition = _barRest;
            bar.localRotation = Quaternion.identity;
        }

        /// <summary>The letters as they stand, whenever the word is written anew.</summary>
        void Keep(TMP_TextInfo info)
        {
            var mesh = info.meshInfo[0];
            int n = mesh.vertices != null ? mesh.vertexCount : 0;
            if (_letters.Length != n) { _letters = new Vector3[n]; _inks = new Color32[n]; }
            if (n == 0) return;
            Array.Copy(mesh.vertices, _letters, n);
            Array.Copy(mesh.colors32, _inks, n);
            _lifted = false;
        }

        void Update()
        {
            if (!_known) return;
            float step = Mathf.Min(Time.unscaledDeltaTime, 0.05f);  // opening the page takes a moment: that isn't part of it
            _time += step;
            _flow = Mathf.Repeat(_flow + step * Speed, Step);
            if (_time > every) _time -= every;
            float after = _time - Land;

            // ---- the star
            float wide = 1f, tall = 1f, up = 0f, turn = 0f;
            if (_time > 0f && _time < Crouch)
            {
                float k = Mathf.Sin(_time / Crouch * Mathf.PI * 0.5f);
                wide += 0.16f * k;
                tall -= 0.24f * k;
                up = -5f * k;
            }
            else if (_time >= Crouch && after < 0f)
            {
                float k = (_time - Crouch) / Air;
                up = high * 4f * k * (1f - k);
                turn = -360f * Mathf.SmoothStep(0f, 1f, k);
                wide = tall = 1f + 0.24f * Mathf.Sin(k * Mathf.PI);
            }
            else if (after >= 0f)
            {
                float k = Mathf.Exp(-8f * after) * Mathf.Cos(26f * after);
                wide += 0.26f * k;
                tall -= 0.26f * k;
                up = -4f * k;
                turn = Mathf.Sin(after * 5f) * 5f * Mathf.Clamp01(after * 2f) * Mathf.Clamp01((every - _time) * 4f);
            }
            star.anchoredPosition = _starRest + Vector2.up * up;
            star.localScale = new Vector3(wide, tall, 1f);
            star.localRotation = Quaternion.Euler(0f, 0f, turn);

            // ---- the bar gives way at the end where the star comes down
            float blow = after >= 0f ? Mathf.Exp(-7f * after) * Mathf.Cos(23f * after) : 0f;
            bar.anchoredPosition = _barRest + Vector2.down * (3f * blow);
            bar.localRotation = Quaternion.Euler(0f, 0f, 1.9f * blow);

            Lift(after >= 0f && after < Run + 0.15f, after / Run);
            SetVerticesDirty();
        }

        /// <summary>Where the light is on the bar: 0 at its left end, 1 past the right one.</summary>
        float LightAt(float run)
        {
            var r = rectTransform.rect;
            return Mathf.LerpUnclamped(r.xMin - 30f, r.xMax + 40f, run);
        }

        /// <summary>Letters under the light hop and turn golden.</summary>
        void Lift(bool on, float run)
        {
            if (word == null || _letters.Length == 0 || (!on && !_lifted)) return;
            var mesh = word.textInfo.meshInfo[0];
            if (mesh.vertices == null || mesh.vertices.Length < _letters.Length) return;
            // the light is measured on this bar, the letters on their own rectangle
            float at = LightAt(run) - (word.rectTransform.localPosition.x - transform.localPosition.x);
            for (int i = 0; i + 3 < _letters.Length; i += 4)
            {
                Vector3 middle = (_letters[i] + _letters[i + 2]) * 0.5f;
                float off = (at - middle.x) / 30f, k = on ? Mathf.Exp(-off * off) : 0f, grow = 1f + 0.2f * k;
                for (int c = i; c < i + 4; c++)
                {
                    mesh.vertices[c] = middle + (_letters[c] - middle) * grow + Vector3.up * (hop * k);
                    mesh.colors32[c] = Color32.Lerp(_inks[c], Gold, k);
                }
            }
            word.UpdateVertexData(TMP_VertexDataUpdateFlags.Vertices | TMP_VertexDataUpdateFlags.Colors32);
            _lifted = on;
        }

        static float Random01(int seed) => Mathf.Repeat(Mathf.Sin(seed * 12.9898f) * 43758.5453f, 1f);

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var r = rectTransform.rect;
            float after = Application.isPlaying ? _time - Land : 0.25f, fade = color.a;
            Four[0] = new Vector2(r.xMin, r.yMax);
            Four[1] = new Vector2(r.xMax, r.yMax);
            Four[2] = new Vector2(r.xMax, r.yMin);
            Four[3] = new Vector2(r.xMin, r.yMin);
            CardPath.Round(Four, 8f, 3, P);

            // ---- a glow around the bar, brighter after every landing
            float beat = after >= 0f ? Mathf.Exp(-2.4f * after) : 0f;
            Color glow = color;
            glow.a *= 0.15f + 0.65f * beat;
            CardPath.Ring(mesh, P, 5f, 11f + 5f * beat, CardPath.Tint.Plain(glow), 6f);

            // ---- stripes that flow through it
            float lean = r.height * 0.75f;
            Color stripe = new Color(1f, 1f, 1f, 0.17f * fade);
            for (float x = r.xMin - lean - Step + _flow; x < r.xMax; x += Step) Slice(mesh, x, x + Wide, lean, stripe, stripe, 1.2f);

            // ---- the light that runs along
            if (after >= 0f && after < Run)
            {
                float at = LightAt(after / Run) - lean * 0.5f;
                Color bright = new Color(1f, 1f, 0.9f, 0.85f * fade), clear = new Color(1f, 1f, 0.9f, 0f);
                Slice(mesh, at - 40f, at, lean, clear, bright, 0f);
                Slice(mesh, at, at + 22f, lean, bright, clear, 0f);
            }

            // ---- where the star came down: a flash and sparks, behind it
            if (after < 0f || after > 0.75f || star == null || bar == null) return;
            var from = new Vector2(bar.rect.xMin + _starRest.x, _starRest.y);
            float flash = Mathf.Exp(-9f * after);
            int first = mesh.currentVertCount;
            Color hot = Spark, gone = Spark;
            hot.a = 0.9f * flash * fade;
            gone.a = 0f;
            mesh.AddVert(from, hot, Vector4.zero);
            for (int i = 0; i <= 20; i++)
            {
                float a = i * Mathf.PI * 2f / 20f;
                mesh.AddVert(from + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (34f + 34f * (1f - flash)), gone, Vector4.zero);
                if (i > 0) mesh.AddTriangle(first, first + i, first + i + 1);
            }
            for (int i = 0; i < 9; i++)
            {
                float age = after / (0.42f + 0.3f * Random01(i + 5));
                if (age >= 1f) continue;
                float a = Mathf.Lerp(-0.25f, 1.25f, (i + Random01(i + 17)) / 9f) * Mathf.PI, far = (46f + 34f * Random01(i + 31)) * (1f - (1f - age) * (1f - age));
                Color c = Color.Lerp(Color.white, Gold, age * 1.4f);
                c.a *= fade;
                UiMotes.Star(mesh, from + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * far + Vector2.down * (24f * age * age), (9f + 8f * Random01(i + 43)) * (1f - age * age), age * 2f + i, c);
            }
        }

        /// <summary>A leaning piece of the bar from 'a' to 'b' (measured at its foot), from one colour to another. 'P' is the bar's outline.</summary>
        static void Slice(VertexHelper mesh, float a, float b, float lean, Color left, Color right, float soft)
        {
            float low = Four[2].y, tall = Four[0].y - low;
            var way = new Vector2(tall, -lean).normalized;
            float from = Vector2.Dot(way, new Vector2(a, low)), to = Vector2.Dot(way, new Vector2(b, low));
            Q.Clear();
            Q.AddRange(P);
            CardPath.Clip(Q, way, from);
            CardPath.Clip(Q, -way, -to);
            if (Q.Count > 2) CardPath.Fill(mesh, Q, CardPath.Tint.Along(left, right, way, from, to), soft);
        }
    }
}
