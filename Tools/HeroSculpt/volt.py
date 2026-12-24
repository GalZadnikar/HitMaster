from sculpt import *
SKIN='1fb9d6';COAT='cfd7ec';COATD='a3b0d6';INK='191430';HAIR='dbe2f6';BRASS='e8962e';STEEL='39406b';LENS='fff27d';LENS2='8df3ff';BOLT='ffd21a';GLOVE='2b2f55';WHITE='ffffff';RUBBER='ffc21a';COPPER='e07a35';SILVER='c9d4ec';LEATHER='6b3a22'
def boltshape(s=1.,x=0,y=0):
    p=np.array([(.10,.30),(-.13,-.02),(-.015,-.02),(-.09,-.30),(.15,.055),(.03,.055),(.14,.30)]);return p*s+[x,y]
def onskin(m,part,d,verts=None):
    """lays a flat plate on the front of the body"""
    V=m.V.copy();z0=V[:,2].min()
    for i,(x,y,z) in enumerate(m.V):
        q=surf(part,x,y,verts);V[i,2]=(q if q is not None else 0)+d+(z-z0)
    return Mesh(V,m.T,m.col,m.ang)
def tuft(a,b,c,r0,k=6): return path(curve([a,b,c],k),[r0,r0*.86,r0*.55,.006],.0)
def hair_volt():
    t=[]
    # both sides: three thick strands each, blown outwards and up; the crown stands up like after a shock
    for s in (-1,1):
        t+=[tuft((s*.17,1.34,-.02),(s*.33,1.36,-.04),(s*.46,1.30,-.02),.085),tuft((s*.18,1.42,.0),(s*.36,1.5,-.02),(s*.53,1.5,.02),.095),tuft((s*.16,1.49,-.01),(s*.32,1.64,-.02),(s*.45,1.72,.03),.09),
            tuft((s*.1,1.55,-.03),(s*.2,1.75,-.05),(s*.26,1.9,.0),.08),
            tuft((s*.16,1.4,-.12),(s*.3,1.42,-.24),(s*.42,1.4,-.33),.09),tuft((s*.12,1.5,-.12),(s*.24,1.62,-.24),(s*.33,1.7,-.32),.09),tuft((s*.08,1.36,-.18),(s*.14,1.32,-.33),(s*.2,1.24,-.42),.08)]
    t+=[tuft((0,1.56,-.04),(.02,1.78,-.08),(-.03,1.95,-.05),.08),tuft((0,1.5,-.16),(0,1.62,-.32),(.03,1.72,-.42),.09),tuft((0,1.38,-.19),(0,1.38,-.34),(-.02,1.34,-.46),.09)]
    cap=I(off(body('MainBody03'),.045),lambda P:np.maximum(P[:,2]-np.interp(P[:,1],[1.25,1.45,1.6],[-.04,.03,.12]),1.27-P[:,1]),.03)
    return U(.035,cap,*t)
def goggle(x,y,r,z,lens,px,py,tilt):
    R=rot(0,tilt,0);n=R@np.array([0,0,1.]);c=np.array([x,y,z]);o=[]
    lo=(-.45,1.1,-.1);hi=(.45,1.75,.6)
    o.append(carve(S(cyl(c-n*.06,c+n*.07,r+.03,r+.024,.012),cyl(c+n*.035,c+n*.2,r-.004,r-.004,.0)),lo,hi,BRASS,300,h=.01,ang=32))
    o.append(carve(ell(c+n*.03,(r,r,.028),R),lo,hi,lens,120,h=.01,ang=50))
    q=c+n*.056+R@np.array([px,py,0]);o.append(carve(ell(q,(.026,.026,.012),R),lo,hi,INK,50,h=.007))
    q=c+n*.052+R@np.array([-r*.42,r*.45,0]);o.append(carve(ell(q,(r*.2,r*.13,.01),R@rot(0,0,40)),lo,hi,WHITE,40,h=.006));return [o[0],bare(*o[1:])]
def head_volt(h,B):
    # goggles with two different lenses
    strap=I(off(B,.02),lambda P:np.abs(P[:,1]-1.405-.0*P[:,2])-.034,.008)
    g=[carve(strap,(-.4,1.3,-.4),(.4,1.5,.4),LEATHER,170,h=.012)]
    g+=goggle(-.125,1.415,.122,.225,LENS,.03,-.02,-13);g+=goggle(.13,1.4,.098,.23,LENS2,-.02,.022,15)
    g.append(carve(cone((-.03,1.42,.27),(.05,1.41,.27),.024,.024),(-.2,1.3,.1),(.2,1.5,.4),BRASS,40,h=.01))
    h.on('head','Goggles',*g)
    # the grin
    lipu=lambda x:1.245+.55*x*x*2.2;lipl=lambda x:1.135+1.9*x*x*1.6
    mouth=I(off(B,.012),lambda P:np.maximum(np.maximum(P[:,1]-lipu(P[:,0]),lipl(P[:,0])-P[:,1])*.8,-P[:,2]),.0);m=[carve(mouth,(-.3,1.05,.05),(.3,1.4,.5),INK,220,h=.008)]
    for i in range(6):
        x=(i-2.5)*.062;top=lipu(x)-.014;bot=lipl(x)+.014;z=surf('MainBody03',x,(top+bot)/2);sl=np.degrees(np.arctan((surf('MainBody03',x+.02,1.2)-surf('MainBody03',x-.02,1.2))/.04))
        m.append(carve(box((x,(top+bot)/2,z+.008),(.0275,(top-bot)/2,.02),rot(0,-sl,0),.009),(-.3,1.05,.0),(.3,1.4,.5),WHITE if i!=4 else RUBBER,60,h=.006))
    h.on('head','Grin',bare(*m))
