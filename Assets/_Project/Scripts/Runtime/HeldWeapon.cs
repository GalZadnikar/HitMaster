using UnityEngine;

namespace DawnOfPlay.HitMaster
{
    /// <summary>
    /// Shows the champion's throwable in its hand. It is there while the fighter has at least one ammo, so an
    /// empty hand means "out of ammo" at a glance. During the wind-up it grows slightly (the tell the
    /// opponent can read), disappears the moment the shot leaves, and pops back when the next one is ready.
    /// Props are fixed to the hand bone and the claws close around them (blend shapes on the hero bodies, made by
    /// HitMaster > Art > Add hand grips), so they stay in the grip in every animation. Spells hover over the palm.
    /// A Fighter adds this to itself; nothing has to be set up in the scene.
    /// </summary>
    [DefaultExecutionOrder(50)]
    public class HeldWeapon : MonoBehaviour
    {
        public Fighter fighter;

        [Header("Size")]
        [Tooltip("Size of the held prop.")]
        [Range(0.3f, 1.2f)] public float heldScale = 0.93f;
        [Tooltip("Extra size while the champion's special bonus is active.")]
        public float powerScale = 1.1f;

        [Header("Timing")]
        [Tooltip("Seconds the next one takes to pop into the hand.")]
        public float popTime = 0.14f;
        [Tooltip("The hand stays empty this long after a throw, even with ammo left.")]
        public float regrabDelay = 0.2f;

        [Header("Placement")]
        [Tooltip("How far past the wrist the middle of the glove is.")]
        public float gripForward = 0.12f;
        [Tooltip("Degrees a handle leans away from the body: in the menu, and in a match where the camera looks from above.")]
        public float menuLean = 18f, matchLean = 34f;
        [Tooltip("Degrees a handle tips forward in a match, so the camera above sees more of the blade.")]
        public float matchTip = 38f;
        MatchManager _match;
        Camera _view;
        bool _showcase;

        Transform _body, _handL, _handR, _holder;
        GameObject _model;
        ChampionDef _def;
        Team _team;
        ShotKind _kind;
        HoldStyle _hold;
        HeldTool _tool;
        float _show, _hideUntil, _windStart, _windEnd;
        SkinnedMeshRenderer _skin;
        int _gripShape = -1;
        float _grip;

        void Awake()
        {
            _match = FindFirstObjectByType<MatchManager>();
            if (fighter == null) fighter = GetComponent<Fighter>();
            if (fighter != null) Bind(fighter.transform, fighter.visual != null ? fighter.visual : fighter.transform);
        }

        void OnEnable()
        {
            if (fighter == null) return;
            fighter.ThrowAnimStarted += OnWindup;
            fighter.VolleyFired += OnRelease;
            fighter.Stunned += OnInterrupted;
            fighter.Died += OnInterrupted;
        }

        void OnDisable()
        {
            if (_holder != null) _holder.gameObject.SetActive(false);
            if (fighter == null) return;
            fighter.ThrowAnimStarted -= OnWindup;
            fighter.VolleyFired -= OnRelease;
            fighter.Stunned -= OnInterrupted;
            fighter.Died -= OnInterrupted;
        }

        void OnDestroy()
        {
            if (_holder != null) DestroyNow(_holder.gameObject);
        }

        /// <summary>Where the hands are looked up (the character model) and what "forward / right" means (the body).</summary>
        public void Bind(Transform body, Transform visual)
        {
            _body = body;
            _handL = _handR = null;
            foreach (var t in visual.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "hand_l") _handL = t;
                else if (t.name == "hand_r") _handR = t;
            }
        }

        void OnWindup(float wait)
        {
            _windStart = Time.time;
            _windEnd = Time.time + Mathf.Max(0.02f, wait);
            _hideUntil = 0f;
        }

        public Vector3 ReleasePoint(Vector3 fallback)
        {
            if (!_model || !_model.activeInHierarchy || _def != fighter.Champion) return fallback;
            if (_tool != null) return _holder.TransformPoint(_tool.muzzle);
            return _hold == HoldStyle.Handle ? _holder.TransformPoint(Vector3.up * .32f) : _model.transform.position;
        }

        void OnRelease(Fighter f)
        {
            _windEnd = 0f;
            if (_tool != null) return;  // it stays in the hand
            // it is the projectile now
            _show = 0f;
            _hideUntil = Time.time + regrabDelay;
        }

        void OnInterrupted(Fighter f) => _windEnd = 0f;

