"""유니티 팝업용 9칸 늘이기 그림을 프로토타입 CSS 값 그대로 3배 크기로 그린다 (pycairo).

사용: python tools/gen_unity_ui.py          # 그림 만들기
      python tools/gen_unity_ui.py --check  # 빛남 그림 · 원이 다 있고 크기가 맞는지만 확인 (틀리면 종료 코드 1)
결과: unity/Assets/Resources/art/ui/gen/*.png + borders.json ({"이름": [왼, 아래, 오른, 위] px, 3배 그림 기준})
      + gen/glow/<원본 이름>.png (굽기 화면 빛남: 원본 알파를 흐려 색을 입힘, 캔버스는 가로 · 세로 15%씩 더 큼)
그림자(box-shadow 0 Npx 0)는 그림 아래쪽에 들어 있다 → 유니티에서 놓을 때 높이를 그림자만큼 더 준다.
"""
import json
import math
import sys
from pathlib import Path

import cairo

S = 3   # 3배로 그림
ROOT = Path(__file__).resolve().parent.parent
OUT = ROOT / "unity" / "Assets" / "Resources" / "art" / "ui" / "gen"
GLOW_PAD = 0.15   # 빛남 캔버스가 원본보다 한쪽마다 더 큰 비율 (C# Ui.GlowPad와 같아야 함)

# 빛남 대상: (원본 패턴, 화면 폭 px, 색, 흐림 σ 화면 px, 진하기) — index.html .glow · .sel = drop-shadow 3px + 4px #ffd84a, #arc.nudge = 6px #ffb347
GLOWS = [
    ("props/mold/prop_mold_slot_empty", 56, "#ffd84a", 2, 2),
    ("props/mold/prop_mold_slot_closed", 56, "#ffd84a", 2, 2),
    ("props/mold/prop_mold_slot_batter_*", 56, "#ffd84a", 2, 2),
    ("props/mold/prop_mold_slot_done_*", 56, "#ffd84a", 2, 2),
    ("ui/baking/ui_btn_glove", 64, "#ffd84a", 2, 2),
    ("ui/baking/ui_bowl_*", 56, "#ffd84a", 2, 2),
    ("ui/baking/ui_tub_*", 56, "#ffd84a", 2, 2),
    ("props/mold/prop_mold_front_arc", 330, "#ffb347", 3, 1.5),
    # 3단계 놓을 곳 (끄는 동안 놓을 수 있는 곳이 빛남)
    ("ui/baking/ui_btn_trash", 64, "#ffd84a", 2, 2),
    ("ui/baking/ui_bag_open", 66, "#ffd84a", 2, 2),
    ("props/bungeoppang/prop_bung_body_*", 44, "#ffd84a", 2, 2),
    ("characters/customers/char_cust_*_normal", 96, "#ffd84a", 2, 2),
    ("ui/common/ui_bubble", 84, "#ffd84a", 2, 2),
]

# 이름: (바탕, 테두리 색, 테두리 두께, 둥글기, 그림자 높이, 그림자 색) — index.html의 .panel · .row · .buy · .big · .seg · .ic · .tag
BOXES = {
    "panel":      ("#fff1d6", "#6b3f2a", 4, 22, 8, "#3a2416"),
    "row":        ("#fff9ea", "#c9a27a", 3, 16, 0, None),
    "btn_green":  ("#7bc35a", "#6b3f2a", 3, 14, 4, "#6b3f2a"),
    "btn_gray":   ("#b9b2b8", "#8d878c", 3, 14, 4, "#8d878c"),
    "btn_orange": ("#ffa63f", "#6b3f2a", 3, 14, 4, "#6b3f2a"),
    "btn_plain":  ("#fff9ea", "#6b3f2a", 3, 14, 4, "#6b3f2a"),
    "seg_on":     ("#ffd08a", "#6b3f2a", 3, 12, 0, None),
    "seg_off":    ("#fff9ea", "#c9a27a", 3, 12, 0, None),
    "ic":         ("#f3dfb8", "#f3dfb8", 0, 12, 0, None),   # .row .ic 아이콘 바탕
    "tag":        ("#e0525a", "#e0525a", 0, 8, 0, None),    # .row .tag 빨간 꼬리표
    "note":       ("#fff7e8", "#8a4b16", 1.5, 5, 1, "#d9c3ae"),   # 봉투 쪽지 .tag (그림자 rgba(90,45,30,.25)를 크림 위 색으로)
    "want":       ("#fff7e8", "#8a4b16", 2, 14, 0, None),     # 메인 화면 주민 주문 말풍선 .emo.want (34 × 28)
    "well":       ("#f2dcb2", "#b98a5e", 2, 16, 0, None),     # 강화 팝업 목록 우물 (목록이 이 틀 안에서 잘림, 2026-12-13)
    "pill":       ("#6b3f2a", "#6b3f2a", 0, 14, 0, None),     # 지도 아래 판 맨 위 진갈색 띠 '다음 지역 · 시장' (2026-12-14)
}


