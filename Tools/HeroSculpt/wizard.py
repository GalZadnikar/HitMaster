"""Volt's skin Wizard: what is left of a mad scientist who took up magic. Crooked hat with stars, wide sleeves, bottles on the belt,
curled shoes, an open book that floats behind him, and a root with a crystal in its claws for a wand."""
from sculpt import *
from volt import tuft
SKIN='1fb9d6';HAIR='dbe2f6';WHITE='ffffff';INK='191430';GOLD='ffb92e';GOLDD='d98a14';WOOD='a8622e';WOODD='7a3f1c';LEATHER='6b3a22'
ROBE='8c2468';NIGHT='35246e';HAT='7a1f66';LINING='2a1640';MAGIC='ff4fb4';MAGICD='d11c86';MAGICL='ffc4ea';PAGE='fff0cc';PAGED='d9bd86';TEXT='8a5a34';COVER='1f8f8a';IRIS='ffb41f';GLASS='cfeff5'
def star(r,inner=.46,n=5,turn=0.):
    """the outline of a star with a point on top"""
    a=np.arange(n*2)*np.pi/n+np.radians(turn);q=np.where(np.arange(n*2)%2==0,r,r*inner);return np.stack([np.sin(a)*q,np.cos(a)*q],1)
def gem(r,thick,col,inner=.46,back=True,n=5):
    """a star folded like paper: every point has a light and a dark side"""
    p=star(r,inner,n);n=len(p);V=[(x,y,0) for x,y in p]+[(0,0,thick)]+([(0,0,-thick*.5)] if back else []);T=[(i,n,(i+1)%n) for i in range(n)]+([(i,(i+1)%n,n+1) for i in range(n)] if back else [])
    m=Mesh(np.array(V,float),np.array(T),col,8);f=m.V[m.T[0]];return m if np.cross(f[1]-f[0],f[2]-f[0])[2]>0 else Mesh(m.V,m.T[:,::-1],col,8)
def plate(r,col=GOLD,side=GOLDD,thick=.034,bev=.011): return flatshape(star(r),thick,bev,col,side)
def stick(m,f,o,to,lift=.004,turn=0.,up=(0,1,0)):
    """lays a plate (it looks along +z) on the surface of 'f', where a line from 'o' towards 'to' meets it"""
    o=np.array(o,float);d=np.array(to,float)-o;d/=np.linalg.norm(d);t=0.
    for _ in range(90):
        q=float(f(A(*(o+d*t))[None])[0])
        if q<.0008: break
        t+=q*.7
    p=o+d*t;e=.012;n=np.array([float(f(A(*(p+k))[None])[0]-f(A(*(p-k))[None])[0]) for k in np.eye(3)*e]);n/=np.linalg.norm(n)
    u=np.cross(np.array(up,float),n);u/=np.linalg.norm(u);w=np.cross(n,u);R=np.stack([u,w,n],1)@rot(0,0,turn);return m.moved(p+n*lift,R)
def taper(P,rad,col,k=6):
    """a rope that gets thinner"""
    P=np.array(P,float);n=len(P);rad=np.interp(np.linspace(0,1,n),np.linspace(0,1,len(rad)),rad);m=rope(P,1.,col,k);i=np.repeat(np.arange(n),k);V=m.V.copy();V[:n*k]=P[i]+(V[:n*k]-P[i])*rad[i][:,None];m.V=V;return m
# ---- the hat: pushed back, so his face stays free; the tip hangs over to his left, away from the wand
HC=np.array([0,1.535,-.04]);HR=rot(-13,0,5)
def hat_cone():
    way=curve([(0,-.02,0),(0,.17,0),(-.02,.36,-.03),(-.11,.53,-.07),(-.27,.60,-.09),(-.42,.50,-.08)],13)
    c=path(way,[.285,.257,.20,.142,.094,.03],.03)
    # it has been sat on: two folds
    return U(.05,c,ell((.0,.215,-.005),(.258,.045,.25),rot(5,0,9)),ell((-.045,.40,-.035),(.186,.04,.18),rot(-4,0,-13)))
