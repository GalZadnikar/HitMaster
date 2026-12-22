#!/usr/bin/env python3
"""Draws the six rank icons (512 px, transparent) into the current folder. Needs cairocffi.
Copy the results to Assets/_Project/Art/Resources/Ranks/ - the game finds them there by the league's name."""
import math, cairocffi as c
S=512
INK=(.075,.085,.21)
def h(s,a=1.0): return tuple(int(s[i:i+2],16)/255 for i in (0,2,4))+(a,)
def lin(x0,y0,x1,y1,*stops):
    g=c.LinearGradient(x0,y0,x1,y1)
    for p,col in stops: g.add_color_stop_rgba(p,*(h(col) if isinstance(col,str) else col))
    return g
def poly(x,pts):
    x.new_path(); x.move_to(*pts[0]); [x.line_to(*p) for p in pts[1:]]; x.close_path()
def shield(x,cx,cy,w,hh):
    # flat top with a notch up in the middle, shoulders, pointed bottom
    x.new_path()
    x.move_to(cx,cy-hh*.5)
    x.line_to(cx+w*.42,cy-hh*.40)
    x.curve_to(cx+w*.5,cy-hh*.38,cx+w*.5,cy-hh*.34,cx+w*.5,cy-hh*.28)
    x.line_to(cx+w*.47,cy+hh*.08)
    x.curve_to(cx+w*.44,cy+hh*.27,cx+w*.2,cy+hh*.42,cx,cy+hh*.5)
    x.curve_to(cx-w*.2,cy+hh*.42,cx-w*.44,cy+hh*.27,cx-w*.47,cy+hh*.08)
    x.line_to(cx-w*.5,cy-hh*.28)
    x.curve_to(cx-w*.5,cy-hh*.34,cx-w*.5,cy-hh*.38,cx-w*.42,cy-hh*.40)
    x.close_path()
def ink(x,w,fill=None):
    x.set_line_join(c.LINE_JOIN_ROUND); x.set_line_width(w); x.set_source_rgba(*INK,1); x.stroke_preserve()
    if fill is not None: x.set_source(fill); x.fill()
    else: x.fill()
def feather(x,ox,oy,ang,length,width,top,low,side):
    x.save(); x.translate(ox,oy); x.scale(side,1); x.rotate(-ang)
    def path():
        x.new_path(); x.move_to(0,-width*.42)
        x.curve_to(length*.4,-width*.72,length*.82,-width*.6,length,-width*.02)
        x.curve_to(length*.8,width*.34,length*.4,width*.56,0,width*.46); x.close_path()
    path(); ink(x,26); path(); x.set_source(lin(0,-width*.6,0,width*.55,(0,top),(1,low))); x.fill()
    x.new_path(); x.move_to(length*.12,-width*.26); x.curve_to(length*.42,-width*.46,length*.72,-width*.38,length*.86,-width*.1)
    x.set_line_cap(c.LINE_CAP_ROUND); x.set_line_width(width*.13); x.set_source_rgba(1,1,1,.5); x.stroke()
    x.restore()
def star(x,cx,cy,r,inner=.5,n=5,rot=-math.pi/2):
    poly(x,[(cx+math.cos(rot+i*math.pi/n)*(r if i%2==0 else r*inner),cy+math.sin(rot+i*math.pi/n)*(r if i%2==0 else r*inner)) for i in range(n*2)])
def emblem_star(x,cx,cy,r,top,low,shade):
    star(x,cx,cy,r,.53); ink(x,20)
    star(x,cx,cy,r,.53); x.set_line_join(c.LINE_JOIN_ROUND); x.set_line_width(6); x.set_source(lin(0,cy-r,0,cy+r,(0,top),(1,low))); x.stroke_preserve(); x.fill()
    rot=-math.pi/2
    P=[(cx+math.cos(rot+i*math.pi/5)*(r if i%2==0 else r*.53),cy+math.sin(rot+i*math.pi/5)*(r if i%2==0 else r*.53)) for i in range(10)]
    for i in range(0,10,2):
        poly(x,[(cx,cy),P[i],P[(i+1)%10]]); x.set_source_rgba(*h(shade)[:3],.55); x.fill()
