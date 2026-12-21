"""Run from the Unity project root with Blender 3.6 -b --factory-startup -P Tools/HeroMotion/author.py."""
import bpy, os, math
from mathutils import Vector, Quaternion, Euler
from math import sin, cos, pi, radians
from pathlib import Path

heroes = ['Chopper','Blaze','Boomer','Prism','Bombo','Frost']
idles = ['Idle01','Idle03','Idle02','Idle01','Idle02','Idle03']
wins = ['Victory01','Victory02','Dance01','Dance02','Victory02','Dance01']
# Chest pitch, bank, turn; right and left reach in armature space (out, forward, up).
# Frame 7.5 is the 250 ms release marker before Fighter applies ThrowSpeed.
throws = [
 # Cleaver: high right guard, diagonal cut, free hand braced.
 [(17,12,-26, .6,-.45,1, .4,1,-.2),(-12,-7,14, .12,1,.08, .55,-.2,-1),
  (-24,-14,26, -.4,.9,-.85, .85,-.35,-.65)],
 # Fire: scoop from the hips and drive both palms forward.
 [(-13,0,0, .85,-.22,-.65, .85,-.22,-.65),(-21,0,0, -.18,1,.13, -.18,1,.13),
  (6,0,0, .42,1,.46, .42,1,.46)],
 # Boomerang: horizontal whip across the body.
 [(1,19,-39, 1,-.86,.12, .15,1,-.5),(-8,12,22, .45,1,.05, 1,-.5,-.4),
  (-9,-14,42, -.85,1,.08, .85,-.65,.18)],
 # Prism: sight down left arm then fan apart.
 [(7,-9,16, .95,.4,.85, -.2,1,-.16),(-4,-5,-9, -.18,1,.13, -.17,1,.12),
  (10,0,0, 1,.5,.38, 1,.5,.38)],
 # Bomb: two-handed overhead heave.
 [(28,0,0, .32,-.5,1, .32,-.5,1),(-7,0,0, .12,.92,.84, .12,.92,.84),
  (-29,0,0, .34,1,-.46, .34,1,-.46)],
 # Ice: left-handed low sweep with high counterbalance.
 [(5,-19,27, 1,.45,.48, .76,-.55,-.85),(-16,-11,-13, .92,-.4,.15, .12,1,-.34),
  (-5,8,-25, 1,-.2,-.25, -.32,1,.48)]
]
bones = ['spine_01','spine_02','spine_03','neck_01','upperarm_r','lowerarm_r','hand_r','upperarm_l','lowerarm_l','hand_l']
scene_path = Path('Tools/HeroMotion')
out = Path('Temp/HeroMotion')
out.mkdir(exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
scene=bpy.context.scene
sources={}
for src in dict.fromkeys(['Throw','GetHit','Die01','Dizzy','Run01FWD','Run01BWD','Run01Left','Run01Right']+idles+wins):
    bpy.ops.import_scene.fbx(filepath=os.path.abspath('Assets/PartyMonsterRumblePBR/Animation/'+src+'.fbx'))
    arm=next(x for x in bpy.context.selected_objects if x.type=='ARMATURE')
    action=arm.animation_data.action
    action.name='Base_'+src
    action.use_fake_user=True
    if not sources:
        rig=arm
    else:
        for obj in list(bpy.context.selected_objects):
            bpy.data.objects.remove(obj,do_unlink=True)
    sources[src]=action

def blend(a,b,t):
    t=max(0,min(1,t))
    return a+(b-a)*t*t*(3-2*t)

def pose(i,src,f,end):
    phase=2*pi*f/end
    wave=sin(phase)
    beat=cos(phase*2)
    guard=[(-9,4,-12),(-16,0,0),(-6,13,-15),(6,-4,8),(-12,0,0),(-5,-9,8)][i]
    arms=[(.42,.78,.28, .5,.8,-.52),(.7,-.45,-.66, .7,-.45,-.66),
          (1,.08,-.28, .83,.54,-.54),(.48,.92,.12, .48,.92,.12),
          (.63,.62,-.72, .63,.62,-.72),(.95,-.64,-.34, .95,-.64,-.34)][i]
    reach=0
    head=0
    if src=='Throw':
        a,b,c=throws[i]
        start=3 if i==1 else 4
        p=[blend(x,y,(f-start)/(7.5-start)) if f<7.5 else blend(y,z,(f-7.5)/3.8) for x,y,z in zip(a,b,c)]
        if i==1:
            # Keep the scoop outside the hips until the palms turn forward.
            p[3]+=sin(pi*max(0,min(1,(f-start)/(7.5-start))))*.26
            p[6]=p[3]
        strength=blend(.54,1,f/3)*blend(1,0,(f-12)/(end-12))
        # Source leans backwards through release. Offset its pitch on the upper body.
        pitch,bank,turn=[x*strength for x in p[:3]]
        pitch-=blend(0,23,f/7)*blend(1,0,(f-8)/6)
        arms=p[3:]
        reach=strength
        head=-bank*.55
    elif src.startswith('Run') or src.startswith('Idle'):
        run=src.startswith('Run')
        pitch,bank,turn=guard
        pitch+=beat*[3,5,2,1,7,1][i]
        bank+=wave*[4,6,9,2,7,10][i]
        turn+=wave*[9,12,6,3,5,9][i]
        head=-bank*.62+wave*4
        reach=([.49,.62,.65,.76,.55,.81] if run else [.63,.48,.56,.67,.54,.63])[i]
        if not run:
            pitch*=.6
            turn*=.65
        arms=list(arms)
        arms[2]+=wave*.24
        arms[5]+=wave*(.24 if i in (3,4) else -.24)
    elif src=='GetHit':
        kick=blend(0,1,f/3)*blend(1,0,(f-3)/10)
        pitch,bank,turn=[v*kick for v in [(8,-14,21),(-22,0,-8),(5,26,-32),(19,-7,0),(-18,8,7),(9,-22,27)][i]]
        reach=kick*.46
        head=-bank*.75
    elif src=='Die01':
        fall=blend(0,1,f/7)
        pitch,bank,turn=[v*fall for v in [(-8,-9,18),(11,6,-13),(2,19,33),(-7,-6,-22),(-14,0,0),(4,-18,-28)][i]]
        reach=.48*fall
        head=bank*.48
    elif src=='Dizzy':
        roll=phase*(2 if i in (1,3) else 1)+i
        pitch=guard[0]+sin(roll)*[6,10,4,3,15,5][i]
        bank=cos(roll)*[10,7,23,5,12,19][i]
        turn=wave*[16,8,23,25,6,12][i]
        head=sin(roll)*14
        reach=.45
    else:
        pitch,bank,turn=guard
        bank+=wave*9
        pitch+=beat*5
        head=-bank*.5
        reach=(.22+.22*cos(phase*3)) if i in (2,4,5) else .08
        if i==4:
            reach*=blend(0,1,abs(f-70)/9)
    return pitch,bank,turn,head,arms,reach

def rotate(name,q):
    bone=rig.pose.bones[name]
    basis=bone.matrix.to_quaternion()
    bone.rotation_quaternion=bone.rotation_quaternion @ basis.inverted() @ q @ basis
    bpy.context.view_layer.update()

def animate(i,src,f,end):
    pitch,bank,turn,head,arms,weight=pose(i,src,f,end)
    for name in bones[:3]:
        rotate(name,Euler(tuple(radians(v/3) for v in (-pitch,bank,turn))).to_quaternion())
    rotate('neck_01',Euler(tuple(radians(v) for v in (pitch*.43,head,-turn*.65))).to_quaternion())
    for side,sign,j in [('r',-1,0),('l',1,3)]:
        x,y,z=arms[j:j+3]
        for part,bend in [('upperarm_',-.17),('lowerarm_',.16)]:
            name=part+side
            bone=rig.pose.bones[name]
            child=rig.pose.bones[('lowerarm_' if part=='upperarm_' else 'hand_')+side]
            target=Vector((sign*(x-bend),-y,z+bend))
            swing=(child.head-bone.head).rotation_difference(target)
            rotate(name,Quaternion().slerp(swing,weight))
        if src=='Throw':
            snap=sin((f-5)*.49)*weight
            rotate('hand_'+side,Quaternion((1,0,0),radians([24,16,12,10,20,19][i]*snap)))

for i,hero in enumerate(heroes):
    for src,base in sources.items():
        if src.startswith(('Idle','Dance','Victory')) and src not in (idles[i],wins[i]):
            continue
        slot='Idle01' if src==idles[i] else 'Victory01' if src==wins[i] else src
        end=round(base.frame_range.y-base.frame_range.x)
        dst=base.copy()
        dst.name=hero+'_'+slot
        dst.use_fake_user=True
        with (out/(dst.name+'.txt')).open('w') as stream:
            print(src,end,file=stream)
            for f in range(end+1):
                rig.animation_data.action=base
                scene.frame_set(f+1)
                before=[rig.pose.bones[n].matrix.to_quaternion() for n in bones]
                animate(i,src,f,end)
                values=[]
                for name,old in zip(bones,before):
                    bone=rig.pose.bones[name]
                    q=bone.matrix.to_quaternion() @ old.inverted()
                    values.extend((q.x,-q.z,q.y,q.w))
                    for k,v in enumerate(bone.rotation_quaternion):
                        curve=dst.fcurves.find(bone.path_from_id('rotation_quaternion'),index=k)
                        curve.keyframe_points.insert(f+1,v,options={'REPLACE'})
                print(' '.join('%.7g'%v for v in values),file=stream)
rig.animation_data.action=bpy.data.actions['Chopper_Throw']
scene.frame_start=1
scene.frame_end=21
scene.frame_set(5)
bpy.context.view_layer.objects.active=rig
rig.select_set(True)
scene.render.fps=30
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str((scene_path/'Heroes.blend').resolve()),compress=True)
