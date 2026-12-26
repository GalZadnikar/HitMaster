using UnityEngine;

namespace DawnOfPlay.HitMaster
{
    /// <summary>
    /// Ground strip that shows where a skillshot will fly: starts at the fighter, as long as the range,
    /// as wide as the projectile. Used for the player's manual aim and as the enemy's wind-up telegraph.
    /// </summary>
    public class AimIndicator : MonoBehaviour
    {
        public MeshRenderer strip;
        [Tooltip("Optional ring shown where a lobbed shot will land (a separate object, not a child of the strip).")]
        public MeshRenderer targetRing;
        [Tooltip("Metres across, as long as nobody said what is thrown (SetFan).")]
        public float width = 0.8f;
        public float groundY = 0.06f;
        public float scrollSpeed = 2.2f;
        public Color readyColor = new Color(1f, 1f, 1f, 0.9f);
        public Color notReadyColor = new Color(1f, 1f, 1f, 0.3f);
        [Tooltip("Aim assist has locked the aim onto a target.")]
        public Color lockedColor = new Color(0.45f, 1f, 0.5f, 0.95f);
        [Tooltip("Colour while the ulti is being aimed.")]
        public Color ultiColor = new Color(0.82f, 0.5f, 1f, 0.95f);
        [Tooltip("How faint the rings of a bomb's hops are, compared to the landing ring.")]
        [Range(0f, 1f)] public float hopAlpha = 0.4f;

        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int BaseMapStId = Shader.PropertyToID("_BaseMap_ST");

        MaterialPropertyBlock _mpb;
        Transform _follow;
        Vector3 _flashDir;
        float _flashLength, _flashTimer, _flashDuration;
        float _scroll;
        MeshRenderer[] _hopRings = new MeshRenderer[0];

        // warp gates: the line goes into the gate behind the thrower and on from the one behind the opponent
        /// <summary>Whose aim this is. It decides which gate a shot goes into.</summary>
        [System.NonSerialized] public Team owner;
        MeshRenderer _beyond;
        bool _through, _lobbed;

        void OnEnable()
        {
            _mpb = new MaterialPropertyBlock();
            if (strip != null) strip.enabled = false;
            if (targetRing != null) targetRing.enabled = false;
            HideRings(0);
            HideHops(0);
        }

        bool _ulti;
        /// <summary>Metres across, now.</summary>
        float _wide = 0.8f;
        /// <summary>Thinner than this nobody sees it any more. (A quill is.)</summary>
        const float Thinnest = 0.4f;

        /// <summary>The ulti has its own colour.</summary>
        public void SetShot(bool ulti) => _ulti = ulti;

        /// <summary>Another width than that of the next throw (SetFan), in metres.</summary>
        public void SetWidth(float metres) => _wide = Mathf.Max(0.1f, metres);

        // several at once (quills, bees, a triple shot): one strip for each of them, at exactly the angle it is thrown, and one ring for each that is lobbed
        int _fan = 1;
        readonly System.Collections.Generic.List<float> _angles = new System.Collections.Generic.List<float> { 0f };
        MeshRenderer[] _fanStrips = new MeshRenderer[0], _fanRings = new MeshRenderer[0];

        // bees: the line bends the way they will fly, towards where the opponent is now
        bool _bends;
        float _straight, _bend;
        Vector3 _bendTo;
        AimRibbon[] _ribbons = new AimRibbon[0];
        readonly System.Collections.Generic.List<Vector3> _way = new System.Collections.Generic.List<Vector3>();

        // a ball that grows: the line opens like the ball does, from its size in the hand to its full size
        bool _swells;
        float _swellSmall, _swellTo, _swellFrom, _swellOver;
        readonly System.Collections.Generic.List<float> _widths = new System.Collections.Generic.List<float>();

        // a beam: the line comes out of what he holds and ends where the light will end
        Fighter _beamOf;

