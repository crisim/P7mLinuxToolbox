# SPDX-License-Identifier: MIT
# Copyright (c) 2026 Cristian Antonioli (crisim)
"""Regenerate the Home banner PNGs from the toolbar logo PNGs.

The banners are a beige/graphite diagonal gradient with a soft glow and the
same lockup used in the toolbar (``logo-light.png`` / ``logo-dark.png``) on
the right side. Run from the repository root::

    python scripts/make-banners.py

Requires Pillow (``python -m pip install pillow``).
"""
from __future__ import annotations

from pathlib import Path
from PIL import Image, ImageDraw, ImageFilter

ASSETS = Path(__file__).resolve().parent.parent / "src" / "P7mLinuxToolbox.Gui" / "Assets"
W, H = 1800, 460


def lerp(a: tuple[int, int, int], b: tuple[int, int, int], t: float) -> tuple[int, int, int]:
    return tuple(int(round(a[i] + (b[i] - a[i]) * t)) for i in range(3))


def gradient(size: tuple[int, int], top_left: tuple[int, int, int], bottom_right: tuple[int, int, int]) -> Image.Image:
    w, h = size
    im = Image.new("RGB", size)
    px = im.load()
    assert px is not None
    denom = (w - 1) + (h - 1)
    for y in range(h):
        for x in range(w):
            px[x, y] = lerp(top_left, bottom_right, (x + y) / denom)
    return im.convert("RGBA")


def radial_glow(size: tuple[int, int], center: tuple[int, int], radius: int,
                color: tuple[int, int, int], max_alpha: int) -> Image.Image:
    mask = Image.new("L", size, 0)
    d = ImageDraw.Draw(mask)
    cx, cy = center
    d.ellipse((cx - radius, cy - radius, cx + radius, cy + radius), fill=max_alpha)
    mask = mask.filter(ImageFilter.GaussianBlur(radius * 0.55))
    layer = Image.new("RGBA", size, color + (0,))
    layer.putalpha(mask)
    return layer


def build(theme: str) -> None:
    if theme == "light":
        top_left = (251, 247, 240)
        bottom_right = (237, 225, 210)
        glow = (255, 253, 249)
        logo = "logo-light.png"
    else:
        top_left = (29, 35, 42)
        bottom_right = (19, 24, 30)
        glow = (42, 51, 61)
        logo = "logo-dark.png"

    base = gradient((W, H), top_left, bottom_right)
    base = Image.alpha_composite(base, radial_glow((W, H), (1500, 225), 380, glow, 70))

    mark = Image.open(ASSETS / logo).convert("RGBA")
    target_w = 680
    target_h = round(mark.height * target_w / mark.width)
    mark = mark.resize((target_w, target_h), Image.LANCZOS)
    x = 1760 - target_w
    y = (H - target_h) // 2
    base.alpha_composite(mark, (x, y))

    out = ASSETS / f"banner-{theme}.png"
    base.convert("RGBA").save(out, optimize=True)
    print(out, base.size, "logo at", x, y, target_w, target_h)


if __name__ == "__main__":
    for theme in ("light", "dark"):
        build(theme)
