// 화면 만들기 도구: 프로토타입 img() · txt() · bung()처럼 왼쪽 위 기준 px 좌표로 놓는다 → anchoredPosition = (x, -y)
using System;
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.UI;

[NoAutoStaticsCleanup]   // 바뀌지 않는 색 값만 있음
public static class Ui
{
    public static readonly Color Ink = Hex("#3a2416"), Cream = Hex("#fff7e8");
    public static readonly Color ShBrown = Hex("#8a4b16"), ShGreen = Hex("#3f7a22");
    public const float GlowPad = 0.15f;   // 빛남 그림이 원본보다 한쪽마다 더 큰 비율 (tools/gen_unity_ui.py GLOW_PAD)

    public static Color Hex(string h) => ColorUtility.TryParseHtmlString(h, out var c) ? c : Color.magenta;

    public static RectTransform Node(Transform p, float x, float y, float w, float h, string name = null)
    {
        var r = (RectTransform)new GameObject(name ?? "node", typeof(RectTransform)).transform;
        r.SetParent(p, false);
        r.anchorMin = r.anchorMax = r.pivot = new Vector2(0, 1);
        r.anchoredPosition = new Vector2(x, -y);
        r.sizeDelta = new Vector2(w, h);
        return r;
    }

    // 가운데 피벗: (cx, cy)가 가운데, rot = CSS rotate(시계 방향 +) → 유니티는 반시계가 +라 뒤집음
    public static RectTransform Center(Transform p, float cx, float cy, float w, float h, float rot = 0, string name = null)
    {
        var r = Node(p, cx, cy, w, h, name);
        r.pivot = new Vector2(0.5f, 0.5f);
        r.localEulerAngles = new Vector3(0, 0, -rot);
        return r;
    }

    // 그림이 없으면 하얀 네모 대신 안 보이게 (프로토타입에서 깨진 그림이 안 보이는 것과 같게)
    public static RawImage Img(Transform p, string path, float x, float y, float w, float h)
    {
        var ri = Node(p, x, y, w, h, path).gameObject.AddComponent<RawImage>();
        ri.texture = Art.Tex(path);
        ri.raycastTarget = false;
        ri.enabled = ri.texture != null;
        return ri;
    }

    // path 그림의 빛남(ui/gen/glow/<파일 이름>)을 (x, y, w, h)보다 한쪽마다 15%씩 넓게. 원본보다 먼저 놓아야 뒤에 깔림
    public static RawImage Glow(Transform p, string path, float x, float y, float w, float h) =>
        Img(p, "ui/gen/glow/" + path.Substring(path.LastIndexOf('/') + 1), x - w * GlowPad, y - h * GlowPad, w * (1 + 2 * GlowPad), h * (1 + 2 * GlowPad));

    // CSS object-fit: contain — 그림 비율을 지키며 칸 안에 가운데로
    public static RawImage Contain(Transform p, string path, float x, float y, float w, float h)
    {
        var t = Art.Tex(path);
        if (t != null)
        {
            var k = Mathf.Min(w / t.width, h / t.height);
            x += (w - t.width * k) / 2; y += (h - t.height * k) / 2; w = t.width * k; h = t.height * k;
        }
        return Img(p, path, x, y, w, h);
    }

    // CSS border-image: url(path) slice fill / border stretch — 네 변을 slice px로 잘라 border px 두께로 그림
    public static Image Panel9(Transform p, string path, int slice, float border, float x, float y, float w, float h) =>
        Panel9(p, path, Vector4.one * slice, border, x, y, w, h);

    // 네 변이 다른 자르기 (왼, 아래, 오른, 위 그림 px): 위 변이 화면에서 top px, 나머지 변은 같은 비율
    public static Image Panel9(Transform p, string path, Vector4 slice, float top, float x, float y, float w, float h)
    {
        var im = Node(p, x, y, w, h, path).gameObject.AddComponent<Image>();
        im.sprite = Art.Border(path, slice, top);
        im.type = Image.Type.Sliced;
        im.raycastTarget = false;
        im.enabled = im.sprite != null;
        return im;
    }

