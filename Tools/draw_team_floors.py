"""Paints the floors of the 2v2 courts: sand, ice and lava stone, in the look of the duel's islands (Surf, FrostBlue, ForgeBlue).
One court is 15.6 x 12 m. The pictures are square and the court stretches them back (TeamCourt.shader), so nothing is lost to padding.
The coloured rim comes from the shader; here its place stays plain. The forest's floors are painted in Unity (TeamStages.cs).

    python3 draw_team_floors.py <output folder>          needs: pip install cairocffi
"""
import sys, math, random, os
import cairocffi as cairo

W, H, SIZE = 15.6, 12.0, 1024
R = 1.55                                    # corner of the court


def canvas(color):
    s = cairo.ImageSurface(cairo.FORMAT_RGB24, SIZE, SIZE)
    c = cairo.Context(s)
    c.scale(SIZE / W, -SIZE / H)            # metres, forward is up
    c.translate(W / 2, -H / 2)
    rgb(c, color)
    c.paint()
    return s, c


def rgb(c, color, a=1.0):
    c.set_source_rgba(color[0] / 255, color[1] / 255, color[2] / 255, a)


def rim(c, inset):
    """The court's outline, so many metres further in."""
    w, h, r = W / 2 - inset, H / 2 - inset, max(.02, R - inset * .62)
    c.new_path()
    for x, y, a in ((w - r, h - r, 0), (-w + r, h - r, 90), (-w + r, -h + r, 180), (w - r, -h + r, 270)):
        c.arc(x, y, r, math.radians(a), math.radians(a + 90))
    c.close_path()


def poly(c, points, color, a=1.0):
    c.new_path()
    for p in points: c.line_to(*p)
    c.close_path()
    rgb(c, color, a)
    c.fill()


def line(c, points, wide, color, a=1.0):
    c.new_path()
    for p in points: c.line_to(*p)
    c.set_line_width(wide)
    c.set_line_join(cairo.LINE_JOIN_MITER)
    c.set_line_cap(cairo.LINE_CAP_BUTT)
    rgb(c, color, a)
    c.stroke()


def dashes(c, y, color, half=5.9, on=.30, off=.27, wide=.065):
    x = -half
    while x < half:
        line(c, [(x, y), (min(half, x + on), y)], wide, color)
        x += on + off


MASK = [(-1.0, .93), (-.72, .66), (.0, .80), (.72, .66), (1.0, .93), (.94, .20), (.86, -.42), (.62, -.62), (.55, -.40), (.34, -.66), (.24, -.44), (0, -.30),
        (-.24, -.44), (-.34, -.66), (-.55, -.40), (-.62, -.62), (-.86, -.42), (-.94, .20)]
EYE = [(.17, .02), (.62, .28), (.55, -.12), (.33, -.23)]


def mask(c, x, y, k, color, hole, split=True):
    poly(c, [(x + a * k, y + b * k) for a, b in MASK], color)
    for s in (-1, 1): poly(c, [(x + a * k * s, y + b * k) for a, b in EYE], hole)
    if split: line(c, [(x, y + .84 * k), (x, y - .34 * k)], .035 * k, hole)


def inside(x, y, inset):
    w, h, r = W / 2 - inset, H / 2 - inset, max(.02, R - inset * .62)
    if abs(x) > w or abs(y) > h: return False
    dx, dy = abs(x) - (w - r), abs(y) - (h - r)
    return dx <= 0 or dy <= 0 or dx * dx + dy * dy < r * r


def somewhere(rnd, inset):
    while True:
        x, y = rnd.uniform(-W / 2, W / 2), rnd.uniform(-H / 2, H / 2)
        if inside(x, y, inset): return x, y


