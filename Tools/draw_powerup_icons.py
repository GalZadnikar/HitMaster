"""Pictures for power-ups that show the hero's own weapon, and white signs for the box boosts (they get their colour in Unity).
Run: python draw_powerup_icons.py <folder>      (needs cairocffi)"""
import math, sys, os
import cairocffi as cairo
N = 256
INK = '2a1244'

def rgb(h, a=1.0): return (int(h[0:2], 16) / 255, int(h[2:4], 16) / 255, int(h[4:6], 16) / 255, a)

class Pic:
    def __init__(s, size=N):
        s.im = cairo.ImageSurface(cairo.FORMAT_ARGB32, size, size)
        s.c = cairo.Context(s.im)
        s.c.scale(size / 256, size / 256)
        s.c.set_line_join(cairo.LINE_JOIN_ROUND); s.c.set_line_cap(cairo.LINE_CAP_ROUND)
    def save(s, name): s.im.write_to_png(name)
    def at(s, x, y, turn=0, k=1.0, kx=None):
        s.c.save(); s.c.translate(x, y); s.c.rotate(math.radians(turn)); s.c.scale(kx or k, k); return s
    def back(s): s.c.restore()
    def poly(s, pts, closed=True):
        s.c.new_path()
        for i, p in enumerate(pts): (s.c.move_to if i == 0 else s.c.line_to)(*p)
        if closed: s.c.close_path()
        return s
    def round(s, pts, r):
        """A polygon with round corners."""
        s.c.new_path(); n = len(pts)
        for i in range(n):
            a, b, c = pts[i - 1], pts[i], pts[(i + 1) % n]
            la = math.dist(a, b); lc = math.dist(b, c); q = min(r, la / 2, lc / 2)
            p = (b[0] + (a[0] - b[0]) * q / la, b[1] + (a[1] - b[1]) * q / la); e = (b[0] + (c[0] - b[0]) * q / lc, b[1] + (c[1] - b[1]) * q / lc)
            (s.c.move_to if i == 0 else s.c.line_to)(*p)
            s.c.curve_to(p[0] + (b[0] - p[0]) * .6, p[1] + (b[1] - p[1]) * .6, e[0] + (b[0] - e[0]) * .6, e[1] + (b[1] - e[1]) * .6, *e)
        s.c.close_path(); return s
    def oval(s, x, y, rx, ry=None):
        s.c.new_path(); s.c.save(); s.c.translate(x, y); s.c.scale(rx, ry or rx); s.c.arc(0, 0, 1, 0, 2 * math.pi); s.c.restore(); s.c.close_path(); return s
    def ink(s, w=14, color=INK): s.c.set_source_rgba(*rgb(color)); s.c.set_line_width(w); s.c.stroke_preserve(); return s
    def fill(s, top, low=None, y0=-60, y1=60, a=1.0):
        if low is None: s.c.set_source_rgba(*rgb(top, a))
        else:
            g = cairo.LinearGradient(0, y0, 0, y1); g.add_color_stop_rgba(0, *rgb(top, a)); g.add_color_stop_rgba(1, *rgb(low, a)); s.c.set_source(g)
        s.c.fill_preserve(); return s
    def line(s, color, w, a=1.0): s.c.set_source_rgba(*rgb(color, a)); s.c.set_line_width(w); s.c.stroke_preserve(); return s
    def clip(s): s.c.save(); s.c.clip_preserve(); return s
    def glow(s, x, y, r, color, a=.8):
        g = cairo.RadialGradient(x, y, 0, x, y, r); g.add_color_stop_rgba(0, *rgb(color, a)); g.add_color_stop_rgba(1, *rgb(color, 0)); s.c.set_source(g); s.c.arc(x, y, r, 0, 7); s.c.fill(); return s

def star(x, y, r, inner=.45, n=5, turn=-90):
    return [(x + (r if i % 2 == 0 else r * inner) * math.cos(math.radians(turn + i * 180 / n)), y + (r if i % 2 == 0 else r * inner) * math.sin(math.radians(turn + i * 180 / n))) for i in range(2 * n)]

BLUE = dict(a='4fb4ff', b='1668e8', edge='d9f4ff', wood='ffc93c', wood2='1b57c9', gem='ffffff')
PINK = dict(a='ff8fd8', b='e0319f', edge='ffe3f6', wood='ffd84a', wood2='a3179b', gem='fff6fd')

