// 미션 팝업 · 받기 연출 (docs/dev/2026-12-14-region-missions.md 5.2 · 5.3): 레벨 배지 + 막대 · 지금 미션 카드 · 다음 2개 흐린 줄
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

public static partial class Popups
{
    const float MisH = 560, CardY = 120, CardH = 132;
    static readonly Color FullGreen = new Color(.5f, .78f, .6f);   // 막대 채움(연두)에 곱하면 초록
    static RectTransform misBadge, misCard;
    static Text misLv;

    public static void Missions() => Missions(0);

    // shownLv: 받기 연출 중엔 배지에 옛 레벨 (톡 하면서 +1)
    static void Missions(int shownLv)
    {
        var p = Game.I.P;
        if (IsOpen("result")) backToResult = true;   // 영수증 강화 바의 자물쇠에서: 닫으면 영수증으로
        var root = Open("mission");
        var panel = Ui.Node(root, (390 - W) / 2, (844 - MisH) / 2, W, MisH, "panel");
        Ui.Sliced(panel, "panel", 0, 0, W, MisH + 8);   // 그림자 8
        Ui.Img(panel, "ui/common/ui_ribbon_red", W / 2 - 80, -26, 160, 60);
        Ui.Outline(Ui.Txt(panel, "미션", W / 2 - 80, -16, 160, 28, TextAnchor.MiddleCenter, Ui.Cream), Ui.Hex("#8a2a26"));
        var x = Ui.Btn(panel, W - 12 - 44, 12, 44, 44, Close).transform;
        Ui.Img(x, "ui/common/ui_btn_close", 0, 0, 44, 44);

        // 위: 레벨 배지 + 받은 수 / 전체
        int got = p.Save.Here.mission, all = Config.Missions.Length;
        misBadge = Ui.Center(panel, Pad + 41, 76, 82, 48, 0, "lv");
        Ui.Img(misBadge, "ui/common/ui_level_badge", 0, 0, 82, 48);
        misLv = Ui.Txt(misBadge, "Lv." + (shownLv > 0 ? shownLv : p.Level), 0, 13, 82, 22, TextAnchor.MiddleCenter);
        const float bx = Pad + 82 + 12, bw = Inner - 82 - 12 - 52;
        Bar(panel, bx, 67, bw, 18, all == 0 ? 1 : got / (float)all, false);
        Ui.Txt(panel, got + "/" + all, Pad + Inner - 48, 68, 48, 16, TextAnchor.MiddleRight, MapSub);

        var m = p.Mission;
        misCard = null;
        if (m == null)   // 다 받음
        {
            Ui.Part(panel, "ui_note_card", Pad, CardY, Inner, CardH);
            Ui.Img(panel, "ui/map/icon_check", Pad + Inner / 2 - 22, CardY + 22, 44, 44);
            Ui.Txt(panel, "이 지역 미션을 다 했어요", Pad, CardY + 82, Inner, 17, TextAnchor.MiddleCenter, Ui.Hex("#6b4a33"));
            return;
        }
        misCard = Card(panel, m, p);
        for (int i = 1; i <= 2 && got + i < all; i++) Faint(panel, CardY + CardH + 16 + (i - 1) * 56, Config.Missions[got + i]);

        // 아래 쪽지: 미션 → 레벨 → 강화 (강화가 레벨로 잠겨서 이유를 알려 줌)
        const float ny = MisH - 20 - 72;
        Ui.Part(panel, "ui_note_card", Pad, ny, Inner, 72);
        Ui.Txt(panel, "미션을 받으면 가게 레벨이 올라요", Pad, ny + 17, Inner, 14, TextAnchor.MiddleCenter, Ui.Hex("#6b4a33"));
        Ui.Txt(panel, "레벨이 오르면 새 강화가 열려요", Pad, ny + 39, Inner, 14, TextAnchor.MiddleCenter, Ui.Hex("#6b4a33"));
    }

    // 지금 미션 카드 (높이 132): 아이콘 72 · 이름 18(두 줄까지) · 막대 + 'n/m' · 아래 동전 + 보상. 다 채우면 막대 초록 + [받기] + 카드 두근
    static RectTransform Card(Transform panel, MissionDef m, Progress p)
    {
        bool full = p.MissionReady;
        var card = Ui.Center(panel, Pad + Inner / 2, CardY + CardH / 2, Inner, CardH, 0, "card");
        Ui.Part(card, "ui_row_card", 0, 0, Inner, CardH, 14);
        MissionIcon(card, m, 14, 14, 72);
        const float tx = 98, tw = Inner - 98 - 14;
        var lines = Ui.Wrap(m.Name, 18, tw);
        Ui.Lines(card, lines, tx, lines.Count > 1 ? 12 : 24, tw, 18, 18 * 1.15f);
        int n = Mathf.Min(p.Save.Here.missionN, m.Count);
        Bar(card, tx, 60, tw - 50, 16, n / (float)m.Count, full);
        Ui.Txt(card, n + "/" + m.Count, tx + tw - 46, 61, 46, 14, TextAnchor.MiddleRight, MapSub);
        Ui.Img(card, "ui/icons/icon_coin", tx, 98, 20, 20);
        Ui.Outline(Ui.Txt(card, "+" + Names.Won(m.Reward), tx + 24, 99, 90, 17, TextAnchor.MiddleLeft, MapOk), Ui.Cream);
        if (!full) return card;
        RectTransform b = null;
        b = (RectTransform)Ui.Btn(card, Inner - 14 - 100, 84, 100, 40, () => Claim(b), false, null).transform;
        Ui.Part(b, "ui_btn_green_normal", 0, 0, 100, 40);
        Ui.Img(b, "ui/map/icon_check", 18, 9, 22, 22);
        Ui.Outline(Ui.Txt(b, "받기", 44, 10, 50, 19, TextAnchor.MiddleLeft, Ui.Cream), Ui.ShGreen);
        Tween.Pulse(card, true, 1.03f, 1.2f);
        return card;
    }