def gem(x,cx,cy,w,hh,cols):
    # cut stone: crown on top, long point below
    t=cy-hh*.5; m=cy-hh*.16; b=cy+hh*.5
    out=[(cx-w*.28,t),(cx+w*.28,t),(cx+w*.5,m),(cx,b),(cx-w*.5,m)]
    poly(x,out); ink(x,22)
    a,bb,cc,d,e=cols
    def f(p,col): poly(x,p); x.set_source_rgba(*h(col)); x.set_line_width(1.5); x.set_line_join(c.LINE_JOIN_ROUND); x.stroke_preserve(); x.fill()
    q1,q2=(cx-w*.2,m),(cx+w*.2,m)
    f([out[0],(cx,t),q1],a); f([(cx,t),q1,q2],bb); f([(cx,t),out[1],q2],a)
    f([out[0],q1,out[4]],bb); f([out[1],out[2],q2],cc)
    f([out[4],q1,out[3]],cc); f([q1,q2,out[3]],a); f([q2,out[2],out[3]],d)
    poly(x,[(cx-w*.23,t+hh*.05),(cx-w*.04,t+hh*.05),(cx-w*.19,m-hh*.05),(cx-w*.33,m-hh*.05)]); x.set_source_rgba(1,1,1,.8); x.fill()
def crown(x,cx,cy,w,hh,top,low,ball):
    def path():
        x.new_path(); x.move_to(cx-w*.42,cy+hh*.5); x.line_to(cx-w*.5,cy-hh*.22); x.line_to(cx-w*.23,cy+hh*.06); x.line_to(cx,cy-hh*.5)
        x.line_to(cx+w*.23,cy+hh*.06); x.line_to(cx+w*.5,cy-hh*.22); x.line_to(cx+w*.42,cy+hh*.5); x.close_path()
    path(); ink(x,24); path(); x.set_line_width(5); x.set_source(lin(0,cy-hh*.5,0,cy+hh*.5,(0,top),(1,low))); x.stroke_preserve(); x.fill()
    x.rectangle(cx-w*.42,cy+hh*.26,w*.84,hh*.24); x.set_source_rgba(1,1,1,.28); x.fill()
    for px,py,r in ((-w*.5,-hh*.24,w*.075),(0,-hh*.54,w*.09),(w*.5,-hh*.24,w*.075)):
        x.new_path(); x.arc(cx+px,cy+py,r,0,7); ink(x,18); x.new_path(); x.arc(cx+px,cy+py,r,0,7); x.set_source_rgba(*h(ball)); x.fill()
