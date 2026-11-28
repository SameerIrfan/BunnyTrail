"""
Bunny Trail — "Paper & Felt Garden" art toolkit.

Every sprite in the game is drawn with these helpers so the style stays consistent:
  * shapes are hand-cut: slightly wobbly outlines, rounded corners
  * every piece is a paper layer with a tiny drop shadow onto the layer below
  * a cream "cut edge" border surrounds each finished sprite (like a cut-out sticker)
  * a soft offset shadow falls down-right
  * a subtle paper-fibre grain is printed over the colours
  * stitched dashed lines (felt craft) are used as accents
"""
import math
import random

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

SS = 4  # supersampling factor

# ---------------------------------------------------------------- palette
CREAM = (255, 247, 228)
INK = (43, 59, 45)
INK_SOFT = (83, 88, 65)
WHITE = (255, 255, 255)

GRASS_L = (205, 222, 158)
GRASS_D = (181, 205, 136)
GRASS_BASE = (85, 126, 91)
MOSS_L = (160, 201, 171)
MOSS_D = (137, 181, 155)
MOSS_BASE = (49, 105, 94)

WOOD = (194, 124, 74)
WOOD_D = (135, 79, 51)
WOOD_L = (234, 179, 112)
ROCK = (163, 160, 172)
ROCK_D = (105, 100, 125)
ROCK_L = (201, 193, 207)
WATER = (103, 181, 187)
WATER_L = (186, 228, 219)
WATER_D = (57, 145, 156)
CARROT = (242, 130, 61)
CARROT_D = (181, 76, 31)
LEAF = (103, 161, 94)
LEAF_D = (64, 119, 73)
PINK = (241, 164, 168)
PINK_D = (201, 107, 120)
FUR = (255, 248, 232)
FUR_D = (225, 203, 177)
THORN = (94, 145, 105)
THORN_D = (49, 91, 69)
BERRY = (214, 70, 86)
ACORN_CAP = (146, 96, 58)
ACORN_NUT = (220, 154, 84)
GLOW = (255, 212, 84)
SKY_T = (150, 210, 238)
SKY_B = (214, 238, 246)

UI_GREEN = (44, 103, 72)
UI_ORANGE = (248, 188, 118)
UI_BLUE = (153, 202, 207)
UI_PINK = (246, 173, 164)
UI_PURPLE = (206, 184, 222)
UI_YELLOW = (247, 209, 115)
UI_CREAM = (255, 246, 220)
UI_GRAY = (199, 193, 177)
UI_RED = (216, 105, 89)


def rgba(c, a=255):
    if len(c) == 4:
        return tuple(int(v) for v in c)
    return (int(c[0]), int(c[1]), int(c[2]), int(a))


def mix(a, b, t):
    return tuple(int(a[i] + (b[i] - a[i]) * t) for i in range(3))


def darker(c, k=0.82):
    return tuple(int(v * k) for v in c[:3])


def lighter(c, k=0.35):
    return mix(c, (255, 255, 255), k)


_rng = random.Random(20261124)


def seed(s):
    _rng.seed(s)


def rnd(a, b):
    return _rng.uniform(a, b)


# ---------------------------------------------------------------- shape generators (pixel coords, y down)

def wobble_fn(amount):
    p = [rnd(0, 6.28) for _ in range(4)]
    f = [rnd(2.5, 3.5), rnd(4.5, 6.5), rnd(7, 9), rnd(11, 13)]
    w = [1.0, 0.55, 0.3, 0.15]

    def fn(t):
        return amount * sum(w[i] * math.sin(f[i] * t + p[i]) for i in range(4)) / 2.0
    return fn


def blob(cx, cy, rx, ry, wob=0.025, n=120, rot=0.0):
    fn = wobble_fn(wob)
    pts = []
    cr, sr = math.cos(rot), math.sin(rot)
    for i in range(n):
        t = 2 * math.pi * i / n
        k = 1 + fn(t)
        x, y = rx * k * math.cos(t), ry * k * math.sin(t)
        pts.append((cx + x * cr - y * sr, cy + x * sr + y * cr))
    return pts


