"""Pad a 1024x1536 main-screen background to the phone ratio (1024 x 2216) at the same spot as region 1.

The art keeps its position (top 158 px = 60 pt), so the stall, counter and sidewalk line up with the
main screen layout; the bands above and below are mirrored copies of the image edges (both sit under UI).
usage: python3 make_phone_bg.py SRC.png OUT.png
"""
import sys
from PIL import Image

TOP, OUT_H = 158, 2216


def build(src):
    s = src.convert("RGB")
    W, H = s.size
    assert (W, H) == (1024, 1536), s.size
    out = Image.new("RGB", (W, OUT_H))
    out.paste(s.crop((0, 0, W, TOP)).transpose(Image.FLIP_TOP_BOTTOM), (0, 0))
    out.paste(s, (0, TOP))
    bottom = OUT_H - TOP - H
    out.paste(s.crop((0, H - bottom, W, H)).transpose(Image.FLIP_TOP_BOTTOM), (0, TOP + H))
    return out


if __name__ == "__main__":
    build(Image.open(sys.argv[1])).save(sys.argv[2], optimize=True)
