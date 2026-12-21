"""Blender 3.6. Source geometry is in the game's rest pose, in metres."""
import bpy, math
from mathutils import Vector
from pathlib import Path
from math import sin,cos,pi
bpy.ops.wm.read_factory_settings(use_empty=True)
temp=Path('Temp')
names=['Chopper','Blaze','Boomer','Prism','Bombo','Frost']
# Shoulder width, waist, depth, glove radius and forearm radius.
profiles=[(.32,.08,.08,.19,.28),(.18,-.16,-.09,.02,-.08),
          (-.11,-.18,-.11,-.08,-.13),(-.17,.03,-.05,-.13,-.17),
          (.23,.29,.16,.12,.17),(-.05,-.23,-.13,-.07,-.12)]
def ease(lo,hi,x):
    t=min(1,max(0,(x-lo)/(hi-lo)))
    return t*t*(3-2*t)
def sculpt(p,index):
    shoulder,waist,depth,glove,forearm=profiles[index]
    x,y,z=p
    u=abs(x)
    body=ease(.24,.54,z)*(1-ease(1.01,1.26,z))*(1-ease(.41,.72,u))
    width=waist+(shoulder-waist)*ease(.66,1.02,z)
    bulk=ease(.49,.85,u)*(forearm+(glove-forearm)*ease(.87,1.11,u))
    return (x*(1+body*width),y*(1+body*depth*(1-ease(.03,.38,y))+bulk),z+(z-.95)*bulk)
for i,(main,detail) in enumerate([(2,2),(6,9),(3,3),(4,8),(5,4),(1,5)]):
    for key in ['MainBody%02d'%main,'Bodypart%02d'%detail]:
        points=[tuple(map(float,line.split())) for line in (temp/(key+'.xyz')).read_text().splitlines()]
        ids=list(map(int,(temp/(key+'.tri')).read_text().split()))
        mesh=bpy.data.meshes.new(key)
        mesh.from_pydata(points,[],[ids[n:n+3] for n in range(0,len(ids),3)])
        obj=bpy.data.objects.new(key,mesh)
        bpy.context.collection.objects.link(obj)
        obj.location.x=i*3
        obj.shape_key_add(name='Original')
        shape=obj.shape_key_add(name=names[i])
        for v in shape.data: v.co=sculpt(v.co,i)
        shape.value=1
        with (temp/(key+'.shape')).open('w') as stream:
            for v in shape.data: print(*v.co,file=stream)

palette=['202339','45476b','98cbed','eefaff','a13d26','fa7136','ffcb42','fff8b6',
         '137069','49dfad','c3ff5a','803cd1','eb8cff','885232','b76836','38c6ff']
mats=[]
for h in palette:
    m=bpy.data.materials.new(h)
    m.diffuse_color=tuple((int(h[k:k+2],16)/255)**2.2 for k in (0,2,4))+(1,)
    mats.append(m)
def paint(c):
    obj=bpy.context.object
    obj.data.materials.append(mats[c])
    group.append(obj)
    return obj
def ball(p,r,c,sub=2):
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=sub,radius=1,location=p)
    obj=paint(c)
    obj.scale=(r,r,r) if isinstance(r,float) else r
    return obj
def rod(a,b,r,c,top=None,n=10):
    v=Vector(b)-Vector(a)
    bpy.ops.mesh.primitive_cone_add(vertices=n,radius1=r,radius2=r if top is None else top,depth=v.length,location=(Vector(a)+Vector(b))*.5)
    paint(c)
    bpy.context.object.rotation_euler=v.to_track_quat('Z','Y').to_euler()
def plate(points,w,c):
    verts=[(x,y,z) for y in (-w,w) for x,z in points]
    n=len(points)
    faces=[tuple(range(n)),tuple(reversed(range(n,2*n)))]
    for j in range(n):
        k=(j+1)%n
        faces.append((j,j+n,k+n,k))
    me=bpy.data.meshes.new('Blade')
    me.from_pydata(verts,[],faces)
    o=bpy.data.objects.new('Blade',me)
    bpy.context.collection.objects.link(o)
    bpy.context.view_layer.objects.active=o
    paint(c)
    import bmesh
    bm=bmesh.new()
    bm.from_mesh(me)
    bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
    bm.to_mesh(me)
    bm.free()
