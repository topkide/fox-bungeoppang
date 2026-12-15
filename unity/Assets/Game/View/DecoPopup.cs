// 꾸미기 팝업 · 사기 · 입기 연출 (docs/dev/2026-12-14-deco-outfit.md 5.2 · 5.3, 배치: 디자인 캔버스 「꾸미기 · 여우 옷」 보드)
// 보석 칸(패널 밖) · 미리보기(여우 + 받침대 위 고른 옷 + 붕어빵 값 %) · 옷 칸 3 × 2 · 큰 버튼 (입는 중 · 입기 · 사기 · 보석 모자람 · 상점에서)
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

public static partial class Popups
{
    const float DecoH = 620, DecoX = (390 - W) / 2, DecoY = (844 - DecoH) / 2;   // 패널 (24, 112)
    const float PrevX = 16, PrevY = 40;                                         // 미리보기 칸 (패널 안, 310 × 196)
    static readonly Color DecoRed = Ui.Hex("#c8381f"), DecoGray = Ui.Hex("#7d777c"), NoteInk = Ui.Hex("#6b4a33");
    static string decoPick;
    static Text decoGems, decoPct;
    static RectTransform decoWear, decoCheck, toast;

    public static string OutfitPath(string id) => "ui/deco/outfit_" + id;
    static string Pct(float bonus) => "+" + Mathf.RoundToInt(bonus * 100) + "%";

    // 처음 열면 입은 옷이 골라져 있음
    public static void Deco() => Deco(Game.I.P.Save.outfit);

    static void Deco(string pick)
    {
        var p = Game.I.P;
        var o = Config.Outfits.FirstOrDefault(x => x.Id == pick) ?? Config.Outfits[0];
        decoPick = o.Id;
        var root = Open("deco");
        decoGems = GemPill(root, 64, 96).text;
        var panel = RibbonPanel(root, DecoY, DecoH, "꾸미기");

        // 미리보기: 여우(메인과 같은 숨쉬기) · 받침대 위 고른 옷(긴 쪽 92, 바닥 맞춤, 2초에 한 번 둥실) · '붕어빵 값 +n%'
        var prev = Ui.Node(panel, PrevX, PrevY, 310, 196, "preview");
        Ui.Part(prev, "ui_note_card", 0, 0, 310, 196, 18);
        MainScreen.Breathe(Ui.Img(prev, MainScreen.FoxIdle, 6, 8, 150, 150));
        Ui.Img(prev, "ui/deco/deco_stand", 172, 104, 120, 66);
        var bob = Ui.Node(prev, 184, 10, 96, 100, "bob");
        var t = Art.Tex(OutfitPath(o.Id));
        float k = t ? 92f / Mathf.Max(t.width, t.height) : 0, ow = t ? t.width * k : 92, oh = t ? t.height * k : 92;
        decoWear = Ui.Img(bob, OutfitPath(o.Id), (96 - ow) / 2, 100 - oh, ow, oh).rectTransform;
        Bob(bob);
        string pct = Pct(o.Bonus);
        float w1 = Ui.Width("붕어빵 값 ", 18), w2 = Ui.Width(pct, 22), x0 = (310 - w1 - w2) / 2;
        Ui.Txt(prev, "붕어빵 값", x0, 162, w1, 18);
        decoPct = Ui.Txt(prev, pct, x0 + w1, 160, w2 + 2, 22, TextAnchor.MiddleLeft, DecoRed);

        // 옷 칸 3 × 2 (칸 96, 가로 간격 10, 줄 간격 26)
        decoCheck = null;
        for (int i = 0; i < Config.Outfits.Length && i < 6; i++)   // shortcut: 칸은 6개까지 (3 × 2), 옷이 더 늘면 스크롤로
            Tile(panel, Config.Outfits[i], 17 + i % 3 * 106, 250 + i / 3 * 122, p);

        DecoButton(panel, o, p);
    }

