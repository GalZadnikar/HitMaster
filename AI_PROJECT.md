# AI_PROJECT

Read this first when working on this project through MCP.

## Project
- Name (productName / MCP instance): HitMaster
- Path: <path>
- Unity: 6000.3.18f1, URP 17, Input System
- Company: DawnOfPlay
- Bundle ID: com.dawnofplay.hitmaster (set for Android, iOS, Standalone; never change after store release)
- Platform target: Android first (portrait, IL2CPP ARM64)
- Idea in one sentence: 1v1 skillshot duel across water (LoL "Mundo vs Mundo"), twin-stick, vs bot or vs a friend on the same Wi-Fi / hotspot.

## Packages already in
MCP for Unity, Cinemachine 3, Recorder, Timeline, Input System, AI Navigation, Netcode for GameObjects 2.14 (+ Unity Transport)

## Structure
- Assets/_Project/ - all our own content (Scripts/Runtime, Scripts/Editor, Prefabs, Scenes, Art, Audio, UI, VFX, Timeline, ScriptableObjects, Settings)
- Assets/ThirdParty/ - assets copied from AssetVault (do not edit in place)
- Scenes: Assets/_Project/Scenes/Breakwater.unity (art) and Main.unity (prototype)

## Scene layout (Main)
- --- SETUP --- / Managers, Lighting (Directional Light, Global Volume), Cameras (Main Camera + CinemachineBrain, CM_Main)
- Environment, Gameplay (CameraTarget), UI, _Dynamic (runtime-spawned objects)

## Rules
- Namespace: DawnOfPlay.<ProjectName>
- Assets come from AssetVault - check its ASSET_CATALOG first

