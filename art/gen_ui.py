"""UI kit, icons, logo lettering, world cards and backgrounds — same Paper & Felt style."""
import math
import os
import sys

import numpy as np
from PIL import Image, ImageDraw, ImageFont

sys.path.insert(0, os.path.dirname(__file__))
from papercraft import *  # noqa
import gen_rabbit

BASE = os.path.join(os.path.dirname(__file__), '..', 'BunnyTrail', 'Assets', '_Project')
UI = os.path.join(BASE, 'Resources', 'Art', 'UI')
BG = os.path.join(BASE, 'Resources', 'Art', 'Bg')
ICONS = os.path.join(BASE, 'Icons')
STORE = os.path.join(os.path.dirname(__file__), '..', 'store')

BTN_COLORS = {
    'green': UI_GREEN, 'orange': UI_ORANGE, 'blue': UI_BLUE, 'pink': UI_PINK,
    'purple': UI_PURPLE, 'cream': UI_CREAM, 'gray': UI_GRAY, 'yellow': UI_YELLOW,
}


def ui(im, name):
    save(im, os.path.join(UI, name + '.png'))


# ================================================================ panels & buttons

def panel():
    c = Canvas(256, 256)
    c.poly(rrect(10, 15, 246, 243, 54, wob=0.6), (192, 158, 103))
    c.poly(rrect(10, 8, 246, 235, 54, wob=0.6), (255, 251, 237))
    c.poly(rrect(17, 15, 239, 228, 48), UI_CREAM)
    c.stitch(rrect(29, 27, 227, 216, 38), (192, 158, 109), w=2.1, dash=7, gap=9, closed=True)
    return c.finish(edge=3, edge_color=(255, 251, 237), shadow_off=(4, 7), shadow_blur=5, shadow_alpha=0.25)


def button(col):
    c = Canvas(240, 170)
    c.poly(rrect(8, 11, 232, 158, 48), darker(col, 0.62))
    c.poly(rrect(8, 5, 232, 143, 48), col)
    c.poly(rrect(25, 12, 215, 24, 6), lighter(col, 0.28))
    c.stitch(rrect(23, 20, 217, 128, 37), lighter(col, 0.50) if col == UI_GREEN else darker(col, 0.82),
             w=1.9, dash=7, gap=9, closed=True)
    return c.finish(edge=3, edge_color=UI_CREAM, shadow_off=(3, 4), shadow_blur=4, shadow_alpha=0.22)


def round_button(col):
    c = Canvas(170, 176)
    c.circle(85, 92, 72, darker(col, 0.65))
    c.circle(85, 84, 72, col)
    c.arc(85, 84, 63, 205, 335, lighter(col, 0.34), 2.5)
    c.stitch(blob(85, 84, 60, 60, wob=0, n=60),
             lighter(col, 0.50) if col == UI_GREEN else darker(col, 0.82),
             w=2, dash=7, gap=9, closed=True)
    return c.finish(edge=3, edge_color=UI_CREAM, shadow_off=(3, 5), shadow_blur=4, shadow_alpha=0.24)


def pill(col, alpha=255, stitch=True):
    c = Canvas(200, 100)
    c.poly(rrect(6, 6, 194, 94, 44), rgba(col, alpha))
    if stitch:
        c.stitch(rrect(18, 18, 182, 82, 32), lighter(col, 0.4), w=2.6, dash=8, gap=6, closed=True)
    return c.finish(edge=4 if alpha == 255 else 0, edge_color=WHITE, shadow=alpha == 255, shadow_off=(2, 4), shadow_blur=3)


