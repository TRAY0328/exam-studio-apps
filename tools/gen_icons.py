#!/usr/bin/env python3
"""Generate every icon the EXAM STUDIO apps need from one vector-ish design.

Design (matches the web app favicon, web/icon.svg): a dark rounded square,
three light bars (the "notes"), and a blue dot accent.

Outputs
  android/res/mipmap-*/ic_launcher.png             legacy launcher icon
  android/res/mipmap-*/ic_launcher_foreground.png  adaptive-icon foreground
  android/res/mipmap-anydpi-v26/ic_launcher.xml    adaptive icon description
  windows/app.ico                                  multi-size Windows icon
  docs/icon-512.png, docs/icon-1024.png            store / README art
"""
from pathlib import Path

from PIL import Image, ImageDraw

HERE = Path(__file__).resolve().parent.parent
INK = (20, 22, 26, 255)        # #14161a
PAPER = (247, 246, 242, 255)   # #f7f6f2
BLUE = (44, 92, 246, 255)      # #2c5cf6

BASE = 512
SS = 4  # supersampling factor


def art(size, with_background=True, inset=0.0):
    """Render the icon at `size` px. `inset` shrinks the art for adaptive icons."""
    canvas = BASE * SS
    img = Image.new("RGBA", (canvas, canvas), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)

    if with_background:
        d.rounded_rectangle([0, 0, canvas - 1, canvas - 1], radius=int(canvas * 0.22), fill=INK)
        scale = 1.0
        offset = 0.0
    else:
        # Adaptive foreground: keep the art inside the 66% safe zone.
        scale = 1.0 - inset
        offset = (1.0 - scale) / 2.0

    def pt(x, y):
        return ((offset + x / BASE * scale) * canvas, (offset + y / BASE * scale) * canvas)

    bars = [
        (144, 160, 368, 200),
        (144, 240, 304, 280),
        (144, 320, 336, 360),
    ]
    for (x1, y1, x2, y2) in bars:
        d.rounded_rectangle([*pt(x1, y1), *pt(x2, y2)], radius=int(6 * SS * (scale if not with_background else 1)), fill=PAPER)

    cx, cy, r = 376, 352, 52
    a = pt(cx - r, cy - r)
    b = pt(cx + r, cy + r)
    d.ellipse([*a, *b], fill=BLUE)
    # Punch the dot out of the third bar so it reads at small sizes.
    if with_background:
        pass

    return img.resize((size, size), Image.LANCZOS)


def main():
    legacy = {"mdpi": 48, "hdpi": 72, "xhdpi": 96, "xxhdpi": 144, "xxxhdpi": 192}
    for bucket, px in legacy.items():
        out = HERE / "android" / "res" / f"mipmap-{bucket}"
        out.mkdir(parents=True, exist_ok=True)
        art(px).save(out / "ic_launcher.png")
        art(px, with_background=False, inset=0.34).save(out / "ic_launcher_foreground.png")

    anydpi = HERE / "android" / "res" / "mipmap-anydpi-v26"
    anydpi.mkdir(parents=True, exist_ok=True)
    (anydpi / "ic_launcher.xml").write_text(
        '<?xml version="1.0" encoding="utf-8"?>\n'
        '<adaptive-icon xmlns:android="http://schemas.android.com/apk/res/android">\n'
        '    <background android:drawable="@color/ic_launcher_background" />\n'
        '    <foreground android:drawable="@mipmap/ic_launcher_foreground" />\n'
        '</adaptive-icon>\n',
        encoding="utf-8",
    )

    win = HERE / "windows"
    win.mkdir(parents=True, exist_ok=True)
    art(256).save(win / "app.ico",
                  sizes=[(16, 16), (24, 24), (32, 32), (48, 48), (64, 64), (128, 128), (256, 256)])

    docs = HERE / "docs"
    docs.mkdir(parents=True, exist_ok=True)
    art(512).save(docs / "icon-512.png")
    art(1024).save(docs / "icon-1024.png")
    print("icons written")


if __name__ == "__main__":
    main()