def sand(folder):
    rnd = random.Random(8)
    base, dark, light, line_, deep = (247, 215, 152), (237, 191, 123), (255, 231, 172), (255, 242, 194), (227, 172, 104)
    s, c = canvas(base)
    # the wet band along the rim
    c.set_fill_rule(cairo.FILL_RULE_EVEN_ODD)
    for inset, color in ((.78, deep), (.90, (239, 197, 129))):
        rim(c, inset); c.rectangle(-W, -H, 2 * W, 2 * H); rgb(c, color); c.fill()
    c.set_fill_rule(cairo.FILL_RULE_WINDING)
    rim(c, 1.12); rgb(c, base); c.fill()
    rim(c, .66); c.set_line_width(.16); rgb(c, (255, 250, 225)); c.stroke()
    # wind on the sand: long soft ripples, only in patches
    for i in range(26):
        x, y = somewhere(rnd, 1.7)
        if math.hypot(x, y) < 2.6: continue
        for k in range(rnd.randint(2, 4)):
            w = rnd.uniform(.5, 1.0) * (1 - k * .16)
            yy = y - k * .19
            c.new_path(); c.move_to(x - w, yy); c.curve_to(x - w * .4, yy + .13, x + w * .3, yy - .09, x + w, yy + .05)
            c.set_line_width(.045); c.set_line_cap(cairo.LINE_CAP_ROUND); rgb(c, (240, 203, 137)); c.stroke()
    for i in range(330):
        x, y = somewhere(rnd, .95)
        r = rnd.uniform(.022, .10) ** 1.0
        c.save(); c.translate(x, y); c.scale(1, .68); c.new_path(); c.arc(0, 0, r, 0, 7); c.restore()
        rgb(c, light if rnd.random() < .45 else (239, 197, 129)); c.fill()
    # the inner line with its marks
    rim(c, 1.36); c.set_line_width(.055); rgb(c, line_); c.stroke()
    for x in (-5, -2.5, 0, 2.5, 5):
        for y in (-1, 1): poly(c, [(x - .21, y * (H / 2 - 1.52)), (x + .21, y * (H / 2 - 1.52)), (x + .21, y * (H / 2 - 1.70)), (x - .21, y * (H / 2 - 1.70))], line_)
    for y in (-2.4, 0, 2.4):
        for x in (-1, 1): poly(c, [(x * (W / 2 - 1.52), y - .21), (x * (W / 2 - 1.52), y + .21), (x * (W / 2 - 1.70), y + .21), (x * (W / 2 - 1.70), y - .21)], line_)
    # the sign
    for r, w in ((2.16, .10), (1.96, .045)):
        c.new_path(); c.arc(0, 0, r, 0, 7); c.set_line_width(w); rgb(c, dark); c.stroke()
    mask(c, 0, 0, 1.42, dark, base)
    for y, k in ((3.42, 1.0), (2.98, .67)):
        poly(c, [(-.75 * k, y - .27 * k), (0, y + .27 * k), (.75 * k, y - .27 * k), (.75 * k, y - .54 * k), (0, y - .02 * k), (-.75 * k, y - .54 * k)], dark)
    poly(c, [(-.75, -3.0), (0, -3.5), (.75, -3.0), (.75, -3.27), (0, -3.77), (-.75, -3.27)], dark)
    dashes(c, -1.5, line_)
    # shells and one star
    for i in range(9):
        x, y = somewhere(rnd, 1.9)
        if math.hypot(x, y) < 2.7: continue
        a, k = rnd.uniform(0, 6.28), rnd.uniform(.13, .19)
        tone = rnd.choice(((255, 246, 226), (250, 190, 160), (255, 224, 190)))
        c.save(); c.translate(x + .03, y - .045); c.rotate(a); c.new_path(); c.arc(0, 0, k * 1.04, .25, 2.89); c.line_to(0, -k * .55); c.close_path(); rgb(c, deep, .8); c.fill(); c.restore()
        c.save(); c.translate(x, y); c.rotate(a); c.new_path(); c.arc(0, 0, k, .25, 2.89); c.line_to(0, -k * .55); c.close_path(); rgb(c, tone); c.fill()
        for q in (.75, 1.2, 1.57, 1.95, 2.4): line(c, [(0, -k * .4), (math.cos(q) * k * .92, math.sin(q) * k * .92)], .016, deep, .75)
        c.restore()
    x, y = 5.1, -2.5
    for dx, dy, tone in ((.04, -.05, (222, 166, 100)), (0, 0, (240, 128, 84))):
        c.new_path()
        for i in range(10):
            a, r = 1.75 + i * math.pi / 5, .34 if i % 2 == 0 else .135
            c.line_to(x + dx + math.cos(a) * r, y + dy + math.sin(a) * r)
        c.close_path(); c.set_line_join(cairo.LINE_JOIN_ROUND); c.set_line_width(.09); rgb(c, tone); c.fill_preserve(); c.stroke()
    for i in range(5):
        a = 1.75 + i * math.pi * .4
        for r in (.05, .13, .2):
            c.new_path(); c.arc(x + math.cos(a) * r, y + math.sin(a) * r, .021, 0, 7); rgb(c, (255, 190, 140)); c.fill()
    s.write_to_png(os.path.join(folder, 'TeamSand.png'))


