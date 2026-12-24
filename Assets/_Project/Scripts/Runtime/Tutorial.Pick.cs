using System.Collections;
using System.Collections.Generic;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.UI;

namespace DawnOfPlay.HitMaster
{
    /// <summary>
    /// The first thing a new player sees and does. The heroes to begin with drop onto the beach and stand there, alive, and take
    /// turns showing how they throw: right past the camera. A tap picks one; there is no wrong one and nothing to confirm.
    /// The other one leaps over the water and is the first opponent, the camera rises to the view of a match behind the
    /// chosen one, and the first lesson begins without a cut.
    /// </summary>
    public partial class Tutorial
    {
        [Header("First screen")]
        [Tooltip("Where the camera stands, how far it looks down, and how much it sees from top to bottom on a 9:16 screen (degrees).")]
        public Vector3 pickEye = new Vector3(-0.1f, 3.05f, -15.5f);
        public float pickPitch = 9.6f, pickView = 44f;
        [Tooltip("Half the distance between the heroes, and how far back they stand.")]
        public float pickSpread = 1.04f, pickDepth = -5.9f;
        [Tooltip("Seconds between two shows: one throws, then the other.")]
        public float showEvery = 2.4f;
        [Tooltip("The daylight sky behind the beach (Tools/draw_tutorial_art.py).")]
        public Material sky;

        readonly List<Fighter> _stand = new List<Fighter>();
        readonly List<RectTransform> _plates = new List<RectTransform>();
        List<int> _firsts;
        CinemachineCamera _eye;
        Transform _skyCard;
        int _cut;
        float _jolt;

        const float DropGap = 0.26f, DropTime = 0.3f;

        /// <summary>The heroes to choose from. The opponent of the first duel is the other one.</summary>
        static List<int> Firsts()
        {
            var list = new List<int>();
            for (int i = 0; i < Champions.Count; i++) if (ForBeginners(i)) list.Add(i);
            if (list.Count == 0) list.Add(0);
            return list;
        }

        Vector3 Spot(int i) => new Vector3((i - (_firsts.Count - 1) * 0.5f) * 2f * pickSpread, 0f, pickDepth);

        /// <summary>Facing the camera, turned a little towards each other.</summary>
        Vector3 Front(int i) => Quaternion.Euler(0f, _firsts.Count < 2 ? 0f : i == 0 ? -9f : 9f, 0f) * Vector3.back;

        IEnumerator Pick()
        {
            At = Step.Pick;
            _firsts = Firsts();
            SetTheBeach();
            BuildPlates();
            // behind the opening screen nobody would see them arrive
            bool opening = OpeningScreen.Covering;
            while (OpeningScreen.Covering) yield return null;
            _match.player.gameObject.SetActive(false);
            _match.enemy.gameObject.SetActive(false);
            Show("Pick", true);
            if (opening) SetCover(0f);

            var title = R("Pick/Safe/Page/Title");
            var line = R("Pick/Safe/Page/Line");
            var landed = new bool[_stand.Count];
            float show = 0f;
            int turn = _stand.Count - 1;
            float down = 0.08f + DropGap * (_stand.Count - 1) + DropTime, ready = down + 0.5f; // the last one has landed
            for (float t = 0f; _hero < 0; t += Mathf.Min(Time.unscaledDeltaTime, 0.05f))
            {
                if (_cover > 0f) SetCover(1f - t / 0.2f);
                for (int i = 0; i < _stand.Count; i++)
                {
                    float fall = Mathf.Clamp01((t - 0.08f - DropGap * i) / DropTime);
                    if (landed[i]) continue;
                    _stand[i].visual.localPosition = _rest + Vector3.up * (fall <= 0f ? 60f : 9f * (1f - fall * fall));
                    if (fall < 1f) continue;
                    landed[i] = true;
                    Land(_stand[i], 0.5f);
                }
                title.localScale = Vector3.one * Mathf.Max(0.001f, Pop((t - down) / 0.34f));
                line.localScale = Vector3.one * Mathf.Max(0.001f, Pop((t - down - 0.12f) / 0.3f));
                PlacePlates(t - down - 0.18f);
                SetPlates(t > ready);
                MoveEye(t);

                // by turns: an arm swings, and the thing flies past the camera
                if (t > ready + 0.7f && t > show)
                {
                    show = t + showEvery;
                    turn = (turn + 1) % _stand.Count;
                    ShowOff(turn);
                }
                yield return null;
            }

            // he's the one
            int chosen = Mathf.Max(0, _firsts.IndexOf(_hero));
            Haptics.Play(HapticKind.Medium);
            SetPlates(false);
            foreach (var p in Projectile.Active.ToArray()) if (p != null && _stand.Contains(p.Owner)) p.Despawn();
            var burst = T("Pick/Burst");
            if (burst && ToLayer(_view, _stand[chosen].transform.position + Vector3.up * 1.1f, out var middle))
            {
                ((RectTransform)burst).anchoredPosition = middle;
                burst.GetComponent<UiBurst>().Fire(new Color(1f, 0.86f, 0.25f), new Color(0.45f, 0.95f, 1f));
            }
            _chosen = chosen;
        }

