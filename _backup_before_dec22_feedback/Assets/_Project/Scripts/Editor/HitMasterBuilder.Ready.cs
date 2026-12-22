using System;
using UnityEditor;
using UnityEngine;

namespace DawnOfPlay.HitMaster.EditorTools
{
    public static partial class HitMasterBuilder
    {
        // Arm elevation, forward reach, outward twist and elbow extension in Humanoid units.
        static AnimationClip ReadyPose(string hero)
        {
            var right = new Vector4(-.47f, .10f, .48f, .15f);
            var left = new Vector4(-.53f, -.07f, .48f, .55f);
            switch (hero)
            {
                case "Chopper": right = new Vector4(-.49f, .12f, .47f, .05f); break;
                case "Blaze": right = new Vector4(-.38f, .18f, .60f, -.31f); break;
                case "Boomer": right = new Vector4(-.34f, -.04f, .56f, .29f);
                    left = new Vector4(-.49f, .19f, .22f, .11f); break;
                case "Prism": right = new Vector4(-.45f, .18f, .55f, -.44f);
                    left = new Vector4(-.44f, .15f, .18f, .04f); break;
                case "Bombo": right = new Vector4(-.38f, .14f, .38f, -.06f);
                    left = new Vector4(-.39f, .06f, .4f, .27f); break;
                case "Frost": left = new Vector4(-.41f, .16f, .67f, -.29f);
                    right = new Vector4(-.54f, -.15f, .38f, .47f); break;
            }
            // Sample a planted stance. Avoid stretching the original hop and arm swings
            // over the new breath cycle. BodyStyle adds the hero's knee bend and weight shift.
            var pose = UnityEngine.Object.Instantiate(Clip("Idle01"));
            var bindings = AnimationUtility.GetCurveBindings(pose);
            var curves = new AnimationCurve[bindings.Length];
            string[] arm = { "Arm Down-Up", "Arm Front-Back", "Arm Twist In-Out", "Forearm Stretch" };
            for (int i = 0; i < bindings.Length; i++)
            {
                var b = bindings[i];
                float rest = AnimationUtility.GetEditorCurve(pose, b).Evaluate(0);
                float rise = 0, lag = 0;
                for (int j = 0; j < arm.Length; j++)
                {
                    bool l = b.propertyName == "Left " + arm[j];
                    if (!l && b.propertyName != "Right " + arm[j]) continue;
                    rest = l ? left[j] : right[j];
                    if (j == 0) rise = .028f;
                    if (j == 3) { rise = -.048f; lag = -.04f; }
                }
                switch (b.propertyName)
                {
                    case "Spine Front-Back": rise = .045f; break;
                    case "Chest Front-Back": rise = .052f; break;
                    case "Chest Twist Left-Right": rest = hero == "Frost" ? .13f : -.12f; lag = .052f; break;
                    case "Head Turn Left-Right": rest = hero == "Frost" ? -.07f : .07f; lag = -.06f; break;
                    case "Head Nod Down-Up": rest = .04f; rise = -.061f; break;
                    case "Head Tilt Left-Right": lag = .058f; break;
                }
                var c = new AnimationCurve();
                int steps = rise == 0 && lag == 0 ? 1 : 16;
                for (int k = 0; k <= steps; k++)
                {
                    float t = (float)k / steps;
                    float a = t * 2 * Mathf.PI;
                    float slope = 2 * Mathf.PI * (rise * Mathf.Sin(a) + lag * Mathf.Cos(a)) / pose.length;
                    c.AddKey(new Keyframe(t * pose.length, rest + rise * (1 - Mathf.Cos(a)) + lag * Mathf.Sin(a), slope, slope));
                }
                curves[i] = c;
            }
            AnimationUtility.SetEditorCurves(pose, bindings, curves);
            return pose;
        }

        static void SetBreathLength(AnimationClip clip, float length)
        {
            float ratio = length / clip.length;
            var bindings = AnimationUtility.GetCurveBindings(clip);
            var curves = new AnimationCurve[bindings.Length];
            for (int i = 0; i < bindings.Length; i++)
            {
                var curve = AnimationUtility.GetEditorCurve(clip, bindings[i]);
                var keys = curve.keys;
                for (int k = 0; k < keys.Length; k++)
                {
                    keys[k].time *= ratio;
                    keys[k].inTangent /= ratio;
                    keys[k].outTangent /= ratio;
                }
                curve.keys = keys;
                curves[i] = curve;
            }
            AnimationUtility.SetEditorCurves(clip, bindings, curves);
            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.stopTime = length;
            settings.loopTime = true;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
        }
    }
}
