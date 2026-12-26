using UnityEngine;

namespace DawnOfPlay.HitMaster
{
    /// <summary>
    /// One place for all the juice: hit stop, slow motion, camera shake, particles and popups.
    /// Every number that changes how a hit feels lives here so it can be tuned while playing.
    /// </summary>
    public class GameFeel : MonoBehaviour
    {
        public static GameFeel Instance { get; private set; }

        [Header("Scene references")]
        public CameraShake cameraShake;
        public Camera cam;
        public RectTransform popupLayer;
        public DamagePopup popupPrefab;
        [Tooltip("Parent for projectiles and particles spawned at runtime.")]
        public Transform dynamicRoot;

        [Header("Particles")]
        public GameObject hitVfx;
        public GameObject koVfx;
        public GameObject throwVfx;
        [Header("Poison gas of a long match (MatchGas; set by HitMaster > Art > Build the poison gas)")]
        public Material gasGround;
        public Material gasAbove;
        public ParticleSystem gasClouds;
        [Tooltip("The same in the event arena, which floats in space: a storm of light (HitMaster > Art > Build the space storm).")]
        public Material stormGround, stormAbove;
        public ParticleSystem stormClouds;
        public GameObject missVfx;
        public GameObject splashVfx;
        [Tooltip("Ring + sparks used for bonus pick-ups, broken boxes and traps. Tinted at spawn.")]
        public GameObject burstVfx;

        [Header("Items")]
        public WorldTag itemTagPrefab;
        [Tooltip("UI layer the item tags are created in.")]
        public RectTransform tagLayer;
        public Color trapColor = new Color(0.8f, 0.3f, 1f);
        public float boxHitStop = 0.03f;
        [Range(0f, 1f)] public float boxHitShake = 0.18f;
        [Range(0f, 1f)] public float boxBreakShake = 0.4f;
        [Range(0f, 1f)] public float trapShake = 0.45f;
        [Range(0f, 1f)] public float landingShake = 0.3f;
        [Tooltip("The dark spot and the ring on the ground under something that falls from the sky (SkyShadow).")]
        public Material dropShadow, dropRing;

        [Header("Map hazards and heal box")]
        [Tooltip("Dust and chunks when a stone lands, and pieces when it breaks (tinted).")]
        public GameObject blockerLandVfx, blockerBreakVfx;
        [Tooltip("A bonus box breaks: pieces of glass in its colour.")]
        public GameObject boxBreakVfx;
        [Tooltip("The moment roots, ice or lava become dangerous, one per kind in the order of HazardKind (empty = none).")]
        public GameObject[] hazardVfx = new GameObject[0];
        [Tooltip("Green crosses around a hero who gets health back.")]
        public GameObject healVfx;
        public Color healColor = new Color(0.42f, 1f, 0.45f);

        [Header("Team colours")]
        public Color playerColor = new Color(0.25f, 0.65f, 1f);
        public Color enemyColor = new Color(1f, 0.32f, 0.3f);

        [Header("Hit")]
        [Tooltip("Freeze frame on impact, in real seconds.")]
        public float hitStop = 0.07f;
        [Range(0f, 1f)] public float hitStopTimeScale = 0.02f;
        [Range(0f, 1f)] public float hitShake = 0.5f;
        public float hitKick = 0.22f;

        [Header("K.O.")]
        public float koHitStop = 0.16f;
        [Range(0f, 1f)] public float koShake = 1f;
        public float koKick = 0.5f;
        [Range(0.05f, 1f)] public float koSlowMoScale = 0.25f;
        public float koSlowMoDuration = 0.9f;

        [Header("Champions")]
        [Tooltip("Explosion of a lobbed shot, and the small one when it hit nothing and hops on.")]
        public GameObject explosionVfx, hopVfx;
        [Tooltip("The blast radius both are made for (they are scaled to fit).")]
        public float explosionRadius = 1.7f;
        public Color burnColor = new Color(1f, 0.6f, 0.15f);
        public Color denyColor = new Color(1f, 0.38f, 0.32f);
        [Range(0f, 1f)] public float explosionShake = 0.35f;

        [Header("Multiplayer")]
        [Tooltip("Freeze frames pause this phone's game; keep them short so both phones stay in step.")]
        public float onlineMaxHitStop = 0.04f;

