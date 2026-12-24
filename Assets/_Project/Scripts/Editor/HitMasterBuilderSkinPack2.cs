using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DawnOfPlay.HitMaster.EditorTools
{
    // The second pack of skins: Zeus (Volt) and Disco (Prism) come with the season pass, Pirate (Bombo), Penguin (Frost) and
    // Abyss (Gulp) are bought. The kit they are made with is in SkinClay.cs, the list in HitMasterBuilder.Skins.cs.
    public static partial class HitMasterBuilder
    {
        // ================================================================ Volt: ZEUS

        /// <summary>A thunderbolt: 'h' from its middle to its tip, golden, with a lighter heart.</summary>
        static SkinClay Bolt(SkinClay c, Matrix4x4 at, float h, float thick)
        {
            c.Plate(at, Zigzag(h), thick, thick * .2f, "ffd02e", "e08a0a");
            return c.Plate(at, Zigzag(h * .62f), thick * 1.3f, thick * .16f, "fff6c4", "ffe27a");
        }

        static HeroSkin ZeusVolt()
        {
            const string cloth = "fffaf0", fold = "ddd3ea", violet = "6a3df0", gold = "ffc62e", deep = "dc8a10", night = "241a4a", light = "fff3b0", cloud = "ffffff", cloudLow = "dfe4f8";
            var body = new SkinClay.Body("MainBody03");

            // ---- a robe in folds with a golden belt, a sash over the shoulder, a cape behind
            float[] hem = { -.115f, -.08f, .08f, .115f };
            var robe = SkinClay.Cloth(body)
                .Patch(30, 1, .07f, (u, v) => new Vector2(u * 360, Mix(.4f, .585f, v)), (i, k) => i % 3 == 2 ? fold : cloth, around: true)
                .Patch(26, 1, .088f, (u, v) => new Vector2(u * 360, Mix(.56f, .635f, v)), (i, k) => gold, around: true)
                .Patch(30, 3, .045f, (u, v) => new Vector2(u * 360, .835f + .15f * Mathf.Sin(u * Mathf.PI * 2) + hem[Mathf.RoundToInt(v * 3)]), (i, k) => k == 1 ? cloth : violet, around: true)
                .Patch(9, 6, .07f, (u, v) => new Vector2(180 + (u - .5f) * Mix(132, 104, v), Mix(.33f, 1.07f, v)), (i, k) => k == 0 ? gold : i % 3 == 1 ? fold : cloth, puff: (u, v) => 1 + 1.3f * (1 - v));
            robe.Sew(0, .597f, .09f, (c, at) => Bolt(c.Plate(at, SkinClay.Circle(14, .1f, .1f), .035f, .012f, violet, gold), at * At(0, 0, .02f), .075f, .02f));
            robe.SewRound(66, .985f, .055f, (c, at) => c.Plate(at, SkinClay.Circle(12, .062f, .062f), .035f, .012f, gold, deep));

            // ---- the same helmet and visor, cast in gold; hair, eyebrows and a beard of cloud
            var head = Clay.Ball(At(0, 1.47f, -.02f), V(.285f, .175f, .28f), gold, 16, 9).Ball(At(0, 1.42f, .045f), V(.262f, .108f, .228f), night, 16, 8)
                .Ball(At(0, 1.545f, .1f, 20), V(.2f, .05f, .16f), "ffe27a", 12, 5);
            foreach (int s in new[] { -1, 1 })
            {
                head.Plate(At(s * .09f, 1.42f, .262f, -3, s * 20), new[] { -.05f, -.036f, -.02f, -.052f, .046f, -.03f, .055f, .02f, .046f, .046f, -.05f, .012f }.Select((v, i) => i % 2 == 0 ? v * s : v).ToArray(), .03f, .007f, light);
                head.Turn(At(s * .255f, 1.42f, -.02f, 0, 0, s * -90), 12, new[] { deep, gold, violet, gold }, new[] { .115f, -.03f, .12f, .02f, .1f, .045f, .066f, .046f, 0, .07f });
                // brows
                head.Rope(Matrix4x4.identity, new[] { V(s * .035f, 1.485f, .27f), V(s * .11f, 1.535f, .25f), V(s * .19f, 1.525f, .195f) }, new[] { .024f, .04f, .018f }, 7, new[] { cloud });
                // beard
                head.Ball(At(s * .175f, 1.31f, .175f), V(.09f, .1f, .09f), cloud, 8, 5).Ball(At(s * .16f, 1.19f, .32f), V(.095f, .1f, .085f), cloudLow, 8, 5)
                    .Ball(At(s * .1f, 1.03f, .42f), V(.08f, .1f, .07f), cloudLow, 8, 5).Ball(At(s * .085f, 1.31f, .3f, 0, s * 12, s * -18), V(.105f, .045f, .055f), cloud, 8, 5);
                // hair
                head.Ball(At(s * .2f, 1.33f, -.17f), V(.12f, .12f, .11f), cloud, 8, 5).Ball(At(s * .1f, 1.26f, -.27f), V(.13f, .12f, .1f), cloudLow, 8, 5);
            }
            head.Ball(At(0, 1.2f, .29f), V(.17f, .12f, .13f), cloud, 10, 6).Ball(At(0, 1.08f, .4f, -14), V(.14f, .13f, .09f), cloud, 10, 6).Ball(At(0, .94f, .455f), V(.075f, .1f, .06f), cloud, 8, 5)
                .Ball(At(0, 1.36f, -.27f), V(.17f, .13f, .1f), cloud, 9, 6);
            // laurel: pairs of leaves from the back to the front
            for (int s = -1; s <= 1; s += 2)
                for (int i = 0; i < 7; i++)
                {
                    float a = (168 - i * 24) * Mathf.Deg2Rad * s;
                    var on = Matrix4x4.TRS(V(Mathf.Sin(a) * .295f, 1.55f + .012f * i, Mathf.Cos(a) * .29f - .02f), Quaternion.Euler(0, a * Mathf.Rad2Deg, 0), Vector3.one);
                    head.Plate(on * At(0, .035f, .01f, -18, 0, s * 42), new[] { 0, -.06f, .034f, 0, 0, .075f, -.034f, 0 }, .024f, .006f, i % 2 == 0 ? "ffd95c" : gold, deep);
                    head.Plate(on * At(0, -.03f, .012f, 14, 0, s * 128), new[] { 0, -.05f, .03f, 0, 0, .062f, -.03f, 0 }, .022f, .006f, gold, deep);
                }
            head.Ball(0, 1.6f, .265f, .034f, violet, 8, 5);

            // ---- a quiver full of thunderbolts: what you see of him all match long
            var tube = At(-.02f, .8f, -.52f, 8, 0, 16);
            var quiver = Clay.Turn(tube, 12, new[] { deep, violet, gold, violet, gold }, new[] { 0, -.32f, .14f, -.32f, .15f, -.25f, .165f, .1f, .175f, .15f, .185f, .27f, .17f, .27f })
                .Ball(tube * At(0, -.33f, 0), V(.075f, .075f, .075f), gold, 9, 6);
            Bolt(quiver, tube * At(0, .02f, -.165f), .15f, .04f);
            Bolt(quiver, tube * At(0, .5f, .0f, 0, 0, 0), .3f, .06f);
            Bolt(quiver, tube * At(.11f, .44f, .03f, 0, 0, -17), .27f, .055f);
            Bolt(quiver, tube * At(-.11f, .43f, -.03f, 0, 0, 17), .27f, .055f);

            // ---- sandals with little wings
            SkinClay Sandal(int s)
            {
                var c = Clay.Block(At(s * .205f, .035f, .04f), V(.25f, .06f, .36f), .015f, gold, deep).Block(At(s * .205f, .12f, .1f, -24), V(.2f, .05f, .2f), .012f, cloth, fold)
                    .Rope(At(s * .205f, .2f, 0), Rim(.12f, 12), new[] { .025f }, 6, new[] { gold }, 1, true);
                for (int i = 0; i < 3; i++) c.Plate(At(s * .335f, .16f + i * .045f, -.03f, 0, s * 82, s * (-8 + i * 14)), new[] { 0, -.022f, .13f - i * .02f, -.03f, .19f - i * .03f, .012f, .1f, .03f, 0, .024f }.Select((v, k) => k % 2 == 0 ? -v : v).ToArray(), .02f, .005f, i == 1 ? fold : cloud);
                return c;
            }

            // ---- the thunderbolt in his hand, and a golden beam
            var bolt = Bolt(Clay, Matrix4x4.identity, .36f, .09f).Save(MeshPath("Zeus_Bolt"));
            var beam = Asset(SkinDir + "Zeus_Beam.mat", "HitMaster/Beam");
            string[] names = { "_Ink", "_Deep", "_Main", "_Bright", "_Hot" }, hex = { "4a1a00", "ff8a00", "ffcf2a", "fff2a0", "ffffff" };
            for (int i = 0; i < names.Length; i++) beam.SetColor(names[i], Rgb(hex[i]));
            beam.SetFloat("_Rough", .55f);
            beam.SetFloat("_Speed", 24);
            Keep(beam);
            var impact = BuildImpact("Zeus", "sparkle2", 1, "ffffff", "ffcf2a", "ff8a00", 1.15f);

            return new HeroSkin
            {
                id = "volt_zeus", hero = "Volt", displayName = "Zeus", tier = SkinTier.Ultra, color = Rgb("7a4dff"),
                note = "Heaven got an upgrade. This is thunder 2.0.",
                lookParts = new[] { "MainBody03" },
                body = Tinted("Zeus_Body", "Azure Body", "ffbe3c", .95f, "fff3b0"),
                extras = new Outfit("Zeus").Cloth("Robe", robe).On("head", "Head", head).On("spine_03", "Quiver", quiver).On("foot_l", "SandalL", Sandal(-1)).On("foot_r", "SandalR", Sandal(1))
                    .Add(Rising("Glory", ToonSprite("sparkle2"), "fff6c4", "ffc62e", .24f, 9, 1.3f, .55f, 1)).Done(),
                held = SkinPrefab("Zeus_Held", root =>
                {
                    Solid(root, "Bolt", bolt, Props(), V(0, .02f, 0), V(0, 0, 14));
                    PalmLayer(root, "sparkle2", Rgb("ffe27a"), .22f, .4f, 14, .34f, .2f, 5);
                }),
                hold = HoldStyle.Hover,
                shot = SkinShot(ChampDir + "/Projectile_Beam.prefab", "Zeus_Shot", (p, spin) =>
                {
                    foreach (var line in p.beams) line.sharedMaterial = beam;
                    p.impactVfx = impact;
                    Sparks(p, null, "ffffff", "ffc62e", 1.15f);
                }),
            };
        }

        // ================================================================ Prism: DISCO

        /// <summary>A mirror ball: rows of little mirrors, each in another light.</summary>
        static SkinClay MirrorBall(SkinClay c, Matrix4x4 at, float r, int rows, float gap = .86f)
        {
            string[] glass = { "eaf3ff", "b9c9f6", "8fa8ee", "ffffff", "ff9be8", "c8d6fa", "8ff0ff", "dfe8ff", "ffe48a", "a9b8f0" };
            c.Ball(at, Vector3.one * (r * .95f), "4b4a86", 14, 8);
            for (int k = 0; k < rows; k++)
            {
                float up = (k + .5f) / rows * 180 - 90, wide = Mathf.Cos(up * Mathf.Deg2Rad);
                int n = Mathf.Max(4, Mathf.RoundToInt(rows * 2 * wide));
                float h = Mathf.PI * r / rows * gap, w = 2 * Mathf.PI * r * wide / n * gap;
                for (int i = 0; i < n; i++)
                    c.Block(at * Matrix4x4.Rotate(Quaternion.Euler(-up, (i + k % 2 * .5f) * 360f / n, 0)) * At(0, 0, r * .965f), V(w, h, r * .1f), r * .02f, glass[(i * 7 + k * 3 + i * k) % glass.Length], "8d9be0");
            }
            return c;
        }

        static HeroSkin DiscoPrism()
        {
            const string skin = "c98556", hair = "4a1d5e", hairLight = "6b2c86", suit = "fff4ff", pink = "ff3fae", cyan = "2fd8ff", gold = "ffd23a", deep = "dc8a10";
            var body = new SkinClay.Body("MainBody04");
            var outfit = SkinClay.Cloth(body)
                // his face, and his open shirt
                .Patch(10, 4, .008f, (u, v) => new Vector2(Mix(-74, 74, u), Mix(1.2f, 1.5f, v)), (i, k) => skin)
                .Patch(6, 5, .02f, (u, v) => new Vector2((u - .5f) * Mix(.02f, .3f, v), Mix(.72f, 1.08f, v)), (i, k) => skin, front: true)
                // a belt of mirrors
                .Patch(26, 1, .03f, (u, v) => new Vector2(u * 360, Mix(.5f, .6f, v)), (i, k) => pink, around: true);
            string[] glass = { "eaf3ff", "8ff0ff", "ffffff", "ffb0ee", "ffe48a", "b9c9f6" };
            for (int i = 0; i < 18; i++) { int n = i; outfit.SewRound(i * 20, .55f, .034f, (c, at) => c.Block(at, V(.085f, .07f, .025f), .01f, glass[n % glass.Length], "8d9be0")); }
            outfit.Sew(0, .55f, .05f, (c, at) => c.Plate(at, Star(.105f, .05f), .04f, .01f, gold, deep));
            // the collar lies wide open, and a star of sequins shines on his back
            foreach (int s in new[] { -1, 1 })
                outfit.Sew(s * .2f, 1.02f, .045f, (c, at) => c.Plate(at * At(0, -.02f, 0, 0, 0, s * 16), new[] { -.09f, .09f, .09f, .1f, .13f, -.02f, .02f, -.15f, -.06f, -.02f }.Select((v, i) => i % 2 == 0 ? v * s : v).ToArray(), .03f, .008f, "ffffff", pink));
            outfit.SewRound(180, .84f, .05f, (c, at) =>
            {
                c.Plate(at, Star(.27f, .125f), .035f, .012f, pink, "b01a78").Plate(at * At(0, 0, .02f), Star(.19f, .085f), .03f, .01f, gold, deep);
            });
            foreach (var at0 in new[] { V(-52, .74f, 0), V(52, .74f, 0), V(-112, .9f, 1), V(112, .9f, 1), V(-128, .68f, 0), V(128, .68f, 0) })
                outfit.SewRound(at0.x, at0.y, .012f, (c, at) => c.Plate(at, Star(.055f, .026f), .02f, .005f, at0.z > 0 ? cyan : pink));

            // ---- a mountain of hair, star glasses, a moustache, an earring
            var head = Clay.Ball(At(0, 1.66f, -.05f), V(.37f, .3f, .34f), hair, 13, 8);
            for (int k = 0; k < 3; k++)
                for (int i = 0; i < 11 - k * 3; i++)
                {
                    float a = (i + k * .5f) * Mathf.PI * 2 / (11 - k * 3), r = .33f - k * .1f;
                    if (k == 0 && Mathf.Cos(a) > .75f) continue; // not in front of the glasses
                    head.Ball(At(Mathf.Sin(a) * r, 1.57f + k * .155f, Mathf.Cos(a) * r * .92f - .05f), Vector3.one * (.125f - k * .008f), (i + k) % 3 == 0 ? hairLight : hair, 7, 5);
                }
            head.Ball(.02f, 1.94f, -.05f, .11f, hairLight, 7, 5);
            head.Rope(At(0, 1.535f, -.01f, -5), Rim(.272f, 18), new[] { .036f }, 6, new[] { pink, pink, "ff7fd0" }, 1, true);
            foreach (int s in new[] { -1, 1 })
            {
                var eye = At(s * .108f, 1.415f, .255f, 0, s * 20);
                head.Plate(eye, Star(.115f, .062f), .035f, .01f, gold, deep).Plate(eye * At(0, 0, .016f), Star(.082f, .046f), .022f, .006f, "2a1450", "160a30").Plate(eye * At(s * -.012f, .016f, .028f, 0, 0, 30), new[] { -.026f, -.005f, .026f, -.005f, .026f, .006f, -.026f, .006f }, .006f, .001f, cyan);
                head.Rope(Matrix4x4.identity, new[] { V(s * .2f, 1.42f, .2f), V(s * .25f, 1.42f, .05f) }, new[] { .013f }, 5, new[] { gold });
                head.Rope(Matrix4x4.identity, new[] { V(s * .008f, 1.3f, .27f), V(s * .06f, 1.305f, .262f), V(s * .115f, 1.27f, .235f), V(s * .12f, 1.225f, .23f) }, new[] { .022f, .03f, .024f, .008f }, 6, new[] { hair });
            }
            head.Ball(At(0, 1.345f, .268f), V(.04f, .034f, .045f), "b8744a", 8, 5);
            head.Rope(At(.262f, 1.3f, 0, 0, 0, 90), Rim(.045f, 10), new[] { .012f }, 5, new[] { gold }, 1, true);

            // ---- a chain with a star on it
            var chain = Clay;
            for (int i = 0; i <= 10; i++)
            {
                float t = i / 10f * 2 - 1;
                chain.Ball(t * .165f, .9f + .17f * t * t, .435f - .075f * t * t, .021f, i % 2 == 0 ? gold : "ffe88a", 6, 4);
            }
            chain.Plate(At(0, .845f, .46f, -6), Star(.075f, .036f), .025f, .007f, gold, deep);

            // ---- trousers that get wide at the bottom, on golden soles
            SkinClay Flare(int s) => Clay.Turn(At(s * .205f, 0, .01f), 14, new[] { gold, gold, pink, suit, suit }, new[] { .19f, 0, .215f, .02f, .215f, .085f, .225f, .115f, .2f, .16f, .135f, .34f }, null, 1.12f)
                .Plate(At(s * .205f, .2f, .195f, -16), Star(.05f, .024f), .02f, .005f, cyan);

            var ball = MirrorBall(Clay, Matrix4x4.identity, .3f, 8).Rope(At(0, .32f, 0, 90), Hoop(.035f, .035f, 8), new[] { .014f }, 5, new[] { gold }, 1, true).Save(MeshPath("Disco_Ball"));
            var small = MirrorBall(Clay, Matrix4x4.identity, .3f, 5).Save(MeshPath("Disco_Small"));
            var tile = Clay.Block(Matrix4x4.identity, V(.6f, .6f, .14f), .04f, "eaf3ff", "8d9be0").Save(MeshPath("Disco_Tile"));
            var tilePink = Clay.Block(Matrix4x4.identity, V(.55f, .55f, .14f), .04f, "ff9be8", "b04ac0").Save(MeshPath("Disco_TilePink"));
            var tileGold = Clay.Block(Matrix4x4.identity, V(.5f, .5f, .14f), .04f, "ffe48a", "dc8a10").Save(MeshPath("Disco_TileGold"));
            var trail = SkinTrail("Disco", .5f, 3.2f, .8f, "3a0a4a", "ff3fae", "ffd23a", "8ff0ff", "ffffff");
            var impact = MeshImpact("Disco", "ffffff", "ff6cc8", "8ff0ff", .95f, new[] { tile, tilePink, tileGold }, .24f);
            var little = MeshImpact("DiscoShard", "ffffff", "8ff0ff", "ff6cc8", .7f, new[] { tile, tilePink }, .2f);
            Projectile Shot(string of, string name, Mesh mesh, GameObject hit, float size) => SkinShot(ChampDir + "/" + of + ".prefab", name, (p, spin) =>
            {
                Solid(spin, "Ball", mesh, Props(), default, default, size);
                p.spinSpeed = 320;
                p.impactVfx = hit;
                Trails(p, trail);
                Sparks(p, null, "ff6cc8", "8ff0ff");
            });

            return new HeroSkin
            {
                id = "prism_disco", hero = "Prism", displayName = "Disco", tier = SkinTier.Deluxe, color = Rgb("ff3fae"),
                note = "Saturday night is a state of mind. Mind the mirror.",
                lookParts = new[] { "MainBody04" },
                body = Tinted("Disco_Body", "Azure Body", "f6ecff", .95f, "ff9be8"),
                extras = new Outfit("Disco").Cloth("Suit", outfit).On("head", "Hair", head).On("spine_03", "Chain", chain).On("foot_l", "FlareL", Flare(-1)).On("foot_r", "FlareR", Flare(1))
                    .Add(Rising("Lights", ToonSprite("sparkle2"), "ff6cc8", "7ff0ff", .2f, 8, 1.1f, .6f, 1)).Done(),
                held = SkinPrefab("Disco_Held", root =>
                {
                    Solid(root, "Ball", ball, Props(), default, V(8, 20, -10), .95f);
                    PalmLayer(root, "sparkle2", Color.white, .26f, .5f, 7, .34f, 0, 2);
                }),
                hold = HoldStyle.Hover,
                shot = Shot("Projectile_Bolt", "Disco_Bolt", ball, impact, 1.42f), shards = Shot("Projectile_Shard", "Disco_Shard", small, little, .92f),
            };
        }

        // ================================================================ Bombo: PIRATE

        /// <summary>A skull over crossed bones, 'r' wide on each side.</summary>
        static SkinClay Skull(SkinClay c, Matrix4x4 at, float r)
        {
            const string bone = "fffaf0", hole = "1c1428";
            foreach (int s in new[] { -1, 1 })
            {
                c.Rope(at, new[] { V(s * -r * 1.05f, -r * .95f, 0), V(s * r * 1.05f, r * .35f, 0) }, new[] { r * .15f }, 6, new[] { bone });
                foreach (int e in new[] { -1, 1 })
                    foreach (int side in new[] { -1, 1 })
                        c.Ball(at * At(s * e * r * 1.08f + side * r * .1f * s * e, e > 0 ? r * .37f - side * r * .15f : -r * .97f - side * r * .15f, 0), Vector3.one * (r * .2f), bone, 6, 4);
            }
            c.Ball(at * At(0, r * .22f, r * .06f), V(r * .62f, r * .56f, r * .3f), bone, 10, 6).Block(at * At(0, -r * .32f, r * .1f), V(r * .62f, r * .36f, r * .36f), r * .06f, bone);
            foreach (int s in new[] { -1, 1 }) c.Ball(at * At(s * r * .25f, r * .16f, r * .3f), V(r * .17f, r * .19f, r * .1f), hole, 7, 4);
            for (int i = -1; i <= 1; i++) c.Block(at * At(i * r * .17f, -r * .4f, r * .29f), V(r * .05f, r * .22f, r * .02f), r * .006f, hole);
            return c.Ball(at * At(0, -r * .06f, r * .33f), V(r * .07f, r * .09f, r * .05f), hole, 5, 3);
        }

        static HeroSkin PirateBombo()
        {
            const string coat = "8e1f3c", coatDark = "6a1430", gold = "ffc62e", deep = "d98e12", shirt = "fff6e4", stripe = "3f8cff", black = "241c34", hat = "2c2440", hatLight = "3c3258", skin = "eaa274", beard = "e8702a", beardDark = "c9541a";
            var body = new SkinClay.Body("MainBody05");
            var clothes = SkinClay.Cloth(body)
                .Patch(10, 4, .008f, (u, v) => new Vector2(Mix(-66, 66, u), Mix(1.2f, 1.52f, v)), (i, k) => skin)
                // a striped shirt in the open coat
                .Patch(6, 7, .022f, (u, v) => new Vector2((u - .5f) * Mix(.42f, .5f, v), Mix(.56f, 1.08f, v)), (i, k) => k % 2 == 0 ? shirt : stripe, front: true)
                // golden edges of the coat, its tails, the belt
                .Patch(2, 8, .05f, (u, v) => new Vector2(Mix(.2f, .275f, u), Mix(.42f, 1.08f, v)), (i, k) => gold, front: true)
                .Patch(2, 8, .05f, (u, v) => new Vector2(Mix(-.275f, -.2f, u), Mix(.42f, 1.08f, v)), (i, k) => gold, front: true)
                .Patch(18, 3, .055f, (u, v) => new Vector2(Mix(46, 314, u), Mix(.34f, .56f, v)), (i, k) => k == 0 ? gold : i % 4 == 3 ? coatDark : coat, puff: (u, v) => 1 + .8f * (1 - v))
                .Patch(28, 1, .062f, (u, v) => new Vector2(u * 360, Mix(.575f, .67f, v)), (i, k) => black, around: true);
            clothes.Sew(0, .622f, .066f, (c, at) => Skull(c.Block(at, V(.21f, .17f, .035f), .014f, gold, deep), at * At(0, .008f, .02f), .055f));
            foreach (int s in new[] { -1, 1 })
                foreach (float h in new[] { .76f, .9f }) clothes.Sew(s * .3f, h, .03f, (c, at) => c.Ball(at, V(.034f, .034f, .02f), gold, 8, 4));

            // ---- the beard in plaits, an eye that is lost, one that is not, and a golden tooth
            var head = Clay.Ball(At(0, 1.19f, .27f), V(.19f, .1f, .13f), beard, 10, 6).Ball(At(0, 1.09f, .38f), V(.13f, .13f, .1f), beard, 9, 6);
            foreach (int s in new[] { -1, 1 })
            {
                head.Ball(At(s * .185f, 1.32f, .16f), V(.085f, .11f, .09f), beard, 8, 5).Ball(At(s * .165f, 1.18f, .3f), V(.09f, .1f, .085f), beardDark, 8, 5);
                head.Ball(At(s * .085f, 1.305f, .315f, 0, s * 12, s * -20), V(.1f, .036f, .05f), beardDark, 8, 5);
                head.Rope(Matrix4x4.identity, new[] { V(s * .12f, 1.09f, .4f), V(s * .145f, .98f, .445f), V(s * .13f, .87f, .47f), V(s * .135f, .78f, .47f) }, new[] { .055f, .045f, .04f, .018f }, 7, new[] { beard, beardDark });
                head.Rope(At(s * .133f, .875f, .468f), Rim(.043f, 9), new[] { .016f }, 5, new[] { gold }, 1, true);
            }
            head.Ball(At(0, 1.375f, .28f), V(.055f, .048f, .05f), "f08a66", 9, 6);
            head.Ball(At(-.1f, 1.44f, .222f, 0, -24), V(.062f, .07f, .035f), "ffffff", 9, 6).Ball(At(-.095f, 1.435f, .252f, 0, -24), V(.026f, .032f, .014f), "1a1330", 8, 5).Ball(At(-.105f, 1.45f, .264f, 0, -24), V(.009f, .011f, .006f), "ffffff", 5, 3);
            head.Rope(Matrix4x4.identity, new[] { V(-.03f, 1.51f, .245f), V(-.1f, 1.535f, .225f), V(-.18f, 1.5f, .175f) }, new[] { .016f, .03f, .013f }, 6, new[] { beardDark });
            head.Plate(At(.105f, 1.435f, .25f, 0, 24), new[] { -.07f, .06f, .075f, .055f, .07f, -.02f, .02f, -.075f, -.045f, -.055f, -.075f, 0 }, .03f, .008f, black, "120c1e");
            head.Rope(Matrix4x4.identity, new[] { V(.16f, 1.48f, .215f), V(.03f, 1.545f, .25f), V(-.12f, 1.585f, .2f), V(-.22f, 1.59f, .08f) }, new[] { .013f }, 5, new[] { black });
            head.Rope(At(-.262f, 1.33f, .0f, 0, 0, 90), Rim(.05f, 10), new[] { .013f }, 5, new[] { gold }, 1, true);

            // ---- his hat: turned up in front and behind, with the skull on both sides
            var top = Clay.Pot(At(0, 1.56f, -.02f, -5), 14, hat, .265f, -.02f, .255f, .05f, .21f, .2f, .15f, .27f, 0, .29f);
            foreach (int way in new[] { 1, -1 })
            {
                var brim = At(0, way > 0 ? 1.62f : 1.58f, way * .25f - .02f, way > 0 ? -18 : 16);
                float[] edge = { -.5f, .06f, -.36f, .12f, -.22f, .23f, 0, .3f, .22f, .23f, .36f, .12f, .5f, .06f, .34f, -.06f, 0, -.09f, -.34f, -.06f };
                top.Plate(brim * At(0, .012f, 0), edge.Select(v => v * 1.055f).ToArray(), .04f, .012f, gold, deep).Plate(brim, edge, .062f, .014f, hat, hatLight);
                Skull(top, brim * At(0, .1f, way * .04f, 0, way > 0 ? 0 : 180), .115f);
            }
            var quill = new List<Vector3> { V(-.25f, 1.66f, -.03f), V(-.34f, 1.82f, -.09f), V(-.36f, 1.96f, -.19f), V(-.3f, 2.06f, -.31f) };
            top.Rope(Matrix4x4.identity, Fine(quill, 2), new[] { .03f, .06f, .085f, .095f, .09f, .07f, .015f }, 6, new[] { "ff5a4a" }, 1, false, .35f);

            // ---- a parrot on his shoulder
            var bird = At(.36f, 1.18f, -.04f, 0, 24, -8);
            var parrot = Clay.Ball(bird * At(0, .06f, 0, 14), V(.1f, .14f, .1f), "2fbf5a", 9, 6).Ball(bird * At(0, .04f, .045f, 14), V(.07f, .1f, .07f), "ffe04a", 8, 5)
                .Ball(bird * At(0, .22f, .03f), V(.088f, .088f, .088f), "ff4040", 9, 6)
                .Turn(bird * At(0, .215f, .1f, 110), 6, new[] { "ffb62e", "3a2a1a" }, new[] { .04f, -.03f, .034f, .035f, 0, .075f })
                .Rope(bird, new[] { V(0, .3f, .02f), V(0, .37f, -.02f), V(0, .38f, -.08f) }, new[] { .03f, .025f, .006f }, 5, new[] { "ffe04a" })
                .Rope(bird, new[] { V(0, 0, -.06f), V(0, -.12f, -.13f), V(0, -.24f, -.17f) }, new[] { .05f, .042f, .02f }, 5, new[] { "2f7fff", "ff4040" }, 1, false, .4f);
            foreach (int s in new[] { -1, 1 })
                parrot.Ball(bird * At(s * .098f, .055f, -.02f, 14, 0, s * 8), V(.03f, .115f, .075f), "2f7fff", 7, 5).Ball(bird * At(s * .06f, .24f, .08f), V(.03f, .032f, .022f), "ffffff", 7, 4).Ball(bird * At(s * .066f, .24f, .096f), V(.012f, .014f, .012f), "1a1330", 5, 3)
                    .Ball(bird * At(s * .04f, -.075f, .03f), V(.03f, .02f, .04f), "ffb62e", 6, 4);

            // ---- a sabre across his back
            var hilt = At(-.02f, .79f, -.5f, 0, 0, 52);
            var sabre = Clay.Plate(hilt, new[] { -.045f, -.3f, .035f, -.3f, .055f, 0, .05f, .26f, -.03f, .5f, -.06f, .5f, -.05f, .2f }, .03f, .01f, "dfe8ff", "9aa8cc")
                .Block(hilt * At(0, -.32f, 0), V(.2f, .045f, .07f), .012f, gold, deep).Rope(hilt, new[] { V(0, -.33f, 0), V(0, -.49f, 0) }, new[] { .03f }, 7, new[] { black }).Ball(hilt * At(0, -.51f, 0), V(.045f, .04f, .045f), gold, 8, 5)
                .Rope(hilt, new[] { V(.085f, -.33f, 0), V(.115f, -.42f, 0), V(.03f, -.505f, 0) }, new[] { .014f }, 5, new[] { gold });

            SkinClay Boot(int s) => Clay.Turn(At(s * .205f, 0, 0), 12, new[] { black, hat, gold, hat }, new[] { .15f, 0, .15f, .05f, .14f, .17f, .165f, .175f, .165f, .235f, .13f, .235f }).Ball(At(s * .205f, .065f, .11f), V(.13f, .065f, .16f), black, 10, 5)
                .Block(At(s * .205f, .125f, .2f, -34), V(.1f, .075f, .025f), .01f, gold, deep).Block(At(s * .205f, .125f, .206f, -34), V(.055f, .035f, .025f), .006f, black);

            // ---- a keg of powder
            const string wood = "a8632c", woodDark = "864a1e", iron = "4a4a66";
            var keg = Clay.Turn(Matrix4x4.identity, 12, new[] { woodDark, wood, iron, wood, wood, iron, wood, woodDark }, new[] { 0, -.26f, .19f, -.26f, .215f, -.17f, .235f, -.11f, .245f, 0, .235f, .11f, .215f, .17f, .19f, .26f, 0, .26f });
            foreach (float y in new[] { -.14f, .14f }) keg.Rope(At(0, y, 0), Rim(.232f, 14), new[] { .021f }, 5, new[] { iron }, 1, true);
            for (int i = 0; i < 12; i += 3) keg.Block(Matrix4x4.Rotate(Quaternion.Euler(0, i * 30 + 15, 0)) * At(0, 0, .242f), V(.014f, .2f, .012f), .003f, woodDark);
            Skull(keg, At(0, -.0f, .235f), .1f);
            Skull(keg, At(0, -.0f, -.235f, 0, 180), .1f);
            keg.Rope(Matrix4x4.identity, new[] { V(0, .25f, 0), V(.01f, .32f, 0), V(.05f, .37f, .01f) }, new[] { .024f, .02f, .018f }, 6, new[] { "fff0c4", "e0b878" });
            var barrel = keg.Save(MeshPath("Pirate_Keg"));
            var plank = Clay.Block(Matrix4x4.identity, V(.26f, .95f, .1f), .03f, wood, woodDark).Save(MeshPath("Pirate_Plank"));
            var coin = Clay.Plate(Matrix4x4.identity, SkinClay.Circle(10, .3f, .3f), .1f, .03f, gold, deep).Save(MeshPath("Pirate_Coin"));
            var trail = SkinTrail("Pirate", .8f, 2.6f, .3f, "2a1408", "c9541a", "ff9a2e", "ffe48a", "ffffff");
            var impact = MeshImpact("Pirate", "fff3c4", "ff9a2e", "6a5a6a", 1f, new[] { plank, coin, coin }, .34f);

            return new HeroSkin
            {
                id = "bombo_pirate", hero = "Bombo", displayName = "Pirate", tier = SkinTier.Deluxe, color = Rgb("12a5a0"),
                note = "X marks the spot where you were standing.",
                lookParts = new[] { "MainBody05" },
                body = Tinted("Pirate_Body", "Azure Body", coat, .95f, "ffb09a"),
                extras = new Outfit("Pirate").Cloth("Clothes", clothes).On("head", "Beard", head).On("head", "Hat", top).On("spine_03", "Parrot", parrot).On("spine_02", "Sabre", sabre)
                    .On("foot_l", "BootL", Boot(-1)).On("foot_r", "BootR", Boot(1)).Done(),
                held = SkinPrefab("Pirate_Held", root => { Solid(root, "Keg", barrel, Props(), V(0, .05f, 0), default, .9f); Spark(root, V(.045f, .39f, 0)); }),
                hold = HoldStyle.Crate,
                shot = SkinShot(ChampDir + "/Projectile_Bomb.prefab", "Pirate_Shot", (p, spin) =>
                {
                    Solid(spin, "Keg", barrel, Props(), default, default, 1.32f);
                    Fuse(spin, V(.07f, .5f, 0), 1.4f);
                    p.impactVfx = impact;
                    Trails(p, trail, 1.15f);
                }),
            };
        }

        // ================================================================ Frost: PENGUIN

        static HeroSkin PenguinFrost()
        {
            const string white = "fbfdff", orange = "ff9a1f", orangeDark = "e8760a", red = "ff3f4e", dark = "141a38", ice = "bfeaff";
            var body = new SkinClay.Body("MainBody01");
            var belly = SkinClay.Cloth(body)
                .Patch(12, 7, .012f, (u, v) => new Vector2((u * 2 - 1) * 58 * Mathf.Sqrt(Mathf.Clamp01(1 - Mathf.Pow(v * 2 - 1, 4))), Mix(.4f, 1.1f, v)), (i, k) => white);

            // ---- a white heart of a face, a beak, round eyes, a tuft, and ear muffs against the cold
            var head = Clay;
            foreach (int s in new[] { -1, 1 })
            {
                head.Ball(At(s * .1f, 1.42f, .13f, 0, s * 24), V(.125f, .15f, .125f), white, 11, 7);
                head.Ball(At(s * .105f, 1.445f, .245f, 0, s * 24), V(.045f, .058f, .024f), dark, 9, 6).Ball(At(s * .094f, 1.466f, .264f, 0, s * 24), V(.016f, .019f, .01f), "ffffff", 6, 4);
                head.Ball(At(s * .175f, 1.35f, .2f, 0, s * 42), V(.04f, .026f, .018f), "ff9ebc", 8, 4);
                head.Turn(At(s * .245f, 1.43f, -.01f, 0, 0, s * -90), 12, new[] { "c9202e", red, "ff7480" }, new[] { .1f, -.02f, .125f, .01f, .12f, .06f, 0, .085f });
            }
            head.Ball(At(0, 1.32f, .15f), V(.15f, .1f, .115f), white, 11, 6);
            var arch = new Vector3[11];
            for (int i = 0; i < arch.Length; i++) { float a = Mathf.Lerp(-96, 96, i / 10f) * Mathf.Deg2Rad; arch[i] = V(Mathf.Sin(a) * .27f, 1.43f + Mathf.Cos(a) * .2f, -.01f); }
            head.Rope(Matrix4x4.identity, arch, new[] { .026f }, 6, new[] { red }, 1, false, 1.4f);
            head.Turn(At(0, 1.355f, .235f, 96), 8, new[] { orange, "ffb23a", orange }, new[] { .068f, -.01f, .055f, .06f, .03f, .13f, 0, .17f }, null, .62f)
                .Turn(At(0, 1.322f, .235f, 104), 8, new[] { orangeDark }, new[] { .05f, -.01f, .036f, .05f, 0, .1f }, null, .5f);
            for (int i = -1; i <= 1; i++) head.Rope(Matrix4x4.identity, new[] { V(i * .03f, 1.58f, -.04f), V(i * .065f, 1.7f, -.07f), V(i * .11f, 1.76f - Mathf.Abs(i) * .03f, -.13f) }, new[] { .034f, .026f, .006f }, 5, new[] { dark });

            // ---- he can't swim: a ring, for safety
            var ring = new Vector3[24];
            for (int i = 0; i < ring.Length; i++) { float a = i * Mathf.PI * 2 / ring.Length; ring[i] = V(Mathf.Sin(a) * .5f, 0, Mathf.Cos(a) * .48f); }
            var buoy = Clay.Rope(At(0, .56f, .02f, 5), ring, new[] { .115f }, 9, new[] { red, white }, 3, true);
            foreach (float a in new[] { 45f, 135f, 225f, 315f })
                buoy.Rope(At(0, .56f, .02f, 5) * Matrix4x4.Rotate(Quaternion.Euler(0, a, 0)) * At(0, 0, .49f, 0, 90), Hoop(.128f, .128f, 10), new[] { .017f }, 5, new[] { "ffd45a" }, 1, true);

            // ---- feet to waddle on, and a tail
            SkinClay Foot(int s)
            {
                var c = Clay;
                for (int i = -1; i <= 1; i++) c.Rope(At(s * .205f, .04f, 0, 0, s * 10 + i * 24), new[] { V(0, .03f, -.04f), V(0, .01f, .16f), V(0, -.005f, .28f) }, new[] { .07f, .068f, .05f }, 7, new[] { i == 0 ? "ffb23a" : orange }, 1, false, .55f);
                return c.Ball(At(s * .205f, .08f, -.01f), V(.13f, .09f, .13f), orange, 10, 6);
            }
            var tail = Clay.Turn(At(0, .4f, -.3f, -128), 6, new[] { "2b3a70", "2b3a70" }, new[] { .15f, 0, .11f, .16f, 0, .32f }, null, .5f);

            // ---- fresh fish
            const string fishBlue = "3f9bff", fishDark = "1f5fd0", fishLight = "e4f4ff";
            var fish = Clay.Ball(Matrix4x4.identity, V(.1f, .165f, .33f), fishBlue, 10, 8).Ball(At(0, -.035f, .01f), V(.088f, .135f, .3f), fishLight, 10, 7)
                .Plate(At(0, 0, -.42f, 0, 90), new[] { -.13f, -.02f, .1f, -.19f, .04f, 0, .1f, .19f, -.13f, .02f }, .04f, .01f, fishDark).Plate(At(0, .17f, -.02f, 0, 90), new[] { -.12f, -.03f, .12f, -.04f, .1f, .08f, .02f, .09f }, .032f, .008f, fishDark)
                .Rope(Matrix4x4.identity, new[] { V(-.05f, -.05f, .3f), V(0, -.03f, .325f), V(.05f, -.05f, .3f) }, new[] { .012f }, 5, new[] { "1a2a5a" });
            foreach (int s in new[] { -1, 1 })
            {
                fish.Ball(At(s * .078f, .045f, .19f, 0, s * 72), V(.044f, .046f, .02f), "ffffff", 8, 5).Ball(At(s * .092f, .045f, .195f, 0, s * 72), V(.02f, .024f, .012f), "141a38", 7, 4);
                fish.Plate(At(s * .1f, -.03f, .02f, 0, s * -62, -10), new[] { 0, -.03f, .11f, -.07f, .12f, .02f, 0, .04f }.Select((v, i) => i % 2 == 0 ? v * -s : v).ToArray(), .022f, .006f, fishDark);
                for (int i = 0; i < 3; i++) fish.Rope(Matrix4x4.identity, new[] { V(s * .098f, .06f, .05f - i * .075f), V(s * .108f, .01f, .035f - i * .075f), V(s * .098f, -.04f, .05f - i * .075f) }, new[] { .009f }, 4, new[] { fishDark });
            }
            var catchOfTheDay = fish.Save(MeshPath("Penguin_Fish"));
            var bones = Clay.Rope(Matrix4x4.identity, new[] { V(0, 0, -.4f), V(0, 0, .2f) }, new[] { .035f }, 5, new[] { white }).Ball(At(0, 0, .32f), V(.07f, .14f, .16f), white, 7, 5).Ball(At(.05f, .03f, .34f), V(.03f, .04f, .035f), dark, 6, 4).Ball(At(-.05f, .03f, .34f), V(.03f, .04f, .035f), dark, 6, 4)
                .Plate(At(0, 0, -.45f, 0, 90), new[] { -.06f, 0, .08f, -.16f, .04f, 0, .08f, .16f }, .04f, .01f, white);
            for (int i = 0; i < 4; i++) bones.Rope(Matrix4x4.identity, new[] { V(0, -.17f + .02f * i, -.3f + i * .13f), V(0, 0, -.24f + i * .13f), V(0, .17f - .02f * i, -.3f + i * .13f) }, new[] { .02f, .03f, .02f }, 5, new[] { white });
            var skeleton = bones.Save(MeshPath("Penguin_Bones"));
            var cube = Clay.Block(Matrix4x4.identity, V(.5f, .5f, .5f), .06f, "e8f9ff", ice).Save(MeshPath("Penguin_Ice"));
            var trail = SkinTrail("Penguin", .5f, 2.8f, .3f, "0f3a7a", "3f9bff", "8fdcff", "e4f9ff", "ffffff");
            var impact = MeshImpact("Penguin", "ffffff", "8fdcff", "ffffff", .95f, new[] { cube, skeleton, cube }, .32f);

            return new HeroSkin
            {
                id = "frost_penguin", hero = "Frost", displayName = "Penguin", tier = SkinTier.Funny, color = Rgb("ff8a3a"),
                note = "Can't fly. The fish can.",
                lookParts = new[] { "MainBody01" },
                body = Tinted("Penguin_Body", "Azure Body", "2b3a70", .96f, "8fb8ff"),
                extras = new Outfit("Penguin").Cloth("Belly", belly).On("head", "Head", head).On("spine_01", "Ring", buoy).On("pelvis", "Tail", tail).On("foot_l", "FootL", Foot(-1)).On("foot_r", "FootR", Foot(1)).Done(),
                held = SkinPrefab("Penguin_Held", root => Solid(root, "Fish", catchOfTheDay, Props(), V(0, .1f, 0), V(-78, 104, 0), 1.05f)),
                hold = HoldStyle.Handle,
                shot = SkinShot(ChampDir + "/Projectile_Frostball.prefab", "Penguin_Shot", (p, spin) =>
                {
                    Solid(spin, "Fish", catchOfTheDay, Props(), default, default, 1.5f);
                    p.impactVfx = impact;
                    Trails(p, trail);
                    Sparks(p, null, "ffffff", "8fdcff");
                }),
            };
        }

        // ================================================================ Gulp: ABYSS

        static HeroSkin AbyssGulp()
        {
            const string glow = "d8ff6a", lure = "f4ffb8", fin = "0f8f9a", finLight = "2fe0c8", bone = "eafff4";
            void Water(Material mat, bool pool)
            {
                string[] names = pool ? new[] { "_Ink", "_Violet", "_Pink", "_Gold", "_Hot" } : new[] { "_Ink", "_Deep", "_Main", "_Bright", "_Hot" };
                string[] hex = { "021420", "0a5a78", "12c8b0", "b8ffe0", "f4ffb8" };
                for (int i = 0; i < names.Length; i++) mat.SetColor(names[i], Rgb(hex[i]));
            }
            // ---- his skin: the deep sea instead of the night sky
            var skin = Asset(SkinDir + "Abyss_Body.mat", "HitMaster/Cosmic");
            var sky = new[] { ("_Ink", "021420"), ("_Night", "041c34"), ("_Dusk", "0a4468"), ("_Violet", "0a86a8"), ("_Pink", "16d8b8"), ("_Gold", "d8ff6a"), ("_Edge", "5affe4") };
            foreach (var part in sky) skin.SetColor(part.Item1, Rgb(part.Item2));
            skin.SetFloat("_Stars", 6.5f);
            Keep(skin);

            Material Pearl(string name, string color, string rim)
            {
                var mat = Asset(SkinDir + name + ".mat", "HitMaster/League");
                mat.CopyPropertiesFromMaterial(Load<Material>(ArtDir + "Azure Details.mat"));
                mat.SetColor("_Team", Rgb(color));
                mat.SetFloat("_Accent", .86f);
                mat.SetColor("_Rim", Rgb(rim));
                mat.SetColor("_Ink", Rgb("021420"));
                return Keep(mat);
            }

            // ---- the light that hangs over his mouth, fins beside his head
            var stem = new List<Vector3> { V(0, 1.58f, .02f), V(0, 1.76f, .0f), V(0, 1.87f, .13f), V(0, 1.87f, .33f), V(0, 1.77f, .46f) };
            var head = Clay.Rope(Matrix4x4.identity, Fine(stem, 2), new[] { .05f, .042f, .036f, .032f, .028f, .026f, .024f, .022f, .02f }, 7, new[] { fin, finLight })
                .Ball(0, 1.68f, .49f, .105f, lure, 11, 8).Ball(-.03f, 1.715f, .565f, .03f, "ffffff", 7, 5).Turn(At(0, 1.775f, .485f, 8), 8, new[] { finLight }, new[] { .05f, -.03f, .035f, .02f, 0, .04f });
            void Fin(SkinClay c, Matrix4x4 at, float[] tips, float step)
            {
                // spines with skin between them
                var edge = new List<float> { 0, 0 };
                for (int i = 0; i < tips.Length; i++)
                {
                    float a = (i - (tips.Length - 1) * .5f) * step * Mathf.Deg2Rad;
                    if (i > 0) { float b = a - step * .5f * Mathf.Deg2Rad, r = Mathf.Min(tips[i], tips[i - 1]) * .76f; edge.Add(Mathf.Sin(b) * r); edge.Add(Mathf.Cos(b) * r); }
                    edge.Add(Mathf.Sin(a) * tips[i]); edge.Add(Mathf.Cos(a) * tips[i]);
                    c.Rope(at, new[] { Vector3.zero, V(Mathf.Sin(a) * tips[i] * 1.06f, Mathf.Cos(a) * tips[i] * 1.06f, 0) }, new[] { .024f, .008f }, 5, new[] { finLight });
                }
                c.Plate(at, edge.ToArray(), .026f, .006f, fin);
            }
            foreach (int s in new[] { -1, 1 }) Fin(head, At(s * .2f, 1.44f, -.02f, 0, s * -24, s * -78), new[] { .2f, .3f, .32f, .24f }, 26);
            // ---- a sail on his back and little glowing spots along it
            var back = Clay;
            Fin(back, At(0, .92f, -.36f, 0, 90, 0) * At(0, 0, 0, 0, 0, -62), new[] { .3f, .44f, .5f, .46f, .34f, .22f }, 24);
            foreach (int s in new[] { -1, 1 })
            {
                for (int i = 0; i < 3; i++) back.Ball(At(s * (.16f + i * .035f), 1.0f - i * .13f, -.34f - i * .02f), Vector3.one * (.036f - i * .005f), glow, 8, 5);
                Fin(back, At(s * .3f, .98f, -.2f, 0, s * 50, s * -46), new[] { .16f, .24f, .2f }, 30);
            }

            // ---- a whirlpool under him, pearls around him, bubbles
            var pool = Asset(SkinDir + "Abyss_Pool.mat", "HitMaster/Black Hole");
            pool.CopyPropertiesFromMaterial(Load<Material>(LeaguePath + "Gulp_Vortex.mat"));
            Water(pool, true);
            Keep(pool);
            var vortex = Primitive(PrimitiveType.Quad, "Vortex", null, pool);
            vortex.transform.localPosition = V(0, .035f, 0);
            vortex.transform.localRotation = Quaternion.Euler(90, 0, 0);
            vortex.transform.localScale = Vector3.one * 1.35f;
            vortex.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            vortex.GetComponent<Renderer>().receiveShadows = false;
            var orbit = new GameObject("Pearls").AddComponent<HeroOrbit>();
            string[] tints = { "c8fff0", "ffd8ec", "d8ff6a" };
            for (int i = 0; i < 3; i++)
            {
                float a = i * Mathf.PI * 2 / 3 + .4f;
                var pearl = Primitive(PrimitiveType.Sphere, "Pearl" + i, orbit.transform, Pearl("Abyss_Pearl" + i, tints[i], "ffffff"));
                pearl.transform.localPosition = V(Mathf.Cos(a), 0, Mathf.Sin(a)) * (.98f + .06f * i);
                pearl.transform.localScale = Vector3.one * (.16f - i * .025f);
                pearl.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            // ---- what he throws: a drop of the deep, and the whirlpool it opens
            Material Orbs(string name, string source)
            {
                var mat = Asset(SkinDir + name + ".mat", "HitMaster/Hand Spell");
                mat.CopyPropertiesFromMaterial(Load<Material>(LeaguePath + source + ".mat"));
                Water(mat, false);
                return Keep(mat);
            }
            Material heldOrb = Orbs("Abyss_Orb", "Orb_Void"), shotOrb = Orbs("Abyss_ShotOrb", "Shot_Void");
            var impact = BuildImpact("Abyss", "sparkle2", 1, "f4ffd0", "16d8b8", "0a5a78", 1.45f);
            var original = Load<BlackHole>(ChampDir + "/BlackHole.prefab");
            var disc = Asset(SkinDir + "Abyss_Hole.mat", "HitMaster/Black Hole");
            disc.CopyPropertiesFromMaterial(original.disc.sharedMaterial);
            Water(disc, true);
            Keep(disc);
            BlackHole hole;
            {
                var go = (GameObject)PrefabUtility.InstantiatePrefab(original.gameObject);
                go.name = "Abyss_Hole";
                var h = go.GetComponent<BlackHole>();
                h.disc.sharedMaterial = disc;
                h.orb.GetComponentInChildren<MeshRenderer>(true).sharedMaterial = shotOrb;
                var bubbles = h.inflow.main;
                bubbles.startColor = new ParticleSystem.MinMaxGradient(Rgb("f4ffd0"), Rgb("5affe4"));
                h.closeVfx = impact;
                hole = PrefabUtility.SaveAsPrefabAsset(go, SkinDir + "Abyss_Hole.prefab").GetComponent<BlackHole>();
                Object.DestroyImmediate(go);
            }
            var trail = SkinTrail("Abyss", .7f, 2.4f, .5f, "021420", "0a5a78", "12c8b0", "b8ffe0", "f4ffb8");
            Projectile Shot(string of, string name) => SkinShotKeeping(ChampDir + "/" + of + ".prefab", name, p =>
            {
                foreach (var r in p.spinVisual.GetComponentsInChildren<MeshRenderer>(true)) if (r.sharedMaterial != null && r.sharedMaterial.shader.name == "HitMaster/Hand Spell") r.sharedMaterial = shotOrb;
                if (p.holePrefab != null) p.holePrefab = hole;
                p.impactVfx = impact;
                Trails(p, trail);
                Sparks(p, null, "f4ffd0", "5affe4");
            });

            return new HeroSkin
            {
                id = "gulp_abyss", hero = "Gulp", displayName = "Abyss", tier = SkinTier.Ultra, color = Rgb("0a8fb0"),
                note = "Four miles down there is a small, friendly light. Don't.",
                lookParts = new[] { "MainBody06", "Mouth15" },
                body = skin, detail = Pearl("Abyss_Face", bone, "ffffff"),
                extras = new Outfit("Abyss").On("head", "Lure", head).On("spine_03", "Sail", back).Add(vortex).Add(orbit.gameObject)
                    .Add(Rising("Bubbles", ToonSprite("bubble_round2"), "e8fffa", "7ff0e0", .2f, 8, 1.1f, .7f, 0)).Done(),
                held = SkinPrefab("Abyss_Held", root =>
                {
                    SpellOrb(root, "Void", 3, null, 1.02f, .02f);
                    root.Find("Orb").GetComponent<MeshRenderer>().sharedMaterial = heldOrb;
                    PalmLayer(root, "sparkle2", Rgb("b8ffe0"), .17f, .7f, 9, .34f, .05f, 2.4f);
                }),
                hold = HoldStyle.Hover,
                shot = Shot("Projectile_Void", "Abyss_Shot"), shards = Shot("Projectile_Spit", "Abyss_Spit"),
            };
        }

        /// <summary>Like SkinShot, but its moving parts stay and only get other colours.</summary>
        static Projectile SkinShotKeeping(string of, string name, Action<Projectile> dress)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(Load<GameObject>(of));
            try
            {
                go.name = name;
                dress(go.GetComponent<Projectile>());
                return PrefabUtility.SaveAsPrefabAsset(go, SkinDir + name + ".prefab").GetComponent<Projectile>();
            }
            finally { Object.DestroyImmediate(go); }
        }
    }
}