def ribbon(col):
    c = Canvas(480, 190)
    d = darker(col, 0.72)
    c.piece([(5, 65), (93, 65), (96, 162), (6, 162), (35, 112)], d, lift=2)
    c.piece([(475, 65), (387, 65), (384, 162), (474, 162), (446, 112)], d, lift=2)
    c.piece(rrect(53, 31, 427, 139, 26, wob=0.4), col, lift=3)
    c.stitch([(83, 44), (397, 44)], lighter(col, 0.43), w=2.4, gap=8)
    c.stitch([(83, 126), (397, 126)], lighter(col, 0.43), w=2.4, gap=8)
    # Slice borders are 96 px, so allow a small stretchable centre in both directions.
    return c.finish(edge=3, edge_color=UI_CREAM).resize((480, 198), Image.LANCZOS)


# ================================================================ icons (white glyphs)

def glyph(fn, size=128):
    c = Canvas(size, size)
    fn(c, size / 2, size / 2)
    return c.finish(edge=0, shadow=False, grain=False)


W = WHITE
LW = 14


def g_back(c, x, y):
    c.line([(x + 26, y), (x - 26, y)], W, LW)
    c.line([(x - 4, y - 26), (x - 28, y), (x - 4, y + 26)], W, LW)


def g_next(c, x, y):
    c.line([(x - 26, y), (x + 26, y)], W, LW)
    c.line([(x + 4, y - 26), (x + 28, y), (x + 4, y + 26)], W, LW)


def g_pause(c, x, y):
    c.line([(x - 15, y - 28), (x - 15, y + 28)], W, 16)
    c.line([(x + 15, y - 28), (x + 15, y + 28)], W, 16)


def g_play(c, x, y):
    c.poly(rrect_poly_round([(x - 20, y - 32), (x + 34, y), (x - 20, y + 32)]), W)


def rrect_poly_round(tri):
    pts = []
    for i in range(len(tri)):
        a, b = tri[i], tri[(i + 1) % len(tri)]
        for k in range(10):
            t = 0.08 + 0.84 * k / 9
            pts.append((a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t))
    return pts


def g_undo(c, x, y):
    c.arc(x + 4, y + 6, 26, 200, 450, W, LW)
    c.poly([(x - 40, y - 2), (x - 14, y - 4), (x - 30, y + 20)], W)


def g_reset(c, x, y):
    c.arc(x, y, 28, -60, 230, W, LW)
    c.poly([(x + 6, y - 42), (x + 30, y - 22), (x + 4, y - 14)], W)


def g_replay(c, x, y):
    g_reset(c, x, y)


def g_hint(c, x, y):
    c.ellipse(x, y - 8, 26, 28, W, wob=0.0)
    c.poly(rrect(x - 14, y + 12, x + 14, y + 30, 6), W)
    c.line([(x - 12, y + 38), (x + 12, y + 38)], W, 9)


def g_home(c, x, y):
    c.poly(rrect_poly_round([(x - 40, y - 2), (x, y - 38), (x + 40, y - 2)]), W)
    c.poly(rrect(x - 28, y - 6, x + 28, y + 36, 6), W)


def g_gear(c, x, y):
    c.poly(round_star(x, y, 40, 30, n=8, rot=0.2), W)
    c.circle(x, y, 13, (0, 0, 0, 0))
    er = Image.new('L', c.im.size, 0)
    from PIL import ImageDraw as D
    D.Draw(er).ellipse([(x - 13) * SS, (y - 13) * SS, (x + 13) * SS, (y + 13) * SS], fill=255)
    a = np.array(c.im)
    a[..., 3][np.array(er) > 0] = 0
    c.im = Image.fromarray(a, 'RGBA')
    from PIL import ImageDraw as D2
    c.d = D2.Draw(c.im, 'RGBA')


def g_music(c, x, y):
    c.ellipse(x - 14, y + 22, 15, 12, W, wob=0)
    c.ellipse(x + 22, y + 14, 15, 12, W, wob=0)
    c.line([(x - 2, y + 22), (x - 2, y - 30)], W, 9, caps=False)
    c.line([(x + 34, y + 14), (x + 34, y - 38)], W, 9, caps=False)
    c.poly([(x - 6, y - 34), (x + 38, y - 44), (x + 38, y - 28), (x - 6, y - 18)], W)


