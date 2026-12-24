"""Draws Assets/_Project/Art/Breakwater/CubeCracks.png: how the power cube (bonus box) cracks, for the shader Power Cube.
Left half = the simple crack every hit makes longer, right half = what comes on top when the box is almost broken; each a
square of 1.6 x 1.6 metres around the middle of the cube, seen by the camera. The picture holds distances to the edge of a line
(0.5 = edge, brighter = in the crack), so the lines are sharp at every size. The shader lets both halves grow out of their middle:
the places FROM must be the same in both files."""
import sys, numpy as np
from PIL import Image
SIDE, REACH, N = 1.6, .05, 256          # metres, metres, pixels
FROM = ((-.12, -.20), (.31, .25))

def ray(at, angle, step, bends, wide):
    """a line that zigzags away from a point and gets thinner; bends = degrees it turns before every step"""
    p, a, out = np.array(at, float), angle, []
    for i, b in enumerate(bends):
        a += b; q = p + np.array([np.cos(np.radians(a)), np.sin(np.radians(a))]) * step
        out.append((p, q, wide[i], wide[i + 1])); p = q
    return out

def cracks():
    a, b = FROM; thin = (.0145, .0115, .009, .007, .005)
    # the drawing the user picked: seven simple lines
    rng = np.random.default_rng(5); one = []
    for i in range(7):
        an = 360 * i / 7 + np.degrees(rng.uniform(-.3, .3)); turns = np.degrees(rng.uniform(-.7, .7, 4))
        one += ray(a, -an, .13, (0, -turns[0], -turns[1], -turns[2]), thin)
    two = []
    for angle, bends in ((28, (0, 14, -20, 12)), (84, (0, -16, 20)), (142, (0, 14, -22, 18, -10)), (206, (0, -14, 18)), (268, (0, 14, -20, 22, -12)), (322, (0, -12, 20, -14))):
        two += ray(b, angle, .13, bends, thin + (.005,))
    # the lines of the first crack go on, and small ones join them
    for i in range(7):
        p, q = one[4 * i + 3][:2]; d = q - p; two += ray(q, np.degrees(np.arctan2(d[1], d[0])), .13, (18 * (-1) ** i, -24 * (-1) ** i), (.007, .007, .005))
    for i, j, k, l in ((0, 1, 0, .6), (2, 3, .2, 0), (4, 5, 0, .5)):
        p = one[4 * i + 1]; q = one[4 * j + 1]; two.append((p[0] + (p[1] - p[0]) * k, q[0] + (q[1] - q[0]) * l, .006, .006))
    return one, two

def field(lines):
    k = (np.arange(N) + .5) / N * SIDE - SIDE / 2
    X, Y = np.meshgrid(k, k[::-1]); best = np.full((N, N), -9.)
    for p, q, w0, w1 in lines:
        d = q - p; t = np.clip(((X - p[0]) * d[0] + (Y - p[1]) * d[1]) / (d @ d), 0, 1)
        best = np.maximum(best, w0 + (w1 - w0) * t - np.hypot(X - p[0] - d[0] * t, Y - p[1] - d[1] * t))
    return np.clip(.5 + best / (2 * REACH), 0, 1)

if __name__ == '__main__':
    f = np.hstack([field(l) for l in cracks()])
    Image.fromarray((f * 255 + .5).astype(np.uint8)).save(sys.argv[1])
