"""Board sprites: tiles, terrain, obstacles, carrot, indicators, particles. PPU 192 (1 cell = 192 px)."""
import math
import os
import sys
from zlib import crc32

from PIL import Image, ImageDraw

sys.path.insert(0, os.path.dirname(__file__))
from papercraft import *  # noqa

ROOT = os.path.join(os.path.dirname(__file__), '..', 'BunnyTrail', 'Assets', '_Project', 'Resources', 'Art', 'Board')
CELL = 192
OBJ = 240  # object canvas (cell + padding for edge & shadow)
C0 = OBJ / 2


def out(im, name):
    save(im, os.path.join(ROOT, name + '.png'))


# ================================================================ tiles

def grass_tile(name, light, dark, flowers, variant, forest=False):
    seed(crc32(name.encode()) + variant)
    c = Canvas(CELL, CELL)
    base = light if variant % 2 == 0 else dark
    c.poly([(0, 0), (CELL, 0), (CELL, CELL), (0, CELL)], base)
    # grass blades / moss specks
    for _ in range(6 if not forest else 5):
        x, y = rnd(18, CELL - 18), rnd(22, CELL - 14)
        col = darker(base, 0.86)
        if forest:
            c.ellipse(x, y, rnd(5, 9), rnd(3, 6), col, wob=0.1)
        else:
            c.line([(x, y), (x - rnd(2, 5), y - rnd(9, 14))], col, 2.6)
            c.line([(x + 5, y), (x + 6, y - rnd(8, 12))], col, 2.6)
    # tiny flowers (sparse)
    if flowers and variant in (1, 2):
        for _ in range(1 if variant == 1 else 2):
            x, y = rnd(30, CELL - 30), rnd(30, CELL - 30)
            petal = [WHITE, (255, 226, 120), PINK][int(rnd(0, 2.99))]
            for k in range(5):
                a = k * 2 * math.pi / 5
                c.circle(x + 6 * math.cos(a), y + 6 * math.sin(a), 4.6, petal)
            c.circle(x, y, 3.4, (250, 190, 70))
    # subtle cell rim (paper seam)
    c.line([(1, 1), (CELL - 1, 1), (CELL - 1, CELL - 1), (1, CELL - 1), (1, 1)], (255, 255, 255, 34), 2.0, caps=False)
    return c.finish(edge=0, shadow=False)


def board_base(name, color, stitch_col):
    seed(7)
    S = 320
    c = Canvas(S, S)
    pts = rrect(14, 12, S - 14, S - 18, 60, wob=1.2)
    c.poly(poly_offset(pts, 0, 3), darker(color, 0.77))
    c.poly(pts, color)
    c.line(rrect(25, 23, S - 25, S - 27, 50) + [(S - 75, 23)], lighter(color, 0.26), 3, caps=False)
    c.stitch(rrect(35, 33, S - 35, S - 37, 40), stitch_col, w=2.4, dash=8, gap=11, closed=True)
    return c.finish(edge=5, shadow=True, shadow_off=(4, 7), shadow_blur=6, shadow_alpha=0.31)


def water_tile():
    seed(31)
    c = Canvas(CELL, CELL)
    c.poly([(0, 0), (CELL, 0), (CELL, CELL), (0, CELL)], WATER)
    c.poly([(0, 0), (CELL, 0), (CELL, 26), (0, 30)], WATER_D)  # far bank shadow
    for i in range(3):
        y = 62 + i * 46
        x0 = rnd(18, 50)
        c.arc(x0 + 20, y, 16, 200, 340, WATER_L, 4)
        c.arc(x0 + 92, y + 10, 14, 200, 340, WATER_L, 4)
    c.line([(1, 1), (CELL - 1, 1), (CELL - 1, CELL - 1), (1, CELL - 1), (1, 1)], (255, 255, 255, 30), 2.0, caps=False)
    return c.finish(edge=0, shadow=False)


