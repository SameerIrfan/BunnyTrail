"""Eight additional world themes in the same Paper & Felt style (tiles, board frame, wall decorations,
background, world card) plus the ice block sprite."""
import math
import zlib
import os
import sys

import numpy as np
from PIL import Image

sys.path.insert(0, os.path.dirname(__file__))
from papercraft import *  # noqa
import gen_board as gb
import gen_ui as gu

BOARD = gb.ROOT
BG = gu.BG
UI = gu.UI

# name: (tile light, tile dark, board base, stitch, flowers?, sky top, sky bottom, hills (far, mid, near), accent)
THEMES = {
    'mushroom': ((214, 200, 232), (200, 186, 222), (122, 96, 160), (210, 190, 240), False,
                 (236, 196, 226), (252, 236, 222), ((210, 180, 226), (190, 160, 214), (170, 140, 200)), (240, 120, 150)),
    'autumn': ((236, 196, 120), (226, 182, 104), (172, 104, 56), (250, 214, 160), False,
               (250, 196, 140), (255, 236, 200), ((236, 170, 100), (222, 140, 80), (200, 116, 70)), (220, 90, 50)),
    'frozen': ((236, 244, 250), (222, 234, 244), (120, 156, 196), (220, 236, 250), False,
               (170, 208, 236), (232, 244, 252), ((214, 230, 244), (200, 220, 240), (236, 244, 250)), (150, 200, 240)),
    'orchard': ((190, 226, 150), (176, 214, 134), (96, 150, 96), (214, 240, 180), True,
                (250, 214, 226), (255, 244, 236), ((200, 230, 170), (180, 216, 150), (164, 204, 132)), (246, 170, 196)),
    'beach': ((246, 226, 176), (238, 214, 160), (196, 150, 96), (255, 240, 200), False,
              (130, 206, 236), (230, 246, 250), ((110, 190, 214), (90, 170, 200), (246, 226, 176)), (90, 190, 200)),
    'night': ((86, 120, 140), (76, 108, 128), (40, 56, 92), (120, 150, 200), False,
              (36, 44, 88), (88, 96, 150), ((60, 70, 120), (50, 82, 110), (44, 96, 104)), (255, 226, 130)),
    'candy': ((250, 214, 226), (244, 200, 216), (196, 110, 160), (255, 230, 240), False,
              (200, 230, 250), (255, 236, 246), ((250, 200, 220), (220, 236, 200), (250, 214, 226)), (120, 200, 210)),
    'kingdom': ((174, 214, 120), (160, 202, 104), (150, 92, 150), (236, 210, 120), True,
                (160, 200, 240), (236, 240, 250), ((190, 220, 150), (170, 206, 130), (150, 192, 112)), (246, 140, 52)),
}


def out_board(im, name):
    save(im, os.path.join(BOARD, name + '.png'))


# ------------------------------------------------------------------ tiles

def tile(theme, v):
    light, dark, base, stitch, flowers, *_ = THEMES[theme]
    seed((zlib.crc32(theme.encode())) % 1000 + v)
    c = Canvas(192, 192)
    col = light if v % 2 == 0 else dark
    c.poly([(0, 0), (192, 0), (192, 192), (0, 192)], col)
    for _ in range(8):
        x, y = rnd(18, 174), rnd(22, 178)
        d = darker(col, 0.9)
        if theme == 'frozen':
            c.circle(x, y, rnd(2, 4), (255, 255, 255, 200))
        elif theme == 'beach':
            c.circle(x, y, rnd(2, 3), darker(col, 0.85))
        elif theme == 'candy':
            c.line([(x, y), (x + 8, y + 3)], [(255, 255, 255), (150, 210, 230), (255, 230, 120)][int(rnd(0, 2.99))], 3)
        elif theme == 'night':
            c.circle(x, y, rnd(1.5, 3), (255, 240, 170, int(rnd(60, 160))))
        else:
            c.line([(x, y), (x - rnd(2, 5), y - rnd(9, 14))], d, 2.6)
    if flowers and v in (1, 2):
        x, y = rnd(30, 162), rnd(30, 162)
        for k in range(5):
            a = k * 2 * math.pi / 5
            c.circle(x + 6 * math.cos(a), y + 6 * math.sin(a), 4.6, THEMES[theme][8])
        c.circle(x, y, 3.4, (250, 200, 80))
    if theme == 'autumn' and v in (1, 3):
        for _ in range(2):
            c.poly(blob(rnd(30, 162), rnd(30, 162), 9, 5, rot=rnd(0, 3)), [(220, 90, 50), (240, 170, 60)][int(rnd(0, 1.99))])
    c.line([(1, 1), (191, 1), (191, 191), (1, 191), (1, 1)], (255, 255, 255, 34), 2.0, caps=False)
    return c.finish(edge=0, shadow=False)


