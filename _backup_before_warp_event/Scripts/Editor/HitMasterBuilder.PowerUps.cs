using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DawnOfPlay.HitMaster.EditorTools
{
    // Everything the power-ups and box boosts need besides code: their pictures, Boomer's bear trap and Bombo's mega bomb (ultis that
    // are shots of their own), the heroes' numbers, and the round time badges of a match.
    // Run it again after Tools/draw_powerup_icons.py, after "Upgrade Open Scene", or when something below was changed.
    public static partial class HitMasterBuilder
    {
        const string PowerDir = "Assets/_Project/Art/Breakwater/PowerUps/", ChampionDir = "Assets/_Project/Prefabs/Champions/";

        [MenuItem("HitMaster/Build Power-Ups (pictures, trap, mega bomb, hero numbers)")]
        public static void BuildPowerUps()
        {
            var scene = EditorSceneManager.GetActiveScene();
            var roster = Object.FindFirstObjectByType<Champions>(FindObjectsInactive.Include);
            var feel = Object.FindFirstObjectByType<GameFeel>(FindObjectsInactive.Include);
            if (Application.isPlaying || !roster || !feel) { Debug.LogWarning("[HitMaster] Open the Breakwater scene (not in Play mode) first."); return; }

            foreach (string file in Directory.GetFiles(PowerDir, "*.png")) AsSprite(file.Replace('\\', '/'));

            GroundRing();
            var trap = BearTrap();
            var thrown = TrapShot(trap);
            var mega = MegaBomb();
            SetHeroNumbers(roster, thrown, mega);
            EditorUtility.SetDirty(roster);

            // double damage: every fighter, in the scene and in the prefabs
            foreach (var f in Object.FindObjectsByType<Fighter>(FindObjectsInactive.Include, FindObjectsSortMode.None)) DoubleDamage(f);
            foreach (string name in new[] { "Fighter_Player", "Fighter_Enemy" })
                using (var edit = new PrefabUtility.EditPrefabContentsScope(PrefabDir + "/" + name + ".prefab"))
                    DoubleDamage(edit.prefabContentsRoot.GetComponent<Fighter>());

            // the signs over the boxes (the menu and the time badges take theirs from here too)
            string tag = AssetDatabase.GetAssetPath(feel.itemTagPrefab);
            using (var edit = new PrefabUtility.EditPrefabContentsScope(tag))
            {
                var signs = edit.prefabContentsRoot.GetComponent<WorldTag>();
                Array.Resize(ref signs.bonusIcons, Bonus.Count);
                signs.bonusIcons[(int)BonusType.Damage] = Load<Sprite>(PowerDir + "DoubleDamage.png");
                signs.bonusIcons[(int)BonusType.Giant] = Load<Sprite>(PowerDir + "Giant.png");
                signs.bonusIcons[(int)BonusType.Tiny] = Load<Sprite>(PowerDir + "Tiny.png");
            }
            foreach (var bar in Object.FindObjectsByType<BonusBar>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                bar.disc = Load<Sprite>(PowerDir + "BadgeDisc.png");
                bar.ring = Load<Sprite>(PowerDir + "BadgeRing.png");
                foreach (var chip in bar.chips) if (chip) chip.gameObject.SetActive(false);
                bar.size = 110f;
                bar.spacing = 14f;
                var place = (RectTransform)bar.transform;
                place.anchoredPosition = new Vector2(place.anchoredPosition.x, -192f); // clear of the name above it
                EditorUtility.SetDirty(place);
                EditorUtility.SetDirty(bar);
            }
            EditorSceneManager.MarkSceneDirty(scene);
            AssetDatabase.SaveAssets();
        }

        static void AsSprite(string path)
        {
            var import = AssetImporter.GetAtPath(path) as TextureImporter;
            if (!import) return;
            import.textureType = TextureImporterType.Sprite;
            import.spriteImportMode = SpriteImportMode.Single;
            import.alphaIsTransparency = true;
            import.mipmapEnabled = false;
            import.wrapMode = TextureWrapMode.Clamp;
            import.SaveAndReimport();
        }

        /// <summary>The thin circle of everything that is lobbed (aim, landing spot, thrown trap): one material for all of them.</summary>
        static Material GroundRing()
        {
            const string path = "Assets/_Project/Art/Materials/M_GroundRing.mat";
            var ring = Asset(path, "HitMaster/Ground Ring");
            ring.shader = Shader.Find("HitMaster/Ground Ring");
            ring.renderQueue = -1;
            ring.SetColor("_BaseColor", Color.white);
            ring.SetFloat("_Width", .09f);
            Keep(ring);
            return ring;
        }

        static void DoubleDamage(Fighter f)
        {
            f.damageBonusMultiplier = 2f;
            f.damageBonusDuration = 6f;
            EditorUtility.SetDirty(f);
        }

        /// <summary>What boxes can hold, in the order it opens (the first three from the start), and the numbers that changed with it.</summary>
        static void SetHeroNumbers(Champions roster, Projectile trap, Projectile bomb)
        {
            void Boxes(string hero, params BonusType[] all) => Hero(hero).bonuses = all;
            ChampionDef Hero(string name) => roster.list.First(d => d.displayName == name);
            Boxes("Chopper", BonusType.Special, BonusType.Heal, BonusType.Giant, BonusType.DoubleThrow, BonusType.RapidFire, BonusType.TripleShot);
            Boxes("Blaze", BonusType.Special, BonusType.Heal, BonusType.Damage, BonusType.DoubleThrow, BonusType.RapidFire, BonusType.Tiny);
            Boxes("Boomer", BonusType.Special, BonusType.Heal, BonusType.Tiny, BonusType.TripleShot, BonusType.RapidFire, BonusType.Damage);
            Boxes("Prism", BonusType.Special, BonusType.Heal, BonusType.Damage, BonusType.Tiny, BonusType.RapidFire, BonusType.Speed);
            Boxes("Bombo", BonusType.Special, BonusType.Heal, BonusType.Giant, BonusType.DoubleThrow, BonusType.RapidFire, BonusType.Damage);
            Boxes("Frost", BonusType.Special, BonusType.Heal, BonusType.Speed, BonusType.DoubleThrow, BonusType.RapidFire, BonusType.Tiny);
            Boxes("Gulp", BonusType.Special, BonusType.Heal, BonusType.Giant, BonusType.Damage, BonusType.RapidFire, BonusType.Speed);

            // one bolt at a time: the second tap belongs to the bolt in the air anyway
            var prism = Hero("Prism");
            prism.maxAmmo = 1;
            prism.reloadTime = 1.2f;
            prism.damage = 18f;
            prism.childDamage = 16f;
            var frost = Hero("Frost");
            frost.maxAmmo = 3;
            frost.tagline = "Quick snowballs, 3 in hand";
            frost.description = "Snowballs that leave a line of ice on the enemy island. Whoever walks over it is slowed. Light hits, but three of them.";
            Hero("Boomer").ultiProjectile = trap;
            Hero("Bombo").ultiProjectile = bomb;
        }

        // ------------------------------------------------------------------ the bear trap

        const float TrapRadius = 1.05f;

        static Trap BearTrap()
        {
            const string jaw = "e0479f", shade = "9c1f73", tooth = "fff6fd", iron = "4b2a63", dark = "2c1740", gold = "ffd03a";
            SkinClay.NewPalette();
            // lies on the ground: a crossbar, two springs, and the plate to step on
            var foot = new SkinClay()
                .Turn(SkinClay.At(0, 0, 0), 18, new[] { dark, iron, shade }, new[] { .62f, 0f, .66f, .05f, .5f, .1f, 0f, .1f })
                .Turn(SkinClay.At(0, .1f, 0), 14, new[] { gold, "ffe98a" }, new[] { .3f, 0f, .27f, .06f, 0f, .07f })
                .Block(SkinClay.At(0, .07f, 0), new Vector3(2.1f, .1f, .2f), .03f, iron)
                .Ball(-.98f, .1f, 0, .15f, gold, 8, 5).Ball(.98f, .1f, 0, .15f, gold, 8, 5)
                .Save(PowerDir + "TrapFoot.asset");
            // one half, standing up; its teeth look at the other half
            const int steps = 11;
            var arc = Enumerable.Range(0, steps).Select(i => { float a = Mathf.PI * i / (steps - 1); return new Vector3(-Mathf.Cos(a) * .92f, Mathf.Sin(a) * .92f, 0); }).ToArray();
            var half = new SkinClay().Rope(Matrix4x4.identity, arc, new[] { .085f }, 7, new[] { jaw, shade }, 2);
            for (int i = 1; i < steps - 1; i++)
            {
                var at = Matrix4x4.TRS(arc[i] * .97f, Quaternion.Euler(-90, 0, 0), Vector3.one);
                half.Turn(at, 5, new[] { tooth }, new[] { .1f, -.02f, 0f, .3f });
            }
            var jawMesh = half.Save(PowerDir + "TrapJaw.asset");

            var paint = Asset(PowerDir + "Trap.mat", "HitMaster/League");
            paint.SetTexture("_BaseMap", SkinClay.SavePalette(PowerDir + "TrapPalette.asset"));
            paint.SetFloat("_SmoothHull", 1);
            paint.SetFloat("_Width", .03f);
            paint.SetFloat("_Accent", 0);
            Keep(paint);
            SkinClay.NewPalette();  // the skins start their own

            var root = new GameObject("Bear Trap");
            try
            {
                var trap = root.AddComponent<Trap>();
                trap.kind = HazardKind.Spikes;
                trap.radius = TrapRadius;
                trap.armDelay = .35f;
                trap.lifetime = 12f;
                trap.stunDuration = 2.5f;
                var visual = new GameObject("Visual").transform;
                visual.SetParent(root.transform, false);
                trap.visual = visual;
                Solid(visual, "Foot", foot, paint);
                trap.jaws = new Transform[2];
                for (int i = 0; i < 2; i++)
                {
                    var hinge = new GameObject("Jaw " + (i + 1)).transform;
                    hinge.SetParent(visual, false);
                    hinge.localPosition = Vector3.up * .1f;
                    Solid(hinge, "Teeth", jawMesh, paint);
                    trap.jaws[i] = hinge;
                }
                // the spot that catches, in the colour of whoever threw it
                var bomb = Load<GameObject>(ChampionDir + "Projectile_Bomb.prefab");
                var ring = Object.Instantiate(bomb.transform.Find("LandingRing").gameObject, root.transform);
                ring.name = "Ring";
                ring.transform.localPosition = Vector3.up * .05f;
                ring.transform.localRotation = Quaternion.Euler(90, 0, 0);
                ring.transform.localScale = Vector3.one * ((TrapRadius + .2f) * 2f);
                trap.ring = ring.GetComponent<Renderer>();
                return PrefabUtility.SaveAsPrefabAsset(root, PowerDir + "Bear Trap.prefab").GetComponent<Trap>();
            }
            finally { Object.DestroyImmediate(root); }
        }

        /// <summary>A shot of its own for an ulti, made from Bombo's bomb: it knows how to fly in an arc and shows where it lands.</summary>
        static Projectile LobShot(string name, Action<Projectile, Transform> dress)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(Load<GameObject>(ChampionDir + "Projectile_Bomb.prefab"));
            PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            try
            {
                go.name = name;
                var p = go.GetComponent<Projectile>();
                p.kind = ShotKind.Lob;
                p.bounces = 0;
                p.powerBlastScale = 1f;     // an ulti is always a power shot; the size is set right here
                p.lobRange = 18f;
                dress(p, p.spinVisual);
                return PrefabUtility.SaveAsPrefabAsset(go, PowerDir + name + ".prefab").GetComponent<Projectile>();
            }
            finally { Object.DestroyImmediate(go); }
        }

        static Projectile TrapShot(Trap trap) => LobShot("Projectile_Trap", (p, spin) =>
        {
            for (int i = spin.childCount - 1; i >= 0; i--) Object.DestroyImmediate(spin.GetChild(i).gameObject);
            var folded = (GameObject)PrefabUtility.InstantiatePrefab(trap.gameObject);
            PrefabUtility.UnpackPrefabInstance(folded, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            var look = folded.transform.Find("Visual");
            look.SetParent(spin, false);
            look.localScale = Vector3.one * .8f;
            look.localPosition = Vector3.down * .3f;
            look.Find("Jaw 1").localRotation = Quaternion.Euler(18, 0, 0);
            look.Find("Jaw 2").localRotation = Quaternion.Euler(0, 180, 0) * Quaternion.Euler(18, 0, 0);
            Object.DestroyImmediate(folded);
            p.leavesTrap = trap;
            p.blastRadius = TrapRadius + .2f;
            p.flightTime = new Vector2(.7f, .7f);
            p.lobHeight = 3.4f;
            p.spinSpeed = 620f;
            p.guideMaterial = null;
        });

        static Projectile MegaBomb() => LobShot("Projectile_MegaBomb", (p, spin) =>
        {
            const float big = 2.7f;
            spin.localScale = Vector3.one * big;
            p.blastRadius = 3.2f;
            p.flightTime = new Vector2(1.9f, 1.9f);
            p.lobHeight = 9f;
            p.spinSpeed = 150f;
            p.edgeFrom = .55f;
            p.edgeDamage = .6f;
            p.countdown = true;
            if (p.trail) p.trail.widthMultiplier *= big * .8f;
            if (p.groundShadow) p.groundShadow.localScale *= big;
            var glow = p.transform.Find("TeamGlow");
            if (glow) glow.localScale *= big * .8f;
        });
    }
}