def bridge():
    seed(41)
    c = Canvas(OBJ, OBJ)
    for i in range(4):
        y0 = 34 + i * 43
        pts = rrect(30, y0, OBJ - 30, y0 + 38, 12, wob=0.8)
        c.piece(pts, WOOD if i % 2 == 0 else WOOD_L, lift=2)
        c.line([(46, y0 + 19), (OBJ - 46, y0 + 19 + rnd(-2, 2))], darker(WOOD, 0.8), 2)
    for x in (52, OBJ - 52):
        c.line([(x, 26), (x, OBJ - 26)], (232, 214, 170), 6)
        c.stitch([(x, 26), (x, OBJ - 26)], INK_SOFT, w=2, dash=6, gap=6)
    return c.finish(edge=3, shadow_off=(2, 4), shadow_blur=3)


# ================================================================ walls / decor

def deco_bush(flower_col):
    c = Canvas(OBJ, 270)
    cx, base = 120, 225
    c.ellipse(cx, base - 4, 92, 22, (60, 40, 20, 50), wob=0.05)
    c.ellipse(cx, base - 62, 92, 74, LEAF_D, lift=3)
    c.ellipse(cx - 40, base - 98, 50, 46, LEAF, lift=3)
    c.ellipse(cx + 34, base - 108, 56, 52, mix(LEAF, GRASS_L, 0.3), lift=3)
    c.ellipse(cx - 2, base - 150, 46, 40, lighter(LEAF, 0.2), lift=3)
    for _ in range(6):
        x, y = cx + rnd(-70, 70), base - rnd(60, 160)
        for k in range(5):
            a = k * 2 * math.pi / 5
            c.circle(x + 6 * math.cos(a), y + 6 * math.sin(a), 5, flower_col)
        c.circle(x, y, 3.5, (250, 200, 80))
    c.stitch([(cx - 60, base - 70), (cx - 20, base - 90), (cx + 30, base - 80), (cx + 70, base - 100)], lighter(LEAF, 0.5), w=2.2)
    return c.finish(edge=4)


def deco_tree():
    c = Canvas(OBJ, 300)
    cx, base = 120, 262
    c.ellipse(cx, base - 2, 70, 18, (60, 40, 20, 50), wob=0.05)
    trunk = [(cx - 16, base), (cx - 12, base - 80), (cx + 12, base - 80), (cx + 18, base)]
    c.piece(trunk, WOOD_D)
    c.ellipse(cx, base - 132, 96, 82, LEAF_D, lift=3)
    c.ellipse(cx - 6, base - 168, 78, 66, LEAF, lift=3)
    c.ellipse(cx + 4, base - 204, 54, 46, lighter(LEAF, 0.22), lift=3)
    for _ in range(5):
        c.circle(cx + rnd(-70, 70), base - rnd(110, 200), 7, (236, 92, 92))
    c.stitch([(cx - 50, base - 150), (cx, base - 172), (cx + 50, base - 150)], lighter(LEAF, 0.55), w=2.2)
    return c.finish(edge=4)


def deco_stump():
    c = Canvas(OBJ, OBJ)
    cx, cy = 120, 140
    c.ellipse(cx, cy + 50, 80, 20, (60, 40, 20, 50), wob=0.05)
    body = rrect(cx - 66, cy - 40, cx + 66, cy + 56, 30, wob=1.0)
    c.piece(body, WOOD_D)
    c.ellipse(cx, cy - 40, 66, 34, WOOD_L, lift=2)
    for r in (46, 30, 14):
        c.ellipse(cx, cy - 40, r, r * 0.5, darker(WOOD_L, 0.9) if r != 30 else WOOD_L, wob=0.04)
    c.ellipse(cx - 40, cy + 30, 26, 14, MOSS_L, lift=2)
    c.ellipse(cx + 48, cy + 10, 18, 10, MOSS_L, lift=2)
    return c.finish(edge=4)


def deco_pine():
    c = Canvas(OBJ, 320)
    cx, base = 120, 290
    c.ellipse(cx, base - 2, 66, 16, (30, 30, 20, 60), wob=0.05)
    c.piece([(cx - 12, base), (cx - 10, base - 40), (cx + 10, base - 40), (cx + 12, base)], WOOD_D)
    cols = [darker(MOSS_BASE, 0.95), MOSS_BASE, mix(MOSS_BASE, MOSS_L, 0.35)]
    for i, (w, y) in enumerate([(96, base - 36), (78, base - 104), (58, base - 166)]):
        tri = [(cx - w, y), (cx, y - 110), (cx + w, y)]
        tri = wobble_pts(rrect_tri(tri), 1.5)
        c.piece(tri, cols[i], lift=3)
        c.stitch([(cx - w * 0.7, y - 14), (cx + w * 0.7, y - 14)], lighter(MOSS_L, 0.4), w=2.0)
    return c.finish(edge=4)