# ------------------------------------------------------------------ decorations (3 per theme)

def shadow_ellipse(c, cx, y, w):
    c.ellipse(cx, y, w, w * 0.24, (40, 30, 20, 55), wob=0.05)


def mush(c, cx, base, cap_col, s=1.0, dots=CREAM):
    stem = rrect(cx - 26 * s, base - 100 * s, cx + 26 * s, base, 20 * s, wob=0.8)
    c.piece(stem, CREAM)
    cap = [(px, min(py, base - 88 * s)) for px, py in blob(cx, base - 102 * s, 86 * s, 74 * s)]
    c.piece(cap, cap_col, lift=4)
    for dx, dy, r in [(-40, -130, 12), (6, -156, 16), (46, -122, 11)]:
        c.ellipse(cx + dx * s, base + dy * s, r * s, r * s * 0.85, dots, wob=0.08)


def deco(theme, i):
    seed((zlib.crc32(theme.encode())) % 977 + i * 31)
    c = Canvas(240, 300)
    cx, base = 120, 270
    shadow_ellipse(c, cx, base - 4, 78)
    if theme == 'mushroom':
        cols = [(150, 120, 220), (100, 170, 230), (240, 190, 70)]
        mush(c, cx, base, cols[i], 1.05)
        if i == 1:
            mush(c, cx + 62, base, (240, 120, 150), 0.5)
    elif theme == 'autumn':
        if i == 2:
            # pumpkin patch
            for dx, s in [(-30, 1.0), (40, 0.75)]:
                for k in (-1, 0, 1):
                    c.ellipse(cx + dx + k * 22 * s, base - 40 * s, 30 * s, 40 * s, (240, 140, 50) if k else (250, 160, 60), lift=2)
                c.line([(cx + dx, base - 78 * s), (cx + dx + 6, base - 96 * s)], (110, 140, 60), 6)
        else:
            trunk = [(cx - 15, base), (cx - 11, base - 80), (cx + 11, base - 80), (cx + 15, base)]
            c.piece(trunk, WOOD_D)
            cols = [(232, 120, 60), (246, 176, 70)] if i == 0 else [(214, 84, 70), (240, 130, 80)]
            c.ellipse(cx, base - 136, 96, 80, cols[0], lift=3)
            c.ellipse(cx - 8, base - 176, 70, 56, cols[1], lift=3)
            c.stitch([(cx - 50, base - 150), (cx, base - 170), (cx + 50, base - 150)], lighter(cols[1], 0.5), w=2.2)
    elif theme == 'frozen':
        if i == 0:
            c.piece([(cx - 12, base), (cx - 10, base - 34), (cx + 10, base - 34), (cx + 12, base)], WOOD_D)
            for k, (w, y) in enumerate([(92, base - 30), (74, base - 96), (54, base - 156)]):
                tri = gb.rrect_tri([(cx - w, y), (cx, y - 104), (cx + w, y)])
                c.piece(wobble_pts(tri, 1.2), [(70, 120, 110), (84, 136, 124), (100, 150, 140)][k], lift=3)
                c.poly(wobble_pts(gb.rrect_tri([(cx - w * 0.6, y - 60), (cx, y - 104), (cx + w * 0.6, y - 60)]), 0.8), WHITE)
        elif i == 1:
            c.ellipse(cx, base - 50, 62, 52, WHITE, lift=3)
            c.ellipse(cx, base - 130, 44, 40, WHITE, lift=3)
            c.circle(cx - 14, base - 138, 5, INK)
            c.circle(cx + 12, base - 138, 5, INK)
            c.poly([(cx, base - 128), (cx + 30, base - 122), (cx, base - 118)], CARROT)
            c.piece(rrect(cx - 46, base - 100, cx + 46, base - 82, 8), UI_RED, lift=1)
        else:
            for dx, h in [(-40, 120), (0, 170), (38, 110)]:
                pts = [(cx + dx - 26, base), (cx + dx - 18, base - h + 30), (cx + dx, base - h), (cx + dx + 18, base - h + 30), (cx + dx + 26, base)]
                c.piece(wobble_pts(gb.rrect_poly(pts, 6), 0.5), (180, 220, 246), lift=3)
                c.line([(cx + dx - 6, base - 20), (cx + dx - 4, base - h + 50)], WHITE, 4)
    elif theme == 'orchard':
        trunk = [(cx - 15, base), (cx - 11, base - 84), (cx + 11, base - 84), (cx + 15, base)]
        c.piece(trunk, WOOD_D)
        if i == 2:
            c.ellipse(cx, base - 140, 94, 80, LEAF, lift=3)
            c.ellipse(cx + 6, base - 176, 66, 52, lighter(LEAF, 0.2), lift=3)
            for _ in range(7):
                c.circle(cx + rnd(-70, 70), base - rnd(100, 200), 10, UI_RED)
        else:
            pink = [(246, 176, 200), (250, 206, 220)]
            c.ellipse(cx, base - 140, 98, 80, pink[0], lift=3)
            c.ellipse(cx - 10, base - 180, 70, 56, pink[1], lift=3)
            for _ in range(8):
                x, y = cx + rnd(-70, 70), base - rnd(100, 210)
                for k in range(5):
                    a = k * 2 * math.pi / 5
                    c.circle(x + 5 * math.cos(a), y + 5 * math.sin(a), 4, WHITE)
    elif theme == 'beach':
        if i == 0:
            pts = []
            for k in range(12):
                t = k / 11
                pts.append((cx - 8 + 30 * t * t, base - 180 * t))
            c.line(pts, (186, 130, 80), 18)
            top = pts[-1]
            for ang in (-160, -120, -60, -20, 200):
                a = math.radians(ang)
                tip = (top[0] + 90 * math.cos(a), top[1] + 50 * math.sin(a) + 20)
                c.piece(blob((top[0] + tip[0]) / 2, (top[1] + tip[1]) / 2, 50, 14, rot=a), (90, 170, 90), lift=2)
        elif i == 1:
            c.ellipse(cx, base - 50, 86, 56, (190, 180, 170), lift=3)
            c.ellipse(cx - 20, base - 72, 40, 22, (214, 206, 196), wob=0.06)
            c.poly(round_star(cx + 40, base - 40, 22, 10), (246, 140, 110))
            c.poly(blob(cx - 40, base - 30, 14, 10), (255, 236, 220))
        else:
            c.line([(cx, base), (cx, base - 170)], (230, 230, 230), 8)
            for k in range(4):
                a0 = -180 + k * 45
                c.piece([(cx, base - 190), (cx + 100 * math.cos(math.radians(a0)), base - 150 + 40 * math.sin(math.radians(a0))),
                         (cx + 100 * math.cos(math.radians(a0 + 45)), base - 150 + 40 * math.sin(math.radians(a0 + 45)))],
                        [UI_RED, WHITE, UI_BLUE, UI_YELLOW][k], lift=2)
    elif theme == 'night':
        if i == 0:
            c.line([(cx, base), (cx, base - 150)], (60, 60, 80), 10)
            c.circle(cx, base - 170, 34, (255, 226, 130, 120))
            c.circle(cx, base - 170, 22, (255, 240, 180))
            c.piece(rrect(cx - 28, base - 200, cx + 28, base - 190, 4), (60, 60, 80), lift=1)
        elif i == 1:
            c.ellipse(cx, base - 70, 90, 70, (40, 90, 96), lift=3)
            c.ellipse(cx - 20, base - 110, 56, 44, (52, 108, 110), lift=3)
            for _ in range(8):
                x, y = cx + rnd(-80, 80), base - rnd(40, 160)
                c.circle(x, y, 7, (255, 236, 140, 90))
                c.circle(x, y, 3, (255, 250, 200))
        else:
            trunk = [(cx - 14, base), (cx - 10, base - 80), (cx + 10, base - 80), (cx + 14, base)]
            c.piece(trunk, (70, 60, 70))
            c.ellipse(cx, base - 140, 94, 80, (54, 76, 120), lift=3)
            c.ellipse(cx - 6, base - 180, 66, 50, (70, 92, 140), lift=3)
            c.circle(cx + 30, base - 160, 6, (255, 240, 170))
    elif theme == 'candy':
        if i == 0:
            c.line([(cx, base), (cx, base - 130)], WHITE, 10)
            c.circle(cx, base - 170, 56, (240, 120, 170))
            for r, col in [(44, WHITE), (32, (240, 120, 170)), (20, WHITE), (8, (240, 120, 170))]:
                c.circle(cx, base - 170, r, col)
        elif i == 1:
            pts = [(cx + 20, base)] + [(cx + 20, base - 120)] + [(cx + 20 - 36 + 36 * math.cos(math.radians(a)), base - 120 - 36 * math.sin(math.radians(a))) for a in range(0, 181, 15)]
            c.line(pts, WHITE, 20)
            for k in range(0, len(pts) - 1, 2):
                c.line([pts[k], pts[k + 1]], UI_RED, 20, caps=False)
            c.ellipse(cx - 50, base - 30, 34, 26, (150, 210, 220), lift=2)
        else:
            c.piece([(cx - 60, base), (cx - 70, base - 80), (cx + 70, base - 80), (cx + 60, base)], (230, 170, 120), lift=2)
            for k in range(-2, 3):
                c.line([(cx + k * 24, base - 6), (cx + k * 26, base - 74)], (210, 140, 100), 3)
            c.ellipse(cx, base - 110, 86, 50, (255, 236, 246), lift=3)
            c.circle(cx, base - 160, 16, UI_RED)
    elif theme == 'kingdom':
        if i == 0:
            c.piece(rrect(cx - 50, base - 170, cx + 50, base, 6), (214, 206, 196), lift=3)
            for k in range(-2, 3):
                c.poly(rrect(cx + k * 22 - 8, base - 190, cx + k * 22 + 8, base - 168, 3), (214, 206, 196))
            c.poly(rrect(cx - 16, base - 70, cx + 16, base, 14), (110, 80, 70))
            c.line([(cx, base - 190), (cx, base - 250)], WOOD_D, 5)
            c.poly([(cx, base - 250), (cx + 50, base - 236), (cx, base - 222)], CARROT)
        elif i == 1:
            c.ellipse(cx, base - 70, 92, 70, LEAF_D, lift=3)
            c.poly(rrect(cx - 92, base - 80, cx + 92, base - 4, 30), LEAF_D)
            c.piece([(cx - 20, base - 150), (cx + 20, base - 150), (cx + 20, base - 60), (cx, base - 76), (cx - 20, base - 60)], (150, 92, 150), lift=2)
            c.poly(round_star(cx, base - 118, 12, 5), UI_YELLOW)
        else:
            # royal rose topiary in a stone planter
            c.piece(rrect(cx - 44, base - 46, cx + 44, base, 8), (214, 206, 196), lift=2)
            c.line([(cx, base - 46), (cx, base - 110)], WOOD_D, 10)
            c.ellipse(cx, base - 160, 74, 66, LEAF_D, lift=3)
            c.ellipse(cx - 8, base - 176, 52, 44, LEAF, lift=2)
            for _ in range(7):
                x, y = cx + rnd(-56, 56), base - rnd(118, 210)
                c.circle(x, y, 10, (200, 60, 110))
                c.circle(x - 2, y - 2, 4, (240, 130, 170))
    return c.finish(edge=4)


