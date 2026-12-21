using System;
using System.IO;
using System.Globalization;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace DawnOfPlay.HitMaster.EditorTools
{
    public static partial class HitMasterBuilder
    {
        const string MotionFolder = "Assets/_Project/Art/Animations/Heroes";
        static readonly string[] MotionSlots = {
            "Idle01", "Run01FWD", "Run01BWD", "Run01Left", "Run01Right",
            "Throw", "GetHit", "Dizzy", "Die01", "Victory01"
        };

        // Same order as Tools/HeroMotion/author.py. This avatar maps neck_01 to Head.
        static readonly HumanBodyBones[] MotionBones = {
            HumanBodyBones.Spine, HumanBodyBones.Chest, HumanBodyBones.UpperChest, HumanBodyBones.Head,
            HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand,
            HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand
        };

        static void BindMotion(AnimatorOverrideController ac, string hero)
        {
            foreach (var slot in MotionSlots)
            {
                string path = $"{MotionFolder}/{hero}_{slot}.anim";
                var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
                if (!clip) throw new InvalidOperationException("Missing hero animation " + path);
                ac[Clip(slot)] = clip;
            }
            EditorUtility.SetDirty(ac);
            AssetDatabase.SaveAssetIfDirty(ac);
        }

        [MenuItem("HitMaster/Animation/Bake Blender hero actions")]
        public static void BakeHeroActions()
        {
            const string input = "Temp/HeroMotion";
            if (!Directory.Exists(input))
                throw new InvalidOperationException("First run Blender with Tools/HeroMotion/author.py");
            if (!AssetDatabase.IsValidFolder(MotionFolder))
                AssetDatabase.CreateFolder("Assets/_Project/Art/Animations", "Heroes");
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(PmrDir + "/Mesh/DefaultCharacterMesh.fbx");
            var instance = UnityEngine.Object.Instantiate(model);
            instance.hideFlags = HideFlags.HideAndDontSave;
            try
            {
                var animator = instance.GetComponent<Animator>();
                var bones = MotionBones.Select(animator.GetBoneTransform).ToArray();
                using (var handler = new HumanPoseHandler(animator.avatar, animator.transform))
                {
                    foreach (var hero in new[] {"Chopper","Blaze","Boomer","Prism","Bombo","Frost"})
                    {
                        foreach (var slot in MotionSlots)
                        {
                            var name = hero + "_" + slot;
                            BakeAction(instance, handler, bones, name, File.ReadAllLines($"{input}/{name}.txt"));
                        }
                        BindMotion(AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>(
                            LeaguePath + hero + ".overrideController"), hero);
                    }
                }
            }
            finally { UnityEngine.Object.DestroyImmediate(instance); }
            // the Blender actions only move the upper body: give legs and hips their per-hero style again
            StyleHeroBodies(true);
        }

        static void BakeAction(GameObject model, HumanPoseHandler handler, Transform[] bones,
            string name, string[] frames)
        {
            var source = Clip(frames[0].Split(' ')[0]);
            int end = frames.Length - 2;
            if (Mathf.RoundToInt(source.length * source.frameRate) != end)
                throw new InvalidDataException("Frame count mismatch for " + name);

            // Retain original root, feet, accessories and clip settings. Convert the Blender
            // world-space rotation changes to Humanoid muscle curves on the game's avatar.
            var before = new HumanPose();
            var after = new HumanPose();
            var rotations = new Quaternion[bones.Length];
            var curves = HumanTrait.MuscleName.Select(_ => new AnimationCurve()).ToArray();
            for (int frame = 0; frame <= end; frame++)
            {
                float t = frame / source.frameRate;
                source.SampleAnimation(model, t);
                handler.GetHumanPose(ref before);
                var values = frames[frame + 1].Split(' ').Select(s => float.Parse(s, CultureInfo.InvariantCulture)).ToArray();
                for (int j = 0; j < bones.Length; j++) rotations[j] = bones[j].rotation;
                for (int j = 0; j < bones.Length; j++)
                {
                    int k = j * 4;
                    bones[j].rotation = new Quaternion(values[k], values[k+1], values[k+2], values[k+3]) * rotations[j];
                }
                handler.GetHumanPose(ref after);
                for (int m = 0; m < curves.Length; m++)
                    curves[m].AddKey(t, after.muscles[m] - before.muscles[m]);
            }

            var result = UnityEngine.Object.Instantiate(source);
            result.name = name;
            result.hideFlags = HideFlags.None;
            var bindings = AnimationUtility.GetCurveBindings(source).Where(b => b.type == typeof(Animator)
                && Array.IndexOf(HumanTrait.MuscleName, b.propertyName) >= 0).ToArray();
            var edited = bindings.Select(b => {
                var original = AnimationUtility.GetEditorCurve(source, b);
                var delta = curves[Array.IndexOf(HumanTrait.MuscleName, b.propertyName)];
                if (delta.keys.All(key => Mathf.Abs(key.value) < .0001f)) return original;
                var curve = new AnimationCurve();
                foreach (var key in delta.keys)
                    curve.AddKey(key.time, original.Evaluate(key.time) + key.value);
                for (int k = 0; k < curve.length; k++) curve.SmoothTangents(k, 0);
                return curve;
            }).ToArray();
            AnimationUtility.SetEditorCurves(result, bindings, edited);
            var path = $"{MotionFolder}/{name}.anim";
            var existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (!existing) AssetDatabase.CreateAsset(result, path);
            else
            {
                EditorUtility.CopySerialized(result, existing);
                AssetDatabase.SaveAssetIfDirty(existing);
                UnityEngine.Object.DestroyImmediate(result);
            }
        }
    }
}