        /// <summary>
        /// What this fighter throws next: how wide it is, how many at once, at which angles, and whether they turn on the way. The line is
        /// exactly as wide as what flies, with everything he has picked up (the user's wish, 26 Dec 2026: with a box that makes the
        /// cleaver twice as big it still showed the small one).
        /// </summary>
        public void SetFan(Fighter by, bool ulti)
        {
            _wide = by == null ? width : Mathf.Max(Thinnest, by.ShotRadius(ulti) * 2f);
            if (by != null) by.FanOf(ulti, !ulti && by.NextIsThree, _angles);
            else { _angles.Clear(); _angles.Add(0f); }
            _fan = _angles.Count;
            var shot = by == null ? null : by.ShotPrefab(ulti);
            _beamOf = shot != null && shot.kind == ShotKind.Beam ? by : null;
            _swells = shot != null && shot.kind == ShotKind.Roller;
            if (_swells)
            {
                _swellSmall = shot.radius * by.Mods.shotSize * 2f;
                _swellTo = shot.growSize;
                _swellFrom = by.HasBonus(BonusType.Special) ? 0.5f : 0f;
                _swellOver = Mathf.Max(0.5f, shot.growDistance * by.Mods.grow);
            }
            _bends = shot != null && shot.kind == ShotKind.Seeker && by.opponent != null && by.opponent.IsAlive;
            if (!_bends) return;
            _straight = shot.straightFor;
            _bend = shot.turnRate * by.Mods.turn / Mathf.Max(0.1f, by.projectileSpeed);
            _bendTo = by.opponent.transform.position;
        }

        Color ColorFor(bool ready, bool locked) => !ready ? notReadyColor : locked ? lockedColor : _ulti ? ultiColor : readyColor;

        public void Show(Vector3 origin, Vector3 direction, float length, bool ready, bool locked = false)
        {
            _flashTimer = 0f;
            if (targetRing != null) targetRing.enabled = false;
            HideRings(0);
            HideHops(0);
            _lobbed = false;
            Place(origin, direction, length, ColorFor(ready, locked));
        }

        /// <summary>Aim line up to the landing point of a lobbed shot, plus a ring the size of the blast.</summary>
        /// <param name="hopDistances">How far each hop of a missed bomb carries it on (first 'hops' entries are used).</param>
        public void ShowLob(Vector3 origin, Vector3 direction, float distance, float blastRadius, bool ready, bool locked = false,
                            float[] hopDistances = null, int hops = 0, float hopRadius = 0f)
        {
            _flashTimer = 0f;
            Color color = ColorFor(ready, locked);
            _lobbed = true;
            Place(origin, direction, distance, color);
            if (targetRing == null) return;
            direction.y = 0f;
            direction = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector3.forward;
            Vector3 centre = origin;
            for (int i = 0; i < _fan; i++)
            {
                centre = origin + (_angles[i] == 0f ? direction : Quaternion.Euler(0f, _angles[i], 0f) * direction) * distance;
                if (_through) centre += Arena.Instance.Skip(owner);
                centre.y = groundY + 0.01f;
                PlaceRing(RingOf(i), centre, blastRadius, color);
            }
            HideRings(_fan - 1);

            if (hopDistances == null || _fan > 1) hops = 0;      // (with several bombs the rings of their hops would only be noise)
            hops = Mathf.Clamp(hops, 0, hopDistances != null ? hopDistances.Length : 0);
            if (hops > _hopRings.Length)
            {
                var rings = new MeshRenderer[hops];
                for (int i = 0; i < hops; i++)
                {
                    if (i < _hopRings.Length) { rings[i] = _hopRings[i]; continue; }
                    rings[i] = Instantiate(targetRing, targetRing.transform.parent);
                    rings[i].name = targetRing.name + "_Hop" + (i + 1);
                }
                _hopRings = rings;
            }
            Color faint = color;
            for (int i = 0; i < hops; i++)
            {
                centre += direction * hopDistances[i];
                faint.a *= hopAlpha;
                if (_hopRings[i] != null) PlaceRing(_hopRings[i], centre, hopRadius, faint);
            }
            HideHops(hops);
        }

        /// <summary>The landing ring of the first, the second... bomb of a throw.</summary>
        MeshRenderer RingOf(int i)
        {
            if (i == 0) return targetRing;
            if (i > _fanRings.Length) System.Array.Resize(ref _fanRings, i);
            if (_fanRings[i - 1] == null)
            {
                _fanRings[i - 1] = Instantiate(targetRing, targetRing.transform.parent);
                _fanRings[i - 1].name = targetRing.name + "_Fan" + i;
            }
            return _fanRings[i - 1];
        }