# ------------------------------------------------------------------ backgrounds

def background(theme):
    light, dark, base, stitch, flowers, sky_t, sky_b, hills, accent = THEMES[theme]
    seed((zlib.crc32(theme.encode())) % 811)
    Wd, Hd = 1080, 2340
    c = Canvas(Wd, Hd)
    c.im = gu.gradient(Wd * SS, Hd * SS, sky_t, sky_b)
    from PIL import ImageDraw as D
    c.d = D.Draw(c.im, 'RGBA')
    if theme == 'night':
        for _ in range(70):
            c.circle(rnd(0, Wd), rnd(0, 1300), rnd(2, 5), (255, 250, 220, int(rnd(120, 255))))
        c.circle(820, 300, 90, (255, 246, 210))
        c.circle(850, 280, 80, sky_t)
    elif theme in ('frozen',):
        for _ in range(60):
            c.circle(rnd(0, Wd), rnd(0, 2200), rnd(3, 7), (255, 255, 255, 200))
    else:
        c.circle(860, 260, 86, (255, 236, 160))
        c.circle(860, 260, 66, (255, 246, 196))
    if theme not in ('night',):
        for cx, cy, s in [(220, 320, 1.1), (680, 560, 0.85)]:
            gu.cloud(c, cx, cy, s)
    gu.hill_band(c, 1180, 60, hills[0], Wd, Hd, 0.7, lighter(hills[0], 0.35))
    if theme == 'mushroom':
        for _ in range(7):
            mush(c, rnd(40, Wd - 40), rnd(1180, 1260), [(150, 120, 220), (240, 120, 150), (100, 170, 230)][int(rnd(0, 2.99))], rnd(0.6, 1.0))
    elif theme == 'kingdom':
        x0 = 540
        c.piece(rrect(x0 - 160, 900, x0 + 160, 1200, 8), (220, 212, 204), lift=5)
        for dx in (-160, 160):
            c.piece(rrect(x0 + dx - 50, 820, x0 + dx + 50, 1200, 6), (210, 202, 194), lift=4)
            c.piece([(x0 + dx - 60, 830), (x0 + dx, 740), (x0 + dx + 60, 830)], (150, 92, 150), lift=3)
        c.poly(rrect(x0 - 40, 1080, x0 + 40, 1200, 40), (110, 80, 70))
    elif theme == 'beach':
        c.poly([(0, 1200), (Wd, 1200), (Wd, 1500), (0, 1500)], hills[0])
        for k in range(6):
            c.arc(rnd(60, Wd - 60), rnd(1240, 1460), 24, 200, 340, lighter(hills[0], 0.5), 5)
    else:
        for _ in range(8):
            x = rnd(40, Wd - 40)
            tc = rnd(1110, 1180)
            c.line([(x, tc + 40), (x, tc)], darker(hills[1], 0.6), 8)
            c.ellipse(x, tc - 20, 30, 36, darker(hills[1], 0.85), wob=0.05)
    gu.hill_band(c, 1500, 70, hills[1], Wd, Hd, 1.9, lighter(hills[1], 0.3))
    gu.hill_band(c, 1860, 50, hills[2], Wd, Hd, 3.1, lighter(hills[2], 0.3) if theme != 'night' else (90, 130, 140))
    for _ in range(34):
        x, y = rnd(20, Wd - 20), rnd(1580, Hd - 20)
        if theme == 'frozen':
            c.circle(x, y, rnd(3, 6), WHITE)
        elif theme == 'night':
            c.circle(x, y, 7, (255, 236, 140, 80)); c.circle(x, y, 3, (255, 250, 200))
        elif theme == 'beach':
            c.poly(round_star(x, y, 10, 4), (246, 160, 130))
        else:
            for k in range(5):
                a = k * 2 * math.pi / 5
                c.circle(x + 8 * math.cos(a), y + 8 * math.sin(a), 6, [WHITE, accent, (255, 226, 120)][int(rnd(0, 2.99))])
    return c.finish(edge=0, shadow=False)


