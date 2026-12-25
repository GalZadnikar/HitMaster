"""The icon of the HEROES key on the home screen: Chopper's card in front of a golden and a violet one. Drawn flat like the icon set, with its
thick dark line that is heavier below; the cards have the cut corners and the rarity colours of the game's cards (CardShape, CardInk).

    python3 Tools/draw_heroes_icon.py   ->   Assets/_Project/Art/Breakwater/LeagueUI/HeroesIcon.png          needs: pip install cairocffi opencv-python numpy
"""
import math
import os
import cairocffi as cairo
import cv2
import numpy as np

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "../Assets/_Project/Art/Breakwater/LeagueUI/HeroesIcon.png")
WIDE, HIGH = 216, 162       # the picture in points: its size on the key (ProKeys.HeroesKey makes it 8% larger)
PIXELS = (512, 384)
R = 6                       # pixels per point while drawing

INK = "0c0a20"
# light along the top, frame, its lower end, the lip below it
GREEN, GOLD, VIOLET = ("8dfbd0", "38eba1", "17b57c", "0d6b54"), ("fff0a0", "ffc229", "f58a12", "b83d0d"), ("f0b4ff", "d159ff", "9126e0", "5c1a9e")
CUT, LINE, LOW, FRAME, LIP, PAD = 18, 5.5, 5, 7.5, 4, 40        # the card: cut corner, dark line, how much heavier below, frame, lip; empty edge around it
ROUND = [5, 13, 5, 5, 13, 5]


def rgb(h, a=1.0):
    return tuple(int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)) + (a,)


def fade(y0, y1, *stops, x1=0):
    g = cairo.LinearGradient(0, y0, x1, y1)
    for at, colour in stops:
        g.add_color_stop_rgba(at, *(rgb(colour) if isinstance(colour, str) else colour))
    return g


def soft(c, points, radius):
    """a shape with a curve at every corner"""
    n = len(points)
    for i in range(n):
        a, p, b = (np.array(points[k % n], float) for k in (i - 1, i, i + 1))
        r = radius[i] if isinstance(radius, list) else radius
        u, v = a - p, b - p
        lu, lv = np.hypot(*u), np.hypot(*v)
        d = min(r, lu / 2, lv / 2)
        s, e = p + u / lu * d, p + v / lv * d
        (c.line_to if i else c.move_to)(*s)
        c.curve_to(*(s + (p - s) * .55), *(e + (p - e) * .55), *e)
    c.close_path()


def outline(c, w, h, wider=0, round_=1.0):
    """the card: cut at the top left and at the bottom right"""
    g, q = wider, wider * .414
    soft(c, [(CUT - q, -g), (w + g, -g), (w + g, h - CUT + q), (w - CUT + q, h + g), (-g, h + g), (-g, CUT - q)],
         [r + g * .7 if g > 0 else r * round_ for r in ROUND])


def colour(c, h, a=1.0):
    c.set_source_rgba(*rgb(h, a))


def canvas(w, h, painter):
    s = cairo.ImageSurface(cairo.FORMAT_ARGB32, round((w + 2 * PAD) * R), round((h + 2 * PAD) * R))
    c = cairo.Context(s)
    c.scale(R, R)
    c.translate(PAD, PAD)
    painter(c)
    s.flush()
    return np.frombuffer(s.get_data(), np.uint8).reshape(s.get_height(), s.get_width(), 4).astype("float32") / 255


def body(c, w, h, ink):
    """dark line, lip and frame of a card"""
    light, frame, _, lip = ink
    for d in np.linspace(0, LOW, 7):
        c.save(); c.translate(0, d); outline(c, w, h, LINE); colour(c, INK); c.fill(); c.restore()
    outline(c, w, h); colour(c, lip); c.fill()
    c.save(); outline(c, w, h); c.clip(); c.translate(0, -LIP); outline(c, w, h)
    c.set_source(fade(0, h, (0, light), (.5, frame), (1, frame))); c.fill(); c.restore()