    // UI 부품 v2 (ui/common, 모서리만 둥근 박스) 9칸 자르기: 위·왼·오른 = 그림 높이 30%, 아래 = 36% (docs/dev/2026-12-13-ui-parts-v2.md)
    static readonly Dictionary<string, Vector4> PartCut = new Dictionary<string, Vector4>
    {
        ["ui_topbar_bg"] = new Vector4(42, 50, 42, 42),
        ["ui_counter_pill"] = new Vector4(41, 49, 41, 41),
        ["ui_progress_frame"] = new Vector4(28, 33, 28, 28),
        ["ui_progress_fill"] = new Vector4(25, 30, 25, 25),
        ["ui_panel_next_upgrade"] = new Vector4(59, 71, 59, 59),
        ["ui_btn_green_normal"] = new Vector4(48, 58, 48, 48),
        ["ui_btn_orange_normal"] = new Vector4(48, 58, 48, 48),
        ["ui_btn_gray_disabled"] = new Vector4(48, 58, 48, 48),
        ["ui_map_title_bar"] = new Vector4(44, 53, 44, 44),   // 지도 (docs/dev/2026-12-14-map-classic.md)
        ["ui_tab_on"] = new Vector4(41, 50, 41, 41),
        ["ui_tab_off"] = new Vector4(41, 50, 41, 41),
        ["ui_row_card"] = new Vector4(51, 61, 51, 51),
        ["ui_note_card"] = new Vector4(61, 73, 61, 61),
        ["shop_card_pack"] = new Vector4(44, 56, 44, 44),   // 상점 (ui/shop, docs/dev/2026-12-14-shop.md 6절)
        ["shop_card"] = new Vector4(48, 64, 48, 48),
    };

    // UI 부품 v2를 9칸으로: 위 테두리 = 표시 높이 × 0.3 (그림을 그 높이로 줄였을 때와 같은 비율), top을 주면 그 두께
    public static Image Part(Transform p, string name, float x, float y, float w, float h, float top = 0) =>
        Panel9(p, (name.StartsWith("shop_") ? "ui/shop/" : "ui/common/") + name, PartCut[name], top > 0 ? top : h * .3f, x, y, w, h);

    // 9칸 진행 바 채움: 0이면 숨기고, 작아도 왼+오른 테두리보다 좁히지 않음 (더 좁으면 모서리가 깨짐)
    public static void Fill9(Image im, float full, float ratio)
    {
        if (im.sprite == null) return;
        var b = im.sprite.border * 100 / im.sprite.pixelsPerUnit;   // 화면 테두리 (캔버스 100 기준)
        im.enabled = ratio > 0;
        im.rectTransform.sizeDelta = new Vector2(Mathf.Max(b.x + b.z, full * Mathf.Min(1, ratio)), im.rectTransform.sizeDelta.y);
    }

    // 동그라미 (CSS conic-gradient): 위에서 시계 방향으로 fill만큼 채움
    public static Image Disc(Transform p, float x, float y, float d, Color c, float fill = 1)
    {
        var im = Node(p, x, y, d, d, "disc").gameObject.AddComponent<Image>();
        im.sprite = Art.Sliced("circle");
        im.type = Image.Type.Filled;
        im.fillMethod = Image.FillMethod.Radial360;
        im.fillOrigin = (int)Image.Origin360.Top;
        im.fillClockwise = true;
        im.fillAmount = fill;
        im.color = c;
        im.raycastTarget = false;
        im.enabled = im.sprite != null;
        return im;
    }

    // ui/gen/ 9칸 늘이기 그림. 그림자가 그림 안에 있어서 h에 그림자 높이를 더해서 넘긴다
    public static Image Sliced(Transform p, string genName, float x, float y, float w, float h)
    {
        var im = Node(p, x, y, w, h, genName).gameObject.AddComponent<Image>();
        im.sprite = Art.Sliced(genName);
        im.type = Image.Type.Sliced;
        im.raycastTarget = false;
        im.enabled = im.sprite != null;
        return im;
    }

    // 프로토타입 .t (line-height 1): 높이 = 글자 크기, 줄 가운데에 글자
    public static Text Txt(Transform p, string s, float x, float y, float w, float size, TextAnchor a = TextAnchor.MiddleLeft, Color? c = null)
    {
        var t = Node(p, x, y, w, size, "t").gameObject.AddComponent<Text>();
        t.font = Art.Font;
        t.text = s;
        t.fontSize = Mathf.RoundToInt(size);
        t.alignment = a;
        t.color = c ?? Ink;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.supportRichText = false;
        t.raycastTarget = false;
        return t;
    }

