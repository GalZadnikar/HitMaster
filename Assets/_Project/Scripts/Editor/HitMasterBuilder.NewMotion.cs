using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace DawnOfPlay.HitMaster.EditorTools
{
    // How the second pack of heroes moves. Every hero has a body language of its own:
    //   Quill  a cocky little rascal: scurries, whips his arm over his head, jumps round once to show his quills when he wins
    //   Rollo  heavy and good-natured: bowls from below, rolls over his own back, ends up on it with kicking legs
    //   Buzzy  never touches the ground, floats calmly, turns once like a dancer and bows
    //   Volt   plants his feet and aims with both arms, and jumps with his arm to the sky
    // Rule: calm. Nothing may tremble or shake fast (faster than about two swings a second), least of all in the menu, where one
    // looks at the hero for minutes, and in what a tap plays there (Victory01, its first two seconds).
    // Poses are written like Gulp's (see Hover in HitMasterBuilder.GulpMotion.cs); running legs come from the pack through BodyStyle.
    public static partial class HitMasterBuilder
    {
        [MenuItem("HitMaster/Animation/Build the new heroes' animations")]
        public static void BuildNewMotion()
        {
            foreach (string hero in new[] { "Quill", "Rollo", "Buzzy", "Volt" }) BuildMotion(hero);
            AssetDatabase.SaveAssets();
        }

        static void BuildMotion(string hero)
        {
            switch (hero)
            {
                case "Quill": QuillMotion(); break;
                case "Rollo": RolloMotion(); break;
                case "Buzzy": BuzzyMotion(); break;
                case "Volt": VoltMotion(); break;
            }
        }

        // ---------------------------------------------------------------- heroes on their feet

        /// <summary>A pose for somebody who stands: everything at rest, legs as in the pack's stance.</summary>
        static Hover Stand(float[] ra, float[] la, Action<Hover> more = null)
        {
            var p = new Hover { y = 0, pitch = 0, ra = ra, la = la, ll = F(0, 0, 0), rl = F(0, 0, 0) };
            more?.Invoke(p);
            return p;
        }

        static Hover But(Hover from, Action<Hover> change)
        {
            var p = Hover.Mix(from, from, 0);
            change(p);
            return p;
        }

        /// <summary>Shifts every frame so that the lower foot is where it is when he just stands (unless the pose is 'free').</summary>
        static void OnTheGround(AnimationClip clip, GameObject prefab, AnimationClip rest, float scale, Hover[] frames)
        {
            var model = UnityEngine.Object.Instantiate(prefab);
            model.hideFlags = HideFlags.HideAndDontSave;
            model.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            try
            {
                var animator = model.GetComponent<Animator>();
                var feet = new[] { HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot, HumanBodyBones.LeftToes, HumanBodyBones.RightToes }
                    .Select(animator.GetBoneTransform).Where(b => b != null).ToArray();
                rest.SampleAnimation(model, 0);
                float ground = feet.Min(b => b.position.y);
                var binding = EditorCurveBinding.FloatCurve("", typeof(Animator), "RootT.y");
                var curve = AnimationUtility.GetEditorCurve(clip, binding);
                var fixedCurve = new AnimationCurve();
                for (int f = 0; f < frames.Length; f++)
                {
                    float t = f / clip.frameRate;
                    clip.SampleAnimation(model, t);
                    float low = feet.Min(b => b.position.y) - frames[f].y;
                    fixedCurve.AddKey(t, curve.Evaluate(t) + (ground - low) * (1 - Mathf.Clamp01(frames[f].free)) / scale);
                }
                AnimationUtility.SetEditorCurve(clip, binding, Smoothed(fixedCurve));
            }
            finally { UnityEngine.Object.DestroyImmediate(model); }
        }

        /// <summary>
        /// Idle and the four runs: the pack's legs in the hero's own style, and the upper body from 'upper'. It gets the moment in the
        /// loop as an angle; in a run the left leg is furthest in front at 0.
        /// </summary>
        static void GroundMoves(string hero, BodyStyle style, float idleLength, Func<string, float, Hover> upper)
        {
            const float fps = 30;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PmrDir + "/Mesh/DefaultCharacterMesh.fbx");
            var model = UnityEngine.Object.Instantiate(prefab);
            model.hideFlags = HideFlags.HideAndDontSave;
            model.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            try
            {
                var animator = model.GetComponent<Animator>();
                using (var handler = new HumanPoseHandler(animator.avatar, animator.transform))
                    foreach (string slot in BodySlots)
                    {
                        bool idle = slot == "Idle01";
                        var pack = Clip(slot);
                        float length = idle ? idleLength : pack.length;
                        int n = Mathf.Max(2, Mathf.RoundToInt(length * fps));
                        // when the left leg is in front
                        float front = 0;
                        var leg = AnimationUtility.GetEditorCurve(pack, EditorCurveBinding.FloatCurve("", typeof(Animator), "Left Upper Leg Front-Back"));
                        if (!idle && leg != null)
                        {
                            float best = float.MaxValue;
                            for (int f = 0; f < n; f++)
                            {
                                float v = leg.Evaluate(f / fps);
                                if (v >= best) continue;
                                best = v;
                                front = f / (float)n;
                            }
                        }
                        var poses = Enumerable.Range(0, n + 1).Select(f => upper(slot, (f % n / (float)n - front) * Mathf.PI * 2)).ToArray();
                        var muscles = UpperMuscles();
                        var temp = new AnimationClip { frameRate = fps };
                        var bindings = new List<EditorCurveBinding>();
                        var curves = new List<AnimationCurve>();
                        foreach (var b in AnimationUtility.GetCurveBindings(pack))
                        {
                            if (b.type != typeof(Animator)) continue;
                            var source = AnimationUtility.GetEditorCurve(pack, b);
                            var c = new AnimationCurve();
                            for (int f = 0; f <= n; f++)
                                c.AddKey(f / fps, muscles.TryGetValue(b.propertyName, out var m) ? m(poses[f]) : source.Evaluate(idle ? 0 : f % n / fps) + Wrist(b.propertyName, poses[f]));
                            bindings.Add(b);
                            curves.Add(Smoothed(c));
                        }
                        AnimationUtility.SetEditorCurves(temp, bindings.ToArray(), curves.ToArray());

                        string path = $"{MotionFolder}/{hero}_{slot}.anim";
                        var target = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
                        if (!target) AssetDatabase.CreateAsset(target = new AnimationClip(), path);
                        EditorUtility.CopySerialized(temp, target);
                        target.name = hero + "_" + slot;
                        StyleBody(model, animator, handler, temp, target, slot, style);
                        var settings = AnimationUtility.GetAnimationClipSettings(target);
                        settings.loopTime = true;
                        settings.stopTime = n / fps;
                        settings.loopBlendOrientation = settings.loopBlendPositionY = settings.loopBlendPositionXZ = true;
                        settings.keepOriginalOrientation = settings.keepOriginalPositionY = settings.keepOriginalPositionXZ = true;
                        AnimationUtility.SetAnimationClipSettings(target, settings);
                        EditorUtility.SetDirty(target);
                        UnityEngine.Object.DestroyImmediate(temp);
                    }
            }
            finally { UnityEngine.Object.DestroyImmediate(model); }
        }

        static Dictionary<string, Func<Hover, float>> UpperMuscles()
        {
            var o = new Dictionary<string, Func<Hover, float>>
            {
                { "Spine Front-Back", p => p.curl * .5f }, { "Chest Front-Back", p => p.curl * .5f }, { "UpperChest Front-Back", p => p.curl * .4f },
                { "Spine Left-Right", p => p.side }, { "Chest Left-Right", p => p.side }, { "Spine Twist Left-Right", p => p.twist }, { "Chest Twist Left-Right", p => p.twist },
                { "Neck Nod Down-Up", p => p.nod * .5f }, { "Head Nod Down-Up", p => p.nod * .7f }, { "Neck Tilt Left-Right", p => p.tilt * .5f }, { "Head Tilt Left-Right", p => p.tilt * .7f },
                { "Neck Turn Left-Right", p => p.turn * .5f }, { "Head Turn Left-Right", p => p.turn * .7f },
            };
            string[] arm = { "Arm Down-Up", "Arm Front-Back", "Arm Twist In-Out", "Forearm Stretch" };
            for (int i = 0; i < 4; i++)
            {
                int k = i;
                o["Left " + arm[i]] = p => p.la[k];
                o["Right " + arm[i]] = p => p.ra[k];
            }
            return o;
        }

        /// <summary>0 outside from..to, rises and falls quickly inside.</summary>
        static float Gate(float t, float from, float to, float soft = .12f) => Mathf.Clamp01((t - from) / soft) * Mathf.Clamp01((to - t) / soft);
        /// <summary>A hop: 0 at both ends, 1 in the middle.</summary>
        static float Arch(float t, float from, float to) => t <= from || t >= to ? 0 : Mathf.Sin((t - from) / (to - from) * Mathf.PI);
        const float Tau = Mathf.PI * 2;

        // ================================================================ QUILL

        static void QuillMotion()
        {
            const string hero = "Quill";
            float[] fist = F(-.33f, .1f, .5f, -.3f), free = F(-.42f, .12f, .4f, -.15f);
            var hold = Stand(fist, free, p => p.curl = -.12f);

            GroundMoves(hero, new BodyStyle
            {
                lean = 17, stride = .95f, spread = 3, crouch = 13, bounce = 1.5f, roll = 3, twist = 9,
                idleLean = 3, idleSpread = 6, idleCrouch = 8, idleBob = 4, idleRoll = 1.5f, idleSway = .02f,
            }, 3f, (slot, w) =>
            {
                float s = Mathf.Sin(w), c = Mathf.Cos(w);
                if (slot == "Idle01")
                {
                    // breathes, and looks round for somebody to prick
                    float look = Mathf.Sin(w - .5f) * Mathf.Abs(Mathf.Sin(w - .5f));
                    return But(hold, p =>
                    {
                        p.curl = -.1f + .07f * s; p.nod = .05f - .03f * s; p.turn = .16f * look; p.twist = -.06f + .04f * look; p.tilt = .05f * Mathf.Sin(w + 1);
                        p.ra = F(-.33f + .03f * s, .1f, .5f, -.3f - .05f * s); p.la = F(-.42f + .02f * s, .12f + .03f * c, .4f, -.15f - .05f * s);
                    });
                }
                bool back = slot == "Run01BWD";
                return But(hold, p =>
                {
                    p.curl = back ? .05f : -.18f; p.twist = -.12f * c; p.nod = .16f + .05f * Mathf.Sin(w * 2); p.tilt = .08f * c;
                    p.la = F(-.36f, .1f + .42f * c, .35f, -.45f - .12f * c); p.ra = F(-.24f + .04f * Mathf.Sin(w * 2), .02f - .16f * c, .55f, -.42f);
                });
            });

            // ---- throw: over the head, like cracking a whip
            var back1 = Stand(F(.42f, .45f, .55f, -.75f), F(-.12f, -.42f, .35f, .45f), p => { p.curl = .55f; p.twist = -.45f; p.nod = .15f; p.side = -.12f; });
            var whip = Stand(F(-.02f, -.6f, .3f, .95f), F(-.5f, .5f, .3f, -.1f), p => { p.curl = -.75f; p.twist = .42f; p.nod = .25f; p.side = .08f; });
            var down = Stand(F(-.62f, -.45f, .2f, .8f), F(-.45f, .4f, .3f, -.1f), p => { p.curl = -.6f; p.twist = .3f; p.nod = .2f; });
            PoseClip(hero, "Throw", 20 / 30f, true, t => At(t, (0, hold), (.13f, back1), (.17f, back1), (.25f, whip), (.36f, down), (.66f, hold)), true);

            // ---- hit: he makes himself round
            var ouch = Stand(F(-.25f, -.25f, .2f, -.5f), F(-.25f, -.25f, .2f, -.5f), p => { p.pitch = -8; p.curl = -.5f; p.nod = -.3f; p.roll = 4; p.ll = F(-.08f, .1f, -.2f); p.rl = F(-.03f, .1f, -.2f); });
            PoseClip(hero, "GetHit", 16 / 30f, true, t => At(t, (0, hold), (.07f, ouch), (.2f, ouch), (.53f, hold)), true);

            // ---- stunned: the head goes round, the arms hang
            PoseClip(hero, "Dizzy", 32 / 30f, true, t =>
            {
                float w = t / (32 / 30f) * Tau;
                return Stand(F(-.72f, .06f * Mathf.Sin(w), .1f, .55f), F(-.72f, -.06f * Mathf.Sin(w), .1f, .55f), p =>
                {
                    p.pitch = 7 + 7 * Mathf.Sin(w); p.roll = 9 * Mathf.Cos(w); p.curl = -.45f; p.nod = -.25f + .35f * Mathf.Sin(w + .8f); p.tilt = .6f * Mathf.Cos(w + .8f); p.turn = .25f * Mathf.Sin(w);
                    p.ll = F(-.08f, .16f, -.22f); p.rl = F(-.08f, .16f, -.22f);
                });
            }, true);

            // ---- knocked out: rolls up and over like a ball, and stays on his back
            PoseClip(hero, "Die01", 1.2f, false, t =>
            {
                var jump = Stand(F(.3f, .2f, .3f, .6f), F(.3f, .2f, .3f, .6f), p => { p.curl = .4f; p.nod = .3f; });
                var ball = Stand(F(-.35f, -.6f, 0, -.7f), F(-.35f, -.6f, 0, -.7f), p => { p.curl = -1; p.nod = -.8f; p.ll = F(-.8f, .1f, -.9f); p.rl = F(-.8f, .1f, -.9f); p.free = 1; });
                var flat = Stand(F(.05f, .1f, .2f, .7f), F(.05f, .1f, .2f, .7f), p => { p.curl = .1f; p.nod = .1f; p.ll = F(-.32f, .35f, -.25f); p.rl = F(-.2f, .35f, -.35f); p.free = 1; });
                var q = At(t, (0, hold), (.12f, jump), (.3f, ball), (.72f, ball), (.92f, flat), (1.2f, flat));
                q = But(q, p =>
                {
                    float over = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.16f, .84f, t));
                    p.pitch = 270 * over;
                    p.y = Mathf.Lerp(0, -.4f, over) + .42f * Arch(t, .1f, .8f) + .06f * Arch(t, .84f, 1f);
                    p.free = Mathf.Clamp01((t - .1f) / .1f);
                });
                return q;
            }, true);

            // ---- victory: jumps round once, so everybody sees the quills, and puts up his fist
            var arms = Stand(F(.72f, .2f, .4f, .8f), F(-.3f, .3f, .05f, -.55f), p => { p.curl = .3f; p.nod = .2f; p.tilt = -.12f; p.ll = F(0, .16f, 0); p.rl = F(0, .16f, 0); });
            PoseClip(hero, "Victory01", 2.8f, true, t =>
            {
                var down = But(hold, p => { p.curl = -.45f; p.ll = F(-.18f, .16f, -.4f); p.rl = F(-.18f, .16f, -.4f); p.la = F(-.5f, -.2f, .3f, .2f); });
                var air = Stand(F(-.05f, .1f, .5f, -.4f), F(-.05f, .1f, .5f, -.4f), p => { p.curl = .1f; p.ll = F(-.1f, .1f, -.3f); p.rl = F(-.1f, .1f, -.3f); });
                var q = At(t, (0, hold), (.2f, down), (.42f, air), (.72f, air), (.92f, down), (1.2f, arms), (2.4f, arms), (2.8f, hold));
                return But(q, p =>
                {
                    float hop = Arch(t, .24f, .88f);
                    p.yaw = t < .9f ? 360 * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.26f, .86f, t)) : 0;
                    p.y += .42f * hop; p.free = Mathf.Clamp01(hop * 5);
                    p.curl += .06f * Mathf.Sin((t - 1.2f) * 4) * Gate(t, 1.2f, 2.4f);
                });
            }, true);
        }

        // ================================================================ ROLLO

        static void RolloMotion()
        {
            const string hero = "Rollo";
            float[] carry = F(-.44f, .02f, .42f, -.1f), hip = F(-.36f, .34f, .05f, -.5f);
            var hold = Stand(carry, hip, p => { p.curl = .12f; p.nod = -.05f; });

            GroundMoves(hero, new BodyStyle
            {
                lean = 5, stride = .72f, spread = 13, crouch = 9, bounce = 1.05f, roll = 9, twist = 6, sway = .07f,
                idleLean = -5, idleSpread = 13, idleCrouch = 9, idleBob = 4, idleRoll = 2.5f, idleSway = .04f,
            }, 3.2f, (slot, w) =>
            {
                float s = Mathf.Sin(w), c = Mathf.Cos(w);
                if (slot == "Idle01")
                {
                    // breathes with his whole belly and weighs the ball in his hand
                    return But(hold, p =>
                    {
                        p.curl = .12f + .08f * s; p.nod = -.04f - .03f * s; p.turn = -.08f + .1f * Mathf.Sin(w + .5f); p.tilt = .04f * c;
                        p.ra = F(-.44f + .03f * s, .02f, .42f, -.1f - .05f * s); p.la = F(-.36f + .02f * s, .34f, .05f, -.5f);
                    });
                }
                return But(hold, p =>
                {
                    p.curl = .06f; p.twist = -.14f * c; p.side = .06f * c; p.nod = .02f; p.tilt = -.1f * c;
                    p.la = F(-.42f, .05f + .3f * c, .25f, .05f); p.ra = F(-.36f, -.12f - .08f * c, .42f, -.2f);
                });
            });

            // ---- throw: bowling
            var swing = Stand(F(-.42f, .72f, .1f, .8f), F(-.02f, -.35f, .35f, .5f), p => { p.curl = -.35f; p.twist = -.4f; p.nod = .25f; });
            var bowl = Stand(F(-.3f, -.62f, .3f, .95f), F(-.06f, .55f, .3f, .6f), p => { p.curl = -.7f; p.twist = .32f; p.nod = .45f; });
            var up = Stand(F(.22f, -.55f, .35f, .7f), F(-.12f, .45f, .3f, .4f), p => { p.curl = -.1f; p.twist = .25f; p.nod = .2f; });
            PoseClip(hero, "Throw", 20 / 30f, true, t => At(t, (0, hold), (.14f, swing), (.17f, swing), (.25f, bowl), (.4f, up), (.66f, hold)), true);

            // ---- hit: hardly moves, only the head shakes
            var bump = Stand(F(-.3f, .3f, .3f, .2f), F(-.3f, .3f, .3f, .2f), p => { p.pitch = -13; p.curl = .55f; p.nod = -.5f; p.roll = -5; p.rl = F(.16f, .1f, -.1f); p.ll = F(-.1f, .1f, 0); });
            PoseClip(hero, "GetHit", 16 / 30f, true, t => But(At(t, (0, hold), (.09f, bump), (.17f, bump), (.53f, hold)), p => p.turn += .3f * Gate(t, .15f, .5f) * Mathf.Sin(t * 14)), true);

            PoseClip(hero, "Dizzy", 32 / 30f, true, t =>
            {
                float w = t / (32 / 30f) * Tau;
                return Stand(F(-.45f + .1f * Mathf.Sin(w), .1f, .1f, .6f), F(-.45f - .1f * Mathf.Sin(w), .1f, .1f, .6f), p =>
                {
                    p.roll = 13 * Mathf.Sin(w); p.pitch = -4 + 4 * Mathf.Cos(w * 2); p.curl = .2f; p.nod = -.35f; p.tilt = -.5f * Mathf.Sin(w - .5f); p.turn = .3f * Mathf.Cos(w);
                    p.ll = F(-.06f, .3f, -.2f + .15f * Mathf.Sin(w)); p.rl = F(-.06f, .3f, -.2f - .15f * Mathf.Sin(w));
                });
            }, true);

            // ---- knocked out: a beetle on its back
            PoseClip(hero, "Die01", 1.5f, false, t =>
            {
                var reel = Stand(F(.25f, .1f, .3f, .7f), F(.25f, .1f, .3f, .7f), p => { p.curl = .5f; p.nod = -.2f; p.rl = F(.2f, .1f, -.2f); });
                var lie = Stand(F(-.05f, -.45f, .2f, .5f), F(-.05f, -.45f, .2f, .5f), p => { p.curl = -.15f; p.nod = -.2f; p.ll = F(-.72f, .3f, -.3f); p.rl = F(-.72f, .3f, -.3f); p.free = 1; });
                var q = At(t, (0, hold), (.14f, reel), (.5f, lie), (1.5f, lie));
                return But(q, p =>
                {
                    float fall = Mathf.InverseLerp(.12f, .5f, t);
                    fall *= fall;
                    float kick = Gate(t, .52f, 1.5f, .1f) * Mathf.Clamp01((1.5f - t) / .8f), w = t * 27;
                    p.pitch = -88 * fall; p.y = -.2f * fall + .1f * Arch(t, .5f, .68f); p.free = Mathf.Clamp01((t - .12f) / .1f); p.roll += 9 * kick * Mathf.Sin(w * .5f);
                    p.ll[0] += .42f * kick * Mathf.Sin(w); p.rl[0] -= .42f * kick * Mathf.Sin(w); p.ll[2] += .5f * kick * Mathf.Cos(w); p.rl[2] -= .5f * kick * Mathf.Cos(w);
                    p.la[0] += .4f * kick * Mathf.Cos(w); p.ra[0] -= .4f * kick * Mathf.Cos(w);
                });
            }, true);

            // ---- victory: over his own head, and there he is again, arms wide open
            PoseClip(hero, "Victory01", 2.9f, true, t =>
            {
                var duck = Stand(F(-.3f, .5f, .2f, .3f), F(-.3f, .5f, .2f, .3f), p => { p.curl = -.7f; p.ll = F(-.3f, .2f, -.65f); p.rl = F(-.3f, .2f, -.65f); });
                var tuck = Stand(F(-.35f, -.4f, 0, -.3f), F(-.35f, -.4f, 0, -.3f), p => { p.curl = -1; p.nod = -.7f; p.ll = F(-.8f, .2f, -.85f); p.rl = F(-.8f, .2f, -.85f); });
                var land = Stand(F(-.05f, .2f, .3f, .9f), F(-.05f, .2f, .3f, .9f), p => { p.curl = -.45f; p.nod = .35f; p.ll = F(-.32f, .35f, -.6f); p.rl = F(-.32f, .35f, -.6f); });
                var tada = Stand(F(.26f, .3f, .55f, .75f), F(.26f, .3f, .55f, .75f), p => { p.curl = .4f; p.nod = .25f; p.ll = F(0, .25f, -.05f); p.rl = F(0, .25f, -.05f); });
                var q = At(t, (0, hold), (.18f, duck), (.36f, tuck), (.66f, tuck), (.86f, land), (1.0f, land), (1.3f, tada), (2.5f, tada), (2.9f, hold));
                return But(q, p =>
                {
                    float over = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.24f, .82f, t)), air = Arch(t, .22f, .84f);
                    p.pitch += t < .84f ? 360 * over : 0; p.free = Mathf.Clamp01(air * 6); p.y = (.95f * air) * p.free;
                    float sway = Gate(t, 1.3f, 2.5f, .3f) * Mathf.Sin((t - 1.3f) * 4.5f);
                    p.roll += 3 * sway; p.tilt += .1f * sway;
                });
            }, true);
        }

        // ================================================================ BUZZY

        static void BuzzyMotion()
        {
            const string hero = "Buzzy";
            Hover Fly(float t, Action<Hover> more)
            {
                var p = new Hover
                {
                    y = .3f, pitch = 3, curl = .1f, nod = .05f,
                    la = F(-.3f, .22f, .35f, -.25f), ra = F(-.2f, .02f, .55f, -.42f), ll = F(.1f, .1f, -.05f), rl = F(.24f, .08f, -.4f),
                };
                more(p);
                return p;
            }
            PoseClip(hero, "Idle01", 3.2f, true, t =>
            {
                float w = t / 3.2f * Tau, s = Mathf.Sin(w);
                return Fly(t, p =>
                {
                    p.y = .3f + .06f * s; p.roll = 2.5f * Mathf.Sin(w - .5f); p.side = .04f * Mathf.Sin(w - .5f); p.tilt = -.07f * Mathf.Sin(w - .8f); p.turn = .07f * Mathf.Sin(w + 1); p.nod = .05f - .04f * Mathf.Sin(w - .7f);
                    p.la = F(-.3f + .05f * Mathf.Sin(w - .8f), .22f, .35f, -.25f + .05f * s); p.ra = F(-.2f + .03f * Mathf.Sin(w - .4f), .02f, .55f, -.42f);
                    p.ll = F(.1f + .05f * Mathf.Sin(w - 1.2f), .1f, -.05f + .06f * s); p.rl = F(.24f + .05f * Mathf.Sin(w - .9f), .08f, -.4f - .05f * s);
                });
            });
            const float run = .8f;
            void Glide(string slot, float pitch, float roll, float thigh, float nod) => PoseClip(hero, slot, run, true, t =>
            {
                float w = t / run * Tau, s = Mathf.Sin(w);
                return Fly(t, p =>
                {
                    p.y = .27f + .04f * Mathf.Sin(w * 2); p.pitch = pitch + 3 * Mathf.Sin(w * 2 + 1); p.roll = roll + 5 * s; p.nod = nod; p.tilt = -roll * .012f; p.curl = .12f; p.twist = .1f * s;
                    p.la = F(-.42f, .5f + .08f * s, .15f, .35f); p.ra = F(-.22f, -.02f, .55f, -.38f);
                    p.ll = F(thigh + .1f * s, .05f, .15f + .15f * s); p.rl = F(thigh - .1f * s, .05f, .1f - .15f * s);
                });
            });
            Glide("Run01FWD", 27, 0, .66f, .4f);
            Glide("Run01BWD", -20, 0, -.12f, -.2f);
            Glide("Run01Left", 8, 28, .4f, .1f);
            Glide("Run01Right", 8, -28, .4f, .1f);

            var hold = Fly(0, p => { });
            // ---- throw: she lifts the bee, and off it goes
            var kiss = But(hold, p => { p.ra = F(.2f, .32f, .5f, -.5f); p.la = F(-.3f, .3f, .3f, .1f); p.curl = -.3f; p.nod = -.2f; p.turn = .25f; p.pitch = -6; });
            var go = But(hold, p => { p.ra = F(.04f, -.55f, .3f, .95f); p.la = F(-.2f, .62f, .3f, .7f); p.curl = .4f; p.twist = .35f; p.nod = .25f; p.pitch = 14; p.ll = F(.45f, .1f, .2f); p.rl = F(.55f, .1f, .1f); });
            var after = But(hold, p => { p.ra = F(.12f, -.4f, .4f, .8f); p.la = F(-.25f, .5f, .3f, .4f); p.curl = .25f; p.twist = .2f; p.nod = .15f; });
            PoseClip(hero, "Throw", 20 / 30f, true, t => At(t, (0, hold), (.13f, kiss), (.185f, kiss), (.25f, go), (.42f, after), (.66f, hold)));

            // ---- hit: thrown back a little, and up again
            var hit = But(hold, p => { p.y = .36f; p.pitch = -14; p.roll = 8; p.curl = -.35f; p.nod = -.3f; p.la = F(.05f, .1f, .2f, .5f); p.ra = F(.05f, .0f, .3f, .3f); p.ll = F(-.15f, .25f, .1f); p.rl = F(-.05f, .25f, 0); });
            PoseClip(hero, "GetHit", 16 / 30f, true, t => At(t, (0, hold), (.09f, hit), (.2f, hit), (.53f, hold)));

            // ---- stunned: flies in little circles, half asleep
            PoseClip(hero, "Dizzy", 32 / 30f, true, t =>
            {
                float w = t / (32 / 30f) * Tau;
                return new Hover
                {
                    y = .13f + .05f * Mathf.Sin(w * 2), pitch = 16 * Mathf.Sin(w), roll = 20 * Mathf.Cos(w), yaw = 14 * Mathf.Sin(w + .5f), curl = -.4f, nod = -.4f + .2f * Mathf.Sin(w + 1), tilt = .5f * Mathf.Cos(w + .9f),
                    la = F(-.6f, .2f + .2f * Mathf.Sin(w), 0, .7f), ra = F(-.6f, .2f - .2f * Mathf.Sin(w), 0, .7f), ll = F(.3f + .2f * Mathf.Sin(w - .6f), .15f, .3f), rl = F(.3f - .2f * Mathf.Sin(w - .6f), .15f, .3f),
                };
            });

            // ---- knocked out: spirals down and lands on her nose
            PoseClip(hero, "Die01", 1.25f, false, t =>
            {
                var shock = But(hold, p => { p.y = .52f; p.pitch = -16; p.curl = .6f; p.nod = .4f; p.la = F(.5f, .1f, .2f, .8f); p.ra = F(.5f, .1f, .2f, .8f); p.ll = F(.1f, .5f, .3f); p.rl = F(.1f, .5f, .3f); });
                var dive = But(hold, p => { p.y = .1f; p.pitch = 58; p.curl = .3f; p.nod = -.2f; p.la = F(-.1f, .6f, .2f, .8f); p.ra = F(-.1f, .6f, .2f, .8f); p.ll = F(.6f, .2f, .3f); p.rl = F(.7f, .2f, .2f); });
                var flat = But(hold, p => { p.y = -.26f; p.pitch = 87; p.curl = .25f; p.nod = .2f; p.turn = .5f; p.la = F(.2f, .25f, .2f, .5f); p.ra = F(.3f, .2f, .2f, .4f); p.ll = F(.35f, .3f, -.1f); p.rl = F(.3f, .3f, -.5f); });
                var bounce = But(flat, p => { p.y = -.15f; p.ll = F(.8f, .3f, .1f); p.rl = F(.8f, .3f, 0); });
                var q = At(t, (0, hold), (.15f, shock), (.24f, shock), (.55f, dive), (.76f, flat), (.88f, bounce), (1.0f, flat), (1.25f, flat));
                q.yaw = 720 * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.2f, .78f, t));
                return q;
            });

            // ---- victory: one turn like a dancer, and a bow
            PoseClip(hero, "Victory01", 3f, true, t =>
            {
                var gather = But(hold, p => { p.y = .24f; p.curl = -.2f; p.la = F(-.4f, -.1f, .3f, -.2f); p.ra = F(-.4f, -.1f, .3f, -.2f); p.ll = F(.2f, .1f, -.3f); p.rl = F(.2f, .1f, -.3f); });
                var high = But(hold, p => { p.y = .62f; p.curl = .25f; p.nod = .2f; p.la = F(.55f, .1f, .4f, .45f); p.ra = F(.55f, .1f, .4f, .45f); p.ll = F(.05f, .05f, .3f); p.rl = F(.25f, .05f, -.35f); });
                var bow = But(hold, p => { p.y = .3f; p.pitch = 24; p.curl = -.35f; p.nod = -.15f; p.la = F(-.05f, .5f, .3f, .7f); p.ra = F(-.3f, -.3f, .4f, -.4f); p.ll = F(.1f, .1f, -.1f); p.rl = F(.45f, .1f, -.5f); });
                var q = At(t, (0, hold), (.22f, gather), (.7f, high), (1.1f, high), (1.5f, bow), (2.0f, bow), (2.6f, hold), (3f, hold));
                q.yaw = t < 1.3f ? 360 * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.25f, 1.2f, t)) : 0;
                return q;
            });
        }

        // ================================================================ VOLT

        /// <summary>A machine doesn't ease in and out: it goes there at once and stops with a small overshoot.</summary>
        static Hover Snap(float time, params (float at, Hover pose)[] keys)
        {
            int i = 0;
            while (i + 1 < keys.Length && time >= keys[i + 1].at) i++;
            if (i == 0) return keys[0].pose;
            float t = Mathf.Clamp01((time - keys[i].at) / .13f), k = t - 1;
            return Hover.Mix(keys[i - 1].pose, keys[i].pose, 1 + 2.2f * k * k * k + 1.2f * k * k);
        }

        static void VoltMotion()
        {
            const string hero = "Volt";
            // the coil stands upright in his fist, clear of all that hair
            float[] fist = F(.15f, .51f, .33f, -.29f), side = F(-.4f, .02f, .35f, -.45f), wrist = F(.73f, .03f, .32f);
            Hover Pose(float[] ra, float[] la, Action<Hover> more = null) => Stand(ra, la, p => { p.rw = wrist; more?.Invoke(p); });
            var hold = Pose(fist, side);

            GroundMoves(hero, new BodyStyle
            {
                lean = 1, stride = .88f, spread = 6, crouch = 2, bounce = .45f, roll = 0, twist = 0,
                idleLean = -1, idleSpread = 8, idleCrouch = 3, idleBob = 2,
            }, 3.6f, (slot, w) =>
            {
                float t = Mathf.Repeat(w / Tau, 1);
                if (slot == "Idle01")
                {
                    // looks to one side and to the other, and breathes
                    var left = But(hold, p => { p.turn = .32f; p.tilt = .06f; });
                    var right = But(hold, p => { p.turn = -.28f; p.nod = -.04f; });
                    var q = At(t * 3.6f, (0, hold), (.6f, left), (1.3f, left), (2f, right), (2.8f, right), (3.6f, hold));
                    return But(q, p => { p.curl = .06f * Mathf.Sin(w); p.ra[3] += .04f * Mathf.Sin(w); p.la[0] += .02f * Mathf.Sin(w); });
                }
                // arms like pistons
                float piston = Mathf.Clamp(Mathf.Cos(w) * 1.8f, -1, 1);
                return But(hold, p => { p.la = F(-.42f, .02f + .3f * piston, .3f, -.5f); p.ra = F(.12f, .48f - .05f * piston, .33f, -.32f); p.nod = .05f; p.turn = 0; });
            });

            // ---- throw: the arm is drawn while he charges (it stays at 0.13 to 0.2 s then), both hands aim, and the beam pushes him back.
            // the wrist bends so that the coil points at the opponent
            float[] ahead = F(.85f, 0, 1.12f);
            var aim = Pose(F(.52f, .59f, .11f, -.18f), F(-.03f, -.5f, .3f, .55f), p => { p.rw = ahead; p.twist = -.32f; p.nod = .12f; p.turn = .25f; p.curl = .05f; });
            var fire = Pose(F(.37f, -.55f, -.15f, .61f), F(-.08f, -.35f, .3f, -.25f), p => { p.rw = ahead; p.twist = .22f; p.nod = .15f; p.curl = -.12f; });
            var kick = Pose(F(.28f, .31f, .38f, -.18f), F(-.05f, -.2f, .3f, -.3f), p => { p.rw = ahead; p.twist = .02f; p.nod = -.1f; p.curl = .45f; });
            PoseClip(hero, "Throw", 20 / 30f, true, t => t < .235f ? Snap(t, (-1, hold), (0, aim)) : t < .29f ? fire : At(t, (.29f, kick), (.42f, kick), (.66f, hold)), true);

            // ---- hit: a jolt
            var jolt = Pose(F(-.1f, .2f, .4f, .4f), F(-.1f, .2f, .4f, .4f), p => { p.pitch = -10; p.curl = .3f; p.nod = -.4f; p.turn = .5f; p.ll = F(-.08f, .1f, 0); p.rl = F(.12f, .1f, 0); });
            PoseClip(hero, "GetHit", 16 / 30f, true, t => But(Snap(t, (-1, hold), (0, jolt), (.3f, hold)), p => p.turn += .15f * Gate(t, .06f, .4f, .06f) * Mathf.Sin(t * 16)), true);

            // ---- stunned: short circuit
            PoseClip(hero, "Dizzy", 32 / 30f, true, t =>
            {
                float w = t / (32 / 30f) * Tau;
                float R(int k) => .8f * Mathf.Sin(w * (k % 2 + 1) + k * 2.4f);     // swings, it doesn't twitch
                return Pose(F(-.3f + .45f * R(1), .5f * R(2), .3f, .7f * R(3)), F(-.3f + .45f * R(4), .5f * R(5), .3f, .7f * R(6)), p =>
                {
                    p.turn = .8f * R(7); p.tilt = .7f * R(8); p.nod = .4f * R(9); p.roll = 5 * R(10); p.curl = .3f * R(11); p.twist = .25f * R(12);
                    p.ll = F(-.05f, .12f, -.12f); p.rl = F(-.05f, .12f, -.12f);
                });
            }, true);

            // ---- knocked out: the power goes, joint by joint
            PoseClip(hero, "Die01", 1.4f, false, t =>
            {
                var a = Pose(F(-.2f, 0, .4f, .3f), F(-.2f, 0, .4f, .3f), p => { p.nod = -.7f; p.tilt = .3f; });
                var b = Pose(F(-.85f, -.1f, .1f, .75f), F(-.85f, -.1f, .1f, .75f), p => { p.nod = -1; p.tilt = .35f; p.curl = -.4f; p.ll = F(-.1f, .1f, -.3f); p.rl = F(-.1f, .1f, -.3f); });
                var c = Pose(F(-.85f, -.35f, .1f, .8f), F(-.85f, -.35f, .1f, .8f), p => { p.nod = -1.1f; p.tilt = .4f; p.curl = -1; p.pitch = 16; p.ll = F(-.25f, .2f, -.95f); p.rl = F(-.25f, .2f, -.95f); });
                var d = But(c, p => { p.pitch = 24; p.roll = 5; p.ll = F(-.3f, .25f, -1.25f); p.rl = F(-.3f, .25f, -1.25f); });
                return At(t, (0, hold), (.1f, a), (.34f, a), (.48f, b), (.68f, b), (.86f, c), (1.0f, c), (1.14f, d), (1.4f, d));
            }, true);

            // ---- victory: gathers it, jumps, and one arm points at the sky
            PoseClip(hero, "Victory01", 2.8f, true, t =>
            {
                var load = Pose(F(-.6f, -.25f, .3f, .3f), F(-.6f, -.25f, .3f, .3f), p => { p.curl = -.55f; p.nod = -.1f; p.ll = F(-.22f, .18f, -.45f); p.rl = F(-.22f, .18f, -.45f); });
                var jump = Pose(F(.75f, .05f, .4f, .9f), F(.75f, .05f, .4f, .9f), p => { p.curl = .35f; p.nod = .3f; p.ll = F(-.05f, .2f, -.2f); p.rl = F(-.05f, .2f, -.2f); });
                var land = Pose(F(.3f, .1f, .4f, .3f), F(-.2f, .3f, .1f, -.2f), p => { p.curl = -.2f; p.ll = F(-.2f, .22f, -.4f); p.rl = F(-.2f, .22f, -.4f); });
                var point = Pose(F(.8f, .08f, .4f, .95f), F(-.3f, .32f, .05f, -.55f), p => { p.curl = .25f; p.nod = .25f; p.tilt = -.1f; p.twist = .1f; p.ll = F(0, .2f, 0); p.rl = F(0, .2f, 0); });
                var q = At(t, (0, hold), (.32f, load), (.55f, jump), (.75f, jump), (.95f, land), (1.25f, point), (2.4f, point), (2.8f, hold));
                return But(q, p =>
                {
                    float air = Arch(t, .4f, .92f);
                    p.y += .5f * air; p.free = Mathf.Clamp01(air * 5);
                    p.curl += .05f * Mathf.Sin((t - 1.25f) * 4) * Gate(t, 1.25f, 2.4f);
                });
            }, true);
        }
    }
}
