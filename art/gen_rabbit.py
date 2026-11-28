"""The rabbit: cut-out parts (for procedural animation), cosmetics, and a front-facing portrait.
Writes PNGs to Resources/Art/Rabbit and a generated C# layout file with part offsets."""
import math
import os
import sys

sys.path.insert(0, os.path.dirname(__file__))
from papercraft import *  # noqa

ROOT = os.path.join(os.path.dirname(__file__), '..', 'BunnyTrail', 'Assets', '_Project', 'Resources', 'Art', 'Rabbit')
CS = os.path.join(os.path.dirname(__file__), '..', 'BunnyTrail', 'Assets', '_Project', 'Scripts', 'Runtime', 'Game', 'RabbitLayout.g.cs')

LAYOUT = {}  # name -> (x, y) offset in px (y up), from feet
PART_EDGE = 3.5


def part(name, w, h, draw_fn, offset, edge=PART_EDGE, shadow=True):
    c = Canvas(w, h)
    draw_fn(c, w / 2, h / 2)
    im = c.finish(edge=edge, shadow=shadow, shadow_off=(2, 3), shadow_blur=2.5, shadow_alpha=0.22)
    save(im, os.path.join(ROOT, name + '.png'))
    LAYOUT[name] = offset


def ear_shape(cx, cy, length, width, bend):
    """Ear growing upward (y-) from base (cx,cy); bend>0 curls the tip forward (+x)."""
    left, right = [], []
    n = 24
    for i in range(n + 1):
        t = i / n
        y = cy - length * t
        x = cx + bend * (t ** 2.2) * length
        w = width * (math.sin(math.pi * min(1.0, 0.10 + t * 0.9)) ** 0.45)
        nx = 1.0
        left.append((x - w / 2 * nx, y))
        right.append((x + w / 2 * nx, y))
    return left + right[::-1]


def body(c, cx, cy):
    pts = blob(cx, cy, 56, 50, wob=0.02)
    pts = [(x + (y - cy) * 0.10, y) for x, y in pts]
    c.piece(pts, FUR, lift=2)
    c.ellipse(cx + 18, cy + 8, 27, 31, (255, 233, 210), wob=0.04)
    c.arc(cx + 17, cy + 8, 24, 66, 126, (230, 201, 174), 1.6)
    c.stitch([(cx - 30, cy - 34), (cx - 46, cy - 6), (cx - 40, cy + 22)], FUR_D, w=2.2, dash=6, gap=5)


def head(c, cx, cy):
    pts = blob(cx, cy, 54, 47, wob=0.018)
    pts = [(x + max(0, (x - cx)) * 0.06 * max(0, (y - cy) / 47), y) for x, y in pts]
    c.piece(pts, FUR, lift=2)
    c.ellipse(cx + 34, cy + 16, 12, 8, (255, 178, 186, 200), wob=0.05)          # blush
    nose = blob(cx + 50, cy + 2, 8, 6, wob=0.04)
    c.poly(nose, PINK_D)
    c.circle(cx + 48, cy, 2, (255, 220, 228))
    c.arc(cx + 44, cy + 10, 5, 20, 160, INK, 2.4)                                  # mouth
    c.arc(cx + 52, cy + 10, 5, 20, 160, INK, 2.4)


def eye_open(c, cx, cy):
    c.ellipse(cx, cy, 11, 14.5, INK, wob=0.02)
    c.circle(cx + 3, cy - 5, 4.2, WHITE)
    c.circle(cx - 3, cy + 5, 2, (200, 200, 220))


def eye_happy(c, cx, cy):
    c.arc(cx, cy + 6, 10, 200, 340, INK, 4)


def eye_blink(c, cx, cy):
    c.line([(cx - 9, cy), (cx + 9, cy)], INK, 4)


def ear(front):
    def fn(c, cx, cy):
        L = 100 if front else 92
        bend = 0.22 if front else -0.06
        outer = ear_shape(cx, cy, L, 36, bend)
        c.piece(outer, FUR if front else FUR_D, lift=2)
        inner = ear_shape(cx + 1, cy - 12, L - 26, 18, bend * 1.15)
        c.poly(inner, PINK if front else darker(PINK, 0.92))
        if front:
            c.line([(cx + 4, cy - 21), (cx + 8, cy - 38), (cx + 11, cy - 61)], lighter(PINK), 2.2)
    return fn


def tail(c, cx, cy):
    for dx, dy, r in [(-6, 4, 16), (6, 2, 15), (0, -8, 16), (2, 6, 14)]:
        c.ellipse(cx + dx, cy + dy, r, r, FUR, wob=0.08)


