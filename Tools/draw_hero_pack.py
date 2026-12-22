#!/usr/bin/env python3
"""Draws the hero pack icon (512 px, transparent) into the current folder: the foil pack that is torn open in the game.
Needs cairocffi, and Blaze.png (Art/Breakwater/HeroCards) next to it. Copy it to Assets/_Project/Art/Breakwater/HeroPack.png."""
import math, cairocffi as c
from draw_card_back import h,lin,rad,poly,dia,paint,INK
S=512; W,H=318,430
def foil(x,grow=0):
    """The pack's outline: zigzag ends, sides pulled in a little."""
    n=11; x.new_path(); l,r,t,b=-W/2-grow,W/2+grow,-H/2-grow,H/2+grow
    x.move_to(l,t+9)
    for i in range(n): x.line_to(l+(i+.5)*(r-l)/n,t); x.line_to(l+(i+1)*(r-l)/n,t+9)
    x.curve_to(r-9,t+90,r-9,b-90,r,b-9)
    for i in range(n): x.line_to(r-(i+.5)*(r-l)/n,b); x.line_to(r-(i+1)*(r-l)/n,b-9)
    x.curve_to(l+9,b-90,l+9,t+90,l,t+9); x.close_path()
s=c.ImageSurface(c.FORMAT_ARGB32,S,S); x=c.Context(s)
x.translate(S/2,S/2-2); x.rotate(math.radians(7))
x.save(); x.translate(4,12); foil(x); x.set_line_join(c.LINE_JOIN_ROUND); x.set_line_width(26); x.set_source_rgba(.02,.02,.10,.42); x.stroke_preserve(); x.fill(); x.restore()
foil(x); x.set_line_join(c.LINE_JOIN_ROUND); x.set_line_width(26); x.set_source_rgba(*INK,1); x.stroke_preserve(); x.fill()
foil(x); x.save(); x.clip()
x.rectangle(-W,-H,2*W,2*H); paint(x,lin(-W/2,H/2,W/2,-H/2,(0,"5a1fd0"),(.44,"7a35ff"),(.45,"2b7bff"),(.75,"19b4ff"),(1,"35e0ff")))
# folds of light
for a,w,o in ((-120,34,.16),(-62,14,.12),(70,42,.20),(128,16,.16)):
    poly(x,[(a,-H),(a+w,-H),(a+w-46,H),(a-46,H)]); paint(x,(1,1,1,o))
x.rectangle(-W,H*.18,2*W,H); paint(x,lin(0,H*.18,0,H/2,(0,(.06,0,.3,0)),(1,(.06,0,.3,.5))))
# crimped ends
e=50
for sy in (-1,1):
    y=-H/2-10 if sy<0 else H/2-e
    x.rectangle(-W,y,2*W,e+10); paint(x,lin(0,y,0,y+e+10,(0,"f2f7ff"),(1,"9fbbf2")))
    for i in range(15): x.rectangle(-W/2+6+i*22,y,9,e+10); paint(x,(.28,.36,.72,.38))
    x.rectangle(-W,(y+e+10) if sy<0 else y-11,2*W,11); paint(x,h("ffcb3d"))
    x.rectangle(-W,(y+e+21) if sy<0 else y-16,2*W,5); paint(x,INK+(1,))
x.restore()
# the diamond with the hero
A,B=136,158; cy=2
dia(x,0,cy+5,A,B); x.set_line_width(20); x.set_source_rgba(*INK,1); x.stroke_preserve(); x.fill()
for p,q,col in (((0,-B),(A,0),"ffd64a"),((A,0),(0,B),"f08c10"),((0,B),(-A,0),"ffab1e"),((-A,0),(0,-B),"fff0a0")):
    poly(x,[(0,cy),(p[0],p[1]+cy),(q[0],q[1]+cy)]); x.set_source_rgba(*h(col)); x.set_line_width(1.5); x.stroke_preserve(); x.fill()
a,b=A-19,B-22
dia(x,0,cy,a,b); x.set_line_width(9); x.set_source_rgba(*INK,1); x.stroke_preserve(); paint(x,rad(0,cy-20,150,(0,"8a4dff"),(1,"1d0f63")))
face=c.ImageSurface.create_from_png("Blaze.png")
x.save()
# the lower half stays inside the diamond; the horn and the fireball stand out of it
x.new_path(); x.move_to(-W/2,-H); x.line_to(a,-H); x.line_to(a,cy); x.line_to(0,cy+b); x.line_to(-a*(1-40/b),cy+40); x.line_to(-W/2,cy+40); x.close_path(); x.clip()
k=.56; x.translate(-4,cy+2); x.scale(k,k); x.set_source_surface(face,-256-16,-256-34); x.paint(); x.restore()
s.write_to_png("HeroPack.png")
