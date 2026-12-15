// 도감 팝업 · 보상 받기 연출 (docs/dev/2026-12-15-book.md 4절, 디자인 캔버스 「도감」 보드 ②③④)
// 보석 칸(패널 밖) · 리본 '도감' · 반죽 탭 · 이름 + 진행 바 · 3열 칸 · [보상 받기]
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

public static partial class Popups
{
    const float BookY = 176, BookH = 482;
    static RectTransform bookPill;
    static Text bookGems;

    // 붕어빵이 하나라도 있는 반죽만 탭 (Config.Batters 순서)
    static List<string> BookBatters() => Config.Batters.Select(b => b.id).Where(b => Config.Book.Any(x => x.Batter == b)).ToList();

    public static void Book(string batter = null)
    {
        var p = Game.I.P;
        var tabs = BookBatters();
        if (tabs.Count == 0) return;
        if (!tabs.Contains(batter)) batter = tabs[0];
        var root = Open("book");
        (bookPill, bookGems) = GemPill(root, 34, 108);
        var panel = RibbonPanel(root, BookY, BookH, "도감");

        // 반죽 탭: 칸 58 × 42, 간격 4. 고른 탭 그릇 30, 나머지 26 (불투명 0.8). 안 받은 보석이 있으면 빨간 점 14
        float tx = (W - (tabs.Count * 58 + (tabs.Count - 1) * 4)) / 2;
        for (int i = 0; i < tabs.Count; i++)
        {
            var b = tabs[i];
            bool on = b == batter;
            var t = Ui.Btn(panel, tx + i * 62, 58, 58, 42, () => Book(b)).transform;
            Ui.Part(t, on ? "ui_tab_on" : "ui_tab_off", 0, 0, 58, 42);
            float s = on ? 30 : 26;
            var bowl = Ui.Contain(t, "ui/baking/ui_bowl_" + b, (58 - s) / 2, (42 - s) / 2, s, s);
            if (!on) bowl.color = new Color(1, 1, 1, .8f);
            if (Config.Book.Any(x => x.Batter == b && p.BookNew(x.Id))) Ui.Img(t, "ui/common/ui_dot_red", 58 - 12, -4, 14, 14);
        }

        // 반죽 이름 + 진행 바 + '모은 수 / 전체'
        var list = Config.Book.Where(x => x.Batter == batter).ToList();
        int got = list.Count(x => p.Save.book.Contains(x.Id));
        Ui.Txt(panel, Config.BatterKo(batter), 22, 113, 48, 16);
        Ui.Part(panel, "ui_progress_frame", 74, 112, 196, 18);
        Ui.Fill9(Ui.Part(panel, "ui_progress_fill", 76, 113, 192, 16), 192, got / (float)list.Count);
        Ui.Txt(panel, got + " / " + list.Count, 276, 113, 44, 16, TextAnchor.MiddleRight);

        // 칸: 88 × 88, 가로 간격 17, 세로 간격 12 (칸 아래 이름 줄 17 포함)
        var tiles = new Dictionary<string, RectTransform>();
        for (int i = 0; i < list.Count; i++)
        {
            var x = list[i];
            var tile = Ui.Node(panel, 22 + i % 3 * 105, 148 + i / 3 * 117, 88, 105, x.Id);
            Ui.Img(tile, "ui/deco/ui_item_tile", 0, 0, 88, 88);
            float bh = 66 * 111 / 170f;
            if (p.Save.book.Contains(x.Id))
            {
                Ui.Bung(tile, x.Batter, x.Fill, 66, 11, (88 - bh) / 2);
                Ui.Txt(tile, x.Name.Replace(" 붕어빵", ""), -8, 90, 104, 13, TextAnchor.MiddleCenter);
                if (p.BookNew(x.Id)) Ui.Img(tile, "ui/common/ui_dot_red", 88 - 2 - 16, 2, 16, 16);
            }
            else Ui.Img(tile, GameRes.Body(x.Batter), 11, (88 - bh) / 2, 66, bh).color = new Color(0, 0, 0, .22f);   // 아직 없음: 몸통 실루엣, 이름 없음
            tiles[x.Id] = tile;
        }

        bool ready = p.BookReady;
        var btn = Ui.Btn(panel, 31, 404, 280, 54, () => ClaimBook(batter, tiles), !ready).transform;
        Ui.Part(btn, ready ? "ui_btn_orange_normal" : "ui_btn_gray_disabled", 0, 0, 280, 54);
        Ui.Outline(Ui.Txt(btn, "보상 받기", 0, 16, 280, 20, TextAnchor.MiddleCenter, Ui.Cream), ready ? Ui.ShBrown : Ui.Hex("#7d777c"));
    }

    // 보상 받기: 지금 탭에서 빨간 점이 있던 칸마다 보석 5개가 위 보석 칸으로 (다른 탭 것은 연출 없이 같이)
    static void ClaimBook(string batter, Dictionary<string, RectTransform> tiles)
    {
        var p = Game.I.P;
        if (!IsOpen("book") || !p.BookReady) return;
        int before = p.Save.gems;
        var got = p.ClaimBook();
        var froms = got.Where(tiles.ContainsKey).Select(k => StagePos((RectTransform)tiles[k].GetChild(0))).ToList();
        Game.I.Refresh();   // 저장 + 메인 [도감] 빨간 점 끔
        Book(batter);       // 버튼 회색 · 빨간 점 지움
        bookGems.text = before.ToString();   // 새 보석 칸은 받기 전 숫자에서 셈
        var fx = Ui.Node(Game.I.PopLayer, 0, 0, 390, 844, "book-fx");   // 팝업보다 위
        GemsFly(fx, fx.gameObject.AddComponent<ReceiptAnim>(), froms, bookPill, bookGems, before, p.Save.gems);
        Tween.After(fx, 1.2f + froms.Count * .1f, () => Object.Destroy(fx.gameObject));
    }
}
