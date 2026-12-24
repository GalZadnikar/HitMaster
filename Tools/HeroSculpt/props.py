from sculpt import *
import quill as Q, bees
RUBBER='2b2f55';YEL='ffc21a';COPPER='e07a35';SILVER='c9d4ec';STEEL='39406b';BRASS='e8a02e';GLASS='fff2b4';HOT='ffb52a';CORE='8c4a24'
def coil():
    """a hand-sized Tesla coil; the fist closes around y = 0"""
    o=[lathe([(0,-.17),(.075,-.17,YEL),(.075,-.135),(.052,-.13,RUBBER),(.052,.10),(.085,.115,YEL),(.085,.15),(.115,.16,STEEL),(.115,.215),(.06,.235,CORE),(.05,.50),(0,.50)],9,YEL)]
    for i in range(4): o.append(ring((0,.265+i*.066,0),.072-.004*i,.027,COPPER,(.10,1,.08),10,5))
    o.append(ring((0,.56,0),.115,.055,SILVER,(0,1,0),13,7));o.append(lathe([(.07,.53),(.07,.60),(.03,.615),(.03,.65),(0,.65)],8,STEEL));o.append(ball((0,.69,0),.052,YEL,7,5));return join(*o)
def bulb():
    """a light bulb that needs no wire"""
    s=[(0,-.19),(.03,-.19,RUBBER),(.05,-.165),(.066,-.155,BRASS)]
    for i in range(4): y=-.145+i*.052;s+=[(.082,y),(.082,y+.02),(.068,y+.03),(.068,y+.045)]
    s+=[(.082,.07),(.082,.10),(.075,.105,GLASS),(.09,.15),(.135,.225),(.18,.31),(.195,.39),(.18,.475),(.13,.55),(.06,.59),(0,.60)]
    o=[lathe(s,12,RUBBER,ang=50)]
    # the glowing wire shows on the glass, front and back
    for z in (1,-1):
        pts=[(-.075,.235),(-.06,.36),(-.032,.40),(-.02,.33),(0,.41),(.02,.33),(.032,.40),(.06,.36),(.075,.235)];P=[]
        for x,y in pts: r=np.interp(y,[.15,.225,.31,.39,.475],[.09,.135,.18,.195,.18]);P.append((x,y,z*(np.sqrt(max(.0001,r*r-x*x))+.0)))
        o.append(rope(P,.0105,HOT,5))
    return join(*o)
def dart(L_=.72):
    return lathe([(0,-.34),(.045,-.33),(.06,-.24),(.066,-.10),(.064,-.04,Q.WHITE),(.052,.12),(.040,.20),(0,.40)],6,Q.DARK,ang=26)
def fist():
    """two quills between the fingers"""
    o=[]
    for a in (-17,17):
        m=lathe([(0,-.16),(.045,-.13),(.06,-.02),(.062,.12),(.058,.36,Q.WHITE),(.046,.52),(0,.80)],6,Q.DARK,(0,0,0),(0,1,0),26);o.append(m.moved((0,-.13,.0),rot(0,0,-a)).moved((np.sign(a)*.028,0,np.sign(a)*.02)))
    return join(*o)
if __name__=='__main__':
    ims=[]
    for m,s in ((coil(),1.),(bulb(),1.),(dart(),1.),(fist(),1.),(bees.bee(False),1.),(bees.bee(True),1.)):
        print(len(m.T));sc=Scene();bees.tomesh(sc,m);v=m.V;c=(v.max(0)+v.min(0))/2;r=np.linalg.norm(v.max(0)-v.min(0))
        ims.append(sc.shot(c+np.array([-.5,.45,1.5])*r*1.25,c,30,300,380))
    W=Image.new('RGB',(1800,380))
    for i,im in enumerate(ims): W.paste(im,(i*300,0))
    W.save('o.png')