def rgb(h, a=1.0):
    h = h.lstrip("#")
    return tuple(int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)) + (a,)


def rrect(cr, x, y, w, h, r):
    cr.new_sub_path()
    cr.arc(x + w - r, y + r, r, -math.pi / 2, 0)
    cr.arc(x + w - r, y + h - r, r, 0, math.pi / 2)
    cr.arc(x + r, y + h - r, r, math.pi / 2, math.pi)
    cr.arc(x + r, y + r, r, math.pi, 3 * math.pi / 2)
    cr.close_path()


def box(cr, w, h, bg, bc, bw, r, sh, shc):
    """CSS border-box 하나 (1배 단위, 원점 0,0). 그림자 → 테두리 → 안쪽 순서."""
    if sh:
        rrect(cr, 0, sh, w, h, r); cr.set_source_rgba(*rgb(shc)); cr.fill()
    rrect(cr, 0, 0, w, h, r); cr.set_source_rgba(*rgb(bc)); cr.fill()
    rrect(cr, bw, bw, w - 2 * bw, h - 2 * bw, max(r - bw, 0)); cr.set_source_rgba(*rgb(bg)); cr.fill()


def write_fx(borders):
    """2026-12-13 추가: 목록 그늘 · 고른 칸 테두리 · 강화 연출 조각 (글자 없음)."""
    # 목록 위 그늘: 위 진함 → 아래 투명 (8 × 14). 아래 그늘은 뒤집어서 씀
    s, cr = surface(8, 14)
    g = cairo.LinearGradient(0, 0, 0, 14)
    g.add_color_stop_rgba(0, *rgb("#5a2d1e")[:3], .32); g.add_color_stop_rgba(1, *rgb("#5a2d1e")[:3], 0)
    cr.rectangle(0, 0, 8, 14); cr.set_source(g); cr.fill()
    s.write_to_png(str(OUT / "well_shade.png")); borders["well_shade"] = [0, 0, 0, 0]

    # 고른 그릇 · 통 · 장갑 테두리: 주황 3 + 안쪽 크림 1.5, 가운데 비움 (9칸, 둥글기 14)
    r = 14; w = h = 2 * r + 4
    s, cr = surface(w, h)
    rrect(cr, 0, 0, w, h, r); rrect(cr, 3, 3, w - 6, h - 6, r - 3); cr.set_fill_rule(cairo.FILL_RULE_EVEN_ODD)
    cr.set_source_rgba(*rgb("#ff9a2e")); cr.fill()
    cr.set_fill_rule(cairo.FILL_RULE_WINDING)
    rrect(cr, 3, 3, w - 6, h - 6, r - 3); rrect(cr, 4.5, 4.5, w - 9, h - 9, r - 4.5); cr.set_fill_rule(cairo.FILL_RULE_EVEN_ODD)
    cr.set_source_rgba(*rgb("#fff7e8")); cr.fill()
    cr.set_fill_rule(cairo.FILL_RULE_WINDING)
    s.write_to_png(str(OUT / "sel_frame.png")); borders["sel_frame"] = [r * S] * 4

    # 반짝이: 네 갈래 별 32 × 32 (크림 + 주황 테두리)
    s, cr = surface(32, 32)
    cr.move_to(16, 1)
    for a, b in ((19, 13), (31, 16), (19, 19), (16, 31), (13, 19), (1, 16), (13, 13)):
        cr.line_to(a, b)
    cr.close_path(); cr.set_source_rgba(*rgb("#fff3b0")); cr.fill_preserve()
    cr.set_line_width(1.5); cr.set_source_rgba(*rgb("#ff9a2e")); cr.stroke()
    s.write_to_png(str(OUT / "fx_sparkle.png")); borders["fx_sparkle"] = [0, 0, 0, 0]

    # 빛 고리 64 × 64 (노랑, 퍼지며 사라짐)
    s, cr = surface(64, 64)
    cr.arc(32, 32, 28, 0, 2 * math.pi); cr.set_line_width(5); cr.set_source_rgba(*rgb("#ffd84a")); cr.stroke()
    s.write_to_png(str(OUT / "fx_ring.png")); borders["fx_ring"] = [0, 0, 0, 0]

    # 해금 빛줄기 200 × 200: 12갈래, 가운데 진하고 바깥으로 투명 (천천히 돌림)
    s, cr = surface(200, 200)
    g = cairo.RadialGradient(100, 100, 10, 100, 100, 100)
    g.add_color_stop_rgba(0, *rgb("#fff1b8")[:3], .9); g.add_color_stop_rgba(1, *rgb("#fff1b8")[:3], 0)
    for i in range(12):
        a = i * math.pi / 6
        cr.move_to(100, 100)
        cr.arc(100, 100, 100, a - .13, a + .13)
        cr.close_path()
    cr.set_source(g); cr.fill()
    s.write_to_png(str(OUT / "fx_rays.png")); borders["fx_rays"] = [0, 0, 0, 0]