def brim(n=22):
    """narrower at the sides, because of the wand; the edge goes up and down a little"""
    V=[];T=[];C=[];rows=[(.45,.0,HAT),(.70,.024,HAT),(.925,.024,GOLD),(1.,.004,GOLD),(1.,-.012,GOLD),(.925,-.026,LINING),(.45,-.022,None)]
    for i in range(n):
        a=2*np.pi*(i+.5)/n;R=np.hypot(np.sin(a)*.455,np.cos(a)*.50)+.012*np.cos(3*a+.7)
        for q,dy,_ in rows: k=q*q;V.append((np.sin(a)*R*q,.05*k*np.cos(2*a+np.pi)+.02*k*np.sin(3*a+.4)-.03*k+dy,np.cos(a)*R*q))
    m=len(rows)
    for i in range(n):
        j=(i+1)%n
        for k in range(m-1): a,b,e,f=i*m+k,j*m+k,i*m+k+1,j*m+k+1;T+=[(a,b,f),(a,f,e)];C+=[rows[k][2]]*2
    b=Mesh(np.array(V),np.array(T),np.array(C,object),44);t=b.V[b.T[0]];return b if np.cross(t[1]-t[0],t[2]-t[0])[1]>0 else Mesh(b.V,b.T[:,::-1],b.col,b.ang)
def hat(h):
    c=hat_cone();L_=lambda m:m.moved(HC,HR);lo,hi=(-.62,-.16,-.6),(.62,.78,.6);w=lambda *p:HC+HR@np.array(p,float);up=HR@np.array([0,1.,0])
    o=[L_(carve(I(c,lambda P:-.006-P[:,1]),lo,hi,HAT,330,h=.0135,ang=40)),L_(brim()),L_(carve(I(off(c,.02),lambda P:np.abs(P[:,1]-.062)-.036,.006),lo,hi,NIGHT,130,h=.012,ang=45))]
    f=at(c,HC,HR);o.append(stick(plate(.09),at(off(c,.02),HC,HR),w(0,.07,.8),w(0,.07,0),.012,up=up))
    # stars of different sizes, never in rows
    for a,y,r,t in ((38,.235,.056,14),(-44,.19,.044,-20),(8,.335,.04,8),(118,.2,.056,10),(178,.27,.066,-12),(-118,.22,.05,25),(150,.42,.038,0),(75,.36,.036,30)):
        q=np.radians(a);o.append(stick(gem(r,.024,GOLD),f,w(np.sin(q)*.8,y+.05,np.cos(q)*.8),w(-.03,y,-.02),.004,t,up))
    # one more on a thread at the tip
    tip=w(-.42,.50,-.08);o.append(rope([tip,tip+[-.012,-.12,0]],.009,GOLDD,3));o.append(gem(.078,.03,GOLD).moved(tip+[-.012,-.18,0],rot(0,-12,0)))
    h.on('head','Hat',*o)
def hair():
    """a mane: whoever looks at him from above and behind has to see hair under the hat, not a row of teeth"""
    t=[ell((0,1.215,-.27),(.33,.135,.25),rot(-14,0,0))]
    for s in (-1,1):
        t+=[ell((s*.27,1.255,-.10),(.19,.13,.23),rot(0,0,s*-14)),tuft((s*.19,1.36,.03),(s*.32,1.362,.05),(s*.455,1.30,.09),.066),tuft((s*.24,1.28,.02),(s*.37,1.22,.03),(s*.485,1.10,.05),.085),
            tuft((s*.27,1.27,-.12),(s*.42,1.19,-.17),(s*.545,1.04,-.22),.105),tuft((s*.22,1.24,-.26),(s*.34,1.13,-.41),(s*.41,.97,-.52),.115)]
    t+=[tuft((.06,1.24,-.32),(.09,1.125,-.49),(.11,.995,-.58),.12),tuft((-.08,1.24,-.32),(-.12,1.11,-.485),(-.15,.975,-.565),.12)]
    cap=I(off(body('MainBody03'),.035),lambda P:np.maximum(P[:,2]-np.interp(P[:,1],[1.2,1.35,1.5],[-.07,-.0,.05]),1.24-P[:,1]),.03)
    return U(.05,cap,*t)
