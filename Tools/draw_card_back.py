#!/usr/bin/env python3
"""Draws the back of a hero card (transparent) into the current folder. Needs cairocffi and the font Lilita One.
Copy it to Assets/_Project/Art/Breakwater/CardBack.png - the pack opening shows it face down, in the fan and in the row on top.
Since 24 Dec 2026 it has the outline of the card's front (CardShape.cs), seen from behind: the cut corners change sides.
The card is 620 x 800 as in RewardCards.cs; the picture has 12 more at the sides, 12 above and 22 below (its dark foot), all times K."""
import math, cairocffi as c
W,H=620,800
K,MX,MT,MB=1.2,12,12,22
INK=(.05,.04,.16)
def h(s,a=1.0): return tuple(int(s[i:i+2],16)/255 for i in (0,2,4))+(a,)
def stops(g,st):
    for p,col in st: g.add_color_stop_rgba(p,*(h(col) if isinstance(col,str) else col))
    return g
def lin(x0,y0,x1,y1,*st): return stops(c.LinearGradient(x0,y0,x1,y1),st)
def rad(x,y,r,*st): return stops(c.RadialGradient(x,y,0,x,y,r),st)
def rr(x,x0,y0,w,hh,r):
    x.new_path()
    for cx,cy,a in ((x0+w-r,y0+r,-90),(x0+w-r,y0+hh-r,0),(x0+r,y0+hh-r,90),(x0+r,y0+r,180)):
        x.arc(cx,cy,r,math.radians(a),math.radians(a+90))
    x.close_path()
def poly(x,pts):
    x.new_path(); x.move_to(*pts[0]); [x.line_to(*p) for p in pts[1:]]; x.close_path()
def dia(x,cx,cy,a,b): poly(x,[(cx,cy-b),(cx+a,cy),(cx,cy+b),(cx-a,cy)])
def paint(x,src):
    x.set_source(src) if isinstance(src,c.Pattern) else x.set_source_rgba(*src); x.fill()
def ink(x,w):
    x.set_line_join(c.LINE_JOIN_ROUND); x.set_line_width(w); x.set_source_rgba(*INK,1); x.stroke_preserve()

def cleaver(x,s):
    """Handle down, blade up, centred; s = its length."""
    k=s/100
    x.new_path()
    x.move_to(-8*k,50*k); x.line_to(-8*k,8*k); x.line_to(-15*k,8*k); x.line_to(-15*k,-42*k)
    x.curve_to(-15*k,-47*k,-12*k,-50*k,-7*k,-50*k); x.line_to(20*k,-50*k)
    x.curve_to(29*k,-36*k,31*k,-12*k,24*k,8*k); x.line_to(8*k,8*k); x.line_to(8*k,50*k)
    x.curve_to(8*k,56*k,-8*k,56*k,-8*k,50*k); x.close_path()
def cleaver_art(x,s,line):
    k=s/100
    cleaver(x,s); ink(x,line)
    cleaver(x,s); x.save(); x.clip()
    x.rectangle(-60*k,-60*k,120*k,68*k); paint(x,lin(-15*k,0,30*k,0,(0,"dfe9ff"),(.55,"ffffff"),(.56,"a9c0f5"),(1,"8fa8ea")))
    x.rectangle(-60*k,8*k,120*k,60*k); paint(x,lin(-8*k,0,8*k,0,(0,"ff8a2a"),(.5,"ff8a2a"),(.51,"d95a12"),(1,"d95a12")))
    x.restore()
    x.rectangle(-17*k,4*k,34*k,9*k); ink(x,line*.45); paint(x,lin(0,4*k,0,13*k,(0,"ffe27a"),(1,"f2a21a")))
    x.arc(-5*k,-39*k,3.6*k,0,7); x.set_source_rgba(*INK,1); x.fill()
