#!/usr/bin/env python3
"""Packs the pictures made by HitMaster > Art > Photograph the opening scene (Temp/OpeningArt) for the opening screen.

Trims each layer, tints the beach for a sunset, puts the run frames of each hero on one sheet, draws the clouds,
and writes everything with a layout file to Assets/_Project/Art/Opening. Run it from anywhere, outside Play mode:
    python3 Tools/pack_opening_art.py
Needs Pillow and numpy.
"""
import json, os
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..")
RAW = os.path.join(ROOT, "Temp/OpeningArt")
OUT = os.path.join(ROOT, "Assets/_Project/Art/Opening")
FRAMES, COLUMNS = 20, 5
DETAIL = {"Chopper": .85}   # how sharp the sheets are; the hero in front gets more
ELSE = .75
CALM = .45                  # how much of the up and down of the run is taken out (0 = as in the match): four of them at once were too jumpy
W, H = 1560, 1920


def load(name):
    return Image.open(os.path.join(RAW, name + ".png")).convert("RGBA")


def clean(im):
    """The pictures were drawn on black: divide it back out of the soft edges."""
    a = np.asarray(im).astype(np.float32)
    alpha = np.maximum(a[..., 3:4], 1) / 255
    a[..., :3] = np.minimum(255, a[..., :3] / alpha)
    a[a[..., 3] < 2] = 0
    return Image.fromarray(a.astype(np.uint8))


def grade(im, tint, lift=0):
    a = np.asarray(im).astype(np.float32)
    a[..., :3] = np.clip(a[..., :3] * np.array(tint) + lift, 0, 255)
    return Image.fromarray(a.astype(np.uint8))


def calm(frames):
    """Lowers the frames in which the hero is high up; the one with the feet on the ground stays."""
    rows = np.arange(H)[:, None]
    middle = []
    for f in frames:
        solid = np.asarray(f)[..., 3] > 128
        middle.append(float((rows * solid).sum() / max(1, solid.sum())))
    low = max(middle)
    out = []
    for f, m in zip(frames, middle):
        moved = Image.new("RGBA", f.size)
        moved.paste(f, (0, int(round((low - m) * CALM))))
        out.append(moved)
    return out


def four(n):
    return (n + 3) // 4 * 4


def main():
    os.makedirs(OUT, exist_ok=True)
    layout = {"width": W, "height": H, "layers": [], "places": []}

    def add(name, box, columns=1, frames=1):
        layout["layers"].append(dict(name=name, x=(box[0] + box[2]) / 2 - W / 2, y=H - (box[1] + box[3]) / 2,
                                     w=box[2] - box[0], h=box[3] - box[1], columns=columns, frames=frames))

    beach = grade(clean(load("beach")), (1.07, .93, .87), 4)
    box = beach.getbbox()
    box = (0, box[1], W, H)
    part = beach.crop(box)
    # evening light: the sea and everything far away melts into the sky's pink
    a = np.asarray(part).astype(np.float32)
    rows = np.linspace(0, 1, a.shape[0])[:, None, None]
    haze = np.clip(1 - rows / .55, 0, 1) * .38
    a[..., :3] = a[..., :3] * (1 - haze) + np.array([236, 120, 128]) * haze
    part = Image.fromarray(a.astype(np.uint8)).resize((four(W * 3 // 4), four((box[3] - box[1]) * 3 // 4)), Image.LANCZOS)
    part.save(os.path.join(OUT, "Beach.png"))
    add("Beach", box)

    bomb = grade(clean(load("bomb")), (1.05, .97, .95))
    box = bomb.getbbox()
    bomb.crop(box).resize((four(box[2] - box[0]), four(box[3] - box[1]))).save(os.path.join(OUT, "Bomb.png"))
    add("Bomb", box)

    for name in ("Bombo", "Blaze", "Frost", "Chopper"):
        frames = [grade(clean(load("%s_%d" % (name, i))), (1.04, .98, .96)) for i in range(FRAMES)]
        if name != "Bombo":
            frames = calm(frames)
        boxes = [f.getbbox() for f in frames]
        box = (min(b[0] for b in boxes) - 4, min(b[1] for b in boxes) - 4, max(b[2] for b in boxes) + 4, max(b[3] for b in boxes) + 4)
        w, h = four(box[2] - box[0]), four(box[3] - box[1])
        box = (box[0], box[1], box[0] + w, box[1] + h)
        k = min(DETAIL.get(name, ELSE), 4096 / (w * COLUMNS))
        cw, ch = four(int(w * k) - 3), four(int(h * k) - 3)
        sheet = Image.new("RGBA", (cw * COLUMNS, ch * ((FRAMES + COLUMNS - 1) // COLUMNS)))
        for i, f in enumerate(frames):
            sheet.paste(f.crop(box).resize((cw, ch), Image.LANCZOS), (i % COLUMNS * cw, i // COLUMNS * ch))
        sheet.save(os.path.join(OUT, name + ".png"))
        add(name, box, COLUMNS, FRAMES)
        print(name, sheet.size)

    # soft cartoon clouds: circles on a flat base, lit from below by the low sun
    for index, blobs in enumerate(([(120, 150, 90), (230, 110, 105), (350, 140, 95), (450, 175, 62)], [(90, 120, 60), (170, 90, 78), (260, 118, 62)])):
        mask = Image.new("L", (560 * 2, 260 * 2))
        d = ImageDraw.Draw(mask)
        base = max(y for x, y, r in blobs) + 45
        for x, y, r in blobs:
            d.ellipse([(x - r) * 2, (y - r) * 2, (x + r) * 2, (y + r) * 2], fill=255)
        d.rectangle([0, base * 2, 1120, 520], fill=0)
        left, right = min(x - r for x, y, r in blobs) + 22, max(x + r for x, y, r in blobs) - 22
        d.rounded_rectangle([left * 2, (base - 46) * 2, right * 2, base * 2], 46, fill=255)
        mask = mask.resize((560, 260), Image.LANCZOS)
        ramp = np.linspace(0, 1, 260)[:, None, None]
        color = np.array([255, 226, 214]) * (1 - ramp) + np.array([255, 150, 132]) * ramp
        cloud = np.dstack([np.broadcast_to(color, (260, 560, 3)), np.asarray(mask)[..., None]]).astype(np.uint8)
        cloud = Image.fromarray(cloud)
        b = cloud.getbbox()
        cloud = cloud.crop(b).resize((four(b[2] - b[0]), four(b[3] - b[1])))
        cloud.save(os.path.join(OUT, "Cloud%d.png" % index))

    for line in open(os.path.join(RAW, "places.txt")):
        if line.strip():
            name, x, y = line.split()
            layout["places"].append(dict(name=name, x=float(x) - W / 2, y=float(y)))
    json.dump(layout, open(os.path.join(OUT, "layout.json"), "w"), indent=1)


if __name__ == "__main__":
    main()
