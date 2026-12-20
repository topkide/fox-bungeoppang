// 메인 화면: 프로토타입 renderMain()과 같은 좌표 · 같은 순서(뒤에 놓은 것이 위)
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

public class MainScreen
{
    public const string FoxIdle = "characters/fox/frames/char_fox_idle_strip";
    const string FoxBaking = "characters/fox/frames/char_fox_bake_sheet";   // 디자이너 굽기 25자세, 300 × 256 칸 6 × 5 (tools/make_fox_bake.py)
    // 자세마다 24fps 장 수: 붓기 7 · 뚜껑 닫고 뒤집기 4 · 김 나며 기다리기 6 · 집게로 꺼내기 4 · 건네기 4 (원본 끝의 눈 감고 웃기 3자세는 안 씀)
    static readonly int[] BakeHold = { 3, 2, 2, 2, 2, 2, 6, 3, 2, 2, 4, 3, 3, 3, 3, 3, 6, 3, 2, 2, 4, 2, 2, 3, 8 };
    public static readonly float BakeLen = BakeHold.Sum() / 24f;   // 3.21초. 끝나는 순간 맨 앞 주민이 받아 감
    public RawImage Fox;
    public Text Money, Gems;      // 강화 연출이 돈을 세면서 줄임 · 이사 선물 보석을 세면서 늘림
    public RectTransform NextBar;   // 다음 강화 바 내용 (강화 연출이 산 것을 잠깐 남기고 새 것을 올림)
    public RectTransform Make, Buy, Arrow;   // 튜토리얼 구멍: 붕어빵 만들기 · 강화하기 · 다음 강화 바 화살표 아이콘
    public RectTransform Case;      // 진열장 (팔릴 때 TownView가 다시 그림)
    public RectTransform Top;       // 위 UI 한 덩이 (상단 바 · 빠른 버튼): 배너가 보이면 BannerH만큼 내림 (Game.AdsTick)
    public RectTransform BoostBtn;  // [×2] (광고 보상을 받으면 빛 고리)
    Text boostTxt;
    int boostShown = -1;
    StripAnim foxAnim;
    float foxBakeT = -1;   // 굽기 동작 몇 초째 (-1 = 숨쉬기)

