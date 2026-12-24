"""The on-screen controls of a match: joystick bases, thumb buttons, the reload ring and the frame of the ulti button.
Same flat, two-toned look with a dark edge and a lip at the bottom as the buttons of the menu (GUI Pro - Casual Game).
Run: python draw_controls.py <folder>      (needs cairocffi)"""
import math, sys, os
import cairocffi as cairo
INK = '0a1026'

def rgb(h, a=1.0): return (int(h[0:2], 16) / 255, int(h[2:4], 16) / 255, int(h[4:6], 16) / 255, a)

class Pic:
    """A square picture; 0,0 is its middle and 100 its edge."""
    def __init__(s, size):
        s.size = size; s.im = cairo.ImageSurface(cairo.FORMAT_ARGB32, size, size); s.c = cairo.Context(s.im)
        s.c.translate(size / 2, size / 2); s.c.scale(size / 200, size / 200)
        s.c.set_line_join(cairo.LINE_JOIN_ROUND); s.c.set_line_cap(cairo.LINE_CAP_ROUND)
    def save(s, name): s.im.write_to_png(name)
    def oval(s, r, x=0, y=0, ry=None):
        s.c.new_path(); s.c.save(); s.c.translate(x, y); s.c.scale(r, ry or r); s.c.arc(0, 0, 1, 0, 2 * math.pi); s.c.restore(); s.c.close_path(); return s
    def ring(s, r, w, color, a=1.0, a0=0, a1=360, cap=True):
        s.c.new_path(); s.c.arc(0, 0, r, math.radians(a0), math.radians(a1)); s.c.set_line_width(w)
        s.c.set_line_cap(cairo.LINE_CAP_ROUND if cap else cairo.LINE_CAP_BUTT)
        if isinstance(color, tuple):
            g = cairo.LinearGradient(0, -r, 0, r)
            for i, h in enumerate(color): g.add_color_stop_rgba(i / (len(color) - 1), *rgb(h, a))
            s.c.set_source(g)
        else: s.c.set_source_rgba(*rgb(color, a))
        s.c.stroke(); return s
    def poly(s, pts):
        s.c.new_path()
        for i, p in enumerate(pts): (s.c.move_to if i == 0 else s.c.line_to)(*p)
        s.c.close_path(); return s
    def fill(s, top, low=None, y0=-60, y1=60, a=1.0, a1=None):
        if low is None: s.c.set_source_rgba(*rgb(top, a))
        else:
            g = cairo.LinearGradient(0, y0, 0, y1); g.add_color_stop_rgba(0, *rgb(top, a)); g.add_color_stop_rgba(1, *rgb(low, a if a1 is None else a1)); s.c.set_source(g)
        s.c.fill_preserve(); return s
    def line(s, w, color, a=1.0): s.c.set_source_rgba(*rgb(color, a)); s.c.set_line_width(w); s.c.stroke_preserve(); return s
    def radial(s, r0, r1, c0, a0, c1, a1):
        g = cairo.RadialGradient(0, 0, r0, 0, 0, r1); g.add_color_stop_rgba(0, *rgb(c0, a0)); g.add_color_stop_rgba(1, *rgb(c1, a1)); s.c.set_source(g); s.c.fill_preserve(); return s

def chevron(p, turn, r, w, h, t, color, a):
    p.c.save(); p.c.rotate(math.radians(turn)); p.c.new_path()
    p.c.move_to(-w, -r + h); p.c.line_to(0, -r); p.c.line_to(w, -r + h)
    p.c.set_line_width(t); p.c.set_source_rgba(*rgb(color, a)); p.c.stroke(); p.c.restore()

def base(name, light, main, dark, arrows):
    p = Pic(512)
    # soft shadow, so it stands out on every arena
    p.oval(98); p.radial(80, 98, '000414', .34, '000414', 0)
    p.oval(86); p.radial(20, 86, '101c48', .34, '081030', .66)
    # the rim: ink, a dark lip below, the coloured band with a lighter upper half, a thin light on its top
    p.ring(84, 17, INK, .92)
    p.ring(84.6, 11.5, dark)
    p.ring(83.2, 9.6, (light, main))
    p.ring(85.6, 2.2, 'ffffff', .62, 212, 328)
    p.ring(76, 1.6, INK, .5)
    # a second, faint ring half way out: how far the thumb is from the middle
    p.ring(47, 1.8, 'ffffff', .13)
    if arrows:
        for t in range(0, 360, 90): chevron(p, t, 66, 9, 8.5, 5.4, light, .8)
    else:
        for t in range(0, 360, 30):
            long = t % 90 == 0
            p.c.save(); p.c.rotate(math.radians(t)); p.c.new_path(); p.c.move_to(0, -71); p.c.line_to(0, -60 if long else -66)
            p.c.set_line_width(5 if long else 3); p.c.set_source_rgba(*rgb(light, .85 if long else .42)); p.c.stroke(); p.c.restore()
    p.save(name)

