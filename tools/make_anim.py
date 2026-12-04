"""Slice a 4x3 sprite sheet into aligned, transparent frames + GIFs + strips.

usage: python3 make_anim.py SHEET.png OUT_DIR
rows: 0 idle, 1 walk, 2 bake
"""
import sys, os
import numpy as np
from PIL import Image
from scipy import ndimage

COLS, ROWS = 4, 3
CANVAS = 360          # output frame size (px)
NAMES = ["idle", "walk", "bake"]
DUR = {"idle": 180, "walk": 140, "bake": 420}


def remove_bg(cell):
    """Make light, low-saturation pixels connected to the cell border transparent
    (cream paper + faint grid dots); interior cream (belly) is enclosed by outline so it stays."""
    a = np.asarray(cell.convert("RGB")).astype(np.int16)
    mx, mn = a.max(2), a.min(2)
    light = (mn > 205) & ((mx - mn) < 40)
    lab, _ = ndimage.label(light)
    edge = np.unique(np.concatenate([lab[0], lab[-1], lab[:, 0], lab[:, -1]]))
    bg = np.isin(lab, edge[edge > 0])
    rgba = np.dstack([a.astype(np.uint8), np.where(bg, 0, 255).astype(np.uint8)])
    return Image.fromarray(rgba, "RGBA")


def anchor(img):
    """x = centroid of orange fur, y = lowest opaque pixel under the body."""
    a = np.asarray(img).astype(np.int16)
    r, g, b, al = a[..., 0], a[..., 1], a[..., 2], a[..., 3]
    fur = (al > 0) & (r > 180) & (r - b > 90) & (g > 80) & (g < r - 30)
    ys, xs = np.nonzero(fur if fur.sum() > 50 else al > 0)
    cx = int(xs.mean())
    w = img.width
    band = al[:, max(0, cx - w // 6): cx + w // 6] > 0
    rows = np.nonzero(band.any(1))[0]
    return cx, int(rows.max())


def run(sheet_path, out):
    os.makedirs(out, exist_ok=True)
    sheet = Image.open(sheet_path).convert("RGB")
    cw, ch = sheet.width // COLS, sheet.height // ROWS
    inset = max(3, cw // 80)          # skip the dotted grid lines
    scale = (CANVAS * 0.9) / ch
    frames = {}
    for r in range(ROWS):
        row = []
        for c in range(COLS):
            cell = sheet.crop((c * cw + inset, r * ch + inset, (c + 1) * cw - inset, (r + 1) * ch - inset))
            cell = remove_bg(cell)
            cell = cell.resize((round(cell.width * scale), round(cell.height * scale)), Image.LANCZOS)
            cx, by = anchor(cell)
            f = Image.new("RGBA", (CANVAS, CANVAS))
            f.alpha_composite(cell, (CANVAS // 2 - cx, int(CANVAS * 0.95) - by))
            f.save(f"{out}/{NAMES[r]}_{c + 1}.png")
            row.append(f)
        frames[NAMES[r]] = row
        strip = Image.new("RGBA", (CANVAS * COLS, CANVAS))
        for i, f in enumerate(row):
            strip.alpha_composite(f, (i * CANVAS, 0))
        strip.save(f"{out}/{NAMES[r]}_strip.png", optimize=True)
        bgc = (255, 250, 240)
        gif = [Image.alpha_composite(Image.new("RGBA", f.size, bgc + (255,)), f).convert("P", palette=Image.ADAPTIVE) for f in row]
        gif[0].save(f"{out}/{NAMES[r]}.gif", save_all=True, append_images=gif[1:], duration=DUR[NAMES[r]], loop=0, disposal=2)
    return frames


if __name__ == "__main__":
    if len(sys.argv) == 3:
        run(sys.argv[1], sys.argv[2])
    else:  # self-check on a synthetic sheet: orange blobs at shifted spots must come out anchored alike
        from PIL import ImageDraw
        s = Image.new("RGB", (1536, 1024), (255, 250, 240))
        d = ImageDraw.Draw(s)
        for r in range(ROWS):
            for c in range(COLS):
                x0, y0 = c * 384 + 120 + (c * 15), r * 341 + 80 - c * 5
                d.ellipse((x0, y0, x0 + 140, y0 + 200), fill=(232, 120, 44), outline=(90, 40, 50), width=6)
                d.ellipse((x0 + 40, y0 + 80, x0 + 100, y0 + 160), fill=(255, 241, 214))
        s.save("/tmp/synth.png")
        fr = run("/tmp/synth.png", "/tmp/synth_out")
        anchors = [anchor(f) for row in fr.values() for f in row]
        assert len(anchors) == 12
        assert max(abs(a[0] - CANVAS // 2) for a in anchors) <= 2, anchors
        assert len({a[1] for a in anchors}) <= 2, anchors
        belly = np.asarray(fr["idle"][0])[..., 3]
        assert belly[CANVAS // 2, CANVAS // 2] == 255  # enclosed cream stays opaque
        print("self-check ok", anchors[:3])