for i,name in enumerate(names+['Ember','Facet','Flake']):
    group=[]
    if i==0:
        rod((0,0,-.17),(0,0,.32),.055,13)
        for z in [-.17,.18,.24]: rod((0,0,z),(0,0,z+.045),.069,6)
        plate([(-.06,.22),(.26,.22),(.34,.30),(.36,.65),(-.045,.605)],.05,1)
        plate([(-.03,.31),(.26,.31),(.30,.60),(-.03,.57)],.052,2)
        plate([(.23,.22),(.33,.25),(.40,.66),(.29,.64)],.054,3)
        rod((.055,-.06,.49),(.055,.06,.49),.034,0)
    elif i==1:
        ball((0,0,-.045),(.18,.18,.17),5)
        for x,y,z,h in [(0,0,.32,.15),(.10,.02,.19,.09),(-.10,-.04,.15,.09)]:
            rod((x,y,-.035),(x-.065,y,z),h,5,0,7)
        for side in (-1,1):
            ball((0,.112*side,-.06),(.115,.087,.119),6)
            rod((0,.14*side,-.05),(.035,.14*side,.125),.09,6,0,6)
            ball((0,.184*side,-.07),(.045,.028,.064),7,1)
    elif i==2:
        plate([(-.055,-.12),(.055,-.12),(.10,.36),(.48,.60),(.50,.70),(.40,.73),(-.044,.48)],.049,8)
        plate([(-.04,-.07),(.035,-.07),(.075,.385),(.46,.61),(.47,.68),(.40,.69),(-.02,.46)],.052,9)
        for j in range(3):
            z=.18+j*.063
            plate([(-.045,z),(.095,z-.032),(.095,z+.007),(-.045,z+.04)],.055,6 if j==1 else 7)
        rod((.044,-.061,.421),(.044,.061,.421),.065,10)
        plate([(.335,.504),(.48,.59),(.505,.69),(.40,.735),(.31,.68)],.055,10)
    elif i==3:
        for sign in (-1,1): rod((0,0,.025),(0,0,sign*.275),.165,12 if sign==1 else 11,0,5)
        rod((0,0,-.02),(0,0,.025),.177,6,.171,5)
        for y in [-.14,.14]: ball((0,y,.02),(.06,.046,.09),3,1)
    elif i==4:
        ball((0,0,0),.224,0,3)
        rod((0,0,-.036),(0,0,.036),.23,1,n=18)
        rod((0,0,.19),(0,0,.267),.097,14,.08)
        rod((0,0,.239),(0,0,.27),.089,6)
        rod((0,0,.26),(.038,0,.343),.022,7)
        rod((.038,0,.343),(.118,0,.375),.022,7)
        ball((.125,0,.38),.047,5,1)
        for j in range(8):
            t=j*pi/4
            ball((.222*cos(t),.222*sin(t),0),.026,6,1)
        for y in [-.21,.21]:
            ball((0,y,0),(.098,.034,.098),6,2)
            ball((0,y*1.1,0),(.064,.029,.064),4,2)
    elif i==5:
        ball((0,0,0),.161,2)
        ball((0,0,.048),(.167,.167,.138),3)
        for j in range(5):
            t=j*2*pi/5
            rod((0,0,-.05),(.215*cos(t),.215*sin(t),.084),.079,15,0,5)
    else:
        ball((0,0,0),(.031,.031,.07),[6,12,3][i-6],1)
    bpy.context.view_layer.update()
    with (temp/(name+'.prop')).open('w') as stream:
        for obj in group:
            obj.data.calc_loop_triangles()
            for tri in obj.data.loop_triangles:
                for idx in reversed(tri.vertices):
                    x,y,z=obj.matrix_world @ obj.data.vertices[idx].co
                    print(x,z,-y,obj.data.materials[0].name,file=stream)
            obj.name=name
            obj.location+=Vector(((i%6)*3,-1.3,1 if i<6 else 1.8))
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(Path('Tools/HeroDesign/Heroes.blend').resolve()),compress=True)