    public void Render()
    {
        var root = Game.I.MainLayer;
        foreach (Transform c in root) if (c != Game.I.TownView.transform) Object.Destroy(c.gameObject);   // 주민 층은 남김 (걷던 주민이 이어서)
        var p = Game.I.P;
        int total = Config.Upgrades.Length, done = Config.Upgrades.Count(u => p.Has(u.Id));   // 옛 저장의 없어진 강화는 빼고

        Ui.Img(root, GameRes.Background(Config.Region), 0, 0, 390, 844);

        // 여우: 노점 안쪽으로 14 올려 세우고 80 × 80 그림의 위 63px만 (카운터 윗선 y 283 아래는 가림) → 굽기 손동작 · 틀이 카운터 위로 보임
        var clip = Ui.Node(root, 130, 220, 100, 63, "fox");   // 폭 100: 굽기 그림(틀)이 오른쪽으로 더 나옴
        clip.gameObject.AddComponent<RectMask2D>();
        Fox = Ui.Img(clip, FoxIdle, 0, 0, 80, 80);
        foxAnim = null;
        float bakeT = foxBakeT;
        foxBakeT = -1;
        foxAnim = Breathe(Fox);
        FoxBake(bakeT);

        Ui.Img(root, "ui/gen/smell_paths", 0, 290, 390, 140);
        Case = Ui.Node(root, 0, 0, 390, 844, "case");   // 노점 왼쪽 땅 위, 주민보다 뒤
        DrawCase();
        Game.I.TownView.transform.SetAsLastSibling();   // 냄새 길 위, 상단 바 아래

        // 상단 바 (위 UI는 Top 안: 배너가 보이면 같이 내려감)
        var top = Top = Ui.Node(root, 0, Pay.BannerH, 390, 844, "top");
        Ui.Part(top, "ui_topbar_bg", 6, 6, 378, 52);
        Ui.Img(top, "ui/common/ui_level_badge", 12, 15, 58, 34);
        Ui.Txt(top, "Lv." + p.Level, 12, 23, 58, 17, TextAnchor.MiddleCenter);
        Ui.Txt(top, Config.RegionName, 76, 13, 96, 15, TextAnchor.MiddleLeft, Ui.Hex("#fff1d6"));
        Ui.Part(top, "ui_progress_frame", 76, 34, 92, 16);
        Ui.Fill9(Ui.Part(top, "ui_progress_fill", 78, 35, 88, 14), 88, done / (float)total);
        Ui.Part(top, "ui_counter_pill", 188, 18, 76, 28);   // 코인 · 보석은 칸 다음에 그려서 칸 왼쪽 끝에 반쯤 걸쳐 앞에 보이게
        Money = Ui.Txt(top, Names.Won(p.Save.money), 198, 24, 64, 16, TextAnchor.MiddleCenter);
        Ui.Img(top, "ui/icons/icon_coin", 174, 19, 26, 26);
        Ui.Part(top, "ui_counter_pill", 281, 18, 48, 28);
        Gems = Ui.Txt(top, p.Save.gems.ToString(), 291, 24, 34, 16, TextAnchor.MiddleCenter);
        Ui.Img(top, "ui/icons/icon_gem", 268, 21, 24, 22);
        var set = Ui.Btn(top, 333, 12, 40, 40, Popups.Settings).transform;
        Ui.Img(set, "ui/common/ui_btn_square_small", 0, 0, 40, 40);
        Ui.Img(set, "ui/icons/icon_settings", 7, 7, 26, 26);

        // 빠른 버튼: 왼쪽 미션 · 도감 · ×2, 오른쪽 지도 · 상점
        // 미션: '받은 수/전체', 받을 게 있으면 빨간 점이 1.6초마다 톡, 다 받으면 체크
        var mis = Quick(top, "ui/mission/icon_mission", 8, 70, p.Save.Here.mission + "/" + Config.Missions.Length, () => { if (!Game.I.Tut.Locks) Popups.Missions(); });
        if (p.MissionReady) DotPop(Ui.Img(mis, "ui/common/ui_dot_red", 44, -6, 18, 18).rectTransform);
        else if (p.MissionsOk) Ui.Img(mis, "ui/map/icon_check", 42, -4, 20, 20);
        var book = Quick(top, "ui/icons/icon_book", 8, 146, p.BookCount + "/" + p.BookAll, () => { if (!Game.I.Tut.Locks) Popups.Book(); });   // 도감: 모은 수/전체, 받을 보석이 있으면 빨간 점 톡
        if (p.BookReady) DotPop(Ui.Img(book, "ui/common/ui_dot_red", 44, -6, 18, 18).rectTransform);
        Quick(top, "ui/icons/icon_map", 324, 70, act: () => { if (!Game.I.Tut.Locks) Popups.Map(); });   // 튜토리얼 중엔 막힘 (마무리 말은 안 막음) (영업 중엔 메인이 없음)
        var shop = Quick(top, "ui/icons/icon_shop", 324, 146, act: () => { if (!Game.I.Tut.Locks) Popups.Shop(); });   // 튜토리얼 중엔 막힘
        if (p.ShopDot(Pay.Today)) DotPop(Ui.Img(shop, "ui/common/ui_dot_red", 44, -6, 18, 18).rectTransform);   // 무료 보석이 남음 · 첫 영수증 뒤 초보자 패키지를 안 삼
        BoostBtn = (RectTransform)Quick(top, "ui/ad/boost_autoflip", 8, 222, "0:00", () => { if (!Game.I.Tut.Locks) Popups.Boost(); });   // 글자 칸만 만들어 둠: 켜졌을 때만 남은 시간 (TickBoost)
        boostTxt = BoostBtn.GetComponentInChildren<Text>();
        boostShown = -1;
        TickBoost();

        NextBar = NextUpgradeBar(root, out Buy, out Arrow);

        // 꾸미기 (아이콘 = 입은 옷, 튜토리얼 중엔 막힘) · 붕어빵 만들기 → 굽기 화면
        var deco = Ui.Btn(root, 8, 762, 70, 70, () => { if (!Game.I.Tut.Locks) Popups.Deco(); }).transform;
        Ui.Img(deco, "ui/common/ui_btn_square_small", 0, 0, 70, 70);
        Ui.Contain(deco, Popups.OutfitPath(p.Save.outfit), 17, 4, 36, 36);   // 「꾸미기 · 여우 옷」 보드 ①
        Ui.Txt(deco, "꾸미기", 0, 43, 70, 14, TextAnchor.MiddleCenter);
        Make = BigOrange(root, "붕어빵 만들기", () => Game.I.StartDay());
    }

    // [붕어빵 만들기] (86, 762) 296 × 72: 영수증 [다음 영업]도 같은 자리 · 같은 모양 (글자만 다름)
    public static RectTransform BigOrange(Transform root, string text, System.Action act)
    {
        var go = (RectTransform)Ui.Btn(root, 86, 762, 296, 72, act).transform;
        Ui.Part(go, "ui_btn_orange_normal", 0, 0, 296, 72);
        Ui.Img(go, "ui/icons/icon_mold", 16, 10, 40, 44);
        Ui.Outline(Ui.Txt(go, text, 60, 21, 220, 24, TextAnchor.MiddleCenter, Ui.Cream), Ui.ShBrown);
        return go;
    }