        void LateUpdate()
        {
            if (fighter == null || _handR == null) return;
            if (fighter.Champion != _def || fighter.team != _team || (_model == null && fighter.Champion != null))
                Build(fighter.Champion, fighter.team, fighter.projectilePrefab);
            if (_model == null) return;

            float now = Time.time;
            bool winding = now < _windEnd;
            if (_tool != null) _tool.Set(winding || fighter.Ammo >= 1f, fighter.IsCharging ? fighter.Charge01 : fighter.IsBeamLocked ? 1f : 0f);
            bool want = _tool != null ? fighter.IsAlive && fighter.RenderersVisible : fighter.IsAlive && (!fighter.IsStunned || fighter.IsFrozen) && fighter.RenderersVisible && now >= _hideUntil && (winding || fighter.Ammo >= 1f);
            _show = Mathf.MoveTowards(_show, want ? 1f : 0f, Time.deltaTime / (want ? Mathf.Max(0.01f, popTime) : 0.05f));

            // the claws open when there is nothing to hold
            SetGrip(Mathf.MoveTowards(_grip, want ? 1f : 0f, Time.deltaTime / 0.09f));

            bool visible = fighter.RenderersVisible && fighter.IsAlive && _show > 0.001f;
            if (_holder.gameObject.activeSelf != visible) _holder.gameObject.SetActive(visible);
            if (!visible) return;

            float wind01 = winding ? Mathf.InverseLerp(_windStart, _windEnd, now) : 0f;
            _showcase = _match != null && !_match.InMatch;
            Place(wind01, _show, fighter.HasBonus(BonusType.Special), now);
        }

        /// <summary>Editor / tooling: build and pose the weapon without a running fighter.</summary>
        public void Preview(ChampionDef def, Team team, float wind01, float time = 0f, bool showcase = true)
        {
            if (_def != def || _team != team || !_model) Build(def, team, null);
            if (_model == null) return;
            _holder.gameObject.SetActive(true);
            if (_tool != null) _tool.Set(true, 0f);
            _showcase = showcase;
            SetGrip(1f);
            Place(wind01, 1f, false, time);
        }

        // ---------------------------------------------------------------- hands

        /// <summary>Hand space: x = out of the palm, y = away from the body, z = up. The left hand's bone is mirrored.</summary>
        float Side(Transform hand) => hand == _handL ? -1f : 1f;
        Vector3 InHand(Transform hand, Vector3 p) => hand.position + hand.rotation * (p * Side(hand));
        Vector3 HandAxis(Transform hand, Vector3 d) => hand.rotation * (d * Side(hand));

        /// <summary>Middle of a held handle, and of a held ball, in hand space.</summary>
        public static readonly Vector3 HandleAt = new Vector3(0.165f, -0.035f, 0f), BallAt = new Vector3(0.18f, 0.01f, 0.275f);
        /// <summary>Radius of the bomb in the hand; the claws are baked to touch it at this size.</summary>
        public const float BallRadius = 0.242f;
        const float BallScale = 1.08f;

        /// <summary>Half the width of a box (or the radius of a keg) on the hand, and how far its bottom is below the middle of the grip.</summary>
        public const float CrateHalf = 0.2f, CrateBottom = 0.195f;

        /// <summary>
        /// Where a claw goes when the hand holds something (used to bake the blend shapes). finger 0..2 = top to bottom, -1 = thumb.
        /// </summary>
        public static void Claw(HoldStyle hold, int finger, float palm, out Vector3 center, out Vector3 stretch, out Quaternion turn)
        {
            turn = Quaternion.identity;
            if (hold == HoldStyle.Crate)
            {
                // it stands on the palm: three fingers around the lower edge in front, the thumb against its inner side
                float low = BallAt.z - CrateBottom;
                center = finger < 0
                    ? new Vector3(BallAt.x + 0.055f, BallAt.y - CrateHalf - 0.008f, low + 0.075f)
                    : new Vector3(BallAt.x + CrateHalf + (finger == 1 ? 0.02f : 0.006f), BallAt.y + (1 - finger) * 0.118f, low + 0.045f);
                stretch = finger < 0 ? new Vector3(1.05f, 1f, 1.2f) : new Vector3(1f, 1f, 1.25f);
                return;
            }
            if (hold == HoldStyle.Cup)
            {
                // fingers spread along the lower front of the ball, thumb on its inner side
                Vector3 dir = finger == 0 ? new Vector3(0.52f, 0.74f, -0.5f)
                    : finger == 1 ? new Vector3(0.62f, 0.27f, -0.76f)
                    : finger == 2 ? new Vector3(0.6f, -0.27f, -0.78f)
                    : new Vector3(0.42f, -0.8f, -0.42f);
                center = BallAt + dir.normalized * (BallRadius + 0.004f);
                stretch = Vector3.one;
                return;
            }
            float reach = palm / 0.2f;
            if (finger < 0)
            {
                center = HandleAt + new Vector3(0.05f, -0.082f, 0.07f * reach);
                stretch = new Vector3(1f, 1.35f, 1f);
            }
            else
            {
                center = HandleAt + new Vector3(0.062f, 0.045f, (0.098f - finger * 0.105f) * reach);
                stretch = new Vector3(0.95f, 1.55f, 0.82f);
            }
        }