def cracks(c, rnd, count, draw):
    """Broken lines that start at the rim and look for the middle."""
    for i in range(count):
        t = (i + rnd.uniform(.15, .85)) / count * 2 * (W + H)
        w, h = W / 2 - .66, H / 2 - .66
        if t < W: x, y, a = t - W / 2, h, -90
        elif t < W + H: x, y, a = w, H / 2 - (t - W), 180
        elif t < 2 * W + H: x, y, a = W / 2 - (t - W - H), -h, 90
        else: x, y, a = -w, (t - 2 * W - H) - H / 2, 0
        if not inside(x, y, .60) or abs(x) < 1.5 and y > 0: continue       # (not through the arrows)
        a = math.radians(a + rnd.uniform(-28, 28))
        p = [(x, y)]
        for k in range(rnd.randint(2, 4)):
            a += math.radians(rnd.uniform(-52, 52))
            d = rnd.uniform(.35, .95)
            x, y = x + math.cos(a) * d, y + math.sin(a) * d
            if not inside(x, y, .60): break
            p.append((x, y))
        if len(p) > 1: draw(p)


def chips(c, rnd, count, tones, big=(.05, .20)):
    for i in range(count):
        x, y = somewhere(rnd, 1.0)
        k, a = rnd.uniform(*big), rnd.uniform(-.35, .35)
        q = [(-1, .32), (1, .22), (-.1, -.55)]
        poly(c, [(x + (u * math.cos(a) - v * math.sin(a)) * k, y + (u * math.sin(a) + v * math.cos(a)) * k) for u, v in q], rnd.choice(tones))


def ticks(c, color, inset, step=1.02):
    n = int(W / step)
    for i in range(1, n):
        x = -W / 2 + i * W / n
        for s in (-1, 1): line(c, [(x, s * (H / 2 - inset)), (x + .06, s * (H / 2 - inset - .24))], .10, color)
    n = int(H / step)
    for i in range(1, n):
        y = -H / 2 + i * H / n
        for s in (-1, 1): line(c, [(s * (W / 2 - inset), y), (s * (W / 2 - inset - .24), y + .06)], .10, color)


