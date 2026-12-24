"""Draws what the tutorial needs besides its hand -> Assets/_Project/Art/Breakwater/
  TutorialSky.png    the daylight sky behind the beach on the first screen (goes round without a seam, it drifts slowly)
  TutorialLock.png   the four corners around the opponent a tap will hit (auto aim); white, the game gives it its colour
  TutorialRing.png   the ring that runs out from a tapping finger"""
import math, os
import cairocffi as cairo
from PIL import Image, ImageFilter

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Assets", "_Project", "Art", "Breakwater")
INK = (0.04, 0.05, 0.16)


def surface(w, h):
    s = cairo.ImageSurface(cairo.FORMAT_ARGB32, w, h)
    c = cairo.Context(s)
    c.set_antialias(cairo.ANTIALIAS_BEST)
    return s, c


def picture(s):
    """cairo keeps colours multiplied with their alpha: undo that, or white edges turn grey."""
    w, h = s.get_width(), s.get_height()
    im = Image.frombuffer("RGBa", (w, h), bytes(s.get_data()), "raw", "BGRa", s.get_stride(), 1)
    return im.convert("RGBA")


def save(im, name):
    im.save(os.path.join(OUT, name))
    print("saved", name, im.size)


# ---- the sky: deep blue on top, nearly white at the sea; clouds with a flat foot like on the opening screen
def cloud(c, x, foot, k, light, low):
    """'k' = size. Circles on one line, cut off at the foot, white on top."""
    puffs = [(-150, 42, 62), (-84, 78, 88), (10, 104, 112), (104, 72, 84), (168, 34, 54)]
    c.save()
    c.rectangle(-4000, -4000, 9000, 4000 + foot)
    c.clip()
    c.new_path()
    for px, up, r in puffs:
        c.new_sub_path()
        c.arc(x + px * k, foot - (up - 30) * k * 0.72, r * k * 0.8, 0, 2 * math.pi)
    g = cairo.LinearGradient(0, foot - 150 * k, 0, foot)
    g.add_color_stop_rgba(0, 1, 1, 1, light)
    g.add_color_stop_rgba(1, *low)
    c.set_source(g)
    c.fill()
    c.restore()


W, H = 1024, 1024
s, c = surface(W, H)
g = cairo.LinearGradient(0, 0, 0, H)
for at, col in ((0, (0.09, 0.42, 0.86)), (0.34, (0.20, 0.62, 0.96)), (0.62, (0.47, 0.82, 1.0)), (0.80, (0.78, 0.95, 1.0)), (1, (0.93, 0.99, 1.0))):
    g.add_color_stop_rgb(at, *col)
c.set_source(g)
c.paint()
far, near = (0.80, 0.93, 1.0, 0.55), (0.80, 0.92, 1.0, 0.95)
for x, foot, k, light, low in ((90, 742, 0.50, 0.75, far), (470, 762, 0.62, 0.72, far), (820, 748, 0.46, 0.75, far),
                               (250, 640, 0.86, 0.98, near), (700, 566, 1.02, 0.98, near), (985, 668, 0.62, 0.95, near)):
    for shift in (-W, 0, W):
        cloud(c, x + shift, foot, k, light, low)
save(picture(s).convert("RGB"), "TutorialSky.png")

# ---- four corners, thick and round, with a dark line around them
S = 256
s, c = surface(S * 2, S * 2)
c.scale(2, 2)
c.set_line_cap(cairo.LINE_CAP_ROUND)
c.set_line_join(cairo.LINE_JOIN_ROUND)
edge, arm, bend = 28, 50, 26


def corners():
    c.new_path()
    for sx, sy in ((1, 1), (-1, 1), (-1, -1), (1, -1)):
        def p(x, y):
            return S / 2 + sx * (x - S / 2), S / 2 + sy * (y - S / 2)
        c.new_sub_path()
        c.move_to(*p(edge, edge + arm + 8))
        c.line_to(*p(edge, edge + bend))
        a, b, d = p(edge, edge + bend * 0.42), p(edge + bend * 0.42, edge), p(edge + bend, edge)
        c.curve_to(*a, *b, *d)
        c.line_to(*p(edge + arm + 8, edge))


corners()
c.set_line_width(31)
c.set_source_rgba(*INK, 1)
c.stroke()
corners()
c.set_line_width(17)
c.set_source_rgba(1, 1, 1, 1)
c.stroke()
save(picture(s).resize((S, S), Image.LANCZOS), "TutorialLock.png")

# ---- the ring of a tap: white, soft on both sides
s, c = surface(S * 2, S * 2)
c.scale(2, 2)
c.arc(S / 2, S / 2, 104, 0, 2 * math.pi)
c.set_line_width(17)
c.set_source_rgba(1, 1, 1, 1)
c.stroke()
save(picture(s).resize((S, S), Image.LANCZOS), "TutorialRing.png")
