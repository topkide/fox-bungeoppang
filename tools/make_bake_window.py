"""굽기 화면 창밖을 고른 풍경으로 바꾸고, 움직일 부품(차양 덮개 · 덤불 3칸 · 가로등 불빛)을 뽑는다 (2026-12-15).

    python3 tools/make_bake_window.py

입력: 지금 굽기 배경(창밖 눈을 지운 판) + art/source/src_bake_window_scene_v1.png (기획자가 고른 1536 × 1024 풍경)
출력: backgrounds/baking/bg_baking_phone (덮어씀) · bake_awning · bake_bush_l · bake_bush_r, ui/baking/fx_lamp_glow
"""
import numpy as np, cv2
from PIL import Image

ART = 'art/'
K = 1024 / 390                          # 무대 pt → 배경 px
IN_L, IN_R, TOP, COUNTER = 42, 982, 89, 699   # 창 안 (배경 px): 가로는 기둥 사이, 위는 풍경 시작, 아래는 작업대 끝
SCF = (IN_R - IN_L) / 1536              # 풍경 px → 배경 px
BUSH = {'l': (339, 238, 242, 130), 'r': (920, 238, 287, 134)}   # 풍경 px 상자
LAMP = [(199, 216), (1332, 217)]        # 풍경 px, 불 가운데


def lavender(rgb):
    h = cv2.cvtColor(rgb, cv2.COLOR_RGB2HSV)
    return (h[..., 0] >= 112) & (h[..., 0] <= 150) & (h[..., 1] > 12)


def awning(old):
    """차양: 창 기둥 사이에서는 칸마다 위에서 처음 만나는 보랏빛 하늘부터 투명 (그 아래는 새 풍경이 보임)"""
    a = np.full(old.shape[:2], 255, np.uint8)
    sky = lavender(old)
    for x in range(IN_L, IN_R):
        ys = np.flatnonzero(sky[60:200, x])
        a[60 + (ys[0] if len(ys) else 140):, x] = 0
    a[200:] = 0
    return np.dstack([old, a])


def ss(t):
    t = np.clip(t, 0, 1)
    return t * t * (3 - 2 * t)


def bush(bg, box, amp=5, m=15):
    """배경 px의 덤불 칸: 아래는 고정, 위로 갈수록 좌우로 기울인 3칸 (칸 1 = 배경 그대로)"""
    x, y, w, h = [round(v * SCF) for v in box]
    X0, Y0, X1, Y1 = IN_L + x - m, TOP + y - m, IN_L + x + w + m, TOP + y + h + 4
    patch = bg[Y0:Y1, X0:X1]
    H, W = patch.shape[:2]
    yy, xx = np.mgrid[0:H, 0:W].astype(np.float32)
    base = H - 6
    t = np.clip((base - yy) / (base - m), 0, 1) ** 1.4
    t = np.where(yy < m, t * ss(yy / m), t)
    g = ss(xx / m) * ss((W - xx) / m)
    fr = [cv2.remap(patch, xx - a * t * g, yy, cv2.INTER_CUBIC, borderMode=cv2.BORDER_REFLECT) for a in (-amp, 0, amp)]
    assert np.array_equal(fr[1], patch)
    return np.hstack(fr), (X0, Y0, W, H)


def glow(d=128):
    yy, xx = np.mgrid[0:d, 0:d].astype(np.float32) - (d - 1) / 2
    a = np.clip(1 - np.sqrt(xx ** 2 + yy ** 2) / (d / 2), 0, 1) ** 2
    return np.dstack([np.full_like(a, 255), np.full_like(a, 214), np.full_like(a, 140), a * 255]).astype(np.uint8)


if __name__ == '__main__':
    old = np.array(Image.open(ART + 'backgrounds/baking/bg_baking_phone.png').convert('RGB'))
    assert old.shape[:2] == (2216, 1024)
    scene = Image.open(ART + 'source/src_bake_window_scene_v1.png').convert('RGB')
    sw = IN_R - IN_L
    sc = np.array(scene.resize((sw, round(1024 * SCF)), Image.LANCZOS))[:COUNTER - TOP]   # 아래 눈 바닥을 조금 잘라 작업대에 맞춤
    aw = awning(old)
    bg = old.copy()
    bg[TOP:COUNTER, IN_L:IN_R] = sc
    a = aw[..., 3:] / 255.0
    bg[:200] = (aw[:200, :, :3] * a[:200] + bg[:200] * (1 - a[:200])).astype(np.uint8)
    Image.fromarray(bg).save(ART + 'backgrounds/baking/bg_baking_phone.png')
    Image.fromarray(aw[:200]).save(ART + 'backgrounds/baking/bake_awning.png')
    for k, box in BUSH.items():
        strip, (X0, Y0, W, H) = bush(bg, box)
        Image.fromarray(strip).save(ART + f'backgrounds/baking/bake_bush_{k}.png')
        print(f'bake_bush_{k}: {strip.shape[1]} × {H} (한 칸 {W}), 무대 ({X0 / K:.2f}, {Y0 / K:.2f}) {W / K:.2f} × {H / K:.2f}')
    Image.fromarray(glow()).save(ART + 'ui/baking/fx_lamp_glow.png')
    for lx, ly in LAMP:
        print(f'가로등 불 가운데: 무대 ({(IN_L + lx * SCF) / K:.2f}, {(TOP + ly * SCF) / K:.2f})')
