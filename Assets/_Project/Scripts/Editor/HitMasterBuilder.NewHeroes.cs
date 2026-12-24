using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DawnOfPlay.HitMaster.EditorTools
{
    // The second pack of heroes: Quill (a spiky rascal, quills), Rollo (a chubby fellow in dungarees and a beetle cap, balls of mud that
    // grow), Buzzy (queen bee, her bees find their way) and Volt (an electric mad scientist, a beam that has to be charged).
    // They live in the same world as the first ones: a Party Monster body in one strong colour, most faces from the same box of parts,
    // and what that box doesn't have is sculpted (Tools/HeroSculpt, read by HeroSculpt.cs): few, big, soft shapes with clear colours.
    // Only one of the four is an animal, more would be too many next to the first pack. Wilder ideas belong into skins.
    // They are 'secret' until they are released (ChampionDef.secret): switched on in the DEBUG panel only.
    // This builds their looks, what they throw and their place in the roster; HitMasterBuilder.NewMotion.cs makes their animations. Safe to run again: numbers changed in the Inspector are kept.
    // The pictures: in Play mode, in the main menu, HitMaster > Art > Photograph heroes for the cards; then Build Main Menu.
    public static partial class HitMasterBuilder
    {
        internal const int FirstNewHero = 7;

        static bool _startNumbers;

        /// <summary>Forgets what was changed in the Inspector: every number is the one below again.</summary>
        [MenuItem("HitMaster/Balance/New heroes back to their first numbers")]
        public static void NewHeroesFromScratch()
        {
            _startNumbers = true;
            try { BuildNewHeroes(); }
            finally { _startNumbers = false; }
        }

        [MenuItem("HitMaster/Build New Heroes (Quill, Rollo, Buzzy, Volt)")]
        public static void BuildNewHeroes()
        {
            var roster = Object.FindFirstObjectByType<Champions>(FindObjectsInactive.Include);
            if (Application.isPlaying || roster == null) { Debug.LogWarning("Open the game scene (not in Play mode) to build the heroes."); return; }
            HeroDesign.InkParts("Eye02", "Mouth01", "Bodypart10", "Eye03", "Mouth03");
            UseClay("Hero");
            foreach (string icon in new[] { "Quills", "Mud", "Bee", "Beam" }) AsSprite(LeaguePath + icon + ".png");
            foreach (string icon in Boosts.Icons) if (icon.StartsWith("PU_") && !AssetDatabase.LoadAssetAtPath<Sprite>(PowerDir + icon + ".png")) AsSprite(PowerDir + icon + ".png");
            if (_startNumbers) roster.list = roster.list.Take(FirstNewHero).ToArray();
            Enter(roster, "Quill", QuillHero);
            Enter(roster, "Rollo", RolloHero);
            Enter(roster, "Buzzy", BuzzyHero);
            Enter(roster, "Volt", VoltHero);
            SkinClay.SavePalette(SkinDir + "HeroPalette.asset");
            UseClay("Skin");
            SetRarities(roster);
            EditorUtility.SetDirty(roster);
            EditorSceneManager.MarkSceneDirty(roster.gameObject.scene);
            AssetDatabase.SaveAssets();
            Debug.Log("[HitMaster] " + roster.list.Length + " heroes in the roster.");
        }

        /// <summary>Finds the hero or adds it at the end of the roster (its place is what travels between phones), and dresses it.</summary>
        static void Enter(Champions roster, string name, Action<ChampionDef, bool> make)
        {
            var def = roster.list.FirstOrDefault(d => d.displayName == name);
            bool fresh = def == null;
            if (fresh) def = new ChampionDef { displayName = name, secret = true };
            make(def, fresh);
            def.portrait = AssetDatabase.LoadAssetAtPath<Sprite>(LeaguePath + name + ".png");
            def.cardArt = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/Breakwater/HeroCards/" + name + ".png");
            BuildMotion(name);
            string path = LeaguePath + name + ".overrideController";
            var ac = AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>(path);
            var basis = roster.list[0].animations != null ? roster.list[0].animations.runtimeAnimatorController : null;
            if (!ac)
            {
                ac = new AnimatorOverrideController(basis);
                AssetDatabase.CreateAsset(ac, path);
            }
            if (basis != null) ac.runtimeAnimatorController = basis;
            BindMotion(ac, name);
            def.animations = ac;
            if (fresh) roster.list = roster.list.Concat(new[] { def }).ToArray();
        }

        /// <summary>A projectile of a new hero. DressShot (called when it is saved) gives it its looks.</summary>
        static Projectile NewShot(string name, ShotKind kind, float radius, Action<Projectile> numbers)
        {
            var kept = AssetDatabase.LoadAssetAtPath<Projectile>(ChampDir + "/" + name + ".prefab");
            var p = NewProjectile(name, kind, 1f, Load<Material>(MatDir + "/M_BlobShadow.mat"), Load<Material>(MatDir + "/M_FX_TrailAdd.mat"),
                Load<Material>(MatDir + "/M_FX_SoftAdd.mat"), Color.white, .2f, .4f, 2f, out _, out GameObject root);
            p.radius = radius;
            numbers(p);
            if (kept && !_startNumbers)
            {
                // what was tuned in the Inspector stays
                p.radius = kept.radius; p.powerScale = kept.powerScale; p.nearMissDistance = kept.nearMissDistance;
                p.growSize = kept.growSize; p.growDamage = kept.growDamage; p.growDistance = kept.growDistance;
                p.turnRate = kept.turnRate; p.straightFor = kept.straightFor; p.beamTime = kept.beamTime; p.beamLook = kept.beamLook;
                p.guardHealth = kept.guardHealth; p.guardTime = kept.guardTime; p.guardSpeed = kept.guardSpeed; p.guardSway = kept.guardSway; p.guardBody = kept.guardBody; p.guardReach = kept.guardReach;
                p.guardAim = kept.guardAim; p.guardDash = kept.guardDash; p.guardRest = kept.guardRest; p.guardDashSpeed = kept.guardDashSpeed;
            }
            return SaveProjectile(root, name);
        }

        /// <summary>How the new shots look in flight. False = not one of them.</summary>
        static bool DressNewShot(Projectile p, Transform spin, Transform t, string name)
        {
            Mesh Clay(string mesh) => Load<Mesh>(MeshPath(mesh));
            var props = Load<Material>(SkinDir + "HeroProps.mat");
            if (name.EndsWith("Quill"))
            {
                spin.localScale = Vector3.one;
                p.spinSpeed = 0;
                Solid(spin, "Quill", Clay("Quill_Dart"), props, V(0, 0, 0), V(90, 0, 0), 1.3f);
                p.trail = Ribbon(t, "Trail", TrailMaterial("Quill", .3f, 2.4f, .5f), .13f, .26f, Vector3.zero, .8f);
                p.impactVfx = BuildImpact("Quill", "sparkle2", 1, "ffffff", "f0c795", "7a4322", .6f);
            }
            else if (name.EndsWith("Mud"))
            {
                spin.localScale = Vector3.one;
                p.spinSpeed = 0;
                Solid(spin, "Ball", Clay("Rollo_Ball"), props);
                p.trail = Ribbon(t, "Trail", TrailMaterial("Mud", .9f, 2.2f, .3f), .3f, .7f, V(0, -.7f, 0));
                p.trail.alignment = LineAlignment.TransformZ;
                p.trail.transform.localRotation = Quaternion.Euler(90, 0, 0);
                p.sparkles = Wake(t, "Sparkles", "cloud_2x2_outlined", Rgb("c98d58"), Rgb("8a5530"), .6f, .5f, 2.6f, .3f, .1f, 1.5f);
                p.sparkles.transform.localPosition = V(0, -.75f, -.2f);
                Sheet(p.sparkles, 2);
                p.impactVfx = MeshImpact("Mud", "f6dcae", "a8683a", "8a5530", 1.05f, new[] { Clay("Rollo_Clump"), Clay("Rollo_Leaf"), Clay("Rollo_Clump") }, .34f);
            }
            else if (name.EndsWith("Bee"))
            {
                spin.localScale = Vector3.one * .74f;
                p.spinSpeed = 0;
                Solid(spin, "Bee", Clay("Buzzy_Bee"), props);
                p.wings = new Transform[2];
                for (int i = 0; i < 2; i++)
                {
                    var wing = Solid(spin, "Wing" + i, Clay("Buzzy_BeeWing"), props, V(i == 0 ? .07f : -.07f, .19f, -.02f)).transform;
                    wing.localScale = V(i == 0 ? 1 : -1, 1, 1);
                    p.wings[i] = wing;
                }
                p.trail = Ribbon(t, "Trail", TrailMaterial("Honey", .55f, 2.6f, .6f), .2f, .26f, Vector3.zero, .8f);
                p.sparkles = Wake(t, "Sparkles", "sparkle2", Rgb("ffe98a"), Rgb("ffb01f"), .22f, .45f, 1.8f, .2f);
                p.impactVfx = BuildImpact("Honey", "sparkle2", 1, "fffbe0", "ffc21f", "f0a01a", .8f);
            }
            else if (name.EndsWith("Sister"))
            {
                spin.localScale = Vector3.one * 1.35f;
                p.spinSpeed = 0;
                Solid(spin, "Bee", Clay("Buzzy_Sister"), props);
                p.wings = new Transform[2];
                for (int i = 0; i < 2; i++)
                {
                    int s = i == 0 ? 1 : -1;
                    p.wings[i] = Solid(spin, "Wing" + i, Clay("Buzzy_SisterWing"), props, V(s * .07f, .2f, -.06f)).transform;
                    p.wings[i].localScale = V(s, 1, 1);
                }
                p.sparkles = Wake(t, "Sparkles", "sparkle2", Rgb("ffe98a"), Rgb("ff8ab8"), .26f, .5f, 1.1f, .3f);
                p.impactVfx = BuildImpact("Honey", "sparkle2", 1, "fffbe0", "ffc21f", "f0a01a", .8f);
            }
            else if (name.EndsWith("Beam"))
            {
                var mat = Lightning(LeaguePath + "Beam.mat", VoltLight);
                p.beams = new LineRenderer[2];
                for (int i = 0; i < 2; i++)
                {
                    var old = t.Find("Beam" + i);
                    if (old) Object.DestroyImmediate(old.gameObject);
                    var line = new GameObject("Beam" + i).AddComponent<LineRenderer>();
                    line.transform.SetParent(t, false);
                    line.sharedMaterial = mat;
                    line.useWorldSpace = true;
                    line.positionCount = 2;
                    line.numCapVertices = 8;
                    line.textureMode = LineTextureMode.Stretch;
                    line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    line.receiveShadows = false;
                    line.enabled = false;
                    p.beams[i] = line;
                }
                p.sparkles = Wake(t, "Sparkles", "sparkle2", Color.white, Rgb("ffe53b"), .42f, .5f, 0, .2f);
                p.sparkles.gameObject.GetComponent<ParticleSystemRenderer>().sortingOrder = 3;
                var many = p.sparkles.main;
                many.maxParticles = 140;
                many.simulationSpace = ParticleSystemSimulationSpace.World;
                p.impactVfx = BuildImpact("Beam", "sparkle2", 1, "ffffff", "ffe53b", "3a4bff", 1.05f);
                p.tintRenderers = new Renderer[0];
                if (p.groundShadow) { Object.DestroyImmediate(p.groundShadow.gameObject); p.groundShadow = null; }
                return true;
            }
            else return false;
            return true;
        }

        // ================================================================ small helpers for the clay

        /// <summary>A place on something round, looking away from it: +Y points along 'out'.</summary>
        static Matrix4x4 Out(Vector3 at, Vector3 way, float scale = 1) => Matrix4x4.TRS(at, Quaternion.FromToRotation(Vector3.up, way.normalized), Vector3.one * scale);
        /// <summary>The same, with +Z along 'out' (for flat pieces that lie on it).</summary>
        static Matrix4x4 Flat(Vector3 at, Vector3 way, float turn = 0) => Matrix4x4.TRS(at, Quaternion.LookRotation(way.normalized, Mathf.Abs(way.normalized.y) > .95f ? Vector3.forward : Vector3.up) * Quaternion.Euler(0, 0, turn), Vector3.one);

        /// <summary>
        /// The bodies' material with new colours in it (Tools/dye_new_bodies.py): the claws stay white, as with everybody else.
        /// Bodies2 has the four new heroes, Bodies3 what their skins need.
        /// </summary>
        static Material NewBodies(string picture = "Bodies2")
        {
            var mat = Asset("Assets/_Project/Art/Breakwater/" + picture + ".mat", "HitMaster/League");
            mat.CopyPropertiesFromMaterial(Load<Material>("Assets/_Project/Art/Breakwater/Azure Body.mat"));
            mat.SetTexture("_BaseMap", Load<Texture2D>("Assets/_Project/Art/Breakwater/" + picture + ".png"));
            return Keep(mat);
        }

        /// <summary>Ink, outer, main, bright, core of Volt's lightning: yellow with a blue edge, so nobody takes it for ice.</summary>
        static readonly string[] VoltLight = { "1a1266", "3a4bff", "ffe53b", "fff9b0", "ffffff" };

        static Material Lightning(string path, string[] hex, float rough = .3f, float speed = 18f)
        {
            var mat = Asset(path, "HitMaster/Beam");
            string[] names = { "_Ink", "_Deep", "_Main", "_Bright", "_Hot" };
            for (int i = 0; i < names.Length; i++) mat.SetColor(names[i], Rgb(hex[i]));
            mat.SetFloat("_Rough", rough);
            mat.SetFloat("_Speed", speed);
            return Keep(mat);
        }

        // ================================================================ QUILL

        static void QuillHero(ChampionDef def, bool fresh)
        {
            if (fresh)
            {
                def.kind = ShotKind.Quills;
                def.health = 92f; def.moveSpeed = 4.2f;
                // two quills close to each other and not too fast: a step to the side in time gets out of the way of both
                def.damage = 15f; def.projectileSpeed = 16f; def.range = 13.5f; def.windup = .13f;
                def.maxAmmo = 3; def.reloadTime = 1.6f; def.fireInterval = .38f;
                def.pellets = 2; def.powerPellets = 4; def.ultiPellets = 2; def.pelletAngle = 4.5f; def.ultiAngle = 4.5f;
                def.noUlti = true;      // instead: the first throw from a full hand is a handful (Boosts, step 3)
                def.bonuses = new[] { BonusType.Special, BonusType.Heal, BonusType.Speed, BonusType.DoubleThrow, BonusType.RapidFire, BonusType.Damage };
            }
            def.color = Rgb("f0b060");
            def.tagline = "Two quills at a time";
            def.description = "Throws two quills side by side. Later the first throw from a full hand has five, so it pays to wait.";
            def.shotHint = "Two quills, <color=#FFDF69>side by side</color>.";
            def.specialHint = "Four quills at once";
            def.specialLabel = "QUILLS"; def.specialAnnouncement = "MORE QUILLS!";
            def.lookParts = new[] { "MainBody06", "Eye02", "Mouth01", "Bodypart10" };
            def.ownBody = NewBodies();
            // twelve quills on his head and sixteen on his back: that is what one sees of him in a match
            def.extras = new Outfit("Quill").Wear(new HeroSculpt("Quill")).Done();

            // ---- the quill he throws, and two of them in his fist
            Prop("Quill_Dart");
            var two = Prop("Quill_Fist");
            def.heldProp = SkinPrefab("Quill_Held", root => Solid(root, "Quills", two, Props()));
            def.heldStyle = HoldStyle.Handle;
            def.projectile = NewShot("Projectile_Quill", ShotKind.Quills, .17f, p => { p.nearMissDistance = .5f; });
            def.ultiProjectile = null;
            def.specialIcon = Load<Sprite>(LeaguePath + "Quills.png");
        }

        // ================================================================ ROLLO

        static void RolloHero(ChampionDef def, bool fresh)
        {
            if (fresh)
            {
                def.kind = ShotKind.Roller;
                def.health = 108f; def.moveSpeed = 3.95f;
                // slow enough to walk away from, but the way it takes gets wide
                def.damage = 13f; def.projectileSpeed = 5.2f; def.range = 14.5f; def.windup = .17f;
                def.maxAmmo = 3; def.reloadTime = 1.6f; def.fireInterval = .45f;
                def.ultiDamage = 1.4f; def.ultiCooldown = 5f; def.lobMinRange = 3f;
                def.bonuses = new[] { BonusType.Special, BonusType.Heal, BonusType.Giant, BonusType.TripleShot, BonusType.RapidFire, BonusType.Speed };
            }
            def.color = Rgb("1fcfc0");
            def.tagline = "Balls of mud that grow";
            def.description = "Rolls slow balls of mud, one after the other. They start small, and get bigger and harder with every metre.";
            def.shotHint = "The <color=#FFDF69>further</color> it rolls, the bigger it gets.";
            def.specialHint = "Balls start half grown";
            def.specialLabel = "BIG BALL"; def.specialAnnouncement = "BIG BALL!";
            // a round belly in dungarees, the crazy face, a beetle cap with a horn, and the beetle's shell as his backpack
            var looks = new HeroSculpt("Rollo");
            def.lookParts = new[] { looks.part, "Eye03", "Mouth03" };
            def.ownBody = NewBodies();
            def.ownBodyMesh = looks.Body(SkinDir + "Rollo");
            def.ownBodyFits = true;
            def.extras = new Outfit("Rollo").Wear(looks).Done();

            // ---- the ball: mud, and what has stuck to it on the way
            const string mud = "8a5530", light = "a8683a", deep = "6b3f22";
            var ball = Clay.Ball(0, 0, 0, .335f, mud, 14, 10);
            var rnd = new System.Random(7);
            for (int i = 0; i < 12; i++)
            {
                // spread evenly over the ball, and flat: in the hand the fingers lie around it
                float y = 1 - (i + .5f) / 6f, r = Mathf.Sqrt(1 - y * y), a = i * 2.39996f;
                var d = V(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r);
                float big = .115f + .03f * (float)rnd.NextDouble();
                ball.Ball(Flat(d * .325f, d), V(big, big, .032f), i % 3 == 0 ? deep : i % 3 == 1 ? light : mud, 8, 4);
            }
            float[] leafShape = { 0, -.15f, .075f, -.05f, .07f, .07f, 0, .17f, -.07f, .07f, -.075f, -.05f };
            void Leaf(Vector3 d, float turn, string hex)
            {
                var at = Flat(d.normalized * .35f, d, turn);
                ball.Plate(at, leafShape, .03f, .01f, hex, "3a8a2c");
            }
            Leaf(V(.35f, .85f, .3f), 20, "6fd044"); Leaf(V(-.75f, .5f, .2f), 130, "5abf3a"); Leaf(V(.1f, .45f, -.9f), 60, "6fd044"); Leaf(V(.8f, -.3f, -.5f), 210, "5abf3a");
            var whole = ball.Save(MeshPath("Rollo_Ball"));
            Clay.Ball(0, 0, 0, .4f, mud, 7, 4).Ball(.22f, .12f, 0, .24f, light, 6, 4).Save(MeshPath("Rollo_Clump"));
            Clay.Plate(Matrix4x4.identity, leafShape.Select(v => v * 3f).ToArray(), .08f, .02f, "6fd044", "3a8a2c").Save(MeshPath("Rollo_Leaf"));

            // in the hand exactly as big as Bombo's bomb: that is what the claws are made for
            def.heldProp = SkinPrefab("Rollo_Held", root => Solid(root, "Ball", whole, Props(), default, V(0, -30, 0), .625f));
            def.heldStyle = HoldStyle.Cup;
            def.projectile = NewShot("Projectile_Mud", ShotKind.Roller, .36f, p => { p.growSize = 2.8f; p.growDamage = 2f; p.growDistance = 8.5f; });
            // ---- the ulti: a handful of mud that lands where it is aimed, and doesn't hop
            var splash = MeshImpact("MudSplash", "f6dcae", "a8683a", "8a5530", 1.5f, new[] { Load<Mesh>(MeshPath("Rollo_Clump")), Load<Mesh>(MeshPath("Rollo_Leaf")), Load<Mesh>(MeshPath("Rollo_Clump")) }, .4f);
            def.ultiProjectile = LobShot("Projectile_MudBomb", (p, spin) =>
            {
                for (int i = spin.childCount - 1; i >= 0; i--) Object.DestroyImmediate(spin.GetChild(i).gameObject);
                spin.localScale = Vector3.one;
                Solid(spin, "Ball", whole, Props(), default, default, 1.05f);
                p.blastRadius = 1.35f;
                p.flightTime = new Vector2(.75f, 1.1f);
                p.lobHeight = 3.6f;
                p.spinSpeed = 260f;
                p.lobRange = 15f;
                p.guideMaterial = null;
                p.landVfx = splash;
                p.impactVfx = null;
                if (p.trail) p.trail.sharedMaterial = TrailMaterial("Mud", .9f, 2.2f, .3f);
                if (p.sparkles)
                {
                    var bits = p.sparkles.main;
                    bits.startColor = new ParticleSystem.MinMaxGradient(Rgb("c98d58"), Rgb("8a5530"));
                }
            });
            def.specialIcon = Load<Sprite>(LeaguePath + "Mud.png");
        }

        // ================================================================ BUZZY

        /// <summary>A bee (looking along +Z) with a pair of wings that beat.</summary>
        static void Bee(Transform root, Mesh body, Mesh wing, float size, float beats, Vector3 hinge)
        {
            Solid(root, "Bee", body, Props(), default, default, size);
            var pair = new GameObject("Wings");
            pair.transform.SetParent(root, false);
            pair.transform.localScale = Vector3.one * size;
            var flap = pair.AddComponent<HeroWings>();
            flap.beatsPerSecond = beats;
            flap.sweep = 22;
            for (int s = 1; s >= -1; s -= 2)
                Solid(pair.transform, "Wing" + (s > 0 ? 0 : 1), wing, Props(), V(hinge.x * s, hinge.y, hinge.z)).transform.localScale = V(s, 1, 1);
        }

        static void BuzzyHero(ChampionDef def, bool fresh)
        {
            if (fresh)
            {
                def.kind = ShotKind.Seeker;
                def.health = 96f; def.moveSpeed = 4.25f;
                def.damage = 15f; def.projectileSpeed = 9.5f; def.range = 15f; def.windup = .15f;
                def.maxAmmo = 2; def.reloadTime = 2.2f; def.fireInterval = .4f;
                def.pellets = 1; def.powerPellets = 2; def.ultiPellets = 5; def.pelletAngle = 30f;
                def.ultiAngle = 14f; def.ultiInterval = .17f; def.ultiDamage = .8f;     // one after the other, from left to right
                def.ultiSecondDamage = 1.3f;                                             // or her big sister: this much with every sting
                def.bonuses = new[] { BonusType.Special, BonusType.Heal, BonusType.Tiny, BonusType.Damage, BonusType.RapidFire, BonusType.DoubleThrow };
            }
            def.color = Rgb("ffd62e");
            def.tagline = "Bees that find their way";
            def.description = "Her bees fly after the enemy by themselves. They start straight and can't turn sharply, so a quick step to the side shakes them off.";
            def.shotHint = "Bees <color=#FFDF69>steer</color> towards the enemy.";
            def.specialHint = "Two bees with every throw";
            def.specialLabel = "TWO BEES"; def.specialAnnouncement = "TWO BEES!";
            // big shiny eyes, red cheeks, a small crown, a fluffy collar, stripes, and a sting behind
            var looks = new HeroSculpt("Buzzy");
            def.lookParts = new[] { looks.part };
            def.ownBody = NewBodies();
            def.ownBodyMesh = looks.Body(SkinDir + "Buzzy");
            def.ownBodyFits = true;

            // ---- her wings beat slowly: the hero must stand calmly in the menu
            var wings = new GameObject("Wings");
            var beat = wings.AddComponent<HeroWings>();
            beat.hinge = Vector3.up;
            beat.beatsPerSecond = 2.6f;
            beat.open = 6f;
            beat.sweep = 15f;
            foreach (string side in new[] { "WingR", "WingL" }) Solid(wings.transform, side, looks[side].Save(MeshPath("Buzzy_" + side)), Props(), looks[side].hinge);
            def.extras = new Outfit("Buzzy").Wear(looks, "WingR", "WingL").Add(wings, "spine_03").Done();

            // ---- her bees
            Mesh bee = Prop("Buzzy_Bee"), beeWing = Prop("Buzzy_BeeWing");
            def.heldProp = SkinPrefab("Buzzy_Held", root => Bee(root, bee, beeWing, .5f, 7f, V(.07f, .19f, -.02f)));
            def.heldStyle = HoldStyle.Hover;
            def.projectile = NewShot("Projectile_Bee", ShotKind.Seeker, .28f, p => { p.turnRate = 50f; p.straightFor = 4f; });
            def.ultiProjectile = null;

            // ---- and her big sister, the other ulti: she hunts on her own (Projectile.Guard.cs)
            Prop("Buzzy_Sister");
            Prop("Buzzy_SisterWing");
            var gone = BuildImpact("Sister", "sparkle2", 1, "ffffff", "ffc21f", "ff4f8f", 1.7f);
            def.ultiSecond = NewShot("Projectile_Sister", ShotKind.Guard, .4f, p =>
            {
                p.guardHealth = 80f; p.guardTime = 12f; p.guardSpeed = 2.8f; p.guardSway = 1.5f; p.guardBody = .6f;
                p.guardReach = 2.1f; p.guardAim = .5f; p.guardDash = .26f; p.guardRest = .8f; p.guardDashSpeed = 10f;
                p.guardGoneVfx = gone;
            });
            def.specialIcon = Load<Sprite>(LeaguePath + "Bee.png");
        }

        // ================================================================ VOLT

        static void VoltHero(ChampionDef def, bool fresh)
        {
            if (fresh)
            {
                def.kind = ShotKind.Beam;
                def.health = 75f; def.moveSpeed = 4.0f;      // he hits hard and falls fast
                def.damage = 46f; def.projectileSpeed = 60f; def.range = 16f; def.windup = .28f;
                def.maxAmmo = 1; def.reloadTime = 1.25f; def.fireInterval = .35f;
                def.chargeTime = .85f; def.tapRange = 4.5f; def.tapDamage = .5f; def.holdTime = 2.5f;
                def.ultiDamage = .34f; def.ultiWindup = .4f; def.ultiPellets = 3; def.ultiInterval = .55f; def.lobMinRange = 3f;    // three bolts, one after the other
                def.bonuses = new[] { BonusType.Special, BonusType.Heal, BonusType.Speed, BonusType.Damage, BonusType.RapidFire, BonusType.Tiny };
            }
            def.color = Rgb("38d8ff");
            def.tagline = "Charge it, let it go";
            def.description = "Without a charge the beam is short. Hold to charge it: it reaches further and hits harder, and nothing makes him lose it. Let go, and it goes through everything in its way. He can't take much himself.";
            def.shotHint = "<color=#FFDF69>Hold</color> to charge, let go to fire.";
            def.specialHint = "Beams are 60% wider";
            def.specialLabel = "OVERLOAD"; def.specialAnnouncement = "OVERLOAD!";
            // white hair that stands on end, goggles with two different lenses, a lab coat, rubber gloves, and two coils on his back
            var looks = new HeroSculpt("Volt");
            def.lookParts = new[] { looks.part };
            def.ownBody = NewBodies();
            def.ownBodyMesh = looks.Body(SkinDir + "Volt");
            def.ownBodyFits = true;
            var spark = Lightning(LeaguePath + "Spark.mat", VoltLight, .7f, 24f);
            var sparks = new GameObject("Sparks");
            var between = Arcs(sparks.transform, "Between", spark, .1f, .13f, .7f, CoilTop(1), CoilTop(-1), CoilTop(1), CoilTop(1) + V(.16f, .24f, -.1f), CoilTop(-1), CoilTop(-1) + V(-.16f, .24f, -.1f));
            between.every = .07f;
            def.extras = new Outfit("Volt").Wear(looks).Add(sparks, "spine_03").Add(Rising("Volts", ToonSprite("sparkle2"), "ffffff", "ffe53b", .2f, 4, 1.1f, .5f, 1)).Done();

            // ---- a small coil in his hand. It is not thrown: it stays there, and sparks while there is a beam in it
            var coil = Prop("Volt_Coil");
            def.heldProp = SkinPrefab("Volt_Held", root =>
            {
                Solid(root, "Coil", coil, Props());
                Sparking(root, spark, V(0, .69f, 0), .115f, .56f);
            });
            def.heldStyle = HoldStyle.Handle;

            // ---- the ball of lightning his ulti throws into the sky
            var ballMat = Asset(LeaguePath + "Orb_Beam.mat", "HitMaster/Hand Spell");
            ballMat.CopyPropertiesFromMaterial(Load<Material>(LeaguePath + "Orb_Splitter.mat"));
            string[] names = { "_Ink", "_Deep", "_Main", "_Bright", "_Hot" };
            for (int i = 0; i < names.Length; i++) ballMat.SetColor(names[i], Rgb(VoltLight[i]));
            ballMat.SetFloat("_Speed", 1.8f);
            ballMat.SetFloat("_Glow", .7f);
            Keep(ballMat);
            def.projectile = NewShot("Projectile_Beam", ShotKind.Beam, .32f, p => { p.powerScale = 1.6f; p.nearMissDistance = .7f; p.beamLook = 1.3f; });
            // ---- the ulti: bolts out of the sky, each on the spot where the enemy stands when it is called
            def.ultiProjectile = LobShot("Projectile_Thunder", (p, spin) =>
            {
                for (int i = spin.childCount - 1; i >= 0; i--) Object.DestroyImmediate(spin.GetChild(i).gameObject);
                spin.localScale = Vector3.one;
                SpellOrb(spin, "Splitter", 2, "sparkle2", .8f, 0);
                spin.Find("Orb").GetComponent<MeshRenderer>().sharedMaterial = ballMat;
                p.blastRadius = 1.3f;
                p.flightTime = new Vector2(.7f, .7f);
                p.lobHeight = 8f;
                p.spinSpeed = 0f;
                p.lobRange = 17f;
                p.countdown = true;
                p.strongerEach = .4f;
                p.guideMaterial = null;
                p.impactVfx = null;
                p.landVfx = SkyStrike("Thunder", "SkyStrike", Load<Material>(LeaguePath + "Beam.mat"), "ffffff", "ffe53b", "3a4bff");
                if (p.trail) p.trail.sharedMaterial = TrailMaterial("Volt", .8f, 3.4f, .4f);
                if (p.sparkles) Object.DestroyImmediate(p.sparkles.gameObject);
                p.sparkles = null;
            });
            def.specialIcon = Load<Sprite>(LeaguePath + "Beam.png");

            // ---- light that is sucked in while he charges (ChargeSight)
            var gather = NewSystem("ChargeGather", null, ToonSprite("sparkle2"), false);
            var main = gather.main;
            main.loop = true;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.startLifetime = new ParticleSystem.MinMaxCurve(.28f, .42f);
            main.startSpeed = 0;
            main.startSize = new ParticleSystem.MinMaxCurve(.14f, .34f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0, 6.28f);
            main.startColor = new ParticleSystem.MinMaxGradient(Color.white, Rgb("ffe53b"));
            main.maxParticles = 40;
            var emission = gather.emission;
            emission.rateOverTime = 20;
            var shape = gather.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 1.25f;
            shape.radiusThickness = .2f;
            var velocity = gather.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.Local;
            velocity.radial = new ParticleSystem.MinMaxCurve(-3.2f);
            SizeOverLife(gather, new Keyframe(0, .2f), new Keyframe(.4f, 1), new Keyframe(1, .1f));
            PrefabUtility.SaveAsPrefabAsset(gather.gameObject, DesignPath + "ChargeGather.prefab");
            Object.DestroyImmediate(gather.gameObject);
        }

        /// <summary>The top of one of his coils, in the hero's own space (the same numbers as in Tools/HeroSculpt/volt.py).</summary>
        static Vector3 CoilTop(int side) => V(side * .17f, .78f, -.44f) + V(side * .24f, 1f, -.16f).normalized * .72f;

        /// <summary>Lightning around something in the hand, and the part that makes it stay there (HeldTool).</summary>
        static void Sparking(Transform root, Material mat, Vector3 top, float ring, float at)
        {
            var arcs = Arcs(root, "Sparks", mat, .06f, .055f, .8f, top, V(ring, at, 0), top, V(-ring * .5f, at, ring * .87f), top + V(0, .02f, 0), top + V(.1f, .2f, .05f), top + V(0, .02f, 0), top + V(-.12f, .16f, -.04f));
            var tool = root.gameObject.AddComponent<HeldTool>();
            tool.live = new[] { arcs.gameObject };
            tool.arcs = new[] { arcs };
            tool.muzzle = top;
        }

        /// <summary>Lightning from the sky to the ground, with a burst where it strikes.</summary>
        static GameObject SkyStrike(string burstName, string name, Material bolt, string light, string main, string puff)
        {
            var burst = BuildImpact(burstName, "sparkle2", 1, light, main, puff, 1.5f);
            var root = (GameObject)PrefabUtility.InstantiatePrefab(burst);
            PrefabUtility.UnpackPrefabInstance(root, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            try
            {
                root.name = "VFX_" + name;
                var line = new GameObject("Bolt").AddComponent<LineRenderer>();
                line.transform.SetParent(root.transform, false);
                line.sharedMaterial = bolt;
                line.useWorldSpace = true;
                line.positionCount = 2;
                line.numCornerVertices = 2;
                line.textureMode = LineTextureMode.Stretch;
                line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                line.receiveShadows = false;
                line.gameObject.AddComponent<SkyBolt>();
                return PrefabUtility.SaveAsPrefabAsset(root, PowerDir + "VFX_" + name + ".prefab");
            }
            finally { Object.DestroyImmediate(root); }
        }

        /// <summary>A lightning bolt, 'h' from its middle to its tip.</summary>
        static float[] Zigzag(float h) => new[] { .12f, 1f, .52f, 1f, .2f, .2f, .56f, .2f, -.28f, -1f, -.06f, -.1f, -.46f, -.1f }.Select(v => v * h).ToArray();
    }
}