def foot(c, cx, cy):
    c.piece(blob(cx, cy, 36, 15, wob=0.03), FUR, lift=2)
    for k in (-1, 0, 1):
        c.line([(cx + 22 + k * 0, cy - 2 + k * 5), (cx + 30, cy - 2 + k * 5)], FUR_D, 2)


def paw(c, cx, cy):
    c.piece(blob(cx, cy, 18, 10, wob=0.03), FUR, lift=1.5)
    c.line([(cx + 8, cy - 3), (cx + 13, cy - 3)], FUR_D, 2)


# ---------------------------------------------------------------- cosmetics

def flower_crown(c, cx, cy):
    c.line([(cx - 52, cy + 6), (cx - 20, cy - 6), (cx + 20, cy - 6), (cx + 52, cy + 6)], LEAF_D, 6)
    for i, (dx, col) in enumerate([(-44, PINK), (-16, UI_YELLOW), (14, WHITE), (42, UI_PURPLE)]):
        y = cy + (2 if abs(dx) > 30 else -6)
        for k in range(5):
            a = k * 2 * math.pi / 5
            c.circle(cx + dx + 8 * math.cos(a), y + 8 * math.sin(a), 7, col)
        c.circle(cx + dx, y, 4.5, (248, 185, 68))
    for dx in (-30, 0, 28):
        c.ellipse(cx + dx, cy + 4, 9, 5, LEAF, wob=0.05, rot=0.4)


def straw_hat(c, cx, cy):
    c.piece(blob(cx, cy + 14, 66, 16, wob=0.03), (224, 177, 94), lift=2)
    c.piece(rrect(cx - 34, cy - 30, cx + 34, cy + 14, 22, wob=0.6), (249, 214, 140), lift=2)
    c.poly(rrect(cx - 34, cy, cx + 34, cy + 12, 4), UI_RED)
    c.stitch([(cx - 56, cy + 14), (cx + 56, cy + 14)], (200, 160, 90), w=2.2)
    for k in range(-2, 3):
        c.line([(cx + k * 12, cy - 26), (cx + k * 12 + 4, cy - 2)], (220, 180, 100), 2)


def acorn_cap(c, cx, cy):
    cap = blob(cx, cy + 4, 50, 28, wob=0.03)
    cap = [(x, min(y, cy + 16)) for x, y in cap]
    c.piece(cap, ACORN_CAP, lift=2)
    for k in range(-3, 4):
        c.line([(cx + k * 13 - 7, cy - 18), (cx + k * 13 + 7, cy + 14)], darker(ACORN_CAP, 0.78), 2.4)
    c.line([(cx, cy - 22), (cx + 6, cy - 36)], (110, 74, 44), 6)


def bow_tie(c, cx, cy):
    c.piece([(cx, cy), (cx - 30, cy - 18), (cx - 30, cy + 18)], UI_BLUE, lift=2)
    c.piece([(cx, cy), (cx + 30, cy - 18), (cx + 30, cy + 18)], UI_BLUE, lift=2)
    c.ellipse(cx, cy, 9, 10, darker(UI_BLUE, 0.85), wob=0.04)
    for dx in (-18, 18):
        c.circle(cx + dx, cy, 3, WHITE)


def scarf(c, cx, cy):
    c.piece(rrect(cx - 42, cy - 11, cx + 42, cy + 11, 11, wob=0.6), UI_RED, lift=2)
    c.piece(rrect(cx - 34, cy, cx - 14, cy + 40, 9, wob=0.6), darker(UI_RED, 0.9), lift=2)
    for x in range(-36, 42, 14):
        c.line([(cx + x, cy - 9), (cx + x, cy + 9)], (255, 220, 200), 3.5, caps=False)


def carrot_pack(c, cx, cy):
    c.piece(blob(cx, cy, 30, 44, wob=0.02), CARROT, lift=2)
    c.poly(blob(cx - 8, cy - 6, 10, 26, wob=0.03), lighter(CARROT, 0.3))
    for y in (-14, 6, 24):
        c.line([(cx - 14, cy + y), (cx + 12, cy + y - 3)], CARROT_D, 3)
    for ang in (-120, -90, -60):
        a = math.radians(ang)
        c.piece(blob(cx + 12 * math.cos(a), cy - 37 + 10 * math.sin(a), 16, 7, rot=a), LEAF, lift=1.5)
    c.line([(cx + 26, cy - 24), (cx + 40, cy + 10)], WOOD_D, 5)


