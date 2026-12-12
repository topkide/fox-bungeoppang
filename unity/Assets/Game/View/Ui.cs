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

    // 그림이 없으면 하얀 네모 대신 안 보이게 (프로토타입에서 깨진 그림이 안 보이는 것과 같게)
    public static RawImage Img(Transform p, string path, float x, float y, float w, float h)
    {
        var ri = Node(p, x, y, w, h, path).gameObject.AddComponent<RawImage>();
        ri.texture = Art.Tex(path);
        ri.raycastTarget = false;
        ri.enabled = ri.texture != null;
        return ri;
    }

    // ui/gen/ 9칸 늘이기 그림. 그림자가 그림 안에 있어서 h에 그림자 높이를 더해서 넘긴다
    public static Image Sliced(Transform p, string genName, float x, float y, float w, float h)
    {
        var im = Node(p, x, y, w, h, genName).gameObject.AddComponent<Image>();
        im.sprite = Art.Sliced(genName);
        im.type = Image.Type.Sliced;
        im.raycastTarget = false;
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

    // 여러 줄 글자: Wrap으로 나눈 줄을 lineH 간격으로 (줄 높이 가운데에 글자, 첫 줄은 indent만큼 비움)
    public static void Lines(Transform p, List<string> lines, float x, float y, float w, float size, float lineH, float indent = 0, Color? c = null)
    {
        for (int i = 0; i < lines.Count; i++)
            Txt(p, lines[i], x + (i == 0 ? indent : 0), y + i * lineH + (lineH - size) / 2, w, size, TextAnchor.MiddleLeft, c);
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
        Img(r, "props/bungeoppang/prop_bung_body_" + batter, 0, 0, w, h);
        for (int k = 0; k < fills.Count && k < xs.Length; k++)
            Img(r, "props/bungeoppang/prop_bung_stamp_" + fills[k], xs[k], cy - d / 2, d, d);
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
