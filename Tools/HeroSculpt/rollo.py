from sculpt import *
SKIN='3f56bd';DARK='1f2654';TEAL='1fcfc0';TEALD='12998f';YEL='ffc81f';YELD='e09a12';SHIRT='aab6f6';SHIRTD='7684de';WHITE='ffffff';INK='17142b';CLOTH='93a2f4';CLOTHD='6574dc';TONGUE='ff6f91';TOOTH='fff4d6'
def fat(part,side=.05,front=.11,back=.05,y0=.55,h=.34):
    """a rounder belly: the trunk grows around one height, arms and legs stay"""
    p=load(part);H=p.h.copy();b=np.array(p.bones);dom=b[p.bi[np.arange(len(H)),p.bw.argmax(1)]]
    trunk=np.array([d.startswith(('pelvis','spine','neck','head')) for d in dom]);r=np.hypot(H[:,0],H[:,2]);a=np.arctan2(H[:,2],H[:,0]);c=np.sin(a)
    amt=side*(1-c*c)+np.where(c>0,front,back)*c*c
    s=amt*np.exp(-((H[:,1]-y0)/h)**2*1.6);k=np.clip(r/.35,0,1)*s;u=np.stack([H[:,0],0*r,H[:,2]],1)/np.maximum(r,1e-5)[:,None]
    return H+u*np.where(trunk,k,0)[:,None]
def spot(c,r,R,ox,oy,rad,col,t=60,th=.014):
    """a flat round spot on an eyeball"""
    c=np.array(c,float);k=np.sqrt(max(0,1-(ox/r[0])**2-(oy/r[1])**2));p=c+R@np.array([ox,oy,r[2]*k]);n=R@np.array([ox/r[0]**2,oy/r[1]**2,k/r[2]]);n/=np.linalg.norm(n)
    return carve(ell(p,(rad,rad*1.06,th),rot(-np.degrees(np.arcsin(n[1])),np.degrees(np.arctan2(n[0],n[2])),0)),p-.12,p+.12,col,t,h=.007)
def dungarees(h,B,V):
    # ---- dungarees over the big belly: a bib with a pocket, straps with buttons, rolled up below
    bibw=lambda P:np.interp(P[:,1],[.70,.80,1.0],[.30,.225,.185]);top_=lambda P:np.where(P[:,2]>.05,np.where(np.abs(P[:,0])<bibw(P),.985,.735),.76)
    reg=lambda P:np.maximum(P[:,1]-top_(P),.165-P[:,1]);tr=I(off(B,.03),lambda P:np.minimum(np.maximum(np.maximum(P[:,1]-.735,.165-P[:,1]),np.abs(P[:,0])-.60),np.maximum(np.maximum(np.abs(P[:,0])-bibw(P),P[:,1]-.985),np.maximum(-P[:,2],.6-P[:,1]))),.012)
    pants=[carve(tr,(-.65,.1,-.65),(.65,1.1,.75),CLOTH,1150,h=.0135,ang=40)]
    seam=I(off(B,.043),lambda P:np.maximum(np.maximum(np.abs(P[:,1]-.735)-.022,np.abs(P[:,0])-.56),np.where(P[:,2]>.05,bibw(P)-np.abs(P[:,0]),-1.)),.01);pants.append(carve(seam,(-.65,.6,-.65),(.65,.85,.75),CLOTHD,330,h=.0125,ang=45))
    lip=I(off(B,.043),lambda P:np.maximum(np.maximum(np.abs(P[:,1]-.97)-.022,np.abs(P[:,0])-bibw(P)-.012),-P[:,2]),.01);pants.append(carve(lip,(-.35,.85,.1),(.35,1.1,.7),CLOTHD,120,h=.0115,ang=45))
    cuffs=I(off(B,.052),lambda P:np.abs(P[:,1]-.175)-.036,.02);pants.append(carve(cuffs,(-.5,.05,-.4),(.5,.3,.4),CLOTHD,300,h=.013,ang=45))
    k=np.array([(-.13,.655),(.13,.655),(.135,.53),(.09,.47),(-.09,.47),(-.135,.53)]);V0=[]
    pl=flatshape(k*[1,-1]*[1,-1],.035,.012,CLOTH,CLOTHD);pants.append(onfront(pl,'MainBody05',.04,V));lip2=flatshape(np.array([(-.145,.63),(.145,.63),(.145,.675),(-.145,.675)]),.045,.012,CLOTHD);pants.append(onfront(lip2,'MainBody05',.05,V))
    h.cloth('Dungarees',*pants);h.under(lambda P:np.where((P[:,1]>.2)&(P[:,1]<.715)&(np.abs(P[:,0])<.585),-1.,1.))
    # ---- the straps also carry his backpack
    st=[]
    for s in (-1,1):
        pts=curve([around('MainBody05',s*g,y,V) for g,y in ((22,.955),(27,1.02),(38,1.08),(62,1.13),(95,1.13))],12);st.append(carve(I(off(B,.055),path(pts,[.05]),.012),(-.65,.8,-.35),(.65,1.35,.7),YEL,240,h=.0115,ang=40))
        q=around('MainBody05',22*s,.955,V);n=np.array([np.sin(np.radians(26*s)),.12,np.cos(np.radians(26*s))]);st.append(ball(q+n*.055,(.042,.042,.026),DARK,8,5))
    h.cloth('Straps',*st)
