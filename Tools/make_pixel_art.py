"""Draws the game's pixel art into Resources/Images.

Every picture is drawn on a small grid, one cell per art pixel, then scaled up with
nearest-neighbour so the pixels stay square. Run again after changing a drawing:

    python Tools/make_pixel_art.py
"""
import math
import random
from pathlib import Path

from PIL import Image, ImageDraw

OUT = Path(__file__).resolve().parent.parent / "Resources" / "Images"

CLEAR = (0, 0, 0, 0)
WHITE = (255, 255, 255, 255)
STAR_DIM = (150, 150, 150, 255)
INK = (18, 18, 18, 255)          # outlines
HILL_FAR = (34, 34, 34, 255)
HILL_NEAR = (52, 52, 52, 255)
STONE = (78, 78, 78, 255)
STONE_LIGHT = (104, 104, 104, 255)
LID_SIDE_DARK = (66, 66, 66, 255)
LID_SIDE = (92, 92, 92, 255)
LID_TOP = (138, 138, 138, 255)
LID_TOP_LIGHT = (170, 170, 170, 255)
LID_GROOVE = (110, 110, 110, 255)
PIT = (8, 8, 8, 255)
PIT_WALL = (30, 30, 30, 255)


def canvas(w, h):
    return Image.new("RGBA", (w, h), CLEAR)


def save(img, name, scale):
    img.resize((img.width * scale, img.height * scale), Image.NEAREST).save(OUT / name)
    print(f"{name}: {img.width * scale}x{img.height * scale}")


def ellipse(img, cx, cy, rx, ry, color):
    """Fills the pixels whose centres fall inside the ellipse."""
    px = img.load()
    for y in range(img.height):
        for x in range(img.width):
            if ((x + 0.5 - cx) / rx) ** 2 + ((y + 0.5 - cy) / ry) ** 2 <= 1:
                px[x, y] = color


def rect(img, x0, y0, x1, y1, color):
    ImageDraw.Draw(img).rectangle((x0, y0, x1, y1), fill=color)


def dither_down(img, y0, y1):
    """Thins a band out to transparent with a checker pattern, so a picture fades into the page."""
    px = img.load()
    for y in range(y0, y1):
        keep = 1 - (y - y0) / max(1, y1 - y0)
        for x in range(img.width):
            if px[x, y][3] and ((x + y) % 2 == 1 or keep < 0.5) and (x * 7 + y * 3) % 5 >= keep * 5:
                px[x, y] = CLEAR


def crescent_star(img, ox, oy, color):
    """A small crescent and star, facing right, as on the Turkish flag."""
    ellipse(img, ox + 4, oy + 4.5, 4, 4.5, color)
    ellipse(img, ox + 5.3, oy + 4.5, 3.2, 3.6, CLEAR)
    for x, y in ((9, 4), (10, 3), (10, 4), (10, 5), (11, 4), (12, 4), (9, 6), (11, 6)):
        img.putpixel((ox + x, oy + y), color)


def lid():
    """A round iron lid seen from above at an angle, with a handle at the back."""
    img = canvas(44, 34)
    for dy, color in ((7, INK), (6, LID_SIDE_DARK), (4, INK), (3, LID_SIDE)):
        ellipse(img, 22, 16 + dy, 20, 10, color)
    ellipse(img, 22, 16, 20, 10, INK)
    ellipse(img, 22, 16, 19, 9, LID_TOP)
    ellipse(img, 22, 15, 16, 7, LID_GROOVE)
    ellipse(img, 22, 15.5, 15, 6.4, LID_TOP)
    ellipse(img, 17, 12, 7, 2.5, LID_TOP_LIGHT)       # light from the top left
    # handle: a small bracket on the back edge
    rect(img, 17, 3, 27, 7, INK)
    rect(img, 18, 4, 26, 5, STONE_LIGHT)
    rect(img, 18, 6, 19, 7, STONE_LIGHT)
    rect(img, 25, 6, 26, 7, STONE_LIGHT)
    return img


def pit():
    """The open hole: a stone rim around a dark shaft."""
    img = canvas(44, 34)
    ellipse(img, 22, 23, 21, 10.5, INK)
    ellipse(img, 22, 23, 20, 9.5, STONE)
    ellipse(img, 22, 21.5, 18, 7.5, STONE_LIGHT)
    ellipse(img, 22, 23, 16.5, 7, INK)
    ellipse(img, 22, 23.5, 15.5, 6.2, PIT_WALL)
    ellipse(img, 22, 24.5, 14, 5, PIT)
    return img


def ground_marks(img, y, rng):
    """Short dirt dashes around the base of a hole."""
    for _ in range(6):
        x = rng.choice([rng.randint(0, 6), rng.randint(37, 43)])
        rect(img, x, y, x + rng.randint(1, 3), y, STONE)