        void HideRings(int from)
        {
            for (int i = Mathf.Max(0, from); i < _fanRings.Length; i++)
                if (_fanRings[i] != null) _fanRings[i].enabled = false;
        }

        void PlaceRing(MeshRenderer ring, Vector3 centre, float radius, Color color)
        {
            var t = ring.transform;
            t.SetPositionAndRotation(centre, Quaternion.Euler(90f, 0f, 0f));
            t.localScale = Vector3.one * (radius * 2f);
            ring.GetPropertyBlock(_mpb);
            _mpb.SetColor(BaseColorId, color);
            _mpb.SetVector(BaseMapStId, new Vector4(1f, 1f, 0f, 0f));
            ring.SetPropertyBlock(_mpb);
            ring.enabled = true;
        }

        void HideHops(int from)
        {
            for (int i = from; i < _hopRings.Length; i++)
                if (_hopRings[i] != null) _hopRings[i].enabled = false;
        }

        public void Hide()
        {
            if (targetRing != null) targetRing.enabled = false;
            HideRings(0);
            HideHops(0);
            if (_flashTimer > 0f) return; // a flash finishes on its own
            HideStrip();
        }

        void HideStrip()
        {
            _through = false;
            if (strip != null) strip.enabled = false;
            if (_beyond != null) _beyond.enabled = false;
            HideFan(0);
        }

        void HideFan(int from)
        {
            for (int i = from; i < _fanStrips.Length; i++) if (_fanStrips[i] != null) _fanStrips[i].enabled = false;
            HideRibbons(0);
        }

        void HideRibbons(int from)
        {
            for (int i = from; i < _ribbons.Length; i++) if (_ribbons[i] != null) _ribbons[i].Hide();
        }

        /// <summary>The way of every bee, worked out like the bee does it (Projectile.Steer).</summary>
        void LayBends(Vector3 origin, Vector3 direction, float length, Color color)
        {
            if (_ribbons.Length < _fan) System.Array.Resize(ref _ribbons, _fan);
            const float step = 0.4f;
            for (int i = 0; i < _fan; i++)
            {
                Vector3 at = origin, way = Quaternion.Euler(0f, _angles[i], 0f) * direction;
                _way.Clear();
                _way.Add(at);
                float gone = 0f, end = length;
                while (gone < end)
                {
                    at += way * step;
                    gone += step;
                    _way.Add(at);
                    Vector3 to = _bendTo - at;
                    to.y = 0f;
                    if (Vector3.Angle(way, to) > 95f) { end = Mathf.Min(end, gone + 1.2f); continue; }  // past him: nobody needs to see more
                    if (gone >= _straight) way = Vector3.RotateTowards(way, to.normalized, _bend * step * Mathf.Deg2Rad, 0f);
                }
                if (_ribbons[i] == null) _ribbons[i] = new AimRibbon(strip, strip.name + "_Bend" + i);
                _ribbons[i].Show(_way, _wide, color, _scroll);
            }
            HideRibbons(_fan);
        }

        void OnDestroy()
        {
            foreach (var ribbon in _ribbons) if (ribbon != null) ribbon.Destroy();
        }

        /// <summary>The way of a ball that grows, as wide everywhere as the ball will be there (Projectile.Swell). 'gone' = what it has rolled before.</summary>
        void LaySwell(int part, Vector3 origin, Vector3 direction, float length, float gone, Color color)
        {
            if (_ribbons.Length <= part) System.Array.Resize(ref _ribbons, part + 1);
            if (_ribbons[part] == null) _ribbons[part] = new AimRibbon(strip, strip.name + "_Swell" + part);
            _way.Clear();
            _widths.Clear();
            int steps = Mathf.Max(2, Mathf.CeilToInt(length / 0.6f));
            for (int i = 0; i <= steps; i++)
            {
                float at = length * i / steps;
                _way.Add(origin + direction * at);
                _widths.Add(_swellSmall * Mathf.Lerp(1f, _swellTo, Mathf.Clamp01(_swellFrom + (gone + at - 0.6f) / _swellOver)));
            }
            _ribbons[part].Show(_way, _widths, 0f, color, _scroll);
        }

