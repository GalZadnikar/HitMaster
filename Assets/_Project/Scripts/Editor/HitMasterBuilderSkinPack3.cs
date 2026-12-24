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
    // And one that can only be won in the event (GameEvent.Skin):
    //   Astro  - Boomer in a space suit. He throws the moon, and it comes back.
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

        // ================================================================ Boomer: ASTRO

        static HeroSkin AstroBoomer()
        {
            const string white = "f6f8ff", shade = "cdd5ec", violet = "7a45ff", deep = "3d1f9e", pink = "ff5fd0", gold = "ffc53a", pale = "ffe79a", steel = "aeb8d4", dark = "2a2350",
                skin = "3f8df0", cyan = "6ff0ff";
            var body = new SkinClay.Body("MainBody03");

            // ---- the suit: his blue face, a collar, a belt, and a box with buttons on the chest
            var suit = SkinClay.Cloth(body)
                .Patch(34, 16, .008f, (u, v) => new Vector2(Mix(-84, 84, u), Mix(1.1f, 1.54f, v)), (i, k) => skin)
                .Patch(28, 1, .05f, (u, v) => new Vector2(u * 360, Mix(.5f, .585f, v)), (i, k) => violet, around: true)
                .Patch(28, 1, .03f, (u, v) => new Vector2(u * 360, Mix(.985f, 1.02f, v)), (i, k) => pink, around: true)
                .Sew(0, .545f, .055f, (c, at) => c.Block(at, V(.17f, .12f, .04f), .012f, gold, "d98e12"))
                .Sew(0, .8f, .035f, (c, at) => c.Block(at, V(.3f, .2f, .07f), .02f, shade, steel)
                    .Block(at * At(-.06f, .035f, .034f), V(.13f, .075f, .02f), .006f, cyan, dark)
                    .Ball(at * At(.075f, .04f, .036f), V(.026f, .026f, .018f), "ff4a5c", 8, 4).Ball(at * At(.075f, -.03f, .036f), V(.026f, .026f, .018f), gold, 8, 4)
                    .Ball(at * At(-.02f, -.045f, .036f), V(.02f, .02f, .014f), "5ff07a", 8, 4).Ball(at * At(-.085f, -.045f, .036f), V(.02f, .02f, .014f), pink, 8, 4))
                // a badge with a star, like the ones of a real mission
                .SewRound(-52, .9f, .026f, (c, at) => c.Plate(at, SkinClay.Circle(12, .075f, .075f), .022f, .006f, violet, pink).Plate(at * At(0, 0, .014f), Star(5, .052f, .024f), .014f, .003f, gold));

            // ---- the helmet: open in front, with the golden visor pushed up. The ears did not fit in
            const float r = .355f;
            var centre = V(0, 1.36f, -.015f);
            Vector3 On(float a, float up, float far = r) => centre + V(Mathf.Sin(a * Mathf.Deg2Rad) * Mathf.Cos(up * Mathf.Deg2Rad), Mathf.Sin(up * Mathf.Deg2Rad), Mathf.Cos(a * Mathf.Deg2Rad) * Mathf.Cos(up * Mathf.Deg2Rad)) * far;
            var helmet = Clay;
            // the shell in strips from ear to ear over the back: wide enough to meet, so it reads as one ball with a hole
            helmet.Shell(centre, r, white, shade, (a, up) => Mathf.Pow(Mathf.DeltaAngle(a, 0) / 57f, 2) + Mathf.Pow((up + 9) / 37f, 2) > 1);
            var rim = new Vector3[26];
            for (int i = 0; i < rim.Length; i++)
            {
                float t = i * Mathf.PI * 2 / rim.Length;
                rim[i] = On(Mathf.Cos(t) * 57, -9 + Mathf.Sin(t) * 37, r + .004f);
            }
            helmet.Rope(Matrix4x4.identity, rim, new[] { .03f }, 6, new[] { violet }, 1, true);
            helmet.Rope(At(0, 1.075f, -.01f), Rim(.315f, 20), new[] { .045f }, 7, new[] { shade }, 1, true).Rope(At(0, 1.02f, -.01f), Rim(.325f, 20), new[] { .03f }, 6, new[] { violet }, 1, true);
            // the visor
            var visor = new Vector3[13];
            var broad = new float[13];
            for (int i = 0; i < 13; i++)
            {
                visor[i] = On(Mix(-72, 72, i / 12f), 41 - 7 * Mathf.Pow(i / 6f - 1, 2), r + .012f);
                broad[i] = Mix(.03f, .085f, Mathf.Pow(Mathf.Sin(Mathf.PI * Mix(.12f, .88f, i / 12f)), .5f));
            }
            helmet.Rope(Matrix4x4.identity, visor, broad, 7, new[] { gold }, 1, false, .9f);
            // light on the glass that is not there
            helmet.Rope(Matrix4x4.identity, new[] { On(40, 16, r + .015f), On(46, 4, r + .02f), On(47, -9, r + .015f) }, new[] { .006f, .015f, .006f }, 5, new[] { "ffffff" })
                .Ball(Matrix4x4.Translate(On(43, -21, r + .015f)), Vector3.one * .014f, "ffffff", 6, 4);
            foreach (int s in new[] { -1, 1 })
            {
                // where the ears come out, and an antenna on one side
                helmet.Turn(Out(On(s * 90, 27, r - .02f), V(s, .5f, 0)), 10, new[] { violet, pink }, new[] { .125f, 0, .12f, .05f, .09f, .07f, .06f, .07f });
                helmet.Turn(Out(On(s * 96, -16, r - .02f), V(s, 0, -.1f)), 10, new[] { shade, violet }, new[] { .085f, 0, .08f, .045f, .045f, .06f, 0, .06f });
            }
            helmet.Rope(Matrix4x4.identity, new[] { On(118, 52, r - .02f), On(118, 58, r + .1f), On(112, 63, r + .24f) }, new[] { .02f, .012f, .01f }, 6, new[] { steel })
                .Ball(Matrix4x4.Translate(On(111, 64, r + .27f)), Vector3.one * .042f, pink, 9, 6);

            // ---- on his back: air for a week and two little engines
            var pack = Clay
                .Block(At(0, .84f, -.55f), V(.5f, .52f, .24f), .05f, white, shade)
                .Block(At(0, .98f, -.675f), V(.34f, .09f, .03f), .01f, violet, deep)
                .Block(At(0, .8f, -.675f), V(.2f, .16f, .03f), .012f, shade, steel);
            foreach (int s in new[] { -1, 1 })
                pack.Pot(At(s * .3f, .62f, -.56f), 10, pink, 0, 0, .075f, .02f, .092f, .08f, .092f, .38f, .07f, .45f, 0, .47f)
                    .Rope(At(s * .3f, .84f, -.56f), Rim(.094f, 12), new[] { .014f }, 5, new[] { white }, 1, true)
                    .Turn(At(s * .15f, .44f, -.56f), 9, new[] { dark, steel, steel }, new[] { .085f, 0, .095f, .0f, .05f, .12f, .05f, .16f })
                    .Turn(At(s * .15f, .455f, -.56f, 180), 7, new[] { gold, "ff7a2e" }, new[] { .062f, 0, .05f, .08f, 0, .2f });

            // ---- the moon: bent like his boomerang, with a sleepy face
            var path = new Vector3[13];
            var thick = new float[13];
            for (int i = 0; i < path.Length; i++)
            {
                float t = i / 12f, a = Mix(-74, 74, t) * Mathf.Deg2Rad;
                path[i] = V(.43f * (Mathf.Cos(a) - Mathf.Cos(74 * Mathf.Deg2Rad)), .4f + .43f * Mathf.Sin(a), 0);
                thick[i] = Mix(.012f, .15f, Mathf.Pow(Mathf.Max(0, Mathf.Sin(Mathf.PI * t)), .85f));
            }
            var flat = Matrix4x4.Scale(V(1, 1, .5f));
            var moon = Clay.Rope(flat, path, thick, 8, new[] { gold });
            // the face sits high on the bow: the fist closes around the lower third
            var middle = V(-.43f * Mathf.Cos(74 * Mathf.Deg2Rad), .4f, 0);
            var up = Matrix4x4.Translate(middle) * Matrix4x4.Rotate(Quaternion.Euler(0, 0, 17)) * Matrix4x4.Translate(-middle);
            foreach (int s in new[] { -1, 1 })
            {
                float z = s * .07f;
                moon.Ball(up * At(.35f, .6f, z * .8f), V(.04f, .04f, .016f), "e89a1f", 8, 4).Ball(up * At(.385f, .42f, z * .92f), V(.032f, .032f, .012f), "e89a1f", 8, 4)
                    .Ball(up * At(.26f, .52f, z * .98f), V(.03f, .02f, .01f), "ff8d5a", 7, 4)
                    .Rope(up, new[] { V(.21f, .475f, z * 1.04f), V(.235f, .455f, z * 1.1f), V(.265f, .455f, z * 1.12f), V(.29f, .475f, z * 1.12f) }, new[] { .008f, .011f, .011f, .008f }, 5, new[] { dark })
                    .Rope(up, new[] { V(.2f, .33f, z * 1.02f), V(.225f, .305f, z * 1.08f), V(.26f, .3f, z * 1.1f) }, new[] { .007f, .01f, .007f }, 5, new[] { dark });
            }
            var moonMesh = moon.Save(MeshPath("Astro_Moon"));
            var star = Clay.Plate(Matrix4x4.identity, Star(5, .5f, .24f), .16f, .04f, pale, gold).Save(MeshPath("Astro_Star"));
            var rock = Clay.Ball(Matrix4x4.identity, V(.34f, .3f, .32f), "c9b8ff", 6, 4).Save(MeshPath("Astro_Rock"));

            var trail = SkinTrail("Astro", .3f, 2.4f, .35f, "1d0f55", "6a2bff", "c76bff", "ffe79a", "ffffff");
            var impact = MeshImpact("Astro", "fff6d0", "ffc53a", "c98bff", .9f, new[] { star, rock, star }, .34f);

            return new HeroSkin
            {
                id = GameEvent.Skin, hero = "Boomer", displayName = "Astro", tier = SkinTier.Ultra, color = Rgb("6a3bff"),
                note = "One small throw for a man. It comes back, too.",
                lookParts = new[] { "MainBody03", "Eye09", "Mouth09", "Ear03" },
                body = Tinted("Astro_Body", "Azure Body", "eef2ff", .95f, "ffffff"),
                extras = new Outfit("Astro").Cloth("Suit", suit).On("head", "Helmet", helmet).On("spine_03", "Pack", pack)
                    .Add(Rising("Stars", ToonSprite("sparkle2"), "ffffff", "ffd76a", .2f, 4, .8f, .66f, 1)).Done(),
                held = SkinPrefab("Astro_Held", root => InFist(root, "Moon", moonMesh, .43f, 74, -36, 9, .95f, 1)),
                hold = HoldStyle.Handle,
                shot = SkinShot(ChampDir + "/Projectile_Boomerang.prefab", "Astro_Shot", (p, spin) =>
                {
                    Solid(spin, "Moon", moonMesh, Props(), V(-.17f, 0, -.47f), V(90, 0, 0), 1.2f);
                    p.impactVfx = impact;
                    Trails(p, trail);
                    Sparks(p, null, "ffffff", "c98bff");
                }),
            };
        }

        /// <summary>A star as an outline: far and near points in turn, one far point on top.</summary>
        static float[] Star(int points, float far, float near)
        {
            var o = new float[points * 4];
            for (int i = 0; i < points * 2; i++)
            {
                float a = i * Mathf.PI / points, r = i % 2 == 0 ? far : near;
                o[i * 2] = Mathf.Sin(a) * r;
                o[i * 2 + 1] = Mathf.Cos(a) * r;
            }
            return o;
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
