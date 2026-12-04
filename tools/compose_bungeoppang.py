"""Build every bungeoppang (5 batters x (10 single + 45 two-filling mixes) = 275) from parts.

The batter is the crust colour (one body image per batter); each filling is a round stamp on the belly.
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
BELLY = (0.45, 0.52)   # belly centre as a fraction of the body image (head points right)
STAMP_H = 0.36         # stamp diameter as a fraction of the body height
GAP = 0.03             # gap between two stamps, fraction of body width


def stamp_boxes(bw, bh, n):
    """Top-left corners and size of n stamps (1 or 2) centred on the belly; also used by the docs."""
    d = round(bh * STAMP_H)
    cx, cy = bw * BELLY[0], bh * BELLY[1]
    xs = [cx - d / 2] if n == 1 else [cx - d - bw * GAP / 2, cx + bw * GAP / 2]
    return [(round(x), round(cy - d / 2)) for x in xs], d


def compose(body, stamps):
    out = body.copy()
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