def knob(name, light, main, deep, lip, move):
    p = Pic(256)
    p.oval(92, 0, 5); p.radial(70, 96, '000414', .4, '000414', 0)
    p.oval(84, 0, 6).fill(INK)                      # edge and lip
    p.oval(78, 0, 7).fill(lip)
    p.oval(78, 0, -2).fill(main, deep, -78, 78)
    # the lighter shape at the upper left, cut by a curve, as on the menu's buttons
    p.c.save(); p.oval(78, 0, -2); p.c.clip()
    p.c.new_path(); p.c.move_to(-100, -100); p.c.line_to(100, -100); p.c.line_to(100, -30); p.c.curve_to(40, -44, 10, 14, -100, 30); p.c.close_path(); p.fill(light)
    p.c.restore()
    p.ring(72, 3.4, 'ffffff', .5, 200, 318)
    # a hollow in the middle for the picture
    p.oval(54, 0, -2).fill(deep, main, -56, 52, .85); p.oval(54, 0, -2).line(3, lip, .75)
    if move:
        for pas in (0, 1):
            for t in range(0, 360, 90):
                p.c.save(); p.c.translate(0, -2 + (3.5 if pas == 0 else 0)); p.c.rotate(math.radians(t)); p.c.new_path()
                p.c.move_to(-13, -20); p.c.line_to(0, -37); p.c.line_to(13, -20); p.c.close_path()
                p.c.set_source_rgba(*rgb(lip if pas == 0 else 'ffffff')); p.c.set_line_width(6); p.c.stroke_preserve(); p.c.fill(); p.c.restore()
    p.save(name)

def beam(name):
    """White light on the rim, where the thumb pulls to (up). Gets its colour in Unity."""
    p = Pic(512)
    for i in range(26):
        k = i / 25; p.ring(83.5, 9.5, 'ffffff', .11, -90 - 34 * (1 - k), -90 + 34 * (1 - k), False)
    g = cairo.RadialGradient(0, -82, 0, 0, -82, 46); g.add_color_stop_rgba(0, 1, 1, 1, .55); g.add_color_stop_rgba(1, 1, 1, 1, 0); p.c.set_source(g); p.c.save(); p.oval(92); p.c.clip(); p.c.arc(0, -82, 46, 0, 7); p.c.set_source(g); p.c.fill(); p.c.restore()
    p.c.new_path(); p.c.move_to(-13, -62); p.c.line_to(0, -74); p.c.line_to(13, -62); p.c.set_line_width(6.5); p.c.set_source_rgba(1, 1, 1, 1); p.c.stroke()
    p.save(name)

def reload(out):
    p = Pic(512); p.ring(90, 13, INK, .85); p.ring(90, 7.5, '2b3a6e'); p.save(os.path.join(out, 'ReloadTrack.png'))
    p = Pic(512); p.ring(90, 7.5, 'ffffff', 1, 0, 360, False); p.save(os.path.join(out, 'ReloadFill.png'))

def spike(p, turn, r0, r1, w, light, dark, ink=True):
    p.c.save(); p.c.rotate(math.radians(turn))
    if ink: p.poly([(-w, -r0), (0, -r1), (w, -r0), (0, -r0 + 10)]).line(9, INK).fill(INK)
    p.poly([(-w, -r0), (0, -r1), (0, -r0 + 10)]).fill(light); p.poly([(w, -r0), (0, -r1), (0, -r0 + 10)]).fill(dark); p.c.restore()