def harness(h,B,V):
    st=[]
    for s in (-1,1):
        pts=curve([around('MainBody05',s*g,y,V) for g,y in ((62,1.13),(40,1.06),(38,.95),(50,.83),(74,.73),(100,.68))],16);st.append(carve(I(off(B,.052),path(pts,[.052]),.012),(-.65,.5,-.35),(.65,1.3,.7),YEL,300,h=.0115,ang=40))
    h.cloth('Straps',*st,onfront(ball((0,.55,0),(.024,.03,.012),'27357f',7,4),'MainBody05',.0,V))
def rollo(pants_=True):
    V=fat('MainBody05',front=.135,y0=.52);B=body('MainBody05',V,'fat')
    h=Hero('MainBody05',SKIN,verts=V)
    # ---- a cap one can take off: thick, with a rolled yellow edge and flaps over the ears
    edge=lambda P:P[:,1]-(1.505+.12*P[:,2]);R_=lambda f,lo,hi:I(f,lambda P:np.maximum(lo-edge(P),edge(P)-hi),.02)
    top=U(.06,R_(off(B,.06),.0,9),ell((0,1.60,-.02),(.215,.125,.215)));o=[carve(top,(-.4,1.25,-.4),(.4,1.85,.45),TEAL,360)]
    F=rot(-5.7,0,0);roll=lambda P:np.sqrt((np.sqrt(((P[:,0])/1.02)**2+(P[:,2]+.005)**2)-.243)**2+(edge(P)*1.05)**2)-.04;o.append(carve(roll,(-.42,1.3,-.42),(.42,1.65,.42),YEL,320,h=.0125,ang=50))
    for s in (-1,1):
        flap=I(U(.03,ell((s*.258,1.375,-.06),(.036,.16,.10),rot(0,0,s*-7))),lambda P:P[:,1]-1.5);o.append(carve(flap,(-.45,1.1,-.3),(.45,1.5,.3),TEAL,130,h=.0125));o.append(ball((s*.302,1.315,-.055),(.016,.034,.034),YEL,8,4,(1,0,0)))
    # the horn stands in a ring on the cap; the feelers are springs
    c=curve([(0,1.63,.10),(0,1.80,.23),(0,1.98,.25),(0,2.15,.15)],7);o.append(carve(path(c,[.105,.095,.08,.062,.038,.012],.05),(-.3,1.45,-.1),(.3,2.35,.6),DARK,200).band(lambda x,y,z:y+.12*(z-.2),2.015,None,YEL));o.append(ring((0,1.70,.15),.098,.028,YEL,(0,.75,.66),11,6))
    for s in (-1,1):
        o.append(carve(path(curve([(s*.13,1.63,-.02),(s*.19,1.80,.0),(s*.31,1.90,.04),(s*.39,1.88,.09)],7),[.026,.021,.019]),(-.6,1.45,-.2),(.6,2.05,.4),DARK,110,h=.011));o.append(ball((s*.405,1.875,.1),.058,YEL,9,6))
    h.on('head','Cap',*o)
    # ---- the same face as the Party Monsters': eyes that look everywhere, a crooked row of teeth
    h.wear('Eye03','Mouth03')
    if pants_: dungarees(h,B,V)
    else: harness(h,B,V)
    back=[]
    for s in (-1,1):
        e=ell((s*.185,.77,-.215),(.33,.47,.38),rot(6,s*8,s*-5));half_=lambda P,s=s:.012-P[:,0]*s
        back.append(carve(I(I(e,half_,.05),half((0,.0,1),-.175),.02),(-.7,.1,-.8),(.7,1.4,.2),TEAL,300))
        for (x,y,r) in ((.2,1.02,.085),(.355,.76,.1),(.12,.70,.062),(.22,.47,.085)): back.append(carve(I(off(e,.017),lambda P,x=x*s,y=y,r=r:np.maximum(np.hypot(P[:,0]-x,P[:,1]-y)-r,P[:,2]+.175),.012),(-.7,.1,-.8),(.7,1.4,.2),TEALD,64,h=.012))
        back.append(carve(I(off(e,.03),I(half((0,0,1),-.105),half((0,0,-1),.19),0),.02),(-.8,.1,-.8),(.8,1.4,.2),YEL,170))
    h.on('spine_03','Shell',*back)
    return h
if __name__=='__main__':
    import time;t=time.time();h=rollo();sheet(h,'Rollo_Idle01_0',['front','q','back','match','head','q2'],cols=3,w=440,ht=460);print(time.time()-t,sum(len(p[2].T) for p in h.pieces),[(p[1],len(p[2].T)) for p in h.pieces])
