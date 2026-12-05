"""Build every bungeoppang (5 batters x (10 single + 45 two-filling mixes) = 275) from parts.

The batter is the crust colour (one body image per batter); each filling is a round stamp under the fish.
The game engine does the same overlay at runtime; these files are the reference set and the 도감 art.
usage: python3 compose_bungeoppang.py BODY_DIR STAMP_DIR OUT_DIR SHEET.png
"""
import os
import sys
from itertools import combinations
from PIL import Image

BATTERS = ['flour', 'corn', 'choco', 'strawberry', 'matcha']
FILLINGS = ['redbean', 'custard', 'pizza', 'chocohazelnut', 'banana',
            'strawberry', 'matchacream', 'yogurt', 'creamcheese', 'mochi']
STAMP_X = 0.45          # stamp row centre, fraction of body width (belly, not the tail fin)
STAMP_Y = 0.85          # stamp centre, fraction of body height: on the bottom edge, under the fish
STAMP_H = {1: 0.72, 2: 0.6}   # stamp diameter / body height, by stamp count (0.34 then 0.5 were too small on a phone, 2026-12-05)
GAP = 0.02              # gap between two stamps, fraction of body width


def stamp_boxes(bw, bh, n):
    """Top-left corners and size of n stamps (1 or 2) under the fish; also used by the docs."""
    d = round(bh * STAMP_H[n])
    cx, cy = bw * STAMP_X, bh * STAMP_Y
    xs = [cx - d / 2] if n == 1 else [cx - d - bw * GAP / 2, cx + bw * GAP / 2]
    return [(round(x), round(cy - d / 2)) for x in xs], d


def canvas_h(bw, bh):
    (pos, d) = stamp_boxes(bw, bh, 1)
    return max(bh, pos[0][1] + d + 2)


def compose(body, stamps):
    out = Image.new('RGBA', (body.width, canvas_h(*body.size)))  # taller than the body: stamps hang below
    out.alpha_composite(body, (0, 0))
    (pos, d) = stamp_boxes(*body.size, len(stamps))
    for (x, y), s in zip(pos, stamps):
        out.alpha_composite(s.resize((d, d), Image.LANCZOS), (x, y))
    return out


def build(body_dir, stamp_dir, out_dir, sheet_path):
    os.makedirs(out_dir, exist_ok=True)
    bodies = {b: Image.open(f'{body_dir}/prop_bung_body_{b}.png').convert('RGBA') for b in BATTERS}
    stamps = {f: Image.open(f'{stamp_dir}/prop_bung_stamp_{f}.png').convert('RGBA') for f in FILLINGS}
    combos = [(f,) for f in FILLINGS] + list(combinations(FILLINGS, 2))
    made = []
    for b in BATTERS:
        for c in combos:
            img = compose(bodies[b], [stamps[f] for f in c])
            name = f'prop_bung_{b}_{"_".join(c)}.png'
            img.save(os.path.join(out_dir, name), optimize=True)
            made.append(img)
    assert len(made) == 275, len(made)
    # one sheet: a block of 5 rows x 11 per batter
    cw, ch, cols = 132, 90, 11
    sheet = Image.new('RGBA', (cols * cw, 25 * ch), (246, 238, 251, 255))
    for i, img in enumerate(made):
        t = img.copy()
        t.thumbnail((cw - 8, ch - 8))
        r, c = divmod(i, 55)[0] * 5 + divmod(i % 55, cols)[0], (i % 55) % cols
        sheet.alpha_composite(t, (c * cw + (cw - t.width) // 2, r * ch + (ch - t.height) // 2))
    sheet.save(sheet_path, optimize=True)
    return len(made)


if __name__ == '__main__':
    print(build(*sys.argv[1:5]), 'made')
