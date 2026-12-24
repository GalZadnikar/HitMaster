from sculpt import *
import volt
from volt import coat,boltshape,onskin,hide
SKIN='e8a878';SUIT='2c2f58';SUITD='434a86';HAIR='241a2c';SHIRT='dbe2f2';TIE='6a35e8';VEST='8a5cf6';VESTD='5a35b8';GOLD='ffbf2e';INK='191430';WHITE='ffffff';IRIS='4aa3ff';WOOD='7a4a2c';COP='4fd0b0';STEEL='7f8cc4'
def hair(B):
    # parted in the middle, combed to both sides
    d=[I(off(B,.035),lambda P:np.maximum(P[:,2]-np.interp(P[:,1],[1.2,1.35,1.5,1.6],[-.05,.0,.09,.2]),1.2-P[:,1]),.03)]
    for s in (-1,1):
        d+=[path(curve([(s*.015,1.585,.13),(s*.11,1.615,.15),(s*.2,1.55,.12),(s*.25,1.42,.06)],7),[.05,.075,.075,.045]),path(curve([(s*.015,1.62,.02),(s*.13,1.64,.02),(s*.22,1.54,-.02),(s*.26,1.38,-.05)],7),[.05,.08,.08,.05]),
            path(curve([(s*.015,1.6,-.1),(s*.12,1.6,-.12),(s*.2,1.48,-.13),(s*.22,1.32,-.12)],7),[.05,.075,.075,.05])]
    part=lambda P:np.maximum(np.abs(P[:,0])-.012,1.5-P[:,1])
    return S(U(.03,*d),part,.02)
