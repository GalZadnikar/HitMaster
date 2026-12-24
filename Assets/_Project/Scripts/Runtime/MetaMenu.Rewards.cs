using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace DawnOfPlay.HitMaster
{
    // Claiming: the reward bursts out of its cell and flies into the wallet, which counts up as it lands. Cards and packs
    // fly to a small bag that slides in under the wallet. The profile already holds everything from the first moment.
    public partial class MetaMenu
    {
        struct Claimed
        {
            public string cell;
            public PassRewardKind kind;
            public int amount;
            public Func<bool> take;
        }

        /// <summary>Coins and gems that are still flying: the wallet doesn't show them yet.</summary>
        int _coinsComing, _gemsComing;
        /// <summary>Cells whose check mark comes down later, in turn.</summary>
        readonly HashSet<string> _stampLater = new HashSet<string>();
        PassRewardKind _bagKind;
        int _bagAmount;
        float _bagUntil;
        Coroutine _bag;

        void ForgetClaims()
        {
            _coinsComing = _gemsComing = 0;
            _stampLater.Clear();
            _bag = null;
            _bagAmount = 0;
            Show("Top/Bag", false);
        }

        void PaintWallet()
        {
            Txt("Top/Coins/Amount", Mathf.Max(0, PlayerProfile.Coins - _coinsComing).ToString("N0"));
            Txt("Top/Gems/Amount", Mathf.Max(0, PlayerProfile.Gems - _gemsComing).ToString("N0"));
        }

        /// <summary>'take' books the reward; 'cell' is where it flies from and gets a check mark ("Done") if it has one.</summary>
        void Claim(string cell, PassRewardKind kind, int amount, Func<bool> take)
        {
            Hold(kind, amount);
            _stampLater.Add(cell);
            if (!take())
            {
                Land(kind, amount);
                _stampLater.Remove(cell);
                Refresh();
                return;
            }
            Reveal(new Claimed { cell = cell, kind = kind, amount = amount }, T(cell));
            if (kind != PassRewardKind.Coins && kind != PassRewardKind.Gems && !IsStar(kind)) Toast(PlayerProfile.RewardName(kind, amount));
        }

        void ClaimMany(List<Claimed> all, string view, string none)
        {
            var got = new List<Claimed>();
            foreach (var c in all)
            {
                Hold(c.kind, c.amount);
                _stampLater.Add(c.cell);
                if (c.take()) got.Add(c);
                else
                {
                    Land(c.kind, c.amount);
                    _stampLater.Remove(c.cell);
                }
            }
            if (got.Count == 0) { Toast(none); return; }
            Refresh();
            StartCoroutine(RevealAll(got, view));
        }

        IEnumerator RevealAll(List<Claimed> got, string view)
        {
            var total = new Dictionary<PassRewardKind, int>();
            var window = T(view) as RectTransform;
            float gap = Mathf.Clamp(1.4f / got.Count, 0.09f, 0.22f);
            var stars = new List<Claimed>();
            foreach (var c in got)
            {
                Reveal(c, T(c.cell), window);
                if (IsStar(c.kind)) stars.Add(c);
                else total[c.kind] = (total.TryGetValue(c.kind, out int had) ? had : 0) + c.amount;
                float until = Time.unscaledTime + gap;
                while (Time.unscaledTime < until) yield return null;
            }
            string line = "";
            foreach (var g in total) line += (line == "" ? "" : "   ") + PlayerProfile.RewardName(g.Key, g.Value);
            if (line != "") Toast(line);
            if (stars.Count > 0) yield return ShowStars(stars);
        }

        void Reveal(Claimed c, Transform cell, RectTransform window = null)
        {
            _stampLater.Remove(c.cell);
            var fly = RewardFly.Instance;
            var done = T(c.cell + "/Done");
            if (done != null)
            {
                Show(c.cell + "/Shade", true);
                Show(c.cell + "/Done", true);
                if (fly != null) fly.Stamp(done);
            }
            Haptics.Play(HapticKind.Medium);
            if (fly == null || cell == null) { Land(c.kind, c.amount); return; }
            if (IsStar(c.kind)) { if (window == null) fly.Flash(cell as RectTransform); return; } // shown on its own, see ShowStars
            var icon = cell.Find("Icon");
            Vector3 from = (icon != null ? icon : cell).position;
            if (_tab == Quests) PaintQuests(); // there the check mark replaces the reward
            if (window != null)
            {
                // out of the list's sight: it comes from the nearest edge
                Vector2 p = window.InverseTransformPoint(from);
                bool seen = window.rect.Contains(p);
                p.y = Mathf.Clamp(p.y, window.rect.yMin, window.rect.yMax);
                from = window.TransformPoint(p);
                if (seen) fly.Flash(cell as RectTransform);
            }
            else fly.Flash(cell as RectTransform);
            Send(c.kind, c.amount, from);
        }

        /// <summary>Flies 'amount' from a place into the wallet or the bag. The amount must be held back first (Hold).</summary>
        void Send(PassRewardKind kind, int amount, Vector3 from)
        {
            bool coins = kind == PassRewardKind.Coins, gems = kind == PassRewardKind.Gems;
            if (!coins && !gems) OpenBag(kind);
            int count = RewardFly.CountFor(amount), rest = amount;
            RewardFly.Instance.Send(Icon(kind), from, T(coins ? "Top/Coins/Icon" : gems ? "Top/Gems/Icon" : "Top/Bag/Icon"), count, 92f, left =>
            {
                int part = left == 0 ? rest : Mathf.Min(rest, Mathf.CeilToInt(amount / (float)count));
                rest -= part;
                Land(kind, part);
            });
        }

        void Hold(PassRewardKind kind, int amount)
        {
            if (kind == PassRewardKind.Coins) _coinsComing += amount;
            else if (kind == PassRewardKind.Gems) _gemsComing += amount;
        }

        void Land(PassRewardKind kind, int amount)
        {
            if (this == null) return;
            if (kind == PassRewardKind.Coins) _coinsComing = Mathf.Max(0, _coinsComing - amount);
            else if (kind == PassRewardKind.Gems) _gemsComing = Mathf.Max(0, _gemsComing - amount);
            else if (isActiveAndEnabled && !IsStar(kind))
            {
                _bagAmount += amount;
                _bagUntil = Time.unscaledTime + 1.3f;
                Txt("Top/Bag/Amount", "+" + _bagAmount);
            }
            PaintWallet();
        }

        void OpenBag(PassRewardKind kind)
        {
            if (_bag == null || kind != _bagKind) _bagAmount = 0;
            _bagKind = kind;
            _bagUntil = Time.unscaledTime + 2.2f;
            Pic("Top/Bag/Icon", Icon(kind));
            Txt("Top/Bag/Amount", _bagAmount > 0 ? "+" + _bagAmount : "");
            if (_bag == null && isActiveAndEnabled) _bag = StartCoroutine(BagShown());
        }

        IEnumerator BagShown()
        {
            var bag = T("Top/Bag") as RectTransform;
            if (bag == null) yield break;
            float out01 = 0f;
            Vector2 rest = new Vector2(-150f, -172f);
            Show("Top/Bag", true);
            while (true)
            {
                bool stay = Time.unscaledTime < _bagUntil;
                out01 = Mathf.MoveTowards(out01, stay ? 1f : 0f, Time.unscaledDeltaTime / 0.18f);
                float k = 1f - (1f - out01) * (1f - out01);
                bag.anchoredPosition = rest + Vector2.right * (420f * (1f - k));
                if (!stay && out01 <= 0f) break;
                yield return null;
            }
            Show("Top/Bag", false);
            _bagAmount = 0;
            _bag = null;
        }

        // ---- small helpers for "there is something here"

        void Alive(string path, bool on)
        {
            var t = T(path);
            if (t && t.TryGetComponent<UiAlive>(out var alive)) alive.on = on;
        }

        /// <summary>A plate's two colours (Tint makes both the same).</summary>
        void Paint(string path, Color top, Color low)
        {
            var t = T(path);
            if (!t || !t.TryGetComponent<UiShape>(out var plate)) return;
            plate.bottom = low;
            plate.color = top;
            plate.SetVerticesDirty();
        }

        /// <summary>"No": the thing shakes its head.</summary>
        void Refuse(string path, string why)
        {
            Toast(why);
            Haptics.Play(HapticKind.Light);
            if (T(path) is RectTransform t && isActiveAndEnabled) StartCoroutine(Shake(t));
        }

        static IEnumerator Shake(RectTransform what)
        {
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.35f)
            {
                what.localRotation = Quaternion.Euler(0f, 0f, 3.2f * Mathf.Sin(t * Mathf.PI * 6f) * (1f - t));
                yield return null;
            }
            what.localRotation = Quaternion.identity;
        }

        // ---- card packs: torn open on screen

        void OpenPack()
        {
            if (PlayerProfile.Packs <= 0)
            {
                int left = PlayerProfile.PackEvery - PlayerProfile.PackProgress;
                Toast("Finish " + left + " more duel" + (left == 1 ? "" : "s") + " for a pack");
                return;
            }
            if (_tearing) return;
            if (packOpening != null) { StartCoroutine(Tear()); return; }
            var got = PlayerProfile.OpenPacks(Selected, 1, out int coins);
            string body = "";
            for (int i = 0; i < got.Length && i < Champions.Count; i++)
                if (got[i] > 0)
                    body += Champions.Get(i).displayName.ToUpperInvariant() + "   <color=#6FE3FF>+" + got[i] + " cards</color>" +
                            (PlayerProfile.EnoughCards(i) ? "   <color=#4BE06A>UPGRADE!</color>" : "") + "\n";
            if (coins > 0) body += "Coins   <color=#FFD63A>+" + coins + "</color>\n";
            bool more = PlayerProfile.Packs > 0;
            Popup("PACK OPENED", body.TrimEnd('\n'), more ? "OPEN NEXT" : "GREAT", more ? (Action)OpenPack : null);
        }

        bool _tearing;
        RewardOpening _opening;

        /// <summary>
        /// Opens one pack or several in the profile and lists what was in them, every hero once: the coins, cards for locked heroes, then
        /// the player's own, the biggest last.
        /// </summary>
        List<RewardOpening.Drop> Unpack(int packs)
        {
            var got = PlayerProfile.OpenPacks(Selected, packs, out int coins);
            var drops = new List<RewardOpening.Drop>();
            for (int i = 0; i < got.Length && i < Champions.Count; i++)
                if (got[i] > 0) drops.Add(RewardOpening.Drop.Cards(i, got[i]));
            drops.Sort((a, b) => a.locked != b.locked ? (a.locked ? -1 : 1) : a.quantity.CompareTo(b.quantity));
            if (coins > 0) drops.Insert(0, new RewardOpening.Drop(packOpening.skin.coins, "Coins", coins));
            return drops;
        }

        void PrepareOpening()
        {
            if (_opening != null) return;
            _opening = Instantiate(packOpening, new Vector3(0f, 400f, 0f), Quaternion.identity);
            _opening.preview = false;
            _opening.startWithPack = true;
        }

        IEnumerator Tear()
        {
            _tearing = true;
            yield return null; // the tap that opened it must not tear it too
            PrepareOpening();
            ShowMenu(false);
            bool opened = false;
            do
            {
                // nothing is taken out of the profile before a pack is torn: until then the player can go back
                bool done = false;
                _opening.gameObject.SetActive(true);
                _opening.PresentPacks(PlayerProfile.Packs, packs => { opened = true; return Unpack(packs); }, () => done = true);
                while (!done && _opening != null && _opening.gameObject.activeSelf) yield return null;
            }
            while (_opening != null && _opening.Again && PlayerProfile.Packs > 0);
            yield return null;
            StopTearing();
            Refresh();
            if (opened && PlayerProfile.CanUpgrade(Selected)) Toast(Champions.Get(Selected).displayName + (PlayerProfile.NextIsBoost(Selected) ? " can get a power-up!" : " can be upgraded!"));
        }

        void ShowMenu(bool on) => GetComponentInParent<Canvas>(true).rootCanvas.enabled = on;

        /// <summary>Back to the menu; also when a match starts in the middle of it (the host pressed PLAY).</summary>
        void StopTearing()
        {
            if (!_tearing) return;
            _tearing = false;
            if (_opening != null) _opening.gameObject.SetActive(false);
            ShowMenu(true);
        }
    }
}
