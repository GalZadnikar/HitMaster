# The white flag on the SURRENDER / LEAVE key of the match menu: giving up, at a glance.
#   python3 Tools/draw_white_flag.py
# Then (once) HitMaster > Build Match Controls and HitMaster > Art > Refresh the pictures of the Arena mode.
import math, os
from PIL import Image, ImageDraw
S = 4; N = 256 * S
INK = (18, 22, 60)

def blob(points, grow):
    """The shape, and the same shape so many pixels fatter (for the outline)."""
    m = Image.new('L', (N, N), 0); d = ImageDraw.Draw(m); d.polygon(points, fill=255)
    if grow > 0:
        d.line(points + points[:2], fill=255, width=int(grow * 2), joint='curve')
        for p in points: d.ellipse((p[0] - grow, p[1] - grow, p[0] + grow, p[1] + grow), fill=255)
    return m

def grade(top, low, y0, y1):
    g = Image.new('RGB', (1, N))
    for y in range(N):
        k = min(1, max(0, (y - y0) / max(1, y1 - y0))); g.putpixel((0, y), tuple(int(a + (b - a) * k) for a, b in zip(top, low)))
    return g.resize((N, N))

out = Image.new('RGBA', (N, N), (0, 0, 0, 0))
def put(img, mask): out.paste(img, (0, 0), mask)

# ---- the cloth: it waves, and hangs a little lower at its far end
x0, x1, top, high = 78 * S, 232 * S, 34 * S, 104 * S
def wave(x): k = (x - x0) / (x1 - x0); return math.sin(k * math.pi * 1.55 + 0.35) * 13 * S * (0.35 + 0.65 * k) + k * 12 * S
upper = [(x, top + wave(x)) for x in range(x0, x1 + 1, 4 * S)]
lower = [(x, top + high + wave(x) * 0.9 - (x - x0) / (x1 - x0) * 6 * S) for x in range(x1, x0 - 1, -4 * S)]
cloth = upper + lower
put(Image.new('RGB', (N, N), INK), blob(cloth, 11 * S))
put(grade((255, 255, 255), (206, 226, 255), top, top + high + 30 * S), blob(cloth, 0))
# the folds: a light shade in every valley of the wave
fold = Image.new('L', (N, N), 0); d = ImageDraw.Draw(fold)
for cx in (128 * S, 196 * S):
    d.polygon([(cx - 13 * S, top - 30 * S), (cx + 9 * S, top - 30 * S), (cx + 22 * S, top + high + 60 * S), (cx - 2 * S, top + high + 60 * S)], fill=34)
put(Image.new('RGB', (N, N), (120, 150, 215)), Image.composite(fold, Image.new('L', (N, N), 0), blob(cloth, 0)))

# ---- the pole, with a knob on top
pole = [(58 * S, 26 * S), (80 * S, 26 * S), (80 * S, 232 * S), (58 * S, 232 * S)]
put(Image.new('RGB', (N, N), INK), blob(pole, 10 * S))
put(grade((255, 226, 150), (214, 150, 74), 20 * S, 236 * S), blob(pole, 2 * S))
light = Image.new('L', (N, N), 0); ImageDraw.Draw(light).rectangle((60 * S, 30 * S, 66 * S, 228 * S), fill=120)
put(Image.new('RGB', (N, N), (255, 255, 255)), light)
knob = Image.new('L', (N, N), 0); ImageDraw.Draw(knob).ellipse((48 * S, 6 * S, 90 * S, 48 * S), fill=255)
ring = Image.new('L', (N, N), 0); ImageDraw.Draw(ring).ellipse((39 * S, -3 * S, 99 * S, 57 * S), fill=255)
put(Image.new('RGB', (N, N), INK), ring)
put(grade((255, 236, 160), (236, 170, 70), 6 * S, 48 * S), knob)

here = os.path.dirname(os.path.abspath(__file__))
out.resize((256, 256), Image.LANCZOS).save(os.path.join(here, '../Assets/_Project/Art/Breakwater/Controls/WhiteFlag.png'))