        [Header("Throw")]
        [Range(0f, 1f)] public float throwShake = 0.06f;
        public float throwKick = 0.05f;

        [Header("Popups")]
        public Fighter localFighter;
        int _streak, _lastVolley;
        float _nextNearMiss;
        DamagePopup _callout;

        public void ClearStreak()
        {
            _streak = _lastVolley = 0;
            _nextNearMiss = 0;
            if (_callout) _callout.Rest();
        }

        public Color damageDealtColor = new Color(1f, 0.92f, 0.3f);
        public Color damageTakenColor = new Color(1f, 0.3f, 0.25f);
        public Color dodgeColor = new Color(0.5f, 0.95f, 1f);
        public Color missColor = new Color(0.85f, 0.85f, 0.85f);

        float _hitStopUntil, _slowUntil, _slowScale = 1f;
        /// <summary>How fast the whole game runs (debug panel: slow motion, 0 = paused).</summary>
        [System.NonSerialized] public float speed = 1f;

        /// <summary>
        /// What the camera looks at. Things that happen far away from it have no effects: no sparks, no numbers, no shaking. Only the
        /// Arena mode changes it, where a second battle runs somewhere else at the same time.
        /// </summary>
        [System.NonSerialized] public Vector3 focus;

        /// <summary>Places that can be seen but are none of the player's business: sparks yes, but no numbers and no shaking (the other parts of the base).</summary>
        [System.NonSerialized] public System.Func<Vector3, bool> mute;

        public bool Far(Vector3 p) => Away(p) || (mute != null && mute(p));

        bool Away(Vector3 p)
        {
            p -= focus;
            return p.x * p.x + p.z * p.z > 900f;
        }

        void OnEnable()
        {
            Instance = this;
            if (cam == null) cam = Camera.main;
        }

        void OnDisable()
        {
            Time.timeScale = 1f;
            if (Instance == this) Instance = null;
        }

        void Update()
        {
            float now = Time.unscaledTime;
            float target = 1f;
            if (now < _hitStopUntil) target = hitStopTimeScale;
            else if (now < _slowUntil) target = Mathf.Lerp(1f, _slowScale, Mathf.Clamp01((_slowUntil - now) / 0.3f));
            target *= speed;
            if (!Mathf.Approximately(Time.timeScale, target)) Time.timeScale = target;
        }

        public Color ColorOf(Team team) => team == Team.Player ? playerColor : enemyColor;

        /// <summary>The fighter this phone's player controls (vibration is only for them).</summary>
        public bool IsLocal(Fighter f) => f != null && (localFighter != null ? f == localFighter : f.team == Team.Player);

        // ------------------------------------------------------------------ events

        public void PlayHit(Fighter victim, Fighter attacker, Vector3 point, Vector3 direction, float damage, int volley = 0)
        {
            if (Far(point))
            {
                if (attacker != null) Spawn(hitVfx, point, Quaternion.LookRotation(direction), ColorOf(attacker.team));
                return;
            }
            bool lethal = !victim.IsAlive;
            Color color = ColorOf(attacker.team);
            float hard = lethal ? 1f : victim.HitWeight;    // small hits shake less, and a fan of quills only once
            if (IsLocal(victim)) { if (hard > 0f) Haptics.Play(lethal ? HapticKind.Fail : hard > 0.7f ? HapticKind.Heavy : HapticKind.Light); }
            else if (IsLocal(attacker) && hard > 0f) Haptics.Play(lethal ? HapticKind.Success : hard > 0.7f ? HapticKind.Medium : HapticKind.Light);

            Spawn(lethal ? koVfx : hitVfx, point, Quaternion.LookRotation(direction), color);
            if (hard > 0f) HitStop(lethal ? koHitStop : hitStop * hard);
            if (lethal) SlowMo(koSlowMoScale, koSlowMoDuration);
            if (cameraShake != null && hard > 0f)
            {
                cameraShake.AddTrauma(lethal ? koShake : hitShake * hard);
                cameraShake.Kick(direction, lethal ? koKick : hitKick * hard);
            }

            if (victim == localFighter) _streak = 0;
            if (attacker == localFighter && volley > _lastVolley)
            {
                _streak = volley == _lastVolley + 1 ? _streak + 1 : 1;
                _lastVolley = volley;
                if (!lethal && (_streak == 2 || _streak == 3))
                {
                    Callout(victim, _streak + " HITS!   -" + Mathf.RoundToInt(damage),
                        _streak == 2 ? new Color(1,.87f,.27f) : new Color(1,.58f,.14f), .69f);
                    return;
                }
            }
            if (lethal && attacker == localFighter) _streak = 0;
            bool dealtByPlayer = attacker.team == Team.Player;
            Popup("-" + Mathf.RoundToInt(damage), victim.transform.position + Vector3.up * 2.1f,
                dealtByPlayer ? damageDealtColor : damageTakenColor, lethal ? 1.5f : 1.15f);
        }

