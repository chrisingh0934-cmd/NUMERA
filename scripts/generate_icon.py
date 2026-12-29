#!/usr/bin/env python3
"""Generates the original NUMERA application icon (vector-style, multi-resolution ICO).

The mark is a geometric sigma with a decimal point: a mathematical summation symbol
paired with a precise point, set in a deep ink tile with the NUMERA mint accent.
Requires Pillow (pip install pillow). Usage: python scripts/generate_icon.py
"""
from __future__ import annotations

import io
import math
import struct
from pathlib import Path

from PIL import Image, ImageDraw, ImageFilter

ROOT = Path(__file__).resolve().parents[1]
DESKTOP_ASSETS = ROOT / "NUMERA.Desktop" / "Assets"
DOC_ASSETS = ROOT / "docs" / "assets"
ICO_SIZES = [16, 20, 24, 32, 40, 48, 64, 128, 256]
MASTER = 1024


def lerp(a: float, b: float, t: float) -> float:
    return a + (b - a) * t


def vertical_gradient(size: int, top: tuple[int, int, int], bottom: tuple[int, int, int]) -> Image.Image:
    image = Image.new("RGB", (1, size))
    pixels = image.load()
    for y in range(size):
        t = y / max(1, size - 1)
        pixels[0, y] = (
            round(lerp(top[0], bottom[0], t)),
            round(lerp(top[1], bottom[1], t)),
            round(lerp(top[2], bottom[2], t)),
        )
    return image.resize((size, size), Image.Resampling.NEAREST)


def diagonal_gradient(size: int, start: tuple[int, int, int], end: tuple[int, int, int]) -> Image.Image:
    # Build a small gradient along the diagonal, then scale up smoothly.
    small = 256
    image = Image.new("RGB", (small, small))
    pixels = image.load()
    for y in range(small):
        for x in range(small):
            t = (x + y) / (2 * (small - 1))
            pixels[x, y] = (
                round(lerp(start[0], end[0], t)),
                round(lerp(start[1], end[1], t)),
                round(lerp(start[2], end[2], t)),
            )
    return image.resize((size, size), Image.Resampling.BICUBIC)


def rounded_mask(size: int, box: tuple[int, int, int, int], radius: int) -> Image.Image:
    mask = Image.new("L", (size, size), 0)
    ImageDraw.Draw(mask).rounded_rectangle(box, radius=radius, fill=255)
    return mask


def rounded_ring(size: int, box: tuple[int, int, int, int], radius: int, width: int) -> Image.Image:
    mask = Image.new("L", (size, size), 0)
    ImageDraw.Draw(mask).rounded_rectangle(box, radius=radius, outline=255, width=width)
    return mask