def nikola():
    h=Hero('MainBody03',SKIN,feet=.45);B=body('MainBody03')
    h.on('head','Hair',carve(hair(B),(-.4,1.1,-.35),(.4,1.8,.35),HAIR,760,h=.0115,ang=40))
    f=[]
    for s in (-1,1):
        f.append(carve(ell((s*.088,1.385,.225),(.066,.062,.045),rot(0,s*18,0)),(-.3,1.2,.0),(.3,1.6,.45),WHITE,110,h=.009))
        f.append(carve(ell((s*.082,1.38,.262),(.032,.036,.015),rot(0,s*14,0)),(-.3,1.2,.0),(.3,1.6,.45),IRIS,60,h=.007));f.append(carve(ell((s*.081,1.38,.275),(.016,.019,.008)),(-.3,1.2,.0),(.3,1.6,.45),INK,30,h=.005));f.append(carve(ell((s*.081+.014,1.394,.282),(.008,.009,.005)),(-.3,1.2,.0),(.3,1.6,.45),WHITE,20,h=.004))
        lid=I(ell((s*.088,1.388,.224),(.076,.072,.055),rot(0,s*18,0)),lambda P,s=s:1.392-P[:,1]+(P[:,0]*s-.088)*.12,.01);f.append(carve(lid,(-.3,1.2,.0),(.3,1.6,.45),'d08f62',80,h=.008))
        f.append(carve(path(curve([(s*.03,1.452,.262),(s*.09,1.478,.255),(s*.158,1.448,.215)],5),[.02,.024,.012]),(-.3,1.3,.0),(.3,1.6,.45),HAIR,80,h=.008))
        f.append(carve(path(curve([(s*.012,1.228,.305),(s*.06,1.222,.31),(s*.108,1.195,.29),(s*.135,1.2,.27)],7),[.026,.034,.022,.006]),(-.3,1.1,.0),(.3,1.4,.5),HAIR,130,h=.008))
    nose=(carve(U(.03,cone((0,1.37,.24),(0,1.285,.30),.022,.036),ell((0,1.275,.285),(.046,.026,.032))),(-.2,1.15,.1),(.2,1.5,.45),SKIN,110,h=.009))
    f.append(carve(path(curve([(-.05,1.158,.28),(0,1.15,.29),(.055,1.166,.28)],5),[.009]),(-.2,1.05,.1),(.2,1.3,.45),INK,60,h=.006))
    h.on('head','Face',nose,bare(*f))
    # shirt with a high collar, waistcoat, tie
    h.cloth('Shirt',carve(I(off(B,.012),lambda P:np.maximum(np.maximum(.8-P[:,1],P[:,1]-1.1),np.maximum(np.abs(P[:,0])-.25,-P[:,2])),0),(-.4,.7,0),(.4,1.2,.6),SHIRT,170,h=.012))
    colr=lambda P:np.maximum(np.maximum(np.abs(np.sqrt(P[:,0]**2+(P[:,2]*1.0+.0)**2)-np.interp(P[:,1],[1.0,1.17],[.335,.30]))-.02,np.abs(P[:,1]-1.085)-.07),.045-np.abs(P[:,0])*1.0-(P[:,2]<0)*1.+np.maximum(0,P[:,1]-1.1)*.5);colr0=colr;colr=lambda P:np.maximum(colr0(P),-.03-P[:,2])
    h.on('spine_03','High Collar',carve(colr,(-.45,.95,-.45),(.45,1.25,.45),SHIRT,300,h=.0115,ang=36))
    vest=I(off(B,.03),lambda P:np.maximum(np.maximum(.38-P[:,1],P[:,1]-(.78+1.3*np.abs(P[:,0]))),np.maximum(np.abs(P[:,0])-(np.interp(P[:,1],[.2,.45,.7,1.0,1.15],[.13,.07,.12,.2,.215])+.035),-P[:,2])),.0)
    vm=[carve(vest,(-.45,.3,0),(.45,1.25,.6),VEST,320,h=.012)]
    for y in (.72,.61,.5): vm.append(ball((0.0,y,surf('MainBody03',0,y)+.036),(.024,.024,.014),GOLD,6,4))
    ch=curve([(.012,.655,surf('MainBody03',.01,.655)+.05),(.055,.615,surf('MainBody03',.055,.615)+.056),(.105,.68,surf('MainBody03',.105,.68)+.05)],7);vm.append(carve(path(ch,[.011]),(-.1,.4,0),(.4,.8,.6),GOLD,70,h=.007))
    h.cloth('Waistcoat',*vm)
    tz=lambda y:surf('MainBody03',0,y)+.03
    h.cloth('Tie',carve(U(.0,cone((0,1.045,tz(1.045)+.012),(0,1.015,tz(1.0)+.012),.04,.028),cone((0,.985,tz(.985)),(0,.83,tz(.83)),.026,.05)),(-.2,.7,.1),(.2,1.15,.6),TIE,130,h=.0105))
    # jacket and trousers
    fr=lambda y:np.interp(y,[.2,.45,.7,1.0,1.15],[.13,.07,.12,.2,.215]);coat(h,B,SUIT,SUITD,front=fr);hide(h,fr)
    tr=I(off(B,.022),lambda P:np.maximum(P[:,1]-.42,.1-P[:,1]));h.cloth('Trousers',carve(tr,(-.5,.0,-.5),(.5,.5,.5),'20223f',420,h=.014,ang=45))
    hk=[carve(I(off(B,.02),lambda P:np.maximum(.965-np.abs(P[:,0]),np.abs(P[:,0])-1.055)),(-1.2,.7,-.3),(1.2,1.2,.3),SHIRT,220,h=.013)];h.cloth('Cuffs',*hk)
    # a small Wardenclyffe tower on the back
    a=np.array([0,.62,-.47]);d=np.array([0,1,-.17]);d/=np.linalg.norm(d);F=frame(d);o=[carve(box((0,.66,-.44),(.17,.16,.09),rot(8,0,0),.04),(-.4,.4,-.8),(.4,1.1,-.1),WOOD,160,h=.013)]
    legs=[];n=6
    for i in range(n):
        A_=2*np.pi*i/n;B_=2*np.pi*(i+1)/n;p=lambda ang,y,r:a+F@np.array([np.cos(ang)*r,y,np.sin(ang)*r]);o.append(bar(p(A_,.05,.17),p(A_,.72,.085),.016,STEEL))
        for y0,y1,r0,r1 in ((.05,.28,.17,.14),(.28,.5,.14,.112),(.5,.72,.112,.085)): o.append(bar(p(A_,y0,r0),p(B_,y1,r1),.01,STEEL))
    for y,r in ((.28,.142),(.5,.114)): o.append(ring(a+d*y,r,.014,GOLD,d,6,4))
    t=np.linspace(0,np.pi/2,5);o.append(lathe([(0,.70),(.19,.70,COP),(.235,.745)]+[(.235*np.cos(q),.745+.17*np.sin(q)) for q in t[1:-1]]+[(0,.915)],12,COP,a,d,ang=30))
    o.append(ring(a+d*.735,.228,.022,GOLD,d,12,5));h.on('spine_03','Tower',*o)
    return h
def bar(a,b,r,col): 
    d=np.array(b)-np.array(a);L_=np.linalg.norm(d);return lathe([(0,0),(r,0),(r,L_),(0,L_)],4,col,a,d,ang=20)
if __name__=='__main__':
    import time;t=time.time();h=nikola();sheet(h,'Volt_Idle01_0',['front','q','back','match','head','q2'],cols=3,w=440,ht=460);print(time.time()-t,sum(len(p[2].T) for p in h.pieces),[(p[1],len(p[2].T)) for p in h.pieces])