        /// <summary>Somebody who was sent out is hit: she is no hero, so it is a small moment, unless that beats her.</summary>
        public void PlayGuardHit(Projectile guard, Fighter by, Vector3 point, float damage, bool beaten)
        {
            if (Far(point)) return;
            Spawn(hitVfx, point, Quaternion.identity, ColorOf(by.team));
            if (IsLocal(by)) Haptics.Play(beaten ? HapticKind.Medium : HapticKind.Light);
            if (cameraShake != null) cameraShake.AddTrauma(beaten ? boxBreakShake : boxHitShake);
            HitStop(boxHitStop);
            Popup("-" + Mathf.RoundToInt(damage), guard.transform.position + Vector3.up * 1.1f, by.team == Team.Player ? damageDealtColor : damageTakenColor, 0.95f);
        }

        public void PlayThrow(Fighter thrower, Vector3 origin, Vector3 direction)
        {
            if (Far(origin)) return;
            Spawn(throwVfx, origin, Quaternion.LookRotation(direction), ColorOf(thrower.team));
            if (IsLocal(thrower)) Haptics.Play(HapticKind.Light);
            if (cameraShake != null && thrower.team == Team.Player)
            {
                cameraShake.AddTrauma(throwShake);
                cameraShake.Kick(-direction, throwKick);
            }
        }

        /// <summary>Warp gates: a shot goes in or comes out.</summary>
        public void PlayWarp(Vector3 position, Vector3 direction, Color color, bool local)
        {
            Spawn(throwVfx, position, Quaternion.LookRotation(direction), color);
            if (local) Haptics.Play(HapticKind.Light);
        }

        public void PlayMiss(Vector3 position, bool overWater)
        {
            if (Far(position)) return;
            if (overWater && Arena.Instance != null && Arena.Instance.Warps)
            {
                // nothing but space there: it burns out instead of splashing
                Spawn(throwVfx, position, Quaternion.identity, new Color(0.72f, 0.5f, 1f));
                return;
            }
            if (overWater && Arena.Instance != null) position.y = Arena.Instance.waterSurfaceY + 0.03f;
            else position.y = 0.05f;
            Spawn(overWater ? splashVfx : missVfx, position, Quaternion.identity, Color.white);
        }

        public void PlayNearMiss(Fighter dodger, Fighter shooter)
        {
            if (Far(dodger.transform.position)) return;
            if (Time.unscaledTime < _nextNearMiss) return;
            if (localFighter && dodger != localFighter && shooter != localFighter) return;
            bool player = dodger.team == Team.Player;
            Callout(dodger, player ? "DODGE!" : "MISS", player ? dodgeColor : missColor, player ? .7f : .58f);
        }

        void Callout(Fighter target, string word, Color color, float scale)
        {
            if (!popupPrefab || !popupLayer) return;
            _nextNearMiss = Time.unscaledTime + .95f;
            if (_callout) _callout.Rest();
            _callout = NewPopup();
            _callout.lifetime = .72f;
            _callout.riseDistance = 84;
            _callout.sideJitter = 0;
            _callout.Show(word, target.transform.position + Vector3.up * 2.1f, color, scale, cam, true);
        }

        public void PlayItemSpawn(Vector3 position)
        {
            if (Far(position)) return;
            position.y = 0.05f;
            Spawn(missVfx, position, Quaternion.identity, Color.white);
        }

