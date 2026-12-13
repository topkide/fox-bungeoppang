"""Retouch game sprites through one AI image: lay them out on a magenta sheet, then cut the redrawn sheet back
into the same files, same pixel size, content in the same box (so the game needs no code change).

usage: python3 retouch_sheet.py build GROUP SHEET.png      # writes SHEET.png and SHEET.json (where each file sits)
       python3 retouch_sheet.py cut SHEET.json REDRAWN.png   # overwrites the files listed in SHEET.json
GROUP: baking | small | mold | bung
"""
import json
import sys
from pathlib import Path

import numpy as np
from PIL import Image
from scipy import ndimage

sys.path.insert(0, str(Path(__file__).resolve().parent))
from slice_ui_sheet import key_out  # noqa: E402

ART = Path(__file__).resolve().parent.parent / "art"
W, H, PAD = 1536, 1024, 36
GROUPS = {
    "baking": ["ui/baking/" + n for n in [
        "ui_bag_closed", "ui_bag_open", "ui_bag_open_front", "ui_btn_glove", "ui_btn_pause", "ui_btn_trash", "ui_btn_scroll_down",
        "ui_star_empty", "ui_star_full", "ui_list_panel", "ui_hand_slot"]
        + [f"ui_bowl_{b}" for b in ["flour", "corn", "choco", "strawberry", "matcha", "locked"]]
        + [f"ui_tub_{f}" for f in ["redbean", "custard", "pizza", "chocohazelnut", "banana", "strawberry",
                                   "matchacream", "yogurt", "creamcheese", "mochi", "locked"]]],
    "small": ["ui/icons/" + n for n in ["icon_ad", "icon_arrow_up", "icon_book", "icon_bungeoppang_cream", "icon_coin", "icon_deco",
                                        "icon_gem", "icon_goal", "icon_map", "icon_mold", "icon_settings", "icon_shop"]]
             + ["ui/common/" + n for n in ["ui_ribbon_red", "ui_bubble", "ui_heart", "ui_level_badge", "ui_dot_red"]],
    "mold": ["props/mold/" + n for n in ["prop_mold_disc", "prop_mold_front_arc", "prop_mold_hub", "prop_mold_gauge_ring",
                                         "prop_mold_handle", "prop_mold_handle_glow", "prop_mold_divider"]]
            + [f"props/mold/prop_mold_slot_{s}" for s in ["empty", "closed", "burnt", "locked"]]
            + [f"props/mold/prop_mold_slot_{k}_{b}" for k in ["batter", "done"] for b in ["flour", "corn", "choco", "strawberry", "matcha"]],
    "bung": [f"props/bungeoppang/prop_bung_body_{b}" for b in ["flour", "corn", "choco", "strawberry", "matcha", "burnt"]]
            + [f"props/bungeoppang/prop_bung_stamp_{f}" for f in ["redbean", "custard", "pizza", "chocohazelnut", "banana",
                                                                   "strawberry", "matchacream", "yogurt", "creamcheese", "mochi"]],
}


def content_box(im):
    """(x0, y0, x1, y1) of the visible pixels of an RGBA image."""
    return Image.fromarray((np.asarray(im)[..., 3] > 20).astype(np.uint8) * 255).getbbox()


def shelf(sizes, s):
    """Rows left to right at scale s; returns boxes or None if it does not fit the sheet."""
    boxes, x, y, row_h = [], PAD, PAD, 0
    for w, h in sizes:
        w, h = round(w * s), round(h * s)
        if x + w + PAD > W:
            x, y, row_h = PAD, y + row_h + PAD, 0
        if y + h + PAD > H:
            return None
        boxes.append((x, y, w, h))
        x, row_h = x + w + PAD, max(row_h, h)
    return boxes


def build(group, out):
    ims = [Image.open(ART / (p + ".png")).convert("RGBA") for p in GROUPS[group]]
    crops = [im.crop(content_box(im)) for im in ims]
    lo, hi = 0.05, 4.0
    for _ in range(40):  # largest common scale that still fits
        mid = (lo + hi) / 2
        lo, hi = (mid, hi) if shelf([c.size for c in crops], mid) else (lo, mid)
    boxes = shelf([c.size for c in crops], lo)
    sheet = Image.new("RGB", (W, H), (255, 0, 255))
    for c, (x, y, w, h) in zip(crops, boxes):
        sheet.paste(c.resize((w, h), Image.LANCZOS), (x, y), c.resize((w, h), Image.LANCZOS))
    sheet.save(out)
    Path(out).with_suffix(".json").write_text(json.dumps(
        {"files": GROUPS[group], "boxes": boxes, "size": [W, H]}, indent=1), encoding="utf-8")


def cut(layout, redrawn):
    L = json.loads(Path(layout).read_text(encoding="utf-8"))
    img = Image.open(redrawn)
    kx, ky = img.width / L["size"][0], img.height / L["size"][1]
    rgba = key_out(img)
    solid = rgba[..., 3] > 20
    lab, _ = ndimage.label(ndimage.binary_dilation(solid, iterations=2))
    for path, (x, y, w, h) in zip(L["files"], L["boxes"]):
        x0, y0, x1, y1 = x * kx, y * ky, (x + w) * kx, (y + h) * ky
        # every blob whose centre sits inside this item's box (a little looser: the redraw drifts)
        mx, my = (x1 - x0) * .15, (y1 - y0) * .15
        keep = np.zeros_like(solid)
        for i, sl in enumerate(ndimage.find_objects(lab), 1):
            cy, cx = (sl[0].start + sl[0].stop) / 2, (sl[1].start + sl[1].stop) / 2
            if x0 - mx <= cx <= x1 + mx and y0 - my <= cy <= y1 + my:
                keep |= lab == i
        assert keep.any(), f"nothing found for {path}"
        part = rgba.copy()
        part[..., 3] = np.where(keep, part[..., 3], 0)
        part = Image.fromarray(part, "RGBA")
        part = part.crop(content_box(part))
        old = Image.open(ART / (path + ".png")).convert("RGBA")
        bx0, by0, bx1, by1 = content_box(old)
        k = min((bx1 - bx0) / part.width, (by1 - by0) / part.height)
        part = part.resize((max(1, round(part.width * k)), max(1, round(part.height * k))), Image.LANCZOS)
        out = Image.new("RGBA", old.size, (0, 0, 0, 0))
        out.paste(part, (bx0 + (bx1 - bx0 - part.width) // 2, by0 + (by1 - by0 - part.height) // 2), part)
        out.save(ART / (path + ".png"))
        print(path, old.size)


if __name__ == "__main__":
    {"build": lambda: build(sys.argv[2], sys.argv[3]), "cut": lambda: cut(sys.argv[2], sys.argv[3])}[sys.argv[1]]()
