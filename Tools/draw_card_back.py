#!/usr/bin/env python3
"""Draws the back of a hero card (620 x 800, transparent) into the current folder. Needs cairocffi.
Copy it to Assets/_Project/Art/Breakwater/CardBack.png - the pack opening shows it face down, in the fan and in the row on top."""
import math, cairocffi as c
W,H=620,800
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

s=c.ImageSurface(c.FORMAT_ARGB32,W,H); x=c.Context(s)
cx,cy=W/2,H/2-6
# ---- the card: dark outline, a lip along the bottom like all the game's buttons, a gold frame
rr(x,3,3,W-6,H-6,46); paint(x,INK+(1,))
rr(x,10,10,W-20,H-20,40); paint(x,h("c46a0c"))
rr(x,10,10,W-20,H-36,40); paint(x,lin(0,10,0,H-26,(0,"ffe680"),(.48,"ffc93a"),(.5,"ffb21f"),(1,"f79a14")))
rr(x,14,14,W-28,H-44,37); x.set_line_width(4); x.set_source_rgba(1,1,1,.45); x.stroke()
rr(x,30,30,W-60,H-76,28); paint(x,INK+(1,))
# ---- the field: violet, brighter in the middle, with rays and the game's own pattern
fx,fy,fw,fh=37,37,W-74,H-90
rr(x,fx,fy,fw,fh,23); x.save(); x.clip()
x.rectangle(0,0,W,H); paint(x,rad(cx,cy,470,(0,"9b5cff"),(.45,"5a2be0"),(1,"24107c")))
for i in range(0,28,2):
    a=i*math.pi/14+.11
    poly(x,[(cx,cy),(cx+900*math.cos(a),cy+900*math.sin(a)),(cx+900*math.cos(a+math.pi/14),cy+900*math.sin(a+math.pi/14))])
    paint(x,rad(cx,cy,520,(0,(1,1,1,.0)),(.35,(1,1,1,.13)),(1,(.6,.7,1,.05))))
for r in range(-1,9):
    for q in range(-1,6):
        px=fx+20+q*118+(59 if r%2 else 0); py=fy+14+r*88
        x.save(); x.translate(px,py); x.set_source_rgba(1,1,1,.115)
        if (q+r)%2: x.rotate(math.radians(36)); cleaver(x,62); x.fill()
        else: bomb(x,60)
        x.restore()
# gloss: the upper left half a little lighter
poly(x,[(0,0),(W*.86,0),(W*.10,H),(0,H)]); paint(x,(1,1,1,.055))
poly(x,[(W*.93,0),(W*1.02,0),(W*.26,H),(W*.17,H)]); paint(x,(1,1,1,.05))
x.rectangle(0,0,W,H); paint(x,lin(0,H*.55,0,H,(0,(.05,.0,.25,0)),(1,(.05,.0,.25,.55))))
x.restore()
# ---- a thin line inside the frame, and gold corners
rr(x,fx+15,fy+15,fw-30,fh-30,14); x.set_line_width(4); x.set_source(lin(0,fy,0,fy+fh,(0,"c9a0ff"),(1,"7a4be8"))); x.stroke()
for sx in (-1,1):
    for sy in (-1,1):
        x.save(); x.translate(cx+sx*(fw/2-11),fy+fh/2+sy*(fh/2-11)); x.scale(sx,sy)
        def corner():
            x.new_path(); x.move_to(0,0); x.line_to(-98,0); x.line_to(-72,-26); x.line_to(-38,-26); x.line_to(-26,-38); x.line_to(-26,-72); x.line_to(0,-98); x.close_path()
        corner(); ink(x,10); paint(x,lin(-60,-60,0,0,(0,"ffe680"),(.5,"ffc02e"),(.51,"ff9f17"),(1,"e87d0a")))
        dia(x,-49,-49,12,12); ink(x,8); paint(x,lin(-49,-61,-49,-37,(0,"b8fbff"),(.5,"37d5ff"),(.51,"149fe8"),(1,"149fe8")))
        x.restore()
# ---- the emblem: light behind it, a gold diamond, two crossed cleavers
x.rectangle(0,0,W,H); paint(x,rad(cx,cy,290,(0,(1,.9,1,.55)),(.6,(.85,.6,1,.22)),(1,(.7,.4,1,0))))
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
s.write_to_png("CardBack.png")