    // 옷 칸: 고른 칸은 _on. 칸 안 옷(긴 쪽 52) · '+n%', 칸 아래 줄: 입는 중 체크(오른쪽 위) · 보석 값 · 상점 표시
    static void Tile(Transform panel, OutfitDef o, float x, float y, Progress p)
    {
        var b = Ui.Btn(panel, x, y, 96, 96, () => PickOutfit(o.Id)).transform;
        Ui.Img(b, o.Id == decoPick ? "ui/deco/ui_item_tile_on" : "ui/deco/ui_item_tile", 0, 0, 96, 96);
        Ui.Contain(b, OutfitPath(o.Id), 22, 9, 52, 52);
        Ui.Txt(b, Pct(o.Bonus), 0, 64, 96, 15, TextAnchor.MiddleCenter, DecoRed);
        if (o.Id == p.Save.outfit) decoCheck = Ui.Img(b, "ui/map/icon_check", 78, -6, 24, 24).rectTransform;
        else if (p.Owns(o.Id)) return;
        else if (o.PriceType == "gem") IconsText(b, 96, 107.5f, 3, new[] { ("ui/icons/icon_gem", 16f, 14f) }, o.Price.ToString(), 14, Ui.Ink);
        else IconsText(b, 96, 107.5f, 3, new[] { ("ui/icons/icon_shop", 17f, 18f) }, "", 14, Ui.Ink);
    }

    static void PickOutfit(string id)
    {
        Deco(id);
        Tween.Keys(decoWear, .25f, Vector2.one * .8f, Vector2.one * 1.12f, Vector2.one);   // 미리보기 옷이 톡 바뀜
    }

    // 큰 버튼 (310 × 56): 입는 중(회색) · 가진 옷 [입기] · 보석 충분 [보석 n 사기] · 보석 모자람(회색 자물쇠 + 위 쪽지) · cash · pack [상점에서]
    static void DecoButton(Transform panel, OutfitDef o, Progress p)
    {
        const float bx = 16, by = 548, bw = 310, bh = 56, cy = 26;
        bool worn = o.Id == p.Save.outfit, owned = p.Owns(o.Id), gem = o.PriceType == "gem";
        if (worn || (!owned && gem && !p.CanBuyOutfit(o)))   // 버튼 아님: 눌러도 아무 일 없음
        {
            var g = Ui.Node(panel, bx, by, bw, bh, "btn-off");
            Ui.Part(g, "ui_btn_gray_disabled", 0, 0, bw, bh, 12);
            if (worn) { IconsText(g, bw, cy, 6, new[] { ("ui/map/icon_check", 26f, 26f) }, "입는 중", 21, Ui.Cream, DecoGray); return; }
            IconsText(g, bw, cy, 6, new[] { ("ui/map/icon_lock", 18f, 22f), ("ui/icons/icon_gem", 24f, 21f) }, o.Price.ToString(), 21, Ui.Cream, DecoGray);
            var note = Ui.Node(panel, bx, 498, bw, 44, "gem-note");
            Ui.Part(note, "ui_note_card", 0, 0, bw, 44, 13);
            IconsText(note, bw, 20, 6, new[] { ("ui/icons/icon_gem", 18f, 16f) }, "보석은 처음 가는 지역으로 이사하면 받아요", 14, NoteInk);
            return;
        }
        var none = new (string, float, float)[0];
        if (owned || gem)
        {
            var b = Ui.Btn(panel, bx, by, bw, bh, () => PutOn(o), false, null).transform;   // 소리는 연출에서
            Ui.Part(b, "ui_btn_green_normal", 0, 0, bw, bh, 12);
            if (owned) IconsText(b, bw, cy, 6, none, "입기", 21, Ui.Cream, Ui.ShGreen);
            else IconsText(b, bw, cy, 6, new[] { ("ui/icons/icon_gem", 24f, 21f) }, o.Price + " 사기", 21, Ui.Cream, Ui.ShGreen);
            return;
        }
        var shop = Config.Shop.FirstOrDefault(x => x.Outfit == o.Id);   // 붕어빵 탈 → 그 카드, 파란 앞치마 → 초보자 패키지
        var s = Ui.Btn(panel, bx, by, bw, bh, () => Shop(shop?.Id)).transform;
        Ui.Part(s, "ui_btn_orange_normal", 0, 0, bw, bh, 12);
        IconsText(s, bw, cy, 6, new[] { ("ui/icons/icon_shop", 26f, 27f) }, "상점에서", 21, Ui.Cream, Ui.ShBrown);
    }