        int _chosen;
        /// <summary>Where a hero's body is when he stands on the ground.</summary>
        Vector3 _rest;

        /// <summary>One of them throws, over the middle of the picture and past the camera.</summary>
        void ShowOff(int i)
        {
            var f = _stand[i];
            Fighter.HoldFire = false;
            f.controlLocked = false;
            var way = (new Vector3(pickEye.x + 0.15f, 0f, pickEye.z) - f.transform.position).normalized;
            f.TryThrow(way);
        }

        void Land(Fighter f, float jolt)
        {
            f.visual.localPosition = _rest;
            f.Punch(0.28f, 0.45f);
            if (GameFeel.Instance != null) GameFeel.Instance.PlayRespawn(f);
            _jolt = Mathf.Max(_jolt, jolt);
            Haptics.Play(HapticKind.Light);
        }

        // ------------------------------------------------------------------ the stage

        void SetTheBeach()
        {
            if (Arena.Instance.TryGetComponent<StageSelector>(out var stages)) stages.Apply(0);
            _rest = _match.player.visual.localPosition;
            foreach (int hero in _firsts)
            {
                var f = PartyStage.Copy(_match.player, Arena.Instance.transform, "First hero " + _stand.Count);
                _stand.Add(f);
                f.transform.SetPositionAndRotation(Spot(_stand.Count - 1), Quaternion.LookRotation(Front(_stand.Count - 1)));
                f.gameObject.SetActive(true);
                f.SetChampion(hero);
                f.AimOverride = Front(_stand.Count - 1);
                f.visual.localPosition = _rest + Vector3.up * 60f;
            }
            _eye = new GameObject("First screen camera").AddComponent<CinemachineCamera>();
            _eye.Priority = 40;
            if (MatchLens != null) _eye.Lens = MatchLens.Lens;
            _cut = 3;
            MoveEye(0f);

            // far behind the sea; the picture goes round twice
            _skyCard = new GameObject("First screen sky").transform;
            _skyCard.gameObject.AddComponent<MeshFilter>().sharedMesh = SkyShadow.Quad;
            var r = _skyCard.gameObject.AddComponent<MeshRenderer>();
            r.sharedMaterial = sky;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            _skyCard.SetPositionAndRotation(new Vector3(0f, 17f, 95f), Quaternion.Euler(-90f, 0f, 0f));
            _skyCard.localScale = new Vector3(130f, 1f, 52f);
            _skyLook = r;
        }

        Renderer _skyLook;
        MaterialPropertyBlock _skyBlock;
        static readonly int BaseMapSt = Shader.PropertyToID("_BaseMap_ST");

        /// <summary>The way the opponent's body stands; he is in the middle of a flip while it is set.</summary>
        Quaternion? _upright;

        /// <summary>Everything of the first screen is gone; the real fighters are back.</summary>
        void ClearTheBeach()
        {
            if (_upright.HasValue && _foe != null) _foe.visual.localRotation = _upright.Value;
            _upright = null;
            foreach (var f in _stand) if (f != null) Destroy(f.gameObject);
            _stand.Clear();
            if (_eye != null) { _eye.gameObject.SetActive(false); Destroy(_eye.gameObject); _eye = null; _cut = 3; }
            if (_skyCard != null) { _skyCard.gameObject.SetActive(false); Destroy(_skyCard.gameObject); _skyCard = null; }
            Show("Pick", false);
            if (_match == null) return;
            _match.player.gameObject.SetActive(true);
            _match.enemy.gameObject.SetActive(true);
        }