def write_tut(borders):
    """2026-12-13 추가: 튜토리얼 손가락 (임시, 디자이너가 다시 그림). 56 × 64, 손가락 끝 = (18, 3)."""
    s, cr = surface(56, 64)
    shapes = [
        lambda: rrect(cr, 12, 3, 12, 34, 6),      # 검지
        lambda: rrect(cr, 9, 27, 37, 29, 10),     # 손바닥
        lambda: rrect(cr, 23, 23, 10, 12, 5),     # 접은 손가락 셋
        lambda: rrect(cr, 32, 25, 9, 12, 4.5),
        lambda: rrect(cr, 40, 28, 7, 11, 3.5),
        lambda: rrect(cr, 3, 34, 13, 11, 5.5),    # 엄지
    ]
    cr.set_line_width(5); cr.set_source_rgba(*rgb("#3a2416"))
    for f in shapes + [lambda: rrect(cr, 14, 52, 28, 9, 3)]:
        f(); cr.stroke()
    rrect(cr, 14, 52, 28, 9, 3); cr.set_source_rgba(*rgb("#ff9a2e")); cr.fill()      # 소매
    cr.set_source_rgba(*rgb("#fff7e8"))
    for f in shapes:
        f(); cr.fill()                                                               # 안쪽 선을 덮어 바깥 선만 남김
    cr.set_line_width(1.5); cr.set_source_rgba(*rgb("#3a2416"))
    for x in (32.5, 40.5):                                                           # 접은 손가락 사이 선
        cr.move_to(x, 30); cr.line_to(x, 36); cr.stroke()
    s.write_to_png(str(OUT / "tut_hand.png")); borders["tut_hand"] = [0, 0, 0, 0]


