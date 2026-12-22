using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace DawnOfPlay.HitMaster
{
    /// <summary>
    /// Over every knocked-out fighter: that they are coming back, and in how many seconds; or that they are out (2v2, when
    /// their team has no respawns left). The player's own countdown is the hero picker, so they only get one when they are out.
    /// </summary>
    public class ReturnTags : UiView
    {
        public MatchManager match;
        readonly List<RectTransform> _tags = new List<RectTransform>();
        Camera _cam;

        void LateUpdate()
        {
            int shown = 0;
            if (match != null && match.MatchLive)
            {
                if (_cam == null) _cam = Camera.main;
                foreach (var f in Fighter.All)
                {
                    if (f.IsAlive || (f == match.player && !match.IsOut(f))) continue;
                    Paint(Get(shown++), f);
                }
            }
            for (int i = shown; i < _tags.Count; i++)
                if (_tags[i].gameObject.activeSelf) _tags[i].gameObject.SetActive(false);
        }

        RectTransform Get(int index)
        {
            while (_tags.Count <= index)
            {
                var copy = (RectTransform)Instantiate(T("Tag"), transform);
                copy.name = "Tag" + _tags.Count;
                _tags.Add(copy);
            }
            var tag = _tags[index];
            if (!tag.gameObject.activeSelf)
            {
                tag.gameObject.SetActive(true);
                tag.localScale = Vector3.zero;
            }
            return tag;
        }

        void Paint(RectTransform tag, Fighter f)
        {
            string path = tag.name;
            bool gone = match.IsOut(f), foe = f.team == Team.Enemy;
            float left = match.SecondsDown(f, out float part);
            Txt(path + "/Name", f == match.player ? "YOU" : f.Champion != null ? f.Champion.displayName.ToUpperInvariant() : "");
            Txt(path + "/Note", f == match.player ? "ARE OUT!" : gone ? "IS OUT!" : "IS COMING BACK");
            Tint(path + "/Note", gone ? new Color(1f, 0.55f, 0.48f) : new Color(1f, 0.84f, 0.23f));
            Tint(path + "/Clock/Ring", gone ? new Color(0.4f, 0.44f, 0.6f) : foe ? new Color(1f, 0.36f, 0.32f) : new Color(0.3f, 0.7f, 1f));
            Txt(path + "/Clock/Number", gone ? "X" : Mathf.Max(1, Mathf.CeilToInt(left)).ToString());
            var ring = T(path + "/Clock/Ring");
            if (ring) ring.GetComponent<Image>().fillAmount = gone ? 1f : part;
            // each second lands with a small bump
            var number = T(path + "/Clock/Number");
            if (number) number.localScale = Vector3.one * (gone ? 1f : 1f + 0.35f * Mathf.Pow(Mathf.Clamp01((left - Mathf.Floor(left) - 0.65f) / 0.35f), 2f));

            tag.localScale = Vector3.one * Mathf.MoveTowards(tag.localScale.x, 1f, Time.unscaledDeltaTime * 6f);
            var layer = (RectTransform)transform;
            if (!UiUtil.WorldToOverlay(_cam, layer, f.transform.position + Vector3.up * 1.5f, out var at)) return;
            float edge = layer.rect.width * 0.5f - tag.sizeDelta.x * 0.5f - 12f;
            tag.anchoredPosition = new Vector2(Mathf.Clamp(at.x, -edge, edge), Mathf.Min(at.y, layer.rect.yMax - 290f));
        }
    }
}