def rrect_tri(tri):
    pts = []
    for i in range(3):
        a, b = tri[i], tri[(i + 1) % 3]
        for k in range(12):
            t = k / 12
            pts.append((a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t))
    return pts


def deco_mushroom():
    c = Canvas(OBJ, 280)
    cx, base = 120, 250
    c.ellipse(cx, base - 2, 66, 16, (30, 30, 20, 60), wob=0.05)
    stem = rrect(cx - 30, base - 110, cx + 30, base, 22, wob=0.8)
    c.piece(stem, CREAM)
    cap = [(x, min(y, base - 96)) for x, y in blob(cx, base - 110, 96, 80)]
    c.piece(cap, (226, 84, 92), lift=4)
    for (dx, dy, r) in [(-46, -140, 14), (8, -168, 18), (52, -130, 12), (-10, -122, 9), (30, -112, 8)]:
        c.ellipse(cx + dx, base + dy, r, r * 0.86, CREAM, wob=0.08)
    c.line([(cx - 12, base - 70), (cx - 12, base - 30)], darker(CREAM, 0.9), 3)
    return c.finish(edge=4)


def deco_fern():
    c = Canvas(OBJ, OBJ)
    cx, base = 120, 200
    c.ellipse(cx, base, 80, 18, (30, 30, 20, 60), wob=0.05)
    for ang in (-60, -30, 0, 30, 60):
        a = math.radians(ang - 90)
        tip = (cx + 100 * math.cos(a), base + 100 * math.sin(a))
        c.line([(cx, base), tip], MOSS_BASE, 5)
        for k in range(1, 7):
            t = k / 7
            px, py = cx + (tip[0] - cx) * t, base + (tip[1] - base) * t
            for s in (-1, 1):
                b = a + s * 1.0
                c.line([(px, py), (px + 22 * (1 - t * 0.6) * math.cos(b), py + 22 * (1 - t * 0.6) * math.sin(b))], mix(MOSS_BASE, MOSS_L, 0.4), 6)
    return c.finish(edge=4)


# ================================================================ mechanisms

def plate(pressed):
    seed(51)
    c = Canvas(OBJ, OBJ)
    ry = 56 if pressed else 64
    c.ellipse(C0, C0 + 8, 78, ry, ROCK_D, lift=3 if not pressed else 1)
    c.ellipse(C0, C0 + (2 if pressed else -4), 70, ry - 10, darker(ROCK_L, 0.9) if pressed else ROCK_L, lift=2)
    c.stitch(blob(C0, C0 + (2 if pressed else -4), 54, ry - 24, wob=0.0, n=40), ROCK_D if pressed else ROCK, w=2.6, dash=6, gap=6, closed=True)
    return c.finish(edge=3, shadow_off=(2, 4) if pressed else (4, 6))


def plate_emblem():
    c = Canvas(96, 96)
    for k in range(5):
        a = k * 2 * math.pi / 5 - math.pi / 2
        c.ellipse(48 + 17 * math.cos(a), 48 + 17 * math.sin(a), 14, 14, WHITE, wob=0.05)
    c.circle(48, 48, 10, (255, 236, 200))
    return c.finish(edge=0, shadow=False, grain=False)


def gate_wood(open_):
    seed(61)
    c = Canvas(OBJ, 260)
    left, right, base = 30, OBJ - 30, 220
    if not open_:
        for y in (base - 120, base - 64):
            c.piece(rrect(left + 10, y, right - 10, y + 34, 10, wob=0.6), WOOD, lift=3)
            c.line([(left + 28, y + 17), (right - 28, y + 17)], darker(WOOD, 0.85), 2)
        c.piece([(left + 22, base - 76), (left + 38, base - 92), (right - 22, base - 126), (right - 38, base - 110)], WOOD_L, lift=2)
    else:
        c.piece(rrect(left + 16, base - 22, right - 16, base + 2, 8, wob=0.5), darker(WOOD, 0.9), lift=1)
    for x in (left, right):
        post = rrect(x - 18, base - 170, x + 18, base + 10, 12, wob=0.6)
        c.piece(post, WOOD_D, lift=3)
        c.ellipse(x, base - 170, 18, 9, WOOD_L, wob=0.03)
    return c.finish(edge=4)


