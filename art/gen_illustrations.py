"""Prepare the original paper illustrations for Unity and the store listing."""
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont, ImageOps

from papercraft import Canvas, add_shadow, blob, rrect, save, seed

HERE = Path(__file__).resolve().parent
SOURCE = HERE / "illustrations"
PROJECT = HERE.parent / "BunnyTrail/Assets/_Project"
ART = PROJECT / "Resources/Art"
STORE = HERE.parent / "store"
FONT = PROJECT / "Resources/Fonts/BreeSerif-Regular.ttf"
LANCZOS = Image.Resampling.LANCZOS
PAPER = "#FFF7E4"


def atlas(name, rows, keys):
    """Extract independent pictures using the painted boundaries of the atlas."""
    image = Image.open(SOURCE / name).convert("RGB")
    col = (0, image.width // 2, image.width)
    for i, key in enumerate(keys):
        row, side = divmod(i, 2)
        box = (col[side] + 2, rows[row] + 2, col[side + 1] - 2, rows[row + 1] - 2)
        yield key, image.crop(box)


def postcard(source, size, radius, border=7, center=(0.5, 0.5)):
    """Illustrated card with a warm hand-cut edge and a shallow paper shadow."""
    w, h = size
    im = Image.new("RGBA", size)
    draw = ImageDraw.Draw(im)
    draw.rounded_rectangle((8, 6, w - 9, h - 11), radius, fill=PAPER)
    inset = 8 + border
    crop = ImageOps.fit(source, (w - 2 * inset, h - 2 * inset - 2), LANCZOS, centering=center)
    mask = Image.new("L", crop.size)
    ImageDraw.Draw(mask).rounded_rectangle((0, 0, crop.width - 1, crop.height - 1),
                                          radius - border, fill=255)
    im.paste(crop, (inset, inset - 2), mask)
    return add_shadow(im, (0, 4), 4, 0.25)


def garden_mound():
    seed(1301)
    c = Canvas(800, 280)
    c.ellipse(400, 210, 350, 56, (44, 79, 46, 105), wob=0.09)
    c.piece(blob(400, 165, 375, 84, wob=0.045), (99, 135, 78), lift=6)
    c.piece(blob(400, 145, 371, 79, wob=0.043), (144, 177, 94), lift=3)
    c.piece(blob(395, 135, 363, 65, wob=0.03), (189, 208, 116), lift=2)
    c.ellipse(412, 130, 238, 40, (209, 222, 138), wob=0.06)
    for x, y, scale in ((110, 130, 1.1), (170, 177, 0.75), (640, 177, 1.05), (704, 127, 0.86)):
        c.ellipse(x, y, 25*scale, 10*scale, (122, 161, 81), wob=0.05, rot=-0.24)
        c.ellipse(x+14, y-8, 12*scale, 19*scale, (134, 165, 79), wob=0.035, rot=0.55)
        for dx, dy in ((-7,0),(7,0),(0,-7),(0,7)):
            c.circle(x+20+dx*scale, y-12+dy*scale, 5.6*scale, (255, 247, 224))
        c.circle(x+20, y-12, 4.2*scale, (236, 170, 65))
    return c.finish(edge=2.8, edge_color=(249, 234, 174), shadow_off=(0, 4))


def make_store():
    src = Image.open(SOURCE / "store-cover.png").convert("RGB")
    im = ImageOps.fit(src, (1024, 500), LANCZOS).convert("RGBA")
    logo = Image.open(ART / "UI/logo.png").convert("RGBA")
    logo.thumbnail((466, 268), LANCZOS)
    im.alpha_composite(logo, (46, 43))
    f = ImageFont.truetype(FONT, 26)
    ImageDraw.Draw(im).text((278, 316), "Clear the Way. Find the Carrot.", "#294E37", font=f, anchor="mm")
    im.convert("RGB").save(STORE / "feature_graphic_1024x500.png", optimize=True)
    icon = Image.open(PROJECT / "Icons/icon_512.png").convert("RGB")
    icon.save(STORE / "icon_512.png", optimize=True)


def optimize_game_background(key):
    # Match the game's texture import ceiling and drop the opaque alpha channel.
    path = ART / "Bg" / f"bg_{key}.png"
    with Image.open(path) as source:
        background = source.convert("RGB")
    background.thumbnail((960, 2048), LANCZOS)
    background.save(path, optimize=True)


def main():
    home = Image.open(SOURCE / "home-meadow.png").convert("RGB")
    home.save(ART / "Bg/bg_menu.png", optimize=True)
    save(garden_mound(), ART / "Board/menu_mound.png")
    tiles = dict(atlas("worlds-meadow-to-orchard.png", (0, 416, 832, 1254),
                       ("meadow", "forest", "mushroom", "autumn", "frozen", "orchard")))
    tiles.update(atlas("worlds-shore-to-kingdom.png", (0, 413, 819, 1254),
                       ("beach", "night", "candy", "kingdom", "closet", "victory")))
    for key, image in tiles.items():
        if key not in ("closet", "victory"):
            save(postcard(image, (920, 492), 55), ART / "UI" / f"world_{key}.png")
            optimize_game_background(key)
    save(postcard(tiles["victory"], (660, 300), 39, center=(0.5, 0.42)),
         ART / "UI/victory_illustration.png")
    patch = ImageOps.fit(tiles["closet"], (218, 218), LANCZOS, centering=(0.47, 0.55))
    save(postcard(patch, (236, 236), 118, border=5), ART / "UI/closet_patch.png")
    make_store()


if __name__ == "__main__":
    main()