        public void PlayBoxHit(BonusBox box, Fighter attacker, Vector3 point, Vector3 direction, bool destroyed)
        {
            if (Far(point)) return;
            Color color = box.Tint;
            Spawn(hitVfx, point, Quaternion.LookRotation(direction), color);
            if (destroyed) Burst(box);

            bool byPlayer = attacker != null && attacker.team == Team.Player;
            if (IsLocal(attacker)) Haptics.Play(destroyed ? HapticKind.Medium : HapticKind.Light);
            if (byPlayer) HitStop(destroyed ? boxHitStop * 2f : boxHitStop);
            if (cameraShake != null) cameraShake.AddTrauma((destroyed ? boxBreakShake : boxHitShake) * (byPlayer ? 1f : 0.5f));
        }

        public void PlayBoxBreak(BonusBox box)
        {
            if (Far(box.transform.position)) return;
            Burst(box);
            if (cameraShake != null) cameraShake.AddTrauma(boxBreakShake * 0.6f);
        }

        void Burst(BonusBox box)
        {
            if (!box.Blocker && boxBreakVfx != null) Spawn(boxBreakVfx, box.transform.position + Vector3.up * PowerCube.Middle, Quaternion.identity, box.Tint);
            else Spawn(box.Blocker && blockerBreakVfx != null ? blockerBreakVfx : burstVfx, box.transform.position + Vector3.up * 0.1f, Quaternion.identity, box.Tint);
        }

        /// <summary>A stone hits the beach: heavier than a box.</summary>
        public void PlayBlockerLanding(Vector3 position)
        {
            if (Far(position)) return;
            position.y = 0.05f;
            Spawn(blockerLandVfx != null ? blockerLandVfx : missVfx, position, Quaternion.identity, Color.white);
            if (cameraShake != null) cameraShake.AddTrauma(landingShake * 1.5f);
        }

        /// <summary>Something begins to come out of the ground.</summary>
        public void PlayHazardStart(Trap trap)
        {
            if (Far(trap.transform.position)) return;
            if (trap.kind == HazardKind.Spikes) { PlayItemSpawn(trap.transform.position); return; }
            if (cameraShake != null) cameraShake.AddTrauma(landingShake * 0.35f);
        }

        /// <summary>Now it is dangerous.</summary>
        public void PlayHazardLive(Trap trap)
        {
            if (Far(trap.transform.position)) return;
            int kind = (int)trap.kind;
            if (kind < hazardVfx.Length && hazardVfx[kind] != null) Spawn(hazardVfx[kind], trap.transform.position + Vector3.up * 0.05f, Quaternion.identity, Hazards.Tint(trap.kind));
            if (cameraShake != null) cameraShake.AddTrauma(landingShake * 0.6f);
        }

        /// <summary>A fighter stepped onto ice or into lava.</summary>
        public void PlayHazardStep(Fighter who, HazardKind kind)
        {
            if (Far(who.transform.position)) return;
            if (IsLocal(who)) Haptics.Play(kind == HazardKind.Lava ? HapticKind.Heavy : HapticKind.Medium);
        }

        /// <summary>Health back at once: a little with every hit on a heal box, more when it breaks.</summary>
        public void PlayHeal(Fighter fighter, float amount, bool whole, Vector3 from)
        {
            if (Far(fighter.transform.position)) return;
            if (IsLocal(fighter)) Haptics.Play(whole ? HapticKind.Success : HapticKind.Light);
            var vfx = Spawn(healVfx, fighter.transform.position + Vector3.up * 0.1f, Quaternion.identity, healColor);
            if (vfx != null)
            {
                vfx.transform.SetParent(fighter.transform, true);
                if (!whole) vfx.transform.localScale *= 0.7f;
            }
            if (whole) Spawn(burstVfx, fighter.transform.position + Vector3.up * 0.1f, Quaternion.identity, healColor);
            int shown = Mathf.RoundToInt(amount);
            Popup(shown > 0 ? "+" + shown : "FULL HEALTH", fighter.transform.position + Vector3.up * (whole ? 3.1f : 2.1f), healColor, shown <= 0 ? 0.75f : whole ? 1.45f : 1f);
        }

        /// <summary>A box was broken by the player from the other island: nobody gets the bonus.</summary>
        public void PlayDeny(Vector3 position, Fighter breaker)
        {
            if (Far(position)) return;
            Spawn(missVfx, new Vector3(position.x, 0.05f, position.z), Quaternion.identity, Color.white);
            Popup("DENIED!", position + Vector3.up * 1.8f, denyColor, 1f);
            if (cameraShake != null) cameraShake.AddTrauma(boxBreakShake * 0.6f);
        }