def face(h,B):
    f=[];lo,hi=(-.4,1.1,.0),(.4,1.7,.6)
    # two eyes that are not quite the same size, wide awake
    for s,r,y in ((1,.110,1.382),(-1,.096,1.378)):
        x=s*.108;z=surf('MainBody03',x,y)-.034;R=rot(0,s*17,0);c=np.array([x,y,z]);g=lambda ox,oy,q:c+R@np.array([ox,oy,.058*np.sqrt(max(0,1-(ox/r)**2-(oy/(r*1.06))**2))+q])
        f.append(carve(ell(c,(r,r*1.06,.058),R),lo,hi,WHITE,96,h=.0095))
        f.append(carve(ell(g(-s*.018,-.006,0),(r*.57,r*.61,.013),R),lo,hi,IRIS,48,h=.007))
        f.append(gem(r*.42,.002,INK,.5,False).moved(g(-s*.018,-.006,.0135),R))
        f.append(carve(ell(g(-s*.018+.026,.028,.014),(.017,.019,.007),R),lo,hi,WHITE,22,h=.005))
        lid=I(ell(c,(r*1.12,r*1.17,.070),R),lambda P,s=s,y=y,r=r:y+r*.66+(P[:,0]*s-.108)*(.30 if s>0 else -.05)-P[:,1],.01);f.append(carve(lid,lo,hi,'179ab8',60,h=.0085))
    # eyebrows like two startled birds
    for s,k in ((1,.036),(-1,.004)):
        f.append(carve(U(.02,path(curve([(s*.035,1.487+k,.30),(s*.11,1.525+k,.285),(s*.20,1.515+k,.225),(s*.29,1.538+k,.175)],8),[.03,.037,.031,.004]),tuft((s*.15,1.52+k,.26),(s*.22,1.50+k,.22),(s*.29,1.48+k,.20),.026)),(-.4,1.35,.0),(.4,1.75,.5),HAIR,120,h=.0085))
    nose=carve(U(.03,cone((0,1.335,.25),(0,1.295,.315),.03,.05),ell((0,1.29,.33),(.058,.05,.05))),(-.2,1.15,.1),(.2,1.5,.5),SKIN,90,h=.0095)
    # the grin he always has, one tooth is gold
    lipu=lambda x:1.215+.55*x*x*2.2;lipl=lambda x:1.11+1.9*x*x*1.6;m=[]
    m.append(carve(I(off(B,.012),lambda P:np.maximum(np.maximum(P[:,1]-lipu(P[:,0]),lipl(P[:,0])-P[:,1])*.8,-P[:,2]),.0),(-.3,1.03,.05),(.3,1.4,.5),INK,160,h=.008))
    for i in range(6):
        x=(i-2.5)*.062;top=lipu(x)-.014;bot=lipl(x)+.014;z=surf('MainBody03',x,(top+bot)/2);sl=np.degrees(np.arctan((surf('MainBody03',x+.02,1.18)-surf('MainBody03',x-.02,1.18))/.04))
        m.append(carve(box((x,(top+bot)/2,z+.008),(.0275,(top-bot)/2,.02),rot(0,-sl,0),.009),(-.3,1.03,.0),(.3,1.4,.5),WHITE if i!=4 else GOLD,44,h=.006))
    h.on('head','Face',nose,bare(*f),bare(*m))
