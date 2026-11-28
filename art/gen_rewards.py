"""Reward-feature artwork (lucky wheel, daily calendar chest, garden pass) in the art pack's palette."""
import math
import os
import sys

sys.path.insert(0, os.path.dirname(__file__))
from papercraft import *  # noqa

BASE = os.path.join(os.path.dirname(__file__), '..', 'BunnyTrail', 'Assets', '_Project', 'Resources', 'Art')
UI = os.path.join(BASE, 'UI')
RABBIT = os.path.join(BASE, 'Rabbit')

GOLD = (247, 196, 82)
GOLD_D = (205, 146, 48)
TERRA = (153, 69, 44)
PINE = (31, 64, 48)

WHEEL_COLS = [UI_YELLOW, (126, 178, 124), UI_PINK, UI_BLUE, UI_ORANGE, UI_PURPLE, UI_CREAM, (170, 214, 170)]


def ui(im, name):
    save(im, os.path.join(UI, name + '.png'))


def wheel_disc():
    seed(1201)
    S = 820
    c = Canvas(S, S)
    cx = cy = S / 2
    R = 380
    c.circle(cx, cy + 10, R + 14, darker(TERRA, 0.8))
    c.circle(cx, cy, R + 14, TERRA)
    n = len(WHEEL_COLS)
    for i, col in enumerate(WHEEL_COLS):
        a0 = -math.pi / 2 - math.pi / n + i * 2 * math.pi / n
        a1 = a0 + 2 * math.pi / n
        pts = [(cx, cy)] + [(cx + R * math.cos(a0 + (a1 - a0) * k / 24), cy + R * math.sin(a0 + (a1 - a0) * k / 24)) for k in range(25)]
        c.poly(pts, col)
        inner = [(cx, cy)] + [(cx + R * 0.93 * math.cos(a0 + (a1 - a0) * k / 24), cy + R * 0.93 * math.sin(a0 + (a1 - a0) * k / 24)) for k in range(25)]
        c.poly(inner, lighter(col, 0.12))
    for i in range(n):
        a = -math.pi / 2 - math.pi / n + i * 2 * math.pi / n
        c.line([(cx, cy), (cx + R * math.cos(a), cy + R * math.sin(a))], CREAM, 5, caps=False)
    c.stitch([(cx + (R - 24) * math.cos(t * 2 * math.pi / 120), cy + (R - 24) * math.sin(t * 2 * math.pi / 120)) for t in range(121)],
             CREAM, w=3.2, dash=10, gap=8)
    for i in range(n * 2):
        a = -math.pi / 2 + i * math.pi / n
        x, y = cx + (R + 1) * math.cos(a), cy + (R + 1) * math.sin(a)
        c.circle(x, y, 9, GOLD)
        c.circle(x - 2, y - 2, 4, (255, 240, 190))
    return c.finish(edge=6, edge_color=WHITE, shadow_off=(6, 10), shadow_blur=7, shadow_alpha=0.30)


def wheel_hub():
    c = Canvas(200, 200)
    c.circle(100, 106, 70, darker(PINE, 0.8))
    c.circle(100, 100, 70, UI_GREEN)
    c.circle(100, 100, 54, lighter(UI_GREEN, 0.15))
    c.stitch(blob(100, 100, 60, 60, wob=0, n=50), lighter(UI_GREEN, 0.5), w=3, dash=8, gap=6, closed=True)
    c.poly([(88, 76), (112, 76), (102, 132), (98, 132)], CARROT)
    c.poly(blob(94, 68, 7, 13, rot=-0.4), LEAF)
    c.poly(blob(106, 68, 7, 13, rot=0.4), LEAF)
    return c.finish(edge=5, edge_color=WHITE, shadow_off=(3, 6), shadow_blur=4)