def world_card(theme, bg):
    w, h = 880, 440
    src = bg.resize((880, int(880 * bg.height / bg.width)), Image.LANCZOS)
    crop = src.crop((0, int(src.height * 0.38), 880, int(src.height * 0.38) + h))
    mask = Image.new('L', (w, h), 0)
    from PIL import ImageDraw as D
    D.Draw(mask).rounded_rectangle([0, 0, w - 1, h - 1], 50, fill=255)
    out = Image.new('RGBA', (w + 40, h + 40), (0, 0, 0, 0))
    card = Image.new('RGBA', (w, h), (0, 0, 0, 0))
    card.paste(crop, (0, 0), mask)
    out.alpha_composite(card, (20, 20))
    out = add_edge(out, 8, WHITE)
    return add_shadow(out, (4, 8), 6, 0.3)


def ice_block():
    seed(901)
    c = Canvas(240, 240)
    s0, s1 = 42, 198
    c.piece(rrect(s0, s0 + 6, s1, s1, 26, wob=0.8), (150, 200, 236), lift=4)
    c.poly(rrect(s0 + 10, s0 + 10, s1 - 10, s1 - 16, 20, wob=0.6), (196, 230, 250))
    c.poly([(s0 + 24, s0 + 70), (s0 + 70, s0 + 24), (s0 + 92, s0 + 24), (s0 + 24, s0 + 92)], (240, 250, 255))
    c.poly([(s1 - 50, s1 - 30), (s1 - 30, s1 - 50), (s1 - 24, s1 - 40), (s1 - 40, s1 - 24)], (240, 250, 255))
    c.stitch(rrect(s0 + 14, s0 + 14, s1 - 14, s1 - 20, 16), WHITE, w=2.4, dash=7, gap=6, closed=True)
    return c.finish(edge=4)


def main():
    out_board(ice_block(), 'ice')
    for t in THEMES:
        for v in range(4):
            out_board(tile(t, v), 'tile_%s_%d' % (t, v))
        out_board(gb.board_base(t, THEMES[t][2], THEMES[t][3]), '9s_70_board_' + t)
        for i in range(3):
            out_board(deco(t, i), 'deco_%s_%d' % (t, i))
        bg = background(t)
        save(bg, os.path.join(BG, 'bg_' + t + '.png'))
        save(world_card(t, bg), os.path.join(UI, 'world_' + t + '.png'))
        print('theme', t)


if __name__ == '__main__':
    main()
