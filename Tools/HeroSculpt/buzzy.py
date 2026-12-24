from sculpt import *
from rollo import fat
YEL='f4bd08';DARK='38232f';WHITE='ffffff';INK='1d1226';PINK='ff7fa8';GOLD='ffb21a';GEM='ff3d7f';WING='d9f2ff';WINGD='9fd0f5';FUR='f1e6cf';IRIS='46307e'
def bighead(H,part,amt=.05,y0=1.38,h=.2):
    r=np.hypot(H[:,0],H[:,2]);k=np.exp(-((H[:,1]-y0)/h)**2*1.4)*(H[:,1]>1.02)*np.clip((H[:,1]-1.02)/.12,0,1);u=np.stack([H[:,0],0*r,H[:,2]],1)/np.maximum(r,1e-5)[:,None]
    top=np.clip((H[:,1]-1.45)/.15,0,1)*amt*.5;return H+u*(amt*k*np.clip(r/.1,0,1))[:,None]+np.stack([0*r,top,0*r],1)
def bee_eye(s,x,y,z,r,yaw):
    R=rot(-4,s*yaw,s*-4);R0=R
    e=[carve(ell((s*x,y,z),r,R),(-.6,1.0,-.2),(.6,1.9,.6),INK,220,h=.01)]
    f=lambda ox,oy:np.array([s*x,y,z])+R0@np.array([ox,oy,0])
    def on(ox,oy,rad,col,t=60):
        # a flat spot that lies on the eye's front
        k=np.sqrt(max(0,1-(ox/r[0])**2-(oy/r[1])**2));c=np.array([s*x,y,z])+R0@np.array([ox,oy,r[2]*k]);n=R0@np.array([ox/r[0]**2,oy/r[1]**2,k/r[2]]);n/=np.linalg.norm(n)
        yaw_=np.degrees(np.arctan2(n[0],n[2]));pit=-np.degrees(np.arcsin(n[1]));return carve(ell(c,(rad[0],rad[1],.012),rot(pit,yaw_,0)),(-.6,1.0,-.2),(.6,1.9,.6),col,t,h=.007)
    e.append(on(-.028,.042,(.04,.05),WHITE,70));e.append(on(.034,-.052,(.02,.024),WHITE,40));return e
def buzzy():
    V=bighead(fat('MainBody02',side=.02,front=.05,back=.03,y0=.58),'MainBody02',.065);B=body('MainBody02',V,'bee')
    h=Hero('MainBody02',YEL,verts=V,feet=.4)
    # stripes
    st=[]
    for lo,hi in ((.655,.80),(.40,.535)):
        w=lambda P:np.maximum(lo+.012*0-P[:,1],P[:,1]-hi);st.append(carve(I(I(off(B,.022),w,.02),lambda P:np.abs(P[:,0])-.53),(-.6,lo-.05,-.65),(.6,hi+.05,.7),DARK,330,h=.013))
    h.cloth('Stripes',rim(*st))
    # fluffy collar
    fl=[];n=11
    for i in range(n):
        a=2*np.pi*i/n;fl.append(ell((np.sin(a)*.285,1.095-.02*np.cos(a),np.cos(a)*.3),(.1,.088,.1)))
    h.cloth('Collar',rim(carve(U(.03,*fl),(-.5,.9,-.5),(.5,1.3,.55),FUR,620,h=.013,ang=50)))
    # face
    ey=[]
    for s in (-1,1): ey+=bee_eye(s,.142,1.375,.222,(.105,.132,.07),21)
    for s in (-1,1): ey.append(carve(ell((s*.212,1.232,.235),(.052,.034,.02),rot(0,s*40,0)),(-.5,1.1,0),(.5,1.4,.5),PINK,50,h=.007))
    ey.append(carve(path(curve([(-.05,1.262,.312),(-.026,1.236,.324),(0,1.229,.329),(.026,1.236,.324),(.05,1.262,.312)],9),[.012,.013,.012]),(-.2,1.1,.1),(.2,1.4,.5),INK,120,h=.006))
    h.on('head','Face',bare(*ey))
    # antennae and crown
    an=[]
    for s in (-1,1):
        an.append(carve(path(curve([(s*.1,1.6,.06),(s*.13,1.76,.11),(s*.2,1.88,.2),(s*.25,1.89,.29)],8),[.026,.02,.02]),(-.6,1.4,-.2),(.6,2.1,.5),DARK,130,h=.01));an.append(carve(ell((s*.255,1.885,.3),.062),(-.6,1.6,0),(.6,2.1,.6),GOLD,80,h=.012))
    h.on('head','Antennae',*an)
    c=np.array([0,1.665,-.04]);R=rot(-10,0,8)
    def crown(P):
        p=(P-A(*c))@R;r=np.hypot(p[:,0],p[:,2]);a=np.arctan2(p[:,0],p[:,2]);top=.07+.075*np.abs(((a/(2*np.pi)*5)%1)*2-1);R1=.115+.22*np.clip(p[:,1],0,.2);return np.maximum(np.maximum(np.abs(r-R1)-.02,-.03-p[:,1]),(p[:,1]-top)*.62)
    cr=[carve(crown,(-.3,1.55,-.35),(.3,1.95,.25),GOLD,420,h=.008,ang=30)]
    for i in range(5):
        a=2*np.pi*(i+.0)/5+np.pi*0;q=c+R@np.array([np.sin(a+np.pi/5*0)*.15,.155,np.cos(a)*.15]);cr.append(carve(ell(q,.024),q-.05,q+.05,GEM if i==0 else WHITE,40,h=.008))
    h.on('head','Crown',*cr)
    # abdomen with sting
    ab=ell((0,.50,-.5),(.235,.225,.29),rot(-24,0,0));ax=rot(-24,0,0)@np.array([0,0,-1.])
    m=carve(U(.05,ab,cone(np.array((0,.50,-.5))+ax*.24,np.array((0,.50,-.5))+ax*.45,.075,.004)),(-.4,.1,-1.1),(.4,.9,-.1),YEL,360,h=.014)
    q=lambda x,y,z:(np.stack([x,y-.5,z+.5],-1)@ax)
    m=m.band(q,.035,.145,DARK).band(q,.225,None,DARK)
    h.on('pelvis','Abdomen',m)
    # wings
    for s,name in ((1,'Wing R'),(-1,'Wing L')):
        W=[]
        for (cx,cy,rx,ry,rz) in ((.33,.33,.2,.33,-42),(.27,.02,.13,.22,-100)):
            t=np.linspace(0,2*np.pi,15)[:-1];pts=np.stack([np.sin(t)*rx*(1-.18*np.cos(t)),np.cos(t)*ry],1)
            m=flatshape(pts,.035,.014,WING);m=m.moved((0,ry*.9,0)).moved((0,0,0),rot(0,0,rz));W.append(m.moved((.05,1.0+cy*.0,-.36),None))
        w=join(*W);w=w.moved((0,0,0),None)
        w=Mesh((w.V-[0,1.0,-.36])@rot(0,28,0).T+[0,1.0,-.36],w.T,w.col,30)
        h.on('spine_03',name,w if s>0 else w.mirrored())
    return h
if __name__=='__main__':
    import time;t=time.time();h=buzzy();sheet(h,'Buzzy_Idle01_0',['hfront','hq','hback','match','hhead','hq2'],cols=3,w=440,ht=460);print(time.time()-t,sum(len(p[2].T) for p in h.pieces),[(p[1],len(p[2].T)) for p in h.pieces])