        CinemachineCamera _matchLens;
        CinemachineCamera MatchLens
        {
            get
            {
                if (_matchLens == null && GameFeel.Instance != null && GameFeel.Instance.cameraShake != null) GameFeel.Instance.cameraShake.TryGetComponent(out _matchLens);
                return _matchLens;
            }
        }

        /// <summary>Longer phones see more above and below, never less at the sides.</summary>
        float PickView()
        {
            float aspect = Screen.width / (float)Mathf.Max(1, Screen.height);
            return 2f * Mathf.Rad2Deg * Mathf.Atan(Mathf.Tan(pickView * 0.5f * Mathf.Deg2Rad) * Mathf.Max(1f, 0.5625f / Mathf.Max(0.1f, aspect)));
        }

        /// <summary>Breathes a little, so the picture is never quite still. 'rise' = 0 on the beach, 1 in the view of a match.</summary>
        void MoveEye(float time, float rise = 0f)
        {
            if (_eye == null) return;
            _jolt = Mathf.MoveTowards(_jolt, 0f, Time.unscaledDeltaTime * 2.6f);
            float shake = _jolt * _jolt * 0.22f, calm = 1f - rise;
            var at = pickEye + new Vector3(0.09f * Mathf.Sin(time * 0.55f), 0.04f * Mathf.Sin(time * 0.8f), 0f) * calm;
            var turn = Quaternion.Euler(pickPitch, 0f, 0f);
            float view = PickView();
            var match = MatchLens;
            if (rise > 0f && match != null)
            {
                at = Vector3.Lerp(at, match.transform.position, rise);
                turn = Quaternion.Slerp(turn, match.transform.rotation, rise);
                view = Mathf.Lerp(view, match.Lens.FieldOfView, rise);
            }
            at += turn * new Vector3(Mathf.Sin(Time.unscaledTime * 71f), Mathf.Sin(Time.unscaledTime * 93f), 0f) * shake;
            _eye.transform.SetPositionAndRotation(at, turn);
            _eye.Lens.FieldOfView = view;
            if (_skyLook == null) return;
            // the clouds drift
            _skyBlock ??= new MaterialPropertyBlock();
            _skyBlock.SetVector(BaseMapSt, new Vector4(2.5f, 1f, Time.unscaledTime * 0.004f, 0f));
            _skyLook.SetPropertyBlock(_skyBlock);
        }

        /// <summary>The next camera is there at once instead of gliding over from the last one.</summary>
        void CutCamera()
        {
            if (_cut <= 0 || _view == null) return;
            _cut--;
            if (_view.TryGetComponent<CinemachineBrain>(out var brain)) brain.ActiveBlend = null;
        }

        // ------------------------------------------------------------------ names and buttons

        void BuildPlates()
        {
            var template = R("Pick/Hero");
            _plates.Clear();
            for (int i = 0; i < _firsts.Count; i++)
            {
                int hero = _firsts[i];
                var def = Champions.Get(hero);
                var plate = Instantiate(template, template.parent);
                plate.name = "Hero" + hero;
                plate.gameObject.SetActive(true);
                Set(plate, "Body/Name", def.displayName.ToUpperInvariant());
                Set(plate, "Body/Line", ShortLine(def));
                plate.GetComponent<Button>().onClick.AddListener(() => { if (_hero < 0) _hero = hero; });
                _plates.Add(plate);
            }
            template.gameObject.SetActive(false);
            PlacePlates(-1f);
            SetPlates(false);
        }

        void SetPlates(bool on)
        {
            foreach (var p in _plates) if (p.TryGetComponent<Button>(out var b) && b.interactable != on) b.interactable = on;
        }

        /// <summary>Each one at the feet of his hero, wherever the camera shows him. 'since' = seconds since the first one may pop up.</summary>
        void PlacePlates(float since)
        {
            if (_view == null) _view = Camera.main;
            for (int i = 0; i < _plates.Count && i < _stand.Count; i++)
            {
                if (ToLayer(_view, Spot(i) + Vector3.back * 0.85f, out var feet)) _plates[i].anchoredPosition = feet;
                var body = (RectTransform)_plates[i].Find("Body");
                body.localScale = Vector3.one * Mathf.Max(0.001f, Pop((since - 0.12f * i) / 0.34f));
                var go = body.Find("Go");
                if (go) go.localScale = Vector3.one * (1f + 0.035f * Mathf.Max(0f, Mathf.Sin(Time.unscaledTime * 3.2f - i * Mathf.PI)));
            }
        }

