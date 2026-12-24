using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace DawnOfPlay.HitMaster
{
    /// <summary>
    /// The closer 2v2 cameras (CameraShake.TeamShots) go along with the player and can lose an opponent at the side. His face waits at the
    /// edge of the screen, at his height, until he is back in the picture. Made the first time such a camera films, out of the pictures of the
    /// Arena mode; the camera of the game never needs it.
    /// </summary>
    public class EdgeFaces : MonoBehaviour
    {
        class Mark { public RectTransform root, arrow; public HeroFace face; public int look = -1; public float size; }

        static EdgeFaces _here;
        static int _wanted = -1;
        readonly List<Mark> _marks = new List<Mark>();
        MatchManager _match;
        BrawlKit _kit;
        RectTransform _layer;
        Camera _cam;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Fresh() { _here = null; _wanted = -1; }

        /// <summary>A close camera is filming in this frame.</summary>
        public static void Want()
        {
            _wanted = Time.frameCount;
            if (_here != null) return;
            var match = FindFirstObjectByType<MatchManager>();
            var bars = match != null && match.hudRoot != null ? match.hudRoot.transform.Find("HealthBars") : null;
            if (bars == null) return;
            var go = new GameObject("Edge faces", typeof(RectTransform));
            go.layer = bars.gameObject.layer;
            var r = (RectTransform)go.transform;
            r.SetParent(bars, false);
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = r.offsetMax = Vector2.zero;
            _here = go.AddComponent<EdgeFaces>();
            _here._match = match;
            _here._layer = r;
            _here._kit = Resources.Load<BrawlKit>(BrawlKit.Path);
        }

        void LateUpdate()
        {
            int shown = 0;
            bool fights = _match != null && _kit != null && Time.frameCount - _wanted < 3 && (_match.MatchLive || _match.Mode == MatchMode.Brawl);
            if (_cam == null) _cam = Camera.main;
            if (fights && _cam != null)
                foreach (var f in Fighter.All)
                {
                    if (f.team != Team.Enemy || !f.IsAlive || f.IsDropping || f.safe) continue;
                    if (GameFeel.Instance != null && GameFeel.Instance.Far(f.transform.position)) continue;
                    if (!UiUtil.WorldToOverlay(_cam, _layer, f.transform.position + Vector3.up * 0.9f, out var at)) continue;
                    float half = _layer.rect.width * 0.5f;
                    if (Mathf.Abs(at.x) < half + 10f) continue;
                    Show(shown++, f, new Vector2(Mathf.Sign(at.x) * (half - 84f), Mathf.Clamp(at.y, _layer.rect.yMin + 560f, _layer.rect.yMax - 260f)));
                }
            for (int i = shown; i < _marks.Count; i++)
            {
                _marks[i].size = 0f;
                if (_marks[i].root.gameObject.activeSelf) _marks[i].root.gameObject.SetActive(false);
            }
        }

        void Show(int i, Fighter f, Vector2 at)
        {
            while (_marks.Count <= i) _marks.Add(Make());
            var m = _marks[i];
            if (!m.root.gameObject.activeSelf) m.root.gameObject.SetActive(true);
            if (m.look != f.Look) { m.look = f.Look; m.face.Show(Skins.Dress(f.Look)); }
            m.size = Mathf.MoveTowards(m.size, 1f, Time.unscaledDeltaTime * 7f);
            m.root.localScale = Vector3.one * m.size;
            m.root.anchoredPosition = at;
            m.arrow.localRotation = Quaternion.Euler(0f, 0f, at.x < 0f ? 180f : 0f);
        }

        Mark Make()
        {
            var red = new Color(1f, 0.32f, 0.3f);
            // the arrow turns around the face, so it always points out of the screen
            var m = new Mark { root = Box(transform, "Face") };
            m.arrow = Box(m.root, "Arrow");
            Part(m.arrow, "Tip", _kit.next, 40f, 62f, 0f, red);
            var field = Part(m.root, "Field", _kit.faceField, 88f, 0f, 0f, Color.white);
            field.gameObject.AddComponent<Mask>();
            var picture = Part(field.transform, "Picture", null, 88f, 0f, 0f, Color.white);
            picture.rectTransform.anchorMin = picture.rectTransform.anchorMax = picture.rectTransform.pivot = new Vector2(0.5f, 0f);
            picture.preserveAspect = true;
            picture.enabled = false;
            Part(m.root, "Ring", _kit.faceRing, 96f, 0f, -2f, red);
            m.face = m.root.gameObject.AddComponent<HeroFace>();
            m.face.picture = picture;
            return m;
        }

        RectTransform Box(Transform parent, string name)
        {
            var r = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            r.gameObject.layer = gameObject.layer;
            r.SetParent(parent, false);
            return r;
        }

        Image Part(Transform parent, string name, Sprite sprite, float size, float x, float y, Color color)
        {
            var r = Box(parent, name);
            r.sizeDelta = new Vector2(size, size);
            r.anchoredPosition = new Vector2(x, y);
            var im = r.gameObject.AddComponent<Image>();
            im.sprite = sprite;
            im.color = color;
            im.raycastTarget = false;
            im.preserveAspect = true;
            return im;
        }
    }
}
