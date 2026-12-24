"""Draws the pictures of the event mode (WARP DUEL): the cleaver that flies through the gates on its card, the event's icon (a
cleaver coming out of a warp gate) and the star its prizes are won with. Needs cairocffi.   python3 draw_warp_event.py <output folder>"""
import math, sys
import cairocffi as cairo

OUT = sys.argv[1] if len(sys.argv) > 1 else "."
INK = (.035, .03, .13)
rgb = lambda h: tuple(int(h[i:i + 2], 16) / 255 for i in (0, 2, 4))


def poly(c, points):
    c.move_to(*points[0])
    for p in points[1:]:
        c.line_to(*p)
    c.close_path()


def shape(c, points, colour, ink=0):
    """A flat face, with a thick dark outline under it when 'ink' is given."""
    poly(c, points)
    if ink:
        c.set_source_rgb(*INK)
        c.set_line_width(ink)
        c.set_line_join(cairo.LINE_JOIN_ROUND)
        c.stroke_preserve()
    c.set_source_rgb(*colour)
    c.fill()


def cleaver(c, size):
    """Upright in a square of 'size' around 0, 0: blade above, handle below. The colours of the blue team's cleaver."""
    c.save()
    c.scale(size / 200, size / 200)
    blade = [(-34, -88), (22, -92), (52, -58), (52, 2), (30, 26), (-34, 26), (-54, 4), (-54, -62)]
    handle = [(-13, 26), (15, 26), (17, 88), (8, 96), (-8, 96), (-15, 88)]
    for part in (handle, blade):
        shape(c, part, INK, 17)
    shape(c, handle, rgb("2b2f63"))
    for y in (50, 66, 82):
        shape(c, [(-14, y), (16, y), (16, y + 8), (-14, y + 8)], rgb("3f8cff"))
    shape(c, blade, rgb("1f6ff0"))
    shape(c, [(-34, -88), (22, -92), (52, -58), (52, -40), (-54, -40), (-54, -62)], rgb("48a4ff"))
    shape(c, [(-54, -62), (-34, -88), (-26, -87), (-40, -60), (-40, 4), (-28, 26), (-34, 26), (-54, 4)], rgb("f2f8ff"))   # the edge
    shape(c, [(52, -58), (52, 2), (30, 26), (22, 26), (38, 0), (38, -56)], rgb("134cc0"))
    shape(c, [(6, -66), (28, -34), (6, -2), (-16, -34)], rgb("ffffff"))
    shape(c, [(6, -66), (28, -34), (6, -34)], rgb("cfe6ff"))
    shape(c, [(-32, 12), (34, 12), (28, 28), (-30, 28)], rgb("ffd23a"))
    shape(c, [(-32, 12), (34, 12), (32, 18), (-32, 18)], rgb("ffee9a"))
    c.restore()


def save(name, size, draw):
    s = cairo.ImageSurface(cairo.FORMAT_ARGB32, size, size)
    draw(cairo.Context(s), size)
    s.write_to_png(OUT + "/" + name)


def shot(c, n):
    c.translate(n / 2, n / 2)
    c.scale(n / 256, n / 256)
    cleaver(c, 226)