def write_map(borders):
    """2026-12-14 추가: 평론가 손님 임시 표시 (금별 배지 · 금테 9칸). 디자이너가 평론가 캐릭터를 그리면 배지는 빼도 됨."""
    s, cr = surface(48, 48)
    cr.arc(24, 24, 21, 0, 2 * math.pi); cr.set_source_rgba(*rgb("#ffd84a")); cr.fill_preserve()
    cr.set_line_width(3); cr.set_source_rgba(*rgb("#b07a1f")); cr.stroke()
    pts = [(24 + r * math.sin(a * math.pi / 5), 24 - r * math.cos(a * math.pi / 5)) for a, r in zip(range(10), [13, 5.5] * 5)]
    cr.move_to(*pts[0])
    for x, y in pts[1:]: cr.line_to(x, y)
    cr.close_path(); cr.set_source_rgba(*rgb("#fff7e8")); cr.fill()
    s.write_to_png(str(OUT / "critic_badge.png")); borders["critic_badge"] = [0, 0, 0, 0]

    # 평론가 말풍선 금테: 금색 4 + 안쪽 연노랑 2, 가운데 비움 (9칸, 둥글기 16)
    r = 16; w = h = 2 * r + 4
    s, cr = surface(w, h)
    rrect(cr, 0, 0, w, h, r); rrect(cr, 4, 4, w - 8, h - 8, r - 4); cr.set_fill_rule(cairo.FILL_RULE_EVEN_ODD)
    cr.set_source_rgba(*rgb("#e8b100")); cr.fill()
    rrect(cr, 4, 4, w - 8, h - 8, r - 4); rrect(cr, 6, 6, w - 12, h - 12, r - 6)
    cr.set_source_rgba(*rgb("#fff3b0")); cr.fill()
    cr.set_fill_rule(cairo.FILL_RULE_WINDING)
    s.write_to_png(str(OUT / "critic_frame.png")); borders["critic_frame"] = [r * S] * 4


def write_loading(borders):
    """2026-12-14 지역 이동 로딩: 왼쪽으로 흘러가는 배경 5겹 (가로 390 한 칸, 이어 붙여도 이음매 없음) + 하늘 그라데이션.
    유니티에서 RawImage uvRect.x를 늘려 흘리고, 텍스처는 wrapMode = Repeat."""
    def save(name, s):
        s.write_to_png(str(OUT / f"{name}.png")); borders[name] = [0, 0, 0, 0]

    def hills(name, color, base, amp, n):
        s, cr = surface(390, 200)
        cr.move_to(0, base)
        for i in range(n):
            peak = base - (amp if i % 2 == 0 else amp * .4)
            cr.curve_to(*_q2c((390 * i / n, base), (390 * (i + .5) / n, peak), (390 * (i + 1) / n, base)))
        cr.line_to(390, 200); cr.line_to(0, 200); cr.close_path()
        cr.set_source_rgba(*rgb(color)); cr.fill()
        save(name, s)

    s, cr = surface(390, 80)   # 구름: 반투명 흰 구름 3개
    for x, y, k in ((20, 30, .8), (170, 4, 1), (300, 40, .6)):
        cr.save(); cr.translate(x, y); cr.scale(k, k)
        cr.move_to(14, 36); cr.arc_negative(14, 24, 12, math.pi / 2, -math.pi * .6)
        cr.arc(33, 15, 16, math.pi * 1.05, -math.pi * .1); cr.arc(62, 18, 14, math.pi * 1.1, 0)
        cr.arc(76, 28, 10, -math.pi / 2, math.pi / 2); cr.close_path()
        cr.set_source_rgba(1, 1, 1, .85); cr.fill(); cr.restore()
    save("load_clouds", s)
    hills("load_hills_far", "#dbe6f4", 150, 60, 3)
    hills("load_hills_near", "#c7d6ea", 150, 40, 4)

    s, cr = surface(390, 130)   # 눈 덮인 나무 4그루 + 가로등 2개
    ink = rgb("#6b3f2a")
    for x, k in ((20, 1), (70, .8), (230, 1.1), (300, .75)):
        cr.save(); cr.translate(x, 120 - 60 * k); cr.scale(k, k); cr.set_line_width(2.5)
        for pts, col in (([(20, 2), (36, 40), (4, 40)], "#5b8a7a"), ([(20, 22), (38, 58), (2, 58)], "#6c9a86")):
            cr.move_to(*pts[0]); [cr.line_to(*p) for p in pts[1:]]; cr.close_path()
            cr.set_source_rgba(*rgb(col)); cr.fill_preserve(); cr.set_source_rgba(*ink); cr.stroke()
        cr.set_line_width(3); cr.move_to(14, 18); cr.line_to(20, 14); cr.line_to(26, 18); cr.set_source_rgba(1, 1, 1, 1); cr.stroke()
        cr.rectangle(17, 58, 6, 10); cr.set_source_rgba(*rgb("#7a4a2e")); cr.fill(); cr.restore()
    for x in (150, 350):
        cr.rectangle(x + 8, 54, 4, 68); cr.set_source_rgba(*rgb("#4a3a52")); cr.fill()
        rrect(cr, x + 3, 42, 14, 14, 3); cr.set_source_rgba(*rgb("#ffe9a8")); cr.fill_preserve()
        cr.set_line_width(2.5); cr.set_source_rgba(*rgb("#4a3a52")); cr.stroke()
    save("load_trees", s)

    s, cr = surface(390, 40)   # 길 가운데 점선 (8칸 = 390을 딱 나눔)
    for i in range(8):
        rrect(cr, 10 + i * 48.75, 17, 26, 6, 3); cr.set_source_rgba(*rgb("#c9965f")); cr.fill()
    save("load_path", s)

    sky = cairo.ImageSurface(cairo.FORMAT_ARGB32, 4, 256)   # 하늘: 위 #9ec3ec → 38% #cfe1f4 → 62% #fbe3c4 (그 아래 같은 색)
    cr = cairo.Context(sky); g = cairo.LinearGradient(0, 0, 0, 256)
    for t, c in ((0, "#9ec3ec"), (.38, "#cfe1f4"), (.62, "#fbe3c4"), (1, "#fbe3c4")): g.add_color_stop_rgba(t, *rgb(c))
    cr.set_source(g); cr.paint(); save("load_sky", sky)