def gate_tag():
    c = Canvas(84, 84)
    c.circle(42, 42, 30, WHITE)
    c.stitch(blob(42, 42, 21, 21, wob=0, n=30), (225, 225, 225), w=2.4, dash=5, gap=5, closed=True)
    return c.finish(edge=3, shadow=True, grain=False, shadow_off=(2, 3), shadow_blur=2)


def gate_thorn(open_):
    seed(71)
    c = Canvas(OBJ, 260)
    base = 214
    if not open_:
        for i, (dx, dy, r) in enumerate([(-58, -40, 48), (54, -44, 50), (0, -70, 56), (-30, -110, 40), (34, -112, 42)]):
            pts = round_star(C0 + dx, base + dy, r, r * 0.78, n=9, rot=i)
            c.piece(pts, [darker(THORN_D, 0.9), THORN_D, (96, 86, 118), darker(THORN_D, 0.8), (112, 98, 132)][i], lift=3)
        for _ in range(14):
            x, y = C0 + rnd(-80, 80), base - rnd(30, 140)
            a = rnd(0, 6.28)
            c.poly([(x, y), (x + 14 * math.cos(a) - 4 * math.sin(a), y + 14 * math.sin(a) + 4 * math.cos(a)),
                    (x + 4 * math.sin(a), y - 4 * math.cos(a))], CREAM)
        for _ in range(5):
            c.circle(C0 + rnd(-70, 70), base - rnd(40, 130), 8, BERRY)
    else:
        for dx in (-60, -20, 24, 64):
            x = C0 + dx
            c.line([(x, base), (x - 6, base - 26), (x + 4, base - 36)], THORN_D, 6)
            c.ellipse(x + 8, base - 30, 9, 5, THORN, wob=0.05)
    return c.finish(edge=4)


# ================================================================ obstacles

def log(length, vertical):
    seed(81 + length)
    w = CELL * length + 48
    c = Canvas(w, OBJ)
    x0, x1 = 34, w - 34
    y0, y1 = C0 - 70, C0 + 70
    body = rrect(x0, y0, x1, y1, 58, wob=1.0)
    c.piece(body, WOOD, lift=4)
    c.poly(rrect(x0 + 10, y0 + 10, x1 - 40, y0 + 36, 14), WOOD_L)  # top highlight
    for k in range(int(length * 3)):
        x = x0 + 40 + k * (x1 - x0 - 120) / max(1, length * 3 - 1)
        c.line([(x, y0 + 46 + rnd(-6, 6)), (x + rnd(14, 30), y0 + 46 + rnd(-4, 8))], WOOD_D, 3.2)
        c.line([(x + 12, y1 - 26 + rnd(-6, 4)), (x + rnd(30, 50), y1 - 26)], WOOD_D, 3.2)
    for _ in range(length):
        kx = rnd(x0 + 70, x1 - 110)
        c.ellipse(kx, C0 + rnd(-10, 14), 12, 8, WOOD_D, wob=0.1)
        c.ellipse(kx, C0 + rnd(-10, 14) - 1, 5, 3, darker(WOOD_D, 0.8), wob=0.1)
    # cut face (right end)
    c.ellipse(x1 - 30, C0, 36, 68, WOOD_L, lift=2, wob=0.02)
    c.ellipse(x1 - 30, C0, 23, 42, darker(WOOD_L, 0.92), wob=0.03)
    c.ellipse(x1 - 30, C0, 11, 20, WOOD_L, wob=0.03)
    c.arc(x1 - 30, C0 - 3, 13, 235, 345, WOOD_D, 2.4)
    c.stitch([(x0 + 40, y0 + 22), (x1 - 80, y0 + 22)], CREAM, w=2.4)
    if vertical:
        c.im = c.im.rotate(90, expand=True)
        c.w, c.h = c.h, c.w
    return c.finish(edge=4)


