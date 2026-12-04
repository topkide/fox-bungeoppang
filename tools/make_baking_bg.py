"""Stretch the 2:3 baking background to the phone ratio (1024 x 2216) without distorting the art.

The window scene is zoomed uniformly (cropping its sides) to make the customer window taller,
the window posts are stretched (they are plain vertical wood), and the worktable is extended
with a mirrored copy of its own bottom.
usage: python3 make_baking_bg.py SRC.png OUT.png
"""
import sys
import numpy as np
from PIL import Image

TOP, COUNTER = 160, 497        # window scene rows in the source (under the awning .. counter edge)
IN_L, IN_R = 42, 982           # window interior columns (between the posts)
ZOOM, OUT_H = 1.6, 2216


def build(src):
    s = src.convert("RGB")
    W, H = s.size
    win_h = round((COUNTER - TOP) * ZOOM)
    new_counter = TOP + win_h
    out = Image.new("RGB", (W, OUT_H))
    # posts + everything in the window band, stretched (only the posts stay visible)
    out.paste(s.crop((0, TOP, W, COUNTER)).resize((W, win_h), Image.LANCZOS), (0, TOP))
    # window scene: uniform zoom, sides cropped
    cw = (IN_R - IN_L) / ZOOM
    cx = (IN_L + IN_R) / 2
    scene = s.crop((round(cx - cw / 2), TOP, round(cx + cw / 2), COUNTER)).resize((IN_R - IN_L, win_h), Image.LANCZOS)
    out.paste(scene, (IN_L, TOP))
    # awning: per column, keep the source down to its first lavender-sky pixel
    a, o = np.asarray(s).astype(int), np.asarray(out).copy()
    o[:TOP] = a[:TOP]
    for x in range(W):
        col = a[TOP:200, x]
        sky = np.where(col[:, 2] - col[:, 0] > 20)[0]
        end = TOP + (sky[0] if len(sky) else 0)
        o[TOP:end, x] = a[TOP:end, x]
    out = Image.fromarray(o.astype(np.uint8))
    # counter, display shelf, worktable, then a mirrored extension of the table
    out.paste(s.crop((0, COUNTER, W, H)), (0, new_counter))
    rest = OUT_H - (new_counter + H - COUNTER)
    assert 0 < rest <= H - COUNTER, rest
    out.paste(s.crop((0, H - rest, W, H)).transpose(Image.FLIP_TOP_BOTTOM), (0, OUT_H - rest))
    return out, new_counter


if __name__ == "__main__":
    img, counter = build(Image.open(sys.argv[1]))
    img.save(sys.argv[2], optimize=True)
    print("counter row", counter, "->", round(counter * 390 / 1024, 1), "pt")
