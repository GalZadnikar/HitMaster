# The token of the Arena mode: a six-sided coin with a star, unlike the round coins and the gems of the menu.
#   python3 Tools/draw_arena_token.py
import math, os
from PIL import Image, ImageDraw, ImageFilter
S = 4; N = 256 * S
def hexagon(r, cx=N / 2, cy=N / 2): return [(cx + r * math.sin(math.radians(60 * k)), cy - r * math.cos(math.radians(60 * k))) for k in range(6)]
def rounded(r, soft, dy=0):
    m = Image.new('L', (N, N), 0); d = ImageDraw.Draw(m); pts = hexagon(r - soft, cy=N / 2 + dy)
    d.polygon(pts, fill=255); d.line(pts + pts[:2], fill=255, width=int(soft * 2), joint='curve')
    for p in pts: d.ellipse((p[0] - soft, p[1] - soft, p[0] + soft, p[1] + soft), fill=255)
    return m
def grade(top, low):
    g = Image.new('RGB', (1, N))
    for y in range(N): k = y / N; g.putpixel((0, y), tuple(int(a + (b - a) * k) for a, b in zip(top, low)))
    return g.resize((N, N))
out = Image.new('RGBA', (N, N), (0, 0, 0, 0))
def put(img, mask): out.paste(img, (0, 0), mask)
put(Image.new('RGB', (N, N), (18, 12, 52)), rounded(122 * S, 20 * S))              # outline
put(grade((60, 30, 140), (44, 20, 110)), rounded(113 * S, 18 * S, 4 * S))           # thickness
put(grade((120, 246, 255), (92, 88, 246)), rounded(111 * S, 18 * S, -6 * S))        # rim
put(grade((62, 44, 170), (104, 56, 214)), rounded(88 * S, 14 * S, -6 * S))          # field
star = []
for k in range(10):
    r = (58 if k % 2 == 0 else 29) * S; a = math.radians(36 * k); star.append((N / 2 + r * math.sin(a), N / 2 - 4 * S - r * math.cos(a)))
m = Image.new('L', (N, N), 0); d = ImageDraw.Draw(m); d.polygon(star, fill=255); d.line(star + star[:2], fill=255, width=16 * S, joint='curve')
for p in star: d.ellipse((p[0] - 8 * S, p[1] - 8 * S, p[0] + 8 * S, p[1] + 8 * S), fill=255)
shade = Image.new('L', (N, N), 0); shade.paste(m, (0, 8 * S))
put(Image.new('RGB', (N, N), (34, 18, 104)), shade)
put(grade((255, 255, 255), (178, 238, 255)), m)
# a light over the upper left edge
light = Image.new('L', (N, N), 0); d = ImageDraw.Draw(light); d.polygon([(0, 0), (N * .62, 0), (N * .30, N), (0, N)], fill=70)
rim = Image.composite(light, Image.new('L', (N, N), 0), rounded(111 * S, 18 * S, -6 * S)); inner = rounded(88 * S, 14 * S, -6 * S)
rim.paste(0, (0, 0), inner)
put(Image.new('RGB', (N, N), (255, 255, 255)), rim)
out.resize((256, 256), Image.LANCZOS).save(os.path.join(os.path.dirname(os.path.abspath(__file__)), '../Assets/_Project/Art/Breakwater/ArenaToken.png'))
