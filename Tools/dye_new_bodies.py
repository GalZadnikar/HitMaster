"""Bodies of the second pack of heroes (and of their skins) in colours of their own.

The Party Monster atlas has one tile per body: one flat colour, white claws and dark feet. This paints the tiles of the
bodies they wear in new colours and leaves everything else as it is, so they look exactly like the first heroes do.
Run it in the project folder, then HitMaster > Build New Heroes and HitMaster > Skins > Build hero skins.
"""
from PIL import Image
import numpy as np

SOURCE = 'Assets/PartyMonsterRumblePBR/Texture/DefaultPBR/DefaultPBR01_Albedo.png'
FOLDER = 'Assets/_Project/Art/Breakwater/'
# the game shows them about half brighter than they are here
PICTURES = {  # tile (column, row from the top): the colour it has, the colour it gets
    'Bodies2': {
        (1, 2): ((230, 125, 14), (141, 90, 51)),     # MainBody06, Quill
        (0, 2): ((86, 40, 182), (63, 86, 189)),      # MainBody05, Rollo
        (1, 3): ((224, 84, 175), (244, 189, 8)),     # MainBody02, Buzzy
        (2, 3): ((52, 134, 224), (31, 185, 214)),    # MainBody03, Volt
    },
    'Bodies3': {
        (1, 2): ((230, 125, 14), (0, 158, 138)),     # MainBody06, Quill's skin Urchin
        (2, 3): ((52, 134, 224), (232, 168, 120)),   # MainBody03, Volt's skin Nikola
    },
}

source = np.asarray(Image.open(SOURCE).convert('RGB')).astype(np.int32)
size = source.shape[0]
step = size // 4
for name, tiles in PICTURES.items():
    im = source.copy()
    for (cx, cy), (was, new) in tiles.items():
        # the colours run a little over the edges of a tile, so look a bit further; the neighbours have other colours
        pad = 48
        x0, x1 = max(0, cx * step - pad), min(size, (cx + 1) * step + pad)
        y0, y1 = max(0, cy * step - pad), min(size, (cy + 1) * step + pad)
        part = im[y0:y1, x0:x1]
        was, new = np.array(was), np.array(new)
        bright = part.max(axis=2)
        # same hue as the body, any brightness: the body itself and its dark feet
        shade = bright / was.max()
        off = np.abs(part - was[None, None] * shade[..., None]).max(axis=2)
        mask = (off < 34) & (bright > 24) & (part.max(axis=2) - part.min(axis=2) > 18)
        part[mask] = np.clip(new[None] * shade[mask][:, None], 0, 255)
        print(name, (cx, cy), int(mask.sum()))
    Image.fromarray(im.astype(np.uint8)).resize((1024, 1024), Image.BOX).save(FOLDER + name + '.png')
    print('saved', FOLDER + name + '.png')
