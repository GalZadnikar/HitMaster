using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace DawnOfPlay.HitMaster.EditorTools
{
    // Chopper: BOSS. A paper mask with the photo of the boss on an elastic band, his plaid shirt, and a suitcase full of money.
    // Another face: replace Art/Skins/Boss_Face.png (1024 x 512: the photo on white paper, and the back of the mask),
    // change MaskEdge if the outline is another one, then HitMaster > Skins > Build hero skins and Photograph skins.
    public static partial class HitMasterBuilder
    {
        const string FacePath = SkinDir + "Boss_Face.png";
        const string Note = "74d35a", NoteDark = "2f8f3e", NoteLight = "eefcc8";

        /// <summary>Where the paper is cut, in the picture (x, y from the lower left, 0..1), against the clock.</summary>
        static readonly float[] MaskEdge =
        {
            .483f, .992f, .389f, .986f, .297f, .971f, .213f, .945f, .141f, .906f, .085f, .859f, .044f, .805f, .020f, .748f, .012f, .689f, .015f, .629f, .024f, .570f,
            .034f, .511f, .040f, .452f, .040f, .392f, .045f, .333f, .064f, .275f, .098f, .219f, .143f, .167f, .196f, .118f, .260f, .074f, .335f, .038f, .421f, .014f,
            .515f, .008f, .606f, .023f, .685f, .055f, .749f, .098f, .798f, .149f, .834f, .204f, .862f, .261f, .882f, .319f, .896f, .378f, .905f, .437f, .914f, .496f,
            .932f, .554f, .957f, .612f, .978f, .670f, .988f, .729f, .982f, .788f, .957f, .845f, .909f, .896f, .842f, .938f, .761f, .968f, .671f, .985f, .577f, .992f,
        };

        static HeroSkin BossChopper()
        {
            const string cream = "f1dfb4", check = "cddcec", blue = "2f6f98", red = "d6455c", both = "4a3a6e";
            var body = new SkinClay.Body("MainBody02");

            // ---- the mask leans back a little, so the camera above sees the face
            const float tall = .74f;
            var hang = At(0, 1.485f, .345f, -11);
            var mask = PaperMask(hang, tall * .63f, tall, .075f);
            var face = Solid(null, "Mask", mask, MaskPaper());
            var strap = Clay;
            var ends = new[] { hang.MultiplyPoint3x4(V(.212f, .03f, -.075f)), hang.MultiplyPoint3x4(V(-.212f, .03f, -.075f)) };
            strap.Rope(Matrix4x4.identity, new[] { ends[0], V(.256f, 1.475f, .1f), V(.246f, 1.46f, -.06f), V(.17f, 1.445f, -.185f), V(0, 1.44f, -.246f),
                V(-.17f, 1.445f, -.185f), V(-.246f, 1.46f, -.06f), V(-.256f, 1.475f, .1f), ends[1] }, new[] { .0145f }, 5, new[] { "2a2440" });
            foreach (var end in ends) strap.Ball(At(end.x, end.y, end.z), Vector3.one * .024f, "ffcc2e", 7, 4);

            // ---- an open plaid shirt over a white tee
            var shirt = SkinClay.Cloth(body)
                .Patch(12, 9, .02f, (u, v) => new Vector2((u * 2 - 1) * 44, Mix(.4f, 1.1f, v)), (i, k) => cream)
                .Patch(44, 12, .045f, (u, v) => new Vector2(Mix(31, 329, u), Mix(Mix(.44f, .385f, Mathf.Sin(u * Mathf.PI)), 1.1f, v)),
                    (i, k) => i % 3 == 1 ? k % 3 == 1 ? both : blue : k % 3 == 1 ? red : check);
            for (int i = 0; i < 4; i++) shirt.SewRound(34.5f, .56f + i * .14f, .05f, (c, at) => c.Plate(at, SkinClay.Circle(8, .021f, .021f), .02f, .004f, "8c8498"));
            // cash in the chest pocket, and in both back pockets, where you see it all match long
            shirt.SewRound(-46, .9f, .055f, (c, at) =>
            {
                Bill(c, at * At(-.03f, .1f, .0f, 0, 0, 78), .2f, 0);
                Bill(c, at * At(.035f, .09f, .012f, 0, 0, 101), .2f, 0);
                c.Block(at * At(0, 0, .008f), V(.17f, .14f, .045f), .01f, blue, both);
            });
            foreach (int s in new[] { -1, 1 })
                shirt.SewRound(180 + s * 31, .56f, .06f, (c, at) =>
                {
                    for (int i = -1; i <= 1; i++) Bill(c, at * At(i * .06f, .15f - .02f * Mathf.Abs(i), .006f * i, 0, 0, 90 - i * 17), .34f, 0);
                    c.Block(at * At(0, -.02f, .01f), V(.24f, .17f, .07f), .014f, "3d5f86", "2b4566");
                });

            // ---- the suitcase and what flies out of it
            var open = Suitcase(138).Save(MeshPath("Boss_CaseOpen"));
            var shown = Suitcase(108).Save(MeshPath("Boss_CaseShown"));
            var bill = Bill(Clay, Matrix4x4.identity, 1, 24).Save(MeshPath("Boss_Bill"));
            var curled = Bill(Clay, Matrix4x4.identity, 1, -38).Save(MeshPath("Boss_BillCurled"));
            var coin = Clay.Plate(Matrix4x4.identity, SkinClay.Circle(10, .3f, .3f), .1f, .03f, "ffcc2e", "d98e12").Plate(Matrix4x4.identity, SkinClay.Circle(4, .13f, .13f), .13f, .01f, "fff3b0").Save(MeshPath("Boss_Coin"));
            var stack = Bundle(Clay, At(0, 0, 0, 60, 30), .75f, .5f, .32f).Save(MeshPath("Boss_Stack"));

            var trail = SkinTrail("Boss", .7f, 2.6f, .8f, "0f3d1c", "23893a", "5fce4b", "c9f59a", "fffbe0");
            var impact = MeshImpact("Boss", "f3ffd6", "7be05a", "ecffd8", 1.05f, new[] { bill, coin, curled, stack }, .58f);
            // whoever is hit has two notes on his face
            var mess = Clay;
            Bill(mess, At(-.03f, 1.43f, .285f, -4, -6, 21), .46f, 30);
            Bill(mess, At(.05f, 1.33f, .3f, 0, 8, -33), .4f, 32);
            var splat = Splat("Boss_Splat", mess);

            Projectile Shot(string of, string name) => SkinShot(of, name, (p, spin) =>
            {
                Solid(spin, "Case", open, Props(), V(0, -.06f, .06f), default, .86f);
                p.spinSpeed = 560;
                p.impactVfx = impact;
                p.faceSplat = splat;
                Trails(p, trail, 1.1f);
                Flutter(p, .52f, bill, curled);
            });

            return new HeroSkin
            {
                id = "chopper_boss", hero = "Chopper", displayName = "Boss", tier = SkinTier.Funny, color = Rgb("35b34a"),
                note = "100% human. Pays in cash, right in the face.",
                lookParts = new[] { "MainBody02", "Ear02", "Tail03" },
                extras = new Outfit("Boss").Add(face, "head").On("head", "Strap", strap).Cloth("Shirt", shirt).Done(),
                held = SkinPrefab("Boss_Held", root => Solid(root, "Case", shown, Props(), V(0, .045f, .02f), V(10, 0, 0), .66f)),
                hold = HoldStyle.Cup,
                shot = Shot(ThrowA, "Boss_Case_Azure"), shotEnemy = Shot(ThrowB, "Boss_Case_Flare"),
            };
        }

        // ---------------------------------------------------------------- the mask

        static Material MaskPaper()
        {
            var importer = AssetImporter.GetAtPath(FacePath) as TextureImporter;
            if (importer != null && (importer.maxTextureSize != 1024 || importer.wrapMode != TextureWrapMode.Clamp || importer.anisoLevel != 4))
            {
                importer.maxTextureSize = 1024;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.anisoLevel = 4;
                importer.mipmapEnabled = true;
                importer.textureCompression = TextureImporterCompression.CompressedHQ;
                importer.SaveAndReimport();
            }
            var mat = Asset(SkinDir + "Boss_Mask.mat", "HitMaster/League");
            mat.CopyPropertiesFromMaterial(Props());
            mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(FacePath));
            return Keep(mat);
        }

        /// <summary>A bent sheet of paper, cut along MaskEdge: the photo in front, cardboard behind.</summary>
        static Mesh PaperMask(Matrix4x4 at, float wide, float tall, float bend)
        {
            var points = new List<Vector3>();
            var uv = new List<Vector2>();
            var tris = new List<int>();
            int n = MaskEdge.Length / 2;
            float[] rings = { .3f, .6f, .82f, 1 };
            var middle = new Vector2(.5f, .5f);
            Vector2 Uv(int i, float t) => Vector2.Lerp(middle, new Vector2(MaskEdge[i % n * 2], MaskEdge[i % n * 2 + 1]), t);
            // his right is on the left for whoever looks at him, so the photo is not mirrored
            Vector3 Place(Vector2 p, float back)
            {
                float x = (.5f - p.x) * 2, y = (p.y - .5f) * 2;
                return at.MultiplyPoint3x4(V(x * wide * .5f, y * tall * .5f, -bend * x * x - back));
            }
            void Tri(int a, int b, int c, Vector3 look)
            {
                if (Vector3.Dot(Vector3.Cross(points[b] - points[a], points[c] - points[a]), look) < 0) (b, c) = (c, b);
                tris.AddRange(new[] { a, b, c });
            }
            int Put(Vector3 p, Vector2 t) { points.Add(p); uv.Add(t); return points.Count - 1; }
            const float thick = .014f;
            foreach (bool front in new[] { true, false })
            {
                var look = at.MultiplyVector(front ? Vector3.forward : Vector3.back);
                float back = front ? 0 : thick;
                // the right half of the picture is the back
                Vector2 Print(Vector2 p) => front ? new Vector2(p.x * .5f, p.y) : new Vector2(1 - p.x * .5f, p.y);
                int mid = Put(Place(middle, back), Print(middle)), first = points.Count;
                foreach (float t in rings) for (int i = 0; i < n; i++) Put(Place(Uv(i, t), back), Print(Uv(i, t)));
                for (int i = 0; i < n; i++)
                {
                    int next = (i + 1) % n;
                    Tri(mid, first + i, first + next, look);
                    for (int r = 0; r + 1 < rings.Length; r++)
                    {
                        int a = first + r * n + i, b = first + r * n + next, c = a + n, d = b + n;
                        Tri(a, c, d, look);
                        Tri(a, d, b, look);
                    }
                }
            }
            // the cut edge
            var white = new Vector2(.01f, .02f);
            for (int i = 0; i < n; i++)
            {
                Vector2 p = Uv(i, 1), q = Uv(i + 1, 1);
                int a = Put(Place(p, 0), white), b = Put(Place(q, 0), white), c = Put(Place(q, thick), white), d = Put(Place(p, thick), white);
                var look = (points[a] + points[b]) * .5f - Place(middle, 0);
                Tri(a, b, c, look);
                Tri(a, c, d, look);
            }
            var mesh = new Mesh { name = "Boss_Mask", vertices = points.ToArray(), uv = uv.ToArray(), triangles = tris.ToArray() };
            mesh.RecalculateNormals();
            HeroDesign.WeldNormals(mesh);
            mesh.RecalculateBounds();
            return SkinClay.Keep(mesh, MeshPath("Boss_Mask"));
        }

        // ---------------------------------------------------------------- money

        /// <summary>A banknote that looks along Z, 'length' wide. Its ends bend back.</summary>
        static SkinClay Bill(SkinClay c, Matrix4x4 at, float length, float bend)
        {
            float part = length / 3, high = length * .46f, thick = length * .035f;
            c.Block(at, V(part * 1.04f, high, thick), thick * .3f, Note, NoteDark);
            foreach (int s in new[] { -1, 1 })
                c.Block(at * At(s * part * .5f, 0, 0, 0, s * bend) * At(s * part * .5f, 0, 0), V(part * 1.02f, high, thick), thick * .3f, Note, NoteDark);
            return c.Plate(at, SkinClay.Circle(8, length * .125f, length * .15f), thick * 1.9f, thick * .3f, NoteLight, NoteDark);
        }

        /// <summary>A stack of notes with a paper band, lying flat.</summary>
        static SkinClay Bundle(SkinClay c, Matrix4x4 at, float wide, float deep, float high) => c
            .Block(at * At(0, 0, 0, 90), V(wide, deep, high), high * .1f, Note, "b9e58e")
            .Block(at * At(0, 0, 0, 90), V(wide * .3f, deep * 1.03f, high * 1.08f), high * .06f, "fff6d8", "f0c64a");

        /// <summary>Lies flat with its handle towards +Z; the lid is open by 'open' degrees.</summary>
        static SkinClay Suitcase(float open)
        {
            const string leather = "a85a28", dark = "63300f", gold = "ffcc2e";
            const float w = .9f, d = .62f, h = .19f;
            var c = Clay.Block(At(0, 0, 0, 90), V(w, d, h), .025f, leather, leather).Block(At(0, h * .5f, 0, 90), V(w * .92f, d * .88f, .012f), .003f, "3a1c0c");
            for (int x = -1; x <= 1; x++)
                for (int z = 0; z < 2; z++)
                    Bundle(c, At(x * .268f, h * .5f + .035f, (z - .5f) * .262f, 0, x * z * 5), .245f, .235f, .11f);
            Bundle(c, At(.13f, h * .5f + .135f, .02f, 0, 24), .245f, .22f, .1f);
            Bundle(c, At(-.2f, h * .5f + .13f, -.06f, 0, -17), .245f, .22f, .1f);
            // notes that would not fit
            Bill(c, At(.45f, h * .5f + .03f, .09f, 62, 80), .3f, 22);
            Bill(c, At(-.46f, h * .5f + .03f, -.05f, 58, -96), .3f, 24);
            Bill(c, At(-.17f, h * .5f + .04f, .32f, 58, -12), .28f, 26);

            var lid = At(0, h * .5f, -d * .5f, -open);
            c.Block(lid * At(0, .04f, d * .5f, 90), V(w, d, .08f), .02f, leather, leather).Block(lid * At(0, -.001f, d * .5f, 90), V(w * .9f, d * .86f, .012f), .003f, "f0cf9c", dark);
            Bill(c, lid * At(-.2f, -.02f, d * .5f, 90, 18), .32f, 0);
            Bill(c, lid * At(.18f, -.02f, d * .45f, 90, -24), .32f, 0);
            foreach (int s in new[] { -1, 1 })
            {
                // two belts, the locks and the corners
                c.Block(At(s * .27f, -.002f, 0, 90), V(.07f, d * 1.025f, h * 1.0f), .006f, dark).Block(At(s * .27f, h * .22f, d * .52f), V(.1f, .075f, .03f), .008f, gold, "d98e12");
                c.Block(lid * At(s * .27f, .042f, d * .5f, 90), V(.07f, d * 1.025f, .086f), .006f, dark);
                foreach (int e in new[] { -1, 1 })
                {
                    c.Ball(At(s * (w * .5f - .02f), -.03f, e * (d * .5f - .02f)), V(.045f, .08f, .045f), gold, 7, 4);
                    c.Ball(lid * At(s * (w * .5f - .02f), .045f, d * .5f + e * (d * .5f - .02f)), V(.045f, .045f, .045f), gold, 7, 4);
                }
            }
            c.Rope(At(0, .02f, d * .5f), new[] { V(-.12f, 0, -.01f), V(-.11f, 0, .075f), V(0, 0, .1f), V(.11f, 0, .075f), V(.12f, 0, -.01f) }, new[] { .024f }, 6, new[] { dark });
            return c;
        }

        /// <summary>The sparkles of a shot become small models that tumble out of it and sail down.</summary>
        static void Flutter(Projectile p, float size, params Mesh[] bits)
        {
            if (!p.sparkles) return;
            var ps = p.sparkles;
            var main = ps.main;
            main.startColor = Color.white;
            main.startLifetime = new ParticleSystem.MinMaxCurve(.55f, .95f);   // a shot that is gone keeps its particles for one second
            main.startSize = new ParticleSystem.MinMaxCurve(size * .75f, size * 1.15f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(.5f, 1.7f);
            main.startRotation3D = true;
            main.startRotationX = main.startRotationY = main.startRotationZ = new ParticleSystem.MinMaxCurve(0, 6.28f);
            main.gravityModifier = .22f;
            main.maxParticles = 32;
            var emission = ps.emission;
            emission.rateOverDistance = 3.1f;
            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = .32f;
            var turn = ps.rotationOverLifetime;
            turn.enabled = true;
            turn.separateAxes = true;
            turn.x = turn.y = turn.z = new ParticleSystem.MinMaxCurve(-6, 6);
            SizeOverLife(ps, new Keyframe(0, .3f), new Keyframe(.12f, 1), new Keyframe(.72f, 1), new Keyframe(1, 0));
            var r = ps.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Mesh;
            r.SetMeshes(bits);
            r.enableGPUInstancing = false;
            r.sharedMaterial = PropBits();
            r.alignment = ParticleSystemRenderSpace.World;
        }
    }
}