def _q2c(p0, p1, p2):
    """SVG Q(2차) 곡선 → cairo 3차 조절점 2개 + 끝점."""
    c1 = (p0[0] + 2 / 3 * (p1[0] - p0[0]), p0[1] + 2 / 3 * (p1[1] - p0[1]))
    c2 = (p2[0] + 2 / 3 * (p1[0] - p2[0]), p2[1] + 2 / 3 * (p1[1] - p2[1]))
    return (*c1, *c2, *p2)


def surface(w, h):
    s = cairo.ImageSurface(cairo.FORMAT_ARGB32, round(w * S), round(h * S))
    cr = cairo.Context(s)
    cr.scale(S, S)
    return s, cr


def glow_sources():
    """(원본 경로, 화면 폭, 색, σ, 진하기). 잠긴 그릇 · 통은 빛나지 않음."""
    for pat, w, col, sigma, k in GLOWS:
        for f in sorted((ROOT / "art").glob(pat + ".png")):
            if not f.stem.endswith("_locked"):
                yield f, w, col, sigma, k


def glow_size(src_size):
    return tuple(round(v * (1 + 2 * GLOW_PAD)) for v in src_size)


def write_glows():
    """원본 알파 → 캔버스 15%씩 늘림 → 흐림(σ는 원본 px로 환산) → ×진하기 → 색."""
    from PIL import Image, ImageFilter
    (OUT / "glow").mkdir(exist_ok=True)
    n = 0
    for f, w, col, sigma, k in glow_sources():
        src = Image.open(f).convert("RGBA")
        size = glow_size(src.size)
        a = Image.new("L", size, 0)
        a.paste(src.getchannel("A"), ((size[0] - src.width) // 2, (size[1] - src.height) // 2))
        a = a.filter(ImageFilter.GaussianBlur(sigma * src.width / w)).point(lambda v: min(255, round(v * k)))
        out = Image.new("RGBA", size, tuple(round(c * 255) for c in rgb(col)[:3]) + (0,))
        out.putalpha(a)
        out.save(OUT / "glow" / f.name)
        n += 1
    return n


def check():
    from PIL import Image
    bad = []
    for f, *_ in glow_sources():
        out = OUT / "glow" / f.name
        if not out.exists():
            bad.append(f"missing: glow/{f.name}"); continue
        want, got = glow_size(Image.open(f).size), Image.open(out).size
        if any(abs(a - b) > 1 for a, b in zip(want, got)):
            bad.append(f"size: glow/{f.name} {got} != {want}")
    if not (OUT / "circle.png").exists():
        bad.append("missing: circle.png")
    for b in bad:
        print(b)
    if bad:
        return 1
    print(f"ok {sum(1 for _ in glow_sources())} glow images + circle")
    return 0


def main():
    if "--check" in sys.argv:
        sys.exit(check())
    OUT.mkdir(parents=True, exist_ok=True)
    borders = {}
    for name, (bg, bc, bw, r, sh, shc) in BOXES.items():
        w = h = 2 * r + 4                      # 모서리 2개 + 가운데 4pt (가운데는 한 색이라 늘려도 같음)
        s, cr = surface(w, h + sh)
        box(cr, w, h, bg, bc, bw, r, sh, shc)
        s.write_to_png(str(OUT / f"{name}.png"))
        borders[name] = [r * S, (r + sh) * S, r * S, r * S]

    # 닫기 X: 44 × 44 + 그림자 3, 흰 막대 20 × 4 두 개를 ±45° (늘리지 않음)
    s, cr = surface(44, 47)
    box(cr, 44, 44, "#e0525a", "#6b3f2a", 3, 12, 3, "#6b3f2a")
    for a in (45, -45):
        cr.save(); cr.translate(22, 22); cr.rotate(math.radians(a))
        rrect(cr, -10, -2, 20, 4, 2); cr.set_source_rgba(*rgb("#fff7e8")); cr.fill(); cr.restore()
    s.write_to_png(str(OUT / "x_btn.png"))
    borders["x_btn"] = [0, 0, 0, 0]

    # 메인 화면 냄새 점선 (프로토타입 SVG 390 × 140 그대로)
    s, cr = surface(390, 140)
    cr.set_line_width(5); cr.set_line_cap(cairo.LINE_CAP_ROUND); cr.set_dash([2, 10])
    cr.set_source_rgba(*rgb("#fff6e4", 0.9))
    for (x0, y0), c1, c2, end, s2, end2 in (
        ((150, 18), (120, 40), (96, 10), (70, 34), (30, 52), (4, 44)),
        ((240, 18), (270, 42), (292, 12), (318, 36), (360, 56), (388, 46)),
    ):
        cr.move_to(x0, y0); cr.curve_to(*c1, *c2, *end)
        # SVG 'S': 첫 조절점 = 앞 곡선의 둘째 조절점을 끝점 기준으로 뒤집은 점
        cr.curve_to(2 * end[0] - c2[0], 2 * end[1] - c2[1], *s2, *end2)
        cr.stroke()
    s.write_to_png(str(OUT / "smell_paths.png"))
    borders["smell_paths"] = [0, 0, 0, 0]

    # 시계 · 원형 게이지용 흰 원 (가장자리는 cairo 안티에일리어스로 부드럽게). 유니티에서 Filled Radial360으로 채움
    c = cairo.ImageSurface(cairo.FORMAT_ARGB32, 96, 96)
    cr = cairo.Context(c)
    cr.arc(48, 48, 47, 0, 2 * math.pi); cr.set_source_rgba(1, 1, 1, 1); cr.fill()
    c.write_to_png(str(OUT / "circle.png"))
    borders["circle"] = [0, 0, 0, 0]

    write_fx(borders)
    write_tut(borders)
    write_map(borders)
    write_loading(borders)
    glows = write_glows()

    (OUT / "borders.json").write_text(json.dumps(borders, indent=1), encoding="utf-8")
    print("wrote", len(borders), "images +", glows, "glow images to", OUT)


if __name__ == "__main__":
    main()