def crate():
    seed(91)
    c = Canvas(OBJ, OBJ)
    s0, s1 = 40, OBJ - 40
    c.piece(rrect(s0, s0, s1, s1, 18, wob=0.8), WOOD_D, lift=4)
    c.poly(rrect(s0 + 18, s0 + 18, s1 - 18, s1 - 18, 8, wob=0.5), WOOD)
    for k in range(1, 3):
        y = s0 + 18 + k * (s1 - s0 - 36) / 3
        c.line([(s0 + 20, y), (s1 - 20, y)], darker(WOOD, 0.82), 3)
    c.piece([(s0 + 18, s1 - 40), (s0 + 40, s1 - 18), (s1 - 18, s0 + 40), (s1 - 40, s0 + 18)], WOOD_L, lift=2)
    for x, y in [(s0 + 10, s0 + 10), (s1 - 10, s0 + 10), (s0 + 10, s1 - 10), (s1 - 10, s1 - 10)]:
        c.circle(x, y, 5, INK_SOFT)
        c.circle(x - 1.5, y - 1.5, 2, (200, 180, 160))
    c.poly(rrect(s0 + 6, s0 + 4, s1 - 6, s0 + 14, 5), lighter(WOOD_D, 0.3))
    c.stitch(rrect(s0 + 8, s0 + 8, s1 - 8, s1 - 8, 10), (240, 214, 170), w=2.2, dash=6, gap=6, closed=True)
    return c.finish(edge=4)


def rock(carve=None, cracked=False):
    seed(101 if not cracked else 111)
    c = Canvas(OBJ, OBJ)
    col, col_d, col_l = (ROCK, ROCK_D, ROCK_L) if not cracked else ((190, 172, 150), (150, 132, 112), (214, 198, 178))
    c.ellipse(C0, C0 + 10, 84, 70, col_d, lift=4, wob=0.06)
    c.ellipse(C0 - 4, C0 - 2, 74, 60, col, wob=0.06)
    c.ellipse(C0 - 16, C0 - 22, 44, 28, col_l, wob=0.08)
    for _ in range(6):
        c.circle(C0 + rnd(-50, 50), C0 + rnd(-30, 40), rnd(2, 4), col_d)
    if cracked:
        c.line([(C0 - 40, C0 - 30), (C0 - 14, C0 - 6), (C0 - 22, C0 + 14), (C0 + 6, C0 + 36)], INK_SOFT, 3.6)
        c.line([(C0 - 14, C0 - 6), (C0 + 20, C0 - 18), (C0 + 44, C0 - 4)], INK_SOFT, 3.2)
        c.line([(C0 - 22, C0 + 14), (C0 - 50, C0 + 22)], INK_SOFT, 2.8)
    if carve:
        col_c = (255, 245, 208)

        def arrow(ax, ay, dx, dy):
            L = 30
            tx, ty = ax + dx * L, ay + dy * L
            c.line([(ax, ay), (tx, ty)], col_c, 8)
            px, py = -dy, dx
            c.poly([(tx + dx * 18, ty + dy * 18), (tx + px * 14, ty + py * 14), (tx - px * 14, ty - py * 14)], col_c)

        if carve in ('h', 'p'):
            arrow(C0 - 4, C0 + 4, 1, 0)
            arrow(C0 - 4, C0 + 4, -1, 0)
        if carve in ('v', 'p'):
            arrow(C0 - 4, C0 + 4, 0, 1)
            arrow(C0 - 4, C0 + 4, 0, -1)
        c.circle(C0 - 4, C0 + 4, 9, col_c)
    return c.finish(edge=4)