def cleaver(p, x, y, turn, k, C):
    """Points to the upper right; the handle ends at the lower left. 0,0 is the middle."""
    p.at(x, y, turn, k)
    blade = [(-20, -46), (62, -46), (88, -14), (76, 44), (-20, 40)]
    handle = [(-92, -14), (-22, -14), (-22, 12), (-92, 12)]
    p.round(handle, 9).ink(20); p.round(blade, 10).ink(20)
    p.round(handle, 9).fill(C['wood'], None)
    for i in range(3): p.poly([(-82 + i * 20, -14), (-73 + i * 20, -14), (-73 + i * 20, 12), (-82 + i * 20, 12)]).fill(C['wood2'])
    p.round(blade, 10).fill(C['a'], C['b'], -46, 44)
    p.round(blade, 10).clip()
    p.poly([(-30, 26), (80, 30), (92, 60), (-30, 60)]).fill(C['edge'])           # the sharp side
    p.poly([(-20, -50), (92, -50), (92, -34), (-20, -34)]).fill('ffffff', a=.28)
    p.c.restore()
    p.round([(-30, -50), (-12, -50), (-12, 44), (-30, 44)], 6).ink(9).fill('ffd84a', 'f2971c', -50, 44)
    p.poly([(34, -26), (54, -6), (34, 14), (14, -6)]).fill(C['gem'])
    p.back()

def rang(p, x, y, turn, k, a='4be3b0', b='0c9b87', tip='e6ff6b'):
    p.at(x, y, turn, k)
    s = [(-78, 58), (-56, 78), (0, 14), (56, 78), (78, 58), (22, -44), (0, -56), (-22, -44)]
    p.round(s, 14).ink(20); p.round(s, 14).fill(a, b, -56, 78)
    p.round(s, 14).clip()
    p.poly([(-90, 40), (-50, 36), (-34, 90), (-90, 90)]).fill(tip); p.poly([(90, 40), (50, 36), (34, 90), (90, 90)]).fill(tip)
    p.c.new_path(); p.c.move_to(-60, 40); p.c.line_to(-14, -34); p.c.line_to(0, -42); p.c.set_source_rgba(1, 1, 1, .45); p.c.set_line_width(10); p.c.stroke()
    p.c.restore()
    p.poly([(-12, -30), (12, -30), (15, -14), (-15, -14)]).fill('fff2b8')
    p.back()

def chest(p, x, y, k, face='7ee7ff', face2='34a7e6', turn=0):
    p.at(x, y, turn, k)
    body = [(-62, -50), (62, -50), (62, 56), (-62, 56)]; lid = [(-70, -62), (70, -62), (70, -26), (-70, -26)]
    p.round(body, 10).ink(20); p.round(lid, 10).ink(20)
    p.round(body, 10).fill('8a4a2c', '5a2a1c', -50, 56)
    p.round([(-40, -18), (40, -18), (40, 38), (-40, 38)], 6).fill(face, face2, -18, 38)
    p.round([(-62, 40), (62, 40), (62, 56), (-62, 56)], 5).fill('ffc93c', 'e08a14', 40, 56)
    p.round(lid, 10).fill('ffdf5e', 'f0a21e', -62, -26)
    p.poly([(-70, -58), (70, -58), (70, -50), (-70, -50)]).fill('fff6c2', a=.7)
    p.poly([(0, -40), (24, -12), (0, 16), (-24, -12)]).ink(8).fill('ffe27a', 'f0a21e', -40, 16); p.poly([(0, -24), (11, -12), (0, 0), (-11, -12)]).fill('6b2f22')
    p.back()

