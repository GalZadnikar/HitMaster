"""Writes everything the game needs as text files (models/*.txt); HitMaster > Build New Heroes and > Skins > Build hero skins make meshes of them."""
import os,sys,importlib,time
from sculpt import *
OUT=os.path.join(HERE,'models')
def lines(m,part=None,verts=None):
    V,N,T,C=m.split();col=[None]*len(V)
    for t,c in zip(T,C):
        for i in t: col[i]=c
    W=weights(part,V,verts) if part is not None else None;o=[]
    for i in range(len(V)):
        s='%d %d %d %d %d %d %s'%(*np.round(V[i]*1e4),*np.round(N[i]*1e3),str(col[i]).lower())
        if W is not None: s+=''.join(' %d %d'%(b,round(w*1e4)) for b,w in zip(W[0][i],W[1][i]))
        o.append(s)
    return o,['%d %d %d'%tuple(t) for t in T]
def write(name,pieces,part=None,verts=None,keep=None):
    """pieces = [(name, bone or 'cloth' or 'prop', hinge, mesh)]"""
    os.makedirs(OUT,exist_ok=True);L=[];p=load(part) if part else None
    L.append('body %s %d %d'%(part or '-',verts is not None,keep is not None))
    if verts is not None:
        moved=np.nonzero(np.abs(verts-p.h).max(1)>1e-6)[0];L.append(str(len(moved)));L+=['%d %d %d %d'%(i,*np.round(verts[i]*1e4)) for i in moved]
    if keep is not None: L.append(''.join('1' if k else '0' for k in keep))
    L.append(str(len(pieces)));tot=0
    for nm,bone,hinge,m in pieces:
        if hinge is not None: m=m.moved(-np.array(hinge,float))
        a,b=lines(m,p if bone=='cloth' else None,verts);tot+=len(b);L.append('piece %s %s %d %d %d %d %d'%(nm,bone,len(a),len(b),*np.round(np.array(hinge if hinge is not None else (0,0,0))*1e4)));L+=a+b
    open(os.path.join(OUT,name+'.txt'),'w').write('\n'.join(L)+'\n');print(name,'triangles',tot,'pieces',[(q[0],q[1]) for q in pieces],os.path.getsize(os.path.join(OUT,name+'.txt'))//1024,'KB')
def hero(name,h,apart=()):
    """one mesh for each bone and one for all the cloth; what moves by itself stays apart: {piece: hinge}"""
    by={};out=[]
    for bone,nm,m,flag in h.pieces:
        if nm in apart: out.append((nm.replace(' ',''),bone,apart[nm],m));continue
        by.setdefault(bone or 'cloth',[]).append(m)
    names={'head':'Head','spine_03':'Back','pelvis':'Tail','cloth':'Clothes'}
    for bone,ms in by.items(): out.append((names[bone],bone,None,join(*ms)))
    write(name,out,h.part,h.verts,h.keep)
if __name__=='__main__':
    import quill,rollo,buzzy,volt,nikola,wizard,bees,props;what=sys.argv[1:] or ['quill','rollo','buzzy','volt','nikola','wizard','props']
    t=time.time()
    if 'quill' in what: hero('Quill',quill.quill())
    if 'rollo' in what: hero('Rollo',rollo.rollo())
    if 'buzzy' in what: hero('Buzzy',buzzy.buzzy(),{'Wing R':(.05,1.0,-.36),'Wing L':(-.05,1.0,-.36)})
    if 'volt' in what: hero('Volt',volt.volt())
    if 'nikola' in what: hero('Nikola',nikola.nikola())
    if 'wizard' in what:
        # the halves of his book move by themselves
        hero('Wizard',wizard.wizard(),{'Page L':tuple(wizard.BC),'Page R':tuple(wizard.BC)});write('WizardProps',[('Wizard_Wand','prop',None,wizard.wand())])
    if 'props' in what:
        P=lambda n,m:(n,'prop',None,m)
        write('Props',[P('Quill_Dart',props.dart()),P('Quill_Fist',props.fist()),P('Volt_Coil',props.coil()),P('Nikola_Bulb',props.bulb()),P('Buzzy_Bee',bees.bee(False)),P('Buzzy_BeeWing',bees.wing(.42,.15)),P('Buzzy_Sister',bees.bee(True)),P('Buzzy_SisterWing',bees.wing(.5,.2))])
    print('%.0f s'%(time.time()-t))