# ---------------------------------------------------------------- portrait

def bunny_face(c, cx, cy, scale=1.0):
    s = scale
    for side in (-1, 1):
        L, bend = 210 * s, 0.12 * side
        base_x = cx + side * 56 * s
        outer = ear_shape(base_x, cy - 70 * s, L, 76 * s, bend)
        if side > 0:
            outer = rotate_pts(outer, base_x, cy - 70 * s, 0.18)
        else:
            outer = rotate_pts(outer, base_x, cy - 70 * s, -0.14)
        c.piece(outer, FUR, lift=4)
        inner = ear_shape(base_x, cy - 90 * s, L - 60 * s, 38 * s, bend * 1.2)
        inner = rotate_pts(inner, base_x, cy - 70 * s, 0.18 if side > 0 else -0.14)
        c.poly(inner, PINK)
    c.piece(blob(cx, cy + 30 * s, 150 * s, 124 * s, wob=0.015), FUR, lift=5)
    for side in (-1, 1):
        c.ellipse(cx + side * 58 * s, cy + 26 * s, 22 * s, 28 * s, INK, wob=0.02)
        c.circle(cx + side * 58 * s + 7 * s, cy + 14 * s, 9 * s, WHITE)
        c.circle(cx + side * 58 * s - 6 * s, cy + 38 * s, 4 * s, (200, 200, 220))
        c.ellipse(cx + side * 96 * s, cy + 66 * s, 26 * s, 15 * s, (255, 176, 186, 210), wob=0.05)
    c.poly(blob(cx, cy + 64 * s, 16 * s, 11 * s, wob=0.03), PINK_D)
    c.arc(cx - 12 * s, cy + 80 * s, 12 * s, 20, 160, INK, 5 * s)
    c.arc(cx + 12 * s, cy + 80 * s, 12 * s, 20, 160, INK, 5 * s)
    c.stitch([(cx - 110 * s, cy + 110 * s), (cx, cy + 140 * s), (cx + 110 * s, cy + 110 * s)], FUR_D, w=3 * s, dash=9 * s, gap=7 * s)


def main():
    os.makedirs(ROOT, exist_ok=True)
    seed(301)
    # name, canvas w,h, fn, offset (x right, y up from feet)
    part('rb_foot', 110, 60, foot, (-18, 12))
    part('rb_tail', 70, 70, tail, (-62, 58))
    part('rb_body', 150, 140, body, (-6, 62))
    part('rb_paw', 56, 44, paw, (30, 12))
    part('rb_ear_back', 90, 240, ear(False), (4, 152))
    part('rb_head', 150, 132, head, (26, 118))
    part('rb_ear_front', 110, 250, ear(True), (30, 156))
    part('rb_eye', 40, 44, eye_open, (50, 124), edge=0, shadow=False)
    part('rb_eye_happy', 40, 44, eye_happy, (50, 124), edge=0, shadow=False)
    part('rb_eye_blink', 40, 44, eye_blink, (50, 124), edge=0, shadow=False)
    # cosmetics
    part('cos_flower_crown', 140, 60, flower_crown, (22, 160))
    part('cos_straw_hat', 150, 90, straw_hat, (24, 166))
    part('cos_acorn_cap', 120, 90, acorn_cap, (26, 164))
    part('cos_bow_tie', 80, 50, bow_tie, (30, 84))
    part('cos_scarf', 120, 90, scarf, (22, 86))
    part('cos_carrot_pack', 90, 130, carrot_pack, (-52, 84))
    # portrait
    c = Canvas(420, 520)
    bunny_face(c, 210, 320)
    save(c.finish(edge=6, shadow_off=(5, 8), shadow_blur=5), os.path.join(ROOT, 'bunny_face.png'))

    lines = ['// <auto-generated> by art/gen_rabbit.py — do not edit by hand.',
             'using UnityEngine;', '', 'namespace BunnyTrail', '{',
             '    public static class RabbitLayout', '    {',
             '        public const float PPU = 192f;']
    for k, (x, y) in LAYOUT.items():
        ident = ''.join(p.capitalize() for p in k.split('_'))
        lines.append('        public static readonly Vector2 %s = new Vector2(%.1ff, %.1ff) / PPU;' % (ident, x, y))
    lines += ['    }', '}', '']
    with open(CS, 'w', encoding='utf-8') as f:
        f.write('\n'.join(lines))


if __name__ == '__main__':
    main()