def render_master() -> Image.Image:
    s = MASTER
    canvas = Image.new("RGBA", (s, s), (0, 0, 0, 0))

    # Soft drop shadow beneath the tile.
    shadow = Image.new("RGBA", (s, s), (0, 0, 0, 0))
    shadow_draw = ImageDraw.Draw(shadow)
    shadow_draw.rounded_rectangle((44, 62, s - 44, s - 26), radius=224, fill=(0, 0, 0, 150))
    shadow = shadow.filter(ImageFilter.GaussianBlur(22))
    canvas.alpha_composite(shadow)

    tile_box = (44, 36, s - 44, s - 44)
    tile_radius = 226
    tile_mask = rounded_mask(s, tile_box, tile_radius)

    # Deep ink tile with a gentle top-to-bottom gradient.
    bg = vertical_gradient(s, (30, 37, 46), (10, 13, 18)).convert("RGBA")

    # Faint mint glow in the upper-left for depth.
    glow = Image.new("RGBA", (s, s), (0, 0, 0, 0))
    glow_draw = ImageDraw.Draw(glow)
    glow_draw.ellipse((-180, -240, 620, 560), fill=(100, 226, 186, 26))
    glow = glow.filter(ImageFilter.GaussianBlur(120))
    bg.alpha_composite(glow)

    # A subtle inset ring, then composite the tile through its rounded mask.
    canvas.paste(bg, (0, 0), tile_mask)
    ring = rounded_ring(s, (52, 44, s - 52, s - 52), tile_radius - 8, 7)
    ring_color = Image.new("RGBA", (s, s), (126, 150, 168, 58))
    canvas.paste(ring_color, (0, 0), ring)

    # Top inner highlight line (one-pixel visual polish at large sizes).
    highlight = Image.new("RGBA", (s, s), (0, 0, 0, 0))
    hd = ImageDraw.Draw(highlight)
    hd.arc((76, 68, s - 76, s - 76), start=206, end=334, fill=(255, 255, 255, 34), width=9)
    highlight = highlight.filter(ImageFilter.GaussianBlur(5))
    canvas.alpha_composite(Image.composite(highlight, Image.new("RGBA", (s, s), (0, 0, 0, 0)), tile_mask))

    # Sigma mark geometry.
    stroke = 92
    points = [(694, 292), (300, 292), (518, 512), (300, 732), (694, 732)]

    mark_mask = Image.new("L", (s, s), 0)
    md = ImageDraw.Draw(mark_mask)
    md.line(points, fill=255, width=stroke, joint="curve")
    for px, py in (points[0], points[-1]):
        md.ellipse((px - stroke // 2, py - stroke // 2, px + stroke // 2, py + stroke // 2), fill=255)
    # Slightly sharper outer corners at the two top/bottom right endpoints.
    for px, py in ((points[0][0], points[0][1]), (points[-1][0], points[-1][1])):
        md.ellipse((px - stroke // 2, py - stroke // 2, px + stroke // 2, py + stroke // 2), fill=255)

    # Soft shadow behind the mark for separation from the tile.
    mark_shadow = mark_mask.filter(ImageFilter.GaussianBlur(18))
    shadow_fill = Image.new("RGBA", (s, s), (0, 0, 0, 120))
    canvas.paste(shadow_fill, (0, 18), mark_shadow)

    mint = diagonal_gradient(s, (142, 246, 216), (54, 199, 156)).convert("RGBA")
    canvas.paste(mint, (0, 0), mark_mask)

    # Inner light edge on the mint stroke.
    inner_light = Image.new("RGBA", (s, s), (255, 255, 255, 44))
    inner_mask = Image.new("L", (s, s), 0)
    imd = ImageDraw.Draw(inner_mask)
    imd.line([(x, y - 7) for x, y in points], fill=255, width=18, joint="curve")
    inner_mask = inner_mask.filter(ImageFilter.GaussianBlur(6))
    inner_mask = Image.composite(inner_mask, Image.new("L", (s, s), 0), mark_mask)
    canvas.alpha_composite(Image.composite(inner_light, Image.new("RGBA", (s, s), (0, 0, 0, 0)), inner_mask))

    # Off-white decimal point balances the sigma's open side.
    dot_x, dot_y, dot_r = 772, 512, 48
    dot_mask = Image.new("L", (s, s), 0)
    ImageDraw.Draw(dot_mask).ellipse((dot_x - dot_r, dot_y - dot_r, dot_x + dot_r, dot_y + dot_r), fill=255)
    dot_shadow = dot_mask.filter(ImageFilter.GaussianBlur(14))
    canvas.paste(Image.new("RGBA", (s, s), (0, 0, 0, 110)), (0, 12), dot_shadow)
    dot_gradient = vertical_gradient(s, (255, 255, 255), (224, 235, 240)).convert("RGBA")
    canvas.paste(dot_gradient, (0, 0), dot_mask)

    return canvas


def render_size(master: Image.Image, size: int) -> Image.Image:
    # Supersample small icons from the 4x master so strokes and corners stay crisp.
    scale = 4 if size <= 64 else 2
    working = master.resize((size * scale, size * scale), Image.Resampling.LANCZOS)
    return working.resize((size, size), Image.Resampling.LANCZOS)


def build_ico(master: Image.Image) -> bytes:
    frames = [render_size(master, size) for size in ICO_SIZES]
    header = struct.pack("<HHH", 0, 1, len(frames))
    entries = bytearray()
    blobs: list[bytes] = []
    offset = 6 + 16 * len(frames)
    for image in frames:
        buffer = io.BytesIO()
        image.save(buffer, format="PNG", optimize=True)
        png = buffer.getvalue()
        blobs.append(png)
        width = 0 if image.width >= 256 else image.width
        height = 0 if image.height >= 256 else image.height
        entries += struct.pack("<BBBBHHII", width, height, 0, 0, 1, 32, len(png), offset)
        offset += len(png)
    return header + bytes(entries) + b"".join(blobs)


def main() -> None:
    DESKTOP_ASSETS.mkdir(parents=True, exist_ok=True)
    DOC_ASSETS.mkdir(parents=True, exist_ok=True)
    master = render_master()
    ico_bytes = build_ico(master)
    (DESKTOP_ASSETS / "NUMERA.ico").write_bytes(ico_bytes)
    render_size(master, 512).save(DOC_ASSETS / "numera-icon-512.png", optimize=True)
    render_size(master, 256).save(DESKTOP_ASSETS / "NUMERA.png", optimize=True)
    # Preview sheet for documentation / visual review.
    sheet = Image.new("RGBA", (760, 620), (16, 19, 24, 255))
    preview_sizes = [256, 128, 64, 48, 32, 24, 16]
    x = 36
    for size in preview_sizes:
        icon = render_size(master, size)
        y = 48 + (256 - size) // 2
        sheet.alpha_composite(icon, (x, y))
        x += size + 28
        if x > 700:
            break
    light = Image.new("RGBA", (760, 220), (242, 243, 245, 255))
    sheet.paste(light, (0, 400))
    x = 36
    for size in preview_sizes:
        icon = render_size(master, size)
        y = 512 - size // 2
        sheet.alpha_composite(icon, (x, y - 100 + 100))
        x += size + 28
    sheet.save(DOC_ASSETS / "icon-preview-sheet.png", optimize=True)
    print(f"Wrote {DESKTOP_ASSETS / 'NUMERA.ico'} ({len(ico_bytes)} bytes, {len(ICO_SIZES)} frames)")
    print(f"Wrote {DOC_ASSETS / 'numera-icon-512.png'}")


if __name__ == "__main__":
    main()
