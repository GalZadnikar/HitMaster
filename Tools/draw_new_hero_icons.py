"""The pictures of the second pack of heroes (Quill, Rollo, Buzzy, Volt) in the style of draw_powerup_icons.py: their power-ups and ultis (256 px),
and the white signs of their shots for the menu (128 px).
Run: python draw_new_hero_icons.py <PowerUps folder> <LeagueUI folder>      (needs cairocffi)"""
import math, sys, os
from draw_powerup_icons import *
W = 'ffffff'

def spine(p, x, y, turn, k, a='fffaf0', b='f0d3a8', base='8a4f28', base2='4a2814', tip='7a4322', ink=18):
    """A quill that points up; 0,0 is its middle."""
    p.at(x, y, turn, k)
    s = [(-15, 96), (15, 96), (21, 30), (0, -104), (-21, 30)]
    p.round(s, 8).ink(ink); p.round(s, 8).fill(a, b, -100, 60)
    p.round(s, 8).clip(); p.poly([(-40, 28), (40, 20), (40, 110), (-40, 110)]).fill(base, base2, 20, 100); p.poly([(-40, -54), (40, -62), (40, -120), (-40, -120)]).fill(tip)
    p.c.new_path(); p.c.move_to(-8, 84); p.c.line_to(-6, -40); p.c.set_source_rgba(1, 1, 1, .38); p.c.set_line_width(6); p.c.stroke(); p.c.restore(); p.back()

PLUS = [(-13, -36), (13, -36), (13, -13), (36, -13), (36, 13), (13, 13), (13, 36), (-13, 36), (-13, 13), (-36, 13), (-36, -13), (-13, -13)]

def mudball(p, x, y, r, a='c98d58', b='7a4826', deep='5c351c', ink=18, extra=True):
    p.oval(x, y, r).ink(ink).fill(a, b, y - r, y + r)
    p.oval(x, y, r).clip()
    for dx, dy, s in ((-.5, .35, .3), (.45, .5, .26), (.55, -.25, .22), (-.15, .75, .22), (-.65, -.3, .18)): p.oval(x + dx * r, y + dy * r, s * r).fill(deep, a=.55)
    p.c.save(); p.c.translate(x - r * .32, y - r * .5); p.c.rotate(-.6); p.oval(0, 0, r * .3, r * .14).fill('ffffff', a=.55); p.c.restore(); p.c.restore()
    if extra:
        for lx, ly, t in ((x + r * .45, y - r * .62, 35), (x - r * .78, y + r * .12, -70)):
            p.at(lx, ly, t, r / 90); leaf = [(0, -44), (24, -8), (18, 26), (0, 40), (-18, 26), (-24, -8)]
            p.round(leaf, 12).ink(12); p.round(leaf, 12).fill('9df06a', '3fae34', -44, 40); p.c.new_path(); p.c.move_to(0, -26); p.c.line_to(0, 30); p.c.set_source_rgba(*rgb('2f8a2a')); p.c.set_line_width(5); p.c.stroke(); p.back()

def bee(p, x, y, turn, k, a='ffe95a', b='ffb01f', dark=INK, wing='e2f6ff', wing2='9fdcff', ink=16):
    """Flies to the right."""
    p.at(x, y, turn, k)
    for dx, t in ((-14, -28), (14, 14)):
        p.c.save(); p.c.translate(dx, -30); p.c.rotate(math.radians(t)); p.oval(0, -38, 23, 42).ink(12).fill(wing, wing2, -76, 0); p.c.restore()
    sting = [(-66, -10), (-104, 4), (-66, 16)]; p.round(sting, 3).ink(12); p.round(sting, 3).fill(dark)
    p.oval(0, 0, 74, 52).ink(ink).fill(a, b, -52, 52)
    p.oval(0, 0, 74, 52).clip()
    for sx in (-46, -10): p.poly([(sx, -60), (sx + 19, -60), (sx + 23, 60), (sx + 4, 60)]).fill(dark)
    p.c.restore()
    p.oval(44, -8, 17, 20).fill('ffffff'); p.oval(49, -6, 9, 12).fill(INK); p.oval(52, -11, 3.5).fill('ffffff')
    p.c.new_path(); p.c.move_to(28, -34); p.c.line_to(62, -26); p.c.set_source_rgba(*rgb(INK)); p.c.set_line_width(8); p.c.stroke()
    p.back()