def thorn_bush():
    seed(121)
    c = Canvas(OBJ, OBJ)
    c.piece(round_star(C0, C0 + 8, 92, 72, n=11), THORN_D, lift=4)
    c.poly(round_star(C0 - 4, C0, 76, 60, n=9, rot=0.3), THORN)
    c.poly(round_star(C0 - 12, C0 - 14, 46, 36, n=7, rot=0.7), lighter(THORN, 0.18))
    for _ in range(16):
        a = rnd(0, 6.28)
        r = rnd(50, 86)
        x, y = C0 + r * math.cos(a), C0 + 4 + r * math.sin(a)
        b = a + rnd(-0.4, 0.4)
        c.poly([(x, y), (x + 18 * math.cos(b) - 5 * math.sin(b), y + 18 * math.sin(b) + 5 * math.cos(b)),
                (x + 5 * math.sin(b), y - 5 * math.cos(b))], CREAM)
    for _ in range(7):
        x, y = C0 + rnd(-55, 55), C0 + rnd(-45, 50)
        c.circle(x, y, 9, BERRY)
        c.circle(x - 3, y - 3, 3, (255, 190, 190))
    return c.finish(edge=4)


def acorn(lit):
    seed(131)
    c = Canvas(OBJ, OBJ)
    nut = [(x, y) for x, y in blob(C0, C0 + 22, 56, 64, wob=0.02)]
    nut = [(x, y + max(0, (y - (C0 + 22))) * 0.25) for x, y in nut]
    c.piece(nut, ACORN_NUT, lift=4)
    c.ellipse(C0 - 18, C0 + 16, 14, 26, lighter(ACORN_NUT, 0.3), wob=0.05)
    cap = blob(C0, C0 - 24, 72, 40, wob=0.03)
    c.piece(cap, ACORN_CAP, lift=3)
    for k in range(-3, 4):
        c.line([(C0 + k * 18 - 10, C0 - 48), (C0 + k * 18 + 10, C0 - 4)], darker(ACORN_CAP, 0.8), 3)
        c.line([(C0 + k * 18 + 10, C0 - 48), (C0 + k * 18 - 10, C0 - 4)], darker(ACORN_CAP, 0.8), 3)
    c.stitch([(C0 - 64, C0 - 18), (C0 + 64, C0 - 18)], lighter(ACORN_CAP, 0.45), w=2.4)
    # fuse
    c.line([(C0 + 6, C0 - 60), (C0 + 16, C0 - 84), (C0 + 34, C0 - 96)], (90, 64, 44), 7)
    gr = 18 if lit else 11
    c.circle(C0 + 36, C0 - 98, gr + 6, (255, 220, 120, 110))
    c.circle(C0 + 36, C0 - 98, gr, GLOW)
    c.circle(C0 + 36, C0 - 98, gr * 0.45, (255, 250, 220))
    # rosy cheek dot for friendliness
    c.circle(C0 + 24, C0 + 30, 7, (240, 150, 120, 140))
    return c.finish(edge=4)


def carrot(bitten):
    seed(141)
    c = Canvas(OBJ, OBJ)
    # soil mound
    c.ellipse(C0, C0 + 58, 80, 28, (150, 106, 72), lift=2, wob=0.06)
    body = [(C0 - 40, C0 - 20), (C0 + 40, C0 - 20), (C0 + 6, C0 + 74), (C0 - 6, C0 + 74)]
    body = wobble_pts(rrect_quad(body), 1.2)
    c.piece(body, CARROT, lift=4)
    c.poly(wobble_pts(rrect_quad([(C0 - 30, C0 - 14), (C0 - 12, C0 - 14), (C0 - 6, C0 + 60), (C0 - 10, C0 + 60)]), 0.5), lighter(CARROT, 0.25))
    for y in (C0 + 6, C0 + 28, C0 + 48):
        w = 30 - (y - C0) * 0.36
        c.line([(C0 - w * 0.2, y), (C0 + w, y - 4)], CARROT_D, 3)
    for ang, length, col in [(-120, 70, LEAF_D), (-90, 84, LEAF), (-60, 70, LEAF_D), (-100, 60, lighter(LEAF, 0.2))]:
        a = math.radians(ang)
        tip = (C0 + length * math.cos(a), C0 - 20 + length * math.sin(a))
        mid = ((C0 + tip[0]) / 2, (C0 - 20 + tip[1]) / 2)
        c.piece(blob(mid[0], mid[1], length / 2, 14, wob=0.06, rot=a), col, lift=2)
    if bitten:
        er = ImageDraw.Draw(c.im)
        for (dx, dy, r) in [(30, -6, 16), (38, 14, 14), (-34, -8, 13)]:
            x, y = (C0 + dx) * SS, (C0 + dy) * SS
            er.ellipse([x - r * SS, y - r * SS, x + r * SS, y + r * SS], fill=(0, 0, 0, 0))
    return c.finish(edge=4)