        /// <summary>
        /// The way of a beam, the same as the light goes later (Projectile.UpdateBeam): not over the ground but from the hand, at
        /// the height it has there, to the point where it ends. Thin at the hand.
        /// </summary>
        void LayBeam(Vector3 origin, Vector3 direction, float length, Color color)
        {
            HideFan(0);
            strip.enabled = false;
            if (_beyond != null) _beyond.enabled = false;
            if (_ribbons.Length < 2) System.Array.Resize(ref _ribbons, 2);
            for (int i = 0; i < 2; i++) if (_ribbons[i] == null) _ribbons[i] = new AimRibbon(strip, strip.name + "_Beam" + i);

            origin += direction * Fighter.ShotAhead;
            origin.y = _beamOf.transform.position.y + _beamOf.throwHeight;
            Vector3 end = origin + direction * length, hand = _beamOf.ReleasePoint(origin);
            float w = _wide;
            var arena = Arena.Instance;
            if (arena != null && arena.Warps)
            {
                _through = arena.IntoOwnGate(owner, origin, end, out Vector3 gate);
                if (_through)
                {
                    Vector3 on = gate + arena.Skip(owner);
                    _way.Clear();
                    _way.Add(on);
                    _way.Add(on + direction * arena.WayAfterGate(direction));
                    _ribbons[1].Show(_way, w, color, _scroll);
                    if (WarpCourt.Instance != null) WarpCourt.Instance.Aim(owner, gate, color);
                    end = gate;
                }
                else end = origin + direction * Mathf.Min(length, arena.ToFarGate(owner, origin, direction));
            }
            float far = Vector3.Distance(hand, end);
            _way.Clear();
            _widths.Clear();
            for (int i = 0; i < BeamOpens.Length && BeamOpens[i].x < far; i++)
            {
                _way.Add(Vector3.Lerp(hand, end, BeamOpens[i].x / far));
                _widths.Add(w * BeamOpens[i].y);
            }
            _way.Add(end);
            _widths.Add(w);
            _ribbons[0].Show(_way, _widths, 0f, color, _scroll);
        }

        /// <summary>How the line of a beam opens: metres from the hand, and how much of its width it has there.</summary>
        static readonly Vector2[] BeamOpens = { new Vector2(0f, 0.3f), new Vector2(0.25f, 0.62f), new Vector2(0.65f, 0.88f), new Vector2(1.3f, 1f) };

        /// <summary>The strips beside the middle one.</summary>
        void LayFan(Vector3 origin, Vector3 direction, float length, Color color)
        {
            int need = _lobbed ? 0 : _fan - 1;
            if (need > _fanStrips.Length)
            {
                var strips = new MeshRenderer[need];
                for (int i = 0; i < need; i++)
                {
                    if (i < _fanStrips.Length) { strips[i] = _fanStrips[i]; continue; }
                    strips[i] = Instantiate(strip, strip.transform.parent);
                    strips[i].name = strip.name + "_Fan" + (i + 1);
                    if (strips[i].TryGetComponent<AimIndicator>(out var twin)) Destroy(twin);
                }
                _fanStrips = strips;
            }
            for (int i = 0; i < need; i++)
            {
                Vector3 way = Quaternion.Euler(0f, _angles[i + 1], 0f) * direction;
                Lay(_fanStrips[i], origin, way, UpToGate(origin, way, length), color, 0f);
            }
            HideFan(need);
        }

        /// <summary>So far one of the lines beside the middle one goes: in the event arena only to the gate.</summary>
        float UpToGate(Vector3 origin, Vector3 way, float length)
        {
            var arena = Arena.Instance;
            if (arena == null || !arena.Warps) return length;
            return arena.IntoOwnGate(owner, origin, origin + way * length, out Vector3 gate) ? Vector3.Distance(origin, gate) : Mathf.Min(length, arena.ToFarGate(owner, origin, way));
        }

        /// <summary>It shows the throw of a tap right now. What was set for that one stays until it is gone.</summary>
        public bool Flashing => _flashTimer > 0f;

        /// <summary>Show briefly (auto-aim shot, enemy telegraph), following a transform. SetFan first.</summary>
        public void Flash(Transform follow, Vector3 direction, float length, float duration)
        {
            _follow = follow;
            if (follow != null && follow.TryGetComponent<Fighter>(out var who)) owner = who.team;
            _lobbed = false;
            _flashDir = direction;
            _flashLength = length;
            _flashDuration = _flashTimer = Mathf.Max(0.01f, duration);
        }

