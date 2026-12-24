using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace DawnOfPlay.HitMaster
{
    /// <summary>
    /// Heroes that really stand on the cards of the shop instead of a photo: a copy of the player's fighter for each, dressed as the
    /// card says, filmed by a camera of its own into the card's picture. They breathe, look around, and cheer now and then.
    /// Only what can be seen on the screen is filmed, and nothing while the shop is closed.
    /// </summary>
    public class ShopStage : MonoBehaviour
    {
        [Serializable]
        public class Seat
        {
            public RawImage picture;
            [Tooltip("He looks this many degrees to the side, and the camera stands this far to the side (metres).")]
            public float heading = -12f, side = -1.2f;
            [NonSerialized] public int look = -1;
            [NonSerialized] public Fighter hero;
            [NonSerialized] public Camera cam;
            [NonSerialized] public RenderTexture film;
            [NonSerialized] public float cheerAt, calmAt;
        }

        public Seat[] seats = new Seat[0];
        [Tooltip("What scrolls: a card outside of it isn't filmed.")]
        public RectTransform view;
        [Tooltip("Height of the picture in metres, and where its middle is.")]
        public float tall = 2.5f, middle = 1.1f;

        /// <summary>Nothing else is on this layer, so the cameras see only these heroes.</summary>
        const int Layer = 30;
        const float Angle = 20f;
        static readonly int Victory = Animator.StringToHash("Victory"), Calm = Animator.StringToHash("Locomotion");
        static readonly Vector3[] Corners = new Vector3[4];
        static readonly List<Renderer> Parts = new List<Renderer>();
        [Tooltip("The black lines, thicker than in a match (1 = the same): as on the photos of the other cards.")]
        public float ink = 2.6f;
        static readonly int InkId = Shader.PropertyToID("_InkScale");
        Fighter _original;
        Transform _place;

        /// <summary>Who stands on a card: a hero or a hero in a skin (see Skins), -1 = nobody.</summary>
        public void Show(int seat, int look, Fighter original)
        {
            if (seat < 0 || seat >= seats.Length || original == null) return;
            _original = original;
            var s = seats[seat];
            if (s.look == look) return;
            s.look = look;
            if (s.hero != null && look >= 0) Dress(s);
        }

        void OnEnable()
        {
            RenderPipelineManager.beginCameraRendering += Thicker;
            RenderPipelineManager.endCameraRendering += AsUsual;
        }

        bool Mine(Camera cam)
        {
            foreach (var s in seats) if (s.cam == cam) return true;
            return false;
        }
        void Thicker(ScriptableRenderContext context, Camera cam) { if (Mine(cam)) Shader.SetGlobalFloat(InkId, ink); }
        void AsUsual(ScriptableRenderContext context, Camera cam) { if (Mine(cam)) Shader.SetGlobalFloat(InkId, 0f); }

        void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= Thicker;
            RenderPipelineManager.endCameraRendering -= AsUsual;
            foreach (var s in seats)
            {
                if (s.hero != null) s.hero.gameObject.SetActive(false);
                if (s.cam != null) { s.cam.targetTexture = null; s.cam.gameObject.SetActive(false); }
                if (s.film != null) { s.film.Release(); Destroy(s.film); s.film = null; }
                if (s.picture != null) { s.picture.texture = null; s.picture.enabled = false; }
            }
        }

        void OnDestroy()
        {
            if (_place != null) Destroy(_place.gameObject);
        }

        void LateUpdate()
        {
            if (_original == null) return;
            for (int i = 0; i < seats.Length; i++)
            {
                var s = seats[i];
                bool on = s.look >= 0 && s.picture != null && s.picture.gameObject.activeInHierarchy && Seen(s.picture.rectTransform);
                if (!on)
                {
                    if (s.cam != null && s.cam.gameObject.activeSelf) s.cam.gameObject.SetActive(false);
                    if (s.hero != null && s.hero.gameObject.activeSelf) s.hero.gameObject.SetActive(false);
                    continue;
                }
                if (s.hero == null) Make(s, i);
                if (!s.hero.gameObject.activeSelf)
                {
                    s.hero.gameObject.SetActive(true);
                    Dress(s);
                }
                Film(s, i);
            }
        }

        bool Seen(RectTransform picture)
        {
            if (view == null) return true;
            picture.GetWorldCorners(Corners);
            float low = Corners[0].y, high = Corners[1].y;
            view.GetWorldCorners(Corners);
            return high > Corners[0].y && low < Corners[1].y;
        }

        Vector3 Spot(int seat)
        {
            var match = _original.transform.position;
            return new Vector3(seat % 2 == 0 ? -2.2f : 2.2f, 0f, match.z);
        }

        void Make(Seat s, int seat)
        {
            if (_place == null) _place = new GameObject("Shop heroes").transform;
            s.hero = PartyStage.Copy(_original, _place, "Shop hero " + (seat + 1));
            var go = new GameObject("Shop camera " + (seat + 1));
            go.transform.SetParent(_place, false);
            s.cam = go.AddComponent<Camera>();
            s.cam.clearFlags = CameraClearFlags.SolidColor;
            s.cam.backgroundColor = new Color(0.065f, 0.05f, 0.16f, 0f);    // the colour of the outlines: nothing else shines through at the edges
            s.cam.cullingMask = 1 << Layer;
            s.cam.fieldOfView = Angle;
            s.cam.nearClipPlane = 1f;
            s.cam.farClipPlane = 30f;
            s.cam.allowHDR = false;
            s.cam.depth = -10 - seat;
            var data = go.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = false;
            data.requiresColorOption = data.requiresDepthOption = CameraOverrideOption.Off;
        }

        void Dress(Seat s)
        {
            s.hero.loadout = Loadout.Basic;
            if (s.hero.Look != s.look || s.hero.Champion == null) s.hero.SetChampion(s.look);
            s.cheerAt = Time.unscaledTime + 1.6f;
            s.calmAt = 0f;
        }

        void Film(Seat s, int seat)
        {
            var hero = s.hero;
            var at = Spot(seat);
            hero.controlLocked = true;
            hero.transform.position = at;
            hero.AimOverride = Quaternion.Euler(0f, s.heading, 0f) * Vector3.back;
            foreach (Transform part in hero.transform) if (part.name == "TeamRing" && part.gameObject.activeSelf) part.gameObject.SetActive(false);
            hero.GetComponentsInChildren(true, Parts);
            foreach (var part in Parts) if (part.gameObject.layer != Layer) part.gameObject.layer = Layer;

            if (s.film == null)
            {
                var size = s.picture.rectTransform.rect.size;
                var canvas = s.picture.canvas;
                float k = Mathf.Clamp(canvas != null ? canvas.scaleFactor : 1f, 0.6f, 1.4f);
                s.film = new RenderTexture(Mathf.Max(64, Mathf.RoundToInt(size.x * k)), Mathf.Max(64, Mathf.RoundToInt(size.y * k)), 24, RenderTextureFormat.ARGB32) { antiAliasing = 4, name = "Shop hero" };
                s.picture.texture = s.film;
            }
            s.cam.targetTexture = s.film;
            float distance = tall * 0.5f / Mathf.Tan(Angle * 0.5f * Mathf.Deg2Rad);
            var look = at + Vector3.up * middle;
            s.cam.transform.position = look + new Vector3(s.side, 0.45f, -Mathf.Sqrt(Mathf.Max(1f, distance * distance - s.side * s.side - 0.2f)));
            s.cam.transform.LookAt(look);
            if (!s.cam.gameObject.activeSelf) s.cam.gameObject.SetActive(true);
            if (!s.picture.enabled) s.picture.enabled = true;

            // a cheer now and then
            float now = Time.unscaledTime;
            if (hero.animator == null) return;
            if (s.calmAt > 0f && now >= s.calmAt) { s.calmAt = 0f; hero.animator.CrossFadeInFixedTime(Calm, 0.2f, 0); }
            if (now < s.cheerAt) return;
            s.cheerAt = now + 7.5f + seat * 1.7f;
            s.calmAt = now + (hero.Kind >= ShotKind.Quills ? 2.1f : 1.5f);
            hero.animator.CrossFadeInFixedTime(Victory, 0.1f, 0, 0f);
        }
    }
}
