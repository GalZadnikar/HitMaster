# Hero animation

Open Heroes.blend in Blender 3.6. Use the Action Editor to select a hero and slot.
The mesh is a shared rig reference. Unity supplies the costumes. Keep the Base_
actions intact. Frame 1 is time zero, and throw release is at frame 8.5 at 30 fps.
The preview slows the throw section for comparison.

To bring edited actions back into Unity, save the file and run from the project root

```sh
/Applications/Blender.app/Contents/MacOS/Blender -b Tools/HeroMotion/Heroes.blend -P Tools/HeroMotion/export.py
```

Then use HitMaster > Animation > Bake Blender hero actions in Unity. The bake reads
Temp/HeroMotion and updates existing clip assets in place. It transfers rotations
of the spine, neck_01, arms and hands while keeping source timing, lower body,
root movement and accessory tracks. Save any manual Unity clip edits elsewhere first.

Running author.py with Blender --factory-startup recreates Heroes.blend and the
transfer files from the original project FBXs. This overwrites manual Blender edits.