HEM=.15
def robe(B):
    skirt=lambda P:(np.sqrt((P[:,0]/np.interp(P[:,1],[.1,.6,.8],[.52,.41,.36]))**2+((P[:,2]+.02)/np.where(P[:,2]>0,np.interp(P[:,1],[.1,.6,.8],[.47,.43,.395]),np.interp(P[:,1],[.1,.6,.8],[.56,.435,.395])))**2)-1)*.36
    sk=I(skirt,lambda P:np.maximum(HEM-P[:,1],P[:,1]-.72),.02)
    trunk=I(lambda P:B(P)-.034-.014*np.clip((np.abs(P[:,0])-.35)/.2,0,1),lambda P:np.maximum(np.maximum(.36-P[:,1],np.abs(P[:,0])-.85),P[:,1]-1.09-.1*np.clip(np.abs(P[:,0])-.28,0,1)),.01)
    # wide sleeves: they hang down when his arms are out
    def bell(P,t=0.,x0=.5,x1=1.045):
        x=np.abs(P[:,0]);r=np.interp(x,[.5,.78,1.045],[.13,.185,.262])-t;yc=.957-np.interp(x,[.5,.78,1.045],[0,.02,.07]);return np.maximum(np.sqrt((P[:,1]-yc)**2+(P[:,2]+.03)**2)-r,np.maximum(x-x1,x0-x))
    full=U(.05,trunk,sk,bell);return S(full,lambda P:bell(P,.036,.955,1.3),.0),lambda P:bell(P,.03,.93,.962)