    // 사기 → 입기. 사기: 보석 칸 숫자가 세면서 줄고 '-n'이 떠오름 (upgrade). 입기: 받침대 옷이 여우 쪽으로 톡 + 반짝 (done) · '+n%' 1.25배 톡 · 체크가 새 칸에서 톡
    static void PutOn(OutfitDef o)
    {
        var p = Game.I.P;
        int before = p.Save.gems;
        bool buy = !p.Owns(o.Id);
        if (buy ? !p.BuyOutfit(o.Id) : !p.Wear(o.Id)) return;   // 빠른 두 번 탭: 두 번째는 아무것도 안 바꿈
        Game.I.Refresh();   // 저장 + 메인 꾸미기 버튼 아이콘
        Deco(o.Id);

        var fx = Ui.Node(Game.I.PopLayer, 0, 0, 390, 844, "deco-fx");   // 팝업보다 위
        var anim = fx.gameObject.AddComponent<ReceiptAnim>();
        float at = 0;
        if (buy)
        {
            var gems = decoGems;
            int after = p.Save.gems;
            anim.Track(0, .4f, q => { if (gems) gems.text = Mathf.RoundToInt(Mathf.Lerp(before, after, q)).ToString(); });
            var minus = Ui.Txt(fx, "-" + o.Price, 124, 72, 60, 18, TextAnchor.MiddleLeft, DecoRed);
            Ui.Outline(minus, Ui.Cream);
            var mr = minus.rectTransform;
            var home = mr.anchoredPosition;
            anim.Track(0, .8f, q => { mr.anchoredPosition = home + new Vector2(0, 22 * q); minus.color = new Color(DecoRed.r, DecoRed.g, DecoRed.b, 1 - q * q); });
            anim.Sfx(0, "upgrade");
            at = .45f;
        }

        var size = decoWear.rect.size;
        var from = new Vector2(DecoX + PrevX + 184 + 48, DecoY + PrevY + 110 - size.y / 2);
        var to = new Vector2(DecoX + PrevX + 81, DecoY + PrevY + 70);   // 여우 얼굴 쯤
        var fly = Ui.Center(fx, from.x, from.y, size.x, size.y, 0, "fly");
        var fi = Ui.Img(fly, OutfitPath(o.Id), 0, 0, size.x, size.y);
        fi.raycastTarget = false;
        anim.Track(at, .35f, q =>
        {
            var e = 1 - (1 - q) * (1 - q);
            var pos = Vector2.Lerp(from, to, e) + new Vector2(0, -40 * Mathf.Sin(Mathf.PI * q));   // 위로 둥글게
            fly.anchoredPosition = new Vector2(pos.x, -pos.y);
            fly.localScale = Vector3.one * Mathf.Lerp(1, .4f, e);
            fi.color = new Color(1, 1, 1, q < .8f ? 1 : (1 - q) / .2f);
        });

        var pct = decoPct.rectTransform;
        var check = decoCheck;
        if (check) check.localScale = Vector3.zero;   // 새 칸 체크는 옷이 닿을 때 톡
        anim.Sfx(at + .35f, "done");
        Tween.After(fx, at + .35f, () =>
        {
            var sp = Ui.Node(fx, 0, 0, 390, 844, "sparkles");   // 등록하자마자 보이지 않게 이때 만듦
            UpgradeFx.Sparkles(sp, sp.gameObject.AddComponent<ReceiptAnim>(), to, 0);
            if (pct) Tween.Keys(pct, .3f, Vector2.one, Vector2.one * 1.25f, Vector2.one);
            if (check) Tween.Keys(check, .3f, Vector2.zero, Vector2.one * 1.2f, Vector2.one);
        });
        Tween.After(fx, at + 1f, () => Object.Destroy(fx.gameObject));
    }

