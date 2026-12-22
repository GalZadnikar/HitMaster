using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace DawnOfPlay.HitMaster
{
    /// <summary>
    /// Rewards that fly: a few pictures burst out of the place they were claimed, hang for a moment and race into their
    /// target, which gives a kick for each one that lands. One of these sits over all screens (HitMaster > Build Match Screens).
    /// </summary>
    public class RewardFly : MonoBehaviour
    {
        public static RewardFly Instance { get; private set; }
        const float Burst = 0.26f, Hang = 0.08f, Race = 0.42f, Gap = 0.045f;

        [Tooltip("White rounded shape for the flash.")]
        public Sprite flash;

        readonly Stack<Image> _spare = new Stack<Image>();
        readonly Dictionary<Transform, Coroutine> _kicks = new Dictionary<Transform, Coroutine>();

        void OnEnable() => Instance = this;
        void OnDisable() { if (Instance == this) Instance = null; }

        /// <summary>How many pictures stand for an amount.</summary>
        public static int CountFor(int amount) => amount <= 3 ? Mathf.Max(1, amount) : amount <= 10 ? 5 : amount <= 60 ? 8 : 12;

        /// <summary>'landed' is called for every picture with how many are still on their way.</summary>
        public void Send(Sprite picture, Vector3 from, Transform target, int count, float size, Action<int> landed = null)
        {
            if (!isActiveAndEnabled || picture == null || target == null)
            {
                for (int i = count - 1; i >= 0; i--) landed?.Invoke(i);
                return;
            }
            int left = count;
            for (int i = 0; i < count; i++) StartCoroutine(One(picture, from, target, size, i * Gap, () => landed?.Invoke(--left)));
        }

        IEnumerator One(Sprite picture, Vector3 from, Transform target, float size, float wait, Action landed)
        {
            var image = _spare.Count > 0 ? _spare.Pop() : New();
            image.sprite = picture;
            image.gameObject.SetActive(true);
            var r = image.rectTransform;
            r.sizeDelta = new Vector2(size, size);
            var layer = (RectTransform)transform;
            Vector2 start = layer.InverseTransformPoint(from);
            float angle = UnityEngine.Random.value * Mathf.PI * 2f;
            var spread = start + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle) * 0.8f + 0.25f) * UnityEngine.Random.Range(70f, 170f);
            float spin = UnityEngine.Random.Range(-160f, 160f);
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / Burst)
            {
                float k = 1f - (1f - t) * (1f - t);
                r.anchoredPosition = Vector2.Lerp(start, spread, k);
                r.localScale = Vector3.one * Mathf.Lerp(0.3f, 1.12f, k);
                r.localRotation = Quaternion.Euler(0f, 0f, spin * k);
                yield return null;
            }
            float until = Time.unscaledTime + Hang + wait;
            while (Time.unscaledTime < until) yield return null;
            // a bent way, faster and faster
            Vector2 end = target != null ? (Vector2)layer.InverseTransformPoint(target.position) : spread;
            var side = new Vector2(-(end - spread).y, (end - spread).x).normalized * UnityEngine.Random.Range(-160f, 160f);
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / Race)
            {
                if (target != null) end = layer.InverseTransformPoint(target.position);
                float k = t * t;
                var middle = Vector2.Lerp(spread, end, 0.45f) + side;
                r.anchoredPosition = Vector2.Lerp(Vector2.Lerp(spread, middle, k), Vector2.Lerp(middle, end, k), k);
                r.localScale = Vector3.one * Mathf.Lerp(1.12f, 0.62f, k);
                r.localRotation = Quaternion.Euler(0f, 0f, spin * (1f - k));
                yield return null;
            }
            image.gameObject.SetActive(false);
            _spare.Push(image);
            if (target != null) Kick(target);
            Haptics.Play(HapticKind.Light);
            landed();
        }

        Image New()
        {
            var go = new GameObject("Reward", typeof(RectTransform));
            go.layer = gameObject.layer;
            go.transform.SetParent(transform, false);
            var image = go.AddComponent<Image>();
            image.preserveAspect = true;
            image.raycastTarget = false;
            return image;
        }

        /// <summary>A short bump, for whatever just received something.</summary>
        public void Kick(Transform what, float amount = 0.22f)
        {
            if (what == null || !isActiveAndEnabled) return;
            if (_kicks.TryGetValue(what, out var running) && running != null) StopCoroutine(running);
            _kicks[what] = StartCoroutine(Kicking(what, amount));
        }

        IEnumerator Kicking(Transform what, float amount)
        {
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.2f)
            {
                if (what == null) yield break;
                what.localScale = Vector3.one * (1f + amount * Mathf.Sin(t * Mathf.PI));
                yield return null;
            }
            if (what != null) what.localScale = Vector3.one;
            _kicks.Remove(what);
        }

        /// <summary>A white flash in the shape of a button or panel.</summary>
        public void Flash(RectTransform what)
        {
            if (what != null && isActiveAndEnabled) StartCoroutine(Flashing(what));
        }

        IEnumerator Flashing(RectTransform what)
        {
            var go = new GameObject("Flash", typeof(RectTransform));
            go.layer = gameObject.layer;
            var r = (RectTransform)go.transform;
            r.SetParent(transform, false);
            r.position = what.position;
            r.sizeDelta = what.rect.size;
            var image = go.AddComponent<Image>();
            image.raycastTarget = false;
            if (what.TryGetComponent<Image>(out var shape)) { image.sprite = flash != null ? flash : shape.sprite; image.type = Image.Type.Sliced; }
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.32f)
            {
                image.color = new Color(1f, 1f, 0.9f, 0.85f * (1f - t) * (1f - t));
                r.localScale = Vector3.one * (1f + 0.1f * t);
                yield return null;
            }
            Destroy(go);
        }

        /// <summary>Slams something onto its place: big and see-through first, then there with a bump (check marks, stamps).</summary>
        public void Stamp(Transform what)
        {
            if (what != null && isActiveAndEnabled) StartCoroutine(Stamping(what));
        }

        IEnumerator Stamping(Transform what)
        {
            var graphic = what.GetComponent<Graphic>();
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.2f)
            {
                if (what == null) yield break;
                what.localScale = Vector3.one * Mathf.Lerp(2.6f, 0.92f, t * t);
                if (graphic != null) graphic.canvasRenderer.SetAlpha(Mathf.Clamp01(t * 2f));
                yield return null;
            }
            if (what == null) yield break;
            if (graphic != null) graphic.canvasRenderer.SetAlpha(1f);
            Kick(what, 0.12f);
        }
    }
}
