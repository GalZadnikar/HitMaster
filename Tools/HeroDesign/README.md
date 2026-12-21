# Hero designs

Heroes.blend contains the six body shape keys, matching chest pieces and held props.
The rest meshes retain their original vertex order so Unity can reuse the skinning,
UVs and materials. The prop pivots sit at the handle or the center of the spell.

To regenerate from the profiles and geometry in design.py, use HitMaster > Art >
Export rest meshes for Blender in Unity. From the project root run

```sh
/Applications/Blender.app/Contents/MacOS/Blender -b --factory-startup -P Tools/HeroDesign/design.py
```

This rebuilds Heroes.blend and the transfer files in Temp. Save hand edits separately.
Then use HitMaster > Art > Import Blender hero designs. The importer refreshes
Art/Resources/HeroDesign in place. The source FBX and team materials stay intact.

Fighter applies the new meshes when a champion is selected. Gloves are optional
look parts. The six current outfits leave the hands exposed. HeldWeapon places
the matte props at runtime. Flying projectiles retain their existing visuals.

## Ready poses and spells

The Unity animation restyle pass builds the six final idle loops from the planted
Idle01 stance. Edit the arm controls in HitMasterBuilder.Ready.cs and the weight
shift and breathing period in HitMasterBuilderBodyStyle.cs. Run HitMaster >
Animation > Restyle hero run and idle. This step also runs after a Blender bake.

Chopper now takes the team's projectile mesh directly. Only Boomer and Bombo
use the matte Blender props. The other three hold local-space particle effects.
HitMaster > Art > Bake hand spells and combat particles rebuilds the casting
effects and the throw, hit and KO prefabs from Epic Toon FX textures.
Preview.gif shows the hand effects and slowed release in a front-facing preview.