def ulti(name, light, main, dark, deep, gem, gemlow, notches):
    """The frame of the ulti: spikes like a sun, a thick metal ring with a groove for the charge, a jewel on top. Its middle is open."""
    p = Pic(512)
    p.oval(97, 0, 2); p.radial(66, 97, '05010f', .5, '05010f', 0)
    for i in range(12):
        big = i % 3 == 0
        spike(p, i * 30, 74 if big else 78, 97 if big else 93, 13 if big else 11, light, dark)
    p.ring(70.5, 27, INK)
    p.ring(71.6, 20.5, deep)
    p.ring(70, 19, (light, main, dark))
    p.ring(77.2, 2.2, 'ffffff', .75, 205, 335)
    p.ring(66.5, 10.4, INK); p.ring(66.5, 7.2, notches)                      # the groove
    # rivets between the spikes
    for i in range(4):
        a = math.radians(45 + i * 90); x, y = 78.6 * math.cos(a), 78.6 * math.sin(a); p.oval(4.6, x, y).line(3, INK).fill(light)
    # the jewel
    j = [(0, -99), (15, -86), (9.5, -68), (-9.5, -68), (-15, -86)]
    p.poly(j).line(9, INK).fill(INK); p.poly(j).fill(gem, gemlow, -99, -68)
    p.poly([(0, -99), (-15, -86), (-5, -84)]).fill('ffffff', a=.75); p.poly([(0, -99), (-5, -84), (6, -84)]).fill('ffffff', a=.38)
    # open middle
    p.c.set_operator(cairo.OPERATOR_CLEAR); p.oval(59); p.c.fill(); p.c.set_operator(cairo.OPERATOR_OVER)
    p.ring(59.6, 3.4, INK)
    p.save(name)

def gloss(name):
    p = Pic(256)
    p.c.save(); p.oval(93); p.c.clip()
    p.oval(78, -8, -56, 48).fill('ffffff', 'ffffff', -100, -14, .5, .02); p.c.restore()
    p.ring(86, 5, 'ffffff', .32, 28, 118)
    p.save(name)

def rays(name):
    p = Pic(512)
    for i in range(14):
        t = i * 2 * math.pi / 14; w = .115 if i % 2 else .07; r = 99 if i % 2 else 84
        g = cairo.RadialGradient(0, 0, 40, 0, 0, r); g.add_color_stop_rgba(0, 1, 1, 1, .95); g.add_color_stop_rgba(1, 1, 1, 1, 0); p.c.set_source(g)
        p.c.new_path(); p.c.move_to(0, 0); p.c.line_to(r * math.cos(t - w), r * math.sin(t - w)); p.c.line_to(r * math.cos(t + w), r * math.sin(t + w)); p.c.close_path(); p.c.fill()
    p.save(name)

def charge(name):
    """What fills the groove of the ulti's frame. White: it gets its colour in Unity."""
    p = Pic(512); p.ring(66.5, 7.2, 'ffffff', 1, 0, 360, False); p.ring(68.4, 1.4, 'ffffff', 1); p.save(name)

def wave(name):
    p = Pic(512); p.ring(88, 11, 'ffffff', .95); p.ring(78, 14, 'ffffff', .22); p.save(name)

if __name__ == '__main__':
    out = sys.argv[1]; os.makedirs(out, exist_ok=True); f = lambda n: os.path.join(out, n + '.png')
    base(f('StickBase_Move'), '8ce9ff', '2aa8ff', '0f55c4', True)
    base(f('StickBase_Aim'), 'ffef8a', 'ffb41f', 'c8620a', False)
    knob(f('StickKnob_Move'), '6fdcff', '2f9dff', '1a6cf0', '0d3fa8', True)
    knob(f('StickKnob_Aim'), 'ffe34a', 'ffb21c', 'f58a0c', 'a84a05', False)
    knob(f('StickKnob_Off'), 'c3cbe0', '8d98b8', '6b7698', '3a4366', False)
    knob(f('StickKnob_Ulti'), 'ffa8f4', 'ee5fdc', 'b52fd8', '5d1290', False)
    beam(f('StickBeam')); reload(out)
    ulti(f('UltiFrame'), 'b79be6', '7d5cc0', '4b3190', '2a1a5c', '8a76b8', '4b3a7c', '1a1038')
    ulti(f('UltiFrameReady'), 'fff3a0', 'ffc52e', 'f08a10', '9a3f05', 'ff9bf0', 'd01fb0', '5a1a02')
    gloss(f('UltiGloss')); rays(f('UltiRays')); wave(f('UltiWave')); charge(f('UltiCharge'))