def bomb(p, x, y, k, a='4d5277', b='1c1c3a', ring='ffc93c', spark=True, face=None):
    p.at(x, y, 0, k)
    p.c.new_path(); p.c.move_to(34, -50); p.c.curve_to(48, -86, 72, -84, 78, -68); p.ink(24); p.c.set_source_rgba(*rgb('f0d9a8')); p.c.set_line_width(11); p.c.stroke()
    cap = [(14, -64), (46, -48), (36, -26), (4, -42)]
    p.round(cap, 5).ink(18); p.oval(0, 14, 66).ink(20); p.round(cap, 5).fill(ring, 'e08a14', -64, -26)
    p.oval(0, 14, 66).fill(a, b, -52, 80)
    p.c.save(); p.c.translate(-24, -14); p.c.rotate(-.7); p.oval(0, 0, 22, 12).fill('ffffff', a=.75); p.c.restore()
    if face == 'skull':
        p.oval(4, 14, 32, 28).fill('fff6fd'); p.round([(-14, 30), (22, 30), (22, 50), (-14, 50)], 6).fill('fff6fd')
        p.oval(-8, 16, 9, 10).fill(b); p.oval(17, 16, 9, 10).fill(b); p.poly([(4, 26), (9, 35), (-1, 35)]).fill(b)
        for t in (-4, 4, 12): p.poly([(t - 1.5, 40), (t + 1.5, 40), (t + 1.5, 50), (t - 1.5, 50)]).fill(b)
    else: p.oval(0, 14, 24).line(ring, 9)
    if spark: p.poly(star(82, -72, 30, .5, 8, 0)).ink(8, 'c53a06').fill('ffe95a', 'ff8a1f', -100, -44)
    p.back()

def flake(p, x, y, r, color, w, a=1.0):
    p.at(x, y); p.c.set_source_rgba(*rgb(color, a)); p.c.set_line_width(w)
    for i in range(6):
        p.c.save(); p.c.rotate(i * math.pi / 3); p.c.new_path(); p.c.move_to(0, 0); p.c.line_to(0, -r)
        for q in (.55, .82): p.c.move_to(-r * .24, -r * (q + .17)); p.c.line_to(0, -r * q); p.c.line_to(r * .24, -r * (q + .17))
        p.c.stroke(); p.c.restore()
    p.back()

def chevron(p, x, y, w, h, a, b, turn=0):
    p.at(x, y, turn); q = [(-w, -h), (0, h * .1), (w, -h), (w, h * -.1), (0, h), (-w, h * -.1)]
    p.round(q, 4).ink(14); p.round(q, 4).fill(a, b, -h, h); p.back()

def rays(p, color, a=.9, r=126):
    p.at(128, 128); g = cairo.RadialGradient(0, 0, 0, 0, 0, r); g.add_color_stop_rgba(0, *rgb(color, a)); g.add_color_stop_rgba(.55, *rgb(color, a * .55)); g.add_color_stop_rgba(1, *rgb(color, 0)); p.c.set_source(g)
    for i in range(12):
        t = i * math.pi / 6; p.c.new_path(); p.c.move_to(0, 0); p.c.line_to(r * math.cos(t - .13), r * math.sin(t - .13)); p.c.line_to(r * math.cos(t + .13), r * math.sin(t + .13)); p.c.close_path(); p.c.fill()
    p.back()