def badge(name,rim,field,wings=0,wing=None,sw=258,sh=300,cy=262,body=None,studs=None,top=None,tail=None):
    s=c.ImageSurface(c.FORMAT_ARGB32,S,S); x=c.Context(s); x.set_antialias(c.ANTIALIAS_BEST)
    cx=S/2
    if wings:
        spec={1:[(.36,150,64)],2:[(.12,150,60),(.62,160,62)],3:[(-.12,140,56),(.32,168,60),(.78,172,62)],4:[(-.3,128,52),(.08,166,58),(.48,184,62),(.92,180,62)]}[wings]
        for side in (-1,1):
            for ang,l,w in spec: feather(x,cx+side*sw*.24,cy-sh*.02,ang,l,w,wing[0],wing[1],side)
    if tail:
        for side in (-1,1):
            poly(x,[(cx+side*18,cy+sh*.32),(cx+side*92,cy+sh*.26),(cx+side*104,cy+sh*.62),(cx+side*66,cy+sh*.53),(cx+side*34,cy+sh*.66)]); ink(x,24,lin(0,cy+sh*.3,0,cy+sh*.66,(0,tail[0]),(1,tail[1])))
    if top: top(x,cx,cy-sh*.5)
    shield(x,cx,cy,sw,sh); ink(x,30)
    shield(x,cx,cy,sw,sh); x.set_source(lin(cx-sw*.4,cy-sh*.5,cx+sw*.4,cy+sh*.5,(0,rim[0]),(.48,rim[1]),(.52,rim[2]),(1,rim[3]))); x.fill()
    # bevel: light from above
    x.save(); shield(x,cx,cy,sw,sh); x.clip(); shield(x,cx,cy+9,sw-6,sh-4); x.set_line_width(12); x.set_source_rgba(1,1,1,.55); x.stroke(); x.restore()
    shield(x,cx,cy+2,sw*.72,sh*.72); x.set_line_width(14); x.set_line_join(c.LINE_JOIN_ROUND); x.set_source_rgba(*INK,.9); x.stroke()
    shield(x,cx,cy+2,sw*.72,sh*.72); x.set_source(lin(0,cy-sh*.36,0,cy+sh*.36,(0,field[0]),(1,field[1]))); x.fill()
    x.save(); shield(x,cx,cy+2,sw*.72,sh*.72); x.clip()
    poly(x,[(cx-sw*.4,cy-sh*.4),(cx+sw*.05,cy-sh*.4),(cx-sw*.24,cy+sh*.4),(cx-sw*.5,cy+sh*.4)]); x.set_source_rgba(1,1,1,.13); x.fill(); x.restore()
    if studs:
        for px,py in ((-.40,-.27),(.40,-.27),(0,.425)):
            x.new_path(); x.arc(cx+sw*px,cy+sh*py,10,0,7); x.set_source_rgba(*INK,.85); x.fill(); x.new_path(); x.arc(cx+sw*px,cy+sh*py-1,6.5,0,7); x.set_source_rgba(*h(studs)); x.fill()
    body(x,cx,cy)
    s.write_to_png(name+'.png')
badge('Bronze',('F6B983','DE9150','C97838','8F4A20'),('8A4A25','56290F'),sw=286,sh=332,cy=258,studs='FFD9B0',
      body=lambda x,cx,cy: emblem_star(x,cx,cy-2,66,'FFD0A0','E08B46','8A4720'))
badge('Silver',('FFFFFF','D5DFF0','B9C6DD','7F90B0'),('6D82A8','3E4F75'),wings=1,wing=('F4F8FF','9FB0CE'),sw=270,sh=314,cy=260,studs='FFFFFF',
      body=lambda x,cx,cy: emblem_star(x,cx,cy-2,66,'FFFFFF','BFD0EA','5D7097'))
badge('Gold',('FFF3A6','FFD33D','FFB91E','D07C08'),('C4700E','83400A'),wings=2,wing=('FFE98A','F0A21A'),sw=258,sh=302,cy=268,studs='FFF7CF',
      body=lambda x,cx,cy: emblem_star(x,cx,cy-2,66,'FFF6B8','FFC02B','B8650A'))
badge('Platinum',('E6FFF8','8FF2DC','5FDCC6','1F9C92'),('167E80','0A4757'),wings=3,wing=('D6FFF4','3CC4B4'),sw=250,sh=294,cy=276,studs='F0FFFB',
      body=lambda x,cx,cy: gem(x,cx,cy+2,116,124,('C9FFF3','8DF3DF','46CDBB','2BA79F','')))
badge('Diamond',('E4F3FF','8CC6FF','5BA2FF','2453D6'),('2A4FC4','14256F'),wings=4,wing=('DDF0FF','4C8DFF'),sw=246,sh=290,cy=288,studs='FFFFFF',
      top=lambda x,cx,y: gem(x,cx,y-14,76,84,('E8F8FF','B4E4FF','6FB9FF','3F85F0','')),
      body=lambda x,cx,cy: gem(x,cx,cy+2,124,132,('E2F7FF','A6E2FF','58AEFF','2F6FEA','')))
badge('Master',('FFF3A6','FFD33D','FFB31C','C96F05'),('A93CF5','4C1392'),wings=4,wing=('E3A6FF','8A2BE0'),sw=246,sh=286,cy=296,studs='FFF7CF',tail=('FF5C8A','B71F56'),
      top=lambda x,cx,y: crown(x,cx,y-16,136,84,'FFF08C','FFB01F','FF5C8A'),
      body=lambda x,cx,cy: (emblem_star(x,cx,cy-2,72,'FFF6B8','FFC02B','B8650A'),))
