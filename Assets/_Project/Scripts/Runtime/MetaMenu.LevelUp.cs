using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DawnOfPlay.HitMaster
{
    // Upgrading a hero. The cards and coins fly into him, he shakes, and then it bursts: the new level slams in, power, health
    // and damage count up. When the level brings a power-up (Boosts) the screen goes dark, its lock breaks, and the player picks
    // one of two right there. A tap jumps ahead at any time. The screen is made by ProLevelUp (HitMaster > Refresh Upgrade Screens).
    public partial class MetaMenu
    {
        [Header("Upgrading")]
        [Tooltip("Effects around the hero: a normal upgrade, and one that brings a power-up.")]
        public GameObject[] levelEffects = new GameObject[0];
        public GameObject[] powerEffects = new GameObject[0];
        [Tooltip("The upgrade button when the upgrade brings a power-up.")]
        public Sprite purpleButton;

        const string Info = "LevelUp/Info/", Gift = "LevelUp/Gift";
        const float ChargeTime = 1.15f;
        static readonly Color Golden = new Color(1f, 0.84f, 0.23f), Orange = new Color(1f, 0.52f, 0.1f), Violet = new Color(0.76f, 0.36f, 1f), Pink = new Color(1f, 0.45f, 0.85f);

        struct Numbers { public int level, power; public float health, hit; }

        bool _leveling, _tapped, _leave, _toBox, _choosing;
        int _took;
        /// <summary>The menu camera: below 1 = closer to the hero. And how hard it shakes, 0 to 1.</summary>
        float _zoom = 1f, _jolt;
        AudioSource _sound;
        readonly List<GameObject> _effects = new List<GameObject>();

        void WireLevelUp()
        {
            Click("LevelUp/Tap", TapLevelUp);
            Click(Gift + "/O0", () => Take(1));
            Click(Gift + "/O1", () => Take(2));
            Click(Gift + "/Ok", () => { _toBox = true; _tapped = true; });
        }

        static Numbers NumbersOf(int hero)
        {
            var def = Champions.Get(hero);
            var with = PlayerProfile.LoadoutOf(hero);
            var mods = Boosts.Mods(def, with);
            float scale = PlayerProfile.StatScale(with.level);
            return new Numbers { level = with.level, power = PlayerProfile.PowerAt(with.level), health = def.health * mods.health * scale, hit = def.damage * mods.damage * scale };
        }

        /// <summary>A tap anywhere, or the phone's back button.</summary>
        void TapLevelUp()
        {
            _tapped = true;
        }

        void Take(int option)
        {
            if (!_leveling) return;
            if (_choosing) { if (_took == 0) _took = option; }
            else _tapped = true;
        }

        // ---- little helpers

        /// <summary>A hiccup must not swallow a part of the show.</summary>
        static float Dt => Mathf.Min(Time.unscaledDeltaTime, 0.05f);
        CanvasGroup Group(string path)
        {
            var t = T(path);
            if (!t) return null;
            return t.TryGetComponent<CanvasGroup>(out var g) ? g : t.gameObject.AddComponent<CanvasGroup>();
        }
        void Fade(string path, float alpha) { var g = Group(path); if (g) g.alpha = Mathf.Clamp01(alpha); }
        void Glare(string path, Color color, float alpha) { var t = T(path); if (t && t.TryGetComponent<Graphic>(out var g)) { color.a = Mathf.Clamp01(alpha); g.color = color; } }
        void Size(string path, float scale) { var t = T(path); if (t) t.localScale = Vector3.one * Mathf.Max(0.001f, scale); }
        void Place(string path, Vector2 at) { if (T(path) is RectTransform r) r.anchoredPosition = at; }
        /// <summary>Comes in from nothing, a little too big, and settles.</summary>
        static float Pop(float t) { t = Mathf.Clamp01(t); return 1f + 2.4f * Mathf.Pow(t - 1f, 3f) + 1.4f * Mathf.Pow(t - 1f, 2f); }
        /// <summary>Falls onto its place from close to the eye.</summary>
        static float Slam(float t) => t <= 0f ? 0.001f : t < 1f ? Mathf.Lerp(3f, 0.93f, t * t) : 1f - 0.07f * Mathf.Exp(-(t - 1f) * 4f);
        static float Ease(float t) { t = 1f - Mathf.Clamp01(t); return 1f - t * t * t; }

        Quaternion Jolt()
        {
            if (_jolt <= 0f) return Quaternion.identity;
            float a = _jolt * _jolt * 1.5f, t = Time.unscaledTime;
            return Quaternion.Euler(Mathf.Sin(t * 71f) * a, Mathf.Cos(t * 63f) * a, Mathf.Sin(t * 57f) * a);
        }

        void Sound(AudioClip clip, float volume = 0.55f, float pitch = 1f)
        {
            if (clip == null) return;
            if (_sound == null) { _sound = gameObject.AddComponent<AudioSource>(); _sound.playOnAwake = false; }
            _sound.pitch = pitch;
            _sound.PlayOneShot(clip, volume);
        }

        void Burst(Vector2 at, Color a, Color b)
        {
            Place("LevelUp/Burst", at);
            var t = T("LevelUp/Burst");
            if (t && t.TryGetComponent<UiBurst>(out var burst)) burst.Fire(a, b);
        }

        void Effects(GameObject[] all)
        {
            if (Hero == null) return;
            foreach (var prefab in all)
            {
                if (prefab == null) continue;
                var go = Instantiate(prefab, Hero.transform.position, Quaternion.identity, stage != null ? stage.transform : null);
                _effects.Add(go);
                Destroy(go, 4f);
            }
        }

        /// <summary>Everything back as it was; also when a match starts in the middle of it.</summary>
        void StopLevelUp()
        {
            Show("LevelUp", false);
            foreach (var go in _effects) if (go != null) Destroy(go);
            _effects.Clear();
            _zoom = 1f;
            _jolt = 0f;
            if (_leveling)
            {
                Fade("Hero", 1f);
                Fade("Top", 1f);
            }
            _leveling = _choosing = _picking = false;
        }

        // ------------------------------------------------------------------ the upgrade

        IEnumerator LevelUp(int hero, Numbers was)
        {
            var def = Champions.Get(hero);
            var now = NumbersOf(hero);
            int step = Boosts.StepAt(now.level), bonus = step < 0 ? BoxBonuses.NewAt(def, now.level) : -1;
            Color bright = step >= 0 ? Violet : Golden, deep = step >= 0 ? Pink : Orange;
            _leveling = true;
            _tapped = _toBox = _choosing = false;
            var layer = (RectTransform)T("LevelUp");
            if (!layer) { StopLevelUp(); yield break; }
            Show("LevelUp", true);
            Show(Gift, false);
            Show("LevelUp/Hint", false);
            Fade("LevelUp", 1f);
            Fade("LevelUp/Info", 0f);
            Fade("LevelUp/Shade", 0f);
            Glare("LevelUp/Dark", new Color(0.05f, 0.02f, 0.16f), 0f);
            Glare("LevelUp/Flash", Color.white, 0f);
            Glare("LevelUp/Ring", Color.white, 0f);
            var core = Vector2.zero;
            if (Hero != null) UiUtil.WorldToOverlay(_view, layer, Hero.transform.position + Vector3.up * 1.05f, out core);
            Place("LevelUp/Core", core);
            Place("LevelUp/Glow", core);
            Place("LevelUp/Ring", core);

            // ---- cards and coins race into the hero, who can hardly hold it
            var fly = RewardFly.Instance;
            if (fly != null)
            {
                fly.Send(cardIcon, T("Hero/Upgrade/Cards/Icon").position, T("LevelUp/Core"), 7, 108f);
                fly.Send(coinIcon, T("Hero/Upgrade/Coins/Icon").position, T("LevelUp/Core"), 7, 88f);
            }
            if (packOpening != null) Sound(packOpening.windup, 0.6f);
            Haptics.Play(HapticKind.Light);
            for (float t = 0f; t < ChargeTime && !_tapped; t += Dt)
            {
                float k = t / ChargeTime;
                Fade("Hero", 1f - (t - 0.1f) / 0.22f);
                Fade("LevelUp/Shade", k * 1.5f);
                Glare("LevelUp/Glow", Color.Lerp(bright, Color.white, 0.35f), 0.8f * k * k);
                Size("LevelUp/Glow", Mathf.Lerp(0.35f, 1.15f, k) * (1f + 0.07f * k * Mathf.Sin(t * 44f)));
                _zoom = Mathf.Lerp(1f, 0.88f, k * k);
                _jolt = 0.55f * k * k;
                yield return null;
            }

            // ---- the burst
            _tapped = false;
            _jolt = 1f;
            Fade("Hero", 0f);
            Fade("LevelUp/Shade", 1f);
            Fade("LevelUp/Info", 1f);
            Effects(step >= 0 ? powerEffects : levelEffects);
            Burst(core, bright, deep);
            if (Hero != null) Hero.Punch(0.42f, 0.55f);
            CheerNow();
            Haptics.Play(HapticKind.Heavy);
            if (packOpening != null)
            {
                Sound(packOpening.burst, 0.7f, 1.1f);
                Sound(packOpening.impact, 0.6f);
            }
            WriteLevelUp(def, was, now, step, bonus);
            const float settled = 1.3f;
            bool more = step >= 0 || bonus >= 0;
            int ticks = 0;
            for (float t = 0f; ; t += Dt)
            {
                if (_tapped)
                {
                    _tapped = false;
                    if (t >= settled) break;
                    t = settled;
                }
                if (more && t >= settled + 0.75f) break;
                Fade("Top", 1f - t / 0.15f);
                Glare("LevelUp/Flash", Color.white, 0.5f * Mathf.Pow(1f - Mathf.Clamp01(t / 0.3f), 2f));
                Glare("LevelUp/Ring", Color.Lerp(bright, Color.white, 0.6f), 1f - Ease(t / 0.55f));
                Size("LevelUp/Ring", 0.4f + 2.3f * Ease(t / 0.55f));
                Glare("LevelUp/Glow", Color.Lerp(bright, Color.white, 0.35f), 0.5f * (1f - Mathf.Clamp01(t / 0.7f)));
                _zoom = 1f - 0.12f * Mathf.Exp(-6f * t) * Mathf.Cos(11f * t);
                _jolt = Mathf.MoveTowards(_jolt, 0f, Dt * 1.8f);
                PaintLevelUp(t, was, now, ref ticks);
                Show("LevelUp/Hint", !more && t >= settled);
                Fade("LevelUp/Hint", 0.55f + 0.45f * Mathf.Cos((t - settled) * 5f));
                yield return null;
            }
            _zoom = 1f;
            _jolt = 0f;
            Show("LevelUp/Hint", false);
            Glare("LevelUp/Glow", Color.white, 0f);

            if (more) yield return Unwrap(hero, def, step, bonus);

            // ---- back to the hero's page
            for (float t = 0f; t < 1f; t += Dt / 0.2f)
            {
                Fade("LevelUp", 1f - t);
                Fade("Hero", t);
                Fade("Top", t);
                yield return null;
            }
            bool box = _toBox && bonus >= 0;
            StopLevelUp();
            Refresh();
            if (step >= 0 && Boosts.Chosen(def, PlayerProfile.LoadoutOf(hero), step) > 0) Wear(step);
            if (box) OpenBox();
        }

        /// <summary>A power-up that is open but was never picked: it is opened now, like the one an upgrade brings.</summary>
        IEnumerator PickWaiting(int hero, int step)
        {
            var def = Champions.Get(hero);
            if (!T("LevelUp")) yield break;
            _leveling = true;
            _tapped = _toBox = _choosing = false;
            Show("LevelUp", true);
            Show("LevelUp/Hint", false);
            Fade("LevelUp", 1f);
            Fade("LevelUp/Info", 0f);
            Fade("LevelUp/Shade", 0f);
            foreach (string light in new[] { "Glow", "Dark", "Flash", "Ring" }) Glare("LevelUp/" + light, Color.white, 0f);
            Haptics.Play(HapticKind.Medium);
            var opening = StartCoroutine(Unwrap(hero, def, step, -1));
            for (float t = 0f; t < 1f; t += Dt / 0.2f)
            {
                Fade("Hero", 1f - t);
                Fade("Top", 1f - t);
                yield return null;
            }
            Fade("Hero", 0f);
            Fade("Top", 0f);
            yield return opening;
            for (float t = 0f; t < 1f; t += Dt / 0.2f)
            {
                Fade("LevelUp", 1f - t);
                Fade("Hero", t);
                Fade("Top", t);
                yield return null;
            }
            StopLevelUp();
            Refresh();
            if (Boosts.Chosen(def, PlayerProfile.LoadoutOf(hero), step) > 0) Wear(step);
        }

        void WriteLevelUp(ChampionDef def, Numbers was, Numbers now, int step, int bonus)
        {
            Txt(Info + "Name", def.displayName.ToUpperInvariant());
            Txt(Info + "Title", now.level >= PlayerProfile.MaxLevel ? "MAX LEVEL!" : "LEVEL " + now.level + "!");
            Txt(Info + "Power/Gain", "+" + (now.power - was.power));
            for (int i = 0; i < 2; i++)
            {
                float a = i == 0 ? was.health : was.hit, b = i == 0 ? now.health : now.hit;
                string format = i == 0 ? "0" : "0.#";
                Txt(Info + "S" + i + "/Old", a.ToString(format));
                Txt(Info + "S" + i + "/Gain/Label", "+" + (i == 0 ? Mathf.Round(b) - Mathf.Round(a) : b - a).ToString(format));
            }
            int next = Boosts.NextStepLevel(now.level);
            Show(Info + "Next", step < 0 && bonus < 0 && next > 0);
            Txt(Info + "Next/Label", next == now.level + 1 ? "POWER-UP WITH THE NEXT LEVEL!" : "NEXT POWER-UP AT LEVEL " + next);
        }

        /// <summary>One thing after the other: level, power, the new bar, health, damage.</summary>
        void PaintLevelUp(float t, Numbers was, Numbers now, ref int ticks)
        {
            Size(Info + "Title", Slam((t - 0.02f) / 0.17f));
            Size(Info + "Name", Pop((t - 0.16f) / 0.22f));
            Size(Info + "Power", Pop((t - 0.2f) / 0.24f));
            float counted = Ease((t - 0.34f) / 0.4f);
            Txt(Info + "Power/Number", Mathf.RoundToInt(Mathf.Lerp(was.power, now.power, counted)).ToString());
            Size(Info + "Power/Gain", Pop((t - 0.72f) / 0.2f));
            Size(Info + "Pips", Pop((t - 0.26f) / 0.24f));
            for (int i = 0; i < PlayerProfile.MaxLevel; i++)
            {
                bool full = i < was.level || (i < now.level && t > 0.5f), fresh = i >= was.level && i < now.level;
                Tint(Info + "Pips/P" + i, full ? new Color(0.86f, 0.36f, 1f) : new Color(0.13f, 0.12f, 0.33f));
                Tint(Info + "Pips/P" + i + "/Star", full ? Color.white : new Color(0.5f, 0.46f, 0.74f));
                if (fresh) Size(Info + "Pips/P" + i, t > 0.5f ? 1f + 1.3f * Mathf.Exp(-9f * (t - 0.5f)) : 1f);
            }
            for (int i = 0; i < 2; i++)
            {
                string row = Info + "S" + i;
                float at = 0.56f + i * 0.17f, k = Ease((t - at) / 0.22f), grown = Ease((t - at - 0.16f) / 0.3f);
                Fade(row, k * 1.4f);
                if (T(row) is RectTransform r) r.anchoredPosition = new Vector2((i == 0 ? -760f : 760f) * (1f - k), r.anchoredPosition.y);
                float a = i == 0 ? was.health : was.hit, b = i == 0 ? now.health : now.hit;
                Txt(row + "/New", Mathf.Lerp(a, b, grown).ToString(i == 0 ? "0" : "0.#"));
                Size(row + "/New", 1f + 0.22f * Mathf.Sin(grown * Mathf.PI));
                Size(row + "/Gain", Pop((t - at - 0.4f) / 0.2f));
            }
            Size(Info + "Next", Pop((t - 1.1f) / 0.24f));
            // a small click for each part that lands
            float[] beats = { 0.5f, 0.74f, 0.96f, 1.13f };
            if (ticks < beats.Length && t >= beats[ticks])
            {
                if (packOpening != null) Sound(packOpening.chime, 0.4f, 1f + 0.14f * ticks);
                Haptics.Play(HapticKind.Light);
                ticks++;
            }
        }

        // ------------------------------------------------------------------ what the level brings

        /// <summary>A power-up (step) or a new bonus for the boxes: the lock shakes, breaks, and there it is.</summary>
        IEnumerator Unwrap(int hero, ChampionDef def, int step, int bonus)
        {
            var options = step >= 0 ? Boosts.Of(def, step) : null;
            bool pick = options != null && options.Length > 1, ulti = step == Boosts.UltiStep && !def.noUlti;
            Color bright = step >= 0 ? Violet : new Color(0.3f, 0.75f, 1f);
            const string badge = Gift + "/Badge";
            _tapped = _leave = false;
            _took = 0;
            Show(Gift, true);
            Fade(Gift, 1f);
            Txt(Gift + "/Title", ulti ? "ULTI UNLOCKED!" : step >= 0 ? "NEW POWER-UP!" : "NEW BOX BOOST!");
            Txt(Gift + "/Sub", ulti ? (pick ? "PICK YOUR STRONGEST THROW" : "YOUR STRONGEST THROW") : pick ? "PICK ONE" : step >= 0 ? "IT WORKS IN EVERY MATCH NOW" : "PUT IT INTO ONE OF YOUR BOXES");
            Txt(Gift + "/Note", pick ? "You can switch later, for free." : "");
            Size(Gift + "/Title", 0f);
            Size(Gift + "/Sub", 0f);
            Fade(Gift + "/Note", 0f);
            Show(Gift + "/O0", true);
            Show(Gift + "/O1", pick);
            Place(Gift + "/O0", new Vector2(pick ? -236f : 0f, OptionY));
            Place(Gift + "/O1", new Vector2(236f, OptionY));
            Size(Gift + "/O0", 0f);
            Size(Gift + "/O1", 0f);
            Fade(Gift + "/O0", 1f);
            Fade(Gift + "/O1", 1f);
            if (options != null) for (int i = 0; i < options.Length; i++)
                {
                    PaintOption(Gift + "/O" + i, options[i], i, ulti, false, false);
                    Show(Gift + "/O" + i + "/Pick", pick);
                    Txt(Gift + "/O" + i + "/Pick/Label", "PICK");
                }
            else
            {
                var type = BoxBonuses.Choices(def)[bonus];
                PaintOption(Gift + "/O0", null, 0, false, false, false);
                Pic(Gift + "/O0/Icon", BonusIcon(type, def));
                Tint(Gift + "/O0/Icon", BonusColor(type, def));
                Txt(Gift + "/O0/Name", BoxBonuses.Name(type, def));
                Txt(Gift + "/O0/Body", Hero != null ? BoxBonuses.Text(type, def, Hero) : "");
            }
            Txt(Gift + "/Ok/Label", step >= 0 ? "GREAT!" : "MY BOXES");
            Size(Gift + "/Ok", 0f);
            Show(Gift + "/Ok", !pick);
            Show(badge + "/On", false);
            Show(badge + "/Lock", true);
            Pic(badge + "/Icon", step < 0 ? boxIcon : ulti ? BoostIcon(options[0]) : boostStar);
            Tint(badge + "/Icon", new Color(0.35f, 0.38f, 0.55f));
            Glare(Gift + "/Rays", bright, 0f);
            Glare(Gift + "/Glow", bright, 0f);
            Place(badge + "/Lock", new Vector2(0f, LockY));
            T(badge + "/Lock").localRotation = Quaternion.identity;

            // ---- something wants to get out
            if (packOpening != null) Sound(packOpening.windup, 0.7f, 1.15f);
            const float hold = 0.85f;
            float tick = 0f;
            for (float t = 0f; t < hold && !_tapped; t += Dt)
            {
                float k = t / hold;
                Fade("LevelUp/Info", 1f - t / 0.18f);
                Glare("LevelUp/Dark", new Color(0.05f, 0.02f, 0.16f), 0.9f * Mathf.Clamp01(t / 0.25f));
                Place(badge, new Vector2(0f, 90f));
                Size(badge, 2f * Pop(t / 0.3f) + 0.35f * k * k);
                T(badge).localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 48f) * 11f * k * k);
                Glare(Gift + "/Glow", bright, 0.75f * k * k);
                Size(Gift + "/Glow", 0.5f + 0.5f * k);
                if ((tick -= Dt) <= 0f) { tick = Mathf.Lerp(0.16f, 0.05f, k); Haptics.Play(HapticKind.Light); }
                yield return null;
            }

            // ---- the lock breaks
            _tapped = false;
            Fade("LevelUp/Info", 0f);
            Glare("LevelUp/Dark", new Color(0.05f, 0.02f, 0.16f), 0.9f);
            Show(badge + "/On", true);
            Tint(badge + "/Icon", Color.white);
            T(badge).localRotation = Quaternion.identity;
            Place("LevelUp/Ring", new Vector2(0f, 90f));
            Burst(new Vector2(0f, 90f), Golden, bright);
            Haptics.Play(HapticKind.Heavy);
            if (packOpening != null)
            {
                Sound(packOpening.burst, 0.75f);
                Sound(packOpening.fanfare, 0.5f);
            }
            _choosing = pick;
            bool dealt = false;
            for (float t = 0f; ; t += Dt)
            {
                Glare("LevelUp/Flash", Color.white, 0.42f * Mathf.Pow(1f - Mathf.Clamp01(t / 0.3f), 2f));
                Glare("LevelUp/Ring", Color.Lerp(bright, Color.white, 0.6f), 1f - Ease(t / 0.5f));
                Size("LevelUp/Ring", 0.4f + 2.1f * Ease(t / 0.5f));
                // the lock drops off
                var lockAt = T(badge + "/Lock");
                if (lockAt.gameObject.activeSelf)
                {
                    Place(badge + "/Lock", new Vector2(150f * t, LockY + 260f * t - 1500f * t * t));
                    lockAt.localRotation = Quaternion.Euler(0f, 0f, -420f * t);
                    if (t > 0.8f) Show(badge + "/Lock", false);
                }
                float up = Mathf.SmoothStep(0f, 1f, (t - 0.22f) / 0.32f);
                Place(badge, new Vector2(0f, Mathf.Lerp(90f, BadgeY, up)));
                Size(badge, Mathf.Lerp(2.35f + 0.5f * Mathf.Exp(-8f * t), 1.45f, up));
                Place(Gift + "/Glow", new Vector2(0f, Mathf.Lerp(90f, BadgeY, up)));
                Place(Gift + "/Rays", new Vector2(0f, Mathf.Lerp(90f, BadgeY, up)));
                Glare(Gift + "/Glow", bright, 0.7f + 0.12f * Mathf.Sin(t * 3f));
                Size(Gift + "/Glow", 1f);
                Glare(Gift + "/Rays", Color.Lerp(bright, Color.white, 0.4f), 0.42f * Mathf.Clamp01(t * 4f));
                T(Gift + "/Rays").localRotation = Quaternion.Euler(0f, 0f, t * -13f);
                Size(Gift + "/Title", Slam((t - 0.3f) / 0.17f));
                Size(Gift + "/Sub", Pop((t - 0.62f) / 0.22f) * (pick ? 1f + 0.04f * Mathf.Sin(t * 5f) : 1f));
                for (int i = 0; i < 2; i++)
                {
                    float k = Pop((t - 0.5f - i * 0.12f) / 0.26f);
                    if (T(Gift + "/O" + i) is RectTransform card)
                    {
                        card.localScale = new Vector3(Mathf.Max(0.001f, k), Mathf.Max(0.001f, 0.8f + 0.2f * k), 1f);
                        card.anchoredPosition = new Vector2(card.anchoredPosition.x, OptionY + (pick ? 9f * Mathf.Sin(t * 2.6f + i * Mathf.PI) : 0f));
                    }
                }
                if (!dealt && t >= 0.52f)
                {
                    dealt = true;
                    if (packOpening != null) Sound(packOpening.chime, 0.5f, 1.2f);
                    Haptics.Play(HapticKind.Medium);
                }
                Fade(Gift + "/Note", (t - 0.95f) / 0.3f);
                Size(Gift + "/Ok", Pop((t - 0.8f) / 0.24f));
                if (_took > 0 && t < 0.75f) _took = 0; // a tap that was meant to jump ahead
                if (_took > 0) break;
                if (_tapped)
                {
                    _tapped = false;
                    if (t < 0.95f) t = 0.95f;
                    else if (!pick || _leave) break;
                }
                yield return null;
            }
            _choosing = false;
            if (_took <= 0) yield break;

            // ---- picked: it lights up, the other one steps back
            int won = _took - 1;
            _boost = step;
            PickBoost(_took); // books it, and the hero already wears it
            string mine = Gift + "/O" + won, other = Gift + "/O" + (1 - won);
            PaintOption(mine, options[won], won, false, true, false);
            Show(mine + "/Active", true);
            Show(other + "/Pick", false);
            if (T(mine)) T(mine).SetAsLastSibling();
            Txt(Gift + "/Sub", options[won].name + "!");
            Celebrate(mine, "LevelUp/Burst");
            _tapped = false;
            for (float t = 0f; t < 1.05f && !(_tapped && t > 0.35f); t += Dt)
            {
                PaintPicked(mine, other, t);
                Glare("LevelUp/Ring", Color.Lerp(Golden, Color.white, 0.4f), 0.9f * (1f - Ease(t / 0.5f)));
                Size("LevelUp/Ring", 0.5f + 1.9f * Ease(t / 0.5f));
                if (T(mine + "/Icon") && T("LevelUp/Ring")) T("LevelUp/Ring").position = T(mine + "/Icon").position;
                Fade(other, 1f - Ease(t / 0.3f));
                if (T(mine) is RectTransform card) card.anchoredPosition = new Vector2(Mathf.Lerp(won == 0 ? -236f : 236f, 0f, Mathf.SmoothStep(0f, 1f, (t - 0.12f) / 0.4f)), OptionY);
                yield return null;
            }
        }

        const float OptionY = -236f, BadgeY = 330f, LockY = -20f;
    }
}
