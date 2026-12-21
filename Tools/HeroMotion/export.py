"""Export edited upper-body actions from Heroes.blend without regenerating them."""
from pathlib import Path
import bpy

bones = ['spine_01','spine_02','spine_03','neck_01','upperarm_r','lowerarm_r','hand_r',
         'upperarm_l','lowerarm_l','hand_l']
idle = ['Idle01','Idle03','Idle02','Idle01','Idle02','Idle03']
victory = ['Victory01','Victory02','Dance01','Dance02','Victory02','Dance01']
scene = bpy.context.scene
rig = next(o for o in scene.objects if o.type == 'ARMATURE')
out = Path(bpy.data.filepath).resolve().parents[2] / 'Temp/HeroMotion'
out.mkdir(parents=True, exist_ok=True)

def sample(action, frame):
    rig.animation_data.action = action
    scene.frame_set(frame)
    return [rig.pose.bones[n].matrix.to_quaternion() for n in bones]

for i, hero in enumerate(['Chopper','Blaze','Boomer','Prism','Bombo','Frost']):
    for slot in ['Idle01','Victory01','Throw','GetHit','Die01','Dizzy','Run01FWD','Run01BWD','Run01Left','Run01Right']:
        src = {'Idle01': idle[i], 'Victory01': victory[i]}.get(slot, slot)
        base = bpy.data.actions['Base_'+src]
        dst = bpy.data.actions[hero+'_'+slot]
        end = round(base.frame_range.y - base.frame_range.x)
        with (out/(dst.name+'.txt')).open('w') as stream:
            print(src,end,file=stream)
            for frame in range(1,end+2):
                values = []
                for old,new in zip(sample(base,frame),sample(dst,frame)):
                    q = new @ old.inverted()
                    values.extend((q.x,-q.z,q.y,q.w))
                print(' '.join('%.7g'%v for v in values),file=stream)