        /// <summary>A bonus box hits the ground.</summary>
        public void PlayBoxLanding(Vector3 position, Color color)
        {
            if (Far(position)) return;
            position.y = 0.05f;
            Spawn(missVfx, position, Quaternion.identity, Color.white);
            Spawn(burstVfx, position, Quaternion.identity, color);
            if (cameraShake != null) cameraShake.AddTrauma(landingShake);
        }

        /// <summary>A box came down on somebody.</summary>
        public void PlayCrush(Fighter victim, Vector3 position)
        {
            if (Far(position)) return;
            if (IsLocal(victim)) Haptics.Play(HapticKind.Heavy);
            Popup("STUNNED!", victim.transform.position + Vector3.up * 2.4f, trapColor, 1f);
            if (cameraShake != null) cameraShake.AddTrauma(victim.team == Team.Player ? trapShake : trapShake * 0.5f);
            if (victim.team == Team.Player) HitStop(hitStop);
        }

        /// <summary>Beaten, but he will be back in a moment (Fighter.ComeBack).</summary>
        public void PlayGone(Fighter fighter)
        {
            if (Far(fighter.transform.position)) return;
            Spawn(koVfx, fighter.transform.position + Vector3.up, Quaternion.identity, ColorOf(fighter.team));
            if (IsLocal(fighter)) Haptics.Play(HapticKind.Heavy);
            if (cameraShake != null) cameraShake.AddTrauma(koShake * 0.7f);
        }

        /// <summary>A hero is back on the ground after a K.O.</summary>
        public void PlayComeback(Fighter fighter)
        {
            if (Far(fighter.transform.position)) return;
            PlayRespawn(fighter);
            Spawn(missVfx, fighter.transform.position + Vector3.up * 0.05f, Quaternion.identity, Color.white);
            if (cameraShake != null) cameraShake.AddTrauma(landingShake * (IsLocal(fighter) ? 1.4f : 1f));
            if (IsLocal(fighter)) Haptics.Play(HapticKind.Medium);
            else Popup("BACK!", fighter.transform.position + Vector3.up * 2.4f, ColorOf(fighter.team), 1f);
        }

        public void PlayRespawn(Fighter fighter)
        {
            if (Far(fighter.transform.position)) return;
            Spawn(burstVfx, fighter.transform.position + Vector3.up * 0.1f, Quaternion.identity, ColorOf(fighter.team));
        }

        public void PlayBurn(Fighter victim, float amount)
        {
            if (Far(victim.transform.position)) return;
            if (victim == localFighter) _streak = 0;
            Popup("-" + Mathf.RoundToInt(amount), victim.transform.position + Vector3.up * 2.1f, burnColor, 0.7f);
            if (IsLocal(victim)) Haptics.Play(HapticKind.Light);
        }

        /// <summary>The colour of the poison gas in words and numbers.</summary>
        public static readonly Color PoisonColor = new Color(0.72f, 1f, 0.26f);
        /// <summary>And of the storm that comes instead in the event arena.</summary>
        public static readonly Color StormColor = new Color(1f, 0.62f, 1f);

        /// <summary>Somebody stands in the poison gas of a long fight.</summary>
        public void PlayPoison(Fighter victim, float amount)
        {
            if (Far(victim.transform.position)) return;
            if (victim == localFighter) _streak = 0;
            Popup("-" + Mathf.Max(1, Mathf.RoundToInt(amount)), victim.transform.position + Vector3.up * 2.1f, MatchGas.Ink, 0.8f);
            if (IsLocal(victim)) Haptics.Play(HapticKind.Light);
        }

        public void PlayChill(Fighter victim)
        {
            if (Far(victim.transform.position)) return;
            Popup("SLOWED", victim.transform.position + Vector3.up * 2.1f, new Color(0.6f, 0.9f, 1f), 0.7f);
        }

        // ---- a block of ice (Frost's ulti)

        static readonly Color IceColor = new Color(0.62f, 0.93f, 1f);

