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

        [Header("Multiplayer")]
        [Tooltip("Freeze frames pause this phone's game; keep them short so both phones stay in step.")]
        public float onlineMaxHitStop = 0.04f;

        [Header("Throw")]
        [Range(0f, 1f)] public float throwShake = 0.06f;
        public float throwKick = 0.05f;

        [Header("Popups")]
        public Color damageDealtColor = new Color(1f, 0.92f, 0.3f);
        public Color damageTakenColor = new Color(1f, 0.3f, 0.25f);
        public Color dodgeColor = new Color(0.5f, 0.95f, 1f);
        public Color missColor = new Color(0.85f, 0.85f, 0.85f);

        float _hitStopUntil, _slowUntil, _slowScale = 1f;

        void Awake()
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
            if (!Mathf.Approximately(Time.timeScale, target)) Time.timeScale = target;
        }

        public Color ColorOf(Team team) => team == Team.Player ? playerColor : enemyColor;

        // ------------------------------------------------------------------ events

        public void PlayHit(Fighter victim, Fighter attacker, Vector3 point, Vector3 direction, float damage)
        {
            bool lethal = !victim.IsAlive;
            Color color = ColorOf(attacker.team);

            Spawn(lethal ? koVfx : hitVfx, point, Quaternion.LookRotation(direction), color);
            HitStop(lethal ? koHitStop : hitStop);
            if (lethal) SlowMo(koSlowMoScale, koSlowMoDuration);
            if (cameraShake != null)
            {
                cameraShake.AddTrauma(lethal ? koShake : hitShake);
                cameraShake.Kick(direction, lethal ? koKick : hitKick);
            }

            bool dealtByPlayer = attacker.team == Team.Player;
            Popup("-" + Mathf.RoundToInt(damage), victim.transform.position + Vector3.up * 2.1f,
                dealtByPlayer ? damageDealtColor : damageTakenColor, lethal ? 1.5f : 1.15f);
        }

        public void PlayThrow(Fighter thrower, Vector3 origin, Vector3 direction)
        {
            Spawn(throwVfx, origin, Quaternion.LookRotation(direction), ColorOf(thrower.team));
            if (cameraShake != null && thrower.team == Team.Player)
            {
                cameraShake.AddTrauma(throwShake);
                cameraShake.Kick(-direction, throwKick);
            }
        }

        public void PlayMiss(Vector3 position, bool overWater)
        {
            if (overWater && Arena.Instance != null) position.y = Arena.Instance.waterSurfaceY + 0.03f;
            else position.y = 0.05f;
            Spawn(overWater ? splashVfx : missVfx, position, Quaternion.identity, Color.white);
        }

        public void PlayNearMiss(Fighter dodger)
        {
            bool player = dodger.team == Team.Player;
            Popup(player ? "DODGE!" : "MISS", dodger.transform.position + Vector3.up * 2.1f,
                player ? dodgeColor : missColor, player ? 0.9f : 0.7f);
        }

        public void PlayItemSpawn(Vector3 position)
        {
            position.y = 0.05f;
            Spawn(missVfx, position, Quaternion.identity, Color.white);
        }

        public void PlayBoxHit(BonusBox box, Fighter attacker, Vector3 point, Vector3 direction, bool destroyed)
        {
            Color color = Bonus.Color(box.Type);
            Spawn(hitVfx, point, Quaternion.LookRotation(direction), color);
            if (destroyed) Spawn(burstVfx, box.transform.position + Vector3.up * 0.1f, Quaternion.identity, color);

            bool byPlayer = attacker != null && attacker.team == Team.Player;
            if (byPlayer) HitStop(destroyed ? boxHitStop * 2f : boxHitStop);
            if (cameraShake != null) cameraShake.AddTrauma((destroyed ? boxBreakShake : boxHitShake) * (byPlayer ? 1f : 0.5f));
        }

        public void PlayBoxBreak(BonusBox box)
        {
            Spawn(burstVfx, box.transform.position + Vector3.up * 0.1f, Quaternion.identity, Bonus.Color(box.Type));
            if (cameraShake != null) cameraShake.AddTrauma(boxBreakShake * 0.6f);
        }

        /// <summary>Clears freeze frames and slow motion (leaving a match).</summary>
        public void ResetTime()
        {
            _hitStopUntil = _slowUntil = 0f;
            Time.timeScale = 1f;
        }

        public void PlayBonus(Fighter fighter, BonusType type)
        {
            Color color = Bonus.Color(type);
            Spawn(burstVfx, fighter.transform.position + Vector3.up * 0.1f, Quaternion.identity, color);
            Popup(Bonus.Announcement(type), fighter.transform.position + Vector3.up * 2.4f, color, 0.95f);
        }

        public void PlayTrap(Fighter victim, Vector3 position)
        {
            Spawn(burstVfx, position + Vector3.up * 0.1f, Quaternion.identity, trapColor);
            Popup("STUNNED!", victim.transform.position + Vector3.up * 2.4f, trapColor, 1f);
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
            if (popupPrefab == null || popupLayer == null) return;
            var popup = Instantiate(popupPrefab, popupLayer);
            popup.Show(text, worldPosition, color, scale, cam);
        }

        /// <summary>Spawns a particle prefab. Systems whose name starts with "Tint" take the given colour.</summary>
        public GameObject Spawn(GameObject prefab, Vector3 position, Quaternion rotation, Color tint)
        {
            if (prefab == null) return null;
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