def shine(c, w, h):
    """light along the upper edge"""
    c.save(); outline(c, w, h); c.clip(); outline(c, w, h, -1.2)
    c.set_line_width(2.4); c.set_source(fade(0, h, (0, (1, 1, 1, .85)), (.35, (1, 1, 1, .18)), (.7, (1, 1, 1, 0)))); c.stroke(); c.restore()


def plain(ink, w=94, h=122):
    """a card without a picture: glossy, darker in its lower half"""
    def paint(c):
        body(c, w, h, ink)
        outline(c, w, h - LIP, -FRAME, .72); c.set_source(fade(FRAME, h - FRAME, (0, ink[1]), (1, ink[2]))); c.fill()
        c.save(); outline(c, w, h - LIP, -FRAME, .72); c.clip()
        c.move_to(-9, h * .66); c.line_to(w + 9, h * .40); c.line_to(w + 9, h + 9); c.line_to(-9, h + 9); c.close_path(); colour(c, ink[2], .75); c.fill()
        c.move_to(w * .02, h); c.line_to(w * .52, -4); c.line_to(w * .74, -4); c.line_to(w * .24, h); c.close_path(); c.set_source_rgba(1, 1, 1, .13); c.fill()
        c.restore()
        shine(c, w, h)
    return canvas(w, h, paint), (w, h)


def inked(c, path, fill, line, shade=None):
    """a shape with the dark line; shade = a second, darker tone inside it"""
    c.set_line_join(cairo.LINE_JOIN_ROUND)
    c.new_path(); path(c); colour(c, INK); c.set_line_width(2 * line); c.stroke_preserve(); colour(c, fill); c.fill()
    if shade:
        c.save(); c.new_path(); path(c); c.clip(); c.new_path(); shade[0](c); colour(c, shade[1]); c.fill(); c.restore()


def ball(x, y, r):
    def path(c):
        c.new_sub_path(); c.arc(x, y, r, 0, 2 * math.pi); c.close_path()
    return path


def chopper(c, line):
    """0,0 is the middle of his face, his head is about 56 wide"""
    for s in (-1, 1):
        inked(c, ball(s * 28, -17, 15.5), "3f9dff", line, (ball(s * 28 + 5, -12, 17), "2b7fee"))
        c.new_path(); ball(s * 28, -17, 8.2)(c); colour(c, "0b2f6b"); c.fill()

    def figure(c):
        c.move_to(-26, -10); c.curve_to(-25, -43, 25, -43, 26, -10); c.line_to(28, 10); c.curve_to(32, 30, 48, 34, 56, 52)
        c.line_to(60, 110); c.line_to(-60, 110); c.line_to(-56, 52); c.curve_to(-48, 34, -32, 30, -28, 10); c.close_path()

    def dark(c):
        c.move_to(13, -44); c.curve_to(20, -20, 15, 8, 22, 30); c.curve_to(30, 50, 34, 80, 34, 120); c.line_to(80, 120); c.line_to(80, -44); c.close_path()
    inked(c, figure, "ff78e4", line, (dark, "f252c8"))
    for s in (-1, 1):       # hearts for eyes
        c.save(); c.translate(s * 13.4, -9.5); c.scale(1.16, 1.16); c.new_path(); c.move_to(0, 9); c.curve_to(-14, -1, -8.5, -11, 0, -4.8)
        c.curve_to(8.5, -11, 14, -1, 0, 9); c.close_path(); c.restore(); colour(c, "cf0f94"); c.fill()
    c.new_path(); c.move_to(-20, 16); c.curve_to(-11, 26, 11, 26, 20, 16)
    c.set_line_cap(cairo.LINE_CAP_ROUND); c.set_line_width(5.2); colour(c, INK); c.stroke()
    for s in (-1, 1):       # tusks
        c.new_path(); soft(c, [(s * 18.8, 18.4), (s * 15.4, 5.0), (s * 9.8, 21.4)], [1, 2, 1]); c.set_line_width(3.0); colour(c, INK); c.stroke_preserve(); colour(c, "ffffff"); c.fill()

    def bow(c):
        soft(c, [(-4, 40), (-31, 30), (-34, 54), (-4, 48)], [2, 5, 5, 2]); soft(c, [(4, 40), (31, 30), (34, 54), (4, 48)], [2, 5, 5, 2])
    inked(c, bow, "f3202c", line * .8, (lambda c: c.rectangle(-60, 45, 120, 30), "b90e20"))
    inked(c, ball(0, 43, 9.5), "ff5a50", line * .8)