def rrect_quad(q):
    pts = []
    for i in range(4):
        a, b = q[i], q[(i + 1) % 4]
        for k in range(10):
            t = k / 10
            pts.append((a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t))
    return pts


# ================================================================ indicators & fx

def arrow_ind(direction):
    c = Canvas(160, 160)
    cx, cy = 80, 80
    pts = [(cx - 40, cy - 18), (cx + 6, cy - 18), (cx + 6, cy - 40), (cx + 48, cy), (cx + 6, cy + 40), (cx + 6, cy + 18), (cx - 40, cy + 18)]
    pts = wobble_pts(rrect_poly(pts), 0.6)
    c.piece(pts, UI_YELLOW, lift=2)
    c.stitch([(cx - 30, cy), (cx + 10, cy)], (255, 248, 220), w=2.6, dash=6, gap=5)
    ang = {'right': 0, 'up': 90, 'left': 180, 'down': 270}[direction]
    c.im = c.im.rotate(ang)
    return c.finish(edge=4, shadow_off=(2, 4), shadow_blur=2)


def rrect_poly(pts, n=6):
    out_ = []
    for i in range(len(pts)):
        a, b = pts[i], pts[(i + 1) % len(pts)]
        for k in range(n):
            t = k / n
            out_.append((a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t))
    return out_


def select_ring():
    c = Canvas(OBJ, OBJ)
    c.stitch(blob(C0, C0, 100, 100, wob=0, n=80), (255, 250, 210), w=7, dash=16, gap=11, closed=True)
    return c.finish(edge=0, shadow=False, grain=False)


def ignite_button():
    c = Canvas(140, 140)
    c.ellipse(70, 70, 50, 50, UI_ORANGE, lift=3, wob=0.03)
    flame = blob(70, 78, 20, 28, wob=0.04)
    flame = [(x, y - max(0, (78 - y)) * 0.6) for x, y in flame]
    c.poly(flame, (255, 236, 140))
    c.poly([(x, y) for x, y in blob(70, 86, 10, 13, wob=0.04)], (255, 255, 230))
    c.stitch(blob(70, 70, 40, 40, wob=0, n=40), (255, 222, 170), w=2.4, closed=True)
    return c.finish(edge=4, shadow_off=(2, 4))


def soft_dot():
    im = Image.new('RGBA', (64, 64), (255, 255, 255, 0))
    px = im.load()
    for y in range(64):
        for x in range(64):
            d = math.hypot(x - 31.5, y - 31.5) / 31.5
            a = max(0.0, 1 - d) ** 1.6
            px[x, y] = (255, 255, 255, int(255 * a))
    return im


def puff():
    c = Canvas(120, 120)
    for dx, dy, r in [(-18, 6, 26), (16, 8, 28), (0, -12, 30)]:
        c.ellipse(60 + dx, 60 + dy, r, r, WHITE, wob=0.05)
    return c.finish(edge=3, shadow=False)


def leaf():
    c = Canvas(64, 64)
    c.piece(blob(32, 32, 24, 11, wob=0.03, rot=0.5), LEAF, lift=1)
    c.line([(14, 22), (50, 42)], LEAF_D, 2)
    return c.finish(edge=2, shadow=False)


def spark():
    c = Canvas(80, 80)
    c.poly(round_star(40, 40, 36, 10, n=4, rot=0), WHITE)
    return c.finish(edge=0, shadow=False, grain=False)


def chip():
    c = Canvas(48, 48)
    c.poly(wobble_pts(rrect(10, 16, 38, 32, 4), 1), WOOD_L)
    return c.finish(edge=2, shadow=False)


def confetti():
    c = Canvas(40, 40)
    c.poly(rrect(8, 12, 32, 28, 3), WHITE)
    return c.finish(edge=0, shadow=False, grain=True)


