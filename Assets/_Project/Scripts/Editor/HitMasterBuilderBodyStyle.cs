using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace DawnOfPlay.HitMaster.EditorTools
{
    /// <summary>
    /// Gives every hero its own way of standing and running. The Blender pass (HitMasterBuilder.Motion.cs) only
    /// changes the upper body, so idle and run kept the pack's legs and hips for everyone. This pass rewrites the
    /// legs and the body's position / lean of the idle and the four run clips from a few numbers per hero.
    ///
    /// The Blender result of those clips is kept in Art/Animations/Heroes/Base. Every run starts from that copy,
    /// so running it twice gives the same result. The Blender bake refreshes the copies and runs this at its end.
    /// </summary>
    public static partial class HitMasterBuilder
    {
        /// <summary>Angles in degrees, distances in metres on the game's character (about 2 m tall).</summary>
        class BodyStyle
        {
            // run
            public float lean;      // torso pitch while running forward (+ = into the run)
            public float stride = 1f; // leg swing, 1 = as in the pack
            public float spread;    // legs apart (+) or together (-)
            public float crouch;    // knees bent, hips lower
            public float bounce = 1f; // up-down of the hips, 1 = as in the pack
            public float roll;      // rocks onto the foot that is on the ground
            public float twist;     // hips turn with every step
            public float sway;      // hips move sideways onto the foot that is on the ground
            // idle
            public float idleLean, idleSpread, idleCrouch;
            public float idleBob;   // extra knee bend, once per loop
            public float breathLength;
            public float idleRoll, idleSway; // slow rocking / weight shifting
        }

        static readonly Dictionary<string, BodyStyle> BodyStyles = new Dictionary<string, BodyStyle>
        {
            // charges head first, heavy stomps
            { "Chopper", new BodyStyle { lean = 16f, stride = 1.2f, spread = 8f, crouch = 8f, bounce = 1.2f, roll = 4f, twist = 5f,
                idleLean = 5f, idleSpread = 9f, idleCrouch = 9f, idleBob = 4f, idleSway = .024f, breathLength = 2.4f } },
            // upright and springy, always on its toes
            { "Blaze", new BodyStyle { lean = -4f, stride = 0.85f, spread = -2f, bounce = 1.6f, roll = 2f,
                idleLean = -2f, idleCrouch = 5f, idleBob = 5f, idleRoll = 2f, breathLength = 2.1f } },
            // low prowl with long steps and swinging hips
            { "Boomer", new BodyStyle { lean = 10f, stride = 1.3f, spread = 4f, crouch = 18f, bounce = 0.5f, roll = 3f, twist = 12f, sway = 0.05f,
                idleLean = 5f, idleSpread = 7f, idleCrouch = 12f, idleBob = 4f, idleRoll = 3f, idleSway = .047f, breathLength = 2.6f } },
            // stiff little march, nothing wasted
            { "Prism", new BodyStyle { lean = -2f, stride = 0.75f, spread = -3f, bounce = 0.5f,
                idleLean = -3f, idleSpread = -2f, idleBob = 3f, breathLength = 3.2f } },
            // wide waddle, leaning back under the weight
            { "Bombo", new BodyStyle { lean = -8f, stride = 0.7f, spread = 14f, crouch = 6f, bounce = 1.1f, roll = 11f, twist = 3f, sway = 0.09f,
                idleLean = -4f, idleSpread = 13f, idleCrouch = 6f, idleBob = 5f, idleRoll = 3f, idleSway = .035f, breathLength = 2.9f } },
            // glides like a skater: no bounce, long sideways carves
            { "Frost", new BodyStyle { lean = 12f, stride = 1.1f, spread = 1f, crouch = 10f, bounce = 0.15f, roll = -6f, twist = 7f, sway = 0.13f,
                idleLean = 2f, idleCrouch = 5f, idleBob = 4f, idleRoll = 2f, idleSway = .03f, breathLength = 3.4f } },
        };

        /// <summary>Which of the pack's idles each hero's idle was made from (same as Tools/HeroMotion/author.py).</summary>
        static readonly Dictionary<string, string> IdleSource = new Dictionary<string, string>
        {
            { "Chopper", "Idle01" }, { "Blaze", "Idle03" }, { "Boomer", "Idle02" },
            { "Prism", "Idle01" }, { "Bombo", "Idle02" }, { "Frost", "Idle03" },
        };

        const string BodyBaseFolder = MotionFolder + "/Base";
        /// <summary>Lowest a wrist may get: a glove is about this thick around it.</summary>
        const float HandClearance = 0.3f;
        /// <summary>How far an arm may be lifted out to the side to keep its glove out of the floor.</summary>
        const float MaxArmRaise = 36f;

        static readonly string[] BodySlots = { "Idle01", "Run01FWD", "Run01BWD", "Run01Left", "Run01Right" };
        static readonly string[] LegMuscleStarts = { "Left Upper Leg", "Left Lower Leg", "Left Foot", "Left Toes",
            "Right Upper Leg", "Right Lower Leg", "Right Foot", "Right Toes" };
        static readonly string[] ArmMuscleStarts = { "Left Arm ", "Right Arm " };

        [MenuItem("HitMaster/Animation/Restyle hero run and idle (legs and body)")]
        public static void StyleHeroBodiesMenu() => StyleHeroBodies(false);

        /// <param name="freshBake">The hero clips were just written by the Blender bake: take them as the new starting point.</param>
        public static void StyleHeroBodies(bool freshBake)
        {
            if (!AssetDatabase.IsValidFolder(BodyBaseFolder)) AssetDatabase.CreateFolder(MotionFolder, "Base");
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PmrDir + "/Mesh/DefaultCharacterMesh.fbx");
            var model = UnityEngine.Object.Instantiate(prefab);
            model.hideFlags = HideFlags.HideAndDontSave;
            model.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            int done = 0;
            var notes = new List<string>();
            try
            {
                var animator = model.GetComponent<Animator>();
                using (var handler = new HumanPoseHandler(animator.avatar, animator.transform))
                {
                    foreach (var pair in BodyStyles)
                        foreach (var slot in BodySlots)
                        {
                            string name = pair.Key + "_" + slot;
                            var target = AssetDatabase.LoadAssetAtPath<AnimationClip>($"{MotionFolder}/{name}.anim");
                            var pack = Clip(slot == "Idle01" ? IdleSource[pair.Key] : slot);
                            if (pack == null || target == null)
                            {
                                Debug.LogWarning($"[HitMaster] Body style skipped {name}: clip missing.");
                                continue;
                            }
                            var start = BodyBase(name, target, pack, freshBake);
                            if (slot == "Idle01")
                            {
                                var pose = ReadyPose(pair.Key);
                                try
                                {
                                    EditorUtility.CopySerialized(pose, target);
                                    target.name = name;
                                    target.hideFlags = HideFlags.None;
                                    StyleBody(model, animator, handler, pose, target, slot, pair.Value);
                                    SetBreathLength(target, pair.Value.breathLength);
                                }
                                finally { UnityEngine.Object.DestroyImmediate(pose); }
                                done++;
                                continue;
                            }
                            Vector2 raised = StyleBody(model, animator, handler, start, target, slot, pair.Value);
                            if (raised.x > 0f || raised.y > 0f) notes.Add($"{name} arms out {raised.x:0}/{raised.y:0}");
                            done++;
                        }
                }
            }
            finally { UnityEngine.Object.DestroyImmediate(model); }
            AssetDatabase.SaveAssets();
            Debug.Log($"[HitMaster] Body style written to {done} hero clips." +
                      (notes.Count > 0 ? " Arms lifted (left/right degrees) to keep gloves off the floor: " + string.Join(", ", notes) : ""));
        }

        /// <summary>
        /// The clip as Blender left it. Made from the hero clip the first time (with the pack's legs and body put back,
        /// which is all an earlier version of this pass had changed) and again after every Blender bake.
        /// </summary>
        static AnimationClip BodyBase(string name, AnimationClip target, AnimationClip pack, bool refresh)
        {
            string path = $"{BodyBaseFolder}/{name}.anim";
            var existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (existing != null && !refresh) return existing;

            var copy = UnityEngine.Object.Instantiate(target);
            copy.name = name;
            if (!refresh)
            {
                var bindings = new List<EditorCurveBinding>();
                var curves = new List<AnimationCurve>();
                foreach (var binding in AnimationUtility.GetCurveBindings(pack))
                {
                    if (binding.type != typeof(Animator)) continue;
                    bool body = binding.propertyName.StartsWith("RootT.") || binding.propertyName.StartsWith("RootQ.");
                    if (!body && !LegMuscleStarts.Any(s => binding.propertyName.StartsWith(s))) continue;
                    bindings.Add(binding);
                    curves.Add(AnimationUtility.GetEditorCurve(pack, binding));
                }
                AnimationUtility.SetEditorCurves(copy, bindings.ToArray(), curves.ToArray());
            }
            if (existing == null)
            {
                AssetDatabase.CreateAsset(copy, path);
                return copy;
            }
            EditorUtility.CopySerialized(copy, existing);
            existing.name = name;
            UnityEngine.Object.DestroyImmediate(copy);
            EditorUtility.SetDirty(existing);
            return existing;
        }

        /// <summary>Returns how far the left / right arm had to be lifted (degrees).</summary>
        static Vector2 StyleBody(GameObject model, Animator animator, HumanPoseHandler handler,
            AnimationClip start, AnimationClip target, string slot, BodyStyle s)
        {
            Transform hips = animator.GetBoneTransform(HumanBodyBones.Hips);
            Transform[] thigh = { animator.GetBoneTransform(HumanBodyBones.LeftUpperLeg), animator.GetBoneTransform(HumanBodyBones.RightUpperLeg) };
            Transform[] calf = { animator.GetBoneTransform(HumanBodyBones.LeftLowerLeg), animator.GetBoneTransform(HumanBodyBones.RightLowerLeg) };
            Transform[] foot = { animator.GetBoneTransform(HumanBodyBones.LeftFoot), animator.GetBoneTransform(HumanBodyBones.RightFoot) };
            Transform[] toes = { animator.GetBoneTransform(HumanBodyBones.LeftToes), animator.GetBoneTransform(HumanBodyBones.RightToes) };
            Transform[] arm = { animator.GetBoneTransform(HumanBodyBones.LeftUpperArm), animator.GetBoneTransform(HumanBodyBones.RightUpperArm) };
            Transform[] hand = { animator.GetBoneTransform(HumanBodyBones.LeftHand), animator.GetBoneTransform(HumanBodyBones.RightHand) };
            Func<int, float> footY = side => toes[side] != null ? Mathf.Min(foot[side].position.y, toes[side].position.y) : foot[side].position.y;

            bool idle = slot == "Idle01";
            int n = Mathf.Max(2, Mathf.RoundToInt(start.length * start.frameRate));
            Vector3 right = Vector3.right, up = Vector3.up, forward = Vector3.forward;

            // ---- pass 1: what the clip does now (step rhythm, bounce, the middle of each leg's swing)
            var stance = new float[n];
            var hipY = new float[n];
            var meanThigh = new Vector4[2];
            var meanCalf = new Vector4[2];
            float groundLow = float.MaxValue;
            var handLow = new[] { float.MaxValue, float.MaxValue };
            for (int f = 0; f < n; f++)
            {
                start.SampleAnimation(model, f / start.frameRate);
                hipY[f] = hips.position.y;
                groundLow = Mathf.Min(groundLow, Mathf.Min(footY(0), footY(1)));
                stance[f] = footY(1) - footY(0);   // + while the left foot is the one on the ground
                for (int side = 0; side < 2; side++)
                {
                    meanThigh[side] += Aligned(thigh[side].localRotation, meanThigh[side]);
                    meanCalf[side] += Aligned(calf[side].localRotation, meanCalf[side]);
                    handLow[side] = Mathf.Min(handLow[side], hand[side].position.y);
                }
            }
            float hipMin = hipY.Min();
            float stanceMax = stance.Max(v => Mathf.Abs(v));
            var smooth = new float[n];
            for (int f = 0; f < n; f++)
            {
                float v = (stance[(f + n - 1) % n] + 2f * stance[f] + stance[(f + 1) % n]) * 0.25f;
                smooth[f] = stanceMax > 0.01f ? Mathf.Clamp(v / stanceMax, -1f, 1f) : 0f;
            }
            var midThigh = new[] { ToQuaternion(meanThigh[0]), ToQuaternion(meanThigh[1]) };
            var midCalf = new[] { ToQuaternion(meanCalf[0]), ToQuaternion(meanCalf[1]) };
            // a glove that already touched the floor before this pass only has to stay where it was
            var handFloor = new[] { Mathf.Min(HandClearance, handLow[0] - 0.02f), Mathf.Min(HandClearance, handLow[1] - 0.02f) };

            // ---- pass 2: pose every frame the hero's way and read back what changed
            int[] edited = Enumerable.Range(0, HumanTrait.MuscleCount).Where(m =>
                LegMuscleStarts.Any(x => HumanTrait.MuscleName[m].StartsWith(x)) ||
                ArmMuscleStarts.Any(x => HumanTrait.MuscleName[m].StartsWith(x))).ToArray();
            var muscleDelta = new float[HumanTrait.MuscleCount][];
            foreach (int m in edited) muscleDelta[m] = new float[n + 1];
            var moveDelta = new Vector3[n + 1];
            var turnDelta = new Quaternion[n + 1];
            var before = new HumanPose();
            var after = new HumanPose();
            var raise = new float[2];

            // The same pass again with an arm lifted a little further out, until no glove ends up in the floor.
            while (true)
            {
                var low = new[] { float.MaxValue, float.MaxValue };
                for (int f = 0; f < n; f++)
                {
                    float phase = f / (float)n * Mathf.PI * 2f;
                    start.SampleAnimation(model, f / start.frameRate);
                    handler.GetHumanPose(ref before);
                    float ground = Mathf.Min(footY(0), footY(1));
                    Quaternion[] footRotation = { foot[0].rotation, foot[1].rotation };

                    float pitch, roll, yaw, sway, lift, spread, crouch, stride;
                    if (idle)
                    {
                        float wave = 0.5f * (1f - Mathf.Cos(phase));
                        stride = 1f;
                        spread = s.idleSpread;
                        crouch = s.idleCrouch + s.idleBob * wave;
                        pitch = s.idleLean;
                        roll = s.idleRoll * Mathf.Sin(phase);
                        yaw = 0f;
                        sway = -s.idleSway * Mathf.Sin(phase);
                        lift = 0f;
                    }
                    else
                    {
                        float onLeft = smooth[f];
                        stride = s.stride;
                        spread = s.spread;
                        crouch = s.crouch;
                        roll = s.roll * onLeft;
                        yaw = s.twist * onLeft;
                        sway = -s.sway * onLeft;
                        lift = (s.bounce - 1f) * (hipY[f] - hipMin);
                        // lean into the direction of travel
                        switch (slot)
                        {
                            case "Run01BWD": pitch = -0.6f * s.lean; break;
                            case "Run01Left": pitch = 0.3f * s.lean; roll += 0.6f * Mathf.Abs(s.lean); break;
                            case "Run01Right": pitch = 0.3f * s.lean; roll -= 0.6f * Mathf.Abs(s.lean); break;
                            default: pitch = s.lean; break;
                        }
                    }
                    // less bounce must not push a foot through the floor
                    if (lift < 0f) lift = Mathf.Max(lift, groundLow - ground);

                    // legs: bigger or smaller swing, then apart / together and bent
                    for (int side = 0; side < 2; side++)
                    {
                        if (!Mathf.Approximately(stride, 1f))
                        {
                            thigh[side].localRotation = Quaternion.SlerpUnclamped(midThigh[side], thigh[side].localRotation, stride);
                            calf[side].localRotation = Quaternion.SlerpUnclamped(midCalf[side], calf[side].localRotation, stride);
                        }
                        float outward = side == 0 ? -spread : spread;
                        thigh[side].rotation = Quaternion.AngleAxis(outward, forward) * Quaternion.AngleAxis(-crouch, right) * thigh[side].rotation;
                        calf[side].rotation = Quaternion.AngleAxis(2f * crouch, right) * calf[side].rotation;
                    }

                    // hips: lean / rock / turn the body while the legs keep pointing where they were
                    Quaternion[] thighRotation = { thigh[0].rotation, thigh[1].rotation };
                    hips.rotation = Quaternion.AngleAxis(yaw, up) * Quaternion.AngleAxis(roll, forward) * Quaternion.AngleAxis(pitch, right) * hips.rotation;
                    thigh[0].rotation = thighRotation[0];
                    thigh[1].rotation = thighRotation[1];
                    hips.position += right * sway;

                    // feet stay flat, and the lower foot stays at the height it had
                    foot[0].rotation = footRotation[0];
                    foot[1].rotation = footRotation[1];
                    hips.position += up * (ground - Mathf.Min(footY(0), footY(1)) + lift);

                    // arms out to the side by the amount this clip needs
                    for (int side = 0; side < 2; side++)
                    {
                        if (raise[side] > 0f)
                            arm[side].rotation = Quaternion.AngleAxis(side == 0 ? -raise[side] : raise[side], forward) * arm[side].rotation;
                        low[side] = Mathf.Min(low[side], hand[side].position.y);
                    }

                    handler.GetHumanPose(ref after);
                    foreach (int m in edited) muscleDelta[m][f] = after.muscles[m] - before.muscles[m];
                    moveDelta[f] = after.bodyPosition - before.bodyPosition;
                    turnDelta[f] = after.bodyRotation * Quaternion.Inverse(before.bodyRotation);
                }

                bool again = false;
                for (int side = 0; side < 2; side++)
                {
                    if (low[side] >= handFloor[side] || raise[side] >= MaxArmRaise) continue;
                    raise[side] += 6f;
                    again = true;
                }
                if (!again) break;
            }
            // the loop closes exactly
            foreach (int m in edited) muscleDelta[m][n] = muscleDelta[m][0];
            moveDelta[n] = moveDelta[0];
            turnDelta[n] = turnDelta[0];

            // ---- write: starting curve + change, for legs, upper arms and the body's position / rotation
            var bindings = new List<EditorCurveBinding>();
            var curves = new List<AnimationCurve>();
            foreach (var binding in AnimationUtility.GetCurveBindings(start))
            {
                if (binding.type != typeof(Animator)) continue;
                int m = Array.IndexOf(HumanTrait.MuscleName, binding.propertyName);
                if (m < 0 || muscleDelta[m] == null) continue;
                var original = AnimationUtility.GetEditorCurve(start, binding);
                var curve = new AnimationCurve();
                for (int f = 0; f <= n; f++)
                {
                    float t = f / start.frameRate;
                    curve.AddKey(t, original.Evaluate(t) + muscleDelta[m][f]);
                }
                bindings.Add(binding);
                curves.Add(Smoothed(curve));
            }

            var rootT = "xyz".Select(c => AnimationUtility.GetEditorCurve(start, EditorCurveBinding.FloatCurve("", typeof(Animator), "RootT." + c))).ToArray();
            var rootQ = "xyzw".Select(c => AnimationUtility.GetEditorCurve(start, EditorCurveBinding.FloatCurve("", typeof(Animator), "RootQ." + c))).ToArray();
            if (rootT.All(c => c != null) && rootQ.All(c => c != null))
            {
                var newT = new[] { new AnimationCurve(), new AnimationCurve(), new AnimationCurve() };
                var newQ = new[] { new AnimationCurve(), new AnimationCurve(), new AnimationCurve(), new AnimationCurve() };
                Quaternion last = Quaternion.identity;
                for (int f = 0; f <= n; f++)
                {
                    float t = f / start.frameRate;
                    for (int a = 0; a < 3; a++) newT[a].AddKey(t, rootT[a].Evaluate(t) + moveDelta[f][a]);
                    var q = new Quaternion(rootQ[0].Evaluate(t), rootQ[1].Evaluate(t), rootQ[2].Evaluate(t), rootQ[3].Evaluate(t));
                    q = turnDelta[f] * Quaternion.Normalize(q);
                    if (f > 0 && Quaternion.Dot(q, last) < 0f) q = new Quaternion(-q.x, -q.y, -q.z, -q.w);
                    last = q;
                    for (int a = 0; a < 4; a++) newQ[a].AddKey(t, q[a]);
                }
                for (int a = 0; a < 3; a++)
                {
                    bindings.Add(EditorCurveBinding.FloatCurve("", typeof(Animator), "RootT." + "xyz"[a]));
                    curves.Add(Smoothed(newT[a]));
                }
                for (int a = 0; a < 4; a++)
                {
                    bindings.Add(EditorCurveBinding.FloatCurve("", typeof(Animator), "RootQ." + "xyzw"[a]));
                    curves.Add(Smoothed(newQ[a]));
                }
            }

            AnimationUtility.SetEditorCurves(target, bindings.ToArray(), curves.ToArray());
            // Humanoid retargeting can lower the final foot by a few centimetres.
            // Apply one constant correction to preserve the step and the loop seam.
            float lowest = float.MaxValue;
            for (int f = 0; f < n * 2; f++)
            {
                target.SampleAnimation(model, f / (2f * start.frameRate));
                lowest = Mathf.Min(lowest, Mathf.Min(footY(0), footY(1)));
            }
            if (lowest < 0.01f)
            {
                var y = EditorCurveBinding.FloatCurve("", typeof(Animator), "RootT.y");
                var curve = AnimationUtility.GetEditorCurve(target, y);
                var keys = curve.keys;
                for (int k = 0; k < keys.Length; k++)
                    keys[k].value += (0.01f - lowest) / animator.humanScale;
                curve.keys = keys;
                AnimationUtility.SetEditorCurve(target, y, curve);
            }
            EditorUtility.SetDirty(target);
            return new Vector2(raise[0], raise[1]);
        }

        static AnimationCurve Smoothed(AnimationCurve curve)
        {
            for (int k = 0; k < curve.length; k++) curve.SmoothTangents(k, 0f);
            return curve;
        }

        /// <summary>The rotation as a vector, flipped if needed so it can be added to a running sum.</summary>
        static Vector4 Aligned(Quaternion q, Vector4 sum)
        {
            var v = new Vector4(q.x, q.y, q.z, q.w);
            return Vector4.Dot(v, sum) < 0f ? -v : v;
        }

        static Quaternion ToQuaternion(Vector4 sum)
        {
            if (sum.sqrMagnitude < 0.000001f) return Quaternion.identity;
            sum.Normalize();
            return new Quaternion(sum.x, sum.y, sum.z, sum.w);
        }
    }
}