def wheel_pointer():
    c = Canvas(160, 200)
    pts = [(80, 186), (30, 70), (36, 40), (60, 22), (100, 22), (124, 40), (130, 70)]
    c.piece(wobble_pts(rrect_poly(pts), 0.6), TERRA, lift=3)
    c.circle(80, 62, 22, GOLD)
    c.circle(76, 58, 8, (255, 240, 190))
    return c.finish(edge=5, edge_color=WHITE, shadow_off=(3, 6), shadow_blur=4)


def rrect_poly(pts, n=8):
    out = []
    for i in range(len(pts)):
        a, b = pts[i], pts[(i + 1) % len(pts)]
        for k in range(n):
            t = k / n
            out.append((a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t))
    return out


def chest(open_):
    seed(1301)
    c = Canvas(260, 240)
    cx = 130
    if open_:
        c.circle(cx, 92, 70, (255, 226, 130, 120))
        for k in range(9):
            a = math.radians(-160 + k * 17.5)
            c.line([(cx, 110), (cx + 110 * math.cos(a), 110 + 110 * math.sin(a))], (255, 236, 160, 160), 6)
        c.piece(rrect(36, 46, 224, 104, 20, wob=0.6), WOOD_D, lift=2)
        c.poly(rrect(46, 54, 214, 96, 14), WOOD)
        for x in (96, 130, 164):
            c.circle(x, 118, 22, GOLD)
            c.circle(x - 5, 113, 7, (255, 240, 190))
    body = rrect(30, 112, 230, 222, 18, wob=0.6)
    c.piece(body, WOOD_D, lift=4)
    c.poly(rrect(42, 122, 218, 212, 12), WOOD)
    if not open_:
        c.piece(rrect(26, 60, 234, 128, 30, wob=0.6), WOOD_D, lift=3)
        c.poly(rrect(38, 68, 222, 120, 22), WOOD_L)
    for x in (60, 200):
        c.poly(rrect(x - 12, 60 if not open_ else 112, x + 12, 222, 4), GOLD_D)
    c.piece(rrect(110, 118, 150, 160, 8), GOLD, lift=2)
    c.circle(130, 136, 6, darker(GOLD_D, 0.7))
    c.stitch(rrect(50, 170, 210, 206, 8), WOOD_L, w=2.4, dash=7, gap=6, closed=True)
    return c.finish(edge=5, edge_color=WHITE, shadow_off=(4, 7), shadow_blur=4)


def pass_badge():
    seed(1401)
    c = Canvas(240, 260)
    cx = 120
    c.piece([(70, 150), (100, 150), (96, 246), (82, 226), (64, 244)], TERRA, lift=2)
    c.piece([(140, 150), (170, 150), (176, 244), (158, 226), (144, 246)], TERRA, lift=2)
    c.poly(round_star(cx, 108, 96, 82, n=14), GOLD_D)
    c.poly(round_star(cx, 104, 92, 80, n=14), GOLD)
    c.circle(cx, 104, 64, UI_GREEN)
    c.stitch(blob(cx, 104, 54, 54, wob=0, n=50), lighter(UI_GREEN, 0.5), w=3, dash=8, gap=6, closed=True)
    # crown
    pts = [(cx - 40, 126), (cx - 46, 82), (cx - 22, 104), (cx, 72), (cx + 22, 104), (cx + 46, 82), (cx + 40, 126)]
    c.poly(rrect_poly(pts, 4), GOLD)
    for x in (cx - 46, cx, cx + 46):
        c.circle(x, 76 if x == cx else 82, 7, CARROT)
    return c.finish(edge=5, edge_color=WHITE, shadow_off=(4, 7), shadow_blur=4)


