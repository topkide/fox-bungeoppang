"""디자이너 여우 굽기 원본(흰 바탕 600 × 512, 24fps) → 게임용 투명 격자 시트 + 미리보기 GIF

usage: python3 make_fox_bake.py
- 원본 art/characters/fox/frames/bake_designer/fox_bake_0001~0100.png 에서 바로 앞과 똑같은 장을 빼면 자세 28개, 그중 앞 25개 (건네기까지)
- 테두리에서 이어진 흰 바탕만 투명으로 (윤곽선 안 흰 털은 남음), 경계 2px은 흰색을 걷어 내 부드럽게
  shortcut: 윤곽선 없는 흰 김(자세 12~15)도 바탕과 같이 지워짐 → 디자이너가 투명 바탕 PNG로 다시 주면 그대로 씀
- 절반(300 × 256)으로 줄여 6칸 × 5줄 = 1800 × 1280 (유니티 2048 안). 칸 순서 = 자세 순서
- 시간표는 MainScreen.BakeHold 와 같게 (HOLD를 바꾸면 둘 다) 맞춘 GIF를 art/characters/fox/preview/char_fox_bake.gif 로
"""
import glob, hashlib, os
import numpy as np
from PIL import Image
from scipy import ndimage

ROOT = os.path.join(os.path.dirname(__file__), "..")
SRC = os.path.join(ROOT, "art/characters/fox/frames/bake_designer")
OUT = "char_fox_bake_sheet.png"
CELL, COLS, ROWS = (300, 256), 6, 5
# 자세마다 24fps 장 수 (MainScreen.BakeFrames 와 같게)
HOLD = [3, 2, 2, 2, 2, 2, 6,  3, 2, 2, 4,  3, 3, 3, 3, 3, 6,  3, 2, 2, 4,  2, 2, 3, 8]   # 원본 끝 3자세(눈 감고 웃기)는 안 씀


def unwhite(im, thr=246):
    if im.mode == "RGBA" and im.getextrema()[3][0] < 255:
        return im   # 이미 투명 바탕으로 받은 원본은 그대로
    a = np.asarray(im.convert("RGB")).astype(np.float32)
    lab, _ = ndimage.label(a.min(2) >= thr)
    edge = np.unique(np.concatenate([lab[0], lab[-1], lab[:, 0], lab[:, -1]]))
    bg = np.isin(lab, edge[edge > 0])
    band = ndimage.binary_dilation(bg, iterations=2) & ~bg
    alpha = np.where(bg, 0.0, 1.0)
    k = np.clip((255 - a[band]).max(1) / 255, 1e-3, 1)   # 흰색과 섞인 만큼만 남김
    a[band] = np.clip((a[band] - 255 * (1 - k[:, None])) / k[:, None], 0, 255)
    alpha[band] = k
    return Image.fromarray(np.dstack([a, alpha * 255]).round().astype(np.uint8), "RGBA")


def poses():
    out, prev = [], None
    for f in sorted(glob.glob(os.path.join(SRC, "fox_bake_*.png"))):
        h = hashlib.md5(open(f, "rb").read()).hexdigest()
        if h != prev:
            out.append(f)
        prev = h
    return out


def main():
    fs = poses()
    fs = fs[:len(HOLD)]
    assert len(fs) == len(HOLD) <= COLS * ROWS, (len(fs), len(HOLD))
    frames = [unwhite(Image.open(f)).resize(CELL, Image.LANCZOS) for f in fs]
    sheet = Image.new("RGBA", (CELL[0] * COLS, CELL[1] * ROWS), (0, 0, 0, 0))
    for i, fr in enumerate(frames):
        sheet.paste(fr, ((i % COLS) * CELL[0], (i // COLS) * CELL[1]))
    for d in ("unity/Assets/Resources/art/characters/fox/frames", "art/characters/fox/frames"):
        sheet.save(os.path.join(ROOT, d, OUT), optimize=True)
    gif = [Image.alpha_composite(Image.new("RGBA", CELL, (255, 247, 232, 255)), f).convert("RGB") for f in frames]
    gif[0].save(os.path.join(ROOT, "art/characters/fox/preview/char_fox_bake.gif"), save_all=True,
                append_images=gif[1:], duration=[round(h * 1000 / 24) for h in HOLD], loop=0)
    print(f"{len(fs)} poses, {sum(HOLD)} frames = {sum(HOLD) / 24:.2f}s")


if __name__ == "__main__":
    main()