def heart():
    c = Canvas(80, 80)
    pts = []
    for i in range(80):
        t = 2 * math.pi * i / 80
        x = 16 * math.sin(t) ** 3
        y = -(13 * math.cos(t) - 5 * math.cos(2 * t) - 2 * math.cos(3 * t) - math.cos(4 * t))
        pts.append((40 + x * 1.9, 42 + y * 1.9))
    c.poly(pts, PINK)
    c.circle(30, 32, 5, (255, 220, 228))
    return c.finish(edge=3, shadow=False)


def bubble(symbol):
    c = Canvas(150, 150)
    c.piece(blob(75, 66, 56, 50, wob=0.03), WHITE, lift=3)
    c.poly([(60, 104), (52, 136), (84, 108)], WHITE)
    if symbol == '?':
        c.arc(75, 52, 18, 190, 400, INK, 9)
        c.line([(75, 70), (75, 82)], INK, 9)
        c.circle(75, 98, 6, INK)
    else:
        c.line([(75, 36), (75, 80)], INK, 10)
        c.circle(75, 98, 6, INK)
    return c.finish(edge=4, shadow_off=(2, 4))


def shadow_blob():
    im = Image.new('RGBA', (200, 80), (0, 0, 0, 0))
    px = im.load()
    for y in range(80):
        for x in range(200):
            d = math.hypot((x - 99.5) / 99.5, (y - 39.5) / 39.5)
            a = max(0.0, 1 - d) ** 0.9
            px[x, y] = (52, 34, 22, int(110 * a))
    return im


def main():
    os.makedirs(ROOT, exist_ok=True)
    for v in range(4):
        out(grass_tile('meadow%d' % v, GRASS_L, GRASS_D, True, v), 'tile_meadow_%d' % v)
        out(grass_tile('forest%d' % v, MOSS_L, MOSS_D, False, v, forest=True), 'tile_forest_%d' % v)
    out(board_base('meadow', GRASS_BASE, (196, 232, 150)), '9s_70_board_meadow')
    out(board_base('forest', MOSS_BASE, (150, 204, 168)), '9s_70_board_forest')
    out(water_tile(), 'tile_water')
    out(bridge(), 'bridge')
    seed(5); out(deco_bush(WHITE), 'deco_meadow_0')
    seed(6); out(deco_tree(), 'deco_meadow_1')
    seed(7); out(deco_bush(PINK), 'deco_meadow_2')
    seed(8); out(deco_stump(), 'deco_meadow_3')
    seed(9); out(deco_pine(), 'deco_forest_0')
    seed(10); out(deco_mushroom(), 'deco_forest_1')
    seed(11); out(deco_fern(), 'deco_forest_2')
    seed(12); out(deco_stump(), 'deco_forest_3')
    out(plate(False), 'plate_up')
    out(plate(True), 'plate_down')
    out(plate_emblem(), 'plate_emblem')
    out(gate_wood(False), 'gate_wood_closed')
    out(gate_wood(True), 'gate_wood_open')
    out(gate_thorn(False), 'gate_thorn_closed')
    out(gate_thorn(True), 'gate_thorn_open')
    out(gate_tag(), 'gate_tag')
    for L in (2, 3):
        out(log(L, False), 'log_h%d' % L)
        out(log(L, True), 'log_v%d' % L)
    out(crate(), 'crate')
    out(rock(), 'rock')
    out(rock('h'), 'rock_h')
    out(rock('v'), 'rock_v')
    out(rock('p'), 'rock_p')
    out(rock(cracked=True), 'cracked')
    out(thorn_bush(), 'thorn')
    out(acorn(False), 'acorn')
    out(acorn(True), 'acorn_lit')
    out(carrot(False), 'carrot')
    out(carrot(True), 'carrot_bitten')
    for d in ('up', 'down', 'left', 'right'):
        out(arrow_ind(d), 'arrow_' + d)
    out(select_ring(), 'select_ring')
    out(ignite_button(), 'ignite')
    out(soft_dot(), 'fx_soft')
    out(puff(), 'fx_puff')
    out(leaf(), 'fx_leaf')
    out(spark(), 'fx_spark')
    out(chip(), 'fx_chip')
    out(confetti(), 'fx_confetti')
    out(heart(), 'fx_heart')
    out(bubble('?'), 'bubble_q')
    out(bubble('!'), 'bubble_x')
    out(shadow_blob(), 'shadow')


if __name__ == '__main__':
    main()
