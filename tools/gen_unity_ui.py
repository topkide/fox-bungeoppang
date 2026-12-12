"""유니티 팝업용 9칸 늘이기 그림을 프로토타입 CSS 값 그대로 3배 크기로 그린다 (pycairo).

사용: python tools/gen_unity_ui.py
결과: unity/Assets/Resources/art/ui/gen/*.png + borders.json ({"이름": [왼, 아래, 오른, 위] px, 3배 그림 기준})
그림자(box-shadow 0 Npx 0)는 그림 아래쪽에 들어 있다 → 유니티에서 놓을 때 높이를 그림자만큼 더 준다.
"""
import json
import math
from pathlib import Path

import cairo

S = 3   # 3배로 그림
OUT = Path(__file__).resolve().parent.parent / "unity" / "Assets" / "Resources" / "art" / "ui" / "gen"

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


def surface(w, h):
    s = cairo.ImageSurface(cairo.FORMAT_ARGB32, round(w * S), round(h * S))
    cr = cairo.Context(s)
    cr.scale(S, S)
    return s, cr


def main():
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

    (OUT / "borders.json").write_text(json.dumps(borders, indent=1), encoding="utf-8")
    print("wrote", len(borders), "images to", OUT)


if __name__ == "__main__":
    main()
