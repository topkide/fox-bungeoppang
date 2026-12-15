// 상점 팝업 · 받기 연출 (docs/dev/2026-12-14-shop.md 5.2 · 5.3, 배치: 디자인 캔버스 「상점」 보드)
// 보석 칸(패널 밖) · 리본 '상점' · 목록 틀(강화 팝업의 우물 · 위아래 그늘) 안 카드: Shop 탭 줄 순서, 이어진 보석 상품은 한 줄에 3개
// 받는 것은 버튼 밖, 버튼 안은 내는 값만 (원 · 광고 아이콘)
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

public static partial class Popups
{
    const float ShopY = 88, ShopH = 700, ViewY = 58, ViewH = 616;   // 패널 (24, 88), 목록 창 = 우물 (14, 52, 314 × 628) 안
    const float ShopRowH = 84, PackH = 150;
    static readonly Color GemGreen = Ui.Hex("#4f9a2e"), CountInk = Ui.Hex("#7a5a40"), TagEdge = Ui.Hex("#9a2420");
    static RectTransform shopPill, shopList;
    static Text shopGems;
    static readonly Dictionary<string, RectTransform> shopCards = new Dictionary<string, RectTransform>();
    static readonly HashSet<string> paying = new HashSet<string>();   // 결제 · 광고를 기다리는 상품: 결과가 올 때까지 그 버튼만 막음

    // focus: 그 상품 카드까지 밀어서 열고 한 번 반짝 (꾸미기 [상점에서])
    public static void Shop(string focus = null)
    {
        var p = Game.I.P;
        if (p.NewDay(Pay.Today)) Game.I.Persist();
        var root = Open("shop");
        (shopPill, shopGems) = GemPill(root, 34, 108);
        var panel = RibbonPanel(root, ShopY, ShopH, "상점");
        shopList = Well(panel, ViewY, ViewH, 0);
        float listH = FillShop();
        if (focus == null || !shopCards.TryGetValue(focus, out var f)) return;
        shopList.anchoredPosition = new Vector2(0, Mathf.Clamp(-f.anchoredPosition.y - 8, 0, Mathf.Max(0, listH - ViewH)));
        Flash(f);
    }

    // 카드를 다시 그림 (밀어 둔 자리는 그대로) → 목록 높이
    static float FillShop()
    {
        if (!shopList) return 0;
        foreach (Transform c in shopList) Object.Destroy(c.gameObject);
        shopCards.Clear();
        var p = Game.I.P;
        var items = Config.Shop.Where(p.ShopShows).ToList();
        float y = 4, w = Inner - 4;
        for (int i = 0; i < items.Count; i++)
        {
            var s = items[i];
            if (s.Type == "gems")
            {
                var row = items.Skip(i).TakeWhile(x => x.Type == "gems").Take(3).ToList();
                float cw = (w - 20) / 3;
                for (int j = 0; j < row.Count; j++) GemCard(Card(row[j], 2 + j * (cw + 10), y, cw, PackH), row[j], cw);
                i += row.Count - 1;
                y += PackH + 10;
                continue;
            }
            if (s.Type == "pack") PackCard(Card(s, 2, y, w, PackH), s, w);
            else RowCard(Card(s, 2, y, w, ShopRowH), s, w);
            y += (s.Type == "pack" ? PackH : ShopRowH) + 10;
        }
        float h = y - 10 + 4;
        shopList.sizeDelta = new Vector2(Inner, h);
        return h;
    }

    static RectTransform Card(ShopDef s, float x, float y, float w, float h) => shopCards[s.Id] = Ui.Node(shopList, x, y, w, h, s.Id);