def icon(c, n):
    c.translate(n / 2, n / 2)
    c.scale(n / 256, n / 256)
    c.translate(-10, 12)
    rx, ry, tilt = 74, 104, -.42

    def ellipse(k, dx=0, dy=0, grow=0):
        c.save()
        c.translate(dx, dy)
        c.rotate(tilt)
        c.scale((rx + grow) * k, (ry + grow) * k)
        c.new_sub_path()
        c.arc(0, 0, 1, 0, math.tau)
        c.restore()

    ellipse(1, 0, 0, 13); c.set_source_rgb(*INK); c.fill()
    g = cairo.LinearGradient(-80, -100, 80, 100)
    for at, col in ((0, "7df6ff"), (.38, "8a6bff"), (.7, "d94dff"), (1, "ff6fd0")):
        g.add_color_stop_rgb(at, *rgb(col))
    ellipse(1); c.set_source(g); c.fill()
    ellipse(.80); c.set_source_rgb(*INK); c.fill()
    # inside: a turning tunnel
    ellipse(.755); c.save(); c.clip()
    r = cairo.RadialGradient(0, 0, 4, 0, 0, 92)
    r.add_color_stop_rgb(0, *rgb("ffd9ff")); r.add_color_stop_rgb(.28, *rgb("c04dff")); r.add_color_stop_rgb(1, *rgb("3a14a8"))
    c.set_source(r); c.paint()
    c.rotate(tilt); c.scale(.74, 1)
    for k in range(5):
        c.new_path()
        for i in range(42):
            q = i / 41
            a = k * math.tau / 5 + q * 2.6
            c.line_to(math.cos(a) * 86 * q, math.sin(a) * 86 * q)
        for i in range(41, -1, -1):
            q = i / 41
            a = k * math.tau / 5 + q * 2.6 + .34
            c.line_to(math.cos(a) * 86 * q, math.sin(a) * 86 * q)
        c.close_path()
        c.set_source_rgba(.55, .95, 1, .34)
        c.fill()
    c.restore()
    # a gleam on the rim
    c.save(); c.rotate(tilt); c.scale(rx * .90, ry * .90); c.new_sub_path(); c.arc(0, 0, 1, math.radians(188), math.radians(262)); c.restore()
    c.set_source_rgba(1, 1, 1, .85); c.set_line_width(7); c.set_line_cap(cairo.LINE_CAP_ROUND); c.stroke()
    # the cleaver: its handle is still in the gate
    way = math.radians(48)
    c.save()
    c.translate(58, -52)
    c.rotate(way)
    cleaver(c, 150)
    c.restore()


def star(c, n):
    """Violet, so nobody takes it for the yellow star of XP."""
    c.translate(n / 2, n / 2 + 6 * n / 256)
    c.scale(n / 256, n / 256)
    points = []
    for i in range(10):
        a, r = i * math.pi / 5, 100 if i % 2 == 0 else 56
        points.append((math.sin(a) * r, -math.cos(a) * r))

    def path(grow=1., soft=20):
        """The same star with round points."""
        ps = [(x * grow, y * grow) for x, y in points]
        for i in range(10):
            (ax, ay), (bx, by), (cx, cy) = ps[i - 1], ps[i], ps[(i + 1) % 10]
            k = soft if i % 2 == 0 else 9
            la, lc = math.hypot(ax - bx, ay - by), math.hypot(cx - bx, cy - by)
            p0 = (bx + (ax - bx) * k / la, by + (ay - by) * k / la)
            p1 = (bx + (cx - bx) * k / lc, by + (cy - by) * k / lc)
            (c.move_to if i == 0 else c.line_to)(*p0)
            c.curve_to(p0[0] + (bx - p0[0]) * .62, p0[1] + (by - p0[1]) * .62, p1[0] + (bx - p1[0]) * .62, p1[1] + (by - p1[1]) * .62, *p1)
        c.close_path()

    path(); c.set_source_rgb(*INK); c.set_line_width(26); c.set_line_join(cairo.LINE_JOIN_ROUND); c.stroke_preserve(); c.fill()
    g = cairo.LinearGradient(0, -100, 0, 90)
    for at, col in ((0, "ff9df2"), (.42, "d95bff"), (1, "7a2bff")):
        g.add_color_stop_rgb(at, *rgb(col))
    path(); c.set_source(g); c.fill()
    # the lower half in the shade, a face of light above
    path(); c.save(); c.clip()
    c.rectangle(-120, 26, 240, 120); c.set_source_rgba(*rgb("5a14d8"), .42); c.fill()
    c.restore()
    c.save(); c.translate(0, -4); path(.72, 16); c.restore()
    g = cairo.LinearGradient(0, -80, 0, 60)
    g.add_color_stop_rgba(0, 1, .86, 1, .95); g.add_color_stop_rgba(.55, .93, .5, 1, .75); g.add_color_stop_rgba(1, .6, .3, 1, .2)
    c.set_source(g); c.fill()
    c.new_path(); c.move_to(-26, -34); c.curve_to(-20, -52, -10, -64, -4, -70)
    c.set_source_rgba(1, 1, 1, .95); c.set_line_width(11); c.set_line_cap(cairo.LINE_CAP_ROUND); c.stroke()


save("WarpStar.png", 256, star)
save("WarpShot.png", 256, shot)
save("WarpIcon.png", 256, icon)