    // 여러 줄 글자: Wrap으로 나눈 줄을 lineH 간격으로 (줄 높이 가운데에 글자, 첫 줄은 indent만큼 비움). 마지막 줄을 돌려줌
    public static Text Lines(Transform p, List<string> lines, float x, float y, float w, float size, float lineH, float indent = 0, Color? c = null)
    {
        Text last = null;
        for (int i = 0; i < lines.Count; i++)
            last = Txt(p, lines[i], x + (i == 0 ? indent : 0), y + i * lineH + (lineH - size) / 2, w, size, TextAnchor.MiddleLeft, c);
        return last;
    }

    // 강화 '이름 값'에서 끝의 값만 빨간 갈색 (docs/dev/2026-12-13-upgrade-label.md). 값은 띄어쓰기 없는 한 낱말이라 늘 마지막 줄 끝
    public static void UpTag(Text t, string tag)
    {
        if (!t.text.EndsWith(tag)) return;
        t.supportRichText = true;
        t.text = t.text.Substring(0, t.text.Length - tag.Length) + "<color=#c8381f>" + tag + "</color>";
    }

    public static float Width(string s, int size)
    {
        var f = Art.Font;
        f.RequestCharactersInTexture(s, size);
        float w = 0;
        foreach (var ch in s) if (f.GetCharacterInfo(ch, out var ci, size)) w += ci.advance;
        return w;
    }

    // white-space:normal + word-break:keep-all: 띄어쓰기에서만 줄을 바꿈 (유니티 Text는 한글 낱자에서도 끊어서 직접)
    public static List<string> Wrap(string s, int size, float w, float indent = 0)
    {
        var lines = new List<string>();
        var cur = "";
        foreach (var word in s.Split(' '))
        {
            var next = cur.Length == 0 ? word : cur + " " + word;
            if (cur.Length > 0 && Width(next, size) > w - (lines.Count == 0 ? indent : 0)) { lines.Add(cur); cur = word; }
            else cur = next;
        }
        lines.Add(cur);
        return lines;
    }

    // .sh (갈색) / .shg (초록): text-shadow 0 2px, 1px 0, -1px 0, 0 -1px
    public static void Outline(Text t, Color c) => t.gameObject.AddComponent<TextShadows>().color = c;

    // 떠오르는 글자 (.float · up): (x, y)에서 0.9초 동안 위로 36 올라가며 투명해짐, 0.95초에 지움. cost = 재료비(작고 빨간 테두리)
    public static RectTransform Float(Transform layer, string s, float x, float y, bool cost = false)
    {
        var t = Txt(layer, s, x, y, 80, cost ? 18 : 20, TextAnchor.MiddleLeft, Cream);
        Outline(t, Hex(cost ? "#9e2f2a" : "#8a4b16"));
        var r = t.rectTransform;
        Tween.Move(r, new Vector2(x, y - 36), .9f, 1, 0);
        Tween.After(r, .95f, () => UnityEngine.Object.Destroy(r.gameObject));
        return r;
    }

    // 팁 (docs/dev/2026-12-16-tip.md 3절): 금동전 16 + 반짝 + '+n' 금색 · 진갈색 테두리, Float처럼 위로 떠오르며 사라짐
    public static readonly Color TipGold = Hex("#e8a317");
    public static RectTransform TipFloat(Transform layer, int tip, float x, float y)
    {
        var r = Node(layer, x, y, 90, 20, "tip");
        Img(r, "ui/icons/icon_coin", 0, 2, 16, 16).raycastTarget = false;
        var sp = Center(r, 13, 4, 14, 14, 0, "sparkle");
        Img(sp, "ui/gen/fx_sparkle", 0, 0, 14, 14).raycastTarget = false;
        Tween.Keys(sp, .5f, Vector2.one * .4f, Vector2.one * 1.3f, Vector2.one);
        var t = Txt(r, "+" + Names.Won(tip), 19, 0, 70, 18, TextAnchor.MiddleLeft, TipGold);
        Outline(t, Hex("#5a2d0c"));
        Tween.Move(r, new Vector2(x, y - 36), .9f, 1, 0);
        Tween.After(r, .95f, () => UnityEngine.Object.Destroy(r.gameObject));
        return r;
    }

