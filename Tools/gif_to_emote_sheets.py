#!/usr/bin/env python3
"""
Turns the emoji GIFs into sprite sheets Unity can play (Unity itself only shows a GIF's first frame).

    python3 Tools/gif_to_emote_sheets.py            (needs Pillow:  pip install pillow)

Reads   Assets/_Project/EmojiGiff/*.gif
Writes  Assets/_Project/Art/Emotes/<id>.png   one sheet per GIF: 8 columns of 128 px cells, 15 frames a second
        Assets/_Project/Art/Emotes/emotes.json  frame counts, read by  HitMaster > Import Emote Sheets
NAMES below gives each GIF its emote id; a GIF that is not listed gets an id made from its file name.
Keep the order of NAMES (it is the order phones send each other) and add new GIFs at the end.
"""
import glob, json, os, re
from PIL import Image, ImageSequence

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(ROOT, "Assets", "_Project", "EmojiGiff")
DST = os.path.join(ROOT, "Assets", "_Project", "Art", "Emotes")
CELL, MARGIN, COLUMNS, FPS, MAX_FRAMES = 128, 2, 8, 15, 56

NAMES = [  # (gif file, emote id, label shown when there is no picture)
    ("512 (5).gif", "laugh", "HAHA"),
    ("512 (12).gif", "clown", "CLOWN"),
    ("512 (8).gif", "scream", "AAAH!"),
    ("512 (10).gif", "puke", "YUCK"),
    ("512.gif", "shh", "SHH"),
    ("512 (1).gif", "yawn", "ZZZ"),
    ("512 (11).gif", "poop", "OOPS"),
    ("512 (9).gif", "freeze", "BRRR"),
    ("512 (6).gif", "clouds", "..."),
    ("512 (13).gif", "moon", "HMM"),
]


def frames_of(path):
    """Every frame fully drawn, with how long it stays (seconds)."""
    im = Image.open(path)
    out = []
    for frame in ImageSequence.Iterator(im):
        out.append((frame.convert("RGBA"), max(frame.info.get("duration", 100), 20) / 1000.0))
    return out


def convert(path, emote_id):
    src = frames_of(path)
    total = sum(d for _, d in src)
    count = max(1, min(MAX_FRAMES, round(total * FPS)))
    step = total / count
    picked, t_end, i = [], 0.0, 0
    ends = []
    for _, d in src:
        t_end += d
        ends.append(t_end)
    for k in range(count):
        t = k * step
        while i < len(src) - 1 and ends[i] <= t:
            i += 1
        picked.append(src[i][0])
    rows = (count + COLUMNS - 1) // COLUMNS
    sheet = Image.new("RGBA", (COLUMNS * CELL, rows * CELL), (0, 0, 0, 0))
    inner = CELL - MARGIN * 2
    for k, frame in enumerate(picked):
        # scaled with premultiplied alpha, so the transparent pixels' colour doesn't bleed into the edge
        small = frame.convert("RGBa").resize((inner, inner), Image.LANCZOS).convert("RGBA")
        sheet.paste(small, ((k % COLUMNS) * CELL + MARGIN, (k // COLUMNS) * CELL + MARGIN))
    sheet.save(os.path.join(DST, emote_id + ".png"), optimize=True)
    return {"frames": count, "fps": round(count / total, 2)}


def main():
    os.makedirs(DST, exist_ok=True)
    listed = {name for name, _, _ in NAMES}
    entries = list(NAMES)
    for path in sorted(glob.glob(os.path.join(SRC, "*.gif"))):
        name = os.path.basename(path)
        if name not in listed:
            emote_id = re.sub(r"[^a-z0-9]+", "_", os.path.splitext(name)[0].lower()).strip("_")
            entries.append((name, "gif_" + emote_id, emote_id.upper()))
    emotes = []
    for name, emote_id, label in entries:
        path = os.path.join(SRC, name)
        if not os.path.exists(path):
            print("missing:", name)
            continue
        info = convert(path, emote_id)
        emotes.append({"id": emote_id, "label": label, "sheet": emote_id + ".png", "frames": info["frames"],
                       "fps": info["fps"], "columns": COLUMNS, "cell": CELL})
        print(emote_id, info)
    with open(os.path.join(DST, "emotes.json"), "w") as f:
        json.dump({"emotes": emotes}, f, indent=2)


if __name__ == "__main__":
    main()