    // 다음 미션: 흐린 작은 줄 (아이콘 · 이름만)
    static void Faint(Transform panel, float y, MissionDef m)
    {
        var row = Ui.Node(panel, Pad, y, Inner, 48, "next");
        row.gameObject.AddComponent<CanvasGroup>().alpha = .5f;
        Ui.Part(row, "ui_row_card", 0, 0, Inner, 48);
        MissionIcon(row, m, 10, 7, 34);
        Ui.Txt(row, m.Name, 54, 15.5f, Inner - 64, 15);
    }

    static void Bar(Transform p, float x, float y, float w, float h, float ratio, bool green)
    {
        Ui.Part(p, "ui_progress_frame", x, y, w, h);
        var f = Ui.Part(p, "ui_progress_fill", x + 2, y + 1, w - 4, h - 2);
        Ui.Fill9(f, w - 4, ratio);
        if (green) f.color = FullGreen;
    }

    // 미션 아이콘 (s × s 칸 가운데): sell = 그 맛 붕어빵 (진열대와 같은 그림), 나머지 = Type별 그림
    internal static void MissionIcon(Transform p, MissionDef m, float x, float y, float s)
    {
        if (m.Type == "sell" && m.Target != null && Config.Menu.TryGetValue(m.Target, out var md))
        {
            var r = Ui.Bung(p, md.Batter, md.Fill, s, x, y);
            r.anchoredPosition = new Vector2(x, -(y + (s - r.sizeDelta.y) / 2));
            return;
        }
        var path = m.Type == "rack" ? "ui/mission/icon_rack" : m.Type == "hot" ? "ui/mission/icon_hot" : m.Type == "bag" ? "ui/baking/ui_bag_closed"
            : m.Type == "mix" ? "ui/mission/icon_mix" : m.Type == "star3" ? "ui/map/icon_star" : "ui/mission/icon_coins";
        Ui.Contain(p, path, x, y, s, s);
    }

    // [받기]: 돈 · 레벨을 먼저 바꾸고(저장) 화면을 다시 그린 뒤 연출 — 동전 3개가 위 돈 칸으로 (돈이 세며 늘어남) → 배지 톡 +1 → 다음 카드가 오른쪽에서
    static void Claim(RectTransform btn)
    {
        var p = Game.I.P;
        int before = p.Save.money, lv = p.Level;
        var from = UpgradeFx.StageRect(btn).center;
        if (!p.Claim()) return;
        bool opened = Config.Upgrades.Any(u => u.Lv == p.Level && !p.Has(u.Id));   // 이번 레벨로 새로 열린 강화
        Sound.Sfx("coin");
        Game.I.Refresh();
        Missions(lv);
        int after = p.Save.money;

        var fx = Ui.Node(Game.I.PopLayer, 0, 0, 390, 844, "mission-fx");   // 팝업보다 위
        var anim = fx.gameObject.AddComponent<ReceiptAnim>();
        var money = Game.I.Main.Money;
        var to = UpgradeFx.StageRect(money.rectTransform).center;
        for (int i = 0; i < 3; i++)
        {
            var c = Ui.Center(fx, from.x, from.y, 26, 26, 0, "coin");
            var ci = Ui.Img(c, "ui/icons/icon_coin", 0, 0, 26, 26);
            ci.raycastTarget = false;
            anim.Track(.08f * i, .45f, q =>
            {
                var e = 1 - (1 - q) * (1 - q);
                var at = Vector2.Lerp(from, to, e) + new Vector2(0, -60 * Mathf.Sin(Mathf.PI * q));   // 위로 둥글게
                c.anchoredPosition = new Vector2(at.x, -at.y);
                c.localScale = Vector3.one * Mathf.Lerp(1, .7f, q);
                ci.color = new Color(1, 1, 1, 1 - Mathf.Clamp01((q - .85f) / .15f));
            });
        }
        anim.Track(.3f, .4f, q => { if (money) money.text = Names.Won(Mathf.RoundToInt(Mathf.Lerp(before, after, q))); });

        var badge = misBadge;
        var lvText = misLv;
        anim.Track(.6f, .3f, q => { if (!badge) return; badge.localScale = Vector3.one * (1 + .25f * Mathf.Sin(Mathf.PI * q)); if (q > 0) lvText.text = "Lv." + (lv + 1); });
        Tween.After(fx, .6f, () => Sound.Sfx("upgrade"));

        var card = misCard;
        if (card)
        {
            var home = card.anchoredPosition;
            anim.Track(.75f, .3f, q => { if (card) card.anchoredPosition = home + new Vector2(360 * (1 - q) * (1 - q) * (1 - q), 0); });
        }

        if (opened)   // 메인 다음 강화 바가 한 번 반짝 (팝업 패널 · 그림자 아래로 보이는 부분만)
        {
            float top = (844 - MisH) / 2 + MisH + 8;
            var flash = Ui.Panel9(fx, "ui/gen/circle", 48, 16, 8, top, 374, 688 + 66 - top);
            flash.raycastTarget = false;
            anim.Track(1f, .5f, q => flash.color = new Color(1, 1, 1, .7f * Mathf.Sin(Mathf.PI * q)));
        }
        Tween.After(fx, 1.6f, () => Object.Destroy(fx.gameObject));
    }
}
