using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DawnOfPlay.HitMaster.EditorTools
{
    // The skins one by one: what each hero wears, what it throws, and how those things are modelled (see SkinClay).
    // Heights that help: the head is about 0.23 wide and ends at 1.58, eyes at 1.42, the team's collar at 1.1 to 1.2, the belly at 0.7.
    // In a match you mostly see your own hero from above and behind, so every skin has something on its head and on its back.
    public static partial class HitMasterBuilder
    {
        const string ThrowA = ArtDir + "Azure Throw.prefab", ThrowB = ArtDir + "Flare Throw.prefab";

        static SkinClay Clay => new SkinClay();
        static Matrix4x4 At(float x, float y, float z, float pitch = 0, float yaw = 0, float roll = 0, float scale = 1) => SkinClay.At(x, y, z, pitch, yaw, roll, scale);
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        static float Mix(float a, float b, float t) => Mathf.Lerp(a, b, t);

        /// <summary>A ring of points in the XY plane, for frames of glasses and the like.</summary>
        static Vector3[] Hoop(float rx, float ry, int n) => Enumerable.Range(0, n).Select(i => V(Mathf.Cos(i * Mathf.PI * 2 / n) * rx, Mathf.Sin(i * Mathf.PI * 2 / n) * ry, 0)).ToArray();
        /// <summary>The same lying flat, for brims and crusts.</summary>
        static Vector3[] Rim(float r, int n) => Enumerable.Range(0, n).Select(i => V(Mathf.Sin(i * Mathf.PI * 2 / n) * r, 0, Mathf.Cos(i * Mathf.PI * 2 / n) * r)).ToArray();

        // ================================================================ Chopper: COOL

        static HeroSkin CoolChopper()
        {
            const string dark = "14152a", yellow = "ffbf1f", gold = "ffcc2e";
            var cap = Clay
                .Pot(At(0, 1.43f, 0, -5), 14, yellow, .268f, 0, .27f, .07f, .25f, .16f, .19f, .23f, .1f, .27f, 0, .28f)
                .Turn(At(0, 1.425f, 0, -5), 14, new[] { dark }, new[] { .26f, 0, .279f, .005f, .279f, .05f, .26f, .055f })
                .Ball(0, 1.715f, .02f, .032f, dark, 8, 4);
            // the peak looks backwards
            var peak = new List<float>();
            for (int i = 0; i <= 10; i++)
            {
                float a = Mathf.PI * (1 + i / 10f);
                peak.Add(Mathf.Cos(a) * .235f);
                peak.Add(Mathf.Sin(a) * .29f);
            }
            cap.Plate(At(0, 1.46f, -.16f, 78), peak.ToArray(), .04f, .012f, dark);

            float[] lens = { -.082f, .056f, .092f, .062f, .088f, -.018f, .05f, -.066f, -.03f, -.066f, -.074f, -.02f };
            float[] gleam = { -.03f, .045f, .01f, .045f, -.025f, -.045f, -.06f, -.045f };
            var shades = Clay;
            foreach (int s in new[] { -1, 1 })
            {
                var at = At(s * .106f, 1.425f, .262f, 0, s * 13) * Matrix4x4.Scale(V(s, 1, 1));
                shades.Plate(at, lens, .045f, .01f, dark);
                shades.Plate(at * At(.012f, .002f, .024f), gleam, .012f, .003f, "56d4ff");
                shades.Rope(Matrix4x4.identity, new[] { V(s * .19f, 1.455f, .24f), V(s * .255f, 1.45f, .12f), V(s * .262f, 1.445f, -.06f) }, new[] { .018f }, 5, new[] { dark });
            }
            shades.Block(At(0, 1.448f, .27f), V(.06f, .03f, .035f), .006f, dark);

            var body = new SkinClay.Body("MainBody02");
            var chain = SkinClay.Cloth(body);
            for (int i = 0; i <= 14; i++)
            {
                float x = Mix(-.27f, .27f, i / 14f), k = x / .27f;
                chain.Sew(x, 1.03f - .25f * (1 - k * k), .02f, (c, at) => c.Ball(at, Vector3.one * .031f, i % 2 == 0 ? gold : "f0a818", 7, 4));
            }
            chain.Sew(0, .73f, .03f, (c, at) => c.Plate(at, SkinClay.Circle(12, .105f, .105f), .045f, .014f, gold, "d98e12")
                .Plate(at * At(0, 0, .024f), Star(.062f, .028f), .016f, .003f, "fff3b0"));

            return new HeroSkin
            {
                id = "chopper_cool", hero = "Chopper", displayName = "Cool", tier = SkinTier.Style, color = Rgb("22b8a6"),
                note = "Shades on, cap backwards, gold on the chest.",
                lookParts = new[] { "MainBody02", "Mouth08", "Ear02", "Tail03" },
                body = Tinted("Cool_Body", "Azure Body", "b27a38", .9f, "ffe0a8"),
                horns = Tinted("Cool_Ears", "LeagueUI/Headgear", "95602a", .85f),
                extras = new Outfit("Cool").On("head", "Cap", cap).On("head", "Shades", shades).Cloth("Chain", chain).Done(),
            };
        }

        static float[] Star(float r, float inner, int points = 5)
        {
            var o = new float[points * 4];
            for (int i = 0; i < points * 2; i++)
            {
                float a = Mathf.PI * .5f + i * Mathf.PI / points, k = i % 2 == 0 ? r : inner;
                o[i * 2] = Mathf.Cos(a) * k;
                o[i * 2 + 1] = Mathf.Sin(a) * k;
            }
            return o;
        }

        // ================================================================ Chopper: GRANNY

        const string Crust = "eba94e", CrustDark = "d08631", Cream = "fff7e2", Apple = "e8392f", Filling = "c9481f";

        static HeroSkin GrannyChopper()
        {
            const string white = "faf6ee", hair = "dfe0ec", rose = "ff6f96", lilac = "a678dc", lilacLight = "c39cec";
            var body = new SkinClay.Body("MainBody02");

            // ---- a cook's hat: a band, and a cloud with folds on top
            float Folds(int row, float a) => row >= 2 && row <= 4 ? 1 + .075f * Mathf.Cos(a * 7) : 1;
            var hat = At(0, 1.5f, -.015f, -7);
            var toque = Clay
                .Turn(hat, 14, new[] { white, white, "7fb2ef", white, white }, new[] { 0, .0f, .262f, 0, .266f, .05f, .268f, .095f, .262f, .14f, .1f, .14f })
                .Turn(hat, 28, new[] { "efe9dc", white, white, white, "efe9dc" }, new[] { .24f, .13f, .37f, .2f, .415f, .3f, .36f, .4f, .2f, .455f, 0, .445f }, Folds);

            // ---- grey curls and a bun
            var curls = Clay;
            for (int i = 0; i < 9; i++)
            {
                float a = Mix(62, 298, i / 8f) * Mathf.Deg2Rad;
                curls.Ball(Mathf.Sin(a) * .235f, 1.445f, Mathf.Cos(a) * .235f, .085f, i % 2 == 0 ? hair : "cfd1e2", 8, 5);
                if (i > 1 && i < 7) curls.Ball(Mathf.Sin(a) * .225f, 1.335f, Mathf.Cos(a) * .225f, .075f, i % 2 == 0 ? "cfd1e2" : hair, 8, 5);
            }
            curls.Ball(0, 1.4f, -.35f, .135f, hair, 10, 6);
            curls.Rope(At(0, 1.4f, -.262f, 14), Hoop(.085f, .085f, 10), new[] { .026f }, 5, new[] { rose }, 1, true);

            // ---- round glasses that make her eyes huge
            var face = Clay;
            foreach (int s in new[] { -1, 1 })
            {
                var eye = At(s * .112f, 1.415f, .262f, 0, s * 12);
                face.Plate(eye, SkinClay.Circle(14, .092f, .092f), .02f, .004f, "f2fbff");
                face.Plate(eye * At(s * -.012f, -.008f, .012f), SkinClay.Circle(10, .04f, .048f), .012f, .002f, "1b1730");
                face.Plate(eye * At(s * -.026f, .012f, .02f), SkinClay.Circle(6, .013f, .013f), .008f, .001f, "ffffff");
                // a kind, tired eyelid
                var lid = new List<float>();
                for (int i = 0; i <= 8; i++)
                {
                    float a = Mix(12, 168, i / 8f) * Mathf.Deg2Rad;
                    lid.Add(Mathf.Cos(a) * .09f);
                    lid.Add(Mathf.Sin(a) * .09f);
                }
                face.Plate(eye * At(0, .004f, .017f, 0, 0, s * -7), lid.ToArray(), .016f, .003f, "f08bc8");
                face.Rope(eye * At(0, 0, .012f), Hoop(.1f, .1f, 16), new[] { .0165f }, 6, new[] { "e0344f" }, 1, true);
                face.Rope(Matrix4x4.identity, new[] { V(s * .205f, 1.435f, .235f), V(s * .26f, 1.44f, .1f), V(s * .268f, 1.43f, -.05f) }, new[] { .0145f }, 5, new[] { "e0344f" });
                face.Rope(Matrix4x4.identity, new[] { V(s * .055f, 1.545f, .235f), V(s * .115f, 1.565f, .225f), V(s * .18f, 1.54f, .19f) }, new[] { .014f, .024f, .012f }, 5, new[] { hair });
                face.Ball(At(s * .165f, 1.3f, .185f, 0, s * 40), V(.05f, .036f, .022f), "ff4f86", 8, 4);
            }
            face.Rope(Matrix4x4.identity, new[] { V(-.02f, 1.43f, .278f), V(0, 1.44f, .285f), V(.02f, 1.43f, .278f) }, new[] { .014f }, 5, new[] { "e0344f" });

            // ---- apron with a lace edge, a heart, a knitted shawl and pearls
            const int cols = 18, rows = 13;
            var apron = SkinClay.Cloth(body).Patch(cols, rows, .035f,
                (u, v) => new Vector2((u * 2 - 1) * Mix(80, 27, Mathf.SmoothStep(0, 1, (v - .5f) / .2f)), Mix(.37f, .97f, v)),
                (i, k) => k == 0 || i == 0 || i == cols - 1 || k == rows - 1 ? (i + k) % 2 == 0 ? "ffffff" : "ffc3d4" : (i / 2 + k / 2) % 2 == 0 ? white : "ffe3ea");
            apron.Patch(30, 1, .05f, (u, v) => new Vector2(u * 360, Mix(.69f, .76f, v)), (i, k) => rose, around: true);
            apron.Sew(.0f, .585f, .042f, (c, at) => c.Plate(at, SkinClay.Heart(.115f), .035f, .01f, "ee2f4d", "b81c3a"));

            var shawl = SkinClay.Cloth(body).Patch(32, 5, .055f, (u, v) =>
                {
                    float a = Mix(24, 336, u), back = Mathf.Pow(Mathf.Abs(Mathf.Sin(a * .5f * Mathf.Deg2Rad)), 6);
                    return new Vector2(a, Mix(Mix(.93f, .62f, back) - (Mathf.RoundToInt(u * 32) % 2 == 0 ? .035f : 0), 1.1f, v));
                },
                (i, k) => k == 0 ? "f3e6ff" : k % 2 == 0 ? lilac : lilacLight);
            shawl.SewRound(20, 1.0f, .05f, (c, at) => c.Plate(at, SkinClay.Circle(8, .05f, .05f), .04f, .012f, "ffcc2e"));
            for (int i = 0; i <= 10; i++)
            {
                float x = Mix(-.185f, .185f, i / 10f), k = x / .185f;
                shawl.Sew(x, 1.045f - .085f * (1 - k * k), .05f, (c, at) => c.Ball(at, Vector3.one * .024f, "fffdf6", 7, 4));
            }

            // ---- the bow of the apron, on her back where you see it all match long
            var bow = Clay;
            var knot = At(0, .735f, -.53f, 0, 180);
            foreach (int s in new[] { -1, 1 })
            {
                bow.Ball(knot * At(s * .135f, .045f, .0f, 0, 0, s * 20), V(.125f, .08f, .05f), rose, 9, 6);
                bow.Ball(knot * At(s * .145f, .047f, .035f, 0, 0, s * 20), V(.07f, .036f, .03f), "d8436c", 8, 4);
                bow.Plate(knot * At(s * .065f, -.13f, .01f, 0, 0, s * 16), new[] { -.035f, .1f, .035f, .1f, .062f, -.12f, 0, -.075f, -.062f, -.12f }, .03f, .008f, rose);
            }
            bow.Ball(knot * At(0, .03f, .035f), V(.05f, .055f, .045f), "ff8fae", 8, 5);

            // ---- slippers with ears
            SkinClay Slipper(int s)
            {
                var c = Clay.Ball(At(s * .205f, .07f, .06f), V(.135f, .095f, .2f), "ff9ec0", 10, 6)
                    .Ball(At(s * .205f, .11f, -.04f), V(.12f, .065f, .1f), "ffffff", 9, 4).Ball(s * .205f, .11f, .245f, .028f, "3a2140", 6, 4);
                foreach (int e in new[] { -1, 1 })
                    c.Ball(At(s * .205f + e * .055f, .2f, .13f, -28, 0, e * -14), V(.03f, .085f, .022f), "ffffff", 7, 5);
                return c;
            }

            // ---- the pie
            var pieMesh = Pie().Save(MeshPath("Granny_Pie"));
            var slice = Clay.Plate(Matrix4x4.identity, new[] { -.5f, 0, -.36f, .3f, 0, .42f, .36f, .3f, .5f, 0, .22f, -.07f, -.22f, -.07f }, .3f, .06f, "fff0bd", Apple).Save(MeshPath("Granny_Slice"));
            var crumb = Clay.Block(Matrix4x4.identity, V(.62f, .4f, .3f), .1f, Crust, CrustDark).Save(MeshPath("Granny_Crumb"));
            var drop = Clay.Ball(0, 0, 0, .36f, Cream, 8, 5).Save(MeshPath("Granny_Drop"));
            var trail = SkinTrail("Pie", .55f, 2.2f, .35f, "4a1f0c", "c8651f", "f2ad52", "ffe3a6", "fffdf2");
            var impact = MeshImpact("Pie", "fff7e2", "ffb347", "ffe9c4", .95f, new[] { slice, crumb, drop, crumb }, .34f);
            var mess = Splat("Granny_Splat", Clay
                .Ball(At(0, 1.41f, .235f), V(.2f, .185f, .085f), Cream, 11, 6).Ball(At(-.14f, 1.32f, .23f), V(.085f, .11f, .06f), Cream, 8, 5)
                .Ball(At(.13f, 1.28f, .24f), V(.07f, .13f, .055f), Cream, 8, 5).Ball(At(.15f, 1.5f, .2f), V(.09f, .07f, .06f), Cream, 8, 5)
                .Ball(At(-.13f, 1.53f, .2f), V(.075f, .06f, .055f), Cream, 8, 5).Ball(At(.02f, 1.42f, .29f), V(.12f, .1f, .055f), Filling, 9, 5)
                .Plate(At(-.05f, 1.45f, .335f, 0, -12, 24), new[] { -.075f, 0, -.05f, .045f, 0, .062f, .05f, .045f, .075f, 0, .03f, -.01f, -.03f, -.01f }, .035f, .008f, "fff0bd", Apple)
                .Block(At(.085f, 1.36f, .325f, 10, 14, -30), V(.11f, .05f, .035f), .012f, Crust, CrustDark)
                .Block(At(-.09f, 1.35f, .31f, 0, -10, 40), V(.08f, .045f, .035f), .012f, Crust, CrustDark));

            Projectile Shot(string of, string name) => SkinShot(of, name, (p, spin) =>
            {
                Solid(spin, "Pie", pieMesh, Props(), V(0, -.1f, 0), default, 1.12f);
                p.spinSpeed = 640;
                p.impactVfx = impact;
                p.faceSplat = mess;
                Trails(p, trail);
                Sparks(p, null, "fff3d0", "ffc266", .8f);
            });

            return new HeroSkin
            {
                id = "chopper_granny", hero = "Chopper", displayName = "Granny", tier = SkinTier.Funny, color = Rgb("ff8a3d"),
                note = "Sit down, dear, you look hungry. The pies come fast.",
                lookParts = new[] { "MainBody02", "Mouth01", "Ear02", "Tail03" },
                horns = Tinted("Granny_Ears", "LeagueUI/Headgear", "f58ccb", .85f),
                extras = new Outfit("Granny").On("head", "Hat", toque).On("head", "Curls", curls).On("head", "Glasses", face)
                    .Cloth("Apron", apron).Cloth("Shawl", shawl).On("spine_01", "Bow", bow).On("foot_l", "SlipperL", Slipper(-1)).On("foot_r", "SlipperR", Slipper(1)).Done(),
                held = SkinPrefab("Granny_Held", root => Solid(root, "Pie", pieMesh, Props(), V(0, -.055f, .02f), V(13, 0, 0), .96f)),
                hold = HoldStyle.Cup,
                shot = Shot(ThrowA, "Granny_Pie_Azure"), shotEnemy = Shot(ThrowB, "Granny_Pie_Flare"),
            };
        }

        static SkinClay Pie()
        {
            var pie = Clay
                .Turn(Matrix4x4.identity, 18, new[] { "8d97b0", "c6cfe0", "e9eef7" }, new[] { 0, 0, .215f, 0, .29f, .1f, .318f, .108f, .28f, .112f })
                .Turn(Matrix4x4.identity, 18, new[] { Filling, "de6a2a", "e98236" }, new[] { .285f, .1f, .24f, .135f, .13f, .152f, 0, .158f })
                .Rope(At(0, .128f, 0), Rim(.288f, 22), new[] { .036f, .042f }, 6, new[] { Crust, CrustDark }, 1, true, .85f);
            for (int k = -1; k <= 1; k++)
            {
                float reach = 2 * Mathf.Sqrt(.27f * .27f - k * k * .0169f);
                pie.Block(At(k * .13f, .158f - .012f * Mathf.Abs(k), 0), V(.062f, .026f, reach), .008f, "f6c272", CrustDark);
                pie.Block(At(0, .17f - .012f * Mathf.Abs(k), k * .13f, 0, 90), V(.062f, .026f, reach), .008f, Crust, CrustDark);
            }
            // whipped cream and a small apple
            pie.Turn(At(0, .176f, 0), 10, new[] { "f1e7d0", Cream, "f1e7d0", Cream, "f1e7d0", Cream }, new[] { .08f, 0, .105f, .025f, .062f, .05f, .08f, .066f, .04f, .09f, .05f, .1f, 0, .125f });
            pie.Ball(At(0, .335f, 0), V(.058f, .052f, .058f), Apple, 9, 6);
            pie.Rope(At(0, .375f, 0), new[] { V(0, 0, 0), V(.012f, .045f, 0) }, new[] { .01f }, 4, new[] { "6b3d18" });
            pie.Ball(At(.034f, .405f, 0, 0, 0, -30), V(.036f, .01f, .018f), "6cc644", 6, 4);
            return pie;
        }

        // ================================================================ Chopper: INK

        static HeroSkin InkChopper()
        {
            Material Paper(string name, string source, float keep, float hull, float width)
            {
                var mat = Asset(SkinDir + name + ".mat", "HitMaster/Manga");
                mat.SetTexture("_BaseMap", source == null ? AssetDatabase.LoadAssetAtPath<Texture2D>(SkinDir + "SkinPalette.asset") : Load<Material>(ArtDir + source + ".mat").GetTexture("_BaseMap"));
                mat.SetFloat("_Keep", keep);
                mat.SetFloat("_SmoothHull", hull);
                mat.SetFloat("_Width", width);
                return Keep(mat);
            }
            var props = Paper("Ink_Props", null, 1, 1, .03f);
            props.SetFloat("_Dark", .75f);
            Keep(props);

            // the cleaver, drawn: +X is up the blade, +Y the side that is looked at, the hand is at (-0.38, 0, -0.08)
            const string ink = "0d0a14", paper = "ffffff", red = "f01530";
            float[] blade = { -.17f, -.25f, .4f, -.3f, .56f, -.2f, .56f, .24f, .47f, .33f, -.1f, .3f, -.17f, .24f };
            float[] sharp = { -.1f, .2f, .56f, .17f, .56f, .24f, .47f, .33f, -.1f, .3f };
            float[] splash = { .1f, -.05f, .2f, .04f, .3f, -.02f, .33f, .08f, .47f, .06f, .42f, -.05f, .5f, -.13f, .37f, -.12f, .32f, -.24f, .25f, -.13f, .12f, -.17f, .18f, -.08f };
            var cleaver = Clay.Plate(At(0, 0, 0, 90), Flip(blade), .1f, .02f, paper, ink);
            foreach (float side in new[] { .052f, -.052f })
                cleaver.Plate(At(0, side, 0, 90), Flip(sharp), .014f, .003f, "b9b4c4").Plate(At(0, side * 1.08f, 0, 90), Flip(splash), .014f, .003f, red)
                    .Plate(At(.44f, side * 1.05f, .1f, 90), SkinClay.Circle(9, .042f, .042f), .012f, .002f, ink);
            cleaver.Rope(Matrix4x4.identity, new[] { V(-.56f, 0, -.08f), V(-.36f, 0, -.08f), V(-.15f, 0, -.07f) }, new[] { .062f, .05f, .058f }, 7, new[] { ink })
                .Ball(-.57f, 0, -.08f, .068f, ink, 8, 5).Block(At(-.155f, 0, -.07f), V(.045f, .15f, .19f), .012f, red);
            var mesh = cleaver.Save(MeshPath("Ink_Cleaver"));
            var trail = SkinTrail("Ink", 1.5f, 3.2f, 1, "0d0a14", "0d0a14", "fffaf0", "fffaf0", "0d0a14");
            var impact = BuildImpact("Ink", "sparkle2", 1, "fffaf0", "14101c", "fffaf0", 1.05f);

            Projectile Shot(string of, string name) => SkinShot(of, name, (p, spin) =>
            {
                Solid(spin, "Cleaver", mesh, props);
                p.impactVfx = impact;
                Trails(p, trail);
                Sparks(p, null, "fffaf0", "14101c");
            });

            return new HeroSkin
            {
                id = "chopper_ink", hero = "Chopper", displayName = "Ink", tier = SkinTier.Ultra, color = Rgb("e0263c"),
                note = "Drawn by hand, eight pictures a second. Only the red is left.",
                body = Paper("Ink_Body", "Azure Body", 0, 1, .05f), detail = Paper("Ink_Detail", "Azure Details", 1, 1, .02f), horns = Paper("Ink_Ears", "LeagueUI/Headgear", 0, 0, .03f),
                held = SkinPrefab("Ink_Held", root => Solid(root, "Cleaver", mesh, props, V(.38f, 0, .08f))),
                hold = HoldStyle.Blade,
                shot = Shot(ThrowA, "Ink_Cleaver_Azure"), shotEnemy = Shot(ThrowB, "Ink_Cleaver_Flare"),
            };
        }

        /// <summary>Plates are laid flat with a pitch of 90, which turns their Y into Z.</summary>
        static float[] Flip(float[] xz) => xz;

        // ================================================================ Boomer: PUNK

        static HeroSkin PunkBoomer()
        {
            const string steel = "d5dbe8", leather = "1d1a2b";
            var body = new SkinClay.Body("MainBody03");
            // a studded strap across the chest and over the back
            var strap = SkinClay.Cloth(body).Patch(30, 1, .035f, (u, v) => new Vector2(u * 360, .8f + .2f * Mathf.Sin(u * Mathf.PI * 2 + .5f) + (v - .5f) * .085f), (i, k) => leather, around: true);
            for (int i = 0; i < 15; i++)
            {
                float a = i * 24;
                strap.SewRound(a, .8f + .2f * Mathf.Sin(a * Mathf.Deg2Rad + .5f), .034f, (c, at) => c.Turn(at * At(0, 0, 0, 90), 5, new[] { steel, "aeb6ca" }, new[] { .032f, 0, .02f, .03f, 0, .06f }));
            }
            // a mohawk that goes all the way down the back of the head
            var hawk = Clay;
            for (int i = 0; i < 6; i++)
            {
                float a = Mix(28, -98, i / 5f) * Mathf.Deg2Rad, h = Mix(.24f, .34f, Mathf.Sin(Mathf.PI * (i + .6f) / 6.2f));
                hawk.Turn(At(0, 1.42f + .15f * Mathf.Cos(a), .19f * Mathf.Sin(a), a * Mathf.Rad2Deg), 5, new[] { "5fb512", "9ce61e", "eaff6b" }, new[] { .078f, 0, .088f, .05f, .05f, h * .62f, 0, h }, null, 1.25f);
            }
            var ring = Clay.Rope(At(0, 1.255f, .262f, 12), Hoop(.035f, .035f, 10), new[] { .0095f }, 5, new[] { "ffcc2e" }, 1, true);
            return new HeroSkin
            {
                id = "boomer_punk", hero = "Boomer", displayName = "Punk", tier = SkinTier.Style, color = Rgb("8bd81f"),
                note = "Louder than the boomerang.",
                lookParts = new[] { "MainBody03", "Bodypart07", "Eye09", "Mouth09", "Ear03", "Tail04" },
                body = Tinted("Punk_Body", "Azure Body", "4c4468", .9f, "d9a8ff"),
                horns = Tinted("Punk_Ears", "LeagueUI/Headgear", "ff3f9e", .5f),
                extras = new Outfit("Punk").Cloth("Strap", strap).On("head", "Mohawk", hawk).On("head", "Ring", ring).Done(),
            };
        }

        // ================================================================ Boomer: BANANA

        static HeroSkin BananaBoomer()
        {
            const string peel = "ffd72b", peelDark = "f0b400", inside = "fff4c2", brown = "7a4d1c", green = "a8b83a";
            var body = new SkinClay.Body("MainBody03");

            // ---- the peel hangs down from the neck in five strips; one of them is always in the middle of the back
            var strips = SkinClay.Cloth(body);
            for (int s = 0; s < 5; s++)
            {
                float mid = 36 + s * 72;
                strips.Patch(6, 7, .05f, (u, v) => new Vector2(mid + (u - .5f) * Mix(4, 64, Mathf.Pow(v, .7f)), Mix(.56f, 1.1f, v)),
                    (i, k) => k == 0 ? brown : i == 0 || i == 5 ? peelDark : peel, puff: (u, v) => 1 + 2.4f * (1 - v) * (1 - v));
            }
            foreach (var spot in new[] { V(0, .74f, .03f), V(180, .5f, .035f), V(-108, .82f, .028f), V(108, .6f, .03f), V(-14, .52f, .024f) })
                strips.SewRound(spot.x, spot.y, .004f, (c, at) => c.Plate(at, SkinClay.Circle(7, spot.z, spot.z * 1.4f), .02f, .006f, "a8742a"));

            var top = Clay
                .Turn(At(0, 1.5f, 0), 6, new[] { peelDark, peel, peel, green }, new[] { .19f, .0f, .2f, .04f, .12f, .15f, .055f, .24f, .042f, .3f })
                .Rope(Matrix4x4.identity, new[] { V(0, 1.78f, 0), V(.012f, 1.87f, -.02f), V(.05f, 1.95f, -.05f) }, new[] { .045f, .04f, .05f }, 6, new[] { brown });

            // ---- the banana: held at its lower end, bent like the boomerang
            var path = new Vector3[11];
            var thick = new float[11];
            for (int i = 0; i < path.Length; i++)
            {
                float t = i / 10f, a = Mix(-64, 64, t) * Mathf.Deg2Rad;
                path[i] = V(.44f * (Mathf.Cos(a) - Mathf.Cos(64 * Mathf.Deg2Rad)), .4f + .44f * Mathf.Sin(a), 0);
                thick[i] = Mix(.05f, .105f, Mathf.Pow(Mathf.Sin(Mathf.PI * Mix(.08f, .92f, t)), .6f));
            }
            var banana = Clay.Rope(Matrix4x4.identity, path, thick, 6, new[] { peel })
                .Rope(Matrix4x4.identity, new[] { path[10], path[10] + V(-.055f, .045f, 0), path[10] + V(-.115f, .07f, 0) }, new[] { .05f, .034f, .04f }, 6, new[] { green, brown })
                .Ball(At(path[0].x - .02f, path[0].y - .012f, 0), Vector3.one * .046f, brown, 6, 4)
                .Ball(At(.25f, .43f, .083f), V(.022f, .05f, .02f), "a8742a", 6, 4).Ball(At(.22f, .6f, -.08f), V(.018f, .035f, .02f), "a8742a", 6, 4).Ball(At(.19f, .2f, -.082f), V(.02f, .04f, .02f), "a8742a", 6, 4)
                .Save(MeshPath("Banana_Banana"));

            var bit = Clay.Plate(Matrix4x4.identity, new[] { -.2f, -.5f, .2f, -.5f, .26f, .1f, 0, .5f, -.26f, .1f }, .14f, .04f, peel, inside).Save(MeshPath("Banana_Bit"));
            var chunk = Clay.Turn(Matrix4x4.identity, 8, new[] { inside, peel, inside }, new[] { 0, -.16f, .3f, -.16f, .3f, .16f, 0, .16f }).Save(MeshPath("Banana_Chunk"));

            // ---- whoever is hit wears the peel for a moment
            var mess = Clay.Turn(At(0, 1.63f, 0), 6, new[] { green, brown }, new[] { .075f, -.02f, .04f, .06f, .045f, .12f, 0, .12f });
            for (int s = 0; s < 4; s++)
            {
                var turn = At(0, 1.6f, 0, 0, 45 + s * 90);
                mess.Rope(turn, new[] { V(0, .03f, .02f), V(0, .035f, .16f), V(0, -.06f, .27f), V(0, -.2f, .315f), V(0, -.3f, .36f) }, new[] { .06f, .095f, .09f, .06f, .015f }, 6, new[] { peel }, 1, false, .3f);
            }
            var splat = Splat("Banana_Splat", mess);

            var trail = SkinTrail("Banana", .35f, 2f, .25f, "5a3608", "e09a00", "ffd72b", "fff3a0", "fffdf0");
            var impact = MeshImpact("Banana", "fff9d0", "ffd72b", "fff0b0", .85f, new[] { bit, chunk, bit }, .36f);

            return new HeroSkin
            {
                id = "boomer_banana", hero = "Boomer", displayName = "Bananas", tier = SkinTier.Funny, color = Rgb("21b4e8"),
                note = "It comes back every time. So do the peels.",
                lookParts = new[] { "MainBody03", "Eye09", "Mouth09", "Ear03" },
                body = Tinted("Banana_Body", "Azure Body", "fff0a6", .92f, "ffffff"),
                horns = Tinted("Banana_Ears", "LeagueUI/Headgear", "ffcf20", .92f),
                extras = new Outfit("Banana").Cloth("Peel", strips).On("head", "Stem", top).Done(),
                held = SkinPrefab("Banana_Held", root => InFist(root, "Banana", banana, .44f, 64, -32, 6, .92f, .78f)),
                hold = HoldStyle.Handle,
                shot = SkinShot(ChampDir + "/Projectile_Boomerang.prefab", "Banana_Shot", (p, spin) =>
                {
                    Solid(spin, "Banana", banana, Props(), V(-.17f, 0, -.47f), V(90, 0, 0), 1.2f);
                    p.impactVfx = impact;
                    p.faceSplat = splat;
                    Trails(p, trail);
                    Sparks(p, null, "fff9c8", "ffd72b");
                }),
            };
        }

        // ================================================================ Bombo: SANTA

        static HeroSkin SantaBombo()
        {
            const string red = "d3202f", white = "fbf8f2", shade = "e6e2ee", black = "1e1a2c", gold = "ffcc2e";
            var body = new SkinClay.Body("MainBody05");
            var coat = SkinClay.Cloth(body)
                .Patch(28, 1, .06f, (u, v) => new Vector2(u * 360, Mix(.44f, .54f, v)), (i, k) => white, around: true)
                .Patch(2, 9, .05f, (u, v) => new Vector2(Mix(-.055f, .055f, u), Mix(.52f, 1.08f, v)), (i, k) => white, front: true)
                .Patch(28, 1, .05f, (u, v) => new Vector2(u * 360, Mix(.655f, .755f, v)), (i, k) => black, around: true)
                .Sew(0, .705f, .052f, (c, at) => c.Block(at, V(.2f, .16f, .04f), .012f, gold, "d98e12").Block(at * At(0, 0, .016f), V(.115f, .08f, .03f), .006f, black));

            var beard = Clay
                .Ball(At(0, 1.215f, .27f), V(.19f, .12f, .14f), white, 10, 6).Ball(At(0, 1.1f, .4f, -14), V(.17f, .15f, .1f), white, 10, 6)
                .Ball(At(0, .95f, .455f, -10), V(.115f, .13f, .075f), white, 9, 5).Ball(At(0, .83f, .47f), V(.055f, .075f, .045f), shade, 8, 5);
            foreach (int s in new[] { -1, 1 })
            {
                beard.Ball(At(s * .18f, 1.32f, .165f), V(.085f, .1f, .09f), white, 8, 5).Ball(At(s * .17f, 1.2f, .33f), V(.09f, .11f, .085f), shade, 8, 5)
                    .Ball(At(s * .12f, 1.02f, .425f), V(.075f, .11f, .065f), shade, 8, 5);
                beard.Ball(At(s * .085f, 1.315f, .325f, 0, s * 12, s * -16), V(.1f, .042f, .05f), white, 8, 5);
                // friendly eyes: a light in each of the black ones, and red cheeks
                beard.Ball(At(s * .132f, 1.462f, .232f, 0, s * 30), V(.022f, .028f, .012f), "ffffff", 7, 4);
                beard.Ball(At(s * .178f, 1.385f, .165f, 0, s * 46), V(.045f, .034f, .02f), "ff8d7a", 8, 4);
                beard.Rope(Matrix4x4.identity, new[] { V(s * .05f, 1.515f, .232f), V(s * .115f, 1.53f, .215f), V(s * .175f, 1.505f, .175f) }, new[] { .02f, .032f, .016f }, 6, new[] { white });
            }
            beard.Ball(At(0, 1.375f, .275f), V(.055f, .048f, .05f), "ff9c86", 9, 6);
            // his face under the hat is not red
            coat.Patch(8, 4, .008f, (u, v) => new Vector2(Mix(-62, 62, u), Mix(1.26f, 1.53f, v)), (i, k) => "f6b58f");
            var hat = Clay
                .Rope(Matrix4x4.identity, new[] { V(0, 1.5f, 0), V(0, 1.62f, -.015f), V(0, 1.75f, -.07f), V(0, 1.82f, -.18f), V(0, 1.79f, -.31f), V(0, 1.68f, -.39f) },
                    new[] { .25f, .215f, .165f, .115f, .075f, .04f }, 12, new[] { red })
                .Rope(At(0, 1.52f, 0, -4), Rim(.243f, 16), new[] { .056f }, 7, new[] { white }, 1, true)
                .Ball(0, 1.62f, -.42f, .085f, white, 9, 6);
            // a sack over the back would hide the ring of the team; a big candy cane does the job
            var cane = new List<Vector3> { V(-.2f, .5f, -.5f), V(-.1f, .72f, -.53f), V(0, .94f, -.5f), V(.09f, 1.14f, -.47f), V(.17f, 1.3f, -.46f) };
            for (int i = 1; i <= 5; i++) cane.Add(V(.17f + .1f * (1 - Mathf.Cos(i * .62f)), 1.3f + .12f * Mathf.Sin(i * .62f) + .02f, -.46f));
            var stick = Clay.Rope(Matrix4x4.identity, Fine(cane, 3), new[] { .045f }, 7, new[] { white, "ef3340" }, 2);

            // ---- a present: green paper, gold ribbon, and a fuse that burns where the bow is
            var gift = Clay
                .Block(At(0, -.03f, 0), V(.37f, .3f, .37f), .012f, "2aa35c", "1f8a4c").Block(At(0, .145f, 0), V(.41f, .1f, .41f), .012f, "35bd6d", "27a05a")
                .Block(At(0, -.02f, 0), V(.08f, .33f, .385f), .004f, gold, gold).Block(At(0, -.02f, 0, 0, 90), V(.08f, .33f, .385f), .004f, gold, gold)
                .Block(At(0, .147f, 0), V(.085f, .11f, .425f), .004f, gold, gold).Block(At(0, .147f, 0, 0, 90), V(.085f, .11f, .425f), .004f, gold, gold);
            foreach (int s in new[] { -1, 1 })
                gift.Ball(At(s * .085f, .245f, 0, 0, s * 25, s * 24), V(.09f, .05f, .055f), gold, 8, 5).Ball(At(s * .03f, .24f, s * .085f, 0, s * 70, s * 20), V(.075f, .042f, .05f), "f0a818", 8, 5);
            gift.Ball(0, .245f, 0, .042f, "fff0a8", 7, 4);
            var present = gift.Save(MeshPath("Santa_Present"));
            var paper = Clay.Plate(Matrix4x4.identity, new[] { -.4f, -.3f, .34f, -.38f, .42f, .26f, -.1f, .42f }, .06f, .01f, "35bd6d", "1f8a4c").Save(MeshPath("Santa_Paper"));
            var ribbon = Clay.Plate(Matrix4x4.identity, new[] { -.55f, -.12f, .5f, -.16f, .55f, .12f, -.5f, .14f }, .06f, .01f, gold, "d98e12").Save(MeshPath("Santa_Ribbon"));
            var candy = Clay.Rope(Matrix4x4.identity, new[] { V(0, -.5f, 0), V(0, -.25f, 0), V(0, 0, 0), V(0, .25f, 0), V(.12f, .42f, 0), V(.3f, .4f, 0), V(.36f, .22f, 0) }, new[] { .085f }, 6, new[] { white, "ef3340" }).Save(MeshPath("Santa_Candy"));
            var trail = SkinTrail("Santa", .5f, 3f, 1, "5a0a16", "ef3340", "fbf8f2", "ffffff", "ef3340");
            var impact = MeshImpact("Santa", "fff6d8", "ff5360", "ffffff", .95f, new[] { paper, ribbon, candy }, .36f);

            return new HeroSkin
            {
                id = "bombo_santa", hero = "Bombo", displayName = "Santa", tier = SkinTier.Deluxe, color = Rgb("1f9e63"),
                note = "Everyone gets a present. Don't shake it.",
                lookParts = new[] { "MainBody05", "Eye12" },
                body = Tinted("Santa_Body", "Azure Body", "e4331f", .93f, "ffc9b8"),
                extras = new Outfit("Santa").Cloth("Coat", coat).On("head", "Beard", beard).On("head", "Hat", hat).On("spine_02", "Cane", stick).Done(),
                held = SkinPrefab("Santa_Held", root => { Solid(root, "Present", present, Props()); Spark(root, V(0, .3f, 0)); }),
                hold = HoldStyle.Crate,
                shot = SkinShot(ChampDir + "/Projectile_Bomb.prefab", "Santa_Shot", (p, spin) =>
                {
                    Solid(spin, "Present", present, Props(), default, default, 1.4f);
                    Fuse(spin, V(0, .42f, 0), 1.4f);
                    p.impactVfx = impact;
                    Trails(p, trail, 1.15f);
                }),
            };
        }

        static void Spark(Transform root, Vector3 at)
        {
            var fuse = (GameObject)PrefabUtility.InstantiatePrefab(Load<GameObject>(DesignPath + "Fuse.prefab"), root);
            fuse.transform.localPosition = at;
        }

        /// <summary>More points on a path, for stripes that are shorter than its steps.</summary>
        static Vector3[] Fine(List<Vector3> path, int times)
        {
            var o = new List<Vector3>();
            for (int i = 0; i + 1 < path.Count; i++) for (int k = 0; k < times; k++) o.Add(Vector3.Lerp(path[i], path[i + 1], k / (float)times));
            o.Add(path[path.Count - 1]);
            return o.ToArray();
        }

        // ================================================================ Frost: SNOWMAN

        static HeroSkin SnowmanFrost()
        {
            const string coal = "20223a", red = "e8344a", white = "f7fbff";
            var body = new SkinClay.Body("MainBody01");
            var face = Clay.Turn(At(0, 1.37f, .19f, 90), 8, new[] { "ff8418", "ff9a2e", "ff8418" }, new[] { .062f, 0, .05f, .1f, .032f, .21f, 0, .36f });
            for (int i = -2; i <= 2; i++)
            {
                float a = i * 19 * Mathf.Deg2Rad;
                face.Ball(Mathf.Sin(a) * .252f, 1.26f + .014f * i * i, Mathf.Cos(a) * .252f, .021f, coal, 6, 4);
            }
            foreach (int s in new[] { -1, 1 }) face.Ball(At(s * .175f, 1.33f, .175f, 0, s * 42), V(.045f, .032f, .02f), "ff9ebc", 8, 4);

            var hat = Clay.Turn(At(.015f, 1.5f, -.01f, -8, 0, -7), 16, new[] { coal, coal, "2c2f4c", red, red, coal, "2c2f4c" },
                new[] { 0, 0, .35f, .0f, .35f, .035f, .235f, .04f, .235f, .11f, .228f, .112f, .245f, .37f, 0, .37f })
                .Ball(At(.2f, 1.6f, .13f, 0, 55, 20), V(.05f, .022f, .012f), "4cc45a", 6, 4).Ball(At(.235f, 1.61f, .06f, 0, 75, -30), V(.05f, .022f, .012f), "37a848", 6, 4)
                .Ball(.232f, 1.585f, .1f, .024f, "ff5a6e", 6, 4);

            string Stripe(int i, int k) => k == 0 ? white : k % 2 == 0 ? red : white;
            var scarf = SkinClay.Cloth(body)
                .Patch(2, 7, .06f, (u, v) => new Vector2(Mix(.07f, .2f, u) + .03f * (1 - v), Mix(.6f, 1.12f, v)), Stripe, front: true)
                .Patch(2, 8, .06f, (u, v) => new Vector2(Mix(158, 184, u) - 8 * (1 - v), Mix(.52f, 1.12f, v)), Stripe);
            // once around the neck; the two ends hang from it
            var wrap = Clay.Rope(At(0, 1.13f, -.005f, 3), Rim(.27f, 16), new[] { .06f }, 6, new[] { red, white }, 1, true);
            foreach (float h in new[] { .96f, .78f, .6f }) scarf.Sew(-.02f, h, .022f, (c, at) => c.Ball(at, V(.046f, .046f, .032f), coal, 8, 4));

            var ball = Clay.Ball(0, 0, 0, .27f, white, 10, 7).Ball(.13f, .12f, .1f, .14f, white, 8, 5).Ball(-.14f, .05f, .13f, .13f, "e3f0ff", 8, 5)
                .Ball(.05f, -.13f, .15f, .13f, white, 8, 5).Ball(-.09f, .14f, -.12f, .13f, "e3f0ff", 8, 5).Ball(.12f, -.08f, -.14f, .13f, white, 8, 5).Save(MeshPath("Snowman_Ball"));
            var clump = Clay.Ball(0, 0, 0, .42f, white, 7, 4).Ball(.25f, .15f, 0, .25f, "dcebff", 6, 4).Save(MeshPath("Snowman_Clump"));
            var trail = SkinTrail("Snow", .9f, 2.2f, .2f, "2a5fa8", "8fc4ff", "dff0ff", "ffffff", "ffffff");
            var impact = MeshImpact("Snow", "ffffff", "bfe2ff", "ffffff", .95f, new[] { clump }, .34f);

            return new HeroSkin
            {
                id = "frost_snowman", hero = "Frost", displayName = "Snowman", tier = SkinTier.Deluxe, color = Rgb("3f8dff"),
                note = "Rolled this morning. Melts never.",
                lookParts = new[] { "MainBody01", "Eye01" },
                body = Tinted("Snowman_Body", "Azure Body", "f2f7ff", .96f, "a8dcff"),
                extras = new Outfit("Snowman").On("head", "Face", face).On("head", "Hat", hat).Cloth("Scarf Ends", scarf).On("neck_01", "Wrap", wrap)
                    .Add(Rising("Flakes", ToonSprite("snowflake"), "ffffff", "bfe6ff", .16f, 5, .5f, .7f, 1)).Done(),
                held = SkinPrefab("Snowman_Held", root => Solid(root, "Ball", ball, Props(), V(0, -.08f, 0), default, .8f)),
                hold = HoldStyle.Hover,
                shot = SkinShot(ChampDir + "/Projectile_Frostball.prefab", "Snowman_Shot", (p, spin) =>
                {
                    Solid(spin, "Ball", ball, Props(), default, default, 1.3f);
                    p.spinSpeed = 420;
                    p.impactVfx = impact;
                    Trails(p, trail);
                    Sparks(p, null, "ffffff", "cfe8ff");
                }),
            };
        }

        // ================================================================ Blaze: MAGMA

        static HeroSkin MagmaBlaze()
        {
            Material Rock(string name, float rest, float hull, float cells, float heat, float width = .034f)
            {
                var mat = Asset(SkinDir + name + ".mat", "HitMaster/Magma");
                mat.SetFloat("_Rest", rest);
                mat.SetFloat("_SmoothHull", hull);
                mat.SetFloat("_Cells", cells);
                mat.SetFloat("_Heat", heat);
                mat.SetFloat("_Width", width);
                mat.SetVector("_Core", Vector4.zero);
                return Keep(mat);
            }
            var skin = Rock("Magma_Body", 1, 1, 4.4f, .4f);
            skin.SetVector("_Core", new Vector4(0, .74f, .17f, 0));      // it glows through the belly
            Keep(skin);
            var horn = Rock("Magma_Horns", 0, 0, 6, .52f, .02f);
            var shard = Rock("Magma_Shards", 0, 1, 5, .5f, .026f);
            var hot = Rock("Magma_Meteor", 0, 1, 6.5f, .62f, .026f);

            // ---- rocks grow out of his back and shoulders
            var ridge = Clay;
            void Spike(float x, float y, float z, float pitch, float roll, float r, float h) =>
                ridge.Turn(At(x, y, z, pitch, 0, roll), 5, new[] { "3a2530", "2a1a24", "1c1018" }, new[] { 0, -.06f, r, 0, r * .72f, h * .5f, 0, h });
            Spike(0, 1.02f, -.3f, -52, 0, .11f, .36f);
            Spike(0, .82f, -.4f, -68, 0, .13f, .34f);
            Spike(0, .6f, -.4f, -88, 0, .1f, .24f);
            foreach (int s in new[] { -1, 1 })
            {
                Spike(s * .2f, .95f, -.3f, -50, s * -26, .085f, .28f);
                Spike(s * .33f, 1.03f, -.06f, -14, s * -38, .1f, .3f);
            }

            var lump = Clay;
            lump.Ball(0, 0, 0, .23f, "3a2530", 8, 6).Ball(.1f, .09f, .07f, .13f, "3a2530", 6, 4).Ball(-.11f, -.04f, .09f, .13f, "3a2530", 6, 4).Ball(.02f, .02f, -.13f, .14f, "3a2530", 6, 4).Ball(-.02f, .13f, -.03f, .12f, "3a2530", 6, 4);
            var meteor = lump.Save(MeshPath("Magma_Meteor"), true);
            var stone = Clay.Turn(Matrix4x4.identity, 5, new[] { "4a3038", "2a1a24", "ff7a1a" }, new[] { 0, -.4f, .36f, -.12f, .28f, .24f, 0, .42f }).Save(MeshPath("Magma_Stone"));
            var glow = Clay.Ball(0, 0, 0, .34f, "ffb52e", 6, 4).Save(MeshPath("Magma_Glow"));
            var trail = SkinTrail("Magma", 1.3f, 3.6f, 0, "1a060a", "7a1408", "ff4a0a", "ffb52e", "fff3b0");
            var impact = MeshImpact("Magma", "fff0b0", "ff5a14", "3a1a22", 1.05f, new[] { stone, glow, stone }, .34f);

            return new HeroSkin
            {
                id = "blaze_magma", hero = "Blaze", displayName = "Magma", tier = SkinTier.Ultra, color = Rgb("ff4a1a"),
                note = "Cold rock outside. Inside it never stops flowing.",
                lookParts = new[] { "MainBody06", "Eye05", "Mouth02", "Horn10", "Horn11" },
                body = skin, horns = horn, meshes = new[] { Placed("MainBody06", "Magma") },
                detail = Tinted("Magma_Detail", "Azure Details", "ff8a1e", .5f, "fff0a0"),
                extras = new Outfit("Magma").On("spine_03", "Ridge", ridge, shard, true)
                    .Add(Rising("Embers", ToonSprite("sparkle2"), "ffd24a", "ff5a14", .17f, 9, 1.5f, .55f, 1)).Done(),
                held = SkinPrefab("Magma_Held", root =>
                {
                    // the flames of the flying shot, with their front turned down: so they rise from the stone, whatever the camera looks from
                    Orb(root, "Fire", 0, null, 1.55f, 1.75f);
                    var fire = root.Find("Orb");
                    fire.localPosition = V(0, -.05f, 0);
                    fire.localRotation = Quaternion.Euler(90, 0, 0);
                    fire.localScale = Vector3.one * .86f;
                    Cinders(PalmLayer(root, "candle", Rgb("ff730f"), .17f, .55f, 7, .15f, .95f));
                    Solid(root, "Meteor", meteor, hot, V(0, -.05f, 0), V(0, 0, 30), .8f);
                }),
                hold = HoldStyle.Hover,
                shot = SkinShot(ChampDir + "/Projectile_Fireball.prefab", "Magma_Shot", (p, spin) =>
                {
                    Orb(spin, "Fire", 0, null, 1.55f, 1.75f);
                    var rock = Solid(spin, "Meteor", meteor, hot, default, default, 1.32f);
                    rock.AddComponent<SkinSpin>();
                    p.impactVfx = impact;
                    Trails(p, trail);
                    Sparks(p, null, "ffd24a", "ff4a0a");
                }),
            };
        }

        // ================================================================ Prism: GLITCH

        static HeroSkin GlitchPrism()
        {
            Material Screen(string name, float fill, float lines, float width)
            {
                var mat = Asset(SkinDir + name + ".mat", "HitMaster/Glitch");
                mat.SetTexture("_BaseMap", Load<Material>(ArtDir + "Azure Body.mat").GetTexture("_BaseMap"));
                mat.SetFloat("_Fill", fill);
                mat.SetFloat("_Lines", lines);
                mat.SetFloat("_Width", width);
                return Keep(mat);
            }
            var skin = Screen("Glitch_Body", .22f, 1, .036f);
            var detail = Screen("Glitch_Detail", .75f, .7f, .014f);

            string[] parts = { "MainBody04", "Bodypart08", "Eye10", "Nose10", "Tail05" };
            var meshes = parts.Select(p => Wired(Load<Mesh>(DesignPath + p + ".asset"), p, "Glitch")).ToArray();

            // ---- his helmet is a stiff part of the head: a wired copy, at the place it has on the model
            var model = Load<GameObject>("Assets/_Project/Prefabs/Fighter_Player.prefab");
            var original = model.GetComponentsInChildren<MeshFilter>(true).First(m => m.name == "Hat19");
            var bones = model.GetComponentsInChildren<SkinnedMeshRenderer>(true).First(r => r.name == "MainBody04");
            int head = System.Array.FindIndex(bones.bones, b => b && b.name == "head");
            var toHero = Matrix4x4.Rotate(Quaternion.Euler(-90, 0, 0)) * bones.sharedMesh.bindposes[head].inverse * bones.bones[head].worldToLocalMatrix * original.transform.localToWorldMatrix;
            var hat = Object.Instantiate(original.sharedMesh);
            hat.vertices = hat.vertices.Select(v => toHero.MultiplyPoint3x4(v)).ToArray();
            hat.RecalculateNormals();
            HeroDesign.WeldNormals(hat);
            var helmet = Solid(null, "Helmet", Wired(hat, "Helmet", "Glitch"), detail);
            Object.DestroyImmediate(hat);

            Material Ball(string name, string source)
            {
                var mat = Asset(SkinDir + name + ".mat", "HitMaster/Hand Spell");
                mat.CopyPropertiesFromMaterial(Load<Material>(LeaguePath + source + ".mat"));
                string[] names = { "_Ink", "_Deep", "_Main", "_Bright", "_Hot" }, hex = { "060318", "2a12a0", "12cfff", "ff4fd8", "ffffff" };
                for (int i = 0; i < names.Length; i++) mat.SetColor(names[i], Rgb(hex[i]));
                mat.SetFloat("_Speed", 1.2f);
                return Keep(mat);
            }
            var pixel = LeagueMaterial("Pixel", null);
            AssetDatabase.SaveAssetIfDirty(pixel);
            var trail = SkinTrail("Glitch", 1.6f, 4f, .9f, "060318", "1a3cff", "12cfff", "ff7ae4", "ffffff");
            var impact = BuildImpact("Glitch", "sparkle2", 1, "e8ffff", "12cfff", "ff4fd8", .95f);
            var small = BuildImpact("GlitchShard", "sparkle2", 1, "e8ffff", "ff4fd8", "12cfff", .7f);
            foreach (var fx in new[] { impact, small })
                using (var scope = new PrefabUtility.EditPrefabContentsScope(AssetDatabase.GetAssetPath(fx)))
                {
                    var bits = scope.prefabContentsRoot.transform.Find("Bits");
                    bits.GetComponent<ParticleSystemRenderer>().sharedMaterial = pixel;
                    var m = bits.GetComponent<ParticleSystem>().main;
                    m.startSize = new ParticleSystem.MinMaxCurve(m.startSize.constantMin * .5f, m.startSize.constantMax * .5f);
                    m.startRotation = 0;
                    m.startColor = new ParticleSystem.MinMaxGradient(Rgb("12cfff"), Rgb("ff4fd8"));
                }
            var shotBall = Ball("Glitch_Shot", "Shot_Splitter");
            Projectile Shot(string of, string name, GameObject hit, float size) => SkinShot(ChampDir + "/" + of + ".prefab", name, (p, spin) =>
            {
                Orb(spin, "Splitter", 2, "sparkle2", size, 1);
                spin.Find("Orb").GetComponent<MeshRenderer>().sharedMaterial = shotBall;
                p.impactVfx = hit;
                Trails(p, trail);
                Sparks(p, null, "12cfff", "ff4fd8", .5f);
                p.sparkles.GetComponent<ParticleSystemRenderer>().sharedMaterial = pixel;
            });
            var held = Ball("Glitch_Orb", "Orb_Splitter");

            return new HeroSkin
            {
                id = "prism_glitch", hero = "Prism", displayName = "Glitch", tier = SkinTier.Ultra, color = Rgb("6a2bff"),
                note = "ERROR 404: hero not found. Something else came instead.",
                lookParts = parts, body = skin, detail = detail, horns = detail, meshes = meshes,
                extras = new Outfit("Glitch").Add(helmet, "head").Add(Rising("Pixels", pixel, "12cfff", "ff4fd8", .085f, 9, 1.2f)).Done(),
                held = SkinPrefab("Glitch_Held", root =>
                {
                    SpellOrb(root, "Splitter", 2, "sparkle2", .74f, 0);
                    root.Find("Orb").GetComponent<MeshRenderer>().sharedMaterial = held;
                    var bits = PalmLayer(root, "sparkle2", Rgb("ff7ae4"), .09f, .6f, 10, .32f, .35f);
                    bits.GetComponent<ParticleSystemRenderer>().sharedMaterial = pixel;
                }),
                hold = HoldStyle.Hover,
                shot = Shot("Projectile_Bolt", "Glitch_Bolt", impact, 1.02f), shards = Shot("Projectile_Shard", "Glitch_Shard", small, .74f),
            };
        }
    }
}