def g_sound(c, x, y):
    c.poly([(x - 36, y - 12), (x - 18, y - 12), (x + 4, y - 32), (x + 4, y + 32), (x - 18, y + 12), (x - 36, y + 12)], W)
    c.arc(x + 6, y, 18, -50, 50, W, 8)
    c.arc(x + 6, y, 34, -50, 50, W, 8)


def g_vibrate(c, x, y):
    c.poly(rrect(x - 18, y - 32, x + 18, y + 32, 8), W)
    for s in (-1, 1):
        c.line([(x + s * 30, y - 16), (x + s * 38, y - 6), (x + s * 30, y + 4), (x + s * 38, y + 14)], W, 6)


def g_video(c, x, y):
    c.poly(rrect(x - 40, y - 26, x + 16, y + 26, 10), W)
    c.poly([(x + 18, y - 6), (x + 42, y - 22), (x + 42, y + 22), (x + 18, y + 6)], W)


def g_cart(c, x, y):
    c.poly(rrect(x - 34, y - 14, x + 34, y + 38, 10), W)
    c.arc(x, y - 14, 18, 180, 360, W, 8)


def g_wardrobe(c, x, y):
    gen_rabbit_head_glyph(c, x, y)


def gen_rabbit_head_glyph(c, x, y):
    for s in (-1, 1):
        c.poly(blob(x + s * 14, y - 26, 9, 24, wob=0, rot=s * 0.2), W)
    c.circle(x, y + 12, 30, W)


def g_close(c, x, y):
    c.line([(x - 26, y - 26), (x + 26, y + 26)], W, LW + 2)
    c.line([(x + 26, y - 26), (x - 26, y + 26)], W, LW + 2)


def g_check(c, x, y):
    c.line([(x - 30, y + 2), (x - 8, y + 24), (x + 32, y - 22)], W, LW + 2)


def g_shield(c, x, y):
    pts = [(x - 32, y - 30), (x, y - 40), (x + 32, y - 30), (x + 30, y + 6), (x, y + 40), (x - 30, y + 6)]
    c.poly(rrect_poly_round(pts), W)


def g_info(c, x, y):
    c.circle(x, y - 28, 9, W)
    c.line([(x, y - 8), (x, y + 32)], W, 14)


def g_plus(c, x, y):
    c.line([(x - 28, y), (x + 28, y)], W, LW + 2)
    c.line([(x, y - 28), (x, y + 28)], W, LW + 2)


def g_levels(c, x, y):
    for i in range(3):
        for j in range(3):
            c.poly(rrect(x - 38 + i * 27, y - 38 + j * 27, x - 18 + i * 27, y - 18 + j * 27, 5), W)


def g_lock(c, x, y):
    c.arc(x, y - 10, 20, 180, 360, W, 10)
    c.line([(x - 20, y - 10), (x - 20, y + 2)], W, 10)
    c.line([(x + 20, y - 10), (x + 20, y + 2)], W, 10)
    c.poly(rrect(x - 30, y - 2, x + 30, y + 38, 8), W)


def g_gift(c, x, y):
    c.poly(rrect(x - 34, y - 8, x + 34, y + 38, 6), W)
    c.poly(rrect(x - 38, y - 24, x + 38, y - 6, 6), W)
    c.ellipse(x - 14, y - 34, 14, 10, W, wob=0)
    c.ellipse(x + 14, y - 34, 14, 10, W, wob=0)


# ================================================================ colored icons

