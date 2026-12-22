"""Draws the pointing glove of the tutorial (white, ink outline, blue cuff) -> Assets/_Project/Art/Breakwater/TutorialHand.png"""
from PIL import Image, ImageDraw, ImageFilter
import os

S = 4                      # drawn four times as big, then made smaller
W = H = 256
INK, WHITE, SHADE = (20, 18, 48, 255), (255, 255, 255, 255), (201, 214, 240, 255)
BLUE, DEEP = (52, 118, 255, 255), (31, 78, 196, 255)


def layer():
    return Image.new("RGBA", (W * S, H * S), (0, 0, 0, 0))


def part(boxes, color):
    im = layer()
    d = ImageDraw.Draw(im)
    for x0, y0, x1, y1, r in boxes:
        d.rounded_rectangle([x0 * S, y0 * S, x1 * S, y1 * S], r * S, fill=color)
    return im


def inked(im, width):
    """The shape with a dark line around it."""
    a = im.split()[3].filter(ImageFilter.MaxFilter(3))
    for _ in range(width * S // 4):
        a = a.filter(ImageFilter.MaxFilter(9))
    back = Image.new("RGBA", im.size, INK)
    back.putalpha(a)
    return Image.alpha_composite(back, im)


out = layer()
# cuff, then the fist with three folded fingers, the thumb, and the finger that points
cuff = Image.alpha_composite(part([(84, 200, 194, 240, 14)], BLUE), part([(84, 222, 194, 240, 9)], DEEP))
out = Image.alpha_composite(out, inked(cuff, 8))
fist = Image.alpha_composite(part([(76, 112, 202, 212, 40)], WHITE), part([(92, 184, 196, 210, 13)], SHADE))
out = Image.alpha_composite(out, inked(fist, 8))
for x in (164, 130):
    out = Image.alpha_composite(out, inked(part([(x, 100, x + 38, 158, 18)], WHITE), 6))
out = Image.alpha_composite(out, inked(part([(48, 128, 92, 186, 20)], WHITE), 6))
out = Image.alpha_composite(out, inked(Image.alpha_composite(part([(82, 16, 128, 160, 23)], WHITE), part([(116, 40, 126, 140, 5)], SHADE)), 7))
# no line between the finger and the palm
out = Image.alpha_composite(out, part([(84, 138, 126, 178, 16)], WHITE))
out = out.resize((W, H), Image.LANCZOS)
path = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Assets", "_Project", "Art", "Breakwater", "TutorialHand.png")
out.save(path)
print("saved", os.path.normpath(path))