    // 다음 강화 바 (8, 688) 374 × 66: 메인 하단 · 영수증(F안)이 같은 자리 · 같은 코드. 바를 누르면 강화 창, [강화하기]는 바로 사고 연출,
    // 레벨이 모자라면 회색 자물쇠 + 누르면 미션 창. 돌려주는 것 = 바 내용 노드 (강화 연출이 산 것을 잠깐 남기고 새 것을 올림)
    public static RectTransform NextUpgradeBar(Transform root, out RectTransform buyBtn, out RectTransform arrowIcon)
    {
        var p = Game.I.P;
        Ui.Part(root, "ui_panel_next_upgrade", 8, 688, 374, 66);
        Ui.Btn(root, 8, 688, 374, 66, Popups.Upgrades);   // 바 어디를 눌러도 강화 창 ('강화하기' 버튼은 위에 있어서 따로 동작)
        var bar = Ui.Node(root, 0, 0, 390, 844, "next");
        var nu = p.NextUpgrade();
        var arrow = arrowIcon = Ui.Node(bar, 14, 694, 54, 54, "arrow");
        buyBtn = null;
        Ui.Img(arrow, "ui/common/ui_btn_square_small", 0, 0, 54, 54);
        if (nu != null)
        {
            var (name, tag) = Names.UpInfo(nu);
            bool ok = p.CanBuy(nu);
            Ui.UpIcon(arrow, nu);
            Ui.Img(arrow, "ui/icons/icon_arrow_up", -4, -6, 22, 24);
            var label = name + " " + tag;   // 값은 이름 뒤 색 글자 (강화하기 버튼 앞 8pt까지 186)
            var lines = Ui.Wrap(label, 16, 186);
            Ui.UpTag(Ui.Width(label, 18) <= 186 ? Ui.Txt(bar, label, 76, 712, 186, 18)
                : lines.Count == 1 ? Ui.Txt(bar, label, 76, 713, 186, 16)
                : Ui.Lines(bar, lines, 76, 700, 186, 16, 16 * 1.15f), tag);

            if (!p.LevelOk(nu))   // 레벨이 모자람: 회색 자물쇠 + 'Lv4', 누르면 미션 팝업
            {
                var lk = buyBtn = (RectTransform)Ui.Btn(bar, 270, 694, 106, 54, Popups.Missions).transform;
                Ui.Part(lk, "ui_btn_gray_disabled", 0, 0, 106, 54);
                LockLv(lk, nu.Lv, 106, 13, 20);
            }
            else
            {
                RectTransform buy = null;
                buy = (RectTransform)Ui.Btn(bar, 270, 694, 106, 54, () => { if (!UpgradeFx.Buy(nu, buy, arrow, bar)) Tween.Shake(buy); }, !ok).transform;
                buyBtn = buy;
                Ui.Part(buy, ok ? "ui_btn_green_normal" : "ui_btn_gray_disabled", 0, 0, 106, 54);
                Ui.Outline(Ui.Txt(buy, "강화하기", 0, 7, 106, 16, TextAnchor.MiddleCenter, Ui.Cream), Ui.ShGreen);
                Ui.Img(buy, "ui/icons/icon_coin", 30, 27, 15, 15);
                Ui.Outline(Ui.Txt(buy, Names.Won(nu.Cost), 47, 28, 40, 14, TextAnchor.MiddleLeft, Ui.Cream), Ui.ShGreen);
            }
        }
        else
        {
            Ui.Img(arrow, "ui/icons/icon_mold", 8, 6, 38, 42);
            Ui.Txt(bar, Config.RegionName + " 강화 완료", 76, 712, 290, 18);
        }
        return bar;
    }

    // 진열장 (「진열장 판매」 보드 ② ④ ⑤): 빈 선반 위 붕어빵 2단 × 3개(먼저 들어온 것이 위 왼쪽, 이름 c0 ~ c5), 7개부터 ×전체 수, 비지 않았으면 가격표 n%
    public void DrawCase()
    {
        if (!Case) return;
        foreach (Transform c in Case) Object.Destroy(c.gameObject);
        var box = Game.I.P.Save.Here.@case;
        // 배경 노점 카운터의 금속 쟁반(무대 대략 131~189 × 280~296) 위: 뒷줄 3개 먼저, 앞줄 3개가 위에 겹침 (docs/dev/2026-12-15-case-to-tray.md)
        var shown = box.Where(Config.Menu.ContainsKey).Take(6).ToList();   // 사라진 메뉴 Key는 팔 때 건너뜀
        for (int i = 0; i < shown.Count; i++)
        {
            var m = Config.Menu[shown[i]];
            Ui.Bung(Case, m.Batter, m.Fill, 17, 136 + i % 3 * 16 + i / 3 * 3, 277 + i / 3 * 6).name = "c" + i;
        }
        if (box.Count == 0) return;   // 비면 빈 쟁반만 (배경)
        if (box.Count > 6)   // 카운터 앞면 오른쪽
        {
            Ui.Part(Case, "ui_counter_pill", 170, 298, 40, 24);
            Ui.Txt(Case, "×" + box.Count, 170, 302.5f, 40, 13, TextAnchor.MiddleCenter, Ui.Ink);
        }
        var tag = Ui.Center(Case, 147, 308, 38, 22, -6, "tag");   // 카운터 앞면에 걸린 가격표
        Ui.Img(tag, "ui/case/case_tag", 0, 0, 38, 22);
        Ui.Txt(tag, Mathf.RoundToInt(Config.CaseRate * 100) + "%", 2, 10, 34, 11, TextAnchor.MiddleCenter, Ui.Ink);
    }

