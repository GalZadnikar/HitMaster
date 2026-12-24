from sculpt import *
YEL='ffc916';DARK='38232f';WHITE='ffffff';INK='1d1226';PINK='ff7fa8';GOLD='ffb21a';BOW='ff4f8f';BOWD='d62f70';FUR='f1e6cf';WING='d9f2ff';RED='ff4a4a'
def bee(big):
    """looks along +z, hinged around its middle; about 1 long"""
    q=(lambda a,b:b if big else a);o=[];f=[]
    # one fat drop: the head melts into the trunk, the sting is part of it
    head=ell((0,.05,.2),(.255,.25,.225));trunk=ell((0,-.02,-.12),(.25,.235,.29),rot(12,0,0));ax=rot(12,0,0)@np.array([0,0,-1.]);c=np.array([0,-.02,-.12])
    b=U(.06,head,trunk,cone(c+ax*.25,c+ax*.45,.075,.004));m=carve(b,(-.5,-.5,-.75),(.5,.5,.6),YEL,q(330,760),h=q(.016,.0135),ang=40)
    g=lambda x,y,z:np.stack([x,y+.02,z+.12],-1)@ax;m=m.band(g,-.035,.07,DARK).band(g,.155,.235,DARK).band(g,.30,None,DARK);o.append(m)
    if big: o.append(carve(U(.02,*[ell((np.sin(a)*.235,.03+np.cos(a)*.225,.045-.02*np.cos(a)),.062) for a in np.linspace(0,2*np.pi,13)[:-1]]),(-.4,-.35,-.1),(.4,.4,.2),FUR,520,h=.012,ang=50))
    for s in (-1,1):
        R=rot(-4,s*24,0);e=np.array([s*.115,.075,.365]);r=(.082,.1,.055)
        f.append(carve(ell(e,r,R),(-.4,-.3,.1),(.4,.4,.6),INK,q(70,150),h=.011))
        for ox,oy,rr,t in ((-.02,.032,.032,q(24,50)),(.026,-.038,.016,q(16,30))):
            k=np.sqrt(1-(ox/r[0])**2-(oy/r[1])**2);p=e+R@np.array([ox,oy,r[2]*k]);f.append(carve(ell(p,(rr,rr*1.15,.012),R),(-.4,-.3,.1),(.4,.4,.6),WHITE,t,h=.007))
        # a cross lid over the eye
        lid=I(ell(e,(r[0]*1.17,r[1]*1.14,r[2]*1.25),R),lambda P,s=s,e=e:e[1]+.03+(np.abs(P[:,0])-abs(e[0]))*.62-P[:,1],.008);f.append(carve(lid,(-.4,-.3,.1),(.4,.4,.6),q('e8a800','f0a800'),q(50,110),h=.009))
        f.append(carve(ell((s*.18,-.045,.352),(.036,.024,.018),rot(0,s*36,0)),(-.4,-.3,.1),(.4,.4,.6),PINK,q(24,44),h=.008))
        o.append(carve(path(curve([(s*.07,.27,.23),(s*.09,.4,.27),(s*.16,.47,.35)],q(4,7)),[.02,.015]),(-.4,.1,.1),(.4,.6,.5),DARK,q(40,90),h=.009));o.append(ball((s*.165,.475,.36),.042,GOLD,q(6,8),q(4,5)))
    if big:
        # a grumpy mouth and a bow
        f.append(carve(path(curve([(-.05,-.075,.412),(0,-.05,.424),(.05,-.075,.412)],7),[.012]),(-.2,-.2,.2),(.2,.1,.6),INK,80,h=.006))
        for s in (-1,1):
            o.append(carve(ell((s*.125+.0,.335,.12),(.105,.075,.05),rot(0,0,s*24)),(-.4,.1,-.1),(.4,.6,.4),BOW,120,h=.011));o.append(carve(ell((s*.085,.285,.13),(.04,.075,.03),rot(0,0,s*-28)),(-.4,.1,-.1),(.4,.6,.4),BOWD,60,h=.01))
            for z in (.02,-.16): o.append(carve(path(curve([(s*.12,-.2,z),(s*.17,-.29,z+.02),(s*.15,-.36,z+.05)],5),[.034,.03,.026]),(-.4,-.5,-.4),(.4,0,.3),DARK,60,h=.011))
        o.append(ball((0,.32,.14),(.045,.045,.045),BOWD,8,5))
    else: f.append(carve(path(curve([(-.04,-.06,.41),(0,-.085,.42),(.04,-.06,.41)],5),[.011]),(-.2,-.2,.2),(.2,.1,.6),INK,44,h=.007))
    return join(*o,bare(*f))
def wing(L_,W,n=13):
    """points to +x, lies flat, hinged at the origin"""
    t=np.linspace(0,2*np.pi,n+1)[:-1];k=.5-.5*np.cos(t);pts=np.stack([k*L_,np.sin(t)*W*(.45+.75*k)],1);m=flatshape(pts,.026,.009,WING,'9fd0f5');v=[path([(L_*.06,0,-.02),(L_*.5,W*.12,-.02),(L_*.82,W*.3,-.02)],[.011,.008,.004]),path([(L_*.06,0,-.02),(L_*.5,-W*.2,-.02),(L_*.75,-W*.45,-.02)],[.011,.008,.004])]
    vv=[carve(q,(-.1,-W*2,-.1),(L_*1.2,W*2,.1),'9fd0f5',36,h=.007) for q in v];m=join(m,*vv);R=rot(90,0,0);return Mesh(m.V@R.T,m.T,m.col,30)
def scene(m,at=(0,0,0),s=1.):
    sc=Scene();V,N,T,C=m.split();sc.add(V*s+np.array(at),N,T,np.array([lin(hexc(c)) for c in C]));return sc
def tomesh(sc,m,R=None,at=(0,0,0),s=1.,mirror=False,flag=1):
    if mirror: m=m.mirrored()
    V,N,T,C=m.split();R=np.eye(3) if R is None else R;ink,o=outline(V,N,T,C,flag);sc.add(V@R.T*s+np.array(at),N@R.T,T,np.array([lin(hexc(c)) for c in C]),ink,hull=o@R.T)
if __name__=='__main__':
    ims=[]
    for big in (False,True):
        b=bee(big);w=wing(.42 if not big else .5,.15 if not big else .2);print(len(b.T),len(w.T));sc=Scene();tomesh(sc,b)
        for s in (1,-1): tomesh(sc,w,rot(0,0,s*24),(s*.06,.2,.0),1,s<0)
        for eye in ((-.6,.35,2.6),(2.4,.6,1.1),(1,1.5,-2.2),(0,2.6,-1.4)): ims.append(sc.shot(eye,(0,.05,0),30,400,360))
    W=Image.new('RGB',(1600,720))
    for i,im in enumerate(ims): W.paste(im,((i%4)*400,(i//4)*360))
    W.save('o.png')
