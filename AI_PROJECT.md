# AI_PROJECT

Read this first when working on this project through MCP.

## Project
- Name (productName / MCP instance): <ProjectName>
- Path: <path>
- Unity: 6000.3.18f1, URP 17, Input System
- Company: DawnOfPlay
- Bundle ID: com.dawnofplay.<gamename> (all lowercase, no spaces/dashes, e.g. com.dawnofplay.demolitiondrive) - set for Android, iOS, Standalone; never change after store release
- Platform target: <PC / Android / iOS>
- Idea in one sentence: <...>

## Packages already in
MCP for Unity, Cinemachine 3, Recorder, Timeline, Input System, AI Navigation

## Structure
- Assets/_Project/ - all our own content (Scripts/Runtime, Scripts/Editor, Prefabs, Scenes, Art, Audio, UI, VFX, Timeline, ScriptableObjects, Settings)
- Assets/ThirdParty/ - assets copied from AssetVault (do not edit in place)
- Main scene: Assets/_Project/Scenes/Main.unity

## Scene layout (Main)
- --- SETUP --- / Managers, Lighting (Directional Light, Global Volume), Cameras (Main Camera + CinemachineBrain, CM_Main)
- Environment, Gameplay (CameraTarget), UI, _Dynamic (runtime-spawned objects)

## Rules
- Namespace: DawnOfPlay.<ProjectName>
- Assets come from AssetVault - check its ASSET_CATALOG first

## Current status / next steps
- <...>