        void SetGrip(float amount)
        {
            _grip = amount;
            if (_skin == null || _gripShape < 0) return;
            float weight = amount * 100f;
            if (!Mathf.Approximately(_skin.GetBlendShapeWeight(_gripShape), weight)) _skin.SetBlendShapeWeight(_gripShape, weight);
        }

        /// <summary>The body this champion wears, and the grip its throwable needs.</summary>
        void FindGrip()
        {
            SetGrip(0f);
            _skin = null;
            _gripShape = -1;
            string shape = _hold == HoldStyle.Blade || _hold == HoldStyle.Handle ? "GripHandle" : _hold == HoldStyle.Cup ? "GripCup" : _hold == HoldStyle.Crate ? "GripCrate" : null;
            if (shape == null || _body == null) return;
            foreach (var skin in _body.GetComponentsInChildren<SkinnedMeshRenderer>(false))
            {
                if (skin.sharedMesh == null || skin.sharedMesh.blendShapeCount == 0) continue;
                int index = skin.sharedMesh.GetBlendShapeIndex(shape);
                if (index < 0) continue;
                _skin = skin;
                _gripShape = index;
                return;
            }
        }

        // ---------------------------------------------------------------- model

        void Build(ChampionDef def, Team team, Projectile fallback)
        {
            _def = def;
            _team = team;
            if (_model != null)
            {
                _model.SetActive(false);
                DestroyNow(_model);
            }
            _model = null;
            _tool = null;

            if (_holder == null)
            {
                _holder = new GameObject("HeldWeapon").transform;
                _holder.gameObject.hideFlags = gameObject.hideFlags;
                _holder.SetParent(_body != null ? _body : transform, false);
            }

            if (def == null && fallback == null) return;
            _kind = def != null ? def.kind : fallback.kind;
            _hold = def != null && def.hold != HoldStyle.Default ? def.hold
                : def != null && def.heldStyle != HoldStyle.Default ? def.heldStyle
                : _kind == ShotKind.Straight ? HoldStyle.Blade : _kind == ShotKind.Boomerang ? HoldStyle.Handle : _kind == ShotKind.Lob ? HoldStyle.Cup : HoldStyle.Hover;
            FindGrip();
            if (def != null && def.held != null) _model = Instantiate(def.held, _holder, false);    // a skin throws something else
            else if (def != null && def.heldProp != null) _model = Instantiate(def.heldProp, _holder, false);
            else if (_kind == ShotKind.Straight)
            {
                var shot = def?.GetProjectile(team, 0) ?? fallback;
                if (shot == null || shot.spinVisual == null) return;
                _model = Instantiate(shot.spinVisual.gameObject, _holder, false);
                // Both Breakwater cleavers use the same local handle centre.
                _model.transform.localScale = Vector3.one;
                _model.transform.localRotation = Quaternion.identity;
                _model.transform.localPosition = new Vector3(.38f, 0, .08f);
                // the blade is painted on one side only; a mirrored copy paints the back, which the opponent's side shows
                foreach (var mesh in _model.GetComponentsInChildren<MeshFilter>())
                {
                    var back = new GameObject("Back", typeof(MeshFilter), typeof(MeshRenderer));
                    back.hideFlags = gameObject.hideFlags;
                    back.transform.SetParent(mesh.transform, false);
                    back.transform.localScale = new Vector3(1f, -1f, 1f);
                    back.GetComponent<MeshFilter>().sharedMesh = mesh.sharedMesh;
                    var from = mesh.GetComponent<MeshRenderer>();
                    var to = back.GetComponent<MeshRenderer>();
                    to.sharedMaterials = from.sharedMaterials;
                    to.shadowCastingMode = from.shadowCastingMode;
                }
            }
            else if (_kind == ShotKind.Lob || _kind == ShotKind.Boomerang)
            {
                _model = Part(_kind == ShotKind.Lob ? "Bombo" : "Boomer", _holder, Resources.Load<Material>("HeroDesign/Matte"));
                var fuse = _kind == ShotKind.Lob ? Resources.Load<GameObject>("HeroDesign/Fuse") : null;
                if (fuse != null) Instantiate(fuse, _model.transform, false).transform.localPosition = new Vector3(.125f, .4f, 0f);
            }
            else
            {
                var spell = Resources.Load<GameObject>("HeroDesign/Cast" + _kind);
                if (spell == null) return;
                _model = Instantiate(spell, _holder, false);
            }
            foreach (var t in _model.GetComponentsInChildren<Transform>(true))
                t.gameObject.layer = gameObject.layer;
            _tool = _model.GetComponent<HeldTool>();
        }