    // 패키지: 상자 그림 · 할인 딱지 · 이름 · 받는 것(옷 + %, 보석) · 주황 [가격원]
    static void PackCard(RectTransform c, ShopDef s, float w)
    {
        Ui.Part(c, "shop_card_pack", 0, 0, w, PackH, 22);
        Ui.Contain(c, "ui/shop/shop_starter", 10, 22, 103, 104);
        if (s.Tag > 0)
        {
            Ui.Img(c, "ui/shop/shop_tag", 2, 4, 56, 56);
            var t = Ui.Center(c, 30, 32, 56, 15, -12, "tag");
            Ui.Outline(Ui.Txt(t, s.Tag + "%", 0, 0, 56, 15, TextAnchor.MiddleCenter, Ui.Cream), TagEdge);
        }
        Ui.Txt(c, s.Name, 124, 16, w - 130, 19);
        float x = 124, cy = 63;
        if (s.Outfit != null)
        {
            Ui.Contain(c, OutfitPath(s.Outfit), x, cy - 17, 34, 34);
            x += 44;
            var pct = Pct(Bonus(s.Outfit));
            Ui.Txt(c, pct, x, cy - 7.5f, 50, 15, TextAnchor.MiddleLeft, DecoRed);
            x += Ui.Width(pct, 15) + 10;
        }
        if (s.Gems > 0)
        {
            Ui.Img(c, "ui/icons/icon_gem", x, cy - 9, 20, 18);
            Ui.Txt(c, "+" + s.Gems, x + 23, cy - 10.5f, 80, 21, TextAnchor.MiddleLeft, GemGreen);
        }
        ShopButton(c, s, w - 18 - 122, 92, 122, 46, 19, true);
    }

    // 보석: 위 그림(art/ui/shop/shop_<Key>) · 보석 + Gems · 카드 안 아래 초록 [가격원]
    static void GemCard(RectTransform c, ShopDef s, float cw)
    {
        Ui.Part(c, "shop_card", 0, 0, cw, PackH, 16);
        Ui.Contain(c, "ui/shop/shop_" + s.Id, (cw - 62) / 2, 12, 62, 62);
        IconsText(c, cw, 88, 3, new[] { ("ui/icons/icon_gem", 16f, 14f) }, "+" + s.Gems, 17, GemGreen);
        ShopButton(c, s, 6, 100, cw - 12, 40, 15, false);
    }

    // 한 줄 카드 (무료 보석 · 옷 · 광고 제거): 그림 54 칸 · 이름(+ 받는 보석 · 남은 횟수 / 옷 +%) · 오른쪽 버튼
    static void RowCard(RectTransform c, ShopDef s, float w)
    {
        Ui.Part(c, "ui_row_card", 0, 0, w, ShopRowH, 14);
        const float cy = (ShopRowH - 3) / 2, tx = 72;   // 아래 그늘 3을 뺀 가운데
        var icon = s.Type == "ad" ? "ui/shop/shop_freegem" : s.Type == "noads" ? "ui/shop/shop_noads" : s.Outfit != null ? OutfitPath(s.Outfit) : "ui/icons/icon_gem";
        Ui.Contain(c, icon, 10, cy - 26, 54, 52);
        if (s.PerDay > 0)   // 무료 보석: 이름 아래 '보석 +5 · 남은 수/하루 수'
        {
            var p = Game.I.P;
            Ui.Txt(c, s.Name, tx, cy - 20, w - tx - 80, 16);
            Ui.Img(c, "ui/icons/icon_gem", tx, cy + 6, 16, 14);
            var g = "+" + s.Gems;
            Ui.Txt(c, g, tx + 19, cy + 4.5f, 40, 17, TextAnchor.MiddleLeft, GemGreen);
            Ui.Txt(c, Mathf.Max(0, p.DayLeft(s, Pay.Today)) + "/" + s.PerDay, tx + 19 + Ui.Width(g, 17) + 8, cy + 6.5f, 40, 13, TextAnchor.MiddleLeft, CountInk);
            ShopButton(c, s, w - 10 - 64, cy - 22, 64, 44, 17, false);
            return;
        }
        Ui.Txt(c, s.Name, tx, cy - 8, w - tx - 110, 16);
        if (s.Outfit != null) Ui.Txt(c, Pct(Bonus(s.Outfit)), tx + Ui.Width(s.Name + " ", 16), cy - 8, 50, 16, TextAnchor.MiddleLeft, DecoRed);
        ShopButton(c, s, w - 10 - 96, cy - 22, 96, 44, 17, false);
    }

    static float Bonus(string outfit) => Config.Outfits.FirstOrDefault(o => o.Id == outfit)?.Bonus ?? 0;