        static string ShortLine(ChampionDef def)
        {
            switch (def.kind)
            {
                case ShotKind.Boomerang: return "It comes back to him";
                case ShotKind.Lob: return "Throws over everything";
                default: return "Fast and straight";
            }
        }

        // ------------------------------------------------------------------ from the beach into the match

        /// <summary>
        /// The match is set up already. The chosen one cheers where he stood, the other one jumps over the water to his own island,
        /// and the camera rises behind the player.
        /// </summary>
        IEnumerator FlyIn()
        {
            int other = -1;
            for (int i = 0; i < _stand.Count; i++) if (i != _chosen && (other < 0 || _firsts[i] == _foe.ChampionIndex)) other = i;
            const float Crouch = 0.3f, Leap = 0.8f, Rise = 0.42f, Whole = 1.95f;
            var start = Spot(_chosen);
            var front = Quaternion.LookRotation(Front(_chosen));
            if (_control != null) _control.enabled = false;
            if (_match.controlsRoot != null) _match.controlsRoot.SetActive(false);
            _match.player.gameObject.SetActive(true);
            _match.enemy.gameObject.SetActive(true);
            foreach (var f in _stand) f.gameObject.SetActive(false);
            _me.transform.SetPositionAndRotation(start, front);
            _me.AimOverride = Front(_chosen);
            _me.Celebrate();
            _me.Punch(0.3f, 0.4f);
            if (GameFeel.Instance != null) GameFeel.Instance.PlayRespawn(_me);

            var body = _foe.visual;
            Vector3 from = Spot(Mathf.Max(0, other)), to = _foe.transform.position, middle = Vector3.up * 0.95f;
            Quaternion turned = Quaternion.LookRotation(Front(Mathf.Max(0, other))), home = body.localRotation;
            _upright = home;
            Vector3 size = body.localScale;
            bool landed = false, calm = false;
            RectTransform title = R("Pick/Safe/Page/Title"), line = R("Pick/Safe/Page/Line");
            for (float t = 0f; t < Whole && !_skip; t += Mathf.Min(Time.unscaledDeltaTime, 0.05f))
            {
                // the words and buttons go first
                float gone = Mathf.Clamp01(t / 0.2f);
                title.localScale = line.localScale = Vector3.one * Mathf.Max(0.001f, 1f - gone * gone);
                for (int i = 0; i < _plates.Count; i++) _plates[i].Find("Body").localScale = Vector3.one * Mathf.Max(0.001f, 1f - Ease(gone));

                if (!landed)
                {
                    // he crouches, then a backflip over the water, face to the camera
                    float k = Mathf.Clamp01((t - Crouch) / Leap), squash = Mathf.Sin(Mathf.Clamp01(t / Crouch) * Mathf.PI) * 0.22f;
                    var spin = Quaternion.AngleAxis(360f * Mathf.SmoothStep(0f, 1f, k), Vector3.right) * Quaternion.Slerp(turned, _foe.transform.rotation, k);
                    var at = Vector3.Lerp(from, to, k) + Vector3.up * (4f * 3.4f * k * (1f - k)) + middle;
                    body.SetPositionAndRotation(at - spin * middle, spin);
                    body.localScale = Vector3.Scale(size, new Vector3(1f + squash * 0.6f, 1f - squash, 1f + squash * 0.6f));
                    if (k >= 1f)
                    {
                        landed = true;
                        body.localRotation = home;
                        Land(_foe, 0.75f);
                    }
                }
                if (!calm && t > 1.25f)
                {
                    calm = true;
                    if (_me.animator != null) _me.animator.CrossFadeInFixedTime("Locomotion", 0.25f, 0);
                    _me.controlLocked = false;
                    _me.AimOverride = null;     // he turns to the opponent
                }
                MoveEye(t, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - Rise) / (Whole - Rise))));
                yield return null;
            }
            body.localRotation = home;
            body.localPosition = _rest;
            body.localScale = size;
            _me.controlLocked = false;
            _me.AimOverride = null;
            if (!calm && _me.animator != null) _me.animator.CrossFadeInFixedTime("Locomotion", 0.2f, 0);
            if (_match.controlsRoot != null) _match.controlsRoot.SetActive(true);
            Stick(_sticks != null ? _sticks.aim : null, false);     // switching them on brought it back
            if (_control != null) _control.enabled = true;
            ClearTheBeach();
        }
    }
}
