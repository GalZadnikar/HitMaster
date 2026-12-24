"""Clouds for the living sky behind a legendary hero (shader HitMaster/UI Cosmic): two different ones, red and green, that repeat without a seam.
python3 Tools/draw_card_clouds.py   ->   Assets/_Project/Art/Breakwater/CardClouds.png"""
import os
import numpy as np
from PIL import Image
N = 256
def layer(cells, seed):
    g = np.random.default_rng(seed).random((cells, cells))
    t = np.arange(N) * cells / N
    i = t.astype(int); f = t - i; f = f * f * f * (f * (f * 6 - 15) + 10); j = (i + 1) % cells
    a = g[np.ix_(i, i)] * (1 - f)[None, :] + g[np.ix_(i, j)] * f[None, :]
    b = g[np.ix_(j, i)] * (1 - f)[None, :] + g[np.ix_(j, j)] * f[None, :]
    return a * (1 - f)[:, None] + b * f[:, None]
def clouds(seed):
    n = sum(layer(c, seed + c) * w for c, w in ((4, .48), (8, .27), (16, .16), (32, .09)))
    return (n - n.min()) / (n.max() - n.min())
r, g = clouds(3), clouds(70)
out = os.path.join(os.path.dirname(os.path.abspath(__file__)), "../Assets/_Project/Art/Breakwater/CardClouds.png")
Image.fromarray((np.dstack([r, g, (r + g) / 2]) * 255).round().astype(np.uint8)).save(out)
print("saved", os.path.normpath(out))