def beam(p, x, y, turn, w, l=300, a='ffd92b', b='3a4bff', ink=INK, core='ffffff', mid='fff6a0'):
    p.at(x, y, turn)
    for width, col in ((w + 30, ink), (w + 8, b), (w * .78, a), (w * .5, mid), (w * .24, core)):
        p.c.new_path(); p.c.move_to(-l / 2, 0); p.c.line_to(l / 2, 0); p.c.set_source_rgba(*rgb(col)); p.c.set_line_width(width); p.c.stroke()
    p.back()

BOLT = [(12, -100), (-48, 14), (-10, 14), (-30, 100), (48, -20), (8, -20), (34, -100)]
def bolt(p, x, y, turn, k, a='fff6a0', b='ffb21f'):
    p.at(x, y, turn, k); p.round(BOLT, 5).ink(20); p.round(BOLT, 5).fill(a, b, -100, 100); p.back()

def make_power(out):
    def pic(name, f): p = Pic(256); f(p); p.save(os.path.join(out, name + '.png'))
    # ---- Quill
    def fan(p, angles, k, **c):
        for t in sorted(angles, key=lambda v: -abs(v)): r = math.radians(t); spine(p, 128 + math.sin(r) * 80, 214 - math.cos(r) * 92, t, k, **c)
    def one_more(p):
        fan(p, (-34, 0, 34), .92); p.at(212, 212, 0, .9).round(PLUS, 5).ink(18); p.round(PLUS, 5).fill('9dff7a', '2fc24e', -36, 36); p.back()
    pic('PU_Quills7', one_more)
    def thick(p):
        # one quill, as fat as can be, and arrows that push it wider
        q = [(-15, 96), (15, 96), (21, 30), (0, -110), (-21, 30)]
        q = [(x * 2.1, y) for x, y in q]
        p.at(128, 134); p.round(q, 12).ink(20); p.round(q, 12).fill('fffaf0', 'f0d3a8', -100, 60)
        p.round(q, 12).clip(); p.poly([(-60, 26), (60, 18), (60, 120), (-60, 120)]).fill('8a4f28', '4a2814', 20, 100); p.poly([(-60, -44), (60, -52), (60, -130), (-60, -130)]).fill('7a4322')
        p.c.new_path(); p.c.move_to(-17, 80); p.c.line_to(-11, -30); p.c.set_source_rgba(1, 1, 1, .38); p.c.set_line_width(11); p.c.stroke(); p.c.restore(); p.back()
        for m in (-1, 1):
            p.at(128 + m * 94, 140, 0, 1, m * 1.0); q = [(30, 0), (0, -30), (0, -13), (-22, -13), (-22, 13), (0, 13), (0, 30)]
            p.round(q, 3).ink(14); p.round(q, 3).fill('ffe95a', 'ff8a1f', -30, 30); p.back()
    pic('PU_QuillFan', thick)
    def handful(p):
        # no ulti: the first throw from a full hand
        rays(p, 'ffe95a', 1); fan(p, (-50, -25, 0, 25, 50), .78)
        for i in range(3): p.round([(66 + i * 44, 222), (102 + i * 44, 222), (102 + i * 44, 246), (66 + i * 44, 246)], 7).ink(13).fill('ffe95a', 'ff9f1f', 222, 246)
    pic('PU_UltiQuill', handful)
    # ---- Rollo
    def grow(p):
        mudball(p, 44, 200, 28, ink=14, extra=False); mudball(p, 102, 172, 44, ink=16, extra=False); mudball(p, 178, 108, 68)
    pic('PU_BallGrow', grow)
    def stuck(p):
        splat = []
        for i in range(18): t = i * math.pi / 9; r = 108 if i % 2 == 0 else 78; splat.append((128 + r * 1.06 * math.cos(t), 172 + r * .58 * math.sin(t)))
        p.round(splat, 22).ink(18); p.round(splat, 22).fill('b9804c', '6b3f22', 104, 240)
        boot = [(86, 34), (150, 34), (152, 104), (206, 122), (212, 168), (84, 168)]
        p.round(boot, 14).ink(20); p.round(boot, 14).fill('7ed6ff', '2a86ea', 34, 168)
        p.round([(80, 28), (156, 28), (156, 54), (80, 54)], 8).ink(14).fill('ffffff', 'cfe6ff', 28, 54)
        p.round([(78, 150), (220, 150), (224, 186), (74, 186)], 14).fill('8a5530', '6b3f22', 150, 186)
        for x, y, r in ((78, 192, 15), (180, 200, 12), (126, 206, 10)): p.oval(x, y, r).fill('d9a066', a=.8)
    pic('PU_BallSlow', stuck)
    def bomb(p):
        # thrown over everything, onto the spot in the ring
        rays(p, 'ff6fd0')
        for rx, ry, w, col in ((82, 25, 22, INK), (82, 25, 10, 'ffffff')): p.oval(158, 214, rx, ry); p.c.set_source_rgba(*rgb(col)); p.c.set_line_width(w); p.c.stroke()
        for x, y, q in ((24, 206, 9), (32, 164, 12), (52, 126, 15)): p.oval(x, y, q).ink(11).fill('ff9bdc', 'c2278c', y - q, y + q)
        mudball(p, 144, 104, 78, 'ff9bdc', 'c2278c', '8f1573', extra=False)
        for x, y, t in ((196, 26, 40), (226, 66, 68), (112, 212, 0)):
            drop = [(0, -24), (13, 4), (0, 18), (-13, 4)]; p.at(x, y, t, .9).round(drop, 8).ink(12); p.round(drop, 8).fill('ff9bdc', 'c2278c', -24, 18); p.back()
    pic('PU_UltiBall', bomb)
    # ---- Buzzy
    def turn(p):
        p.c.new_path(); p.c.move_to(36, 226); p.c.curve_to(30, 120, 70, 72, 150, 76)
        p.c.set_dash([1, 30]); p.ink(26); p.c.new_path(); p.c.move_to(36, 226); p.c.curve_to(30, 120, 70, 72, 150, 76); p.c.set_source_rgba(*rgb('ffe95a')); p.c.set_line_width(14); p.c.stroke(); p.c.set_dash([])
        bee(p, 158, 112, 12, .9)
        p.oval(206, 206, 34).ink(14).fill('ff7a6a', 'd92b3a', 172, 240); p.oval(206, 206, 21).fill('ffffff'); p.oval(206, 206, 10).fill('d92b3a')
    pic('PU_BeeTurn', turn)
    def third(p):
        bee(p, 78, 92, -8, .58); bee(p, 176, 84, 6, .58); bee(p, 126, 180, 0, .92)
        p.at(214, 216, 0, .8).round(PLUS, 5).ink(18); p.round(PLUS, 5).fill('9dff7a', '2fc24e', -36, 36); p.back()
    pic('PU_BeeThird', third)
    def swarm(p):
        rays(p, 'ff6fd0'); c = dict(a='ffd1ee', b='ff5fc0', wing='ffffff', wing2='ffd1ee')
        for x, y, t, k in ((74, 76, -10, .52), (186, 72, 10, .52), (56, 164, -6, .52), (206, 168, 8, .52)): bee(p, x, y, t, k, ink=20, **c)
        bee(p, 130, 154, 0, .96, **c)
    pic('PU_UltiBees', swarm)
    def sister(p):
        # her big sister, straight ahead: a bow, a red face and no patience
        rays(p, 'ff6fd0')
        for m in (-1, 1):
            p.c.save(); p.c.translate(128 + m * 70, 128); p.c.rotate(m * .72); p.oval(0, -34, 25, 48).ink(15).fill('ffffff', 'ffd1ee', -80, 10); p.c.restore()
            p.c.new_path(); p.c.move_to(128 + m * 26, 84); p.c.curve_to(128 + m * 30, 52, 128 + m * 46, 40, 128 + m * 60, 36); p.c.set_source_rgba(*rgb(INK)); p.c.set_line_width(13); p.c.stroke(); p.oval(128 + m * 62, 36, 13).ink(11).fill('ffe95a', 'ffb21f', 24, 48)
        p.oval(128, 160, 80, 76).ink(20).fill('ffd1ee', 'ff5fc0', 74, 238)
        p.oval(128, 160, 80, 76).clip(); p.poly([(20, 206), (236, 206), (236, 224), (20, 224)]).fill(INK); p.c.restore()
        for m in (-1, 1):
            x = 128 + m * 38
            p.oval(x, 154, 23, 28).fill(INK); p.oval(x - 7, 146, 8, 10).fill('ffffff'); p.oval(x + 7, 166, 4.5).fill('ffffff')
            p.c.new_path(); p.c.move_to(128 + m * 12, 138); p.c.line_to(128 + m * 68, 112); p.c.set_source_rgba(*rgb(INK)); p.c.set_line_width(15); p.c.stroke()
            p.oval(128 + m * 66, 182, 11, 8).fill('ff2f7a', a=.75)
        p.c.new_path(); p.c.move_to(110, 196); p.c.curve_to(118, 186, 138, 186, 146, 196); p.c.set_source_rgba(*rgb(INK)); p.c.set_line_width(9); p.c.stroke()
        for m in (-1, 1): q = [(128, 78), (128 + m * 58, 50), (128 + m * 54, 104)]; p.round(q, 12).ink(16); p.round(q, 12).fill('ff8a6a', 'e0263c', 50, 104)
        p.oval(128, 78, 15).ink(12).fill('ffb09a', 'e0263c', 63, 93)
    pic('PU_UltiSister', sister)
    # ---- Volt
    def charge(p):
        for i in range(3): chevron(p, 60, 60 + i * 44, 30, 21, 'ffe95a', 'ff8a1f')
        body = [(98, 56), (218, 56), (218, 232), (98, 232)]
        p.round([(134, 26), (182, 26), (182, 60), (134, 60)], 6).ink(18).fill('ffffff', 'b8c4e6', 26, 60)
        p.round(body, 20).ink(20); p.round(body, 20).fill('5a6aa8', '28325f', 56, 232)
        for i in range(3): y = 184 - i * 48; p.round([(116, y), (200, y), (200, y + 34), (116, y + 34)], 7).fill('fff6a0', 'ffc21f', y, y + 34)
        bolt(p, 160, 146, 0, .62)
    pic('PU_BeamCharge', charge)
    def wide(p):
        beam(p, 128, 128, -38, 62)
        for m in (-1, 1):
            r = math.radians(-38); nx, ny = -math.sin(r) * m, math.cos(r) * m
            p.at(128 + nx * 88, 128 + ny * 88, -38 + (0 if m > 0 else 180)); q = [(-26, -14), (0, 24), (26, -14)]; p.round(q, 4).ink(16); p.round(q, 4).fill('ffe95a', 'ff8a1f', -14, 24); p.back()
    pic('PU_BeamWide', wide)
    def echo(p):
        beam(p, 92, 100, -38, 22, a='ffe98a', b='7f8aff', mid='fff9d0'); beam(p, 150, 158, -38, 44)
        p.at(200, 56)
        p.oval(0, 0, 42).ink(14).fill('fff6a0', 'ffb21f', -42, 42)
        q = [(-20, -14), (-7, -14), (0, -4), (7, -14), (20, -14), (7, 4), (20, 22), (7, 22), (0, 12), (-7, 22), (-20, 22), (-7, 4)]
        p.back(); p.at(184, 58, 0, .82).round(q, 1).fill(INK); p.back()
        p.at(214, 58, 0, .82); p.c.new_path(); p.c.move_to(-14, -8); p.c.curve_to(-14, -28, 14, -28, 14, -8); p.c.curve_to(14, 4, 0, 10, -12, 22); p.c.line_to(16, 22); p.c.set_source_rgba(*rgb(INK)); p.c.set_line_width(11); p.c.stroke(); p.back()
    pic('PU_BeamEcho', echo)
    def thunder(p):
        # three bolts, each bigger than the one before
        rays(p, 'ff6fd0')
        for x, y, k in ((48, 96, .62), (112, 112, .84), (194, 126, 1.08)):
            p.oval(x - 26 * k, y + 104 * k, 44 * k, 14 * k).ink(12).fill('ffd1ee', 'ff5fc0', y + 90 * k, y + 118 * k); bolt(p, x, y, 0, k, 'ffe3f6' if k < 1 else 'fffbe0', 'ff5fc0' if k < 1 else 'ffd23a')
    pic('PU_UltiBeam', thunder)

