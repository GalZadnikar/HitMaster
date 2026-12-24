using UnityEngine;

namespace DawnOfPlay.HitMaster
{
    /// <summary>
    /// The line of a beam while it is being charged: as long as it reaches right now and as wide as it will be, for everyone to
    /// see. It comes out of what he holds, like the beam (AimIndicator.LayBeam). When it is let go the line turns white and closes
    /// in, and then the beam is there. It is a copy of the player's aim line.
    /// A Fighter adds this to itself; nothing has to be set up in the scene.
    /// </summary>
    [DefaultExecutionOrder(60)]
    public class ChargeSight : MonoBehaviour
    {
        public Fighter fighter;
        AimIndicator _line;
        ParticleSystem _gather;
        bool _wasFull, _wasLocked;

        void OnDisable() => Hide();

        void LateUpdate()
        {
            bool locked = fighter != null && fighter.IsBeamLocked;
            bool on = fighter != null && fighter.IsAlive && fighter.Charges && (fighter.IsCharging || locked);
            if (!on)
            {
                Hide();
                _wasFull = _wasLocked = false;
                return;
            }
            if (_line == null && !Create()) return;

            var feel = GameFeel.Instance;
            bool own = feel != null && feel.IsLocal(fighter);
            float charge = fighter.Charge01;
            Color team = feel != null ? feel.ColorOf(fighter.team) : Color.white;
            Color color;
            float width = fighter.BeamRadius(locked && fighter.BeamIsUlti) * 2f;
            if (locked)
            {
                float left = fighter.Lock01;
                color = Color.Lerp(Color.white, team, 0.25f * left);
                color.a = 1f;
                width *= Mathf.Lerp(1f, 1.35f, left);
            }
            else
            {
                color = Color.Lerp(team, Color.white, own ? 0.25f : 0.1f);
                color.a = Mathf.Lerp(0.45f, 0.95f, charge);
                if (charge >= 1f) color = Color.Lerp(color, Color.white, 0.5f + 0.5f * Mathf.Sin(Time.time * 22f));
            }
            _line.readyColor = color;
            _line.SetShot(false, width / Mathf.Max(0.1f, _line.width));
            _line.SetFan(fighter, locked && fighter.BeamIsUlti);
            _line.owner = fighter.team;
            _line.Show(fighter.transform.position, fighter.BeamDirection, fighter.BeamLength, true);

            if (_gather != null)
            {
                _gather.transform.position = fighter.ReleasePoint(fighter.transform.position + Vector3.up * 1.15f);
                if (!_gather.isPlaying) _gather.Play();
                var emission = _gather.emission;
                emission.rateOverTime = locked ? 0f : Mathf.Lerp(16f, 46f, charge);
            }
            if (own)
            {
                if (charge >= 1f && !_wasFull) Haptics.Play(HapticKind.Medium);
                if (locked && !_wasLocked) Haptics.Play(HapticKind.Light);
            }
            _wasFull = charge >= 1f;
            _wasLocked = locked;
        }

        bool Create()
        {
            var player = FindFirstObjectByType<PlayerController>(FindObjectsInactive.Include);
            if (player == null || player.indicator == null) return false;
            _line = Instantiate(player.indicator, player.indicator.transform.parent);
            _line.name = name + " beam line";
            _line.targetRing = null;    // the ring is the player's
            _line.scrollSpeed *= 1.8f;
            var gather = Resources.Load<GameObject>("HeroDesign/ChargeGather");
            if (gather != null)
            {
                _gather = Instantiate(gather, GameFeel.Instance != null ? GameFeel.Instance.dynamicRoot : null).GetComponent<ParticleSystem>();
                _gather.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
            return true;
        }

        void Hide()
        {
            if (_line != null) _line.Hide();
            if (_gather != null && _gather.isPlaying) _gather.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }

        void OnDestroy()
        {
            if (_line != null) Destroy(_line.gameObject);
            if (_gather != null) Destroy(_gather.gameObject);
        }
    }
}
