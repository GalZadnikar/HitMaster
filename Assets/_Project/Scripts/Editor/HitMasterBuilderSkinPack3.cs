using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DawnOfPlay.HitMaster.EditorTools
{
    // Skins for the second pack of heroes. They are listed in HitMasterBuilder.Skins.cs.
    //   Nikola - Volt as a gentleman from the time when the first lamps were lit: parted hair, moustache, tie, a lamp that needs no wire
    //            and a small radio tower on his back (Tools/HeroSculpt/nikola.py). His beam is violet.
    //   Urchin - Quill in the colours he had first: a teal body and purple quills.
    public static partial class HitMasterBuilder
    {
        // ================================================================ Volt: NIKOLA

        static readonly string[] NikolaLight = { "1c0b4a", "6a2bff", "b98bff", "eadcff", "ffffff" };

        static HeroSkin NikolaVolt()
        {
            var looks = new HeroSculpt("Nikola");
            var beam = Lightning(SkinDir + "Nikola_Beam.mat", NikolaLight, .4f, 20f);
            var spark = Lightning(SkinDir + "Nikola_Spark.mat", NikolaLight, .7f, 24f);

            // ---- lightning around the dome of his tower
            var top = V(0, .62f, -.47f) + V(0, 1, -.17f).normalized * .86f;
            var sparks = new GameObject("Sparks");
            var around = Arcs(sparks.transform, "Dome", spark, .09f, .1f, .6f, top + V(.2f, -.1f, 0), top + V(.36f, .16f, .02f), top + V(-.2f, -.1f, 0), top + V(-.34f, .18f, -.06f),
                top + V(0, .05f, 0), top + V(.06f, .32f, -.08f));
            around.every = .08f;

            // ---- the lamp in his hand, and light around it
            var lamp = Prop("Nikola_Bulb");
            var impact = BuildImpact("Nikola", "sparkle2", 1, "ffffff", "b98bff", "6a2bff", 1.05f);
            var strike = SkyStrike("NikolaThunder", "NikolaStrike", beam, "ffffff", "b98bff", "6a2bff");
            var orb = Asset(SkinDir + "Nikola_Orb.mat", "HitMaster/Hand Spell");
            orb.CopyPropertiesFromMaterial(Load<Material>(LeaguePath + "Orb_Beam.mat"));
            string[] names = { "_Ink", "_Deep", "_Main", "_Bright", "_Hot" };
            for (int i = 0; i < names.Length; i++) orb.SetColor(names[i], Rgb(NikolaLight[i]));
            Keep(orb);

            return new HeroSkin
            {
                id = "volt_nikola", hero = "Volt", displayName = "Nikola", tier = SkinTier.Deluxe, color = Rgb("8a4bff"),
                note = "He could light a lamp from across the room. Your room.",
                lookParts = new[] { looks.part },
                body = NewBodies("Bodies3"), meshes = new[] { looks.Body(SkinDir + "Nikola") },
                extras = new Outfit("Nikola").Wear(looks).Add(sparks, "spine_03").Add(Rising("Volts", ToonSprite("sparkle2"), "ffffff", "b98bff", .2f, 4, 1.1f, .5f, 1)).Done(),
                held = SkinPrefab("Nikola_Held", root =>
                {
                    Solid(root, "Lamp", lamp, Props(), default, default, 1.05f);
                    Sparking(root, spark, V(0, .62f, 0), .2f, .42f);
                }),
                hold = HoldStyle.Handle,
                shot = SkinShot(ChampDir + "/Projectile_Beam.prefab", "Nikola_Shot", (p, spin) =>
                {
                    foreach (var line in p.beams) line.sharedMaterial = beam;
                    p.impactVfx = impact;
                    Sparks(p, null, "ffffff", "b98bff");
                }),
                ulti = SkinShotKeeping(PowerDir + "Projectile_Thunder.prefab", "Nikola_Thunder", p =>
                {
                    foreach (var r in p.spinVisual.GetComponentsInChildren<MeshRenderer>(true))
                        if (r.sharedMaterial != null && r.sharedMaterial.shader.name == "HitMaster/Hand Spell") r.sharedMaterial = orb;
                    p.landVfx = strike;
                    if (p.trail) p.trail.sharedMaterial = SkinTrail("Nikola", .8f, 3.4f, .4f, NikolaLight);
                }),
            };
        }

        // ================================================================ Quill: URCHIN

        const string UrchinLow = "4a23a8", UrchinMid = "7a45e6", UrchinTip = "fff0c4";

        /// <summary>One big quill: dark at the root, bright at the tip.</summary>
        static void Spine(SkinClay c, Vector3 at, Vector3 way, float length, float r) =>
            c.Turn(Out(at, way), 5, new[] { UrchinLow, UrchinLow, UrchinMid, UrchinTip }, new[] { r * .6f, -.06f, r, 0, r * .84f, length * .34f, r * .46f, length * .7f, 0, length });

        static HeroSkin UrchinQuill()
        {
            var body = new SkinClay.Body("MainBody06");
            // ---- the quills on his head grow backwards from the forehead
            var hedge = Clay;
            var centre = V(0, 1.4f, -.02f);
            int row = 0;
            foreach (var line in new[] { (back: 8f, n: 3, wide: 30f, l: .36f), (back: 42f, n: 5, wide: 62f, l: .46f), (back: 82f, n: 4, wide: 48f, l: .42f) })
            {
                for (int i = 0; i < line.n; i++)
                {
                    float side = Mix(-line.wide, line.wide, i / (line.n - 1f)) * Mathf.Deg2Rad, b = line.back * Mathf.Deg2Rad;
                    var d = V(Mathf.Sin(side), Mathf.Cos(side) * Mathf.Cos(b), -Mathf.Cos(side) * Mathf.Sin(b));
                    Spine(hedge, centre + V(d.x * .215f, d.y * .165f, d.z * .22f), d + V(0, .16f, -.28f), line.l * (i % 2 == row % 2 ? 1 : .86f), .068f);
                }
                row++;
            }
            // ---- and the coat on his back
            var coat = Clay;
            row = 0;
            foreach (var line in new[] { (h: .98f, n: 5, l: .5f), (h: .8f, n: 6, l: .52f), (h: .62f, n: 5, l: .42f) })
            {
                for (int i = 0; i < line.n; i++)
                {
                    float a = 180 + Mix(-68, 68, i / (line.n - 1f));
                    if (!body.Touch(a, line.h, out var p, out var n, out _)) continue;
                    Spine(coat, p - n * .02f, n + V(0, .5f, 0), line.l * (i % 2 == row % 2 ? 1 : .85f), .08f);
                }
                row++;
            }
            var bands = new[] { UrchinLow, UrchinLow, UrchinMid, UrchinTip };
            var dart = Clay.Turn(At(0, -.34f, 0), 6, bands, new[] { 0, 0, .06f, .06f, .066f, .2f, .046f, .5f, 0, .72f }).Save(MeshPath("Urchin_Dart"));
            var fist = Clay;
            foreach (int s in new[] { -1, 1 })
                fist.Turn(At(s * .03f, -.16f, s * .02f, 0, 0, s * -17), 6, bands, new[] { 0, -.12f, .05f, -.06f, .056f, .16f, .042f, .5f, 0, .78f });
            var two = fist.Save(MeshPath("Urchin_Fist"));
            var trail = SkinTrail("Urchin", .3f, 2.4f, .5f, "1f0f52", "5b2bc0", "a77bff", "fff0c4", "ffffff");
            var impact = BuildImpact("Urchin", "sparkle2", 1, "fff3cf", "b57bff", "5b2bc0", .6f);

            return new HeroSkin
            {
                id = "quill_urchin", hero = "Quill", displayName = "Urchin", tier = SkinTier.Style, color = Rgb("8a5cff"),
                note = "Don't step on him.",
                lookParts = new[] { "MainBody06", "Eye02", "Mouth01", "Bodypart10" },
                body = NewBodies("Bodies3"),
                extras = new Outfit("Urchin").On("head", "Hedge", hedge).On("spine_03", "Coat", coat).Done(),
                held = SkinPrefab("Urchin_Held", root => Solid(root, "Quills", two, Props())),
                hold = HoldStyle.Handle,
                shot = SkinShot(ChampDir + "/Projectile_Quill.prefab", "Urchin_Shot", (p, spin) =>
                {
                    Solid(spin, "Quill", dart, Props(), default, V(90, 0, 0), 1.35f);
                    Trails(p, trail);
                    p.impactVfx = impact;
                }),
            };
        }
    }
}