def rrect(x0, y0, x1, y1, r, wob=0.0, n=14):
    r = min(r, (x1 - x0) / 2, (y1 - y0) / 2)
    pts = []
    corners = [(x1 - r, y0 + r, -90), (x1 - r, y1 - r, 0), (x0 + r, y1 - r, 90), (x0 + r, y0 + r, 180)]
    for cx, cy, a0 in corners:
        for i in range(n + 1):
            a = math.radians(a0 + 90 * i / n)
            pts.append((cx + r * math.cos(a), cy + r * math.sin(a)))
    if wob > 0:
        pts = wobble_pts(pts, wob)
    return pts


def wobble_pts(pts, amp):
    """Offset points along a slow random signal (hand-cut look)."""
    fn = wobble_fn(1.0)
    cx = sum(p[0] for p in pts) / len(pts)
    cy = sum(p[1] for p in pts) / len(pts)
    out = []
    n = len(pts)
    for i, (x, y) in enumerate(pts):
        t = 2 * math.pi * i / n
        dx, dy = x - cx, y - cy
        d = math.hypot(dx, dy) or 1
        k = amp * fn(t)
        out.append((x + dx / d * k, y + dy / d * k))
    return out


def poly_offset(pts, dx, dy):
    return [(x + dx, y + dy) for x, y in pts]


def rotate_pts(pts, cx, cy, ang):
    c, s = math.cos(ang), math.sin(ang)
    return [(cx + (x - cx) * c - (y - cy) * s, cy + (x - cx) * s + (y - cy) * c) for x, y in pts]


def star_pts(cx, cy, r_out, r_in, n=5, rot=-math.pi / 2):
    pts = []
    for i in range(n * 2):
        r = r_out if i % 2 == 0 else r_in
        a = rot + math.pi * i / n
        pts.append((cx + r * math.cos(a), cy + r * math.sin(a)))
    return pts


def round_star(cx, cy, r_out, r_in, n=5, rot=-math.pi / 2, steps=8):
    """Soft rounded star (chubby, friendly)."""
    pts = []
    for i in range(n * 2 * steps):
        a = rot + 2 * math.pi * i / (n * 2 * steps)
        phase = (a - rot) * n / (2 * math.pi)
        t = 0.5 + 0.5 * math.cos(phase * 2 * math.pi)
        t = t ** 1.4
        r = r_in + (r_out - r_in) * t
        pts.append((cx + r * math.cos(a), cy + r * math.sin(a)))
    return pts


# ---------------------------------------------------------------- canvas