    // 버튼: 기다리는 중(회색 + 빙글) · 샀음 / 가진 옷(회색 체크) · 오늘 다 씀(회색 자물쇠) · [가격원] / [광고]
    static void ShopButton(RectTransform c, ShopDef s, float x, float y, float bw, float bh, int size, bool orange)
    {
        var p = Game.I.P;
        float cy = (bh - 4) / 2;
        bool wait = paying.Contains(s.Id), bought = p.Bought(s);
        if (wait || bought || !p.CanGet(s, Pay.Today))
        {
            var g = Ui.Node(c, x, y, bw, bh, "off");
            Ui.Part(g, "ui_btn_gray_disabled", 0, 0, bw, bh, 11);
            if (wait) Spinner(g, bw / 2, cy);
            else if (bought) IconsText(g, bw, cy, 4, new[] { ("ui/map/icon_check", 20f, 20f) }, s.Type == "outfit" ? "가진 옷" : "샀음", 15, Ui.Cream, DecoGray);
            else IconsText(g, bw, cy, 0, new[] { ("ui/map/icon_lock", 16f, 20f) }, "", 15, Ui.Cream);   // 무료 보석 다 씀 (내일 다시)
            return;
        }
        var b = Ui.Btn(c, x, y, bw, bh, () => Get(s)).transform;
        Ui.Part(b, orange ? "ui_btn_orange_normal" : "ui_btn_green_normal", 0, 0, bw, bh, 11);
        if (s.Type == "ad") Ui.Img(b, "ui/icons/icon_ad", (bw - 28) / 2, cy - 13, 28, 26);
        else Ui.Outline(Ui.Txt(b, Names.Won(s.Price) + "원", 0, cy - size / 2f, bw, size, TextAnchor.MiddleCenter, Ui.Cream), orange ? Ui.ShBrown : Ui.ShGreen);
    }

    // 기다리는 동안 빙글: 노란 고리 3/4
    static void Spinner(Transform p, float cx, float cy)
    {
        var r = Ui.Center(p, cx, cy, 22, 22, 0, "spin");
        var im = r.gameObject.AddComponent<Image>();
        im.sprite = Art.Sliced("fx_ring");
        im.type = Image.Type.Filled;
        im.fillMethod = Image.FillMethod.Radial360;
        im.fillAmount = .75f;
        im.raycastTarget = false;
        r.gameObject.AddComponent<Spin>();
    }

    // 결제 · 광고 → 받기. 한 번 누른 버튼은 결과가 올 때까지 막음 (두 번 사지 않게)
    static void Get(ShopDef s)
    {
        if (paying.Contains(s.Id) || !Game.I.P.CanGet(s, Pay.Today)) return;
        paying.Add(s.Id);
        FillShop();
        if (s.Type == "ad") Pay.ShowAd(ok => Paid(s, ok));
        else Pay.Buy(s, ok => Paid(s, ok));
    }

    // shortcut: 진짜 결제를 붙이면 결제가 된 뒤엔 꼭 줘야 함 (지금은 누르기 전에 CanGet으로 막아서 Grant가 거절할 일이 없음)
    static void Paid(ShopDef s, bool ok)
    {
        paying.Remove(s.Id);
        var p = Game.I.P;
        int before = p.Save.gems;
        bool got = ok && p.Grant(s, Pay.Today);
        if (got) Game.I.Refresh();   // 저장 + 메인 보석 · 꾸미기 버튼 옷 · 빨간 점
        if (!IsOpen("shop")) return;   // 기다리다 닫았어도 받은 것은 그대로
        if (!ok) Toast(s.Type == "ad" ? "광고를 볼 수 없어요" : "결제하지 못했어요");
        if (got) Got(s, before);
        else FillShop();
    }

    // 받기 연출: 보석 5개가 카드에서 위 보석 칸으로 (숫자가 세면서 늘고 칸 톡, coin) · 옷은 카드에서 톡 커졌다 사라지며 반짝 (unlock)
    // 패키지는 카드가 접히며 사라짐, 나머지는 버튼이 바로 바뀜 (회색 체크 · 남은 횟수)
    static void Got(ShopDef s, int before)
    {
        var p = Game.I.P;
        shopCards.TryGetValue(s.Id, out var card);
        var from = card ? StagePos(card) : new Vector2(195, 422);
        var fx = Ui.Node(Game.I.PopLayer, 0, 0, 390, 844, "shop-fx");   // 팝업보다 위
        var anim = fx.gameObject.AddComponent<ReceiptAnim>();
        if (s.Gems > 0) GemsFly(fx, anim, new[] { from }, shopPill, shopGems, before, p.Save.gems);
        if (s.Outfit != null)
        {
            var o = Ui.Center(fx, from.x, from.y, 56, 56, 0, "outfit");
            Ui.Contain(o, OutfitPath(s.Outfit), 0, 0, 56, 56);
            anim.Track(0, .55f, q => o.localScale = Vector3.one * (q < .4f ? Mathf.Lerp(.6f, 1.4f, q / .4f) : Mathf.Lerp(1.4f, 0, (q - .4f) / .6f)));
            anim.Sfx(0, "unlock");
            Tween.After(fx, .25f, () =>
            {
                var sp = Ui.Node(fx, 0, 0, 390, 844, "sparkles");
                UpgradeFx.Sparkles(sp, sp.gameObject.AddComponent<ReceiptAnim>(), from, 0);
            });
        }
        if (card && !p.ShopShows(s))   // 산 패키지: 접히며 사라지고 아래 카드가 올라옴
        {
            Tween.Keys(card, .3f, Vector2.one, new Vector2(1, 0));
            Tween.After(fx, .32f, () => FillShop());
        }
        else FillShop();
        Tween.After(fx, 1.2f, () => Object.Destroy(fx.gameObject));
    }