        GameObject Part(string key, Transform parent, Material material)
        {
            var part = new GameObject(key, typeof(MeshFilter), typeof(MeshRenderer));
            part.layer = gameObject.layer;
            part.hideFlags = gameObject.hideFlags;
            part.transform.SetParent(parent, false);
            part.GetComponent<MeshFilter>().sharedMesh = Resources.Load<Mesh>("HeroDesign/" + key);
            var renderer = part.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return part;
        }

        Vector3 Grip(Transform hand)
        {
            Vector3 axis = (hand.position - hand.parent.position).normalized;
            return hand.position + axis * gripForward;
        }

        void Place(float wind01, float show, bool power, float time)
        {
            var up = _body.up;
            var hand = _kind == ShotKind.Frost && _handL != null ? _handL : _handR;
            var grip = Grip(hand);
            var size = heldScale * (1f + .15f * wind01) * (power ? powerScale : 1f);
            var rotation = _body.rotation;
            Vector3 position;
            if (_hold == HoldStyle.Blade || _hold == HoldStyle.Handle)
            {
                // The handle runs up through the fist. It leans away from the body so the blade is clear of the
                // face, and tips forward in a match so the camera above sees its painted side.
                float lean = _showcase ? menuLean : matchLean;
                float tip = _showcase ? 0f : matchTip;
                var turn = Quaternion.AngleAxis(tip, Vector3.up) * Quaternion.AngleAxis(-lean, Vector3.right);
                var axis = HandAxis(hand, turn * Vector3.forward);
                var face = HandAxis(hand, turn * Vector3.right);
                position = InHand(hand, HandleAt);
                if (!_showcase)
                {
                    // the flat side always looks at the camera, also while the arm swings back; seen from its edge
                    // a cleaver is a black bar and a boomerang a dark stick
                    if (_view == null) _view = Camera.main;
                    var flat = Vector3.ProjectOnPlane(_view != null ? -_view.transform.forward : up, axis);
                    face = flat.sqrMagnitude > .01f ? flat.normalized : -face;
                }
                if (_hold == HoldStyle.Blade)
                {
                    // +X runs down the blade and +Y is the painted face
                    rotation = Quaternion.LookRotation(Vector3.Cross(axis, face), face);
                    size *= _showcase ? .91f : 1.08f;
                }
                else
                {
                    rotation = Quaternion.LookRotation(face, axis) * Quaternion.Euler(0, 180, 0);
                    position -= axis * (.02f * size);
                    // fully charged it trembles in the hand
                    if (_tool != null && fighter != null && fighter.IsCharging && fighter.Charge01 >= 1f)
                        position += axis * (.012f * Mathf.Sin(time * 61f)) + face * (.012f * Mathf.Sin(time * 47f));
                }
            }
            else if (_hold == HoldStyle.Cup)
            {
                // Cupped in the paw, so it stays there through the whole throw. The fuse stays up.
                size *= BallScale / 0.93f;
                position = InHand(hand, BallAt + Vector3.forward * (0.224f * size - BallRadius));
                rotation *= Quaternion.Euler(0, 0, -14);
            }
            else if (_hold == HoldStyle.Crate)
            {
                // Something with sides and a bottom turns with the hand, so the fingers stay outside of it.
                size *= BallScale / 0.93f;
                position = InHand(hand, BallAt + Vector3.forward * (CrateBottom * (size / BallScale - 1f)));
                rotation = Quaternion.LookRotation(HandAxis(hand, Vector3.right), HandAxis(hand, Vector3.forward));
            }
            else
            {
                // Keep the spell directly over the palm, including during a cast.
                float hover = _kind == ShotKind.Fire ? .36f : .31f;
                position = grip + up * (hover + .024f * Mathf.Sin(time * 4)) * size;
                size *= 1f + .24f * wind01;
                // a beam gathers in the hand: the more, the bigger, and it trembles when it is full
                if (_kind == ShotKind.Beam && fighter != null && (fighter.IsCharging || fighter.IsBeamLocked))
                {
                    float full = fighter.IsCharging ? fighter.Charge01 : 1f;
                    size *= 1f + .85f * full + (full >= 1f ? .07f * Mathf.Sin(time * 55f) : 0f);
                    position += up * (.16f * full);
                }
            }
            _holder.SetPositionAndRotation(position, rotation);
            _holder.localScale = Vector3.one * (size * (1f - Mathf.Pow(1f - show, 3f)) /
                Mathf.Max(.0001f, _holder.parent.lossyScale.x));
        }

        static void DestroyNow(Object o)
        {
            if (o == null) return;
            if (Application.isPlaying) Destroy(o);
            else DestroyImmediate(o);
        }
    }
}
