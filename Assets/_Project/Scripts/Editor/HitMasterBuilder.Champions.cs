using System.Collections.Generic;
using System.IO;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace DawnOfPlay.HitMaster.EditorTools
{
    /// <summary>
    /// Adds champions, ammo, best-of-three with respawns and the new screens to the OPEN scene without rebuilding it:
    /// it only creates its own objects (and replaces them when run again), so scene art and layout stay as they are.
    /// New buttons and panels are cloned from the ones already in the scene, so they match its style.
    /// Menu: HitMaster > Upgrade Open Scene.
    /// </summary>
    public static partial class HitMasterBuilder
    {
        const string ChampDir = PrefabDir + "/Champions";

        [MenuItem("HitMaster/Upgrade Open Scene (champions, best of 3, result screen)")]
        public static void UpgradeOpenScene()
        {
            if (!UpgradeSceneCore()) return;
            var scene = EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[HitMaster] Scene upgraded: " + scene.path);
        }

        static T Load<T>(string path) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null) Debug.LogWarning("[HitMaster] Missing asset " + path);
            return asset;
        }

        static bool UpgradeSceneCore()
        {
            var match = Object.FindFirstObjectByType<MatchManager>(FindObjectsInactive.Include);
            var lobby = Object.FindFirstObjectByType<LobbyMenu>(FindObjectsInactive.Include);
            var feel = Object.FindFirstObjectByType<GameFeel>(FindObjectsInactive.Include);
            var director = Object.FindFirstObjectByType<ArenaDirector>(FindObjectsInactive.Include);
            if (match == null || lobby == null || feel == null || director == null || match.player == null || match.enemy == null
                || match.hudRoot == null || match.controlsRoot == null || match.playerController == null)
            {
                Debug.LogError("[HitMaster] This scene doesn't look like a HitMaster game scene (MatchManager / LobbyMenu / GameFeel / ArenaDirector missing).");
                return false;
            }
            Fighter player = match.player, enemy = match.enemy;
            var hud = (RectTransform)match.hudRoot.transform;
            Transform canvas = lobby.transform.parent;
            Transform managers = match.transform.parent;
            Transform gameplay = player.transform.parent;

            Directory.CreateDirectory(ChampDir);
            AssetDatabase.Refresh();

            // ---------------------------------------------------------------- shared assets (made by the scene builder)
            var matAdd = Load<Material>(MatDir + "/M_FX_SoftAdd.mat");
            var matAlpha = Load<Material>(MatDir + "/M_FX_SoftAlpha.mat");
            var matRing = Load<Material>(MatDir + "/M_FX_RingAdd.mat");
            var matStar = Load<Material>(MatDir + "/M_FX_StarAdd.mat");
            var matTrail = Load<Material>(MatDir + "/M_FX_TrailAdd.mat");
            var matShadow = Load<Material>(MatDir + "/M_BlobShadow.mat");
            var texRing = Load<Texture2D>(TexDir + "/T_Ring.png");
            var texSoft = Load<Texture2D>(TexDir + "/T_SoftCircle.png");
            var sprCircle = Load<Sprite>(TexDir + "/T_UICircle.png");
            if (matAdd == null || matAlpha == null || matRing == null || matTrail == null || texRing == null || texSoft == null) return false;

            // ---------------------------------------------------------------- new materials / textures
            var fireColor = new Color(1f, 0.45f, 0.1f);
            var boomColor = new Color(0.55f, 0.95f, 0.3f);
            var boltColor = new Color(0.72f, 0.45f, 1f);
            var frostColor = new Color(0.72f, 0.93f, 1f);
            var matFrost = Emissive("M_Champ_Frost", new Color(0.55f, 0.85f, 1f));
            var matFrostCore = Emissive("M_Champ_FrostCore", Color.white);
            var matFrostGlow = Mat("M_FrostGlow", "Universal Render Pipeline/Unlit");
            matFrostGlow.SetTexture("_BaseMap", texSoft);
            matFrostGlow.SetColor("_BaseColor", new Color(0.55f, 0.88f, 1f, 0.7f));
            MakeTransparent(matFrostGlow, false);
            var matFire = Emissive("M_Champ_Fire", fireColor);
            var matFireCore = Emissive("M_Champ_FireCore", new Color(1f, 0.9f, 0.4f));
            var matBoom = Emissive("M_Champ_Boomerang", boomColor);
            var matBolt = Emissive("M_Champ_Bolt", boltColor);
            var matBomb = Mat("M_Champ_Bomb", "Universal Render Pipeline/Lit");
            matBomb.SetColor("_BaseColor", new Color(0.13f, 0.13f, 0.18f));
            matBomb.SetFloat("_Smoothness", 0.65f);
            var matGroundRing = GroundRing();
            var matGroundFill = UnlitTransparent("M_GroundFill", texSoft, new Color(1f, 1f, 1f, 0.22f));
            var matFireGlow = Mat("M_FireGlow", "Universal Render Pipeline/Unlit");
            matFireGlow.SetTexture("_BaseMap", texSoft);
            matFireGlow.SetColor("_BaseColor", new Color(1f, 0.42f, 0.08f, 0.6f));
            MakeTransparent(matFireGlow, true);

            var sprSpecial = ToSprite(SaveTexture("T_IconSpecial", 128, 128, (u, v) =>
            {
                float x = Mathf.Abs(u - 0.5f) * 2f, y = Mathf.Abs(v - 0.5f) * 2f;
                float star = Mathf.Clamp01((1f - (Mathf.Pow(x, 0.62f) + Mathf.Pow(y, 0.62f))) * 9f);
                return White(star);
            }, true, TextureWrapMode.Clamp));

            // arrow pointing up = harder hits
            var sprDamage = ToSprite(SaveTexture("T_IconDamage", 128, 128, (u, v) =>
            {
                float x = Mathf.Abs(u - 0.5f);
                bool head = v > 0.48f && v < 0.94f && x < (0.94f - v) * 0.9f;
                bool stem = v > 0.08f && v <= 0.5f && x < 0.13f;
                return White(head || stem ? 1f : 0f);
            }, true, TextureWrapMode.Clamp));

            // ---------------------------------------------------------------- prefabs
            var vfxExplosion = BuildExplosionVfx(matAdd, matAlpha, matRing);
            var firePatch = BuildGroundPatch("FirePatch", matAdd, matFireGlow, false);
            var frostPatch = BuildGroundPatch("FrostPatch", matAdd, matFrostGlow, true);
            var projFire = BuildFireball(matFire, matFireCore, matShadow, matTrail, matAdd, fireColor, firePatch);
            var projBoomerang = BuildBoomerang(matBoom, matShadow, matTrail, matAdd, boomColor);
            var projBolt = BuildBolt("Projectile_Bolt", ShotKind.Splitter, 1f, matBolt, matShadow, matTrail, matAdd, boltColor, matAlpha);
            var projShard = BuildBolt("Projectile_Shard", ShotKind.Straight, 0.7f, matBolt, matShadow, matTrail, matAdd, boltColor, matAlpha);
            var projFrost = BuildFrostball(matFrost, matFrostCore, matShadow, matTrail, matAdd, frostColor, frostPatch);
            var projBomb = BuildBomb(matBomb, matFireCore, matShadow, matAdd, matGroundRing, matGroundFill, matAlpha);

            // ---------------------------------------------------------------- roster
            DestroyChild(managers, "Champions");
            var roster = new GameObject("Champions").AddComponent<Champions>();
            roster.transform.SetParent(managers, false);
            roster.list = new[]
            {
                new ChampionDef
                {
                    displayName = "Chopper", tagline = "One heavy cleaver at a time", color = new Color(0.4f, 0.82f, 1f),
                    description = "Throws a heavy cleaver in a straight line. Only one in hand at first, but it reloads quickly - make it count.",
                    lookParts = new[] { "MainBody02", "Bodypart02", "Eye08", "Mouth08", "Ear02", "Tail03" },
                    kind = ShotKind.Straight, projectile = player.projectilePrefab, projectileEnemy = enemy.projectilePrefab,
                    health = 100f, moveSpeed = 4.1f,
                    damage = 30f, projectileSpeed = 18f, range = 14.5f, windup = 0.12f, maxAmmo = 1, reloadTime = 1.15f, fireInterval = 0.25f,
                    bonuses = new[] { BonusType.DoubleThrow, BonusType.RapidFire, BonusType.Heal, BonusType.Speed, BonusType.TripleShot, BonusType.Special },
                    specialLabel = "GIANT", specialAnnouncement = "GIANT CLEAVERS!",
                },
                new ChampionDef
                {
                    displayName = "Blaze", tagline = "Fireball that leaves a fire pool", color = fireColor,
                    description = "A fireball that bursts into a small pool of fire where it lands. The hit is light - the flames do the rest if the enemy stays in them.",
                    lookParts = new[] { "MainBody06", "Bodypart09", "Eye05", "Mouth02", "Horn10", "Horn11" },
                    kind = ShotKind.Fire, projectile = projFire,
                    health = 95f, moveSpeed = 4.1f,
                    damage = 20f, projectileSpeed = 13.5f, range = 14.5f, windup = 0.16f, maxAmmo = 2, reloadTime = 1.6f, fireInterval = 0.35f,
                    bonuses = new[] { BonusType.DoubleThrow, BonusType.RapidFire, BonusType.Heal, BonusType.Speed, BonusType.Special },
                    specialLabel = "INFERNO", specialAnnouncement = "INFERNO!",
                },
                new ChampionDef
                {
                    displayName = "Boomer", tagline = "Boomerang hits out and back", color = boomColor,
                    description = "The boomerang flies out and comes back to you, and it can hit both ways. Catch it and you can throw again at once.",
                    lookParts = new[] { "MainBody03", "Bodypart03", "Eye09", "Mouth09", "Ear03", "Tail04" },
                    kind = ShotKind.Boomerang, projectile = projBoomerang,
                    health = 95f, moveSpeed = 4.2f, catchAmmo = 1f,
                    damage = 19f, projectileSpeed = 15.5f, range = 12.5f, windup = 0.12f, maxAmmo = 1, reloadTime = 2.6f, fireInterval = 0.35f,
                    bonuses = new[] { BonusType.TripleShot, BonusType.RapidFire, BonusType.Heal, BonusType.Speed, BonusType.Special },
                    specialLabel = "MEGA", specialAnnouncement = "MEGA RANG!",
                },
                new ChampionDef
                {
                    displayName = "Prism", scarf = true, tagline = "Fire again to split the bolt", color = boltColor,
                    description = "Throw a bolt, then tap fire again: it bursts into shards flying left and right. Aim past your enemy and catch them from the side.",
                    lookParts = new[] { "MainBody04", "Bodypart08", "Eye10", "Nose10", "Hat19", "Tail05" },
                    kind = ShotKind.Splitter, projectile = projBolt, childProjectile = projShard,
                    health = 90f, moveSpeed = 4.2f,
                    damage = 18f, projectileSpeed = 14f, range = 13f, windup = 0.12f, maxAmmo = 1, reloadTime = 1.2f, fireInterval = 0.25f,
                    childDamage = 16f, childSpeed = 17f, childRange = 9f,
                    bonuses = new[] { BonusType.Damage, BonusType.RapidFire, BonusType.Heal, BonusType.Speed, BonusType.Special },
                    specialLabel = "QUAD", specialAnnouncement = "QUAD SPLIT!",
                },
                new ChampionDef
                {
                    displayName = "Bombo", scarf = true, tagline = "Bouncing bomb, area blast", color = new Color(1f, 0.85f, 0.25f),
                    description = "Lobs a bomb over boxes and water. If the blast hits nothing, the bomb hops forward twice more, weaker each time. Slow to reload.",
                    lookParts = new[] { "MainBody05", "Bodypart04", "Eye12", "Nose11", "Hat21", "Tail07" },
                    kind = ShotKind.Lob, projectile = projBomb,
                    health = 115f, moveSpeed = 3.7f,
                    damage = 29f, projectileSpeed = 15f, range = 14.5f, windup = 0.16f, maxAmmo = 2, reloadTime = 2.6f, fireInterval = 0.45f,
                    lobMinRange = 4f,
                    bonuses = new[] { BonusType.DoubleThrow, BonusType.RapidFire, BonusType.Heal, BonusType.Speed, BonusType.Special },
                    specialLabel = "BIG BOOM", specialAnnouncement = "BIG BOOM!",
                },
                new ChampionDef
                {
                    displayName = "Frost", scarf = true, tagline = "Quick snowballs, 3 in hand", color = frostColor,
                    description = "Snowballs that leave a line of ice on the enemy island. Whoever walks over it is slowed. Light hits, but three of them.",
                    lookParts = new[] { "MainBody01", "Bodypart05", "Eye01", "Mouth04", "Hair07", "Tail01" },
                    kind = ShotKind.Frost, projectile = projFrost,
                    health = 90f, moveSpeed = 4.3f,
                    damage = 19f, projectileSpeed = 16f, range = 14.5f, windup = 0.1f, maxAmmo = 3, reloadTime = 1f, fireInterval = 0.18f,
                    bonuses = new[] { BonusType.DoubleThrow, BonusType.RapidFire, BonusType.Heal, BonusType.Speed, BonusType.Special },
                    specialLabel = "BLIZZARD", specialAnnouncement = "BLIZZARD!",
                },
            };
            var defs = roster.list;
            foreach (var def in defs)
                def.animations = AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>(
                    LeaguePath + def.displayName + ".overrideController");

            AddLegend(roster);
            SetRarities(roster);
            defs = roster.list;

            // ---------------------------------------------------------------- fighters: team materials for switched-on parts
            foreach (var f in new[] { player, enemy })
            {
                if (f.visual == null) continue;
                foreach (var r in f.visual.GetComponentsInChildren<Renderer>(false))
                {
                    string group = r.transform.parent != null ? r.transform.parent.name : "";
                    if (group == "Bodies") f.bodyMaterial = r.sharedMaterial;
                    else if (group == "Eyes" || (group == "Bodyparts" && f.detailMaterial == null)) f.detailMaterial = r.sharedMaterial;
                }
                if (f.detailMaterial == null) f.detailMaterial = f.bodyMaterial;
                f.extraWindup = 0f;
                EditorUtility.SetDirty(f);
                PrefabUtility.RecordPrefabInstancePropertyModifications(f);
            }

            // ---------------------------------------------------------------- game feel / traps / item tags
            feel.explosionVfx = vfxExplosion;
            EditorUtility.SetDirty(feel);

            var traps = new List<Trap>();
            if (director.trapPrefab != null) traps.Add(director.trapPrefab);
            var stockTrap = AssetDatabase.LoadAssetAtPath<Trap>(PrefabDir + "/Item_Trap.prefab");
            if (stockTrap != null && !traps.Contains(stockTrap)) traps.Add(stockTrap);
            foreach (var trap in traps)
            {
                trap.stunDuration = 2f;
                EditorUtility.SetDirty(trap);
            }

            var tag = feel.itemTagPrefab;
            if (tag != null && tag.bonusIcons != null && tag.bonusIcons.Length > 0 && tag.bonusIcons.Length < Bonus.Count)
            {
                var icons = new List<Sprite>(tag.bonusIcons);
                while (icons.Count < Bonus.Count) icons.Add(icons.Count == (int)BonusType.Damage ? sprDamage : sprSpecial);
                tag.bonusIcons = icons.ToArray();
                EditorUtility.SetDirty(tag);
            }

            // ---------------------------------------------------------------- aim: landing ring for lobbed shots
            DestroyChild(gameplay, "AimTarget_Player");
            var ring = Primitive(PrimitiveType.Quad, "AimTarget_Player", gameplay, matGroundRing);
            ring.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            var ringRenderer = ring.GetComponent<MeshRenderer>();
            ringRenderer.shadowCastingMode = ShadowCastingMode.Off;
            ringRenderer.receiveShadows = false;
            ringRenderer.enabled = false;
            if (match.playerController.indicator != null)
            {
                match.playerController.indicator.targetRing = ringRenderer;
                EditorUtility.SetDirty(match.playerController.indicator);
            }

            // ---------------------------------------------------------------- close-up camera for the champion screen
            GameObject selectCamera = null;
            var mainVcam = Object.FindFirstObjectByType<CinemachineCamera>(FindObjectsInactive.Exclude);
            if (mainVcam != null && mainVcam.name == "CM_Select") mainVcam = null;
            foreach (var v in Object.FindObjectsByType<CinemachineCamera>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (v.name != "CM_Select") mainVcam = v;
            if (mainVcam != null)
            {
                DestroyChild(mainVcam.transform.parent, "CM_Select");
                var go = new GameObject("CM_Select");
                go.transform.SetParent(mainVcam.transform.parent, false);
                var vcam = go.AddComponent<CinemachineCamera>();
                var lens = mainVcam.Lens;
                lens.FieldOfView = 40f;
                vcam.Lens = lens;
                vcam.Priority = mainVcam.Priority.Value + 10;
                // the fighter stands at its spawn; frame it in the upper half of the screen (cards go underneath)
                Vector3 chest = (match.playerSpawn != null ? match.playerSpawn.position : player.transform.position) + Vector3.up * 0.9f;
                const float pitch = 18f, distance = 6.5f, towardsTarget = 11.4f;
                float rad = towardsTarget * Mathf.Deg2Rad;
                go.transform.SetPositionAndRotation(chest + new Vector3(0f, Mathf.Sin(rad) * distance, -Mathf.Cos(rad) * distance), Quaternion.Euler(pitch, 0f, 0f));
                go.SetActive(false);
                selectCamera = go;

                var brain = Object.FindFirstObjectByType<CinemachineBrain>(FindObjectsInactive.Include);
                if (brain != null)
                {
                    brain.DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.EaseInOut, 0.5f);
                    EditorUtility.SetDirty(brain);
                }
            }

            // ---------------------------------------------------------------- UI style taken from the scene
            Transform menu = lobby.menuPanel.transform;
            Transform safe = menu.parent;
            Image panelTemplate = null;
            var stage = menu.Find("Stage");
            if (stage != null) panelTemplate = stage.GetComponent<Image>();
            Button primary = lobby.botButton, secondary = lobby.hostButton;

            // ---------------------------------------------------------------- HUD: ammo under both fighters' floating health bars
            foreach (var bar in canvas.GetComponentsInChildren<FighterHud>(true))
            {
                DestroyChild(bar.transform, "Ammo");
                if (!bar.followFighter || bar.fighter == null) continue;
                var ammoGo = new GameObject("Ammo", typeof(RectTransform));
                ammoGo.layer = LayerMask.NameToLayer("UI");
                var art = (RectTransform)ammoGo.transform;
                art.SetParent(bar.transform, false);
                art.anchorMin = new Vector2(0f, 0f);
                art.anchorMax = new Vector2(1f, 0f);
                art.pivot = new Vector2(0.5f, 1f);
                art.anchoredPosition = new Vector2(0f, -4f);
                art.sizeDelta = new Vector2(0f, 17f);
                ammoGo.AddComponent<AmmoBar>().fighter = bar.fighter;
            }

            // ---------------------------------------------------------------- HUD: chip for the champion's special bonus
            foreach (var bar in canvas.GetComponentsInChildren<BonusBar>(true))
            {
                var chips = new List<RectTransform>(bar.chips);
                var fills = new List<RectTransform>(bar.fills);
                chips.RemoveAll(c => c == null);
                // one chip per bonus type: clone the last one for every type added since the bar was made
                while (chips.Count > 0 && chips.Count < Bonus.Count)
                {
                    var newType = (BonusType)chips.Count;
                    DestroyChild(chips[0].parent, "Chip_" + newType);
                    var clone = Object.Instantiate(chips[chips.Count - 1].gameObject, chips[0].parent);
                    clone.name = "Chip_" + newType;
                    var crt = (RectTransform)clone.transform;
                    Color special = Bonus.Color(newType);
                    var timer = crt.Find("Inner/Timer");
                    if (timer != null && timer.GetComponent<Image>() != null) timer.GetComponent<Image>().color = new Color(special.r * 0.85f, special.g * 0.85f, special.b * 0.85f, 1f);
                    var icon = crt.Find("Power");
                    if (icon != null && icon.GetComponent<Image>() != null)
                    {
                        var img = icon.GetComponent<Image>();
                        img.sprite = newType == BonusType.Damage ? sprDamage : sprSpecial;
                        if (img.color != Color.white || newType == BonusType.Damage) img.color = special;
                    }
                    clone.SetActive(false);
                    chips.Add(crt);
                    fills.Add(timer as RectTransform);
                }
                bar.chips = chips.ToArray();
                bar.fills = fills.ToArray();
                bar.labels = new Text[chips.Count];
                for (int i = 0; i < chips.Count; i++)
                {
                    var label = chips[i].Find("Label");
                    bar.labels[i] = label != null ? label.GetComponent<Text>() : null;
                    if (i >= (int)BonusType.Special && bar.labels[i] != null) bar.labels[i].text = Bonus.Label((BonusType)i);
                }
                EditorUtility.SetDirty(bar);
            }

            // ---------------------------------------------------------------- respawn picker (shown while the player is down)
            DestroyChild(canvas, "RespawnPicker");
            var pickerHolder = FullRect("RespawnPicker", canvas);
            pickerHolder.SetSiblingIndex(lobby.transform.GetSiblingIndex());
            var picker = pickerHolder.gameObject.AddComponent<RespawnPicker>();
            var pickerPanel = FullRect("Panel", pickerHolder);
            pickerPanel.gameObject.AddComponent<SafeArea>();
            var pickerTray = MakeImage("Tray", pickerPanel, null, new Color(0.03f, 0.05f, 0.12f, 0.78f), Vector2.zero);
            pickerTray.rectTransform.anchorMin = new Vector2(0f, 0f);
            pickerTray.rectTransform.anchorMax = new Vector2(1f, 0f);
            pickerTray.rectTransform.pivot = new Vector2(0.5f, 0f);
            pickerTray.rectTransform.sizeDelta = new Vector2(0f, 600f);
            pickerTray.raycastTarget = true;
            var count = MakeText("Countdown", pickerPanel, "BACK IN 5", 70, new Color(1f, 0.85f, 0.25f));
            Anchor(count.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 520f), new Vector2(900f, 90f));
            var pickHint = MakeText("Hint", pickerPanel, "Come back as:", 34, new Color(1f, 1f, 1f, 0.85f));
            Anchor(pickHint.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 450f), new Vector2(900f, 50f));
            picker.cards = BuildChampionCards(pickerPanel, 310f, new Vector2(176f, 200f), 18f, sprCircle, panelTemplate, defs, out picker.selections);
            var pickDesc = MakeText("Description", pickerPanel, "", 34, Color.white);
            Anchor(pickDesc.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 140f), new Vector2(1000f, 60f));
            pickDesc.GetComponent<Outline>().effectDistance = new Vector2(2.5f, -2.5f);
            picker.root = pickerPanel.gameObject;
            picker.countdown = count;
            picker.description = pickDesc;
            pickerPanel.gameObject.SetActive(false);

            // ---------------------------------------------------------------- result screen
            DestroyChild(canvas, "VictoryScreen");
            var victoryHolder = FullRect("VictoryScreen", canvas);
            victoryHolder.SetSiblingIndex(lobby.transform.GetSiblingIndex());
            var victory = victoryHolder.gameObject.AddComponent<VictoryScreen>();
            var vPanel = FullRect("Panel", victoryHolder);
            var vDim = vPanel.gameObject.AddComponent<Image>();
            vDim.color = new Color(0.02f, 0.04f, 0.1f, 0.8f);
            vDim.raycastTarget = true;
            var vSafe = FullRect("SafeArea", vPanel);
            vSafe.gameObject.AddComponent<SafeArea>();
            var vTitle = MakeText("Title", vSafe, "VICTORY!", 150, new Color(1f, 0.85f, 0.2f));
            Anchor(vTitle.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 660f), new Vector2(1000f, 180f));
            vTitle.GetComponent<Outline>().effectDistance = new Vector2(7f, -7f);
            var vScore = MakeText("Score", vSafe, "2 : 0", 110, Color.white);
            Anchor(vScore.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 500f), new Vector2(600f, 130f));
            var table = MakePanel("Table", vSafe, panelTemplate, new Vector2(0f, 10f), new Vector2(980f, 760f));
            var vYou = MakeText("You", vSafe, "YOU", 46, feel.playerColor);
            Anchor(vYou.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(-330f, 320f), new Vector2(300f, 100f));
            var vEnemy = MakeText("Enemy", vSafe, "ENEMY", 46, feel.enemyColor);
            Anchor(vEnemy.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(330f, 320f), new Vector2(300f, 100f));
            string[] rows = { "DAMAGE DEALT", "HITS LANDED", "ACCURACY", "BOOSTERS", "DENIES", "TRAPS HIT" };
            victory.playerValues = new Text[rows.Length];
            victory.enemyValues = new Text[rows.Length];
            for (int i = 0; i < rows.Length; i++)
            {
                float y = 210f - i * 92f;
                var label = MakeText("Row" + (i + 1), vSafe, rows[i], 34, new Color(1f, 1f, 1f, 0.8f));
                Anchor(label.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, y), new Vector2(420f, 60f));
                label.GetComponent<Outline>().effectDistance = new Vector2(2.5f, -2.5f);
                victory.playerValues[i] = MakeText("Player" + (i + 1), vSafe, "0", 56, Color.white);
                Anchor(victory.playerValues[i].rectTransform, new Vector2(0.5f, 0.5f), new Vector2(-330f, y), new Vector2(260f, 70f));
                victory.enemyValues[i] = MakeText("Enemy" + (i + 1), vSafe, "0", 56, Color.white);
                Anchor(victory.enemyValues[i].rectTransform, new Vector2(0.5f, 0.5f), new Vector2(330f, y), new Vector2(260f, 70f));
            }
            victory.playAgain = CloneButton(primary, "PlayAgain", vSafe, "PLAY AGAIN", new Vector2(0f, -500f), new Vector2(620f, 140f), 54);
            victory.menu = CloneButton(secondary, "Menu", vSafe, "MENU", new Vector2(0f, -670f), new Vector2(460f, 120f), 46);
            victory.root = vPanel.gameObject;
            victory.title = vTitle;
            victory.score = vScore;
            victory.playerName = vYou;
            victory.enemyName = vEnemy;
            vPanel.gameObject.SetActive(false);
            if (table != null) table.transform.SetSiblingIndex(0);

            // ---------------------------------------------------------------- champion screen (in the lobby)
            DestroyChild(safe, "Champions");
            var champPanel = FullRect("Champions", safe);
            var tray = MakeImage("Tray", champPanel, null, new Color(0.03f, 0.05f, 0.12f, 0.84f), Vector2.zero);
            tray.rectTransform.anchorMin = new Vector2(0f, 0f);
            tray.rectTransform.anchorMax = new Vector2(1f, 0f);
            tray.rectTransform.pivot = new Vector2(0.5f, 0f);
            tray.rectTransform.anchoredPosition = new Vector2(0f, -200f); // runs off the bottom so the safe-area gap is covered too
            tray.rectTransform.sizeDelta = new Vector2(400f, 1080f);
            tray.raycastTarget = true;
            var header = MakeText("Header", champPanel, "CHOOSE YOUR CHAMPION", 58, Color.white);
            Anchor(header.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -130f), new Vector2(1000f, 80f));
            var cName = MakeText("Name", champPanel, "CHOPPER", 100, Color.white);
            Anchor(cName.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 800f), new Vector2(1000f, 120f));
            cName.GetComponent<Outline>().effectDistance = new Vector2(6f, -6f);
            var cTag = MakeText("Tagline", champPanel, "", 40, new Color(1f, 0.88f, 0.4f));
            Anchor(cTag.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 715f), new Vector2(1000f, 56f));
            cTag.GetComponent<Outline>().effectDistance = new Vector2(2.5f, -2.5f);
            var cDesc = MakeText("Description", champPanel, "", 33, new Color(1f, 1f, 1f, 0.92f));
            Anchor(cDesc.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 615f), new Vector2(960f, 130f));
            cDesc.horizontalOverflow = HorizontalWrapMode.Wrap;
            cDesc.GetComponent<Outline>().effectDistance = new Vector2(2f, -2f);
            var cStats = MakeText("Stats", champPanel, "", 34, Color.white);
            Anchor(cStats.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 515f), new Vector2(1000f, 50f));
            cStats.GetComponent<Outline>().effectDistance = new Vector2(2f, -2f);
            var select = champPanel.gameObject.AddComponent<ChampionSelect>();
            select.cards = BuildChampionCards(champPanel, 350f, new Vector2(176f, 210f), 18f, sprCircle, panelTemplate, defs, out select.selections);
            select.confirm = CloneButton(primary, "Confirm", champPanel, "SELECT", new Vector2(0f, 0f), new Vector2(560f, 130f), 54);
            Anchor((RectTransform)select.confirm.transform, new Vector2(0.5f, 0f), new Vector2(0f, 125f), new Vector2(560f, 130f));
            select.preview = player;
            select.previewCamera = selectCamera;
            select.nameText = cName;
            select.taglineText = cTag;
            select.descriptionText = cDesc;
            select.statsText = cStats;
            champPanel.gameObject.SetActive(false);

            DestroyChild(menu, "Champion");
            var champButton = CloneButton(secondary, "Champion", menu, "CHAMPION:  CHOPPER", new Vector2(0f, -410f), new Vector2(660f, 120f), 42);
            var hint = menu.Find("Hint") as RectTransform;
            if (hint != null) hint.anchoredPosition = new Vector2(hint.anchoredPosition.x, -590f);

            var hide = new List<GameObject>();
            foreach (string n in new[] { "Title", "Subtitle", "Breakwater League" })
            {
                var t = safe.Find(n);
                if (t != null) hide.Add(t.gameObject);
            }
            lobby.championPanel = champPanel.gameObject;
            lobby.championButton = champButton;
            lobby.championButtonLabel = champButton.GetComponentInChildren<Text>(true);
            lobby.championSelect = select;
            lobby.dim = lobby.GetComponent<Graphic>();
            // floating health bars that are not part of the in-match HUD would sit on top of the close-up
            foreach (var bar in canvas.GetComponentsInChildren<FighterHud>(true))
            {
                var parent = bar.transform.parent;
                if (parent == null || !parent.name.Contains("HealthBars")) continue;
                if (match.hudRoot != null && parent.IsChildOf(match.hudRoot.transform)) continue;
                if (!hide.Contains(parent.gameObject)) hide.Add(parent.gameObject);
            }
            lobby.hideOnChampionScreen = hide.ToArray();
            lobby.victory = victory;
            EditorUtility.SetDirty(lobby);

            // ---------------------------------------------------------------- match
            var stats = match.GetComponent<MatchStats>();
            if (stats == null) stats = match.gameObject.AddComponent<MatchStats>();
            stats.playerFighter = player;
            stats.enemyFighter = enemy;
            match.stats = stats;
            match.victory = victory;
            match.respawnPicker = picker;
            match.roundsToWin = 2;
            LeagueStyle.Apply();
            EditorUtility.SetDirty(match);

            AssetDatabase.SaveAssets();
            return true;
        }

        // ==================================================================== UI pieces

        static Button CloneButton(Button template, string name, Transform parent, string label, Vector2 position, Vector2 size, int fontSize)
        {
            var go = Object.Instantiate(template.gameObject, parent);
            go.name = name;
            go.SetActive(true);
            Anchor((RectTransform)go.transform, new Vector2(0.5f, 0.5f), position, size);
            var text = go.GetComponentInChildren<Text>(true);
            if (text != null)
            {
                text.text = label;
                text.fontSize = fontSize;
            }
            return go.GetComponent<Button>();
        }

        /// <summary>A panel image in the scene's style (sprite of an existing panel), or a plain dark box.</summary>
        static Image MakePanel(string name, Transform parent, Image template, Vector2 position, Vector2 size)
        {
            var img = MakeImage(name, parent, template != null ? template.sprite : null,
                template != null && template.sprite != null ? template.color : new Color(0.05f, 0.07f, 0.13f, 0.9f), size);
            if (template != null)
            {
                img.type = template.type;
                img.pixelsPerUnitMultiplier = template.pixelsPerUnitMultiplier;
            }
            Anchor(img.rectTransform, new Vector2(0.5f, 0.5f), position, size);
            return img;
        }

        /// <summary>A row of champion cards anchored to the bottom of 'parent'. Each has a highlight that marks the chosen one.</summary>
        static Button[] BuildChampionCards(Transform parent, float centreY, Vector2 cardSize, float gap, Sprite circle, Image panelTemplate,
            ChampionDef[] defs, out GameObject[] selections)
        {
            int n = defs.Length;
            var cards = new Button[n];
            selections = new GameObject[n];
            float total = n * cardSize.x + (n - 1) * gap;
            const float maxTotal = 1020f;
            bool narrow = total > maxTotal;
            if (narrow)
            {
                gap = 12f;
                cardSize.x = (maxTotal - (n - 1) * gap) / n;
                total = maxTotal;
            }
            for (int i = 0; i < n; i++)
            {
                var go = new GameObject("Card_" + defs[i].displayName, typeof(RectTransform));
                go.layer = LayerMask.NameToLayer("UI");
                var rt = (RectTransform)go.transform;
                rt.SetParent(parent, false);
                Anchor(rt, new Vector2(0.5f, 0f), new Vector2(-total * 0.5f + cardSize.x * 0.5f + i * (cardSize.x + gap), centreY), cardSize);

                var selected = MakePanel("Selected", rt, panelTemplate, Vector2.zero, cardSize + new Vector2(18f, 18f));
                selected.color = new Color(1f, 0.82f, 0.2f);
                var bg = MakePanel("Bg", rt, panelTemplate, Vector2.zero, cardSize);
                if (panelTemplate == null || panelTemplate.sprite == null) bg.color = new Color(0.1f, 0.14f, 0.24f, 1f);
                bg.raycastTarget = true;

                float badgeSize = cardSize.x * 0.58f;
                var badge = MakeImage("Badge", rt, circle, defs[i].color, new Vector2(badgeSize, badgeSize));
                Anchor(badge.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -(badgeSize * 0.5f + 18f)), new Vector2(badgeSize, badgeSize));
                var letter = MakeText("Letter", badge.transform, defs[i].displayName.Substring(0, 1).ToUpperInvariant(), 62, new Color(0.07f, 0.08f, 0.14f));
                Object.DestroyImmediate(letter.GetComponent<Outline>());
                letter.rectTransform.anchorMin = Vector2.zero;
                letter.rectTransform.anchorMax = Vector2.one;
                letter.rectTransform.offsetMin = letter.rectTransform.offsetMax = Vector2.zero;
                var label = MakeText("Name", rt, defs[i].displayName.ToUpperInvariant(), narrow ? 23 : 27, Color.white);
                Anchor(label.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 34f), new Vector2(cardSize.x, 40f));
                label.GetComponent<Outline>().effectDistance = new Vector2(2.5f, -2.5f);

                var button = go.AddComponent<Button>();
                button.targetGraphic = bg;
                cards[i] = button;
                selections[i] = selected.gameObject;
                selected.gameObject.SetActive(false);
            }
            return cards;
        }

        // ==================================================================== champion prefabs

        static Projectile NewProjectile(string name, ShotKind kind, float spinScale, Material shadow, Material trailMat, Material sparkleMat,
            Color color, float trailTime, float trailWidth, float sparkleRate, out Transform spin, out GameObject root)
        {
            root = new GameObject(name);
            var projectile = root.AddComponent<Projectile>();
            projectile.kind = kind;

            spin = new GameObject("Spin").transform;
            spin.SetParent(root.transform, false);
            spin.localScale = Vector3.one * spinScale;

            if (shadow != null)
            {
                var blob = Primitive(PrimitiveType.Quad, "GroundShadow", root.transform, shadow);
                blob.transform.localPosition = new Vector3(0f, -0.96f, 0f);
                blob.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                blob.transform.localScale = Vector3.one * 1.1f;
                blob.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                projectile.groundShadow = blob.transform;
            }

            if (trailTime > 0f)
            {
                var trailGo = new GameObject("Trail");
                trailGo.transform.SetParent(root.transform, false);
                var trail = trailGo.AddComponent<TrailRenderer>();
                trail.time = trailTime;
                trail.widthMultiplier = trailWidth;
                trail.widthCurve = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0f));
                var g = new Gradient();
                g.SetKeys(new[] { new GradientColorKey(Color.Lerp(color, Color.white, 0.5f), 0f), new GradientColorKey(color, 1f) },
                          new[] { new GradientAlphaKey(0.9f, 0f), new GradientAlphaKey(0f, 1f) });
                trail.colorGradient = g;
                trail.sharedMaterial = trailMat;
                trail.minVertexDistance = 0.08f;
                trail.numCapVertices = 4;
                trail.textureMode = LineTextureMode.Stretch;
                trail.shadowCastingMode = ShadowCastingMode.Off;
                projectile.trail = trail;
            }

            if (sparkleRate > 0f)
            {
                var sparkles = NewSystem("Sparkles", root.transform, sparkleMat, false);
                var main = sparkles.main;
                main.loop = true;
                main.startLifetime = new ParticleSystem.MinMaxCurve(0.2f, 0.45f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.3f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(0f, 0.9f);
                main.startColor = Color.Lerp(color, Color.white, 0.3f);
                var emission = sparkles.emission;
                emission.rateOverDistance = sparkleRate;
                var shape = sparkles.shape;
                shape.enabled = true;
                shape.shapeType = ParticleSystemShapeType.Sphere;
                shape.radius = 0.22f;
                SizeOverLife(sparkles, new Keyframe(0f, 1f), new Keyframe(1f, 0f));
                projectile.sparkles = sparkles;
            }

            projectile.spinVisual = spin;
            return projectile;
        }

        static GameObject Part(PrimitiveType type, string name, Transform parent, Material mat, Vector3 position, Vector3 euler, Vector3 scale)
        {
            var go = Primitive(type, name, parent, mat);
            go.transform.localPosition = position;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            return go;
        }

        static Projectile SaveProjectile(GameObject root, string name)
        {
            DressShot(root, name);
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, ChampDir + "/" + name + ".prefab");
            Object.DestroyImmediate(root);
            return prefab.GetComponent<Projectile>();
        }

        static Projectile BuildFireball(Material fire, Material core, Material shadow, Material trailMat, Material sparkleMat, Color color, FirePatch patch)
        {
            var p = NewProjectile("Projectile_Fireball", ShotKind.Fire, 1f, shadow, trailMat, sparkleMat, color, 0.38f, 0.95f, 11f, out Transform spin, out GameObject root);
            Part(PrimitiveType.Sphere, "Ball", spin, fire, Vector3.zero, Vector3.zero, Vector3.one * 0.62f);
            Part(PrimitiveType.Sphere, "Core", spin, core, new Vector3(0f, 0.05f, 0.08f), Vector3.zero, Vector3.one * 0.36f);
            p.radius = 0.42f;
            p.spinSpeed = 300f;
            p.firePatchPrefab = patch;
            p.impactPatchScale = 1.6f;
            StyleShot(root, false);
            return SaveProjectile(root, "Projectile_Fireball");
        }

        static Projectile BuildFrostball(Material ice, Material core, Material shadow, Material trailMat, Material sparkleMat, Color color, FirePatch patch)
        {
            var p = NewProjectile("Projectile_Frostball", ShotKind.Frost, 1f, shadow, trailMat, sparkleMat, color, 0.3f, 0.7f, 9f, out Transform spin, out GameObject root);
            Part(PrimitiveType.Sphere, "Ball", spin, ice, Vector3.zero, Vector3.zero, Vector3.one * 0.5f);
            Part(PrimitiveType.Cube, "Shard1", spin, core, Vector3.zero, new Vector3(45f, 0f, 45f), Vector3.one * 0.34f);
            Part(PrimitiveType.Cube, "Shard2", spin, core, Vector3.zero, new Vector3(0f, 45f, 20f), Vector3.one * 0.34f);
            p.radius = 0.38f;
            p.spinSpeed = 420f;
            p.firePatchPrefab = patch;
            p.patchSpacing = 0.9f;
            StyleShot(root, true);
            return SaveProjectile(root, "Projectile_Frostball");
        }

        static Projectile BuildBoomerang(Material mat, Material shadow, Material trailMat, Material sparkleMat, Color color)
        {
            var p = NewProjectile("Projectile_Boomerang", ShotKind.Boomerang, 1.2f, shadow, trailMat, sparkleMat, color, 0.18f, 0.7f, 3f, out Transform spin, out GameObject root);
            Part(PrimitiveType.Cube, "ArmL", spin, mat, new Vector3(-0.2f, 0f, 0.1f), new Vector3(0f, 32f, 0f), new Vector3(0.56f, 0.1f, 0.17f));
            Part(PrimitiveType.Cube, "ArmR", spin, mat, new Vector3(0.2f, 0f, 0.1f), new Vector3(0f, -32f, 0f), new Vector3(0.56f, 0.1f, 0.17f));
            p.radius = 0.45f;
            p.spinSpeed = 1500f;
            return SaveProjectile(root, "Projectile_Boomerang");
        }

        static Projectile BuildBolt(string name, ShotKind kind, float size, Material mat, Material shadow, Material trailMat, Material sparkleMat, Color color, Material guide)
        {
            var p = NewProjectile(name, kind, size, shadow, trailMat, sparkleMat, color, 0.22f, 0.55f * size, 5f, out Transform spin, out GameObject root);
            Part(PrimitiveType.Cube, "Crystal", spin, mat, Vector3.zero, new Vector3(0f, 45f, 0f), new Vector3(0.42f, 0.16f, 0.42f));
            Part(PrimitiveType.Cube, "Core", spin, mat, new Vector3(0f, 0.1f, 0f), new Vector3(45f, 0f, 45f), Vector3.one * 0.2f);
            p.radius = 0.35f * Mathf.Max(0.85f, size);
            p.guideMaterial = guide;
            p.spinSpeed = 520f;
            return SaveProjectile(root, name);
        }

        static Projectile BuildBomb(Material body, Material spark, Material shadow, Material sparkleMat, Material ringMat, Material fillMat, Material guide)
        {
            var p = NewProjectile("Projectile_Bomb", ShotKind.Lob, 1f, shadow, null, sparkleMat, new Color(1f, 0.7f, 0.25f), 0f, 0f, 6f, out Transform spin, out GameObject root);
            Part(PrimitiveType.Sphere, "Body", spin, body, Vector3.zero, Vector3.zero, Vector3.one * 0.62f);
            Part(PrimitiveType.Cube, "Fuse", spin, body, new Vector3(0f, 0.34f, 0f), Vector3.zero, new Vector3(0.1f, 0.16f, 0.1f));
            Part(PrimitiveType.Sphere, "Spark", spin, spark, new Vector3(0f, 0.46f, 0f), Vector3.zero, Vector3.one * 0.17f);

            p.guideMaterial = guide;
            var marker = Primitive(PrimitiveType.Quad, "LandingRing", root.transform, ringMat);
            marker.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            marker.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            var fill = Primitive(PrimitiveType.Quad, "Fill", marker.transform, fillMat);
            fill.transform.localScale = Vector3.one * 0.95f;
            fill.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;

            p.groundMarker = marker.transform;
            p.spinSpeed = 420f;
            p.lobHeight = 4.5f;
            p.blastRadius = 1.7f;
            return SaveProjectile(root, "Projectile_Bomb");
        }

        /// <summary>Fire (ticks of damage) or ice (slows) on the ground.</summary>
        static FirePatch BuildGroundPatch(string name, Material add, Material glowMat, bool ice)
        {
            var root = new GameObject(name);
            var patch = root.AddComponent<FirePatch>();

            var glow = Primitive(PrimitiveType.Quad, "Glow", root.transform, glowMat);
            glow.transform.localPosition = new Vector3(0f, 0.02f, 0f);
            glow.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            glow.transform.localScale = Vector3.one * (ice ? 2.1f : 2.3f);
            glow.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;

            var flames = NewSystem(ice ? "Mist" : "Flames", root.transform, add, false);
            var main = flames.main;
            main.loop = true;
            main.duration = 1f;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.startLifetime = ice ? new ParticleSystem.MinMaxCurve(0.5f, 0.9f) : new ParticleSystem.MinMaxCurve(0.35f, 0.7f);
            main.startSpeed = ice ? new ParticleSystem.MinMaxCurve(0.15f, 0.5f) : new ParticleSystem.MinMaxCurve(0.9f, 2.2f);
            main.startSize = ice ? new ParticleSystem.MinMaxCurve(0.12f, 0.3f) : new ParticleSystem.MinMaxCurve(0.4f, 0.8f);
            main.startColor = ice ? new Color(0.85f, 0.97f, 1f) : new Color(1f, 0.62f, 0.15f);
            main.maxParticles = 40;
            var emission = flames.emission;
            emission.rateOverTime = ice ? 9f : 24f;
            Cone(flames, ice ? 35f : 8f, 0.6f, new Vector3(-90f, 0f, 0f));
            if (ice) ColorOverLife(flames, Color.white, new Color(0.5f, 0.85f, 1f), 0.35f);
            else ColorOverLife(flames, new Color(1f, 0.95f, 0.5f), new Color(1f, 0.2f, 0.05f), 0.35f);
            SizeOverLife(flames, new Keyframe(0f, 0.5f), new Keyframe(0.3f, 1f), new Keyframe(1f, 0.1f));

            patch.flames = flames;
            patch.glow = glow.transform;
            patch.radius = 0.85f;
            patch.duration = ice ? 3.5f : 3f;
            patch.tickDamage = ice ? 0f : 5f;
            patch.tickInterval = 0.5f;
            patch.slowMultiplier = ice ? 0.55f : 1f;
            patch.slowTime = 0.5f;
            StylePatch(root, ice);

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, ChampDir + "/" + name + ".prefab");
            Object.DestroyImmediate(root);
            return prefab.GetComponent<FirePatch>();
        }

        static GameObject BuildExplosionVfx(Material add, Material alpha, Material ring)
        {
            // sized for a blast radius of 1.7 m; GameFeel scales the root, so every system scales with its parents
            var flash = NewSystem("VFX_Explosion", null, add, false);
            var main = flash.main;
            main.duration = 1.4f;
            main.stopAction = ParticleSystemStopAction.Destroy;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            main.startLifetime = 0.14f;
            main.startSize = 5.6f;
            main.startColor = new Color(1f, 0.95f, 0.7f, 0.95f);
            Burst(flash, 1);
            ColorOverLife(flash, Color.white, Color.white, 0.1f);
            SizeOverLife(flash, new Keyframe(0f, 0.4f), new Keyframe(1f, 1f));

            var ringPs = NewSystem("Tint_Ring", flash.transform, ring, false);
            main = ringPs.main;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            main.startLifetime = 0.42f;
            main.startSize = 4.4f;
            Burst(ringPs, 1);
            ColorOverLife(ringPs, Color.white, Color.white, 0.25f);
            SizeOverLife(ringPs, new Keyframe(0f, 0.2f, 0f, 4f), new Keyframe(0.4f, 0.85f), new Keyframe(1f, 1f));
            ringPs.GetComponent<ParticleSystemRenderer>().renderMode = ParticleSystemRenderMode.HorizontalBillboard;

            var fire = NewSystem("Fire", flash.transform, add, false);
            main = fire.main;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.3f, 0.55f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(2.5f, 6.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.85f, 1.55f);
            main.startColor = new Color(1f, 0.7f, 0.2f);
            Burst(fire, 20);
            Cone(fire, 75f, 0.4f, new Vector3(-90f, 0f, 0f));
            ColorOverLife(fire, new Color(1f, 0.95f, 0.55f), new Color(1f, 0.25f, 0.05f), 0.35f);
            SizeOverLife(fire, new Keyframe(0f, 0.6f), new Keyframe(0.3f, 1f), new Keyframe(1f, 0f));
            Drag(fire, 1.5f, 0.12f);

            var smoke = NewSystem("Smoke", flash.transform, alpha, false);
            main = smoke.main;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            main.startDelay = 0.08f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.7f, 1.1f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.8f, 2.4f);
            main.startSize = new ParticleSystem.MinMaxCurve(1f, 1.7f);
            main.startColor = new Color(0.35f, 0.33f, 0.36f, 0.6f);
            Burst(smoke, 6);
            Cone(smoke, 55f, 0.6f, new Vector3(-90f, 0f, 0f));
            ColorOverLife(smoke, Color.white, Color.white, 0.2f);
            SizeOverLife(smoke, new Keyframe(0f, 0.5f), new Keyframe(1f, 1.4f));

            var sparks = NewSystem("Sparks", flash.transform, add, false);
            main = sparks.main;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.7f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(7f, 13f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.16f, 0.3f);
            main.startColor = new Color(1f, 0.9f, 0.5f);
            main.gravityModifier = 1.6f;
            Burst(sparks, 24);
            Cone(sparks, 60f, 0.3f, new Vector3(-90f, 0f, 0f));
            ColorOverLife(sparks, Color.white, new Color(1f, 0.6f, 0.2f), 0.5f);
            SizeOverLife(sparks, new Keyframe(0f, 1f), new Keyframe(1f, 0f));
            var sr = sparks.GetComponent<ParticleSystemRenderer>();
            sr.renderMode = ParticleSystemRenderMode.Stretch;
            sr.velocityScale = 0.065f;
            sr.lengthScale = 1.5f;

            return SaveVfx(flash.gameObject, "VFX_Explosion");
        }
    }
}
