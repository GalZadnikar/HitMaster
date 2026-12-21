using UnityEngine;
using UnityEngine.InputSystem;

namespace DawnOfPlay.HitMaster
{
    // Only the standalone lobby preview uses this camera.
    [RequireComponent(typeof(Camera))]
    public sealed class LobbyShowcase : MonoBehaviour
    {
        public Transform hero;
        public Animator pose;
        public Transform sparks;
        public CanvasGroup nameplate;
        [Tooltip("Height the camera looks at. Lower = the hero sits higher on the screen.")]
        public float lookHeight = .66f;
        public float cameraHeight = 1.65f;
        public float distance = 6f;
        Camera lens;
        bool dragging;
        Vector2 start;
        float heading, original, pressHeading, poseEnd;

        void Awake()
        {
            lens = GetComponent<Camera>();
            original = heading = hero.localEulerAngles.y;
        }

        public void Celebrate()
        {
            pose.CrossFadeInFixedTime("Victory", .12f, 0);
            poseEnd = Time.unscaledTime + 1.65f;
        }

        void LateUpdate()
        {
            var time = Time.unscaledTime;
            var pointer = Pointer.current;
            if (pointer != null)
            {
                var point = pointer.position.ReadValue();
                if (pointer.press.wasPressedThisFrame)
                {
                    var p = lens.ScreenToViewportPoint(point);
                    dragging = p.x > .17f && p.x < .83f && p.y > .35f && p.y < .74f;
                    start = point;
                    pressHeading = heading;
                }
                if (dragging) heading = pressHeading - (point.x - start.x) * 200f / Screen.width;
                if (dragging && !pointer.press.isPressed)
                {
                    dragging = false;
                    if ((point - start).magnitude < Screen.width * .03f)
                    {
                        Celebrate();
                    }
                }
            }
            if (poseEnd > 0 && time >= poseEnd)
            {
                pose.CrossFadeInFixedTime("Locomotion", .2f, 0);
                poseEnd = 0;
            }
            if (nameplate)
                nameplate.alpha = Mathf.MoveTowards(nameplate.alpha, poseEnd > 0 ? 0 : 1, 6 * Time.unscaledDeltaTime);
            if (!dragging) heading = Mathf.LerpAngle(heading, original, 1 - Mathf.Exp(-3f * Time.unscaledDeltaTime));
            hero.localRotation = Quaternion.Euler(0, heading, 0);
            lens.fieldOfView = 2 * Mathf.Rad2Deg * Mathf.Atan(Mathf.Tan(21 * Mathf.Deg2Rad) * Mathf.Max(1f, .5625f / lens.aspect));
            transform.position = new Vector3(.21f * Mathf.Sin(time * .6f), cameraHeight + .035f * Mathf.Sin(time), -distance);
            transform.LookAt(new Vector3(0, lookHeight, 0));
            sparks.Rotate(Vector3.up, 8 * Time.unscaledDeltaTime);
        }
    }
}