def coin():
    c = Canvas(128, 128)
    c.circle(64, 68, 50, (214, 150, 40))
    c.circle(64, 62, 50, (255, 202, 72))
    c.circle(64, 62, 38, (255, 220, 120))
    c.stitch(blob(64, 62, 44, 44, wob=0, n=48), (255, 236, 170), w=2.6, dash=6, gap=5, closed=True)
    # carrot emblem
    c.poly([(54, 48), (76, 48), (66, 84), (62, 84)], CARROT)
    c.poly(blob(60, 40, 6, 10, rot=-0.4), LEAF)
    c.poly(blob(70, 40, 6, 10, rot=0.4), LEAF)
    return c.finish(edge=4, edge_color=WHITE, shadow_off=(2, 4), shadow_blur=2)


def star(filled):
    c = Canvas(160, 160)
    if filled:
        c.poly(round_star(80, 86, 70, 36), (222, 150, 30))
        c.poly(round_star(80, 80, 70, 36), (255, 206, 64))
        c.poly(round_star(74, 72, 34, 18), (255, 232, 140))
        c.stitch(round_star(80, 80, 54, 27)[::2], (255, 238, 170), w=2.6, dash=6, gap=6, closed=True)
    else:
        c.poly(round_star(80, 84, 70, 36), (150, 140, 130, 255))
        c.poly(round_star(80, 80, 70, 36), (206, 198, 186))
        c.stitch(round_star(80, 80, 54, 27)[::2], (232, 226, 214), w=2.6, dash=6, gap=6, closed=True)
    return c.finish(edge=5, edge_color=WHITE, shadow_off=(2, 5), shadow_blur=3)


def lock_icon():
    c = Canvas(128, 128)
    c.arc(64, 54, 24, 180, 360, (150, 140, 130), 12)
    c.line([(40, 54), (40, 66)], (150, 140, 130), 12)
    c.line([(88, 54), (88, 66)], (150, 140, 130), 12)
    c.poly(rrect(28, 58, 100, 110, 12), UI_YELLOW)
    c.circle(64, 80, 8, darker(UI_YELLOW, 0.6))
    c.line([(64, 82), (64, 98)], darker(UI_YELLOW, 0.6), 6)
    return c.finish(edge=4, edge_color=WHITE, shadow_off=(2, 4), shadow_blur=2)


def gift_icon():
    c = Canvas(160, 160)
    c.piece(rrect(28, 64, 132, 140, 10), UI_PINK, lift=2)
    c.piece(rrect(20, 44, 140, 70, 10), lighter(UI_PINK, 0.15), lift=2)
    c.poly(rrect(70, 44, 90, 140, 2), UI_YELLOW)
    c.ellipse(60, 34, 22, 14, UI_YELLOW, wob=0.03, rot=0.3)
    c.ellipse(100, 34, 22, 14, UI_YELLOW, wob=0.03, rot=-0.3)
    c.stitch([(36, 104), (124, 104)], WHITE, w=2.6)
    return c.finish(edge=5, edge_color=WHITE, shadow_off=(2, 5))


def bulb_icon():
    c = Canvas(128, 128)
    c.circle(64, 52, 34, UI_YELLOW)
    c.circle(56, 44, 12, (255, 240, 190))
    c.poly(rrect(48, 80, 80, 104, 6), (190, 184, 176))
    c.line([(52, 112), (76, 112)], (160, 154, 146), 7)
    return c.finish(edge=4, edge_color=WHITE, shadow_off=(2, 4), shadow_blur=2)


def undo_badge():
    c = Canvas(128, 128)
    c.circle(64, 64, 46, UI_BLUE)
    g_undo(c, 64, 64)
    return c.finish(edge=4, edge_color=WHITE, shadow_off=(2, 4), shadow_blur=2)


def video_badge():
    c = Canvas(96, 96)
    c.circle(48, 48, 40, UI_PURPLE)
    c.poly(rrect_poly_round([(38, 30), (66, 48), (38, 66)]), WHITE)
    return c.finish(edge=4, edge_color=WHITE, shadow_off=(2, 3), shadow_blur=2)


# ================================================================ level map

