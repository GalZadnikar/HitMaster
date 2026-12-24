using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace DawnOfPlay.HitMaster.EditorTools
{
    // Gulp's own animations. He never touches the ground: he hovers over his vortex, glides head first, pulls the orb out of
    // his belly to throw it, swallows a star when he wins, and is sucked into his own vortex when he is knocked out.
    // Every clip is written from a few key poses below. Change a number, run the menu item, done.
    public static partial class HitMasterBuilder
    {
        /// <summary>
        /// One pose. Metres and degrees for the body; the limbs are Humanoid muscles (-1..1):
        /// arms = down/up, front(-)/back(+), twist, elbow (-1 bent, 1 straight); legs = front(-)/back(+), apart, knee (-1 bent, 1 straight).
        /// </summary>
        class Hover
        {
            public float y = .24f, pitch = -3, roll, yaw;                  // pitch + = forward, roll + = to his left
            public float curl, side, twist;                               // spine: curl - = hunched, + = belly out
            public float nod, tilt, turn;                                 // head
            /// <summary>Heroes that stand: 1 = the feet are not on the ground (a jump, a fall), 'y' alone says how high he is.</summary>
            public float free;
            public float[] la = { -.16f, .26f, .2f, .3f }, ra = { -.3f, .14f, .55f, -.3f };
            public float[] ll = { .02f, .14f, -.2f }, rl = { .3f, .1f, -.5f };
            /// <summary>Right wrist, on top of how it is at rest: forearm twist, hand down-up, hand in-out.</summary>
            public float[] rw = { 0, 0, 0 };

            public static Hover Mix(Hover a, Hover b, float t)
            {
                float M(float x, float z) => Mathf.LerpUnclamped(x, z, t);
                float[] L(float[] x, float[] z) => x.Select((v, i) => M(v, z[i])).ToArray();
                return new Hover
                {
                    y = M(a.y, b.y), pitch = M(a.pitch, b.pitch), roll = M(a.roll, b.roll), yaw = M(a.yaw, b.yaw),
                    curl = M(a.curl, b.curl), side = M(a.side, b.side), twist = M(a.twist, b.twist),
                    free = M(a.free, b.free), nod = M(a.nod, b.nod), tilt = M(a.tilt, b.tilt), turn = M(a.turn, b.turn),
                    la = L(a.la, b.la), ra = L(a.ra, b.ra), ll = L(a.ll, b.ll), rl = L(a.rl, b.rl), rw = L(a.rw, b.rw),
                };
            }
        }

        static float[] F(params float[] v) => v;

        static readonly string[] WristMuscles = { "Right Forearm Twist In-Out", "Right Hand Down-Up", "Right Hand In-Out" };
        /// <summary>What the pose adds to this muscle (only the right wrist has something to add).</summary>
        static float Wrist(string muscle, Hover p)
        {
            int i = Array.IndexOf(WristMuscles, muscle);
            return i < 0 ? 0 : p.rw[i];
        }

        /// <summary>The pose at this moment between keys, eased in and out.</summary>
        static Hover At(float time, params (float at, Hover pose)[] keys)
        {
            if (time <= keys[0].at) return keys[0].pose;
            for (int i = 1; i < keys.Length; i++)
                if (time <= keys[i].at)
                    return Hover.Mix(keys[i - 1].pose, keys[i].pose, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(keys[i - 1].at, keys[i].at, time)));
            return keys[keys.Length - 1].pose;
        }

        [MenuItem("HitMaster/Animation/Build Gulp's animations")]
        public static void BuildGulpMotion()
        {
            const float tau = Mathf.PI * 2;

            // ---- floats, breathes with the whole belly, one hand under the orb, the other rides the air
            GulpClip("Idle01", 2.8f, true, t =>
            {
                float w = t / 2.8f * tau, breath = Mathf.Sin(w);
                return new Hover
                {
                    y = .25f + .06f * breath, pitch = -4 + 2.5f * Mathf.Sin(w + .6f), roll = 3 * Mathf.Sin(w - .4f),
                    curl = .12f + .2f * Mathf.Sin(w + .5f), side = .06f * Mathf.Sin(w), twist = -.08f + .06f * Mathf.Sin(w - .7f),
                    nod = .04f - .1f * breath, tilt = .1f * Mathf.Sin(w - .9f), turn = .08f * Mathf.Sin(w * 2),
                    la = F(-.14f + .12f * Mathf.Sin(w - .8f), .24f, .2f + .1f * Mathf.Sin(w - .4f), .3f - .16f * Mathf.Sin(w - 1.1f)),
                    ra = F(-.3f + .05f * Mathf.Sin(w - .3f), .12f, .56f, -.32f + .06f * breath),
                    ll = F(.04f - .09f * Mathf.Sin(w - .9f), .14f, -.18f + .12f * Mathf.Sin(w - 1.2f)),
                    rl = F(.32f + .09f * Mathf.Sin(w - .6f), .1f, -.5f - .1f * Mathf.Sin(w - 1f)),
                };
            });

            // ---- glides: head first, legs trailing and swimming a little. Leans the way he goes
            const float run = .9f;
            Hover Glide(float t, float pitch, float roll, float[] la, float[] ra, float thigh, float knee, float leftOut, float rightOut, float nod)
            {
                float w = t / run * tau;
                return new Hover
                {
                    y = .21f + .035f * Mathf.Sin(w * 2), pitch = pitch + 2 * Mathf.Sin(w * 2 + 1), roll = roll + 3 * Mathf.Sin(w),
                    curl = .15f, twist = .09f * Mathf.Sin(w), nod = nod, tilt = -roll * .006f,
                    la = F(la[0] + .07f * Mathf.Sin(w), la[1], la[2], la[3]), ra = ra,
                    ll = F(thigh + .16f * Mathf.Sin(w), leftOut, knee + .22f * Mathf.Sin(w - .9f)),
                    rl = F(thigh - .16f * Mathf.Sin(w), rightOut, knee - .22f * Mathf.Sin(w - .9f)),
                };
            }
            float[] orb = F(-.3f, .08f, .55f, -.24f);
            GulpClip("Run01FWD", run, true, t => Glide(t, 31, 0, F(-.36f, .78f, .1f, .7f), orb, .72f, .35f, .06f, .06f, .42f));
            GulpClip("Run01BWD", run, true, t => Glide(t, -19, 0, F(-.05f, -.02f, .2f, .3f), orb, -.02f, .3f, .14f, .14f, -.2f));
            GulpClip("Run01Left", run, true, t => Glide(t, 9, 25, F(-.1f, .3f, .1f, .55f), orb, .42f, .25f, -.45f, .62f, .1f));
            GulpClip("Run01Right", run, true, t => Glide(t, 9, -25, F(.14f, .3f, .1f, .55f), orb, .42f, .25f, .62f, -.45f, .1f));

            // ---- throw: both hands dive to the belly, he folds over them, then everything bursts open and the belly leads.
            // The shot leaves the hand at 0.25 s (Fighter plays the clip at the speed that fits its wind-up).
            var hold = new Hover();
            var dig = new Hover { y = .17f, pitch = 13, curl = -.75f, nod = -.4f, la = F(-.52f, -.1f, -.1f, -.55f), ra = F(-.52f, -.1f, -.1f, -.55f), ll = F(-.25f, .2f, -.5f), rl = F(-.15f, .2f, -.6f) };
            var burst = new Hover { y = .33f, pitch = -15, curl = .8f, nod = .3f, la = F(.06f, .12f, .3f, .85f), ra = F(.02f, -.24f, .35f, .95f), ll = F(.6f, .3f, .4f), rl = F(.7f, .3f, .3f) };
            var after = new Hover { y = .28f, pitch = -8, curl = .4f, la = F(.0f, .2f, .25f, .6f), ra = F(-.08f, -.05f, .4f, .6f), ll = F(.3f, .2f, .1f), rl = F(.45f, .2f, 0) };
            GulpClip("Throw", 20 / 30f, true, t => At(t, (0, hold), (.155f, dig), (.2f, dig), (.265f, burst), (.4f, after), (.66f, hold)));

            // ---- hit: thrown back like a balloon, limbs first
            var hit = new Hover { y = .31f, pitch = -27, roll = 13, curl = -.5f, nod = -.35f, tilt = .3f, la = F(.3f, -.25f, .2f, .5f), ra = F(.22f, -.3f, .2f, .5f), ll = F(-.4f, .3f, .3f), rl = F(-.25f, .35f, .1f) };
            var sway = new Hover { y = .2f, pitch = 9, roll = -7, curl = .2f };
            GulpClip("GetHit", 16 / 30f, true, t => At(t, (0, hold), (.08f, hit), (.16f, hit), (.36f, sway), (.53f, hold)));

            // ---- stunned: sags and swings like something on a string
            GulpClip("Dizzy", 32 / 30f, true, t =>
            {
                float w = t / (32 / 30f) * tau;
                return new Hover
                {
                    y = .13f + .03f * Mathf.Sin(w * 2), pitch = 7 + 13 * Mathf.Sin(w), roll = 16 * Mathf.Cos(w), curl = -.3f,
                    nod = -.3f + .25f * Mathf.Sin(w + 1), tilt = .45f * Mathf.Cos(w + .8f), turn = .3f * Mathf.Sin(w),
                    la = F(-.55f + .06f * Mathf.Sin(w), .3f + .14f * Mathf.Sin(w), 0, .8f), ra = F(-.55f - .06f * Mathf.Sin(w), .3f - .14f * Mathf.Sin(w), 0, .8f),
                    ll = F(.42f + .16f * Mathf.Sin(w - .6f), .16f, .35f), rl = F(.42f - .16f * Mathf.Sin(w - .6f), .16f, .3f),
                };
            });

            // ---- knocked out: one startled breath, then his own vortex takes him: he folds up, spins, and is gone
            var shock = new Hover { y = .42f, pitch = -12, curl = .7f, nod = .4f, la = F(.6f, .1f, .2f, .8f), ra = F(.6f, .1f, .2f, .8f), ll = F(.2f, .5f, .4f), rl = F(.2f, .5f, .4f) };
            var ball = new Hover { y = .12f, pitch = 20, curl = -.9f, nod = -.6f, la = F(-.4f, -.35f, -.2f, -.7f), ra = F(-.4f, -.35f, -.2f, -.7f), ll = F(-.75f, .1f, -.9f), rl = F(-.75f, .1f, -.9f) };
            var gone = Hover.Mix(ball, ball, 0);
            gone.y = -2.3f;
            GulpClip("Die01", 1.15f, false, t =>
            {
                var p = At(t, (0, hold), (.17f, shock), (.27f, shock), (.52f, ball), (1.15f, gone));
                float fall = Mathf.Clamp01((t - .24f) / .91f);
                p.yaw = 1260 * fall * fall;
                return p;
            });

            // ---- victory: opens his arms, breathes in the whole sky, GULP, and rubs his belly while he turns round once
            var open = new Hover { y = .5f, pitch = -13, curl = .6f, nod = .5f, la = F(.42f, .2f, .3f, .85f), ra = F(.42f, .2f, .3f, .85f), ll = F(.45f, .32f, .2f), rl = F(.5f, .3f, .1f) };
            var inhale = new Hover { y = .56f, pitch = -21, curl = 1, nod = .6f, la = F(.2f, -.15f, .2f, .2f), ra = F(.2f, -.15f, .2f, .2f), ll = F(.6f, .3f, .3f), rl = F(.66f, .3f, .2f) };
            var gulp = new Hover { y = .15f, pitch = 15, curl = -.8f, nod = -.45f, la = F(-.5f, -.12f, -.1f, -.5f), ra = F(-.5f, -.12f, -.1f, -.5f), ll = F(-.4f, .3f, -.6f), rl = F(-.35f, .3f, -.6f) };
            var full = new Hover { y = .36f, pitch = -12, curl = .75f, nod = .25f, la = F(-.44f, -.02f, 0, -.42f), ra = F(-.44f, -.02f, 0, -.42f), ll = F(.3f, .25f, 0), rl = F(.4f, .25f, -.1f) };
            GulpClip("Victory01", 2.9f, true, t =>
            {
                var p = At(t, (0, hold), (.32f, open), (.62f, open), (1.0f, inhale), (1.13f, inhale), (1.27f, gulp), (1.4f, gulp), (1.68f, full), (2.55f, full), (2.9f, hold));
                float rub = Mathf.Clamp01((t - 1.6f) * 5) * Mathf.Clamp01((2.6f - t) * 5), w = (t - 1.6f) * 11;
                p = Hover.Mix(p, p, 0);
                p.la[1] += .12f * rub * Mathf.Sin(w);
                p.ra[1] += .12f * rub * Mathf.Sin(w + Mathf.PI);
                p.la[0] += .06f * rub * Mathf.Cos(w);
                p.ra[0] += .06f * rub * Mathf.Cos(w + Mathf.PI);
                p.roll += 6 * rub * Mathf.Sin(w * .5f);
                p.yaw = 360 * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(1.62f, 2.5f, t));
                return p;
            });
            AssetDatabase.SaveAssets();
        }

        static void GulpClip(string slot, float length, bool loop, Func<float, Hover> pose) => PoseClip(LegendName, slot, length, loop, pose);

        /// <summary>
        /// Writes a whole clip from poses. 'stands': the hero is on his feet. Then the leg values are added to the pack's upright stance,
        /// and the lowest foot is put on the ground in every frame (see Hover.free).
        /// </summary>
        static void PoseClip(string hero, string slot, float length, bool loop, Func<float, Hover> pose, bool stands = false)
        {
            const float fps = 30;
            var rest = Clip("Idle01");
            float scale = 1;
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(PmrDir + "/Mesh/DefaultCharacterMesh.fbx");
            if (model.TryGetComponent<Animator>(out var a) && a.humanScale > .01f) scale = a.humanScale;
            int n = Mathf.RoundToInt(length * fps);
            var frames = Enumerable.Range(0, n + 1).Select(f => pose(Mathf.Min(length, f / fps))).ToArray();
            if (loop) frames[n] = frames[0];
            float Still(string property)
            {
                var c = AnimationUtility.GetEditorCurve(rest, EditorCurveBinding.FloatCurve("", typeof(Animator), property));
                return c != null ? c.Evaluate(0) : 0;
            }

            // ---- where each muscle gets its value from
            var muscles = new Dictionary<string, Func<Hover, float>>
            {
                { "Spine Front-Back", p => p.curl * .5f }, { "Chest Front-Back", p => p.curl * .5f }, { "UpperChest Front-Back", p => p.curl * .4f },
                { "Spine Left-Right", p => p.side }, { "Chest Left-Right", p => p.side }, { "Spine Twist Left-Right", p => p.twist }, { "Chest Twist Left-Right", p => p.twist },
                { "Neck Nod Down-Up", p => p.nod * .5f }, { "Head Nod Down-Up", p => p.nod * .7f }, { "Neck Tilt Left-Right", p => p.tilt * .5f }, { "Head Tilt Left-Right", p => p.tilt * .7f },
                { "Neck Turn Left-Right", p => p.turn * .5f }, { "Head Turn Left-Right", p => p.turn * .7f },
            };
            string[] arm = { "Arm Down-Up", "Arm Front-Back", "Arm Twist In-Out", "Forearm Stretch" };
            string[] leg = { "Upper Leg Front-Back", "Upper Leg In-Out", "Lower Leg Stretch" };
            for (int i = 0; i < 4; i++)
            {
                int k = i;
                muscles["Left " + arm[i]] = p => p.la[k];
                muscles["Right " + arm[i]] = p => p.ra[k];
                if (i > 2) continue;
                float restL = stands ? Still("Left " + leg[i]) : 0, restR = stands ? Still("Right " + leg[i]) : 0;
                muscles["Left " + leg[i]] = p => restL + p.ll[k];
                muscles["Right " + leg[i]] = p => restR + p.rl[k];
            }
            if (!stands) muscles["Left Foot Up-Down"] = muscles["Right Foot Up-Down"] = p => -.55f;    // toes hang

            // ---- the body: height over the ground, lean and turn on top of the pack's upright stance
            Vector3 rootT = new Vector3(Still("RootT.x"), Still("RootT.y"), Still("RootT.z"));
            var rootQ = new Quaternion(Still("RootQ.x"), Still("RootQ.y"), Still("RootQ.z"), Still("RootQ.w"));
            var turns = new Quaternion[n + 1];
            for (int f = 0; f <= n; f++)
            {
                var p = frames[f];
                turns[f] = Quaternion.AngleAxis(p.yaw, Vector3.up) * Quaternion.AngleAxis(p.roll, Vector3.forward) * Quaternion.AngleAxis(p.pitch, Vector3.right) * rootQ;
                if (f > 0 && Quaternion.Dot(turns[f], turns[f - 1]) < 0) turns[f] = new Quaternion(-turns[f].x, -turns[f].y, -turns[f].z, -turns[f].w);
            }

            var bindings = new List<EditorCurveBinding>();
            var curves = new List<AnimationCurve>();
            foreach (var binding in AnimationUtility.GetCurveBindings(rest))
            {
                if (binding.type != typeof(Animator)) continue;
                string name = binding.propertyName;
                Func<int, float> value;
                if (name == "RootT.y") value = f => rootT.y + frames[f].y / scale;
                else if (name.StartsWith("RootT.")) value = f => 0;
                else if (name.StartsWith("RootQ.")) { int k = "xyzw".IndexOf(name[6]); value = f => turns[f][k]; }
                else if (muscles.TryGetValue(name, out var muscle)) value = f => muscle(frames[f]);
                else { float still = AnimationUtility.GetEditorCurve(rest, binding).Evaluate(0); value = f => still + Wrist(name, frames[f]); }
                var curve = new AnimationCurve();
                for (int f = 0; f <= n; f++) curve.AddKey(f / fps, value(f));
                bindings.Add(binding);
                curves.Add(Smoothed(curve));
            }

            var clip = new AnimationClip { name = hero + "_" + slot, frameRate = fps };
            AnimationUtility.SetEditorCurves(clip, bindings.ToArray(), curves.ToArray());
            if (stands) OnTheGround(clip, model, rest, scale, frames);
            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = loop;
            settings.stopTime = n / fps;
            // everything stays in the pose: the game moves him, not the clip
            settings.loopBlendOrientation = settings.loopBlendPositionY = settings.loopBlendPositionXZ = true;
            settings.keepOriginalOrientation = settings.keepOriginalPositionY = settings.keepOriginalPositionXZ = true;
            AnimationUtility.SetAnimationClipSettings(clip, settings);

            string path = $"{MotionFolder}/{clip.name}.anim";
            var existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (!existing) AssetDatabase.CreateAsset(clip, path);
            else
            {
                EditorUtility.CopySerialized(clip, existing);
                EditorUtility.SetDirty(existing);
                UnityEngine.Object.DestroyImmediate(clip);
            }
        }
    }
}
