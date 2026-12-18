using UnityEditor;
using UnityEngine;

namespace DawnOfPlay.HitMaster.EditorTools
{
    public static partial class HitMasterBuilder
    {
        const string LeaguePath = "Assets/_Project/Art/Breakwater/LeagueUI/";

        internal static void StyleRoster(Champions roster, RuntimeAnimatorController controller)
        {
            string[] shots = {
                "Chain <color=#FFDF69>three quick</color> cleaver throws.",
                "Leave a <color=#FFDF69>burning pool</color> where the fireball lands.",
                "Hit on the <color=#FFDF69>way out</color> and on the <color=#FFDF69>way back</color>.",
                "<color=#FFDF69>Tap fire again</color> to split the shot sideways.",
                "Lob a bomb over cover. <color=#FFDF69>Misses bounce</color>.",
                "<color=#69DFFF>Blue ammo</color> leaves a slowing ice trail."
            };
            string[] upgrades = {
                "Wider cleavers", "Larger, longer-lasting pool", "Larger boomerang",
                "Four shards instead of two", "Bigger blast radius", "Wider, longer-lasting ice"
            };
            string[] poses = {"Victory01","Victory02","Dance01","Dance02","Victory02","Dance01"};
            string[] idles = {"Idle01","Idle03","Idle02","Idle01","Idle02","Idle03"};
            if(controller is AnimatorOverrideController variant) controller=variant.runtimeAnimatorController;
            foreach(var def in roster.list)
            {
                int i=(int)def.kind;
                def.shotHint=shots[i];
                if(def.kind==ShotKind.Frost) def.tagline="Full ammo charges an ice trail";
                def.specialHint=upgrades[i];
                string path=LeaguePath+def.displayName+".overrideController";
                var ac=AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>(path);
                if(!ac)
                {
                    ac=new AnimatorOverrideController(controller);
                    AssetDatabase.CreateAsset(ac,path);
                }
                ac.runtimeAnimatorController=controller;
                var idle=Clip("Idle01");
                var victory=Clip("Victory01");
                ac[idle]=Clip(idles[i]);
                ac[victory]=Clip(poses[i]);
                EditorUtility.SetDirty(ac);
                AssetDatabase.SaveAssetIfDirty(ac);
                def.animations=ac;
            }
        }

        static Material LeagueMaterial(string name, string texture)
        {
            var path=LeaguePath+name+".mat";
            var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!mat)
            {
                const string source="M_FX_SoftAlpha";
                mat=new Material(AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Materials/"+source+".mat"));
                AssetDatabase.CreateAsset(mat,path);
            }
            if(texture!=null)
            {
                var tex=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Epic Toon FX/Textures/"+texture+".png");
                if(!tex) throw new System.InvalidOperationException("Missing Epic Toon FX texture "+texture);
                mat.SetTexture("_BaseMap",tex);
            }
            else mat.SetTexture("_BaseMap",null);
            mat.SetColor("_BaseColor",Color.white);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static void StyleShot(GameObject root,bool ice)
        {
            var p=root.GetComponent<Projectile>();
            p.trail.sharedMaterial=LeagueMaterial("Ribbon",null);
            p.trail.time=ice?.13f:.17f;
            p.trail.widthMultiplier=ice?.28f:.39f;
            p.trail.startColor=ice?Color.white:new Color(1,.87f,.21f);
            p.trail.endColor=ice?new Color(.14f,.6f,1,.65f):new Color(1,.18f,.04f,.78f);
            var ps=p.sparkles;
            ps.GetComponent<ParticleSystemRenderer>().sharedMaterial=ice?LeagueMaterial("Snow","snowflake"):LeagueMaterial("Sparks","sparkle");
            var main=ps.main;
            main.startSize=new ParticleSystem.MinMaxCurve(.21f,ice?.38f:.32f);
            main.startColor=ice?Color.white:new Color(1,.75f,.08f);
            var emission=ps.emission;
            emission.rateOverDistance=ice?2.6f:4;
        }

        static void StylePatch(GameObject root,bool ice)
        {
            var patch=root.GetComponent<FirePatch>();
            string fieldPath=LeaguePath+(ice?"IceField":"Embers")+".mat";
            var footprint=AssetDatabase.LoadAssetAtPath<Material>(fieldPath);
            var shader=Shader.Find(ice ? "HitMaster/Ice Path" : "HitMaster/Element Field");
            if(!footprint)
            {
                footprint=new Material(shader);
                AssetDatabase.CreateAsset(footprint,fieldPath);
            }
            footprint.shader=shader;
            footprint.SetColor("_BaseColor",ice?new Color(.12f,.68f,1,.62f):new Color(.82f,.17f,.04f,.7f));
            footprint.SetColor("_Rim",ice?new Color(.66f,.96f,1,.95f):new Color(1,.48f,.05f,.95f));
            EditorUtility.SetDirty(footprint);
            patch.glow.GetComponent<Renderer>().sharedMaterial=footprint;
            patch.glow.localScale=Vector3.one*patch.radius*2;
            var ps=patch.flames;
            var r=ps.GetComponent<ParticleSystemRenderer>();
            if(ice) r.sharedMaterial=LeagueMaterial("Snow","snowflake");
            else
            {
                string path=LeaguePath+"Flame.mat";
                var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
                if(!mat)
                {
                    mat=new Material(Shader.Find("HitMaster/Toon Flame"));
                    AssetDatabase.CreateAsset(mat,path);
                }
                r.sharedMaterial=mat;
            }
            r.pivot=new Vector3(0,ice?.18f:.39f,0);
            var main=ps.main;
            main.startColor=Color.white;
            main.startLifetime=new ParticleSystem.MinMaxCurve(.48f,.78f);
            main.startSize=ice?new ParticleSystem.MinMaxCurve(.27f,.48f):new ParticleSystem.MinMaxCurve(.44f,.86f);
            main.startSpeed=ice?.46f:.18f;
            main.prewarm=ice;
            main.maxParticles=ice?12:16;
            var emission=ps.emission;
            emission.rateOverTime=ice?6:15;
            var shape=ps.shape;
            shape.radius=ice?.59f:.65f;
            if (!ice)
            {
                // Step around the pool by roughly 137 degrees per flame to avoid clusters.
                shape.arcMode=ParticleSystemShapeMultiModeValue.Loop;
                shape.arcSpeed=5.73f;
            }
            var color=ps.colorOverLifetime;
            color.enabled=false;
            SizeOverLife(ps,new Keyframe(0,.35f),new Keyframe(.24f,1),new Keyframe(.65f,.92f),new Keyframe(1,0));
        }

        [MenuItem("HitMaster/Refresh elemental effects")]
        public static void RefreshElements()
        {
            foreach(string name in new[]{"FirePatch","FrostPatch","Projectile_Fireball","Projectile_Frostball"})
            {
                using(var scope=new PrefabUtility.EditPrefabContentsScope(ChampDir+"/"+name+".prefab"))
                {
                    if(name.EndsWith("Patch")) StylePatch(scope.prefabContentsRoot,name.Contains("Frost"));
                    else StyleShot(scope.prefabContentsRoot,name.Contains("Frost"));
                }
            }
            foreach(string id in AssetDatabase.FindAssets("t:Material",new[]{LeaguePath.TrimEnd('/')}))
                AssetDatabase.SaveAssetIfDirty(new GUID(id));
        }
    }
}