class Canvas:
    def __init__(self, w, h):
        self.w, self.h = w, h
        self.im = Image.new('RGBA', (w * SS, h * SS), (0, 0, 0, 0))
        self.d = ImageDraw.Draw(self.im, 'RGBA')

    def _p(self, pts):
        return [(x * SS, y * SS) for x, y in pts]

    def poly(self, pts, fill):
        self.d.polygon(self._p(pts), fill=rgba(fill))

    def piece(self, pts, fill, lift=2.5, shade=60):
        """A paper layer: small soft-edged shadow beneath, then the piece."""
        if lift > 0:
            self.d.polygon(self._p(poly_offset(pts, lift * 0.5, lift)), fill=(40, 24, 12, shade))
        self.poly(pts, fill)

    def ellipse(self, cx, cy, rx, ry, fill, lift=0, wob=0.02, rot=0.0):
        pts = blob(cx, cy, rx, ry, wob=wob, rot=rot)
        if lift:
            self.piece(pts, fill, lift)
        else:
            self.poly(pts, fill)
        return pts

    def circle(self, cx, cy, r, fill):
        self.d.ellipse([(cx - r) * SS, (cy - r) * SS, (cx + r) * SS, (cy + r) * SS], fill=rgba(fill))

    def line(self, pts, fill, w, caps=True):
        self.d.line(self._p(pts), fill=rgba(fill), width=max(1, int(w * SS)), joint='curve')
        if caps:
            for x, y in (pts[0], pts[-1]):
                self.circle(x, y, w / 2, fill)

    def stitch(self, pts, fill=CREAM, w=2.4, dash=7, gap=6, closed=False):
        """Felt-craft running stitch along a path."""
        path = list(pts) + ([pts[0]] if closed else [])
        segs = []
        for i in range(len(path) - 1):
            segs.append((path[i], path[i + 1]))
        pos = 0.0
        on = True
        left = dash
        for (x0, y0), (x1, y1) in segs:
            L = math.hypot(x1 - x0, y1 - y0)
            t = 0.0
            while t < L:
                step = min(left, L - t)
                if on:
                    a = t / L if L else 0
                    b = (t + step) / L if L else 0
                    self.line([(x0 + (x1 - x0) * a, y0 + (y1 - y0) * a), (x0 + (x1 - x0) * b, y0 + (y1 - y0) * b)], fill, w)
                t += step
                left -= step
                if left <= 1e-6:
                    on = not on
                    left = dash if on else gap
            pos += L

    def arc(self, cx, cy, r, a0, a1, fill, w, n=30):
        pts = [(cx + r * math.cos(math.radians(a0 + (a1 - a0) * i / n)),
                cy + r * math.sin(math.radians(a0 + (a1 - a0) * i / n))) for i in range(n + 1)]
        self.line(pts, fill, w)

    def paste(self, other_im, x, y):
        """Paste another supersampled canvas image at pixel x,y (top-left)."""
        self.im.alpha_composite(other_im, (int(x * SS), int(y * SS)))

    # ------------------------------------------------------------ finishing
    def finish(self, edge=4.0, shadow=True, grain=True, shadow_off=(4, 6), shadow_blur=4.0, shadow_alpha=0.30,
               edge_color=CREAM):
        im = self.im.resize((self.w, self.h), Image.LANCZOS)
        if grain:
            im = apply_grain(im)
        if edge > 0:
            im = add_edge(im, edge, edge_color)
        if shadow:
            im = add_shadow(im, shadow_off, shadow_blur, shadow_alpha)
        return im


def apply_grain(im, strength=3.3):
    a = np.asarray(im).astype(np.float32)
    h, w = a.shape[:2]
    rs = np.random.RandomState(_rng.randint(0, 10 ** 6))
    fine = rs.normal(0, strength, (h, w)).astype(np.float32)
    fib = rs.normal(0, 1.0, (max(1, h // 6), max(1, w // 6))).astype(np.float32)
    fib_im = Image.fromarray(((fib - fib.min()) / (np.ptp(fib) + 1e-6) * 255).astype(np.uint8)).resize((w, h), Image.BICUBIC)
    fib = (np.asarray(fib_im).astype(np.float32) / 255.0 - 0.5) * strength * 1.2
    n = fine + fib
    a[..., :3] = np.clip(a[..., :3] + n[..., None], 0, 255)
    return Image.fromarray(a.astype(np.uint8), 'RGBA')


def add_edge(im, e, color):
    alpha = im.getchannel('A')
    k = int(round(e)) * 2 + 1
    grown = alpha.filter(ImageFilter.MaxFilter(k)).filter(ImageFilter.GaussianBlur(0.7))
    edge = Image.new('RGBA', im.size, rgba(color))
    edge.putalpha(grown)
    edge.alpha_composite(im)
    return edge


def add_shadow(im, off, blur, alpha):
    a = im.getchannel('A')
    sh = Image.new('RGBA', im.size, (52, 34, 22, 0))
    sa = a.point(lambda v: int(v * alpha))
    sa = sa.filter(ImageFilter.GaussianBlur(blur))
    shifted = Image.new('L', im.size, 0)
    shifted.paste(sa, (int(off[0]), int(off[1])))
    sh.putalpha(shifted)
    sh.alpha_composite(im)
    return sh


def save(im, path):
    import os
    os.makedirs(os.path.dirname(path), exist_ok=True)
    im.save(path, optimize=True)
