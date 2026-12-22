using System.Collections.Generic;
using System.IO;
using Unity.Cinemachine;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace DawnOfPlay.HitMaster.EditorTools
{
    /// <summary>
    /// Rebuilds the whole duel MVP (materials, particles, prefabs, arena, camera, UI) in the open Main scene.
    /// Safe to run again: everything it creates is replaced. Menu: HitMaster > Build MVP Scene.
    /// </summary>
    public static partial class HitMasterBuilder
    {
        const string Root = "Assets/_Project";
        const string TexDir = Root + "/Art/Textures";
        const string MatDir = Root + "/Art/Materials";
        const string ModelDir = Root + "/Art/Models";
        const string AnimDir = Root + "/Art/Animations";
        const string VfxDir = Root + "/VFX";
        const string PrefabDir = Root + "/Prefabs";
        const string PmrDir = "Assets/PartyMonsterRumblePBR";
        const string ProtoDir = "Assets/ThirdParty/Ciathyza/Gridbox Prototype Materials/Materials/URP";

        const string PlayerCharacter = "C08";
        const string EnemyCharacter = "C29";

        static readonly Color PlayerColor = new Color(0.25f, 0.65f, 1f);
        static readonly Color EnemyColor = new Color(1f, 0.32f, 0.3f);

        const float CameraPitch = 44f;
        const float CameraFov = 45f;
        /// <summary>Fraction of the player's sideways position the camera slides by (lets the island be wider than the screen).</summary>
        const float CameraFollow = 0.25f;
        static readonly Color TrapColor = new Color(0.8f, 0.3f, 1f);

        [MenuItem("HitMaster/Build MVP Scene (prototype scene only - replaces everything)")]
        public static void Build()
        {
            // this REPLACES the arena, fighters and UI of the open scene: only ever run it on the prototype scene
            var open = EditorSceneManager.GetActiveScene();
            if (!open.path.EndsWith("/Main.unity"))
            {
                Debug.LogError("[HitMaster] 'Build MVP Scene' rebuilds the prototype scene from scratch and would wipe the art in '" + open.name +
                               "'. Open Main.unity to use it, or use 'HitMaster > Upgrade Open Scene' here.");
                return;
            }
            foreach (var dir in new[] { TexDir, MatDir, ModelDir, AnimDir, VfxDir, PrefabDir })
                Directory.CreateDirectory(dir);
            AssetDatabase.Refresh();

            // ---------------------------------------------------------------- textures
            var texSoft = SaveTexture("T_SoftCircle", 128, 128, (u, v) => White(Smooth(1f - Dist(u, v))), false, TextureWrapMode.Clamp);
            var texRing = SaveTexture("T_Ring", 256, 256, (u, v) =>
            {
                float d = (Dist(u, v) - 0.8f) / 0.1f;
                return White(Mathf.Exp(-d * d));
            }, false, TextureWrapMode.Clamp);
            var texStar = SaveTexture("T_Star", 128, 128, (u, v) =>
            {
                float x = Mathf.Abs(u - 0.5f) * 2f, y = Mathf.Abs(v - 0.5f) * 2f;
                float star = Mathf.Clamp01((1f - (Mathf.Sqrt(x) + Mathf.Sqrt(y))) * 5f);
                float glow = Smooth(1f - Dist(u, v)) * 0.35f;
                return White(Mathf.Clamp01(star + glow));
            }, false, TextureWrapMode.Clamp);
            var texTrail = SaveTexture("T_Trail", 16, 64, (u, v) => White(Smooth(1f - Mathf.Abs(v - 0.5f) * 2f)), false, TextureWrapMode.Clamp);
            var texStrip = SaveTexture("T_AimStrip", 64, 128, (u, v) =>
            {
                float side = Mathf.Abs(u - 0.5f);
                float edgeFade = Mathf.Clamp01((0.5f - side) / 0.06f);
                float chevron = Mathf.Repeat(v - side * 0.9f, 1f) < 0.45f ? 0.8f : 0.26f;
                float rail = side > 0.4f && side < 0.47f ? 0.95f : 0f;
                return White(Mathf.Max(chevron, rail) * edgeFade);
            }, false, TextureWrapMode.Repeat);
            var sprCircle = ToSprite(SaveTexture("T_UICircle", 256, 256, (u, v) => White(Mathf.Clamp01((0.97f - Dist(u, v)) * 64f)), true, TextureWrapMode.Clamp));
            var sprRing = ToSprite(SaveTexture("T_UIRing", 256, 256, (u, v) =>
            {
                float d = Dist(u, v);
                return White(Mathf.Clamp01((0.97f - d) * 64f) * Mathf.Clamp01((d - 0.84f) * 64f));
            }, true, TextureWrapMode.Clamp));

            // ---------------------------------------------------------------- materials
            var matAdd = ParticleMat("M_FX_SoftAdd", texSoft, true);
            var matAlpha = ParticleMat("M_FX_SoftAlpha", texSoft, false);
            var matRing = ParticleMat("M_FX_RingAdd", texRing, true);
            var matStar = ParticleMat("M_FX_StarAdd", texStar, true);
            var matTrail = ParticleMat("M_FX_TrailAdd", texTrail, true);

            var matStripPlayer = UnlitTransparent("M_AimStrip_Player", texStrip, Color.white);
            var matStripEnemy = UnlitTransparent("M_AimStrip_Enemy", texStrip, new Color(1f, 0.3f, 0.25f, 0.8f));
            var matRingPlayer = UnlitTransparent("M_TeamRing_Player", texRing, PlayerColor);
            var matRingEnemy = UnlitTransparent("M_TeamRing_Enemy", texRing, EnemyColor);
            var matShadow = UnlitTransparent("M_BlobShadow", texSoft, new Color(0f, 0f, 0f, 0.5f));

            var matFlash = Mat("M_HitFlash", "Universal Render Pipeline/Unlit");
            matFlash.SetColor("_BaseColor", Color.white);

            var matBladePlayer = Emissive("M_Blade_Player", PlayerColor);
            var matBladeEnemy = Emissive("M_Blade_Enemy", EnemyColor);
            var matHandle = Mat("M_Blade_Handle", "Universal Render Pipeline/Lit");
            matHandle.SetColor("_BaseColor", new Color(0.16f, 0.14f, 0.13f));

            var matWater = Mat("M_Water", "Universal Render Pipeline/Lit");
            matWater.SetColor("_BaseColor", new Color(0.12f, 0.55f, 0.95f, 0.8f));
            matWater.SetFloat("_Smoothness", 0.92f);
            MakeTransparent(matWater, false);

            var matShore = Mat("M_Arena_Shore", "Universal Render Pipeline/Lit");
            matShore.SetColor("_BaseColor", new Color(0.95f, 0.88f, 0.68f));
            matShore.SetFloat("_Smoothness", 0.15f);

            var matSeabed = Mat("M_Arena_Seabed", "Universal Render Pipeline/Lit");
            var protoBlue = Proto("Blue3");
            matSeabed.CopyPropertiesFromMaterial(protoBlue);
            matSeabed.shaderKeywords = protoBlue.shaderKeywords;
            matSeabed.SetTextureScale("_BaseMap", new Vector2(40f, 40f));

            var matBox = Mat("M_BonusBox", "Universal Render Pipeline/Lit");
            matBox.SetColor("_BaseColor", Color.white);
            matBox.SetColor("_EmissionColor", Color.white * 0.3f);
            matBox.EnableKeyword("_EMISSION");
            matBox.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            matBox.SetFloat("_Smoothness", 0.45f);

            var matTrapBase = Mat("M_Trap_Base", "Universal Render Pipeline/Lit");
            matTrapBase.SetColor("_BaseColor", new Color(0.17f, 0.1f, 0.22f));
            matTrapBase.SetFloat("_Smoothness", 0.3f);
            var matTrapSpike = Emissive("M_Trap_Spike", TrapColor);
            var matTrapRing = UnlitTransparent("M_Trap_Ring", texRing, TrapColor);

            // leftovers from the first, boxed layout
            AssetDatabase.DeleteAsset(MatDir + "/M_Arena_Wall.mat");
            AssetDatabase.DeleteAsset(MatDir + "/M_Arena_Backdrop.mat");

            // Party Monster ships Built-in "Standard" materials (pink in URP) - make URP copies instead of editing the pack
            var monsterMats = new Dictionary<Material, Material>();
            foreach (var n in new[] { "DefaultPBR01", "DefaultPBR02" })
            {
                var src = AssetDatabase.LoadAssetAtPath<Material>(PmrDir + "/Material/" + n + ".mat");
                if (src == null) continue;
                var dst = Mat("M_Monster_" + n, "Universal Render Pipeline/Lit");
                dst.SetTexture("_BaseMap", src.GetTexture("_MainTex"));
                dst.SetColor("_BaseColor", Color.white);
                var metallic = src.GetTexture("_MetallicGlossMap");
                if (metallic != null) { dst.SetTexture("_MetallicGlossMap", metallic); dst.EnableKeyword("_METALLICSPECGLOSSMAP"); }
                var occlusion = src.GetTexture("_OcclusionMap");
                if (occlusion != null) { dst.SetTexture("_OcclusionMap", occlusion); dst.EnableKeyword("_OCCLUSIONMAP"); }
                dst.SetFloat("_Smoothness", 0.55f);
                EditorUtility.SetDirty(dst);
                monsterMats[src] = dst;
            }

            // ---------------------------------------------------------------- meshes
            var stripMesh = StripMesh();

            // ---------------------------------------------------------------- particles
            var vfxHit = BuildHitVfx("VFX_Hit", 1.3f, matAdd, matAlpha, matRing, matStar);
            var vfxKo = BuildHitVfx("VFX_KO", 2.1f, matAdd, matAlpha, matRing, matStar);
            var vfxThrow = BuildThrowVfx(matAdd, matRing);
            var vfxMiss = BuildMissVfx(matAlpha, matRing);
            var vfxSplash = BuildSplashVfx(matAlpha, matRing);
            var vfxBurst = BuildBurstVfx(matAdd, matRing, matStar);

            // ---------------------------------------------------------------- prefabs
            var controller = BuildAnimator();
            var projPlayer = BuildProjectile("Projectile_Player", PlayerColor, matBladePlayer, matHandle, matShadow, matTrail, matAdd);
            var projEnemy = BuildProjectile("Projectile_Enemy", EnemyColor, matBladeEnemy, matHandle, matShadow, matTrail, matAdd);
            var popupPrefab = BuildPopupPrefab();
            var tagPrefab = BuildItemTag();
            var boxPrefab = BuildBonusBox(matBox, matHandle);
            var trapPrefab = BuildTrap(matTrapBase, matTrapSpike, matTrapRing);

            // ---------------------------------------------------------------- scene
            var environment = FindOrCreateRoot("Environment");
            var gameplay = FindOrCreateRoot("Gameplay");
            var uiRoot = FindOrCreateRoot("UI");
            var dynamicRoot = FindOrCreateRoot("_Dynamic");
            var setup = FindOrCreateRoot("--- SETUP ---");
            var managers = FindOrCreateChild(setup, "Managers");

            var oldGround = environment.Find("Ground");
            if (oldGround != null) oldGround.gameObject.SetActive(false);

            // arena: two round islands in open water
            DestroyChild(environment, "Arena");
            var arenaGo = new GameObject("Arena");
            arenaGo.transform.SetParent(environment, false);
            var arena = arenaGo.AddComponent<Arena>();
            arena.playerIsland = Island("Island_Player", arenaGo.transform, Proto("Green2"), matShore);
            arena.enemyIsland = Island("Island_Enemy", arenaGo.transform, Proto("Orange"), matShore);
            arena.Refresh();

            var water = Box("Water", arenaGo.transform, matWater);
            PlaceBox(water, new Vector3(0f, arena.waterSurfaceY - 0.05f, 0f), new Vector3(160f, 0.1f, 160f));
            water.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            var bed = Box("Seabed", arenaGo.transform, matSeabed);
            PlaceBox(bed, new Vector3(0f, -1.7f, 0f), new Vector3(160f, 0.4f, 160f));

            // spawns
            DestroyChild(gameplay, "PlayerSpawn");
            DestroyChild(gameplay, "EnemySpawn");
            var playerSpawn = new GameObject("PlayerSpawn").transform;
            playerSpawn.SetParent(gameplay, false);
            playerSpawn.position = arena.ZoneCenter(Team.Player);
            var enemySpawn = new GameObject("EnemySpawn").transform;
            enemySpawn.SetParent(gameplay, false);
            enemySpawn.position = arena.ZoneCenter(Team.Enemy);

            // fighters
            DestroyChild(gameplay, "Fighter_Player");
            DestroyChild(gameplay, "Fighter_Enemy");
            var player = BuildFighter("Fighter_Player", Team.Player, PlayerCharacter, monsterMats, controller, projPlayer, matFlash, matRingPlayer, matStar, gameplay, playerSpawn.position);
            var enemy = BuildFighter("Fighter_Enemy", Team.Enemy, EnemyCharacter, monsterMats, controller, projEnemy, matFlash, matRingEnemy, matStar, gameplay, enemySpawn.position);
            player.opponent = enemy;
            enemy.opponent = player;

            DestroyChild(gameplay, "AimIndicator_Player");
            DestroyChild(gameplay, "AimIndicator_Enemy");
            var aimPlayer = BuildIndicator("AimIndicator_Player", gameplay, stripMesh, matStripPlayer, player.projectilePrefab.radius * 2f + 0.1f);
            var aimEnemy = BuildIndicator("AimIndicator_Enemy", gameplay, stripMesh, matStripEnemy, enemy.projectilePrefab.radius * 2f + 0.1f);
            aimEnemy.readyColor = new Color(1f, 0.3f, 0.25f, 0.8f);

            // camera
            var mainCam = Camera.main;
            var vcam = Object.FindFirstObjectByType<CinemachineCamera>();
            CameraShake shake = null;
            if (vcam != null)
            {
                var target = vcam.Target;
                target.TrackingTarget = null;
                target.LookAtTarget = null;
                target.CustomLookAtTarget = false;
                vcam.Target = target;
                var lens = vcam.Lens;
                lens.FieldOfView = CameraFov;
                vcam.Lens = lens;
                FitCamera(vcam.transform, arena);
                shake = vcam.GetComponent<CameraShake>();
                if (shake == null) shake = vcam.gameObject.AddComponent<CameraShake>();
                shake.follow = player.transform;
                shake.followFactor = CameraFollow;
                EditorUtility.SetDirty(shake);
                EditorUtility.SetDirty(vcam);
            }
            if (mainCam != null)
            {
                mainCam.clearFlags = CameraClearFlags.SolidColor;
                mainCam.backgroundColor = new Color(0.1f, 0.36f, 0.66f);
                if (vcam != null) mainCam.transform.SetPositionAndRotation(vcam.transform.position, vcam.transform.rotation);
                mainCam.fieldOfView = CameraFov;
            }

            // UI
            DestroyChild(uiRoot, "Canvas");
            // GraphicRaycaster is what lets taps / clicks reach buttons
            var canvasGo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.layer = LayerMask.NameToLayer("UI");
            canvasGo.transform.SetParent(uiRoot, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.matchWidthOrHeight = 0.5f;

            var barLayer = FullRect("HealthBars", canvasGo.transform);
            var popupLayer = FullRect("Popups", canvasGo.transform);
            var hud = FullRect("HUD", canvasGo.transform);
            var controls = FullRect("Controls", canvasGo.transform);

            // small bars floating over each fighter
            BuildHealthBar("HealthBar_Player", barLayer, player, PlayerColor, new Vector2(150f, 22f));
            BuildHealthBar("HealthBar_Enemy", barLayer, enemy, EnemyColor, new Vector2(150f, 22f));

            // keep HUD and sticks clear of notches and the home bar
            hud.gameObject.AddComponent<SafeArea>();
            controls.gameObject.AddComponent<SafeArea>();

            // top HUD: a big bar each side of "VS", round pips underneath
            var topPlayer = BuildHealthBar("TopBar_Player", hud, player, PlayerColor, new Vector2(420f, 48f));
            topPlayer.followFighter = false;
            Anchor((RectTransform)topPlayer.transform, new Vector2(0.5f, 1f), new Vector2(-280f, -84f), new Vector2(420f, 48f));
            var topEnemy = BuildHealthBar("TopBar_Enemy", hud, enemy, EnemyColor, new Vector2(420f, 48f));
            topEnemy.followFighter = false;
            topEnemy.fillFromRight = true;
            Anchor((RectTransform)topEnemy.transform, new Vector2(0.5f, 1f), new Vector2(280f, -84f), new Vector2(420f, 48f));

            var vs = MakeText("VsText", hud, "VS", 58, Color.white);
            Anchor(vs.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -84f), new Vector2(140f, 80f));
            var youLabel = MakeText("YouLabel", hud, "YOU", 34, Color.white);
            Anchor(youLabel.rectTransform, new Vector2(0.5f, 1f), new Vector2(-440f, -142f), new Vector2(120f, 46f));
            var enemyLabel = MakeText("EnemyLabel", hud, "ENEMY", 34, Color.white);
            Anchor(enemyLabel.rectTransform, new Vector2(0.5f, 1f), new Vector2(418f, -142f), new Vector2(160f, 46f));

            const int rounds = 2; // best of three
            var playerPips = new Image[rounds];
            var enemyPips = new Image[rounds];
            for (int i = 0; i < rounds; i++)
            {
                playerPips[i] = BuildPip("PlayerPip" + (i + 1), hud, sprCircle, sprRing, new Vector2(-340f + i * 48f, -142f));
                enemyPips[i] = BuildPip("EnemyPip" + (i + 1), hud, sprCircle, sprRing, new Vector2(300f - i * 48f, -142f));
            }

            BuildBonusBar("Bonuses_Player", hud, player, false, new Vector2(-490f, -176f));
            BuildBonusBar("Bonuses_Enemy", hud, enemy, true, new Vector2(490f, -176f));

            var banner = MakeText("BannerText", hud, "FIGHT!", 124, Color.white);
            Anchor(banner.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 60f), new Vector2(1000f, 240f));
            banner.GetComponent<Outline>().effectDistance = new Vector2(6f, -6f);

            var sticks = controls.gameObject.AddComponent<TwinStickInput>();
            sticks.canvas = canvas;
            sticks.move = BuildStick("MoveStick", controls, false, sprCircle, sprRing, Color.white, out _);
            sticks.aim = BuildStick("AimStick", controls, true, sprCircle, sprRing, new Color(1f, 0.82f, 0.25f), out Image cooldownRing);
            sticks.cooldownRing = cooldownRing;

            // controllers
            var pc = player.gameObject.AddComponent<PlayerController>();
            pc.fighter = player;
            pc.sticks = sticks;
            pc.indicator = aimPlayer;
            pc.cam = mainCam;
            var ai = enemy.gameObject.AddComponent<EnemyAI>();
            ai.fighter = enemy;
            ai.telegraph = aimEnemy;

            // managers
            DestroyChild(managers, "GameFeel");
            DestroyChild(managers, "MatchManager");
            DestroyChild(managers, "ArenaDirector");
            var feel = new GameObject("GameFeel").AddComponent<GameFeel>();
            feel.transform.SetParent(managers, false);
            feel.cameraShake = shake;
            feel.cam = mainCam;
            feel.popupLayer = popupLayer;
            feel.popupPrefab = popupPrefab;
            feel.dynamicRoot = dynamicRoot;
            feel.hitVfx = vfxHit;
            feel.koVfx = vfxKo;
            feel.throwVfx = vfxThrow;
            feel.missVfx = vfxMiss;
            feel.splashVfx = vfxSplash;
            feel.burstVfx = vfxBurst;
            feel.itemTagPrefab = tagPrefab;
            feel.tagLayer = barLayer;
            feel.trapColor = TrapColor;
            feel.playerColor = PlayerColor;
            feel.enemyColor = EnemyColor;

            var match = new GameObject("MatchManager").AddComponent<MatchManager>();
            match.transform.SetParent(managers, false);
            match.player = player;
            match.enemy = enemy;
            match.playerSpawn = playerSpawn;
            match.enemySpawn = enemySpawn;
            match.roundsToWin = rounds;
            match.playerPips = playerPips;
            match.enemyPips = enemyPips;
            match.playerPipColor = PlayerColor;
            match.enemyPipColor = EnemyColor;
            match.bannerText = banner;

            var director = new GameObject("ArenaDirector").AddComponent<ArenaDirector>();
            director.transform.SetParent(managers, false);
            director.trapPrefab = trapPrefab;
            director.boxPrefab = boxPrefab;
            match.director = director;
            match.playerController = pc;
            match.enemyAI = ai;
            match.hudRoot = hud.gameObject;
            match.controlsRoot = controls.gameObject;

            // in-game button back to the menu (top centre: the sticks ignore touches up there)
            var leave = MakeButton("MenuButton", hud, "MENU", new Vector2(150f, 58f), new Color(0.05f, 0.06f, 0.1f, 0.75f), 30);
            Anchor((RectTransform)leave.transform, new Vector2(0.5f, 1f), new Vector2(0f, -150f), new Vector2(150f, 58f));

            // UI clicks need an EventSystem (the sticks read touches directly and don't)
            DestroyChild(setup, "EventSystem");
            var eventSystem = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            eventSystem.transform.SetParent(setup, false);
            AssignSavedUiActions(eventSystem.GetComponent<InputSystemUIInputModule>());

            // multiplayer: NetworkManager must sit at the scene root
            var oldNet = GameObject.Find("NetworkManager");
            if (oldNet != null) Object.DestroyImmediate(oldNet);
            var netGo = new GameObject("NetworkManager");
            var networkManager = netGo.AddComponent<NetworkManager>();
            var transport = netGo.AddComponent<UnityTransport>();
            if (networkManager.NetworkConfig == null) networkManager.NetworkConfig = new NetworkConfig();
            networkManager.NetworkConfig.NetworkTransport = transport;
            networkManager.NetworkConfig.EnableSceneManagement = false;
            networkManager.NetworkConfig.ConnectionApproval = false;
            networkManager.NetworkConfig.TickRate = 30;
            transport.ConnectTimeoutMS = 1000;
            transport.MaxConnectAttempts = 10;
            transport.DisconnectTimeoutMS = 6000;
            var discovery = netGo.AddComponent<LanDiscovery>();
            var session = netGo.AddComponent<NetSession>();
            session.match = match;
            session.player = player;
            session.enemy = enemy;
            session.director = director;
            session.discovery = discovery;
            session.remoteTelegraph = aimEnemy;

            var lobby = BuildLobby(canvasGo.transform, sprCircle);
            lobby.match = match;
            lobby.net = session;
            lobby.leaveButton = leave;

            var tester = netGo.AddComponent<NetTestDriver>();
            tester.lobby = lobby;
            tester.net = session;
            tester.match = match;
            tester.player = player;

            // champions, ammo bar, respawn picker, result screen...
            UpgradeSceneCore();

            AssetDatabase.SaveAssets();
            foreach (var f in new[] { player, enemy })
                if (f.animator.runtimeAnimatorController == null)
                    Debug.LogError("[HitMaster] " + f.name + " lost its animator controller - run the build again.", f);
            var scene = EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[HitMaster] MVP scene built.");
        }

        /// <summary>One-off: names, ids and settings for phone builds (portrait, Android IL2CPP ARM64, internet).</summary>
        [MenuItem("HitMaster/Apply Mobile Player Settings")]
        public static void ApplyMobilePlayerSettings()
        {
            PlayerSettings.productName = "HitMaster";
            const string id = "com.dawnofplay.hitmaster";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, id);
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, id);
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone, id);
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.runInBackground = true;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.forceInternetPermission = true;
            AssetDatabase.SaveAssets();
            Debug.Log("[HitMaster] Mobile player settings applied.");
        }

        // ==================================================================== lobby (start screen)

        static readonly Color ButtonPrimary = new Color(1f, 0.7f, 0.15f);
        static readonly Color ButtonSecondary = new Color(0.22f, 0.26f, 0.36f);

        static LobbyMenu BuildLobby(Transform canvas, Sprite circle)
        {
            var root = FullRect("Lobby", canvas);
            var dim = root.gameObject.AddComponent<Image>();
            dim.color = new Color(0.03f, 0.05f, 0.12f, 0.72f);
            dim.raycastTarget = true; // blocks the game underneath
            var safe = FullRect("SafeArea", root);
            safe.gameObject.AddComponent<SafeArea>();

            var title = MakeText("Title", safe, "HIT MASTER", 150, new Color(1f, 0.85f, 0.25f));
            Anchor(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 560f), new Vector2(1000f, 200f));
            title.GetComponent<Outline>().effectDistance = new Vector2(7f, -7f);
            var subtitle = MakeText("Subtitle", safe, "dodge  -  throw  -  win", 40, new Color(1f, 1f, 1f, 0.8f));
            Anchor(subtitle.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 445f), new Vector2(900f, 60f));

            // --- main menu
            var menu = FullRect("Menu", safe);
            Place(MakeButton("PlayBot", menu, "PLAY VS BOT", new Vector2(660f, 150f), ButtonPrimary, 54), new Vector2(0f, 150f));
            Place(MakeButton("Host", menu, "HOST GAME", new Vector2(660f, 150f), ButtonSecondary, 54), new Vector2(0f, -40f));
            Place(MakeButton("Join", menu, "JOIN GAME", new Vector2(660f, 150f), ButtonSecondary, 54), new Vector2(0f, -230f));
            var hint = MakeText("Hint", menu, "Play a friend: both phones on the same Wi-Fi,\nor one phone turns on its hotspot and the other joins it.\nOne taps HOST GAME, the other JOIN GAME.", 34, new Color(1f, 1f, 1f, 0.75f));
            Anchor(hint.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -470f), new Vector2(980f, 200f));

            // --- hosting
            var host = FullRect("Hosting", safe);
            var hostTitle = MakeText("Title", host, "HOSTING", 70, Color.white);
            Anchor(hostTitle.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 340f), new Vector2(900f, 100f));
            var hostInfo = MakeText("Info", host, "Waiting for your friend...", 44, Color.white);
            Anchor(hostInfo.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -50f), new Vector2(1000f, 520f));
            var hostCancel = MakeButton("Cancel", host, "CANCEL", new Vector2(460f, 130f), ButtonSecondary, 48);
            Place(hostCancel, new Vector2(0f, -400f));

            // --- joining
            var join = FullRect("Joining", safe);
            var joinTitle = MakeText("Title", join, "JOIN A GAME", 70, Color.white);
            Anchor(joinTitle.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 300f), new Vector2(900f, 100f));
            var joinStatus = MakeText("Status", join, "Looking for games on this Wi-Fi...", 38, new Color(1f, 1f, 1f, 0.85f));
            Anchor(joinStatus.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 215f), new Vector2(1000f, 110f));
            var found = new Button[3];
            var foundLabels = new Text[3];
            for (int i = 0; i < found.Length; i++)
            {
                found[i] = MakeButton("Found" + (i + 1), join, "JOIN", new Vector2(760f, 120f), ButtonPrimary, 40);
                Place(found[i], new Vector2(0f, 90f - i * 140f));
                foundLabels[i] = found[i].GetComponentInChildren<Text>();
                foundLabels[i].supportRichText = true;
                found[i].gameObject.SetActive(false);
            }
            var orText = MakeText("OrType", join, "or type the address shown on the host's phone:", 34, new Color(1f, 1f, 1f, 0.75f));
            Anchor(orText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -330f), new Vector2(1000f, 60f));
            var input = MakeInputField("Address", join, "192.168.1.23", new Vector2(520f, 120f));
            Anchor((RectTransform)input.transform, new Vector2(0.5f, 0.5f), new Vector2(-130f, -430f), new Vector2(520f, 120f));
            var joinAddress = MakeButton("JoinAddress", join, "JOIN", new Vector2(220f, 120f), ButtonPrimary, 46);
            Place(joinAddress, new Vector2(270f, -430f));
            var joinBack = MakeButton("Back", join, "BACK", new Vector2(460f, 120f), ButtonSecondary, 46);
            Place(joinBack, new Vector2(0f, -600f));

            var toast = MakeText("Toast", safe, "", 38, new Color(1f, 0.82f, 0.35f));
            Anchor(toast.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 340f), new Vector2(1000f, 120f));
            toast.gameObject.SetActive(false);

            var lobby = root.gameObject.AddComponent<LobbyMenu>();
            lobby.root = root.gameObject;
            lobby.menuPanel = menu.gameObject;
            lobby.hostPanel = host.gameObject;
            lobby.joinPanel = join.gameObject;
            lobby.botButton = menu.Find("PlayBot").GetComponent<Button>();
            lobby.hostButton = menu.Find("Host").GetComponent<Button>();
            lobby.joinButton = menu.Find("Join").GetComponent<Button>();
            lobby.hostInfo = hostInfo;
            lobby.hostCancel = hostCancel;
            lobby.joinStatus = joinStatus;
            lobby.foundButtons = found;
            lobby.foundLabels = foundLabels;
            lobby.addressInput = input;
            lobby.joinAddressButton = joinAddress;
            lobby.joinBack = joinBack;
            lobby.toast = toast;
            host.gameObject.SetActive(false);
            join.gameObject.SetActive(false);
            return lobby;
        }

        /// <summary>
        /// Gives the UI module the Input System's default actions asset from disk (what adding the component in the
        /// Inspector does), so the reference survives saving the scene. Without it the module still falls back to
        /// in-memory defaults at runtime.
        /// </summary>
        static void AssignSavedUiActions(InputSystemUIInputModule module)
        {
            const string path = "Packages/com.unity.inputsystem/InputSystem/Plugins/PlayerInput/DefaultInputActions.inputactions";
            var asset = AssetDatabase.LoadAssetAtPath<UnityEngine.InputSystem.InputActionAsset>(path);
            var editorType = typeof(InputSystemUIInputModule).Assembly.GetType("UnityEngine.InputSystem.UI.Editor.InputSystemUIInputModuleEditor");
            var reassign = editorType?.GetMethod("ReassignActions", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
            if (asset != null && reassign != null)
            {
                reassign.Invoke(null, new object[] { module, asset });
                EditorUtility.SetDirty(module);
            }
            else
            {
                Debug.LogWarning("[HitMaster] Couldn't assign the default UI actions asset; the module will use its runtime defaults.");
            }
        }

        static void Place(Button b, Vector2 position)
        {
            var rt = (RectTransform)b.transform;
            Anchor(rt, new Vector2(0.5f, 0.5f), position, rt.sizeDelta);
        }

        static Button MakeButton(string name, Transform parent, string label, Vector2 size, Color color, int fontSize)
        {
            var img = MakeImage(name, parent, null, color, size);
            img.raycastTarget = true;
            var button = img.gameObject.AddComponent<Button>();
            button.targetGraphic = img;
            var colors = button.colors;
            colors.highlightedColor = new Color(1f, 1f, 1f, 1f);
            colors.pressedColor = new Color(0.75f, 0.75f, 0.75f, 1f);
            button.colors = colors;
            var text = MakeText("Label", img.transform, label, fontSize, Color.white);
            text.rectTransform.anchorMin = Vector2.zero;
            text.rectTransform.anchorMax = Vector2.one;
            text.rectTransform.offsetMin = text.rectTransform.offsetMax = Vector2.zero;
            text.GetComponent<Outline>().effectDistance = new Vector2(3f, -3f);
            return button;
        }

        static InputField MakeInputField(string name, Transform parent, string placeholder, Vector2 size)
        {
            var bg = MakeImage(name, parent, null, new Color(1f, 1f, 1f, 0.95f), size);
            bg.raycastTarget = true;
            var text = MakeText("Text", bg.transform, "", 46, new Color(0.08f, 0.09f, 0.14f));
            Object.DestroyImmediate(text.GetComponent<Outline>());
            text.supportRichText = false;
            text.rectTransform.anchorMin = Vector2.zero;
            text.rectTransform.anchorMax = Vector2.one;
            text.rectTransform.offsetMin = new Vector2(20f, 0f);
            text.rectTransform.offsetMax = new Vector2(-20f, 0f);
            var hint = MakeText("Placeholder", bg.transform, placeholder, 46, new Color(0.08f, 0.09f, 0.14f, 0.35f));
            Object.DestroyImmediate(hint.GetComponent<Outline>());
            hint.rectTransform.anchorMin = Vector2.zero;
            hint.rectTransform.anchorMax = Vector2.one;
            hint.rectTransform.offsetMin = new Vector2(20f, 0f);
            hint.rectTransform.offsetMax = new Vector2(-20f, 0f);
            var input = bg.gameObject.AddComponent<InputField>();
            input.targetGraphic = bg;
            input.textComponent = text;
            input.placeholder = hint;
            input.characterLimit = 15;
            input.lineType = InputField.LineType.SingleLine;
            input.keyboardType = TouchScreenKeyboardType.NumbersAndPunctuation;
            return input;
        }

        // ==================================================================== textures / materials

        static float Dist(float u, float v) => Mathf.Sqrt((u - 0.5f) * (u - 0.5f) + (v - 0.5f) * (v - 0.5f)) * 2f;
        static float Smooth(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }
        static Color White(float a) => new Color(1f, 1f, 1f, a);

        static Texture2D SaveTexture(string name, int w, int h, System.Func<float, float, Color> pixel, bool sprite, TextureWrapMode wrap)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    px[y * w + x] = pixel((x + 0.5f) / w, (y + 0.5f) / h);
            tex.SetPixels(px);
            tex.Apply();
            string path = TexDir + "/" + name + ".png";
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = sprite ? TextureImporterType.Sprite : TextureImporterType.Default;
            if (sprite) importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = !sprite;
            importer.wrapMode = wrap;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static Sprite ToSprite(Texture2D tex) => AssetDatabase.LoadAssetAtPath<Sprite>(AssetDatabase.GetAssetPath(tex));

        static Material Mat(string name, string shaderName)
        {
            string path = MatDir + "/" + name + ".mat";
            var shader = Shader.Find(shaderName);
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else mat.shader = shader;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static Material Proto(string colour) =>
            AssetDatabase.LoadAssetAtPath<Material>(ProtoDir + "/Prototype_512x512_" + colour + ".mat");

        static void MakeTransparent(Material m, bool additive)
        {
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", additive ? 2f : 0f);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            if (m.HasProperty("_SrcBlendAlpha")) m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            if (m.HasProperty("_DstBlendAlpha")) m.SetFloat("_DstBlendAlpha", (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            m.SetFloat("_ZWrite", 0f);
            if (m.HasProperty("_Cull")) m.SetFloat("_Cull", 0f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.SetShaderPassEnabled("ShadowCaster", false);
            m.SetShaderPassEnabled("DepthOnly", false);
            m.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(m);
        }

        static Material ParticleMat(string name, Texture2D tex, bool additive)
        {
            var m = Mat(name, "Universal Render Pipeline/Particles/Unlit");
            m.SetTexture("_BaseMap", tex);
            m.SetColor("_BaseColor", Color.white);
            MakeTransparent(m, additive);
            return m;
        }

        static Material UnlitTransparent(string name, Texture2D tex, Color color)
        {
            var m = Mat(name, "Universal Render Pipeline/Unlit");
            m.SetTexture("_BaseMap", tex);
            m.SetColor("_BaseColor", color);
            MakeTransparent(m, false);
            return m;
        }

        static Material Emissive(string name, Color color)
        {
            var m = Mat(name, "Universal Render Pipeline/Lit");
            m.SetColor("_BaseColor", Color.Lerp(color, Color.white, 0.35f));
            m.SetColor("_EmissionColor", color * 1.6f);
            m.EnableKeyword("_EMISSION");
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            m.SetFloat("_Smoothness", 0.8f);
            m.SetFloat("_Metallic", 0.6f);
            EditorUtility.SetDirty(m);
            return m;
        }

        static Mesh StripMesh()
        {
            string path = ModelDir + "/AimStripQuad.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            bool isNew = mesh == null;
            if (isNew) mesh = new Mesh { name = "AimStripQuad" };
            mesh.Clear();
            mesh.vertices = new[] { new Vector3(-0.5f, 0f, 0f), new Vector3(0.5f, 0f, 0f), new Vector3(-0.5f, 0f, 1f), new Vector3(0.5f, 0f, 1f) };
            mesh.uv = new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f) };
            mesh.normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up };
            mesh.triangles = new[] { 0, 2, 1, 2, 3, 1 };
            mesh.RecalculateBounds();
            if (isNew) AssetDatabase.CreateAsset(mesh, path);
            else EditorUtility.SetDirty(mesh);
            return mesh;
        }

        // ==================================================================== particles

        static ParticleSystem NewSystem(string name, Transform parent, Material mat, bool unscaledTime)
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.duration = 1f;
            main.loop = false;
            main.playOnAwake = true;
            main.startSpeed = 0f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.useUnscaledTime = unscaledTime;
            main.maxParticles = 64;
            var emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = 0f;
            var shape = ps.shape;
            shape.enabled = false;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            return ps;
        }

        static void Burst(ParticleSystem ps, int count, float time = 0f)
        {
            var emission = ps.emission;
            emission.SetBursts(new[] { new ParticleSystem.Burst(time, (short)count) });
        }

        static void Cone(ParticleSystem ps, float angle, float radius, Vector3 rotation)
        {
            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = angle;
            shape.radius = radius;
            shape.rotation = rotation;
        }

        static void ColorOverLife(ParticleSystem ps, Color start, Color end, float holdAlphaUntil)
        {
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(start, 0f), new GradientColorKey(end, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, holdAlphaUntil), new GradientAlphaKey(0f, 1f) });
            col.color = g;
        }

        static void SizeOverLife(ParticleSystem ps, params Keyframe[] keys)
        {
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(keys));
        }

        static void Drag(ParticleSystem ps, float limit, float dampen)
        {
            var l = ps.limitVelocityOverLifetime;
            l.enabled = true;
            l.limit = limit;
            l.dampen = dampen;
        }

        static GameObject SaveVfx(GameObject go, string name)
        {
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, VfxDir + "/" + name + ".prefab");
            Object.DestroyImmediate(go);
            return prefab;
        }

        static GameObject BuildHitVfx(string name, float power, Material add, Material alpha, Material ring, Material star)
        {
            // root: hot streaks flying on through the target, in the direction of the shot (+Z)
            var sparks = NewSystem(name, null, add, true);
            var main = sparks.main;
            main.stopAction = ParticleSystemStopAction.Destroy;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.16f, 0.36f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(6f * power, 13f * power);
            main.startSize = new ParticleSystem.MinMaxCurve(0.12f * power, 0.25f * power);
            main.startColor = new Color(1f, 0.97f, 0.8f);
            Burst(sparks, Mathf.RoundToInt(9 * power));
            Cone(sparks, 55f, 0.12f, Vector3.zero);
            ColorOverLife(sparks, Color.white, new Color(1f, 0.75f, 0.25f), 0.4f);
            SizeOverLife(sparks, new Keyframe(0f, 1f), new Keyframe(1f, 0f));
            Drag(sparks, 2f, 0.12f);
            var sr = sparks.GetComponent<ParticleSystemRenderer>();
            sr.renderMode = ParticleSystemRenderMode.Stretch;
            sr.velocityScale = 0.045f;
            sr.lengthScale = 1.6f;

            // white pop
            var flash = NewSystem("Flash", sparks.transform, ToonSprite("explosion_spike02"), true);
            main = flash.main;
            main.startLifetime = 0.1f;
            main.startSize = 1.75f * power;
            main.startColor = new Color(1f, 1f, 1f, 0.9f);
            Burst(flash, 1);
            ColorOverLife(flash, Color.white, Color.white, 0.1f);
            SizeOverLife(flash, new Keyframe(0f, 0.5f), new Keyframe(1f, 1f));

            // shockwave ring in the attacker's colour
            for (int i = 0; i < (power > 1.6f ? 2 : 1); i++)
            {
                var ringPs = NewSystem("Tint_Ring" + (i + 1), sparks.transform, ring, true);
                main = ringPs.main;
                main.startLifetime = 0.23f + i * 0.08f;
                main.startDelay = i * 0.07f;
                main.startSize = 2.1f * power + i * .65f;
                Burst(ringPs, 1);
                ColorOverLife(ringPs, Color.white, Color.white, 0.25f);
                SizeOverLife(ringPs, new Keyframe(0f, 0.15f, 0f, 4f), new Keyframe(0.35f, 0.8f), new Keyframe(1f, 1f));
            }

            // cartoon stars
            var stars = NewSystem("Stars", sparks.transform, star, true);
            main = stars.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.6f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(2.5f * power, 6f * power);
            main.startSize = new ParticleSystem.MinMaxCurve(0.24f * power, 0.49f * power);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = new Color(1f, 0.92f, 0.35f);
            Burst(stars, Mathf.RoundToInt(3 * power));
            var starShape = stars.shape;
            starShape.enabled = true;
            starShape.shapeType = ParticleSystemShapeType.Sphere;
            starShape.radius = 0.2f;
            ColorOverLife(stars, Color.white, Color.white, 0.6f);
            SizeOverLife(stars, new Keyframe(0f, 0.3f), new Keyframe(0.2f, 1f), new Keyframe(1f, 0f));
            Drag(stars, 1f, 0.1f);
            var rot = stars.rotationOverLifetime;
            rot.enabled = true;
            rot.z = new ParticleSystem.MinMaxCurve(-7f, 7f);

            // chunky blobs in the attacker's colour, with gravity
            var chunks = NewSystem("Tint_Chunks", sparks.transform, alpha, true);
            main = chunks.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.24f, 0.48f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(3f * power, 8f * power);
            main.startSize = new ParticleSystem.MinMaxCurve(0.14f * power, 0.32f * power);
            main.gravityModifier = 2.2f;
            Burst(chunks, Mathf.RoundToInt(6 * power));
            Cone(chunks, 70f, 0.15f, new Vector3(-25f, 0f, 0f));
            ColorOverLife(chunks, Color.white, Color.white, 0.7f);
            SizeOverLife(chunks, new Keyframe(0f, 1f), new Keyframe(0.6f, 0.8f), new Keyframe(1f, 0f));

            return SaveVfx(sparks.gameObject, name);
        }

        static GameObject BuildThrowVfx(Material add, Material ring)
        {
            // empty root that only owns the lifetime; children whose name starts with "Tint" get the team colour
            var root = NewSystem("VFX_Throw", null, add, false);
            var main = root.main;
            main.duration = 0.6f;
            main.stopAction = ParticleSystemStopAction.Destroy;

            var puff = NewSystem("Tint_Puff", root.transform, ToonSprite("sparkle2"), false);
            main = puff.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.15f, 0.3f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(2f, 6f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.31f);
            Burst(puff, 7);
            Cone(puff, 19f, 0.1f, Vector3.zero);
            ColorOverLife(puff, Color.white, Color.white, 0.3f);
            SizeOverLife(puff, new Keyframe(0f, 1f), new Keyframe(1f, 0f));

            var ringPs = NewSystem("Tint_Ring", root.transform, ToonSprite("slash_circle01"), false);
            main = ringPs.main;
            main.startLifetime = 0.2f;
            main.startSize = 1.24f;
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            var sweep = ringPs.rotationOverLifetime;
            sweep.enabled = true;
            sweep.z = 8f;
            Burst(ringPs, 1);
            ColorOverLife(ringPs, Color.white, Color.white, 0.2f);
            SizeOverLife(ringPs, new Keyframe(0f, 0.2f), new Keyframe(1f, 1f));

            return SaveVfx(root.gameObject, "VFX_Throw");
        }

        static GameObject BuildMissVfx(Material alpha, Material ring)
        {
            var dust = NewSystem("VFX_Miss", null, alpha, false);
            var main = dust.main;
            main.stopAction = ParticleSystemStopAction.Destroy;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.6f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1f, 3.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.45f, 0.8f);
            main.startColor = new Color(0.95f, 0.93f, 0.85f, 0.75f);
            Burst(dust, 9);
            Cone(dust, 65f, 0.2f, new Vector3(-90f, 0f, 0f));
            ColorOverLife(dust, Color.white, Color.white, 0.2f);
            SizeOverLife(dust, new Keyframe(0f, 0.5f), new Keyframe(1f, 1.3f));
            Drag(dust, 0.5f, 0.1f);

            var ringPs = NewSystem("Ring", dust.transform, ring, false);
            main = ringPs.main;
            main.startLifetime = 0.25f;
            main.startSize = 1.8f;
            main.startColor = new Color(1f, 1f, 1f, 0.6f);
            Burst(ringPs, 1);
            ColorOverLife(ringPs, Color.white, Color.white, 0.2f);
            SizeOverLife(ringPs, new Keyframe(0f, 0.2f), new Keyframe(1f, 1f));
            ringPs.GetComponent<ParticleSystemRenderer>().renderMode = ParticleSystemRenderMode.HorizontalBillboard;

            return SaveVfx(dust.gameObject, "VFX_Miss");
        }

        static GameObject BuildSplashVfx(Material alpha, Material ring)
        {
            var drops = NewSystem("VFX_Splash", null, alpha, false);
            var main = drops.main;
            main.duration = 1.2f;
            main.stopAction = ParticleSystemStopAction.Destroy;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.8f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(4f, 8.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.3f);
            main.startColor = new Color(0.85f, 0.96f, 1f, 0.95f);
            main.gravityModifier = 1.8f;
            Burst(drops, 16);
            Cone(drops, 30f, 0.2f, new Vector3(-90f, 0f, 0f));
            ColorOverLife(drops, Color.white, Color.white, 0.7f);
            SizeOverLife(drops, new Keyframe(0f, 1f), new Keyframe(1f, 0.3f));

            for (int i = 0; i < 2; i++)
            {
                var ripple = NewSystem("Ripple" + (i + 1), drops.transform, ring, false);
                main = ripple.main;
                main.startDelay = i * 0.12f;
                main.startLifetime = 0.55f;
                main.startSize = 2.4f + i * 0.9f;
                main.startColor = new Color(0.9f, 0.98f, 1f, 0.8f);
                Burst(ripple, 1);
                ColorOverLife(ripple, Color.white, Color.white, 0.2f);
                SizeOverLife(ripple, new Keyframe(0f, 0.15f), new Keyframe(1f, 1f));
                ripple.GetComponent<ParticleSystemRenderer>().renderMode = ParticleSystemRenderMode.HorizontalBillboard;
            }
            return SaveVfx(drops.gameObject, "VFX_Splash");
        }

        static GameObject BuildBurstVfx(Material add, Material ring, Material star)
        {
            // pick-ups, broken boxes, traps: a ring on the ground and sparks going up, tinted at spawn
            var root = NewSystem("VFX_Burst", null, add, true);
            var main = root.main;
            main.stopAction = ParticleSystemStopAction.Destroy;

            var ringPs = NewSystem("Tint_Ring", root.transform, ring, true);
            main = ringPs.main;
            main.startLifetime = 0.4f;
            main.startSize = 4.4f;
            Burst(ringPs, 1);
            ColorOverLife(ringPs, Color.white, Color.white, 0.25f);
            SizeOverLife(ringPs, new Keyframe(0f, 0.15f, 0f, 4f), new Keyframe(0.4f, 0.8f), new Keyframe(1f, 1f));
            ringPs.GetComponent<ParticleSystemRenderer>().renderMode = ParticleSystemRenderMode.HorizontalBillboard;

            var sparks = NewSystem("Tint_Sparks", root.transform, add, true);
            main = sparks.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.7f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(3f, 8f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.18f, 0.36f);
            main.gravityModifier = 0.6f;
            Burst(sparks, 16);
            Cone(sparks, 35f, 0.5f, new Vector3(-90f, 0f, 0f));
            ColorOverLife(sparks, Color.white, Color.white, 0.5f);
            SizeOverLife(sparks, new Keyframe(0f, 1f), new Keyframe(1f, 0f));

            var stars = NewSystem("Stars", root.transform, star, true);
            main = stars.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 0.8f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(2f, 4.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.4f, 0.65f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = new Color(1f, 0.97f, 0.7f);
            Burst(stars, 5);
            Cone(stars, 40f, 0.4f, new Vector3(-90f, 0f, 0f));
            ColorOverLife(stars, Color.white, Color.white, 0.6f);
            SizeOverLife(stars, new Keyframe(0f, 0.3f), new Keyframe(0.2f, 1f), new Keyframe(1f, 0f));
            var rot = stars.rotationOverLifetime;
            rot.enabled = true;
            rot.z = new ParticleSystem.MinMaxCurve(-6f, 6f);

            return SaveVfx(root.gameObject, "VFX_Burst");
        }

        // ==================================================================== traps / bonus boxes

        static BonusBox BuildBonusBox(Material boxMat, Material strapMat)
        {
            var root = new GameObject("Item_BonusBox");
            var visual = new GameObject("Visual").transform;
            visual.SetParent(root.transform, false);

            // the body takes the bonus colour at runtime; dark straps make it read as a crate
            var body = Primitive(PrimitiveType.Cube, "Body", visual, boxMat);
            body.transform.localPosition = new Vector3(0f, 0.5f, 0f);
            body.transform.localScale = Vector3.one * 0.95f;
            var strapA = Primitive(PrimitiveType.Cube, "StrapA", visual, strapMat);
            strapA.transform.localPosition = new Vector3(0f, 0.5f, 0f);
            strapA.transform.localScale = new Vector3(0.99f, 0.99f, 0.2f);
            var strapB = Primitive(PrimitiveType.Cube, "StrapB", visual, strapMat);
            strapB.transform.localPosition = new Vector3(0f, 0.5f, 0f);
            strapB.transform.localScale = new Vector3(0.2f, 0.99f, 0.99f);

            var box = root.AddComponent<BonusBox>();
            box.body = body.GetComponent<Renderer>();
            box.visual = visual;

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabDir + "/Item_BonusBox.prefab");
            Object.DestroyImmediate(root);
            return prefab.GetComponent<BonusBox>();
        }

        static Trap BuildTrap(Material baseMat, Material spikeMat, Material ringMat)
        {
            var root = new GameObject("Item_Trap");
            var visual = new GameObject("Visual").transform;
            visual.SetParent(root.transform, false);

            var plate = Cylinder("Plate", visual, baseMat);
            plate.localPosition = new Vector3(0f, 0.03f, 0f);
            plate.localScale = new Vector3(1.5f, 0.03f, 1.5f);
            plate.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;

            var ring = Primitive(PrimitiveType.Quad, "WarningRing", visual, ringMat);
            ring.transform.localPosition = new Vector3(0f, 0.08f, 0f);
            ring.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            ring.transform.localScale = Vector3.one * 2.1f;
            ring.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;

            // spikes pop out of the plate when the trap arms (the Spikes object is scaled on Y)
            var spikes = new GameObject("Spikes").transform;
            spikes.SetParent(visual, false);
            spikes.localPosition = new Vector3(0f, 0.06f, 0f);
            for (int i = 0; i < 7; i++)
            {
                float angle = i * 60f * Mathf.Deg2Rad;
                Vector3 pos = i == 6 ? Vector3.zero : new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * 0.42f;
                float height = i == 6 ? 0.55f : 0.4f;
                var spike = Primitive(PrimitiveType.Cube, "Spike" + (i + 1), spikes, spikeMat);
                spike.transform.localPosition = pos + Vector3.up * (height * 0.5f);
                spike.transform.localRotation = Quaternion.Euler(0f, 45f + i * 30f, 0f);
                spike.transform.localScale = new Vector3(0.13f, height, 0.13f);
            }

            var trap = root.AddComponent<Trap>();
            trap.visual = visual;
            trap.spikes = spikes;

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabDir + "/Item_Trap.prefab");
            Object.DestroyImmediate(root);
            return prefab.GetComponent<Trap>();
        }

        static WorldTag BuildItemTag()
        {
            var go = new GameObject("UI_ItemTag", typeof(RectTransform));
            go.layer = LayerMask.NameToLayer("UI");
            ((RectTransform)go.transform).sizeDelta = new Vector2(140f, 48f);

            var label = MakeText("Label", go.transform, "x2", 28, Color.white);
            Anchor(label.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 10f), new Vector2(140f, 34f));
            label.GetComponent<Outline>().effectDistance = new Vector2(2.5f, -2.5f);

            var back = MakeImage("Bar", go.transform, null, new Color(0.04f, 0.05f, 0.08f, 0.85f), new Vector2(86f, 14f));
            back.rectTransform.anchoredPosition = new Vector2(0f, -14f);
            var inner = FullRect("Inner", back.transform);
            inner.offsetMin = new Vector2(2f, 2f);
            inner.offsetMax = new Vector2(-2f, -2f);
            var fill = MakeImage("Fill", inner, null, Color.white, Vector2.zero);
            Stretch(fill.rectTransform);

            var tag = go.AddComponent<WorldTag>();
            tag.label = label;
            tag.fill = fill.rectTransform;
            tag.fillImage = fill;

            var prefab = PrefabUtility.SaveAsPrefabAsset(go, PrefabDir + "/UI_ItemTag.prefab");
            Object.DestroyImmediate(go);
            return prefab.GetComponent<WorldTag>();
        }

        /// <summary>Stack of chips, one per bonus type, that show while that fighter has the bonus.</summary>
        static BonusBar BuildBonusBar(string name, RectTransform hud, Fighter fighter, bool rightAligned, Vector2 position)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = LayerMask.NameToLayer("UI");
            var rt = (RectTransform)go.transform;
            rt.SetParent(hud, false);
            Anchor(rt, new Vector2(0.5f, 1f), position, new Vector2(10f, 40f));

            var bar = go.AddComponent<BonusBar>();
            bar.fighter = fighter;
            bar.rightAligned = rightAligned;
            bar.chips = new RectTransform[Bonus.Count];
            bar.fills = new RectTransform[Bonus.Count];
            for (int i = 0; i < Bonus.Count; i++)
            {
                var type = (BonusType)i;
                Color color = Bonus.Color(type);
                var chip = MakeImage("Chip_" + type, rt, null, new Color(0.04f, 0.05f, 0.08f, 0.85f), new Vector2(156f, 46f));
                chip.rectTransform.pivot = new Vector2(rightAligned ? 1f : 0f, 1f);
                var inner = FullRect("Inner", chip.transform);
                inner.offsetMin = new Vector2(3f, 3f);
                inner.offsetMax = new Vector2(-3f, -3f);
                var fill = MakeImage("Timer", inner, null, new Color(color.r * 0.85f, color.g * 0.85f, color.b * 0.85f, 1f), Vector2.zero);
                Stretch(fill.rectTransform);
                var label = MakeText("Label", chip.transform, Bonus.Label(type), 28, Color.white);
                label.rectTransform.anchorMin = Vector2.zero;
                label.rectTransform.anchorMax = Vector2.one;
                label.rectTransform.offsetMin = label.rectTransform.offsetMax = Vector2.zero;
                label.GetComponent<Outline>().effectDistance = new Vector2(2f, -2f);

                bar.chips[i] = chip.rectTransform;
                bar.fills[i] = fill.rectTransform;
                chip.gameObject.SetActive(false);
            }
            return bar;
        }

        // ==================================================================== animator

        static AnimationClip Clip(string name)
        {
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath(PmrDir + "/Animation/" + name + ".fbx"))
            {
                var clip = o as AnimationClip;
                if (clip != null && !clip.name.StartsWith("__preview")) return clip;
            }
            Debug.LogWarning("[HitMaster] Missing clip " + name);
            return null;
        }

        static AnimatorController BuildAnimator()
        {
            string path = AnimDir + "/AC_Fighter.controller";
            var c = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            if (c == null)
            {
                c = AnimatorController.CreateAnimatorControllerAtPath(path);
            }
            else
            {
                // rebuild in place: deleting and recreating the asset can leave the fighter prefabs
                // pointing at nothing until they are reimported
                foreach (var o in AssetDatabase.LoadAllAssetsAtPath(path))
                    if (o != null && o != c) Object.DestroyImmediate(o, true);
                c.layers = new AnimatorControllerLayer[0];
                c.parameters = new AnimatorControllerParameter[0];
                c.AddLayer("Base Layer");
            }
            c.AddParameter("MoveX", AnimatorControllerParameterType.Float);
            c.AddParameter("MoveZ", AnimatorControllerParameterType.Float);
            c.AddParameter(new AnimatorControllerParameter { name = "ThrowSpeed", type = AnimatorControllerParameterType.Float, defaultFloat = 1f });

            var sm = c.layers[0].stateMachine;
            var loco = c.CreateBlendTreeInController("Locomotion", out BlendTree tree, 0);
            tree.blendType = BlendTreeType.FreeformCartesian2D;
            tree.blendParameter = "MoveX";
            tree.blendParameterY = "MoveZ";
            tree.AddChild(Clip("Idle01"), Vector2.zero);
            tree.AddChild(Clip("Run01FWD"), new Vector2(0f, 1f));
            tree.AddChild(Clip("Run01BWD"), new Vector2(0f, -1f));
            tree.AddChild(Clip("Run01Left"), new Vector2(-1f, 0f));
            tree.AddChild(Clip("Run01Right"), new Vector2(1f, 0f));
            sm.defaultState = loco;

            var hit = sm.AddState("GetHit");
            hit.motion = Clip("GetHit");
            var back = hit.AddTransition(loco);
            back.hasExitTime = true;
            back.exitTime = 0.7f;
            back.hasFixedDuration = true;
            back.duration = 0.15f;

            sm.AddState("Die").motion = Clip("Die01");
            sm.AddState("Victory").motion = Clip("Victory01");
            sm.AddState("Dizzy").motion = Clip("Dizzy");

            // upper body layer so a throw plays on top of running legs
            var upper = new AnimatorStateMachine { name = "UpperBody", hideFlags = HideFlags.HideInHierarchy };
            AssetDatabase.AddObjectToAsset(upper, c);
            var empty = upper.AddState("Empty");
            var thr = upper.AddState("Throw");
            thr.motion = Clip("Throw");
            thr.speedParameterActive = true;
            thr.speedParameter = "ThrowSpeed";
            var done = thr.AddTransition(empty);
            done.hasExitTime = true;
            done.exitTime = 0.8f;
            done.hasFixedDuration = true;
            done.duration = 0.15f;
            upper.defaultState = empty;
            c.AddLayer(new AnimatorControllerLayer
            {
                name = "UpperBody",
                defaultWeight = 1f,
                stateMachine = upper,
                avatarMask = AssetDatabase.LoadAssetAtPath<AvatarMask>(PmrDir + "/Animator/AnimLayer.mask"),
            });
            EditorUtility.SetDirty(c);
            AssetDatabase.SaveAssetIfDirty(c);
            return c;
        }

        // ==================================================================== prefabs

        static GameObject Primitive(PrimitiveType type, string name, Transform parent, Material mat)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = mat;
            return go;
        }

        static Projectile BuildProjectile(string name, Color color, Material blade, Material handle, Material shadow, Material trailMat, Material sparkleMat)
        {
            var root = new GameObject(name);
            var projectile = root.AddComponent<Projectile>();

            var spin = new GameObject("Spin").transform;
            spin.SetParent(root.transform, false);
            spin.localScale = Vector3.one * 1.3f;
            // a chunky cleaver: blade + handle, spinning flat so it reads from the top-down camera
            var b = Primitive(PrimitiveType.Cube, "Blade", spin, blade);
            b.transform.localPosition = new Vector3(0.14f, 0f, 0.04f);
            b.transform.localScale = new Vector3(0.5f, 0.09f, 0.4f);
            b.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            var h = Primitive(PrimitiveType.Cube, "Handle", spin, handle);
            h.transform.localPosition = new Vector3(-0.3f, 0f, -0.08f);
            h.transform.localScale = new Vector3(0.42f, 0.1f, 0.11f);
            h.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;

            var blob = Primitive(PrimitiveType.Quad, "GroundShadow", root.transform, shadow);
            blob.transform.localPosition = new Vector3(0f, -0.96f, 0f);
            blob.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            blob.transform.localScale = Vector3.one * 1.1f;
            blob.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;

            var trailGo = new GameObject("Trail");
            trailGo.transform.SetParent(root.transform, false);
            var trail = trailGo.AddComponent<TrailRenderer>();
            trail.time = 0.2f;
            trail.widthMultiplier = 0.6f;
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

            var sparkles = NewSystem("Sparkles", root.transform, sparkleMat, false);
            var main = sparkles.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.2f, 0.4f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.1f, 0.24f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0f, 0.8f);
            main.startColor = Color.Lerp(color, Color.white, 0.3f);
            var emission = sparkles.emission;
            emission.rateOverDistance = 4f;
            var shape = sparkles.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.2f;
            SizeOverLife(sparkles, new Keyframe(0f, 1f), new Keyframe(1f, 0f));

            projectile.spinVisual = spin;
            projectile.trail = trail;
            projectile.sparkles = sparkles;

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabDir + "/" + name + ".prefab");
            Object.DestroyImmediate(root);
            return prefab.GetComponent<Projectile>();
        }

        static DamagePopup BuildPopupPrefab()
        {
            var go = new GameObject("UI_DamagePopup", typeof(RectTransform));
            var text = AddText(go, "-25", 76, Color.white);
            ((RectTransform)go.transform).sizeDelta = new Vector2(400f, 110f);
            var popup = go.AddComponent<DamagePopup>();
            popup.label = text;
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, PrefabDir + "/UI_DamagePopup.prefab");
            Object.DestroyImmediate(go);
            return prefab.GetComponent<DamagePopup>();
        }

        static Fighter BuildFighter(string name, Team team, string character, Dictionary<Material, Material> matMap,
            RuntimeAnimatorController controller, Projectile projectile, Material flash, Material ringMat, Material starMat, Transform parent, Vector3 position)
        {
            var root = new GameObject(name);
            root.transform.SetPositionAndRotation(position, Quaternion.LookRotation(Arena.Forward(team)));

            var modelPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PmrDir + "/Prefab/" + character + ".prefab");
            var model = (GameObject)PrefabUtility.InstantiatePrefab(modelPrefab, root.transform);
            model.name = "Visual";
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;
            foreach (var r in model.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] != null && matMap.TryGetValue(mats[i], out Material urp)) { mats[i] = urp; changed = true; }
                }
                if (changed) r.sharedMaterials = mats;
            }
            var animator = model.GetComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

            var ring = Primitive(PrimitiveType.Quad, "TeamRing", root.transform, ringMat);
            ring.transform.localPosition = new Vector3(0f, 0.04f, 0f);
            ring.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            ring.transform.localScale = Vector3.one * 2f;
            ring.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;

            // stars circling over the head while stunned
            var stun = NewSystem("StunStars", root.transform, starMat, false);
            stun.transform.localPosition = new Vector3(0f, 2.05f, 0f);
            var stunMain = stun.main;
            stunMain.loop = true;
            stunMain.simulationSpace = ParticleSystemSimulationSpace.Local;
            stunMain.startLifetime = 0.9f;
            stunMain.prewarm = true;
            stunMain.startSize = new ParticleSystem.MinMaxCurve(0.45f, 0.62f);
            stunMain.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            stunMain.startColor = new Color(1f, 0.9f, 0.35f);
            stunMain.maxParticles = 16;
            var stunEmission = stun.emission;
            stunEmission.rateOverTime = 8f;
            var stunShape = stun.shape;
            stunShape.enabled = true;
            stunShape.shapeType = ParticleSystemShapeType.Circle;
            stunShape.radius = 0.5f;
            stunShape.radiusThickness = 0f;
            stunShape.rotation = new Vector3(90f, 0f, 0f);
            var stunVelocity = stun.velocityOverLifetime;
            stunVelocity.enabled = true;
            stunVelocity.space = ParticleSystemSimulationSpace.Local;
            stunVelocity.orbitalY = 5f;
            ColorOverLife(stun, Color.white, Color.white, 0.7f);
            SizeOverLife(stun, new Keyframe(0f, 0f), new Keyframe(0.2f, 1f), new Keyframe(0.8f, 1f), new Keyframe(1f, 0f));
            stun.gameObject.SetActive(false);

            var fighter = root.AddComponent<Fighter>();
            fighter.stunEffect = stun.gameObject;
            fighter.team = team;
            fighter.animator = animator;
            fighter.visual = model.transform;
            fighter.projectilePrefab = projectile;
            fighter.flashMaterial = flash;

            PrefabUtility.SaveAsPrefabAssetAndConnect(root, PrefabDir + "/" + name + ".prefab", InteractionMode.AutomatedAction);
            root.transform.SetParent(parent, true);
            return fighter;
        }

        static AimIndicator BuildIndicator(string name, Transform parent, Mesh mesh, Material mat, float width)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.enabled = false;
            var indicator = go.AddComponent<AimIndicator>();
            indicator.strip = r;
            indicator.width = width;
            return indicator;
        }

        // ==================================================================== scene helpers

        static Transform FindOrCreateRoot(string name)
        {
            var go = GameObject.Find(name);
            if (go == null) go = new GameObject(name);
            return go.transform;
        }

        static Transform FindOrCreateChild(Transform parent, string name)
        {
            var t = parent.Find(name);
            if (t != null) return t;
            t = new GameObject(name).transform;
            t.SetParent(parent, false);
            return t;
        }

        static void DestroyChild(Transform parent, string name)
        {
            var t = parent.Find(name);
            if (t != null) Object.DestroyImmediate(t.gameObject);
        }

        static Transform Box(string name, Transform parent, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go.transform;
        }

        /// <summary>Round island: grid-topped cylinder (resized by Arena) with a sand rim.</summary>
        static Transform Island(string name, Transform parent, Material top, Material shore)
        {
            var island = Cylinder(name, parent, top);
            var rim = Cylinder("Shore", island, shore);
            rim.localScale = new Vector3(1.08f, 1f, 1.08f);
            rim.localPosition = new Vector3(0f, -0.14f, 0f);
            rim.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            return island;
        }

        static Transform Cylinder(string name, Transform parent, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go.transform;
        }

        static void PlaceBox(Transform t, Vector3 position, Vector3 scale)
        {
            t.position = position;
            t.localScale = scale;
        }

        /// <summary>
        /// Finds the closest portrait camera pose where the player always stays on screen and above the thumbs
        /// (taking the sideways camera follow into account), the enemy can never walk off screen, and the
        /// enemy's head stays under the top HUD.
        /// </summary>
        static void FitCamera(Transform vcam, Arena arena)
        {
            var go = new GameObject("__CameraFit");
            var cam = go.AddComponent<Camera>();
            cam.enabled = false;
            cam.aspect = 9f / 16f;
            cam.fieldOfView = CameraFov;
            var rot = Quaternion.Euler(CameraPitch, 0f, 0f);
            go.transform.rotation = rot;
            Vector3 fwd = rot * Vector3.forward;

            float radius = arena.islandRadius, walk = arena.WalkRadius, back = arena.backLimit, k = CameraFollow;
            Vector3 pc = arena.IslandCenter(Team.Player), ec = arena.IslandCenter(Team.Enemy);

            // the player at x is seen by a camera that has slid to k * x
            var playerZone = new List<Vector3>();
            for (int a = 0; a < 360; a += 10)
            {
                float rad = a * Mathf.Deg2Rad;
                playerZone.Add(pc + new Vector3(Mathf.Cos(rad) * walk * (1f - k), 0f, Mathf.Max(Mathf.Sin(rad) * walk, -back)));
            }
            // worst case for the enemy: it stands at one side while the camera has slid to the other
            Vector3 enemySide = ec + Vector3.right * (walk * (1f + k));
            Vector3 enemySideFront = ec + new Vector3(walk * 0.75f * (1f + k), 0f, -walk * 0.66f);
            Vector3 enemyFar = ec + Vector3.forward * radius;
            Vector3 enemyHead = ec + Vector3.forward * back + Vector3.up * 2.4f;
            const float xMin = 0.07f, xMax = 0.93f, yMin = 0.15f, enemyXMax = 0.95f, farYMax = 0.93f, headYMax = 0.87f;

            bool found = false;
            Vector3 best = Vector3.zero;
            for (float d = 6f; d <= 80f && !found; d += 0.25f)
            {
                float bestScore = float.MaxValue;
                for (float lookZ = -16f; lookZ <= 8f; lookZ += 0.1f)
                {
                    go.transform.position = new Vector3(0f, 0f, lookZ) - fwd * d;
                    bool ok = true;
                    float lowest = 1f;
                    foreach (var p in playerZone)
                    {
                        Vector3 v = cam.WorldToViewportPoint(p);
                        if (v.z <= 0f || v.x < xMin || v.x > xMax || v.y < yMin) { ok = false; break; }
                        lowest = Mathf.Min(lowest, v.y);
                    }
                    if (!ok) continue;
                    Vector3 far = cam.WorldToViewportPoint(enemyFar);
                    if (far.z <= 0f || far.y > farYMax) continue;
                    if (cam.WorldToViewportPoint(enemyHead).y > headYMax) continue;
                    if (cam.WorldToViewportPoint(enemySide).x > enemyXMax) continue;
                    if (cam.WorldToViewportPoint(enemySideFront).x > enemyXMax) continue;

                    float score = lowest - yMin; // push everything as low as allowed: biggest player island
                    if (score < bestScore) { bestScore = score; best = go.transform.position; found = true; }
                }
            }
            Object.DestroyImmediate(go);
            if (found) vcam.SetPositionAndRotation(best, rot);
            else Debug.LogWarning("[HitMaster] Could not fit the camera to the arena.");
        }

        // ==================================================================== UI helpers

        static RectTransform FullRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = LayerMask.NameToLayer("UI");
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            return rt;
        }

        static void Anchor(RectTransform rt, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
        }

        static Image MakeImage(string name, Transform parent, Sprite sprite, Color color, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = LayerMask.NameToLayer("UI");
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.sizeDelta = size;
            var img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        static Text AddText(GameObject go, string content, int size, Color color)
        {
            go.layer = LayerMask.NameToLayer("UI");
            var text = go.AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontStyle = FontStyle.Bold;
            text.fontSize = size;
            text.alignment = TextAnchor.MiddleCenter;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            text.color = color;
            text.text = content;
            var outline = go.AddComponent<Outline>();
            outline.effectColor = new Color(0.05f, 0.05f, 0.1f, 0.95f);
            outline.effectDistance = new Vector2(4f, -4f);
            return text;
        }

        static Text MakeText(string name, Transform parent, string content, int size, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return AddText(go, content, size, color);
        }

        static FighterHud BuildHealthBar(string name, RectTransform layer, Fighter fighter, Color color, Vector2 size)
        {
            var back = MakeImage(name, layer, null, new Color(0.04f, 0.05f, 0.08f, 0.85f), size + new Vector2(8f, 8f));
            var inner = FullRect("Inner", back.transform);
            inner.offsetMin = new Vector2(4f, 4f);
            inner.offsetMax = new Vector2(-4f, -4f);
            var chip = MakeImage("Chip", inner, null, Color.white, Vector2.zero);
            Stretch(chip.rectTransform);
            var fill = MakeImage("Fill", inner, null, color, Vector2.zero);
            Stretch(fill.rectTransform);

            var hud = back.gameObject.AddComponent<FighterHud>();
            hud.fighter = fighter;
            hud.fill = fill.rectTransform;
            hud.chip = chip.rectTransform;
            return hud;
        }

        static Image BuildPip(string name, RectTransform parent, Sprite circle, Sprite ring, Vector2 position)
        {
            var pip = MakeImage(name, parent, circle, new Color(0f, 0f, 0f, 0.45f), new Vector2(36f, 36f));
            Anchor(pip.rectTransform, new Vector2(0.5f, 1f), position, new Vector2(36f, 36f));
            MakeImage("Rim", pip.transform, ring, new Color(1f, 1f, 1f, 0.9f), new Vector2(40f, 40f));
            return pip;
        }

        static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0f, 0.5f);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        static VirtualStick BuildStick(string name, RectTransform parent, bool rightSide, Sprite circle, Sprite ring, Color accent, out Image cooldownRing)
        {
            var back = MakeImage(name, parent, circle, new Color(1f, 1f, 1f, 0.14f), new Vector2(300f, 300f));
            var rt = back.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(rightSide ? 1f : 0f, 0f);
            rt.anchoredPosition = new Vector2(rightSide ? -220f : 220f, 250f);
            var group = back.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;
            group.alpha = 0.35f;

            var rim = MakeImage("Rim", rt, ring, new Color(accent.r, accent.g, accent.b, 0.7f), new Vector2(300f, 300f));
            rim.rectTransform.anchoredPosition = Vector2.zero;

            cooldownRing = null;
            if (rightSide)
            {
                cooldownRing = MakeImage("CooldownRing", rt, ring, new Color(1f, 1f, 1f, 0.95f), new Vector2(344f, 344f));
                cooldownRing.type = Image.Type.Filled;
                cooldownRing.fillMethod = Image.FillMethod.Radial360;
                cooldownRing.fillOrigin = (int)Image.Origin360.Top;
                cooldownRing.fillClockwise = true;
                cooldownRing.fillAmount = 1f;
            }

            var knob = MakeImage("Knob", rt, circle, new Color(accent.r, accent.g, accent.b, 0.92f), new Vector2(130f, 130f));
            if (rightSide) MakeImage("Crosshair", knob.transform, ring, new Color(0.1f, 0.08f, 0.05f, 0.8f), new Vector2(70f, 70f));

            return new VirtualStick { baseRect = rt, knob = knob.rectTransform, group = group, radius = 110f };
        }
    }
}