def make(out):
    def pic(name, f, size=N):
        p = Pic(size); f(p); p.save(os.path.join(out, name + '.png'))
    pic('PU_Cleaver2', lambda p: (cleaver(p, 112, 112, -128, .92, BLUE), cleaver(p, 140, 134, -42, 1.02, BLUE)))
    pic('PU_UltiCleaver', lambda p: (rays(p, 'ff6fd0'), cleaver(p, 126, 130, -40, 1.34, PINK)))
    def breaker(p):
        p.poly(star(128, 116, 122, .62, 11, 8)).ink(8, 'c53a06').fill('ffe95a', 'ff8a1f', 0, 240)
        chest(p, 128, 138, 1.12)
        p.poly([(118, 72), (142, 104), (124, 118), (150, 146), (130, 160), (146, 196), (108, 158), (126, 146), (102, 116), (122, 104)]).ink(7).fill('fffbe0')
    pic('PU_BoxBreaker', breaker)
    def lucky(p):
        chest(p, 84, 170, .78, 'ffa7dc', 'e0489f', -6); chest(p, 158, 112, .98, '9cf5a8', '2fb85a', 6)
        plus = [(-13, -36), (13, -36), (13, -13), (36, -13), (36, 13), (13, 13), (13, 36), (-13, 36), (-13, 13), (-36, 13), (-36, -13), (-13, -13)]
        p.at(206, 204, 0, .95).round(plus, 5).ink(16); p.round(plus, 5).fill('9dff7a', '2fc24e', -36, 36); p.back()
        chevron(p, 60, 52, 24, 17, 'ffe95a', 'ffa21f'); chevron(p, 60, 84, 24, 17, 'ffe95a', 'ffa21f')
    pic('PU_LuckyBox', lucky)
    pic('PU_Rang2', lambda p: (rang(p, 98, 104, -52, .98), rang(p, 154, 146, -20, 1.08)))
    def trap(p, a='ff8fd8', b='d22c96', tooth='fff6fd'):
        rays(p, 'ff6fd0')
        p.oval(128, 186, 104, 34).ink(16).fill('c2278c', '7a1463', 150, 222); p.oval(128, 180, 74, 21).ink(8).fill('5a0f50')
        p.oval(128, 176, 28, 11).ink(8).fill('ffd84a', 'f0a21e', 164, 188)
        for m in (-1, 1):
            p.at(128, 168, 0, 1, m * 1.0)
            p.c.new_path(); p.c.move_to(100, 10); p.c.curve_to(112, -70, 72, -118, 22, -128); p.c.line_to(14, -96); p.c.curve_to(52, -86, 78, -52, 68, 10); p.c.close_path()
            q = p.c.copy_path(); p.ink(20)
            for t in range(4):
                u = .1 + t * .25; x = 68 * (1 - u) + 20 * u + 16 * math.sin(u * 3.14); y = 4 - 98 * u ** .9; d = math.radians(180 + 38 * u)
                tip = (x + 40 * math.cos(d), y - 40 * math.sin(d) * -1 * -1); nx, ny = 15 * math.sin(d), 15 * math.cos(d)
                p.round([(x + 10 + nx, y + ny), tip, (x + 10 - nx, y - ny)], 3).ink(12).fill(tooth, 'e9b9da', y - 20, y + 20)
            p.c.new_path(); p.c.append_path(q); p.fill(a, b, -128, 10); p.back()
    pic('PU_UltiTrap', trap)
    def dizzy(p):
        p.poly(star(128, 142, 116, .74, 12, 0)).ink(8, '7a1463').fill('ff7ac4', 'c2278c', 20, 250)
        p.oval(128, 158, 74, 66).ink(16).fill('ffe27a', 'f2a01e', 92, 224)
        for m in (-1, 1):
            p.at(128 + m * 30, 146); p.c.set_source_rgba(*rgb(INK)); p.c.set_line_width(10); p.c.new_path(); p.c.move_to(-13, -13); p.c.line_to(13, 13); p.c.move_to(13, -13); p.c.line_to(-13, 13); p.c.stroke(); p.back()
        p.c.new_path(); p.c.move_to(100, 194); p.c.curve_to(110, 180, 118, 206, 128, 192); p.c.curve_to(138, 180, 146, 206, 156, 192); p.c.set_source_rgba(*rgb(INK)); p.c.set_line_width(9); p.c.stroke()
        for x, y, r in ((62, 62, 30), (128, 40, 34), (194, 62, 30)): p.poly(star(x, y, r)).ink(13).fill('fff27a', 'ffb21f', y - r, y + r)
    pic('PU_StunHunter', dizzy)
    def back(p):
        p.at(128, 128)
        p.c.new_path(); p.c.arc(0, 0, 92, math.radians(-40), math.radians(200)); p.ink(44); p.c.new_path(); p.c.arc(0, 0, 92, math.radians(-40), math.radians(200)); p.c.set_source_rgba(*rgb('ff5a5f')); p.c.set_line_width(26); p.c.stroke()
        p.back(); p.at(128 + 92 * math.cos(math.radians(-40)), 128 + 92 * math.sin(math.radians(-40)), -40)
        head = [(-36, 6), (36, 6), (0, -46)]; p.round(head, 4).ink(16); p.round(head, 4).fill('ff8a7a', 'ff4a55', -46, 6); p.back()
        rang(p, 124, 118, -28, 1.0)
    pic('PU_RangReturn', back)
    pic('PU_Bomb3', lambda p: (bomb(p, 66, 112, .74), bomb(p, 162, 108, .74), bomb(p, 116, 168, .92)))
    def fast(p):
        for i in range(3): chevron(p, 60, 56 + i * 46, 32, 22, 'ffe95a', 'ff8a1f')
        bomb(p, 146, 156, 1.0)
    pic('PU_BombFast', fast)
    pic('PU_UltiBomb', lambda p: (rays(p, 'ff6fd0'), bomb(p, 108, 144, 1.18, 'ff8fd8', 'c2278c', 'ffd84a', True, 'skull')))
    def pierce(p):
        chest(p, 104, 128, 1.06, 'ffa7dc', 'e0489f')
        p.at(128, 132)
        for w, col in ((44, INK), (26, '9fe6ff')):
            p.c.new_path(); p.c.move_to(-112, 0); p.c.line_to(60, 0); p.c.set_source_rgba(*rgb(col)); p.c.set_line_width(w); p.c.stroke()
        p.c.new_path(); p.c.move_to(-106, -4); p.c.line_to(40, -4); p.c.set_source_rgba(1, 1, 1, .7); p.c.set_line_width(6); p.c.stroke(); p.back()
        p.oval(196, 132, 48).ink(18).fill('8fe4ff', '2a86ea', 84, 180); flake(p, 196, 132, 36, 'ffffff', 7)
    pic('PU_Pierce', pierce)
    def fire(p):
        rays(p, 'ff6fd0'); p.at(128, 132, 0, 1.12)
        def flame(k, dy, a, b, o):
            p.c.new_path(); p.c.move_to(0, -100 * k + dy); p.c.curve_to(14 * k, -50 * k + dy, 78 * k, -34 * k + dy, 70 * k, 34 * k + dy); p.c.curve_to(66 * k, 76 * k + dy, 34 * k, 92 * k + dy, 0, 92 * k + dy)
            p.c.curve_to(-38 * k, 92 * k + dy, -70 * k, 70 * k + dy, -70 * k, 26 * k + dy); p.c.curve_to(-70 * k, -8 * k + dy, -44 * k, -26 * k + dy, -40 * k, -58 * k + dy); p.c.curve_to(-24 * k, -46 * k + dy, -18 * k, -36 * k + dy, -14 * k, -26 * k + dy); p.c.curve_to(0, -44 * k + dy, 6 * k, -70 * k + dy, 0, -100 * k + dy); p.c.close_path()
            if o: p.ink(o)
            p.fill(a, b, -100 * k + dy, 92 * k + dy)
        flame(1, 0, 'ff8fd8', 'd6218f', 18); flame(.66, 26, 'ffd1ee', 'ff6cc0', 0); flame(.36, 50, 'ffffff', 'ffe3a0', 0); p.back()
    pic('PU_UltiFire', fire)
    def split(p):
        rays(p, 'ff6fd0')
        for t in (-90, -35, 35, 90):
            p.at(128, 142, t); sh = [(-13, -30), (0, -118), (13, -30)]; w = [(-19, -70), (0, -122), (19, -70), (0, -48)]
            p.round([(-9, 0), (9, 0), (9, -70), (-9, -70)], 3).ink(16).fill('ffb0e4'); p.round(w, 4).ink(16); p.round(w, 4).fill('ffe3f6', 'ff6cc0', -122, -48); p.back()
        p.oval(128, 142, 50).ink(18).fill('ff8fd8', 'b51d8e', 92, 192); p.poly(star(128, 142, 36, .32, 4)).fill('ffffff')
    pic('PU_UltiSplit', split)
    def snow(p):
        rays(p, 'ff6fd0'); p.oval(128, 128, 92).ink(18).fill('ff9bdc', 'c2278c', 36, 220); p.c.save(); p.c.translate(94, 78); p.c.rotate(-.7); p.oval(0, 0, 30, 14).fill('ffffff', a=.7); p.c.restore()
        flake(p, 128, 128, 72, '8f1573', 24); flake(p, 128, 128, 72, 'ffffff', 13)
    pic('PU_UltiSnow', snow)
    def hole(p):
        rays(p, 'ff6fd0'); p.at(128, 128); p.oval(0, 0, 96).ink(18).fill('b51d8e')
        for i in range(6):
            p.c.save(); p.c.rotate(i * math.pi / 3); p.c.new_path(); p.c.move_to(30, 0); p.c.curve_to(60, -10, 84, 20, 78, 56); p.c.curve_to(92, 26, 100, -20, 60, -50); p.c.curve_to(56, -24, 40, -12, 30, 0); p.c.close_path(); p.c.set_source_rgba(*rgb('ff8fd8' if i % 2 else 'ffd1ee')); p.c.fill(); p.c.restore()
        p.oval(0, 0, 96).line(INK, 9); p.oval(0, 0, 38).fill('ffffff'); p.oval(0, 0, 31).fill('1d0626'); p.back()
    pic('PU_UltiHole', hole)
    # ---- the same shot, but faster
    def wind(p, rows, color='bff0ff'):
        for x, y, w in rows:
            p.c.new_path(); p.c.move_to(x, y); p.c.line_to(x + w, y); p.c.set_source_rgba(*rgb(INK)); p.c.set_line_width(26); p.c.stroke_preserve(); p.c.set_source_rgba(*rgb(color)); p.c.set_line_width(13); p.c.stroke()
    pic('PU_RangFast', lambda p: (wind(p, ((20, 82, 70), (34, 128, 60), (16, 174, 74))), rang(p, 158, 130, 90, 1.12)))
    pic('PU_SnowFast', lambda p: (wind(p, ((18, 84, 74), (34, 130, 60), (18, 176, 74))), p.oval(164, 130, 70).ink(18).fill('8fe4ff', '2a86ea', 60, 200), flake(p, 164, 130, 53, 'ffffff', 10)))
    def snap(p):
        for t in (-90, 90):
            p.at(128, 138, t); w = [(-22, -72), (0, -124), (22, -72), (0, -46)]
            p.round(w, 4).ink(16); p.round(w, 4).fill('e3c4ff', '9a4dff', -124, -46); p.back()
        p.oval(128, 138, 58).ink(18).fill('c98bff', '6a1fd6', 80, 196)
        z = [(140, 20), (92, 142), (124, 142), (104, 236), (170, 108), (134, 108), (164, 20)]
        p.round(z, 4).ink(18); p.round(z, 4).fill('fff6a0', 'ffb21f', 20, 236)
    pic('PU_SplitFast', snap)
    # ---- white signs, 128 px
    W = 'ffffff'
    def body(p, x, y, k):
        p.at(x, y, 0, k)
        p.oval(0, 0, 50, 46).fill(W); p.poly([(-46, -20), (-56, -66), (-14, -42)]).fill(W); p.poly([(46, -20), (56, -66), (14, -42)]).fill(W)
        p.round([(-34, 30), (-8, 30), (-8, 62), (-34, 62)], 6).fill(W); p.round([(34, 30), (8, 30), (8, 62), (34, 62)], 6).fill(W)
        p.c.set_operator(cairo.OPERATOR_CLEAR); p.oval(-18, -8, 8, 11).fill(W); p.oval(18, -8, 8, 11).fill(W); p.c.set_operator(cairo.OPERATOR_OVER); p.back()
    def up(p, x, y, w=22, h=30): p.poly([(x - w, y + h * .45), (x, y - h * .55), (x + w, y + h * .45), (x + w * .42, y + h * .45), (x + w * .42, y + h * 1.5), (x - w * .42, y + h * 1.5), (x - w * .42, y + h * .45)]).fill(W)
    pic('Giant', lambda p: (body(p, 128, 132, 1.36), up(p, 28, 60, 24, 40), up(p, 228, 60, 24, 40)), 128)
    def tiny(p):
        body(p, 172, 138, .98)
        for i, (x, y, w) in enumerate(((14, 92, 78), (34, 132, 66), (14, 172, 84))): p.round([(x, y - 9), (x + w, y - 9), (x + w, y + 9), (x, y + 9)], 9).fill(W)
    pic('Tiny', tiny, 128)
    def twice(p):
        p.poly([(18, 96), (56, 96), (78, 128), (100, 96), (136, 96), (98, 148), (138, 204), (98, 204), (76, 170), (54, 204), (16, 204), (56, 148)]).fill(W)
        p.c.new_path(); p.c.move_to(146, 104); p.c.curve_to(146, 40, 240, 34, 240, 96); p.c.curve_to(240, 130, 212, 146, 194, 168); p.c.line_to(244, 168); p.c.line_to(244, 204); p.c.line_to(142, 204); p.c.line_to(142, 172); p.c.curve_to(166, 140, 202, 124, 202, 98); p.c.curve_to(202, 78, 182, 80, 182, 104); p.c.close_path(); p.fill(W)
    pic('DoubleDamage', twice, 128)
    # ---- the round time badge of a match
    pic('BadgeDisc', lambda p: p.oval(128, 128, 126).fill(W), 128)
    def ring(p): p.c.new_path(); p.c.arc(128, 128, 113, 0, 2 * math.pi); p.c.set_source_rgba(1, 1, 1, 1); p.c.set_line_width(25); p.c.stroke()
    pic('BadgeRing', ring, 128)

if __name__ == '__main__':
    out = sys.argv[1]; os.makedirs(out, exist_ok=True); make(out); print(sorted(os.listdir(out)))