    // 보석 칸 (패널 밖 왼쪽 위, 꾸미기 · 상점): 칸 · 아이콘 · 숫자(오른쪽 맞춤)를 한 덩이로 (받기 연출이 칸을 톡)
    static (RectTransform pill, Text text) GemPill(RectTransform root, float y, float w)
    {
        var pill = Ui.Node(root, 24, y, w, 34, "gems");
        Ui.Part(pill, "ui_counter_pill", 0, 0, w, 34);
        Ui.Img(pill, "ui/icons/icon_gem", 8, 7, 22, 20);
        return (pill, Ui.Txt(pill, Game.I.P.Save.gems.ToString(), 32, 8, w - 42, 17, TextAnchor.MiddleRight));
    }

    // 패널(그림자 8) + 빨간 리본 제목 + 닫기 (꾸미기 · 상점 · 첫 실행 약관은 닫기 없이)
    public static RectTransform RibbonPanel(RectTransform root, float y, float h, string title, bool close = true)
    {
        var panel = Ui.Node(root, DecoX, y, W, h, "panel");
        Ui.Sliced(panel, "panel", 0, 0, W, h + 8);
        Ui.Img(panel, "ui/common/ui_ribbon_red", W / 2 - 80, -26, 160, 60);
        Ui.Outline(Ui.Txt(panel, title, W / 2 - 80, -16, 160, 28, TextAnchor.MiddleCenter, Ui.Cream), Ui.Hex("#8a2a26"));
        if (!close) return panel;
        var x = Ui.Btn(root, DecoX + W - 12 - 44, y + 12, 44, 44, Close).transform;   // 패널 위 층: 패널 안 내용(미리보기 카드)이 나중에 그려져도 안 가림
        Ui.Img(x, "ui/common/ui_btn_close", 0, 0, 44, 44);
        return panel;
    }

    // 둥실: 2초에 한 번 4px 위로 (계속)
    static void Bob(RectTransform r)
    {
        Tween.Path(r, 2, new Vector2(.5f, 0), new PathKey(0, 0, 0, 1, 1), new PathKey(.25f, 0, -2.8f, 1, 1), new PathKey(.5f, 0, -4, 1, 1), new PathKey(.75f, 0, -2.8f, 1, 1), new PathKey(1, 0, 0, 1, 1));
        Tween.After(r, 2, () => Bob(r));
    }

    // 아이콘 몇 개 + 글자 한 줄을 가로 가운데로 (CSS flex gap), 높이 가운데 cy
    static void IconsText(Transform p, float w, float cy, float gap, (string path, float w, float h)[] icons, string s, int size, Color ink, Color? edge = null)
    {
        float tw = s.Length > 0 ? Ui.Width(s, size) : 0;
        float x = (w - icons.Sum(i => i.w) - gap * (s.Length > 0 ? icons.Length : icons.Length - 1) - tw) / 2;
        foreach (var i in icons) { Ui.Img(p, i.path, x, cy - i.h / 2, i.w, i.h); x += i.w + gap; }
        if (s.Length == 0) return;
        var t = Ui.Txt(p, s, x, cy - size / 2f, tw + 4, size, TextAnchor.MiddleLeft, ink);
        if (edge is Color e) Ui.Outline(t, e);
    }

    // 짧은 알림 (진한 알약, 크림 글자): 팝업 위에 1.2초, 그다음 0.25초 동안 사라짐
    static void Toast(string s)
    {
        if (toast) Object.Destroy(toast.gameObject);
        var t = toast = Ui.Center(Game.I.PopLayer, 195, 632, 250, 44, 0, "toast");
        Ui.Panel9(t, "ui/gen/circle", 48, 22, 0, 0, 250, 44).color = new Color(.23f, .14f, .09f, .88f);
        Ui.Txt(t, s, 0, 13, 250, 17, TextAnchor.MiddleCenter, Ui.Cream);
        Tween.Keys(t, .2f, Vector2.one * .8f, Vector2.one * 1.05f, Vector2.one);
        Tween.After(t, 1.2f, () => Tween.Move(t, new Vector2(195, 624), .25f, 1, 0, false, () => { if (t) Object.Destroy(t.gameObject); }));
    }
}