def coat(h,B,col,cold,front=lambda y:np.interp(y,[.2,.55,.95,1.15],[.10,.115,.17,.2])):
    skirt=lambda P:(np.sqrt((P[:,0]/np.interp(P[:,1],[.16,.6,.8],[.485,.41,.36]))**2+((P[:,2]+.02)/np.interp(P[:,1],[.16,.6,.8],[.53,.44,.40]))**2)-1)*.36
    sk=I(I(skirt,lambda P:np.maximum(.2+.03*np.cos(P[:,0]*9)-P[:,1],P[:,1]-.72),.02),lambda P:-1e3*np.ones(len(P)))
    full=U(.05,I(lambda P:B(P)-.03-.014*np.clip((np.abs(P[:,0])-.35)/.2,0,1),lambda P:np.maximum(np.maximum(.36-P[:,1],np.abs(P[:,0])-1.0),P[:,1]-1.125-.1*np.clip(np.abs(P[:,0])-.28,0,1)),.01),sk)
    # the sleeves get wider towards the hand
    cuff=both(cyl((.78,.93,-.03),(1.02,.955,-.03),.155,.185,.02));full=U(.05,full,I(cuff,lambda P:.6-np.abs(P[:,0])))
    slot=lambda P:np.maximum(np.abs(P[:,0])-front(P[:,1]),-P[:,2])
    c=S(full,slot,.02)
    h.cloth('Coat',carve(c,(-1.1,.12,-.65),(1.1,1.25,.65),col,1500,h=.0165,ang=36))
    # lapels and a collar that stands up
    lap=lambda P:np.maximum(np.maximum(np.abs(np.abs(P[:,0])-(front(P[:,1])+.055))-np.interp(P[:,1],[.62,.95,1.1],[.0,.075,.05]),-P[:,2]),np.maximum(.62-P[:,1],P[:,1]-1.13))
    h.cloth('Lapels',carve(I(off(B,.056),lap,.01),(-.5,.55,0),(.5,1.2,.6),cold,260,h=.012))
    col_=lambda P:np.maximum(np.maximum(np.abs((np.sqrt(P[:,0]**2+(P[:,2]+.02)**2)-np.interp(P[:,1],[1.04,1.3],[.3,.36])))-.022,np.abs(P[:,1]-1.13)-(.09+.05*np.clip(-P[:,2]/.3+.2,0,1))),P[:,2]-.17)
    h.on('spine_03','Collar',carve(col_,(-.5,.95,-.5),(.5,1.35,.3),col,420,h=.0125,ang=36))
def hide(h,front=lambda y:np.interp(y,[.2,.55,.95,1.15],[.10,.115,.17,.2]),low=.42):
    """the skin under the coat goes: arms down to the cuffs, back and sides"""
    def g(P):
        x,y,z=np.abs(P[:,0]),P[:,1],P[:,2];arm=(x>.40)&(x<.965)&(y>.6);trunk=(y>low)&(y<1.06)&(x<=.46)&((z<.0)|(x>front(y)+.07));return np.where(arm|trunk,-1.,1.)
    h.under(g)
def volt():
    h=Hero('MainBody03',SKIN,feet=.45);B=body('MainBody03')
    h.on('head','Hair',carve(hair_volt(),(-.65,1.1,-.6),(.65,2.1,.35),HAIR,1000,h=.0135,ang=38))
    head_volt(h,B);coat(h,B,COAT,COATD)
    hide(h)
    # bolt on the chest
    b=boltshape(.82,0,.74);h.cloth('Bolt',onskin(flatshape(b,.03,.01,BOLT),'MainBody03',.012),onskin(flatshape(np.array(b)*1.0+[0,0],.012,.002,INK),'MainBody03',.004))
    # gloves
    gl=I(off(B,.014),lambda P:1.0-np.abs(P[:,0]));cu=both(tor((1.03,.955,-.03),.135,.034,rot(0,0,90)))
    h.cloth('Gloves',carve(gl,(-1.5,.6,-.4),(1.5,1.3,.4),GLOVE,560,h=.014,ang=45),carve(cu,(-1.2,.7,-.3),(1.2,1.2,.3),RUBBER,240,h=.012))
    # two coils on the back
    for s in (-1,1):
        a=np.array([s*.17,.78,-.44]);d=np.array([s*.24,1,-.16]);d/=np.linalg.norm(d);o=[lathe([(0,-.1),(.13,-.1),(.13,.08),(.1,.12),(.055,.12,'8c4a24'),(.047,.62),(0,.62)],9,STEEL,a,d)]
        for i in range(5): o.append(ring(a+d*(.175+i*.085),.068-.004*i,.029,COPPER,d+np.array([.1*s,0,.12]),10,5))
        o.append(ring(a+d*.655,.1,.054,SILVER,d,12,7));o.append(ball(a+d*.71,.055,LENS,7,4,d));h.on('spine_03','Coil '+'LR'[s>0],*o)
    h.on('spine_03','Pack',carve(box((0,.76,-.44),(.2,.21,.11),rot(6,0,0),.05),(-.4,.4,-.8),(.4,1.1,-.1),STEEL,200,h=.013),carve(box((0,.76,-.55),(.1,.12,.03),rot(6,0,0),.015),(-.4,.4,-.8),(.4,1.1,-.1),BOLT,60,h=.01))
    return h
if __name__=='__main__':
    import time;t=time.time();h=volt();sheet(h,'Volt_Idle01_0',['front','q','back','match','head','q2'],cols=3,w=440,ht=460);print(time.time()-t,sum(len(p[2].T) for p in h.pieces),[(p[1],len(p[2].T)) for p in h.pieces])
