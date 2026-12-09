"""Turns the frames from Tools/render_sprites.py into pixel-art frames in Resources/Images.

    python Tools/pixelate_sprites.py <raw output folder>

Each sprite gets one small palette shared by all its frames (so colours do not flicker
between frames), hard alpha, a dark outline, and a 4x nearest-neighbour upscale.
Output: <sprite>_<frame>.png, e.g. hole_00.png ... hole_18.png.
"""
import sys
from pathlib import Path

from PIL import Image

OUT = Path(__file__).resolve().parent.parent / "Resources" / "Images"
SCALE = 4
COLOURS = {"hole": 7, "dust": 4, "trophy": 10}
OUTLINE = (18, 18, 18, 255)


def hard_alpha(img):
    px = img.load()
    for y in range(img.height):
        for x in range(img.width):
            r, g, b, a = px[x, y]
            px[x, y] = (r, g, b, 255) if a >= 110 else (0, 0, 0, 0)
    return img


def outline(img):
    """Draws a 1 px dark line on the transparent pixels that touch the shape."""
    src = img.copy().load()
    px = img.load()
    for y in range(img.height):
        for x in range(img.width):
            if src[x, y][3]:
                continue
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                nx, ny = x + dx, y + dy
                if 0 <= nx < img.width and 0 <= ny < img.height and src[nx, ny][3]:
                    px[x, y] = OUTLINE
                    break
    return img


def pixelate(name, frames):
    frames = [hard_alpha(f.convert("RGBA")) for f in frames]
    # one palette for the whole animation, taken from all frames side by side
    w, h = frames[0].size
    strip = Image.new("RGB", (w * len(frames), h))
    for i, f in enumerate(frames):
        strip.paste(f.convert("RGB"), (i * w, 0))
    palette = strip.quantize(COLOURS[name] + 1, method=Image.Quantize.MEDIANCUT)
    for i, f in enumerate(frames):
        rgb = f.convert("RGB").quantize(palette=palette, dither=Image.Dither.NONE).convert("RGBA")
        rgb.putalpha(f.getchannel("A"))
        out = outline(rgb)
        out.resize((w * SCALE, h * SCALE), Image.NEAREST).save(OUT / f"{name}_{i:02d}.png")
    print(f"{name}: {len(frames)} frames, {w * SCALE}x{h * SCALE}")


if __name__ == "__main__":
    raw = Path(sys.argv[1])
    for name in COLOURS:
        pixelate(name, [Image.open(p) for p in sorted((raw / name).glob("*.png"))])