def make_signs(out):
    def pic(name, f): p = Pic(128); f(p); p.save(os.path.join(out, name + '.png'))
    def cut(p, f): p.c.set_operator(cairo.OPERATOR_CLEAR); f(); p.c.set_operator(cairo.OPERATOR_OVER)
    def quills(p):
        for t in (-52, -26, 0, 26, 52):
            r = math.radians(t); p.at(128 + math.sin(r) * 98, 212 - math.cos(r) * 104, t, .86)
            p.round([(-12, 84), (12, 84), (18, 16), (0, -84), (-18, 16)], 6).fill(W); cut(p, lambda: p.poly([(-30, 34), (30, 34), (30, 44), (-30, 44)]).fill(W)); p.back()
    pic('Quills', quills)
    def mud(p):
        p.oval(150, 146, 82).fill(W); cut(p, lambda: (p.oval(120, 112, 26, 18).fill(W), p.oval(186, 168, 18).fill(W), p.oval(134, 188, 14).fill(W)))
        for x, y, w in ((14, 104, 44), (6, 150, 50), (22, 196, 44)): p.round([(x, y - 9), (x + w, y - 9), (x + w, y + 9), (x, y + 9)], 9).fill(W)
    pic('Mud', mud)
    def b(p):
        p.at(132, 152)
        for dx, t in ((-22, -30), (16, 16)): p.c.save(); p.c.translate(dx, -40); p.c.rotate(math.radians(t)); p.oval(0, -44, 28, 50).fill(W); p.c.restore()
        cut(p, lambda: p.oval(0, 0, 100, 68).fill(W)); p.oval(0, 0, 90, 58).fill(W); p.poly([(-82, -16), (-126, 2), (-82, 18)]).fill(W)
        cut(p, lambda: (p.poly([(-54, -70), (-32, -70), (-26, 70), (-48, 70)]).fill(W), p.poly([(-8, -70), (14, -70), (20, 70), (-2, 70)]).fill(W), p.oval(56, -10, 11, 14).fill(W))); p.back()
    pic('Bee', b)
    def be(p):
        p.at(128, 128, -38)
        for w, y in ((46, 0), (14, 46), (14, -46)): p.c.new_path(); p.c.move_to(-86, y); p.c.line_to(104 if y == 0 else 60, y); p.c.set_source_rgba(1, 1, 1, 1); p.c.set_line_width(w); p.c.stroke()
        p.back(); p.poly(star(56, 184, 62, .5, 8, 0)).fill(W); cut(p, lambda: p.oval(56, 184, 17).fill(W))
    pic('Beam', be)

if __name__ == '__main__':
    for folder, f in zip(sys.argv[1:3], (make_power, make_signs)): os.makedirs(folder, exist_ok=True); f(folder); print(folder, len(os.listdir(folder)))
