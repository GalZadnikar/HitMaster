using System;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace DawnOfPlay.HitMaster
{
    /// <summary>
    /// The three real boxes in the menu's box window, on the beach of a match: they fall from the sky like in a match, the
    /// chosen one stands out, and a box jumps and turns when something else is put into it. A camera of its own films them
    /// far away from everything else, only while the window is open. The beach is a photo (HitMaster > Art > Photograph the
    /// beach for the boxes), taken with the same view.
    /// </summary>
    [RequireComponent(typeof(RawImage))]
    public class BoxStage : MonoBehaviour
    {
        const float Pitch = 26f, View = 30f, Distance = 7f, Middle = 0.95f, Gap = 1.9f;
        const float DropHeight = 7f, Fall = 0.34f, Hop = 0.52f;
        static readonly Vector3 Place = new Vector3(0f, 0f, -600f);
        static readonly float[] Rest = { 166f, 193f, 200f };
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor"), EmissionColorId = Shader.PropertyToID("_EmissionColor");

        public BonusBox box;
        public Material beach, shadow;
        [Tooltip("The badge over each box; it follows the box.")]
        public RectTransform[] tags = new RectTransform[0];

        /// <summary>A box touched the ground.</summary>
        public Action<int> Landed;
        /// <summary>The moment in the jump when the new bonus should show.</summary>
        public Action<int> Turned;

        class Chest
        {
            public Transform root;
            public Renderer body;
            public Color color, next;
            public float wait, hop = -1f, punch, flash, size = 1f, tag;
            public bool down, turned;
        }

        readonly Chest[] _chests = new Chest[BoxBonuses.Slots];
        GameObject _set;
        Camera _cam;
        RenderTexture _picture;
        MaterialPropertyBlock _block;
        int _chosen;
        float _clock;

        /// <summary>The view on three boxes around 'middle' (on the ground).</summary>
        public static void Aim(Camera cam, Vector3 middle)
        {
            cam.fieldOfView = View;
            cam.transform.rotation = Quaternion.Euler(Pitch, 0f, 0f);
            cam.transform.position = middle + Vector3.up * Middle - cam.transform.forward * Distance;
        }

        /// <summary>Where box 'i' stands, from the middle of a picture this high (pixels).</summary>
        public static float SlotX(int i, float height) =>
            (i - 1) * Gap * height / (2f * Mathf.Tan(View * 0.5f * Mathf.Deg2Rad) * (Distance + Middle * Mathf.Sin(Pitch * Mathf.Deg2Rad)));

        void OnEnable()
        {
            if (box == null || box.visual == null) return;
            _block ??= new MaterialPropertyBlock();
            var rect = ((RectTransform)transform).rect;
            var canvas = GetComponentInParent<Canvas>();
            float sharp = canvas != null ? canvas.rootCanvas.scaleFactor : 1f;
            int w = Mathf.Clamp(Mathf.RoundToInt(rect.width * sharp), 256, 1280), h = Mathf.RoundToInt(w * rect.height / Mathf.Max(1f, rect.width));
            _picture = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4, name = "Boxes" };

            _set = new GameObject("Box stage");
            var eye = new GameObject("Camera");
            eye.transform.SetParent(_set.transform, false);
            _cam = eye.AddComponent<Camera>();
            _cam.clearFlags = CameraClearFlags.SolidColor;
            _cam.backgroundColor = new Color(0.89f, 0.71f, 0.48f);
            _cam.cullingMask = ~(1 << LayerMask.NameToLayer("UI"));
            _cam.allowHDR = false;
            _cam.nearClipPlane = 0.5f;
            _cam.farClipPlane = 60f;
            _cam.targetTexture = _picture;
            var more = eye.AddComponent<UniversalAdditionalCameraData>();
            more.renderPostProcessing = false;
            more.renderShadows = false;     // the boxes bring their own, see Flat Shadow
            Aim(_cam, Place);

            const float far = 50f;
            var back = Part("Beach", eye.transform, Resources.GetBuiltinResource<Mesh>("Quad.fbx"), beach).transform;
            back.localPosition = Vector3.forward * far;
            float tall = 2f * far * Mathf.Tan(View * 0.5f * Mathf.Deg2Rad);
            back.localScale = new Vector3(tall * w / h, tall, 1f);

            for (int i = 0; i < _chests.Length; i++)
            {
                var c = _chests[i] = new Chest { root = Instantiate(box.visual, _set.transform) };
                c.root.gameObject.SetActive(true);
                foreach (var r in c.root.GetComponentsInChildren<MeshRenderer>())
                {
                    if (box.body != null && r.name == box.body.name) c.body = r;
                    if (shadow != null && r.TryGetComponent<MeshFilter>(out var mesh)) Part("Shadow", r.transform, mesh.sharedMesh, shadow);
                }
            }
            var image = GetComponent<RawImage>();
            image.texture = _picture;
            image.color = Color.white;
        }

        static GameObject Part(string name, Transform parent, Mesh mesh, Material material)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return go;
        }

        void OnDisable()
        {
            if (_set != null) Destroy(_set);
            if (_cam != null) _cam.targetTexture = null;
            if (_picture != null)
            {
                _picture.Release();
                Destroy(_picture);
            }
            _set = null;
            _cam = null;
            _picture = null;
        }

        // ------------------------------------------------------------------ what the window asks for

        /// <summary>The boxes fall in, one after the other.</summary>
        public void Drop(Func<int, Color> color)
        {
            if (_set == null) return;
            for (int i = 0; i < _chests.Length; i++)
            {
                var c = _chests[i];
                c.wait = 0.12f + 0.13f * i + Fall;
                c.down = false;
                c.hop = -1f;
                c.tag = c.punch = c.flash = 0f;
                c.size = i == _chosen ? 1.12f : 0.94f;
                Colour(c, c.color = c.next = color(i));
            }
            LateUpdate();
        }

        public void Choose(int slot)
        {
            _chosen = slot;
            if (_set != null && _chests[slot].down && _chests[slot].hop < 0f) _chests[slot].punch = 0.6f;
        }

        /// <summary>The box jumps, turns around and comes down in another colour.</summary>
        public void Change(int slot, Color color)
        {
            if (_set == null) return;
            var c = _chests[slot];
            c.next = color;
            c.turned = false;
            if (c.down) c.hop = 0f;
        }

        /// <summary>The same without a jump.</summary>
        public void Set(int slot, Color color)
        {
            if (_set == null) return;
            var c = _chests[slot];
            c.color = c.next = color;
            c.turned = true;
            if (c.flash <= 0f) Colour(c, color);
        }

        // ------------------------------------------------------------------ moving

        void LateUpdate()
        {
            if (_set == null) return;
            float dt = Mathf.Min(0.05f, Time.unscaledDeltaTime);
            _clock += dt;
            for (int i = 0; i < _chests.Length; i++)
            {
                var c = _chests[i];
                float y = 0f, yaw = Rest[i], tag;
                var scale = Vector3.one;
                c.size = Mathf.MoveTowards(c.size, i == _chosen ? 1.12f : 0.94f, dt * 1.6f);
                if (!c.down)
                {
                    c.wait -= dt;
                    float k = 1f - Mathf.Clamp01(c.wait / Fall);
                    y = DropHeight * (1f - k * k);
                    yaw -= 90f * (1f - k);
                    scale = new Vector3(0.9f, 1.18f, 0.9f);
                    if (c.wait <= 0f)
                    {
                        c.down = true;
                        c.punch = 1f;
                        Puff(i, c.color);
                        Landed?.Invoke(i);
                    }
                    tag = 0f;
                }
                else if (c.hop >= 0f)
                {
                    c.hop += dt / Hop;
                    float k = Mathf.Clamp01(c.hop);
                    y = Mathf.Sin(k * Mathf.PI) * 1.05f;
                    yaw += 360f * (1f - Mathf.Pow(1f - k, 2f));
                    float reach = Mathf.Sin(k * Mathf.PI) * 0.1f;
                    scale = new Vector3(1f - reach, 1f + reach, 1f - reach);
                    if (k > 0.45f && !c.turned)
                    {
                        c.turned = true;
                        c.color = c.next;
                        c.flash = 0.1f;
                        Colour(c, Color.white);
                        c.tag = 0f;
                        Turned?.Invoke(i);
                    }
                    tag = c.turned ? -1f : 1f - k * 5f;
                    if (c.hop >= 1f)
                    {
                        c.hop = -1f;
                        c.punch = 1f;
                        Puff(i, c.color);
                    }
                }
                else
                {
                    tag = -1f;
                    if (i == _chosen)   // it breathes a little: this is the one you are changing
                    {
                        y = 0.05f + 0.05f * Mathf.Sin(_clock * 3.4f);
                        yaw += 9f * Mathf.Sin(_clock * 1.7f);
                    }
                }
                if (tag < 0f)
                {
                    c.tag = Mathf.Min(1f, c.tag + dt / 0.24f);
                    tag = 1f + 2.4f * Mathf.Pow(c.tag - 1f, 3f) + 1.4f * Mathf.Pow(c.tag - 1f, 2f);
                }
                if (c.flash > 0f)
                {
                    c.flash -= dt;
                    if (c.flash <= 0f) Colour(c, c.color);
                }
                c.punch = Mathf.Max(0f, c.punch - dt * 3.4f);
                float squash = Mathf.Sin(c.punch * Mathf.PI * 3f) * c.punch * 0.24f;
                c.root.position = Place + new Vector3((i - 1) * Gap, y, 0f);
                c.root.rotation = Quaternion.Euler(0f, yaw, 0f);
                c.root.localScale = Vector3.Scale(scale, new Vector3(1f + squash, 1f - squash, 1f + squash)) * c.size;
                if (i >= tags.Length || tags[i] == null) continue;
                var at = _cam.WorldToViewportPoint(c.root.position + Vector3.up * (1.72f * c.size));
                tags[i].anchorMin = tags[i].anchorMax = new Vector2(at.x, at.y);
                tags[i].anchoredPosition = Vector2.zero;
                tags[i].localScale = Vector3.one * Mathf.Max(0.001f, tag * (i == _chosen ? 1.1f : 0.9f));
            }
        }

        void Colour(Chest c, Color color)
        {
            if (c.body == null) return;
            c.body.GetPropertyBlock(_block);
            _block.SetColor(BaseColorId, color);
            _block.SetColor(EmissionColorId, color * 0.45f);    // as in a match, see BonusBox
            c.body.SetPropertyBlock(_block);
        }

        void Puff(int i, Color color)
        {
            var feel = GameFeel.Instance;
            if (feel == null) return;
            var at = Place + new Vector3((i - 1) * Gap, 0.05f, 0f);
            feel.Spawn(feel.missVfx, at, Quaternion.identity, Color.white);
            feel.Spawn(feel.burstVfx, at + Vector3.up * 0.3f, Quaternion.identity, color);
        }
    }
}