def dress(h,B):
    r,inner=robe(B);m=carve(r,(-1.12,.08,-.68),(1.12,1.25,.68),ROBE,980,h=.0165,ang=36);front=lambda y:np.interp(y,[.1,.6,1.0],[.185,.095,.12])
    m=m.paint(lambda x,y,z:np.where(z>.05,front(y)-np.abs(x),-1.),NIGHT).band(lambda x,y,z:np.where(z>.05,np.abs(x)-front(y),9.),-.0,.026,GOLD)
    m=m.band(lambda x,y,z:y,None,HEM+.05,GOLD).band(lambda x,y,z:np.abs(x),1.01,None,GOLD);edge=lambda x,z:.84+.12*np.clip(np.abs(x)-.16,0,.5)+.05*np.clip(z/.3,-.6,1)
    # under the cape there is no robe, and the sleeves start thinner: nothing comes through when he lifts his arms
    m=m.cut(lambda x,y,z:np.abs(x),.585).cut(lambda x,y,z:y-edge(x,z),.035);c=m.V[m.T].mean(1);gone=(np.abs(c[:,0])<.585)&(c[:,1]>edge(c[:,0],c[:,2])+.035);v=m.V
    t=np.clip((.70-np.abs(v[:,0]))/.10,0,1)*((np.abs(v[:,0])>.5)&(v[:,1]>.6));v[:,1]+=(.945-v[:,1])*.14*t;v[:,2]+=(-.03-v[:,2])*.14*t;h.cloth('Robe',Mesh(v,m.T[~gone],m.col[~gone],m.ang));h.cloth('Lining',carve(inner,(-1.12,.5,-.5),(1.12,1.4,.5),LINING,48,h=.02))
    # a short cape over the shoulders
    c=off(r,.032)
    cape=I(c,lambda P:np.maximum(np.maximum(edge(P[:,0],P[:,2])-P[:,1],np.abs(P[:,0])-.60),P[:,1]-1.13),.012);h.cloth('Cape',carve(cape,(-.75,.7,-.6),(.75,1.25,.6),NIGHT,330,h=.0145,ang=36).band(lambda x,y,z:y-edge(x,z),None,.028,GOLD))
    top=lambda z:1.13+.05*np.clip(-z/.3,0,1);col=lambda P:np.maximum(np.abs(np.sqrt(P[:,0]**2+(P[:,2]+.01)**2)-np.interp(P[:,1],[1.02,1.16],[.335,.36]))-.026,np.maximum(P[:,1]-top(P[:,2]),1.04-P[:,1]))
    h.on('spine_03','Collar',carve(col,(-.5,.95,-.5),(.5,1.3,.45),ROBE,170,h=.0125,ang=36).band(lambda x,y,z:y-top(z),-.032,None,GOLD))
    h.cloth('Clasp',stick(plate(.096,thick=.045),c,(0,.955,1),(0,.955,0),.012),stick(ball((0,0,0),(.032,.032,.022),MAGIC,7,4),c,(0,.957,1),(0,.957,0),.035))
    for y,q,t in ((.755,.05,10),(.44,.058,-12),(.295,.042,14)): h.cloth('Stars',stick(gem(q,.02,GOLD),r,(.03*np.sign(t),y,1),(.03*np.sign(t),y,0),.004,t))
    # belt with a buckle and three bottles
    belt=carve(I(off(r,.02),lambda P:np.abs(P[:,1]-.575)-.042,.008),(-.6,.45,-.65),(.6,.7,.65),LEATHER,190,h=.0145,ang=40);bk=S(box((0,0,0),(.082,.066,.017),None,.012),box((0,0,0),(.048,.034,.05)),.004)
    h.cloth('Belt',belt,stick(carve(bk,(-.12,-.1,-.05),(.12,.1,.05),GOLD,90,h=.0095),off(r,.02),(0,.575,1),(0,.575,0),.008))
    def flask(at_,big,col):
        q=[(0,-.115),(.05,-.115,col),(.088,-.065),(.085,-.02,GLASS),(.032,.04),(.032,.075),(.044,.08),(.044,.098),(.027,.1,WOOD),(.027,.135),(0,.135)] if big else [(0,-.12),(.046,-.12,col),(.048,.0,GLASS),(.03,.03),(.03,.05),(.04,.055),(.04,.072),(.025,.074,WOOD),(.025,.108),(0,.108)]
        return lathe(q,7,col,at_,(at_[0]*.35,1,at_[2]*.25-.05),ang=46)
    def hip(deg,y,out):
        d=np.array([np.sin(np.radians(deg)),0,np.cos(np.radians(deg))]);o=d*1.2+[0,y,0];t=0
        while float(r(A(*(o-d*t))[None])[0])>.002 and t<1.2: t+=.01
        return o-d*t+d*out
    h.cloth('Flasks',flask(hip(-52,.47,.075),True,MAGIC),flask(hip(-77,.475,.055),False,'35d0c0'),flask(hip(58,.47,.06),False,'ffc42e'))
    # shoes with tips that turn up, and a bell on each
    sh=[]
    for s in (-1,1): sh+=[carve(U(.05,ell((s*.2,.07,.05),(.112,.085,.19)),path(curve([(s*.2,.065,.05),(s*.207,.06,.28),(s*.214,.09,.44),(s*.22,.19,.515)],9),[.085,.078,.052,.022])),(-.5,-.05,-.3),(.5,.32,.65),COVER,130,h=.0135),ball((s*.221,.232,.525),.044,GOLD,7,5)]
    h.cloth('Shoes',*sh)
# ---- the open book that floats behind him. Its pages look up and back: that is what the player sees all match long
BC=np.array([0,.79,-.70]);TILT=44.;Vee=15.
def book_frame():
    e=np.radians(TILT);n=np.array([0,np.sin(e),-np.cos(e)]);s=np.array([0,np.cos(e),np.sin(e)]);return np.stack([np.cross(s,n),s,n],1)      # its right, up the page, out of the page
def loft(prof,h0,cols,cap):
    """a profile (across, out) drawn along the spine"""
    n=len(prof);p=np.array(prof,float);ccw=(p[:,0]*np.roll(p[:,1],-1)-np.roll(p[:,0],-1)*p[:,1]).sum()>0;V=[(x,y,z) for y in (-h0,h0) for x,z in prof];T=[];C=[]
    for i in range(n): j=(i+1)%n;T+=[(i,j,n+j),(i,n+j,n+i)];C+=[cols[i]]*2
    for t in ear(p if ccw else p[::-1]):
        t=tuple(t) if ccw else tuple(n-1-q for q in t);T+=[t,tuple(n+q for q in t)];C+=[cap]*2
    return fixwind(Mesh(np.array(V),np.array(T),np.array(C,object),40))