        /// <summary>Somebody is caught in a block of ice.</summary>
        public void PlayFreeze(Fighter victim)
        {
            if (Far(victim.transform.position)) return;
            if (IsLocal(victim)) Haptics.Play(HapticKind.Heavy);
            Popup("FROZEN!", victim.transform.position + Vector3.up * 3f, IceColor, 1.15f);
            if (cameraShake != null) cameraShake.AddTrauma(trapShake * (victim.team == Team.Player ? 1f : 0.7f));
        }

        /// <summary>The ice is gone: broken by a hit, or melted.</summary>
        public void PlayIceGone(Vector3 position, GameObject vfx, bool broken)
        {
            if (Far(position)) return;
            Spawn(vfx, position, Quaternion.identity, Color.white);
            if (broken && cameraShake != null) cameraShake.AddTrauma(boxBreakShake);
        }

        public void PlaySplit(Vector3 position, Team team)
        {
            if (Far(position)) return;
            Spawn(throwVfx, position, Quaternion.identity, ColorOf(team));
        }

        // ---- black holes

        [Header("Black hole")]
        public Color voidColor = new Color(1f, 0.32f, 0.82f);
        [Range(0f, 1f)] public float holeShake = 0.22f, holeCloseShake = 0.42f;

        public void PlayHoleOpen(Vector3 position, Fighter thrower, bool strong)
        {
            if (Far(position)) return;
            if (IsLocal(thrower)) Haptics.Play(strong ? HapticKind.Heavy : HapticKind.Medium);
            if (cameraShake != null) cameraShake.AddTrauma(holeShake * (strong ? 1.6f : 1f));
        }

        public void PlaySwallow(Vector3 position, Team team) => Spawn(throwVfx, position, Quaternion.identity, voidColor);

        /// <summary>It snaps shut. 'size' = 1 for a normal hole.</summary>
        public void PlayHoleClose(Vector3 position, GameObject vfx, float size, Fighter thrower)
        {
            if (Far(position)) return;
            position.y = 0.1f;
            var go = Spawn(vfx, position, Quaternion.identity, voidColor);
            if (go != null) go.transform.localScale *= size;
            if (cameraShake != null) cameraShake.AddTrauma(holeCloseShake * size);
        }

        /// <param name="hopping">It hit nothing and flies on: a small one, so that the bomb stays in sight.</param>
        /// <param name="own">The bomb's own effect, made for a blast of 'ownRadius' (the mega bomb).</param>
        public void PlayExplosion(Vector3 position, float radius, Team team, bool hopping, GameObject own = null, float ownRadius = 1f)
        {
            if (Far(position)) return;
            position.y = 0.1f;
            var vfx = own != null ? own : hopping && hopVfx != null ? hopVfx : explosionVfx;
            var go = Spawn(vfx != null ? vfx : koVfx, position, Quaternion.identity, ColorOf(team));
            if (go != null && vfx != null) go.transform.localScale = Vector3.one * (radius / Mathf.Max(0.1f, own != null ? ownRadius : explosionRadius));
            if (cameraShake != null) cameraShake.AddTrauma(explosionShake * (own != null ? 1.7f : hopping ? .4f : 1.1f));
            if (own != null) Haptics.Play(HapticKind.Heavy);
        }

        /// <summary>A lobbed shot with an effect of its own came down.</summary>
        public void PlayLanding(GameObject vfx, Vector3 position)
        {
            if (Far(position)) return;
            position.y = 0.12f;
            Spawn(vfx, position, Quaternion.identity, Color.white);
            if (cameraShake != null) cameraShake.AddTrauma(explosionShake * 0.55f);
        }

        /// <summary>Clears freeze frames and slow motion (leaving a match).</summary>
        public void ResetTime()
        {
            _hitStopUntil = _slowUntil = 0f;
            Time.timeScale = 1f;
        }

        public void PlayBonus(Fighter fighter, BonusType type)
        {
            if (Far(fighter.transform.position)) return;
            Color color = Bonus.Color(type);
            if (IsLocal(fighter)) Haptics.Play(HapticKind.Success);
            Spawn(burstVfx, fighter.transform.position + Vector3.up * 0.1f, Quaternion.identity, color);
            Popup(Bonus.Announcement(type, fighter.Champion), fighter.transform.position + Vector3.up * 2.4f, color, 0.95f);
        }