    // [×2] 아래 글자: 꺼짐 '×2', 켜짐 남은 시간 'mm:ss' (초가 바뀔 때만 고침)
    public void TickBoost()
    {
        if (!boostTxt) return;
        int left = Game.I.P.BoostLeftSec;
        if (left == boostShown) return;
        boostShown = left;
        boostTxt.text = left > 0 ? Names.Clock(left) : "";   // 꺼져 있으면 지도 · 상점처럼 글자 없음
    }

    // 여우 굽기: t초째 자세 (t < 0 이면 숨쉬기). TownView가 손님에게 건네기 BakeLen초 전부터 매 프레임 부름
    public void FoxBake(float t)
    {
        bool was = foxBakeT >= 0, on = t >= 0;
        foxBakeT = t;
        if (!Fox) return;
        if (on != was)
        {
            if (foxAnim) { foxAnim.enabled = false; Object.Destroy(foxAnim); foxAnim = null; }   // Destroy는 프레임 끝이라 이번 프레임에 둘이 돌지 않게
            Fox.texture = Art.Tex(on ? FoxBaking : FoxIdle);
            // 굽기 원본은 600 × 512에 여우가 대기보다 27px 왼쪽 · 2px 위 → 같은 자리에 서게 옮김
            var r = Fox.rectTransform;
            r.anchoredPosition = on ? new Vector2(27 * 80 / 512f, -2 * 80 / 512f) : Vector2.zero;
            r.sizeDelta = on ? new Vector2(80 * 600 / 512f, 80) : new Vector2(80, 80);
            if (!on) foxAnim = Breathe(Fox);
        }
        if (!on) return;
        int f = 0, at = Mathf.FloorToInt(t * 24);
        while (f < BakeHold.Length - 1 && at >= BakeHold[f]) at -= BakeHold[f++];
        Fox.uvRect = new Rect(f % 6 / 6f, 1 - (f / 6 + 1) / 5f, 1 / 6f, 1 / 5f);   // uv는 아래에서 위
    }

    public static StripAnim Breathe(RawImage fox) => StripAnim.Play(fox, 4, new[] { 0, 1, 2, 3, 1, 0 }, new[] { 4f, 4, 2, 2, 4, 8 }.Select(d => d / 24).ToArray());

    static Transform Quick(Transform root, string icon, float x, float y, string caption = "", System.Action act = null)
    {
        var b = Ui.Btn(root, x, y, 58, 58, act, act == null).transform;
        Ui.Img(b, "ui/common/ui_btn_square_normal", 0, 0, 58, 58);
        Ui.Contain(b, icon, 12, 10, 34, 34);
        if (caption.Length > 0) Ui.Outline(Ui.Txt(b, caption, -6, 61, 70, 12, TextAnchor.MiddleCenter, Ui.Cream), Ui.Hex("#5a2d1e"));   // 버튼 아래 밖
        return b;
    }

    static void DotPop(RectTransform r)
    {
        Tween.Keys(r, .3f, Vector2.one, Vector2.one * 1.35f, Vector2.one);
        Tween.After(r, 1.6f, () => DotPop(r));
    }

    // 회색 버튼 위 자물쇠 + 'Lv4' (가운데). 강화 팝업 줄도 씀
    public static void LockLv(Transform b, int lv, float w, float y, float size)
    {
        var s = "Lv" + lv;
        float lw = size * .8f, x = (w - (lw + 5 + Ui.Width(s, (int)size))) / 2;
        Ui.Contain(b, "ui/map/icon_lock", x, y, lw, size * 1.1f);
        Ui.Outline(Ui.Txt(b, s, x + lw + 5, y + size * .1f, 60, size, TextAnchor.MiddleLeft, Ui.Cream), Ui.Hex("#7d777c"));
    }
}
