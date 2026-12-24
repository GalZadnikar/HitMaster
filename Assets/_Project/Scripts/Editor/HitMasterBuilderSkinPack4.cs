using UnityEngine;

namespace DawnOfPlay.HitMaster.EditorTools
{
    // The skins that take their colours from the second palette. The first one is full: 256 colours (see BuildSkins).
    //   Wizard - Volt after he gave up on science: a crooked hat with stars, wide sleeves, bottles on the belt, and an open book that
    //            floats behind him (Tools/HeroSculpt/wizard.py). He holds a root with a crystal in its claws. His magic is pink,
    //            because the sea is turquoise and ice is blue.
    public static partial class HitMasterBuilder
    {
        /// <summary>New skins go here, at the end.</summary>
        static HeroSkin[] SkinList2() => new[]
        {
            WizardVolt(),
        };

        // ================================================================ Volt: WIZARD

        static readonly string[] WizardLight = { "4a0636", "e0218f", "ff6fc4", "ffd3ee", "ffffff" };

        static HeroSkin WizardVolt()
        {
            var looks = new HeroSculpt("Wizard");
            var beam = Lightning(SkinDir + "Wizard_Beam.mat", WizardLight, .4f, 20f);
            var spark = Lightning(SkinDir + "Wizard_Spark.mat", WizardLight, .7f, 24f);

            // ---- the book: its halves move a little, like a bird that glides (the same numbers as in wizard.py)
            const float tilt = 44 * Mathf.Deg2Rad;
            Vector3 up = V(0, Mathf.Cos(tilt), Mathf.Sin(tilt)), away = V(0, Mathf.Sin(tilt), -Mathf.Cos(tilt));
            Vector3 Over(float x, float y, float z) => looks["PageL"].hinge + V(x, 0, 0) + up * y + away * z;
            var book = new GameObject("Book");
            var glide = book.AddComponent<HeroWings>();
            glide.hinge = up;
            glide.beatsPerSecond = .4f;
            glide.open = 0f;
            glide.sweep = 6f;
            foreach (string side in new[] { "PageL", "PageR" })
                Solid(book.transform, side, looks[side].Save(MeshPath("Wizard_" + side)), Props(), looks[side].hinge).GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            // sparks jump from page to page and out of the book
            var sparks = new GameObject("Sparks");
            var read = Arcs(sparks.transform, "Pages", spark, .07f, .09f, .5f, Over(.155f, .03f, .11f), Over(-.165f, -.02f, .11f),
                Over(.155f, .03f, .11f), Over(.24f, .12f, .36f), Over(-.165f, -.02f, .11f), Over(-.1f, .05f, .38f));
            read.every = .08f;

            // ---- the wand leans away from his hat. The beam comes out of the crystal
            var wand = new HeroSculpt("WizardProps")["Wizard_Wand"].Save(MeshPath("Wizard_Wand"));
            var lean = Quaternion.Euler(0, 0, 14);
            Vector3 Claw(int i) => lean * V(.1f * Mathf.Cos((105 + 120 * i) * Mathf.Deg2Rad), .52f, .1f * Mathf.Sin((105 + 120 * i) * Mathf.Deg2Rad));

            // ---- who is hit sees stars
            var gold = Clay.Plate(Matrix4x4.identity, Star(5, .5f, .23f), .18f, .05f, "ffd84a", "ffb92e").Save(MeshPath("Wizard_StarGold"));
            var pink = Clay.Plate(Matrix4x4.identity, Star(5, .5f, .23f), .18f, .05f, "ff9fdc", "ff4fb4").Save(MeshPath("Wizard_StarPink"));
            var impact = MeshImpact("Wizard", "ffffff", "ff6fc4", "c79bff", 1.05f, new[] { gold, pink }, .32f);
            var strike = SkyStrike("WizardThunder", "WizardStrike", beam, "ffffff", "ff6fc4", "e0218f");
            var orb = Asset(SkinDir + "Wizard_Orb.mat", "HitMaster/Hand Spell");
            orb.CopyPropertiesFromMaterial(Load<Material>(LeaguePath + "Orb_Beam.mat"));
            string[] names = { "_Ink", "_Deep", "_Main", "_Bright", "_Hot" };
            for (int i = 0; i < names.Length; i++) orb.SetColor(names[i], Rgb(WizardLight[i]));
            Keep(orb);

            return new HeroSkin
            {
                id = "volt_wizard", hero = "Volt", displayName = "Wizard", tier = SkinTier.Deluxe, color = Rgb("27c79a"),     // green, so his robe stands out
                note = "Science threw him out. Magic didn't ask why.",
                lookParts = new[] { looks.part },
                body = NewBodies(), meshes = new[] { looks.Body(SkinDir + "Wizard") },
                extras = new Outfit("Wizard").Wear(looks, "PageL", "PageR").Add(book, "spine_03").Add(sparks, "spine_03")
                    .Add(Rising("Glitter", ToonSprite("sparkle2"), "ffe48a", "ff9fdc", .2f, 5, 1.1f, .5f, 1)).Done(),
                held = SkinPrefab("Wizard_Held", root =>
                {
                    Solid(root, "Wand", wand, Props(), default, lean.eulerAngles);
                    var top = lean * V(0, .7f, 0);
                    var arcs = Arcs(root, "Sparks", spark, .06f, .055f, .8f, top, Claw(0), top, Claw(1), top, Claw(2), top, top + V(.09f, .2f, .05f), top, top + V(-.12f, .17f, -.04f));
                    var glitter = PalmLayer(root, "sparkle2", Rgb("ffe48a"), .17f, .6f, 7, .2f, .2f, 2.4f);
                    glitter.transform.localPosition = lean * V(0, .5f, 0);
                    var tool = root.gameObject.AddComponent<HeldTool>();
                    tool.live = new[] { arcs.gameObject, glitter.gameObject };
                    tool.arcs = new[] { arcs };
                    tool.muzzle = top;
                }),
                hold = HoldStyle.Handle,
                shot = SkinShot(ChampDir + "/Projectile_Beam.prefab", "Wizard_Shot", (p, spin) =>
                {
                    foreach (var line in p.beams) line.sharedMaterial = beam;
                    p.impactVfx = impact;
                    Sparks(p, null, "ffe48a", "ff9fdc");
                }),
                ulti = SkinShotKeeping(PowerDir + "Projectile_Thunder.prefab", "Wizard_Thunder", p =>
                {
                    foreach (var r in p.spinVisual.GetComponentsInChildren<MeshRenderer>(true))
                        if (r.sharedMaterial != null && r.sharedMaterial.shader.name == "HitMaster/Hand Spell") r.sharedMaterial = orb;
                    p.landVfx = strike;
                    if (p.trail) p.trail.sharedMaterial = SkinTrail("Wizard", .8f, 3.4f, .4f, WizardLight);
                }),
            };
        }
    }
}
