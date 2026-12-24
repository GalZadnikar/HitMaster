"""Draws the calendar of the quest PLAY ON n DAYS, in the look of the icon pack: flat faces, a thick black outline that is heavier
at the foot. Needs pycairo or cairocffi.   python3 draw_calendar.py <output folder>"""
import sys
try:
    import cairo
except ImportError:
    import cairocffi as cairo

OUT = sys.argv[1] if len(sys.argv) > 1 else "."
SIZE = 256
rgb = lambda h: tuple(int(h[i:i + 2], 16) / 255 for i in (0, 2, 4))
INK = (0, 0, 0)


def box(c, x, y, w, h, r):
    """A path with round corners."""
    c.new_sub_path()
    c.arc(x + w - r, y + r, r, -1.5708, 0)
    c.arc(x + w - r, y + h - r, r, 0, 1.5708)
    c.arc(x + r, y + h - r, r, 1.5708, 3.1416)
    c.arc(x + r, y + r, r, 3.1416, 4.7124)
    c.close_path()


def fill(c, colour):
    c.set_source_rgb(*rgb(colour) if isinstance(colour, str) else colour)
    c.fill()


s = cairo.ImageSurface(cairo.FORMAT_ARGB32, SIZE, SIZE)
c = cairo.Context(s)
c.translate(128, 132)
c.rotate(-.09)
X, Y, W, H = -88, -78, 176, 172

# ---- the outline: everything once in black, a little larger, and once more a little lower
for down in (0, 5, 10):
    c.save()
    c.translate(0, down)
    c.set_source_rgb(*INK)
    c.set_line_width(15)
    c.set_line_join(cairo.LINE_JOIN_ROUND)
    box(c, X, Y, W, H, 22)
    c.stroke_preserve()
    c.fill()
    for x in (-46, 46):
        box(c, x - 11, Y - 26, 22, 50, 11)
        c.stroke_preserve()
        c.fill()
    c.restore()

# ---- the page, darker at its right edge and foot
box(c, X, Y, W, H, 22)
c.save()
c.clip()
c.rectangle(X, Y, W, H)
fill(c, "b3c8d6")
box(c, X, Y - 10, W - 14, H - 4, 20)
fill(c, "ffffff")
c.rectangle(X, Y, W, 54)
fill(c, "c0162f")
box(c, X, Y - 30, W - 14, 74, 12)
fill(c, "f5354a")
c.move_to(X, Y)
c.line_to(X + 74, Y)
c.line_to(X + 34, Y + 44)
c.line_to(X, Y + 44)
c.close_path()
fill(c, "ff6a72")
c.restore()

# ---- the days: some of them are done
done = {(0, 0), (1, 0), (2, 0), (3, 0), (0, 1), (1, 1)}
for row in range(3):
    for col in range(4):
        x, y = X + 17 + col * 37, Y + 68 + row * 31
        on = (col, row) in done
        box(c, x, y, 28, 22, 5)
        fill(c, "0a86e6" if on else "a9bfce")
        box(c, x, y, 28, 17, 5)
        fill(c, "19b4ff" if on else "c8d8e3")

# ---- two rings
for x in (-46, 46):
    box(c, x - 11, Y - 26, 22, 50, 11)
    fill(c, "8fa3b5")
    box(c, x - 11, Y - 26, 14, 46, 7)
    fill(c, "e8f1f7")
s.write_to_png(OUT + "/Calendar.png")
print("Calendar.png", SIZE)