def fixwind(m):
    """all triangles the same way round, outside out"""
    from collections import defaultdict
    T=[tuple(t) for t in m.T];E=defaultdict(list)
    for i,t in enumerate(T):
        for k in range(3): E[frozenset((t[k],t[(k+1)%3]))].append(i)
    seen={0};st=[0]
    while st:
        i=st.pop()
        for k in range(3):
            a,b=T[i][k],T[i][(k+1)%3]
            for j in E[frozenset((a,b))]:
                if j in seen: continue
                q=T[j]
                if any(q[x]==a and q[(x+1)%3]==b for x in range(3)): T[j]=q[::-1]
                seen.add(j);st.append(j)
    m.T=np.array(T);return outward(m)
def half(side):
    """one half of it, 1 = the left page for whoever stands behind him: cover, pages that bulge, and what is written on them. No star with five points in the
    circle: that is a pentagram"""
    F=book_frame();a=np.radians(Vee);W_=.30;H_=.205;top=lambda x:np.interp(x,[0,.045,.12,.21,W_],[.018,.052,.062,.052,.026])
    o=[loft([(0,-.03),(W_+.028,-.03),(W_+.028,-.002),(0,-.002)],H_+.026,[COVER]*4,COVER),loft([(0.0,-.002),(W_,-.002),(W_,.026),(.21,.052),(.12,.062),(.045,.052),(0,.018)],H_,[PAGED,PAGED,PAGE,PAGE,PAGE,PAGE,PAGE],PAGED)]
    for y in (-1,1): o.append(loft([(W_-.03,-.036),(W_+.034,-.036),(W_+.034,.004),(W_-.03,.004)],.036,[GOLD]*4,GOLD).moved((0,y*H_,0)))
    def on(m,x,y,lift=.005,turn=0): sl=np.arctan((top(x+.01)-top(x-.01))/.02);return m.moved((x,y,top(x)+lift),np.array([[np.cos(sl),0,-np.sin(sl)],[0,1,0],[np.sin(sl),0,np.cos(sl)]])@rot(0,0,turn))
    def line(w,x,y): return on(Mesh([(-w,-.010,0),(w,-.010,0),(w,.010,0),(-w,.010,0)],[(0,1,2),(0,2,3)],TEXT),x,y)
    def disc(r0,r1,col,n=16):
        q=2*np.pi*np.arange(n)/n;V=np.vstack([np.stack([np.cos(q)*r,np.sin(q)*r,q*0],1) for r in (r0,r1)]);T=[]
        for i in range(n): T+=[(i,n+i,n+(i+1)%n),(i,n+(i+1)%n,(i+1)%n)]
        return Mesh(V,T,col)
    if side>0: k=[line(w,x,y) for w,x,y in ((.085,.155,.145),(.095,.165,.10),(.07,.14,.055),(.095,.165,-.10),(.08,.15,-.145))]+[on(gem(.062,.006,MAGICD,.46,False),.165,-.024)]
    else: k=[on(disc(.088,.108,MAGICD),.155,.03,.006),on(gem(.098,.010,MAGIC,.34,False,4),.155,.03,.008),line(.09,.155,-.125),line(.06,.13,-.165)]
    m=join(*o,bare(*k));c,s=np.cos(a),np.sin(a);m=m.moved((0,0,0),np.array([[c,0,-s],[0,1,0],[s,0,c]]));return (m if side>0 else m.mirrored()).moved(BC,F)
def book(h):
    F=book_frame();h.on('spine_03','Page L',half(1));h.on('spine_03','Page R',half(-1));p=lambda *q:BC+F@np.array(q)
    h.on('spine_03','Spine',lathe([(0,-.235),(.034,-.235),(.034,.235),(0,.235)],7,GOLD,p(0,0,-.022),F[:,1]),rope([p(.0,.19,.03),p(.012,.0,.04),p(.004,-.2,.035),p(.02,-.27,.0),p(.0,-.33,-.03)],.014,'35d0c0',4))
