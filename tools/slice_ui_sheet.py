"""Cut a magenta-background UI sheet into one transparent PNG per part.

usage: python3 slice_ui_sheet.py SHEET.png OUT_DIR name1,name2,...   (names in reading order: rows top->bottom, left->right)
       python3 slice_ui_sheet.py --clean PART.png ...   (fix an already-cut part in place: edge colour only, size and alpha unchanged)
"""
import sys, os
import numpy as np
from PIL import Image
from scipy import ndimage

KEY = np.array([255, 0, 255])


def key_out(img):
    a = np.asarray(img.convert("RGB")).astype(np.float32)
    dist = np.linalg.norm(a - KEY, axis=2)
    alpha = np.clip((dist - 60) / 100, 0, 1)            # soft edge between dist 60..160
    edge = alpha < 0.98
    spill = np.clip(np.minimum(a[..., 0], a[..., 2]) - a[..., 1], 0, None)  # magenta tint on edges
    a[..., 0] -= np.where(edge, spill * .6, 0)
    a[..., 2] -= np.where(edge, spill * .6, 0)
    return clean_edges(np.dstack([np.clip(a, 0, 255), alpha * 255]).astype(np.uint8))


def clean_edges(rgba):
    """Edge pixels still carry the magenta key (a pink/maroon halo on dark screens), keep size and alpha:
    1) outermost solid ring: a magenta-tinted pixel pinker than the solid colour 2px inside takes that colour
    2) semi-transparent pixels take the colour of the nearest solid pixel (after 1)"""
    solid = rgba[..., 3] >= 240
    if not solid.any():
        return rgba
    out = rgba.copy()
    core = ndimage.binary_erosion(solid, iterations=2)
    if core.any():
        _, (iy, ix) = ndimage.distance_transform_edt(~core, return_indices=True)
        src, px = rgba[iy, ix, :3].astype(int), rgba[..., :3].astype(int)
        pink = lambda c: np.minimum(c[..., 0], c[..., 2]) - c[..., 1]   # magenta tint
        ring = solid & ~core & (pink(px) > 40) & (pink(px) - pink(src) > 25)
        out[ring, :3] = src[ring]
    _, (iy, ix) = ndimage.distance_transform_edt(~solid, return_indices=True)
    edge = ~solid
    out[edge, :3] = out[iy[edge], ix[edge], :3]
    return out


def parts(rgba, min_area=150):
    solid = rgba[..., 3] > 20
    lab, n = ndimage.label(ndimage.binary_dilation(solid, iterations=3))  # merge pieces of one icon (gaps < 6px)
    boxes = [s for s in ndimage.find_objects(lab) if (s[0].stop - s[0].start) * (s[1].stop - s[1].start) >= min_area]
    # group into rows by vertical centre, then sort left->right
    boxes.sort(key=lambda s: (s[0].start + s[0].stop) / 2)
    rows, cur = [], [boxes[0]]
    for b in boxes[1:]:
        if (b[0].start + b[0].stop) / 2 - (cur[-1][0].start + cur[-1][0].stop) / 2 > 40:
            rows.append(cur); cur = []
        cur.append(b)
    rows.append(cur)
    return [sorted(r, key=lambda s: s[1].start) for r in rows]


def run(sheet, out, names):
    os.makedirs(out, exist_ok=True)
    rgba = key_out(Image.open(sheet))
    rows = parts(rgba)
    flat = [b for r in rows for b in r]
    assert len(flat) == len(names), f"found {len(flat)} parts in rows {[len(r) for r in rows]}, expected {len(names)}"
    sizes = {}
    for name, (ys, xs) in zip(names, flat):
        y0, y1, x0, x1 = max(ys.start - 2, 0), ys.stop + 2, max(xs.start - 2, 0), xs.stop + 2
        crop = Image.fromarray(rgba[y0:y1, x0:x1], "RGBA")
        crop.save(os.path.join(out, name + ".png"), optimize=True)
        sizes[name] = crop.size
    return [len(r) for r in rows], sizes


if __name__ == "__main__":
    if sys.argv[1] == "--clean":
        for f in sys.argv[2:]:
            Image.fromarray(clean_edges(np.asarray(Image.open(f).convert("RGBA"))), "RGBA").save(f)
            print("cleaned", f)
        sys.exit()
    rows, sizes = run(sys.argv[1], sys.argv[2], sys.argv[3].split(","))
    print("rows", rows)
    for k, v in sizes.items():
        print(k, v)
