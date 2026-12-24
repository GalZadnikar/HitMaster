# Hero sculpting

Makes the looks of the second pack of heroes (Quill, Rollo, Buzzy, Volt), of Volt's skins Nikola and Wizard and of their props: shapes that melt into each other like clay, taken down to a few big facets, on top of the Party Monster bodies. It draws its own preview, in the look of the game, so a design can be judged without Unity.

## First time

- Python 3 with `numpy`, `scipy`, `scikit-image`, `opencv-python`, `Pillow`, `fast-simplification`
- unpack the exported bodies, faces and poses: `tar xzf rig.tgz` (makes the folder `rig/`)
- build the little renderer: `gcc -O3 -march=native -ffast-math -shared -fPIC -o ras.so ras.c -lm`

## Changing a look

1. Change the numbers or colours in `quill.py`, `rollo.py`, `buzzy.py`, `volt.py`, `nikola.py`, `wizard.py` (with his wand), `bees.py` (the small and the big bee) or `props.py` (what they hold and throw).
2. Look at it: `python3 quill.py` writes the picture `q.png` or `o.png`; `python3 team.py` puts all of them side by side in `team.png`.
3. Write it for the game: `python3 export.py quill props` (or without names: everything) writes `models/*.txt`.
4. In Unity: `HitMaster > Build New Heroes (Quill, Rollo, Buzzy, Volt)`, for a skin also `HitMaster > Skins > Build hero skins`. The importer is `Scripts/Editor/HeroSculpt.cs`.
5. New photos for the cards: Play, stay in the menu, `HeroCards.Shoot()` and `HeroCards.ShootSkins()`, stop, `HitMaster > Build Main Menu (GUI Pro)`.

The colours of the bodies themselves come from `Tools/dye_new_bodies.py` (`Bodies2.png`, `Bodies3.png`). The game shows them about half brighter; the preview does the same.

## Good to know

- x = the hero's right, y = up, z = where he looks. He stands at the origin with his arms out.
- `Hero.on(bone, name, mesh)` hangs a piece on one bone, `Hero.cloth(name, mesh)` bends with the body, `Hero.under(shape)` takes the skin away that lies under clothes, so it can't show through.
- Pieces that move by themselves (Buzzy's wings, the pages of the Wizard's book) stay apart: see `apart` in `export.py`.
- Skins share palettes of 256 colours. The first one is full: `Props.txt` alone brings the colours of every prop in it, so a new skin gets a props file of its own (`WizardProps.txt`) and goes into `SkinList2` (`HitMasterBuilderSkinPack4.cs`).
- Quill's quills are dark with white tips on purpose: white ones with dark tips around a brown head look like a feather headdress.
