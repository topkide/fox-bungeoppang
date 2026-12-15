// 광고 보상 ×2 팝업 · 받기 연출 (docs/dev/2026-12-15-ads.md 2.4, 디자인 캔버스 「광고 보상 ×2」 보드 ①③④)
// 패널 (24, 262, 342 × 320): 리본 '광고 보상' · 보상 두 칸 · 남은 시간 · [광고 보기] · 오늘 남은 횟수 점
using UnityEngine;
using UnityEngine.UI;

public static partial class Popups
{
    const float BoostY = 262, BoostH = 320;
    static readonly Color BoostBrown = Ui.Hex("#8a4b16");
    const string BoostRed = "#c8381f";
    static bool boostWaiting;          // 광고를 기다리는 동안 버튼 회색 (두 번 보지 않게)
    static RectTransform boostArea;    // 남은 시간 · 버튼 · 점 (상태가 바뀌면 다시 그림)
    static Text boostTime;
    static int boostShown = -1;

    // 배너를 숨기는 때: 팝업 · 영수증(AnyOpen) · 지역 이동 로딩 · 이사 연출
    public static bool Covered
    {
        get
        {
            if (AnyOpen) return true;
            foreach (Transform c in Game.I.PopLayer) if (c.name == "loading" || c.name == "move-fx") return true;
            return false;
        }
    }

    public static void Boost()
    {
        var root = Open("boost");
        var panel = RibbonPanel(root, BoostY, BoostH, "광고 보상");
        float x0 = (W - 266) / 2;   // 칸 120 + '+' 26 + 칸 120
        Reward(panel, x0, "ui/ad/boost_customers", "손님 ", "×" + Config.BoostCustomerMul.ToString("0.##"));
        Ui.Txt(panel, "+", x0 + 120, 62 + 33 - 13, 26, 26, TextAnchor.MiddleCenter, BoostBrown);
        Reward(panel, x0 + 146, "ui/ad/boost_price", "가격 ", "+" + Mathf.RoundToInt(Config.BoostPriceAdd * 100) + "%");
        boostArea = Ui.Node(panel, 0, 0, W, BoostH, "state");
        DrawBoost();
    }

    // 보상 한 칸: 그림 66 (긴 쪽) + 아래 '손님 ×2' 18pt (숫자 부분 빨강)
    static void Reward(Transform panel, float x, string pic, string word, string num)
    {
        Ui.Contain(panel, pic, x + 27, 62, 66, 66);
        Rich(Ui.Txt(panel, word + $"<color={BoostRed}>{num}</color>", x - 10, 62 + 66 + 6, 140, 18, TextAnchor.MiddleCenter));
    }

    static Text Rich(Text t) { t.supportRichText = true; return t; }

    static void DrawBoost()
    {
        if (!boostArea) return;
        foreach (Transform c in boostArea) Object.Destroy(c.gameObject);
        var p = Game.I.P;
        var today = Pay.Today;
        bool on = p.Boosted, ok = p.CanBoost(today) && !boostWaiting;
        var ink = Ui.Hex("#7a5a40");
        boostShown = p.BoostLeftSec;
        boostTime = on ? Rich(Ui.Txt(boostArea, BoostLine(boostShown), 0, 178, W, 16, TextAnchor.MiddleCenter, ink))
                       : Ui.Txt(boostArea, Config.BoostMinutes + "분 동안", 0, 178, W, 16, TextAnchor.MiddleCenter, ink);

        // 큰 버튼: 광고 아이콘 + '광고 보기' (켜져 있으면 '+30분'). 오늘 다 봄 · 최대 시간 참 · 기다리는 중이면 회색
        var b = Ui.Btn(boostArea, 31, 214, 280, 54, WatchBoost, !ok).transform;
        Ui.Part(b, ok ? "ui_btn_orange_normal" : "ui_btn_gray_disabled", 0, 0, 280, 54);
        var label = on ? "광고 보기 +" + Config.BoostMinutes + "분" : "광고 보기";
        float lx = (280 - (30 + 8 + Ui.Width(label, 20))) / 2;
        Ui.Img(b, "ui/icons/icon_ad", lx, 12, 30, 30);
        Ui.Outline(Ui.Txt(b, label, lx + 38, 16, 200, 20, TextAnchor.MiddleLeft, Ui.Cream), ok ? Ui.ShBrown : Ui.Hex("#7d777c"));

        // 오늘 남은 횟수: 점 지름 13, 간격 7 (남은 것 주황 · 쓴 것 연한 베이지)
        int n = Config.BoostPerDay, left = Mathf.Max(0, p.BoostLeftToday(today));
        float x = (W - (n * 13 + (n - 1) * 7)) / 2;
        for (int i = 0; i < n; i++)
        {
            Ui.Disc(boostArea, x + i * 20, 284, 13, BoostBrown);
            Ui.Disc(boostArea, x + i * 20 + 2, 286, 9, Ui.Hex(i < left ? "#ffae3b" : "#eadcc4"));
        }
    }

    static string BoostLine(int sec) => $"남은 시간 <color={BoostRed}>{Names.Clock(sec)}</color>";

    // 1초마다 (Game.AdsTick): 켜진 동안 남은 시간, 꺼지는 순간 다시 그림
    public static void TickBoost()
    {
        if (!IsOpen("boost")) return;
        int left = Game.I.P.BoostLeftSec;
        if (left == boostShown) return;
        if (left > 0 && boostShown > 0 && boostTime) { boostShown = left; boostTime.text = BoostLine(left); }
        else DrawBoost();
    }

    static void WatchBoost()
    {
        if (boostWaiting || !Game.I.P.CanBoost(Pay.Today)) return;
        boostWaiting = true;
        DrawBoost();
        Pay.ShowAd(ok =>
        {
            boostWaiting = false;
            if (ok && Game.I.P.Boost(Pay.Today))   // 기다리다 팝업을 닫았어도 받은 것은 그대로
            {
                Game.I.Persist();
                if (IsOpen("boost")) Close();
                BoostFx();
                return;
            }
            if (!IsOpen("boost")) return;
            if (!ok) Toast("광고를 볼 수 없어요");
            DrawBoost();
        });
    }

    // 받기: 메인 [×2] 버튼에 빛 고리 퍼짐 + 반짝 + unlock (Top 안에 그려서 배너로 내려가도 같이)
    static void BoostFx()
    {
        var main = Game.I.Main;
        if (main == null || !main.Top) return;
        var fx = Ui.Node(main.Top, 0, 0, 390, 844, "boost-fx");
        var anim = fx.gameObject.AddComponent<ReceiptAnim>();
        var bp = main.BoostBtn.anchoredPosition;
        var c = new Vector2(bp.x + 29, -bp.y + 29);   // 버튼 가운데 (버튼 자리를 따라감)
        var ring = Ui.Center(fx, c.x, c.y, 64, 64, 0, "ring");
        var ri = Ui.Img(ring, "ui/gen/fx_ring", 0, 0, 64, 64);
        anim.Track(0, .45f, q => { ring.localScale = Vector3.one * Mathf.Lerp(.3f, 1.8f, 1 - (1 - q) * (1 - q) * (1 - q)); ri.color = new Color(1, 1, 1, 1 - q); });
        UpgradeFx.Sparkles(fx, anim, c, .05f);
        anim.Sfx(0, "unlock");
        Tween.After(fx, 1, () => Object.Destroy(fx.gameObject));
    }
}