        void LateUpdate()
        {
            _scroll += Time.unscaledDeltaTime * scrollSpeed;
            if (_flashTimer <= 0f) return;

            _flashTimer -= Time.deltaTime;
            if (_flashTimer <= 0f || _follow == null)
            {
                _flashTimer = 0f;
                HideStrip();
                return;
            }
            // grows out from the fighter, then holds
            float grow = Mathf.Clamp01((1f - _flashTimer / _flashDuration) * 3f);
            Place(_follow.position, _flashDir, _flashLength * Mathf.Lerp(0.35f, 1f, grow), readyColor);
        }

        void Place(Vector3 origin, Vector3 direction, float length, Color color)
        {
            if (strip == null) return;
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.0001f) return;
            direction.Normalize();

            origin.y = groundY;
            float whole = length;
            var arena = Arena.Instance;
            _through = false;
            if (_beamOf != null && !_lobbed)
            {
                LayBeam(origin, direction, length, color);
                return;
            }
            if (_bends && !_lobbed && !(arena != null && arena.Warps && arena.IntoOwnGate(owner, origin, origin + direction * length, out _)))
            {
                HideFan(0);
                strip.enabled = false;
                if (_beyond != null) _beyond.enabled = false;
                LayBends(origin, direction, length, color);
                return;
            }
            Vector3 aim = direction, beyond = origin;
            float after = 0f;
            if (!_lobbed && _angles[0] != 0f) direction = Quaternion.Euler(0f, _angles[0], 0f) * direction;  // an even number: nobody flies down the middle
            if (arena != null && arena.Warps)
            {
                _through = arena.IntoOwnGate(owner, origin, origin + direction * length, out Vector3 gate);
                if (_through)
                {
                    float first = Vector3.Distance(origin, gate), rest = _lobbed ? length - first : arena.WayAfterGate(direction);
                    if (_beyond == null)
                    {
                        _beyond = Instantiate(strip, strip.transform.parent);
                        _beyond.name = strip.name + "_Beyond";
                        // the strip is this very object: its copy must not be a second indicator
                        if (_beyond.TryGetComponent<AimIndicator>(out var twin)) Destroy(twin);
                    }
                    beyond = gate + arena.Skip(owner);
                    after = rest;
                    if (rest > 0.05f && !(_swells && !_lobbed)) Lay(_beyond, beyond, direction, rest, color, first);
                    else _beyond.enabled = false;
                    length = first;
                    if (WarpCourt.Instance != null) WarpCourt.Instance.Aim(owner, gate, color);
                }
                else length = Mathf.Min(length, arena.ToFarGate(owner, origin, direction));
            }
            if (!_through && _beyond != null) _beyond.enabled = false;
            if (_swells && !_lobbed)
            {
                HideFan(0);
                strip.enabled = false;
                int laid = 0;
                LaySwell(laid++, origin, direction, length, 0f, color);
                if (_through && after > 0.05f) LaySwell(laid++, beyond, direction, after, length, color);
                for (int i = 1; i < _fan; i++)
                {
                    Vector3 way = Quaternion.Euler(0f, _angles[i], 0f) * aim;
                    LaySwell(laid++, origin, way, UpToGate(origin, way, whole), 0f, color);
                }
                HideRibbons(laid);
                return;
            }
            LayFan(origin, aim, whole, color);
            Lay(strip, origin, direction, length, color, 0f);
        }

        /// <summary>'from' = how much of the line is already behind it, so the pattern runs on without a jump.</summary>
        void Lay(MeshRenderer line, Vector3 origin, Vector3 direction, float length, Color color, float from)
        {
            var t = line.transform;
            t.SetPositionAndRotation(origin, Quaternion.LookRotation(direction, Vector3.up));
            float w = _wide;
            t.localScale = new Vector3(w, 1f, length);

            line.GetPropertyBlock(_mpb);
            _mpb.SetColor(BaseColorId, color);
            _mpb.SetVector(BaseMapStId, new Vector4(1f, length / (w * 2f), 0f, from / (w * 2f) - _scroll));
            line.SetPropertyBlock(_mpb);
            line.enabled = true;
        }
    }
}