    // 투명한 누름 영역. 비활성이면 소리 없이 흔들기 (프로토타입 aria-disabled)
    public static Button Btn(Transform p, float x, float y, float w, float h, Action onClick, bool disabled = false, string sfx = "tap")
    {
        var r = Node(p, x, y, w, h, "btn");
        r.gameObject.AddComponent<Image>().color = Color.clear;
        var b = r.gameObject.AddComponent<Button>();
        b.transition = Selectable.Transition.None;
        b.navigation = new Navigation { mode = Navigation.Mode.None };
        b.onClick.AddListener(() =>
        {
            if (disabled) { Tween.Shake(r); return; }
            if (sfx != null) Sound.Sfx(sfx);
            onClick?.Invoke();
        });
        return b;
    }

    // 강화 아이콘 (프로토타입 upInfo의 그림 부분): 틀 / 붕어빵 2개 / 그 메뉴 붕어빵
    public static void UpIcon(Transform p, UpgradeDef u)
    {
        if (u.Kind == "slot") Img(p, "ui/icons/icon_mold", 7, 4, 38, 42);
        else if (u.Kind == "rack") { Bung(p, "flour", new[] { "redbean" }, 36, 12, 4); Bung(p, "flour", new[] { "redbean" }, 40, 6, 16); }
        else { var m = Config.Menu[u.Menu]; Bung(p, m.Batter, m.Fill, 44, 4, 10); }
    }

    // 붕어빵 = 반죽 색 몸통 + 아래 도장 (프로토타입 bung()과 같은 규칙)
    public static RectTransform Bung(Transform p, string batter, IList<string> fills, float w, float x = 0, float y = 0)
    {
        float h = w * 111 / 170, d = h * (fills.Count > 1 ? 0.6f : 0.72f), cx = w * 0.45f, cy = h * 0.85f, gap = w * 0.02f;
        var xs = fills.Count == 1 ? new[] { cx - d / 2 } : new[] { cx - d - gap / 2, cx + gap / 2 };
        var r = Node(p, x, y, w, cy + d / 2, "bung");
        Img(r, GameRes.Body(batter), 0, 0, w, h);
        for (int k = 0; k < fills.Count && k < xs.Length; k++)
            Img(r, GameRes.Stamp(fills[k]), xs[k], cy - d / 2, d, d);
        return r;
    }
}

// 글자 그림자 4방향을 한 번씩만 (Shadow 컴포넌트를 쌓으면 그림자가 그림자를 또 복사함)
[NoAutoStaticsCleanup]
public class TextShadows : BaseMeshEffect
{
    public Color color;
    static readonly Vector3[] Offsets = { new Vector3(0, -2), new Vector3(1, 0), new Vector3(-1, 0), new Vector3(0, 1) };

    public override void ModifyMesh(VertexHelper vh)
    {
        if (!IsActive()) return;
        var src = new List<UIVertex>();
        vh.GetUIVertexStream(src);
        var all = new List<UIVertex>(src.Count * (Offsets.Length + 1));
        foreach (var o in Offsets)
            foreach (var v0 in src)
            {
                var v = v0;
                v.position += o;
                v.color = color;
                all.Add(v);
            }
        all.AddRange(src);
        vh.Clear();
        vh.AddUIVertexTriangleStream(all);
    }
}

// 가로 그러데이션 (왼쪽 투명 → 오른쪽 color): 꼭짓점 색으로 그려서 그림이 필요 없음 (재료 쟁반 부재료 줄 오른쪽 흐림)
public class HFade : MaskableGraphic
{
    protected override void OnPopulateMesh(VertexHelper vh)
    {
        var r = GetPixelAdjustedRect();
        Color32 c = color, clear = color;
        clear.a = 0;
        vh.Clear();
        vh.AddVert(new Vector3(r.xMin, r.yMin), clear, Vector2.zero);
        vh.AddVert(new Vector3(r.xMin, r.yMax), clear, Vector2.zero);
        vh.AddVert(new Vector3(r.xMax, r.yMax), c, Vector2.zero);
        vh.AddVert(new Vector3(r.xMax, r.yMin), c, Vector2.zero);
        vh.AddTriangle(0, 1, 2);
        vh.AddTriangle(2, 3, 0);
    }
}