def bomb(x,s):
    k=s/100
    x.new_path(); x.arc(0,12*k,34*k,0,2*math.pi); x.fill()
    x.save(); x.rotate(math.radians(38)); x.rectangle(-11*k,-40*k,22*k,24*k); x.fill(); x.restore()
    x.new_path()
    for i in range(8):
        a=i*math.pi/4; r=(15 if i%2==0 else 5)*k; p=(38*k+math.cos(a)*r,-38*k+math.sin(a)*r)
        x.line_to(*p) if i else x.move_to(*p)
    x.close_path(); x.fill()

def soft(x,pts,r):
    """A shape with a curve at every corner."""
    n=len(pts); x.new_path()
    for i in range(n):
        p,q,o=pts[i],pts[i-1],pts[(i+1)%n]
        d1=math.hypot(q[0]-p[0],q[1]-p[1]); d2=math.hypot(o[0]-p[0],o[1]-p[1]); k=min(r,d1*.49,d2*.49)
        a=(p[0]+(q[0]-p[0])*k/d1,p[1]+(q[1]-p[1])*k/d1); b=(p[0]+(o[0]-p[0])*k/d2,p[1]+(o[1]-p[1])*k/d2)
        x.line_to(*a) if i else x.move_to(*a)
        x.curve_to(a[0]+(p[0]-a[0])*2/3,a[1]+(p[1]-a[1])*2/3,b[0]+(p[0]-b[0])*2/3,b[1]+(p[1]-b[1])*2/3,*b)
    x.close_path()
def shape(x,d=0,down=0):
    """The card's outline, d further inside: cut at the top right and at the bottom left."""
    q=64-d*.42; r=max(4,26-d*.5); e=W-d
    pts=[(d+q,d),(W-d,d),(W-d,H-d-q),(W-d-q,H-d),(d,H-d),(d,d+q)]
    soft(x,[(W-px,py+down) for px,py in reversed(pts)],r)
def gem(x,cx,cy,a):
    dia(x,cx,cy,a,a); ink(x,12); paint(x,lin(0,cy-a,0,cy+a,(0,"fff0a0"),(.5,"ffd45e"),(.505,"ffc229"),(1,"f58a12")))
    poly(x,[(cx-a*.10,cy-a*.72),(cx-a*.66,cy-a*.06),(cx-a*.34,cy-a*.06)]); paint(x,(1,1,1,.95))

s=c.ImageSurface(c.FORMAT_ARGB32,round((W+2*MX)*K),round((H+MT+MB)*K)); x=c.Context(s)
x.scale(K,K); x.translate(MX,MT)
cx,cy=W/2,H/2-6
# ---- the card: dark outline and foot, a lip along the bottom, a gold frame
shape(x,0,14); paint(x,INK+(1,)); shape(x); paint(x,INK+(1,))
shape(x,8,10); paint(x,h("b83d0d"))
shape(x,8); paint(x,lin(0,0,0,H,(0,"fff0a0"),(.12,"ffc229"),(.52,"ffc229"),(.525,"f58a12"),(1,"f58a12")))
shape(x,12); x.set_line_width(4); x.set_source_rgba(1,1,1,.55); x.stroke()
shape(x,30); paint(x,INK+(1,))
# ---- the field, like the front: a comic picture above, a golden blade across, the game's name printed all over the part below.
# Seen from behind, the blade climbs to the left
TURN=math.atan2(86,W)
def ridge(px): return cy-31+86*(px-cx)/W
def band(v0,v1): poly(x,[(-60,ridge(-60)+v0),(W+60,ridge(W+60)+v0),(W+60,ridge(W+60)+v1),(-60,ridge(-60)+v1)])
shape(x,38); x.save(); x.clip()
x.rectangle(0,0,W,H); paint(x,rad(cx,cy,480,(0,"c79bff"),(.30,"9a5cff"),(.62,"6a2ef0"),(1,"4316b4")))
n=int(W/24)+20
for i in range(-n,n):
    for j in range(-n,n):
        px=cx+(i-j)*24*.7071; py=cy+(i+j)*24*.7071; d=math.hypot(px-cx,py-cy); r=11.5*min(1,max(0,(d-150)/330))
        if r>.6: x.new_path(); x.arc(px,py,r,0,7); x.set_source_rgba(*h("3a10a4",.55)); x.fill()
