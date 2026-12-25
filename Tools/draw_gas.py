"""The clouds of the Arena's poison gas (shader HitMaster/Poison Gas). One picture that repeats without a seam:
red = how high a puff stands (the edge of the gas eats into the low ones first), green = the light on the puffs, blue = large slow clouds without a shape of their own.

    python3 Tools/draw_gas.py   ->   Assets/_Project/Art/Breakwater/GasPuffs.png          needs: pip install opencv-python numpy
"""
import os
import cv2
import numpy as np

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "../Assets/_Project/Art/Breakwater/GasPuffs.png")
N = 512
rng = np.random.default_rng(11)
Y, X = np.mgrid[0:N, 0:N].astype("float32")


def spread(count, least):
    """Points that keep a distance from each other, also across the edge of the picture."""
    points = []
    for _ in range(90000):
        c = rng.random(2) * N
        if all(np.hypot(*(np.abs(c - q) - N * (np.abs(c - q) > N / 2))) > least for q in points):
            points.append(c)
        if len(points) >= count:
            break
    return points


def balls(points, radii, lift, h):
    for (cx, cy), r, l in zip(points, radii, lift):
        dx, dy = np.abs(X - cx), np.abs(Y - cy)
        dx, dy = np.minimum(dx, N - dx), np.minimum(dy, N - dy)
        q = np.clip(1 - (dx * dx + dy * dy) / (r * r), 0, 1)
        h = np.maximum(h, np.where(q > 0, np.sqrt(q) * r * .62 + l, 0))
    return h


def blur(a, s):
    p = int(s * 4) + 8
    return cv2.GaussianBlur(np.pad(a, p, "wrap"), (0, 0), s)[p:-p, p:-p]


def full(a):
    return (a - a.min()) / (a.max() - a.min())


big, mid = spread(13, 112), spread(34, 62)
h = balls(big, rng.uniform(96, 132, len(big)), rng.uniform(4, 26, len(big)), np.zeros((N, N), "float32"))
h = balls(mid, rng.uniform(40, 62, len(mid)), rng.uniform(34, 62, len(mid)), h)
soft = blur(h, 3.2)
gx = (np.roll(soft, -1, 1) - np.roll(soft, 1, 1)) / 2
gy = (np.roll(soft, -1, 0) - np.roll(soft, 1, 0)) / 2
nz = 1 / np.sqrt(gx * gx + gy * gy + 1)
light = full(blur(np.clip(gx * nz * .36 + gy * nz * .50 + nz * .78, 0, 1), 2.0))
height = full(soft)

clouds = np.zeros((N, N), "float32")
for cells, s, weight in ((4, 60, 1.), (8, 30, .6), (16, 14, .35)):
    clouds += full(blur(rng.random((N, N)).astype("float32"), s)) * weight
clouds = full(clouds)

# OpenCV keeps the channels as blue, green, red
cv2.imwrite(OUT, (np.dstack([clouds, light, height]) * 255).round().astype("uint8"))
print("saved", os.path.normpath(OUT))