def ice(folder):
    rnd = random.Random(21)
    base, shade, white, pale = (176, 229, 245), (133, 201, 230), (225, 251, 255), (199, 238, 246)
    s, c = canvas(base)
    # panes: where the ice froze at another time it has another tone
    for i in range(16):
        x, y = somewhere(rnd, .3)
        n, r = rnd.randint(5, 7), rnd.uniform(1.0, 2.6)
        a0 = rnd.uniform(0, 6)
        poly(c, [(x + math.cos(a0 + k * 6.283 / n) * r * rnd.uniform(.72, 1.15), y + math.sin(a0 + k * 6.283 / n) * r * .7 * rnd.uniform(.72, 1.15)) for k in range(n)], rnd.choice(((168, 223, 243), (186, 234, 247))), .75)
    rim(c, .74); c.set_line_width(.10); rgb(c, white); c.stroke()
    ticks(c, shade, .82)
    chips(c, rnd, 86, (shade, shade, pale))
    # skates and slides
    for i in range(9):
        x, y = somewhere(rnd, 2)
        a, d = rnd.uniform(0, 3.14), rnd.uniform(.7, 1.7)
        c.new_path(); c.arc(x, y, d, a, a + rnd.uniform(.5, .9)); c.set_line_width(.032); rgb(c, white, .8); c.stroke()
        c.new_path(); c.arc(x, y, d + .09, a + .03, a + rnd.uniform(.45, .8)); c.set_line_width(.022); rgb(c, white, .6); c.stroke()
    def crack(p):
        line(c, [(x + .045, y - .045) for x, y in p], .075, shade)
        line(c, p, .052, white)
        if len(p) > 2 and rnd.random() < .7:
            x, y = p[1]; a = rnd.uniform(0, 6.28); q = [(x, y), (x + math.cos(a) * .4, y + math.sin(a) * .4)]
            line(c, [(u + .035, v - .035) for u, v in q], .05, shade); line(c, q, .036, white)
    cracks(c, rnd, 30, crack)
    rim(c, 1.46); c.set_line_width(.055); rgb(c, white); c.stroke()
    # the snowflake
    for i in range(3):
        a = math.radians(i * 60)
        line(c, [(-math.cos(a) * 2.0, -math.sin(a) * 2.0), (math.cos(a) * 2.0, math.sin(a) * 2.0)], .25, shade)
    for i in range(6):
        a = math.radians(i * 60)
        for r, d in ((.95, .72), (1.45, .52)):
            for t in (-1, 1):
                b = a + t * math.radians(52)
                x, y = math.cos(a) * r, math.sin(a) * r
                line(c, [(x, y), (x + math.cos(b) * d, y + math.sin(b) * d)], .19, shade)
    for y in (3.55, 3.18): line(c, [(-.78, y - .42), (0, y + .10), (.78, y - .42)], .15, white)
    dashes(c, -1.5, white)
    s.write_to_png(os.path.join(folder, 'TeamIce.png'))


def forge(folder):
    rnd = random.Random(5)
    base, dark, light, deep, fire = (112, 97, 129), (91, 77, 112), (172, 137, 160), (69, 57, 83), (255, 145, 80)
    s, c = canvas(base)
    # slabs
    for i in range(18):
        x, y = somewhere(rnd, .3)
        n, r = rnd.randint(4, 6), rnd.uniform(1.0, 2.4)
        a0 = rnd.uniform(0, 6)
        poly(c, [(x + math.cos(a0 + k * 6.283 / n) * r * rnd.uniform(.75, 1.15), y + math.sin(a0 + k * 6.283 / n) * r * .75 * rnd.uniform(.75, 1.15)) for k in range(n)], rnd.choice(((106, 91, 123), (118, 102, 135))), .8)
    rim(c, .74); c.set_line_width(.10); rgb(c, light); c.stroke()
    ticks(c, dark, .82)
    chips(c, rnd, 80, (dark, dark, (126, 106, 139)))
    mask(c, 0, -.05, 1.95, dark, base, split=False)
    rim(c, 1.46); c.set_line_width(.055); rgb(c, light); c.stroke()
    def crack(p):
        line(c, p, .125, deep)
        line(c, p, .058, fire)
        if len(p) > 2 and rnd.random() < .75:
            x, y = p[1]; a = rnd.uniform(0, 6.28); q = [(x, y), (x + math.cos(a) * .42, y + math.sin(a) * .42)]
            line(c, q, .10, deep); line(c, q, .042, fire)
    cracks(c, rnd, 29, crack)
    # a few that opened further in
    for i in range(7):
        x, y = somewhere(rnd, 2.2)
        if math.hypot(x, y) < 2.5: continue
        a, p = rnd.uniform(0, 6.28), [(x, y)]
        for k in range(3):
            a += rnd.uniform(-.9, .9); d = rnd.uniform(.25, .6); x, y = x + math.cos(a) * d, y + math.sin(a) * d; p.append((x, y))
        crack(p)
    for y in (3.55, 3.18): line(c, [(-.78, y - .42), (0, y + .10), (.78, y - .42)], .15, light)
    dashes(c, -1.5, light)
    s.write_to_png(os.path.join(folder, 'TeamForge.png'))


if __name__ == '__main__':
    folder = sys.argv[1] if len(sys.argv) > 1 else '.'
    sand(folder)
    ice(folder)
    forge(folder)
