"""Draws the KAZONK! logo (Assets/_Project/Art/Breakwater/Title.png): slanted Anton letters, KA white and ZONK! yellow,
orange depth, navy ring and blue edge. Same picture size (1200 x 410) as the old HIT MASTER logo, so nothing in Unity moves.
Needs: pip install fonttools, rsvg-convert, and the Anton font (OFL, npm @fontsource/anton).
Usage: python3 draw_logo.py anton.woff out_name   ->  out_name.svg + out_name.png"""
import math, subprocess, sys
from fontTools.ttLib import TTFont
from fontTools.pens.svgPathPen import SVGPathPen
from fontTools.pens.boundsPen import BoundsPen
from fontTools.pens.transformPen import TransformPen

W, H = 1200, 410
NAVY, BLUE, ORANGE, WHITE, YELLOW = '#0f1633', '#16568a', '#e97724', '#ffffff', '#ffd935'
CAP, WIDE, SKEW, TURN = 212, 1.31, -8, -3.4
#          letter size  lift tilt gap after, colour
LETTERS = [('K', 1.00, 0, -3, 7, WHITE), ('A', .96, -3, 2, 13, WHITE), ('Z', 1.08, 3, -2, 12, YELLOW), ('O', 1.02, 0, 2, 13, YELLOW),
           ('N', 1.02, 1, -2, 13, YELLOW), ('K', 1.06, 3, 2, 15, YELLOW), ('!', 1.17, 8, 5, 0, YELLOW)]

def draw(font_file, out):
    font = TTFont(font_file); glyphs = font.getGlyphSet(); names = font.getBestCmap()
    def bounds(c):
        pen = BoundsPen(glyphs); glyphs[names[ord(c)]].draw(pen); return pen.bounds
    top = bounds('K')[3]; x = 0; shapes = []
    for c, size, lift, tilt, gap, colour in LETTERS:
        x0, _, x1, _ = bounds(c); s = CAP / top * size; w = (x1 - x0) * s * WIDE
        a = math.radians(tilt); ca, sa = math.cos(a), math.sin(a)
        t = (s * WIDE * ca, s * WIDE * sa, s * sa, -s * ca); mx, my = (x0 + x1) / 2, top / 2
        pen = SVGPathPen(glyphs)
        glyphs[names[ord(c)]].draw(TransformPen(pen, (*t, x + w / 2 - t[0] * mx - t[2] * my, -CAP / 2 - lift - t[1] * mx - t[3] * my)))
        shapes.append((pen.getCommands(), colour)); x += w + gap
    word = ' '.join(d for d, _ in shapes)
    def layer(path, colour, stroke, start, end, steps):
        return ''.join(f'<path d="{path}" transform="translate({start[0] + (end[0] - start[0]) * i / steps:.2f} {start[1] + (end[1] - start[1]) * i / steps:.2f})" '
                       f'fill="{colour}" stroke="{colour}" stroke-width="{stroke}" stroke-linejoin="round"/>' for i in range(steps + 1))
    art = layer(word, NAVY, 50, (0, 0), (-6, 36), 12)       # the dark shape around everything
    art += layer(word, BLUE, 28, (-3, 16), (-6, 33), 8)     # blue edge under the letters
    art += layer(word, NAVY, 30, (0, 0), (-3, 15), 6)       # dark ring, also fills the holes
    # closes the slivers between the letters, from the middle of the first K to the stem of the !
    art += f'<path d="M{CAP * .3:.0f} {-CAP * .12:.0f}H{x - CAP * .2:.0f}V{-CAP * .5:.0f}L{x - CAP * .2:.0f} {-CAP * .985:.0f}H{CAP * .3:.0f}Z" fill="{NAVY}"/>'
    for d, colour in shapes:
        art += layer(d, NAVY, 7, (0, 0), (-4, 15), 6) + layer(d, ORANGE, 0, (0, 0), (-4, 15), 10) + f'<path d="{d}" fill="{colour}"/>'
    move = f'translate({W / 2} {H / 2}) rotate({TURN}) skewX({SKEW}) translate({-x / 2 + 2:.1f} {CAP / 2 - 8:.1f})'
    open(out + '.svg', 'w').write(f'<svg xmlns="http://www.w3.org/2000/svg" width="{W}" height="{H}" viewBox="0 0 {W} {H}"><g transform="{move}">{art}</g></svg>')
    subprocess.run(['rsvg-convert', out + '.svg', '-o', out + '.png'], check=True)

draw(sys.argv[1], sys.argv[2])