        public void PlayTrap(Fighter victim, Vector3 position, HazardKind kind = HazardKind.Spikes)
        {
            if (Far(position)) return;
            Spawn(burstVfx, position + Vector3.up * 0.1f, Quaternion.identity, trapColor);
            if (IsLocal(victim)) Haptics.Play(HapticKind.Heavy);
            Popup(kind == HazardKind.Roots ? "ROOTED!" : "STUNNED!", victim.transform.position + Vector3.up * 2.4f, trapColor, 1f);
            if (cameraShake != null) cameraShake.AddTrauma(victim.team == Team.Player ? trapShake : trapShake * 0.5f);
            if (victim.team == Team.Player) HitStop(hitStop);
        }

        /// <summary>Label + bar that floats over a world object until that object is destroyed.</summary>
        public WorldTag CreateTag(Transform target, string text, Color color, Vector3 offset)
        {
            if (itemTagPrefab == null || tagLayer == null) return null;
            var tag = Instantiate(itemTagPrefab, tagLayer);
            tag.Follow(target, offset, text, color, cam);
            return tag;
        }

        // ------------------------------------------------------------------ building blocks

        public void HitStop(float seconds)
        {
            if (NetGame.Online) seconds = Mathf.Min(seconds, onlineMaxHitStop);
            _hitStopUntil = Mathf.Max(_hitStopUntil, Time.unscaledTime + seconds);
        }

        public void SlowMo(float scale, float seconds)
        {
            _slowScale = scale;
            _slowUntil = Time.unscaledTime + seconds;
        }

        public void Popup(string text, Vector3 worldPosition, Color color, float scale)
        {
            if (Far(worldPosition)) return;
            if (popupPrefab == null || popupLayer == null) return;
            NewPopup().Show(text, worldPosition, color, scale, cam);
        }

        readonly System.Collections.Generic.Stack<DamagePopup> _spare = new System.Collections.Generic.Stack<DamagePopup>();

        /// <summary>One that is done, or a new one. In front of the others, with the prefab's timing.</summary>
        DamagePopup NewPopup()
        {
            DamagePopup popup = null;
            while (popup == null && _spare.Count > 0) popup = _spare.Pop();
            if (popup == null)
            {
                popup = Instantiate(popupPrefab, popupLayer);
                popup.done = p =>
                {
                    if (p == _callout) _callout = null;
                    _spare.Push(p);
                };
            }
            popup.lifetime = popupPrefab.lifetime;
            popup.riseDistance = popupPrefab.riseDistance;
            popup.sideJitter = popupPrefab.sideJitter;
            popup.transform.SetAsLastSibling();
            return popup;
        }

        /// <summary>A few numbers ready before the first fight (OpeningScreen).</summary>
        public void Prepare(int popups)
        {
            if (popupPrefab == null || popupLayer == null) return;
            var made = new System.Collections.Generic.List<DamagePopup>();
            for (int i = _spare.Count; i < popups; i++) made.Add(NewPopup());
            foreach (var popup in made)
            {
                popup.Show("0123456789", Vector3.zero, Color.white, 1f, cam);
                popup.Rest();
            }
        }

        /// <summary>Spawns a particle prefab. Systems whose name starts with "Tint" take the given colour.</summary>
        public GameObject Spawn(GameObject prefab, Vector3 position, Quaternion rotation, Color tint)
        {
            if (prefab == null || Away(position)) return null;
            var go = Instantiate(prefab, position, rotation, dynamicRoot);
            foreach (var ps in go.GetComponentsInChildren<ParticleSystem>())
            {
                if (!ps.name.StartsWith("Tint")) continue;
                var main = ps.main;
                main.startColor = tint;
            }
            return go;
        }
    }

    public static class UiUtil
    {
        /// <summary>World position -> anchored position inside a full-screen overlay RectTransform.</summary>
        public static bool WorldToOverlay(Camera cam, RectTransform layer, Vector3 world, out Vector2 anchored)
        {
            anchored = Vector2.zero;
            if (cam == null || layer == null) return false;
            Vector3 screen = cam.WorldToScreenPoint(world);
            if (screen.z <= 0f) return false;
            return RectTransformUtility.ScreenPointToLocalPointInRectangle(layer, screen, null, out anchored);
        }
    }
}