def carrot_token():
    c = Canvas(120, 120)
    c.circle(60, 64, 46, darker(CARROT, 0.8))
    c.circle(60, 58, 46, CARROT)
    c.circle(60, 58, 34, lighter(CARROT, 0.25))
    c.poly([(50, 44), (70, 44), (62, 82), (58, 82)], CREAM)
    c.poly(blob(55, 38, 5, 9, rot=-0.4), (220, 240, 200))
    c.poly(blob(65, 38, 5, 9, rot=0.4), (220, 240, 200))
    return c.finish(edge=4, edge_color=WHITE, shadow_off=(2, 4), shadow_blur=2)


def gold_crown():
    c = Canvas(150, 100)
    cx = 75
    pts = [(cx - 50, 84), (cx - 58, 30), (cx - 28, 58), (cx, 18), (cx + 28, 58), (cx + 58, 30), (cx + 50, 84)]
    c.piece(rrect_poly(pts, 5), GOLD, lift=2)
    c.poly(rrect(cx - 50, 70, cx + 50, 86, 4), GOLD_D)
    for x, y, col in [(cx - 58, 30, CARROT), (cx, 18, UI_RED), (cx + 58, 30, CARROT)]:
        c.circle(x, y, 8, col)
    c.circle(cx, 60, 9, (120, 190, 220))
    return c.finish(edge=4, edge_color=WHITE, shadow_off=(2, 3), shadow_blur=2)


# ------------------------------------------------------------------ white glyphs (tinted in code)

def glyph(fn, size=128):
    c = Canvas(size, size)
    fn(c, size / 2, size / 2)
    return c.finish(edge=0, shadow=False, grain=False)


def g_wheel(c, x, y):
    c.arc(x, y, 38, 0, 360, WHITE, 10, n=60)
    for k in range(4):
        a = math.radians(k * 45)
        c.line([(x - 34 * math.cos(a), y - 34 * math.sin(a)), (x + 34 * math.cos(a), y + 34 * math.sin(a))], WHITE, 6)
    c.circle(x, y, 10, WHITE)
    c.poly([(x - 10, y - 56), (x + 10, y - 56), (x, y - 38)], WHITE)


def g_calendar(c, x, y):
    c.poly(rrect(x - 40, y - 30, x + 40, y + 40, 10), WHITE)
    for dx in (-22, 22):
        c.line([(x + dx, y - 42), (x + dx, y - 24)], WHITE, 9)
    from PIL import ImageDraw
    er = ImageDraw.Draw(c.im)
    for i in range(3):
        for j in range(2):
            px, py = x - 24 + i * 24, y - 4 + j * 22
            er.rectangle([(px - 7) * SS, (py - 6) * SS, (px + 7) * SS, (py + 6) * SS], fill=(0, 0, 0, 0))


def g_pass(c, x, y):
    pts = [(x - 40, y + 30), (x - 46, y - 24), (x - 20, y + 2), (x, y - 36), (x + 20, y + 2), (x + 46, y - 24), (x + 40, y + 30)]
    c.poly(rrect_poly(pts, 4), WHITE)
    c.poly(rrect(x - 40, y + 30, x + 40, y + 42, 4), WHITE)


def g_skip(c, x, y):
    for dx in (-18, 14):
        c.line([(x + dx - 14, y - 26), (x + dx + 8, y), (x + dx - 14, y + 26)], WHITE, 12)
    c.line([(x + 34, y - 28), (x + 34, y + 28)], WHITE, 10)


def main():
    ui(wheel_disc(), 'wheel_disc')
    ui(wheel_hub(), 'wheel_hub')
    ui(wheel_pointer(), 'wheel_pointer')
    ui(chest(False), 'chest_closed')
    ui(chest(True), 'chest_open')
    ui(pass_badge(), 'pass_badge')
    ui(carrot_token(), 'carrot_token')
    for name, fn in [('ic_wheel', g_wheel), ('ic_calendar', g_calendar), ('ic_pass', g_pass), ('ic_skip', g_skip)]:
        ui(glyph(fn), name)
    save(gold_crown(), os.path.join(RABBIT, 'cos_gold_crown.png'))


if __name__ == '__main__':
    main()