    // 보석이 from마다 5개씩 위 보석 칸(24, 34) 아이콘으로 날아감 + 숫자가 세며 늘고 칸 톡 + coin (상점 · 도감 보상 받기)
    static void GemsFly(RectTransform fx, ReceiptAnim anim, IList<Vector2> froms, RectTransform pill, Text gems, int before, int after)
    {
        var to = new Vector2(24 + 19, 34 + 17);   // 보석 칸 아이콘
        for (int k = 0; k < froms.Count; k++)
            for (int i = 0; i < 5; i++)
            {
                var from = froms[k];
                var g = Ui.Center(fx, from.x, from.y, 22, 20, 0, "gem");
                Ui.Img(g, "ui/icons/icon_gem", 0, 0, 22, 20);
                g.localScale = Vector3.zero;
                var start = from + new Vector2((i - 2) * 14, i % 2 * 12 - 6);
                anim.Track(k * .1f + i * .06f, .5f, q =>
                {
                    var pos = Vector2.Lerp(start, to, q * q) + new Vector2(0, -30 * Mathf.Sin(Mathf.PI * q));
                    g.anchoredPosition = new Vector2(pos.x, -pos.y);
                    g.localScale = Vector3.one * Mathf.Min(1, q / .15f);
                    if (q >= 1) g.localScale = Vector3.zero;
                });
            }
        float end = .4f + Mathf.Max(0, froms.Count - 1) * .1f;
        anim.Track(.4f, .45f + end - .4f, q => { if (gems) gems.text = Mathf.RoundToInt(Mathf.Lerp(before, after, q)).ToString(); });
        anim.Sfx(.4f, "coin");
        Tween.After(fx, end + .1f, () => { if (pill) Tween.Keys(pill, .25f, Vector2.one, Vector2.one * 1.15f, Vector2.one); });
    }

    // 카드 한 번 반짝: 뒤에 노란 빛(카드보다 8 크게, 0.25초 켜고 0.6초 끔) + 카드가 톡 (1.04배)
    static void Flash(RectTransform card)
    {
        var sz = card.rect.size;
        var pos = card.anchoredPosition;
        var glow = Ui.Panel9(shopList, "ui/gen/circle", 48, 22, pos.x - 8, -pos.y - 8, sz.x + 16, sz.y + 16);
        glow.transform.SetSiblingIndex(card.GetSiblingIndex());
        var anim = glow.gameObject.AddComponent<ReceiptAnim>();
        anim.Track(.2f, .85f, q => glow.color = new Color(1, .84f, .25f, q < .3f ? q / .3f : (1 - q) / .7f));
        Tween.After((RectTransform)glow.transform, .2f, () => Tween.Keys(card, .3f, Vector2.one, Vector2.one * 1.04f, Vector2.one));
        Tween.After((RectTransform)glow.transform, 1.1f, () => Object.Destroy(glow.gameObject));
    }

    // 화면 좌표의 가운데 (왼쪽 위 0, 아래로 +). 목록을 밀어 둔 만큼도 들어감
    static Vector2 StagePos(RectTransform r)
    {
        var pop = Game.I.PopLayer;
        Vector2 l = pop.InverseTransformPoint(r.TransformPoint(r.rect.center));
        return new Vector2(l.x - pop.rect.xMin, pop.rect.yMax - l.y);
    }
}

// 기다리는 동안 빙글 (시계 방향 한 바퀴 0.9초)
public class Spin : MonoBehaviour
{
    void Update() => transform.Rotate(0, 0, -400 * Time.unscaledDeltaTime);
}