import random
random.seed(5)
for i in range(26):
    a=2*math.pi*(i+random.uniform(-.3,.3))/26; w=random.uniform(.012,.045); r0=random.uniform(255,330)
    poly(x,[(cx+math.cos(a)*r0,cy+math.sin(a)*r0),(cx+math.cos(a-w)*900,cy+math.sin(a-w)*900),(cx+math.cos(a+w)*900,cy+math.sin(a+w)*900)]); x.set_source_rgba(1,1,1,.42); x.fill()
band(31,900); paint(x,lin(0,cy,0,H,(0,"3c14a6"),(1,"200a66")))
x.save(); band(62,900); x.clip(); x.translate(0,ridge(0)); x.rotate(TURN)
x.select_font_face("Lilita One"); x.set_font_size(58); x.set_source_rgba(*h("b58bff",.20)); wd=x.text_extents("KAZONK!  ")[4]
for r in range(8):
    for q in range(-1,6): x.move_to(q*wd-(r%2)*wd*.5,122+r*60); x.show_text("KAZONK!")
x.new_path(); x.restore()
for v0,v1,col in ((71,84,INK+(.35,)),(-7,71,INK+(1,)),(2,62,h("ffc229")),(33,62,h("f58a12")),(2,9,h("fff0a0"))): band(v0,v1); paint(x,col)
x.save(); x.translate(0,ridge(0)); x.rotate(TURN)
for i in range(7):
    for px in (58+i*32,W-58-i*32):      # small cuts from both ends towards the emblem
        poly(x,[(px+6,15),(px-9,15),(px+3,50),(px+18,50)]); x.set_source_rgba(1,1,1,max(0,.85-i*.13)); x.fill()
x.restore()
x.restore()
# ---- the emblem: light behind it, a gold diamond, two crossed cleavers
shape(x,38); x.save(); x.clip(); x.rectangle(0,0,W,H); paint(x,rad(cx,cy,300,(0,(1,.95,1,.60)),(.6,(.9,.7,1,.25)),(1,(.7,.4,1,0)))); x.restore()
A,B=204,238
dia(x,cx,cy+9,A,B); ink(x,26)
dia(x,cx,cy,A,B); ink(x,24)
for p,col in (((cx,cy-B),(cx+A,cy)),"ffd64a"),(((cx+A,cy),(cx,cy+B)),"f08c10"),(((cx,cy+B),(cx-A,cy)),"ffab1e"),(((cx-A,cy),(cx,cy-B)),"fff0a0"):
    poly(x,[(cx,cy),p[0],p[1]]); x.set_source_rgba(*h(col)); x.set_line_width(1.5); x.stroke_preserve(); x.fill()
dia(x,cx,cy,A-34,B-40); ink(x,12)
dia(x,cx,cy,A-34,B-40); x.save(); x.clip()
x.rectangle(0,0,W,H); paint(x,rad(cx,cy-20,210,(0,"3fd0ff"),(.55,"2a6cf0"),(1,"2a1fa8")))
poly(x,[(cx-A,cy),(cx,cy-B),(cx+30,cy-B),(cx-A+90,cy+B)]); paint(x,(1,1,1,.13))
x.restore()
for side in (1,-1):
    x.save(); x.translate(cx-side*4,cy+4); x.scale(side,1); x.rotate(math.radians(42)); x.translate(0,0); cleaver_art(x,236,19); x.restore()
# ---- a stone on each of the two whole corners
gem(x,26,26,27); gem(x,W-26,H-20,27)
s.write_to_png("CardBack.png")