## Current status / next steps
- Game: HitMaster - 1v1 skillshot duel (LoL "Mundo vs Mundo" style), portrait mobile. Player island at the bottom, enemy island at the top, water between. Namespace DawnOfPlay.HitMaster.
- TWO scenes: `Scenes/Breakwater.unity` = the art-pass scene (Art/Breakwater shaders, materials, prefabs, KayKit props, StageSelector with 3 stages) and `Scenes/Main.unity` = the grey-box prototype. Both have every feature below. Build Settings list ONLY Main.unity (17 Dec) - put Breakwater there before making a phone build if the art version should ship.
- `HitMaster > Build MVP Scene` (Editor/HitMasterBuilder.cs) rebuilds the PROTOTYPE scene from scratch and refuses to run unless Main.unity is open. Never use it on Breakwater.
- `HitMaster > Upgrade Open Scene (champions, best of 3, result screen)` (Editor/HitMasterBuilder.Champions.cs) is additive and safe to re-run on either scene: it creates the champion roster + projectile prefabs (Prefabs/Champions), the ammo bar, respawn picker, result screen, champion screen and menu button, and wires them up. Change the roster numbers/looks there (or on Managers/Champions in the scene).
- Core loop: move (left stick / WASD), aim (right stick: tap = auto-aim, drag = manual, release = fire / mouse: click = auto, hold = aim). Throws use AMMO (Fighter.maxAmmo / reloadTime / fireInterval); both fighters show an ammo bar under their floating health bar (AmmoBar; in multiplayer the other phone's ammo comes in the 30 Hz snapshot), the aim stick still shows the reload ring.
- Match = first to 2 K.O.s (MatchManager.roundsToWin). After a K.O. only the fallen fighter comes back: 5 s wait (respawnDelay) with the champion picker (RespawnPicker), a random safe spot, 2 s blinking + invulnerable (respawnInvulnerability). The other fighter keeps its health. Then the result screen (VictoryScreen + MatchStats: damage, hits, accuracy, boosters, denies, traps hit) with PLAY AGAIN / MENU.
- Champions (Champions.cs: ChampionDef list on Managers/Champions; look = Party Monster part names toggled on the same character, ShotKind decides the throw). Balance rule (17 Dec pass): Chopper is the baseline, anything with an extra effect hits for less. Chopper (straight cleaver, 22 dmg, 3 ammo, 1.2 s reload), Blaze (fireball 16 dmg; leaves ONE small fire pool where it lands on the enemy island, 4 dmg per 0.5 s for 3 s; 2 ammo, 1.8 s), Boomer (boomerang, 13 per pass, 2 ammo, 2.0 s), Prism (bolt 14, fire again to split into shards 16 each; 2 ammo, 1.8 s), Bombo (lobbed bomb 24, area blast; if it hits nothing it hops forward twice for 14 then 8; 2 ammo, 2.2 s), Frost (snowball 14, leaves a line of ice on the enemy island that slows to 55%; 3 ammo, 1.5 s). Fire and ice both use the FirePatch component (tickDamage / slowMultiplier). Selected champion is saved in PlayerPrefs (`hm.champion`). ChampionSelect = menu screen with a close-up camera (CM_Select).
- Breakwater UI skin: Editor/LeagueStyle.cs runs at the end of the upgrade (Breakwater only). It needs one icon per ShotKind (its Icons array) and a portrait sprite named after each champion in Art/Breakwater/LeagueUI - add both when adding a champion, or the upgrade throws.
- Bonuses are per champion (ChampionDef.bonuses). A box belongs to the island it stands on: break your own = bonus from YOUR champion's pool (a type the champion cannot use becomes its Special), break the opponent's = "DENIED!" (nobody gets it, counted in the stats). BonusType: DoubleThrow, RapidFire, Heal, Speed, TripleShot, Damage (+50% damage for 8 s; Prism has it instead of RapidFire, which does nothing for a hero whose second tap splits the bolt), Special (Chopper GIANT, Blaze INFERNO, Boomer MEGA, Prism QUAD, Bombo BIG BOOM).
- Traps stun for 2 s (Trap.stunDuration); trap waves put the same number (1-3, growing with match time) on both islands. Pacing is on ArenaDirector.
- Scripts (Assets/_Project/Scripts/Runtime): Arena, Fighter, Projectile (all shot kinds), FirePatch, Champions, PlayerController, TwinStickInput, AimIndicator (line + lob target ring), EnemyAI (champion aware), MatchManager, MatchStats, ArenaDirector, Trap, BonusBox, Bonus, GameFeel, CameraShake, DamagePopup, FighterHud, AmmoBar, BonusBar, WorldTag, SafeArea, StageSelector, RespawnPicker, VictoryScreen, ChampionSelect.
- Start screen (LobbyMenu): stage arrows (Breakwater), PLAY VS BOT / HOST GAME / JOIN GAME / CHAMPION; MENU button in game; phone back button returns to the menu.
- Local multiplayer (Scripts/Runtime/Net), 1v1 or 2v2: NetSession uses NGO only as the connection + named messages (no NetworkObjects, scene management off). Every fighter is a "seat" (1v1: 2 seats, 2v2: 4) owned by a phone or by a bot that the HOST runs. The phone that plays a fighter moves it (30 Hz snapshots), decides if it was hit/burned/trapped, and respawns it (Respawn carries spot + champion); the host runs traps and boxes, decides box breaks and the result. Joined phones only talk to the host, which passes their messages on to the others (relay). Messages use a "shared map" with the blue team at the bottom; phones on the red team flip (-x, -z), so every phone sees its own team at the bottom. Each phone maps seats to its fighters: you = player, teammate = court.ally, opponents = enemy + court.rival. 2v2 flow: menu set to 2v2 -> HOST opens a waiting room (LobbyMenu host panel: player list + START, Editor/LeagueLobby.cs builds the START button); START with 2 players = both vs 2 bots, 3 = shuffled with one bot partner, 4 = shuffled 2v2. A friend who leaves mid-2v2 is replaced by a host bot (SeatToBot); in 1v1 leaving ends the match. LanDiscovery = UDP broadcast on port 47777 (game port 7777, 2v2 games are named "... (2v2)") + typed-address fallback.
- NetTestDriver command-line flags for a desktop build: -hmhost, -hmteams (host a 2v2 waiting room), -hmstart N (2v2 host presses START at N players), -hmjoin [ip], -hmbot, -hmchamp N, -hmcycle, -hmrematch, -hmquit N, -hmshots dir. Status lines include every seat.
- Editor/AndroidNetworkPermissions adds INTERNET, ACCESS_NETWORK_STATE, ACCESS_WIFI_STATE, CHANGE_WIFI_MULTICAST_STATE to the Gradle manifest on Android builds.
- Tested (17 Dec): bot matches with all champions in the editor; editor (host) vs macOS build (joining) on one Mac - champions, hits, burn, K.O./respawn with champion change, result screen, rematch, leave. 18 Dec: online 2v2 with the editor hosting and 1-3 macOS builds joining (3 players with a bot partner, 4 players, a player quitting mid-match -> bot takes over, rematches, waiting room join/leave) plus 1v1 again. NOT yet tested on real phones.
- Test-build gotchas: build the macOS test player only AFTER switching the active target to StandaloneOSX (from Android it renders black); switch back to Android afterwards. Run the test copies from the Mac's internal disk (e.g. copy the .app to /tmp and write logs there): a freshly built app launched from the external DevDrive hangs on a macOS removable-volume permission prompt. Several test copies on one Mac share PlayerPrefs, so their champions can look odd.
- `_backup_before_online2v2/` = scripts + Breakwater scene before the online 2v2 work. `_backup_before_champions/` in the project root = scripts, scenes and prefabs as they were before the champions update (safe to delete once happy).
- Not done yet: audio, haptics, water-level event (Arena.waterLevel is ready), champion balance pass, test on real Android phones.