def wizard():
    h=Hero('MainBody03',SKIN,feet=.45);B=body('MainBody03');hat(h);h.on('head','Hair',carve(hair(),(-.65,1.0,-.6),(.65,1.7,.35),HAIR,640,h=.0135,ang=38));face(h,B);dress(h,B);book(h)
    def g(P): x,y=np.abs(P[:,0]),P[:,1];return np.where((x<.94)&(y>.24)&((y<1.07)|((x>.26)&(y<1.13))|((x>.31)&(y<1.3))),-1.,1.)
    h.under(g);return h
def wand():
    """a root with a crystal in its claws; the fist closes around y = 0. Every camera sees it from about -75 degrees (x to z), so no claw is there"""
    o=[]
    for k,c in ((0,WOOD),(np.pi,WOODD)): y=np.linspace(-.16,.27,9);r=np.interp(y,[-.16,.27],[.024,.03]);a=k+(y+.16)*9.5;o.append(taper(np.stack([np.cos(a)*r,y,np.sin(a)*r],1),np.interp(y,[-.16,0,.27],[.046,.042,.052]),c,6))
    o+=[ball((0,-.185,0),(.075,.06,.075),WOODD,8,5),ring((0,.13,0),.068,.019,GOLD,(0,1,0),9,5)]
    for i in range(3): a=np.radians(105+120*i);c,s=np.cos(a),np.sin(a);o.append(taper(curve([(c*.03,.24,s*.03),(c*.125,.33,s*.125),(c*.145,.44,s*.145),(c*.10,.52,s*.10)],6),[.05,.044,.034,.022,.012],WOOD if i else WOODD,5))
    o.append(lathe([(0,.29),(.098,.445),(.076,.565,MAGICL),(0,.70)],6,MAGIC,ang=12));return join(*o)
def inhand(m,size=.93,turn=0.,cam=None):
    """for the preview: the wand in his right hand, as HeldWeapon holds it in the menu, or in a match when 'cam' says which way the camera looks"""
    def f(sc,ps):
        B=ps['hand_r'];p=B[:3,3];R=B[:3,:3]/np.linalg.norm(B[:3,:3],axis=0);t=rot(0,0 if cam is None else 38,0)@rot(-18 if cam is None else -34,0,0);axis=R@t@np.array([0,0,1.]);fc=R@t@np.array([1.,0,0])
        if cam is not None: fc=-np.array(cam,float);fc-=axis*(fc@axis);fc/=np.linalg.norm(fc)
        M=np.stack([-np.cross(axis,fc),axis,-fc],1)@rot(0,0,turn);q=p+R@np.array([.165,-.035,0])-axis*.02*size
        V,N,T,C=m.split();ink,o=outline(V,N,T,C);sc.add(V*size@M.T+q,N@M.T,T,np.array([lin(hexc(c)) for c in C]),ink,hull=o@M.T)
    return f
TURN=14.
def show(h=None,path='o.png',w=400,ht=440):
    h=h or wizard();wd=wand();W=Image.new('RGB',(w*5,ht*2));h.held=inhand(wd,turn=TURN);W.paste(sheet(h,'Volt_Idle01_0',['front','q','back','head','q2'],cols=5,w=w,ht=ht,path=None),(0,0));x=0
    for ps,v in (('Volt_Idle01_0','match'),('Volt_Throw_69','match'),('Volt_Idle01_0','foe'),('Volt_Throw_69','front'),('Volt_Idle01_0','side')):
        e,l=VIEWS[v];h.held=inhand(wd,turn=TURN,cam=np.array(l,float)-np.array(e,float) if v in ('match','foe') else None);W.paste(sheet(h,ps,[v],w=w,ht=ht,path=None),(x,ht));x+=w
    W.save(path);print(sum(len(p[2].T) for p in h.pieces),[(p[1],len(p[2].T)) for p in h.pieces],'wand',len(wd.T))
if __name__=='__main__': show()
