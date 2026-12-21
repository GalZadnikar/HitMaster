using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DawnOfPlay.HitMaster
{
    /// <summary>A label that is either a UI Text or a TextMeshPro text (whichever is assigned).</summary>
    [Serializable]
    public struct UiLabel
    {
        public Text text;
        public TMP_Text tmp;

        public void Set(string value)
        {
            if (text != null) text.text = value;
            if (tmp != null) tmp.text = value;
        }

        public void SetColor(Color color)
        {
            if (text != null) text.color = color;
            if (tmp != null) tmp.color = color;
        }

        public void SetActive(bool on)
        {
            if (text != null) text.gameObject.SetActive(on);
            if (tmp != null) tmp.gameObject.SetActive(on);
        }
    }

    /// <summary>
    /// Shows the player's rank (see PlayerRank): league name, trophies and how far it is to the next league.
    /// In the menu it shows the current rank; on the result screen it counts from the old rank to the new one.
    /// </summary>
    public class RankBadge : MonoBehaviour
    {
        public UiLabel league;
        public UiLabel trophies;
        [Tooltip("\"120 / 150\": trophies and where the next league starts.")]
        public UiLabel range;
        [Tooltip("Result screen: \"+30\", \"-15\" or \"FRIENDLY\".")]
        public UiLabel delta;
        [Tooltip("Tinted in the league's colour.")]
        public Graphic[] leagueTint = new Graphic[0];
        [Tooltip("Progress to the next league: its right anchor moves from 0 to 1.")]
        public RectTransform fill;
        [Tooltip("Bounces when the trophies change.")]
        public RectTransform icon;

        [Tooltip("Show the current rank whenever this turns on (menu). Off on the result screen, which is told what to show.")]
        public bool showCurrent = true;
        public float countDelay = 0.6f;
        public float countTime = 0.8f;
        public Color gainColor = new Color(0.45f, 1f, 0.5f);
        public Color lossColor = new Color(1f, 0.42f, 0.36f);
        public Color neutralColor = new Color(0.75f, 0.85f, 0.96f);

        void OnEnable()
        {
            PlayerRank.Changed += OnChanged;
            if (showCurrent) Show(PlayerRank.Trophies);
        }

        void OnDisable() => PlayerRank.Changed -= OnChanged;

        void OnChanged()
        {
            if (showCurrent) Show(PlayerRank.Trophies);
        }

        /// <summary>Shows a rank as it is, no animation.</summary>
        public void Show(int value)
        {
            StopAllCoroutines();
            if (icon != null) icon.localScale = Vector3.one;
            delta.SetActive(false);
            Paint(value);
        }

        /// <summary>A match that changed nothing (friends, 2v2 with friends...).</summary>
        public void ShowFriendly(int value)
        {
            Show(value);
            delta.SetActive(true);
            delta.Set("FRIENDLY");
            delta.SetColor(neutralColor);
        }

        /// <summary>Result screen: starts at the rank before the match and counts to the rank after it.</summary>
        public void Animate(int before, int after)
        {
            StopAllCoroutines();
            Paint(before);
            int change = after - before;
            delta.SetActive(true);
            delta.Set(change > 0 ? "+" + change : change < 0 ? "\u2212" + -change : "\u00b10");
            delta.SetColor(change > 0 ? gainColor : change < 0 ? lossColor : neutralColor);
            if (change != 0 && isActiveAndEnabled) StartCoroutine(Count(before, after));
        }

        IEnumerator Count(int before, int after)
        {
            float wait = countDelay;
            while (wait > 0f)
            {
                wait -= Time.unscaledDeltaTime;
                yield return null;
            }
            int leagueBefore = PlayerRank.LeagueIndex(before);
            float t = 0f;
            while (t < 1f)
            {
                t = Mathf.Min(1f, t + Time.unscaledDeltaTime / Mathf.Max(0.05f, countTime));
                float eased = 1f - (1f - t) * (1f - t);
                Paint(Mathf.RoundToInt(Mathf.Lerp(before, after, eased)));
                if (icon != null) icon.localScale = Vector3.one * (1f + 0.18f * Mathf.Sin(t * Mathf.PI));
                yield return null;
            }
            Paint(after);
            if (icon != null) icon.localScale = Vector3.one;

            int leagueAfter = PlayerRank.LeagueIndex(after);
            if (leagueAfter != leagueBefore)
            {
                // a new league: say so, with a bigger bounce
                delta.Set((leagueAfter > leagueBefore ? "UP TO " : "DOWN TO ") + PlayerRank.Leagues[leagueAfter].name.ToUpperInvariant() + "!");
                delta.SetColor(leagueAfter > leagueBefore ? PlayerRank.Leagues[leagueAfter].color : lossColor);
                float p = 0f;
                while (p < 1f)
                {
                    p += Time.unscaledDeltaTime / 0.5f;
                    float s = 1f + 0.35f * Mathf.Sin(Mathf.Clamp01(p) * Mathf.PI);
                    transform.localScale = Vector3.one * s;
                    yield return null;
                }
                transform.localScale = Vector3.one;
            }
        }

        void Paint(int value)
        {
            var l = PlayerRank.LeagueOf(value);
            PlayerRank.Range(value, out int from, out int to);
            league.Set(l.name.ToUpperInvariant());
            trophies.Set(value.ToString("N0"));
            range.Set(to > from ? value.ToString("N0") + " / " + to.ToString("N0") : value.ToString("N0"));
            for (int i = 0; i < leagueTint.Length; i++)
                if (leagueTint[i] != null) leagueTint[i].color = l.color;
            if (fill != null) fill.anchorMax = new Vector2(Mathf.Max(0.04f, PlayerRank.Progress01(value)), fill.anchorMax.y);
        }
    }
}