def node(state):
    c = Canvas(180, 186)
    cols = {'done': (163, 196, 125), 'open': UI_CREAM, 'current': UI_ORANGE, 'locked': UI_GRAY}
    col = cols[state]
    c.circle(90, 98, 70, darker(col, 0.78))
    c.circle(90, 90, 70, col)
    c.circle(90, 90, 54, lighter(col, 0.18) if state != 'locked' else lighter(col, 0.1))
    c.stitch(blob(90, 90, 62, 62, wob=0, n=60), lighter(col, 0.5), w=3, dash=9, gap=7, closed=True)
    return c.finish(edge=5, edge_color=WHITE, shadow_off=(3, 6), shadow_blur=3)


def path_dot():
    c = Canvas(44, 44)
    c.ellipse(22, 22, 12, 8, (255, 242, 202), wob=0.06, rot=-0.22)
    return c.finish(edge=0, shadow=True, shadow_off=(1, 2), shadow_blur=1.5)


# ================================================================ logo

def logo():
    """Bree Serif layered like coloured paper, with carrot and ear accents."""
    w, h = 864, 480
    im = Image.new("RGBA", (w, h))
    face = ImageFont.truetype(os.path.join(BASE, "Resources", "Fonts", "BreeSerif-Regular.ttf"), 188)
    d = ImageDraw.Draw(im)
    d.text((430, 156), "Bunny", font=face, anchor="mm", fill=(74, 107, 72),
           stroke_fill=(255, 248, 225), stroke_width=10)
    d.text((417, 316), "Trail", font=face, anchor="mm", fill=(153, 69, 44),
           stroke_fill=(255, 248, 225), stroke_width=10)
    accents = Canvas(w, h)
    for x, y, angle in [(109, 76, -0.55), (122, 60, 0.28)]:
        accents.ellipse(x, y, 14, 39, PINK, lift=2, rot=angle)
        accents.ellipse(x, y, 5, 26, (255, 223, 210), rot=angle)
    accents.piece([(675, 287), (724, 312), (661, 376), (654, 369)], CARROT, lift=3)
    for x, y, angle in [(702, 284, -0.68), (719, 288, 0.25), (730, 302, 0.81)]:
        accents.ellipse(x, y, 9, 22, LEAF, lift=2, rot=angle)
    for ys in (315, 331, 345):
        accents.line([(695-(ys-315)//2, ys), (706-(ys-315)//2, ys+6)], CARROT_D, 2.4)
    for x, y, r in [(795, 146, 16), (757, 195, 8), (97, 315, 12), (122, 351, 6)]:
        accents.poly(round_star(x, y, r, r*0.36, n=4), (222, 155, 76))
    im.alpha_composite(accents.finish(edge=3, edge_color=UI_CREAM, shadow=False))
    im = apply_grain(im, 2.4)
    return add_shadow(im, (1, 6), 4, 0.31)


def gradient(w, h, top, bottom):
    a = np.zeros((h, w, 4), np.uint8)
    for y in range(h):
        t = y / (h - 1)
        a[y, :, :3] = [int(top[i] + (bottom[i] - top[i]) * t) for i in range(3)]
        a[y, :, 3] = 255
    return Image.fromarray(a, 'RGBA')


def hill_band(c, y, amp, col, w, h, phase, stitch=None, seedv=0):
    pts = [(0, h)]
    for i in range(0, w + 21, 20):
        yy = y + amp * math.sin(i / w * 2 * math.pi * 1.2 + phase) + amp * 0.4 * math.sin(i / w * 2 * math.pi * 3.1 + phase * 2)
        pts.append((i, yy))
    pts.append((w, h))
    c.piece(pts, col, lift=6, shade=50)
    if stitch:
        sp = [(x, yy + 22) for x, yy in pts[1:-1]]
        c.stitch(sp, stitch, w=3, dash=12, gap=10)


def cloud(c, cx, cy, s):
    for dx, dy, r in [(-50, 10, 40), (0, -10, 52), (52, 8, 40), (20, 20, 36), (-20, 22, 34)]:
        c.ellipse(cx + dx * s, cy + dy * s, r * s, r * s * 0.9, WHITE, wob=0.03)


def bg_meadow():
    seed(501)
    Wd, Hd = 1080, 2340
    c = Canvas(Wd, Hd)
    c.im = gradient(Wd * SS, Hd * SS, (150, 212, 240), (226, 244, 236))
    from PIL import ImageDraw as D
    c.d = D.Draw(c.im, 'RGBA')
    c.circle(860, 260, 90, (255, 236, 160))
    c.circle(860, 260, 70, (255, 246, 196))
    for cx, cy, s in [(220, 300, 1.2), (700, 520, 0.9), (420, 760, 0.7)]:
        cloud(c, cx, cy, s)
    hill_band(c, 1180, 60, (190, 226, 150), Wd, Hd, 0.4, (220, 240, 190))
    for _ in range(9):
        x = rnd(40, Wd - 40)
        tc = rnd(1100, 1180)
        c.line([(x, tc + 40), (x, tc)], WOOD_D, 8)
        c.ellipse(x, tc - 20, 32, 38, (128, 184, 104), wob=0.05)
    hill_band(c, 1480, 70, (166, 208, 120), Wd, Hd, 1.7, (204, 232, 168))
    hill_band(c, 1850, 50, (148, 196, 104), Wd, Hd, 2.9, (192, 224, 150))
    for _ in range(40):
        x, y = rnd(20, Wd - 20), rnd(1560, Hd - 20)
        col = [WHITE, PINK, (255, 226, 120), UI_PURPLE][int(rnd(0, 3.99))]
        for k in range(5):
            a = k * 2 * math.pi / 5
            c.circle(x + 9 * math.cos(a), y + 9 * math.sin(a), 7, col)
        c.circle(x, y, 5, (250, 196, 70))
    return c.finish(edge=0, shadow=False)


def bg_forest():
    seed(601)
    Wd, Hd = 1080, 2340
    c = Canvas(Wd, Hd)
    c.im = gradient(Wd * SS, Hd * SS, (150, 196, 196), (206, 228, 206))
    from PIL import ImageDraw as D
    c.d = D.Draw(c.im, 'RGBA')
    for layer, (y0, col, scale) in enumerate([(1050, (120, 168, 150), 0.8), (1300, (88, 140, 120), 1.0), (1620, (64, 116, 98), 1.25)]):
        x = -40
        while x < Wd + 80:
            h = rnd(260, 380) * scale
            w = rnd(80, 120) * scale
            for k in range(3):
                yy = y0 - k * h * 0.28
                ww = w * (1 - k * 0.22)
                c.piece([(x - ww, yy), (x, yy - h * 0.42), (x + ww, yy)], lighter(col, k * 0.06), lift=4, shade=40)
            x += rnd(120, 170) * scale
        c.poly([(0, y0 - 4), (Wd, y0 - 4), (Wd, Hd), (0, Hd)], col)
    for _ in range(18):
        x, y = rnd(30, Wd - 30), rnd(1700, Hd - 40)
        s = rnd(0.5, 0.9)
        c.poly(rrect(x - 10 * s, y - 40 * s, x + 10 * s, y, 6), CREAM)
        cap = [(px, min(py, y - 34 * s)) for px, py in blob(x, y - 40 * s, 36 * s, 30 * s)]
        c.piece(cap, (226, 84, 92), lift=3)
        c.circle(x - 10 * s, y - 54 * s, 6 * s, CREAM)
    for _ in range(26):
        c.circle(rnd(0, Wd), rnd(200, 1400), rnd(3, 7), (255, 250, 200, 150))
    return c.finish(edge=0, shadow=False)


def cloud_sprite(s):
    c = Canvas(360, 200)
    cloud(c, 180, 110, s)
    return c.finish(edge=4, edge_color=WHITE, shadow_off=(3, 6), shadow_blur=5, shadow_alpha=0.12)


def world_card(kind):
    seed(700 + (kind == 'forest'))
    w, h = 880, 440
    src = bg_meadow() if kind == 'meadow' else bg_forest()
    src = src.resize((880, int(880 * src.height / src.width)), Image.LANCZOS)
    crop = src.crop((0, int(src.height * 0.38), 880, int(src.height * 0.38) + h))
    mask = Image.new('L', (w, h), 0)
    from PIL import ImageDraw as D
    D.Draw(mask).rounded_rectangle([0, 0, w - 1, h - 1], 50, fill=255)
    out = Image.new('RGBA', (w + 40, h + 40), (0, 0, 0, 0))
    card = Image.new('RGBA', (w, h), (0, 0, 0, 0))
    card.paste(crop, (0, 0), mask)
    out.alpha_composite(card, (20, 20))
    out = add_edge(out, 8, WHITE)
    out = add_shadow(out, (4, 8), 6, 0.3)
    return out


# ================================================================ app icon & store

def adaptive_bg(size=432):
    seed(808)
    c = Canvas(size, size)
    c.im = gradient(size * SS, size * SS, (255, 230, 155), (255, 245, 199))
    c.d = ImageDraw.Draw(c.im, "RGBA")
    s = size / 432
    c.ellipse(208*s, 203*s, 152*s, 148*s, (255, 243, 183), wob=0.02)
    c.poly([(0, 311*s), (90*s, 287*s), (220*s, 315*s), (340*s, 277*s),
            (size, 296*s), (size, size), (0, size)], (181, 204, 123))
    c.poly([(0, 363*s), (87*s, 335*s), (217*s, 370*s), (357*s, 326*s),
            (size, 341*s), (size, size), (0, size)], (126, 174, 104))
    for x, y in ((76, 117), (344, 133), (338, 201), (62, 265)):
        c.poly(round_star(x*s, y*s, 14*s, 5*s, n=4), (255, 248, 221))
    return c.finish(edge=0, shadow=False)


def icon_carrot():
    c = Canvas(170, 208)
    c.piece(blob(82, 95, 36, 55, wob=0.07, rot=-0.35), CARROT, lift=3)
    c.piece([(56, 116), (104, 142), (50, 190), (39, 181)], CARROT, lift=0)
    c.ellipse(70, 104, 12, 31, lighter(CARROT, 0.25), wob=0.02, rot=0.3)
    for x, y in [(72, 112), (67, 136), (57, 158)]:
        c.line([(x, y), (x+14, y+5)], CARROT_D, 2.8)
    for x, y, angle in [(98, 45, -0.5), (116, 44, 0.34), (131, 55, 0.88)]:
        c.ellipse(x, y, 12, 31, LEAF, wob=0.05, rot=angle, lift=2)
    return c.finish(edge=4, shadow_off=(2, 3), shadow_blur=3)


def mascot_layer(size, scale):
    im = Image.new("RGBA", (size, size))
    face = Canvas(420, 520)
    gen_rabbit.bunny_face(face, 210, 320)
    portrait = face.finish(edge=6, shadow_off=(4, 8), shadow_blur=5)
    portrait = portrait.crop(portrait.getbbox())
    portrait.thumbnail((round(size*scale*0.8), round(size*scale)), Image.LANCZOS)
    pos = (round(size*0.45 - portrait.width/2), round(size*0.51 - portrait.height/2))
    im.alpha_composite(portrait, pos)
    carrot = icon_carrot()
    carrot.thumbnail((round(size*scale*0.38), round(size*scale*0.48)), Image.LANCZOS)
    im.alpha_composite(carrot, (round(size*0.54), round(size*0.53)))
    return im


def app_icon(size=512):
    out = adaptive_bg(size)
    out.alpha_composite(mascot_layer(size, 0.76))
    return out


def adaptive_fg(size=432):
    return mascot_layer(size, 0.63)


def feature_graphic():
    w, h = 1024, 500
    bg = bg_meadow().resize((1024, int(1024 * 2340 / 1080)), Image.LANCZOS).crop((0, 980, 1024, 980 + h))
    im = bg.copy()
    lg = logo()
    lg.thumbnail((560, 300), Image.LANCZOS)
    im.alpha_composite(lg, (40, 100))
    face = Canvas(420, 520)
    gen_rabbit.bunny_face(face, 210, 320)
    fim = face.finish(edge=6, shadow_off=(4, 8), shadow_blur=5).resize((300, 372), Image.LANCZOS)
    im.alpha_composite(fim, (650, 90))
    import gen_board
    cim = gen_board.carrot(False).rotate(-20, resample=Image.BICUBIC, expand=True).resize((170, 170), Image.LANCZOS)
    im.alpha_composite(cim, (860, 300))
    return im.convert('RGB')


def main():
    os.makedirs(UI, exist_ok=True)
    os.makedirs(BG, exist_ok=True)
    os.makedirs(ICONS, exist_ok=True)
    os.makedirs(STORE, exist_ok=True)
    ui(panel(), '9s_70_panel')
    for k, col in BTN_COLORS.items():
        ui(button(col), '9s_64_btn_' + k)
        ui(round_button(col), 'round_' + k)
    ui(pill(INK, 225, stitch=False), '9s_46_toast')
    ui(pill(UI_CREAM), '9s_46_chip')
    ui(ribbon((140, 69, 52)), '9s_96_ribbon')
    glyphs = dict(back=g_back, next=g_next, pause=g_pause, play=g_play, undo=g_undo, reset=g_reset, replay=g_replay,
                  hint=g_hint, home=g_home, gear=g_gear, music=g_music, sound=g_sound, vibrate=g_vibrate, video=g_video,
                  cart=g_cart, wardrobe=g_wardrobe, close=g_close, check=g_check, shield=g_shield, info=g_info,
                  plus=g_plus, levels=g_levels, lock=g_lock, gift=g_gift)
    for k, fn in glyphs.items():
        ui(glyph(fn), 'ic_' + k)
    ui(coin(), 'coin')
    ui(star(True), 'star')
    ui(star(False), 'star_empty')
    ui(lock_icon(), 'lock')
    ui(gift_icon(), 'gift')
    ui(bulb_icon(), 'bulb')
    ui(undo_badge(), 'undo_badge')
    ui(video_badge(), 'video_badge')
    for st in ('done', 'open', 'current', 'locked'):
        ui(node(st), 'node_' + st)
    ui(path_dot(), 'path_dot')
    ui(logo(), 'logo')
    ui(world_card('meadow'), 'world_meadow')
    ui(world_card('forest'), 'world_forest')
    save(bg_meadow(), os.path.join(BG, 'bg_meadow.png'))
    save(bg_forest(), os.path.join(BG, 'bg_forest.png'))
    save(cloud_sprite(1.0), os.path.join(BG, 'cloud_0.png'))
    save(cloud_sprite(0.75), os.path.join(BG, 'cloud_1.png'))
    save(app_icon(512), os.path.join(ICONS, 'icon_512.png'))
    save(app_icon(192), os.path.join(ICONS, 'icon_192.png'))
    save(adaptive_bg(), os.path.join(ICONS, 'icon_adaptive_bg.png'))
    save(adaptive_fg(), os.path.join(ICONS, 'icon_adaptive_fg.png'))
    save(app_icon(512), os.path.join(STORE, 'icon_512.png'))
    feature_graphic().save(os.path.join(STORE, 'feature_graphic_1024x500.png'))


if __name__ == '__main__':
    main()