def sky():
    """Top of the page: stars, the crescent moon and a hill with a castle flying a flag."""
    rng = random.Random(7)
    img = canvas(110, 62)
    for _ in range(26):
        x, y = rng.randint(1, 108), rng.randint(1, 34)
        img.putpixel((x, y), WHITE if rng.random() < 0.4 else STAR_DIM)
    for x, y in ((14, 8), (70, 5), (48, 20)):
        for dx, dy in ((0, 0), (-1, 0), (1, 0), (0, -1), (0, 1)):
            img.putpixel((x + dx, y + dy), WHITE)
    ellipse(img, 96, 11, 5, 5, WHITE)                  # moon
    ellipse(img, 98.5, 9.5, 4.5, 4.5, CLEAR)

    def hill(base, amp, freq, phase, color):
        for x in range(img.width):
            top = int(base - amp * math.sin(x * freq + phase) - amp * 0.4 * math.sin(x * freq * 2.7 + phase))
            rect(img, x, top, x, img.height - 1, color)

    hill(50, 4, 0.06, 1.0, HILL_FAR)
    hill(55, 3, 0.09, 3.0, HILL_NEAR)
    # castle on the far hill
    cx, ground = 22, 45
    rect(img, cx - 9, ground - 8, cx + 9, ground + 4, HILL_NEAR)
    for tx in (cx - 9, cx + 6):                          # side towers with battlements
        rect(img, tx, ground - 13, tx + 3, ground, HILL_NEAR)
        img.putpixel((tx, ground - 14), HILL_NEAR)
        img.putpixel((tx + 2, ground - 14), HILL_NEAR)
    rect(img, cx - 2, ground - 18, cx + 2, ground, HILL_NEAR)   # keep
    for bx in range(cx - 2, cx + 3, 2):
        img.putpixel((bx, ground - 19), HILL_NEAR)
    rect(img, cx, ground - 27, cx, ground - 19, STONE_LIGHT)    # flag pole
    rect(img, cx + 1, ground - 27, cx + 5, ground - 24, STONE_LIGHT)
    img.putpixel((cx + 6, ground - 26), STONE_LIGHT)
    rect(img, cx - 1, ground - 6, cx + 1, ground - 3, INK)      # gate
    # a few trees on the near hill
    for tx in (74, 80, 88):
        rect(img, tx, 47, tx, 50, HILL_FAR)
        for i, w in enumerate((0, 1, 2, 1, 2, 3)):
            rect(img, tx - w, 40 + i, tx + w, 40 + i, HILL_FAR)
    dither_down(img, 54, 62)
    return img


def ruins():
    """Bottom of the page: rocks, a broken column and a ruined arch."""
    rng = random.Random(3)
    img = canvas(110, 40)
    for x in range(img.width):                           # ground
        top = int(28 + 1.5 * math.sin(x * 0.15) + math.sin(x * 0.41))
        rect(img, x, top, x, img.height - 1, HILL_FAR)
    for x0, w, h in ((4, 6, 5), (12, 3, 2), (60, 5, 3), (68, 3, 2), (40, 4, 2)):   # rocks
        rect(img, x0, 28 - h, x0 + w, 28, STONE)
        rect(img, x0 + 1, 28 - h, x0 + w - 2, 28 - h, STONE_LIGHT)
    # broken column, left
    rect(img, 20, 10, 25, 28, STONE)
    rect(img, 20, 10, 21, 28, STONE_LIGHT)
    for y in (14, 19, 24):
        rect(img, 20, y, 25, y, HILL_FAR)
    rect(img, 18, 27, 27, 28, STONE)
    for x in (22, 24):                                   # jagged break at the top
        img.putpixel((x, 9), STONE)
    rect(img, 30, 24, 33, 28, STONE)                     # fallen piece
    # ruined arch, right
    for px0 in (84, 100):
        rect(img, px0, 8, px0 + 4, 28, STONE)
        rect(img, px0, 8, px0 + 1, 28, STONE_LIGHT)
    for i in range(17):
        x = 86 + i
        y = int(8 - 5 * math.sin(math.pi * i / 16))
        if not 9 <= i <= 11:                             # the keystone has fallen out
            rect(img, x, y - 2, x, y + 1, STONE)
    rect(img, 92, 26, 96, 28, STONE)                     # keystone on the ground
    for _ in range(14):                                  # grass
        x = rng.randint(0, 108)
        img.putpixel((x, 27), HILL_NEAR)
        img.putpixel((x + 1, 26), HILL_NEAR)
    return img


def ornament():
    img = canvas(14, 9)
    crescent_star(img, 0, 0, WHITE)
    return img


if __name__ == "__main__":
    rng = random.Random(5)
    closed = lid()
    ground_marks(closed, 32, rng)
    save(closed, "pixel_lid.png", 4)
    opened = pit()
    ground_marks(opened, 32, rng)
    save(opened, "pixel_pit.png", 4)
    save(sky(), "pixel_sky.png", 4)
    save(ruins(), "pixel_ruins.png", 4)
    save(ornament(), "pixel_crescent.png", 3)