def hero(ink, w=98, h=126, zoom=1.12, above=9, window=("ffcf5a", "f58a12"), free=53):
    """a card with Chopper, who looks out over its upper edge; above 'free' he may also cover the frame at the sides"""
    y = 39.5 * zoom - above

    def paint(c):
        body(c, w, h, ink); shine(c, w, h)
        outline(c, w, h - LIP, -FRAME, .72); colour(c, INK); c.set_line_width(3.2); c.stroke_preserve()
        c.set_source(fade(0, h - FRAME, (0, window[0]), (1, window[1]))); c.fill()
        c.save(); outline(c, w, h - LIP, -FRAME, .72); c.clip()
        for i in range(12):     # light behind him
            t = (i + .5) / 12 * 2 * math.pi
            c.new_path(); c.move_to(w / 2, 40)
            for a in (t - .12, t + .12): c.line_to(w / 2 + 200 * math.cos(a), 40 + 200 * math.sin(a))
            c.close_path(); c.set_source_rgba(1, 1, 1, .20); c.fill()
        c.restore()
        for lower in (False, True):
            c.save(); c.rectangle(-99, free if lower else -PAD, w + 198, h if lower else PAD + free); c.clip()
            if lower: outline(c, w, h - LIP, -FRAME - .5, .72); c.clip()
            c.translate(w / 2, y); c.scale(zoom, zoom); chopper(c, 4.8 / zoom); c.restore()
    return canvas(w, h, paint), (w, h)


def put(on, card, x, y, turn=0.0, size=1.0, side=-3):
    """lays a card on the others, its middle at x, y; it throws a shadow on them"""
    picture, (w, h) = card
    t = math.radians(-turn); c, s = math.cos(t) * size, math.sin(t) * size
    mx, my = (PAD + w / 2) * R, (PAD + h / 2) * R
    move = np.float32([[c, -s, x * R - c * mx + s * my], [s, c, y * R - s * mx - c * my]])
    f = np.clip(cv2.warpAffine(picture, move, on.shape[1::-1], flags=cv2.INTER_LINEAR), 0, 1)
    if on.any():
        d = cv2.GaussianBlur(cv2.resize(f[..., 3], None, fx=.25, fy=.25, interpolation=cv2.INTER_AREA), (0, 0), 5 * R * .25)
        d = np.roll(np.roll(cv2.resize(d, on.shape[1::-1], interpolation=cv2.INTER_LINEAR), 4 * R, 0), side * R, 1)
        on[..., :3] *= (1 - np.clip(d * 1.25, 0, 1) * .42)[..., None]
    return f + on * (1 - f[..., 3:])


if __name__ == "__main__":
    all_ = np.zeros((HIGH * R, WIDE * R, 4), "float32")
    x, y = WIDE / 2, HIGH / 2 - 4
    all_ = put(all_, plain(GOLD), x - 42, y + 5, 14, .94)
    all_ = put(all_, plain(VIOLET), x + 42, y + 5, -14, .94)
    all_ = put(all_, hero(GREEN), x, y, side=0)
    out = np.clip(cv2.resize(all_, PIXELS, interpolation=cv2.INTER_AREA), 0, 1)
    a = out[..., 3:]
    out[..., :3] = np.where(a > 0, out[..., :3] / np.maximum(a, 1e-4), np.array(rgb(INK)[2::-1]))
    cv2.imwrite(OUT, (np.clip(out, 0, 1) * 255).round().astype("uint8"))
