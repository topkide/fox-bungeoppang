// 하루 끝 영수증 (프로토타입 openResult · .receipt CSS): 별 3개 · 영수증 종이를 위에, 아래는 메인 하단과 같은 자리에
// 다음 강화 바 · [메인] · [다음 영업] (docs/dev/2026-12-16-receipt-next-day.md F안). 패널 없이 어두운 바탕
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public static partial class Popups
{
    static readonly Color RcInk = Ui.Hex("#5a3a28"), RcDim = Ui.Hex("#9a7a5e"), RcRed = Ui.Hex("#c8423f"), RcCut = Ui.Hex("#c9a27a");
    const float CW = 258;   // 영수증 안쪽 폭 = 300 − 테두리 7 × 2 − 여백 14 × 2
    public static RectTransform Home, RcTray;   // 튜토리얼 구멍: [메인] · '쟁반으로 n개' 줄
    public static RectTransform RcNextBar;      // 영수증 다음 강화 바 내용 (강화 연출이 새 바를 올림)
    static bool backToResult;                   // 영수증에서 연 강화 · 미션 창: 닫으면 영수증으로 (연출 없이)

    // instant: 강화 · 미션 창을 닫고 돌아왔을 때 · 영수증 바에서 강화를 사서 다시 그릴 때 (소리 · 연출 없이 다 보인 상태)
    public static void Result(bool instant = false)
    {
        var d = Game.I.Today;
        Close();
        kind = "result";
        root = Ui.Node(Game.I.PopLayer, 0, 0, 390, 844, "pop-result");
        root.gameObject.AddComponent<Image>().color = Dim;   // 뒤를 못 누르게 막음
        var anim = root.gameObject.AddComponent<ReceiptAnim>();
        var stack = Ui.Node(root, 0, 0, 390, 0, "stack");   // 별 + 종이 묶음 (길면 위 가운데 기준으로 줄임)
        var tap = (RectTransform)Ui.Btn(stack, 45, 0, 300, 0, anim.Skip, false, null).transform;   // 영수증 묶음 탭 = 연출 건너뛰기

        // 종이 (그림자 = 같은 그림을 물들여 6px 아래). 높이는 줄을 다 놓은 뒤에 정함
        var paper = Ui.Node(stack, 45, 64, 300, 0, "receipt");
        var shadow = Sheet(paper, 6);
        shadow.color = new Color(30 / 255f, 18 / 255f, 40 / 255f, .35f);
        var sheet = Sheet(paper, 0);

        // 종이 안 줄 (안쪽 왼쪽 위 = 종이 (21, 22)). 한 줄 = 노드 하나 (연출에서 하나씩 나타남)
        var lines = new List<RectTransform>();
        RectTransform Row(float ry, float h)
        {
            var r = Ui.Node(paper, 21, 22 + ry, CW, h, "row");
            lines.Add(r);
            return r;
        }

        Ui.Img(Row(0, 59), "ui/result/ui_receipt_logo", 100, 0, 58, 59);
        Ui.Txt(Row(61, 24), "여우의 붕어빵 가게", 0, 2, CW, 20, TextAnchor.MiddleCenter, RcInk);
        Cut(Row(87, 2));
        float y = 97;
        foreach (var kv in d.Sold)   // 처음 판 순서
        {
            var m = Config.Menu[kv.Key];
            var r = Row(y, 34);
            Ui.Bung(r, m.Batter, m.Fill, 40, 0, 1.5f);
            Ui.Txt(r, Fit(Names.MenuName(kv.Key), 16, 104), 46, 9, 104, 16, TextAnchor.MiddleLeft, RcInk);
            Ui.Txt(r, "×" + kv.Value, 156, 9.5f, 34, 15, TextAnchor.MiddleRight, RcDim);
            Ui.Txt(r, Names.Won(d.SoldAmt[kv.Key]), 196, 8.5f, 62, 17, TextAnchor.MiddleRight, RcInk);
            y += 34;
        }
        if (d.Sold.Count == 0)
        {
            Ui.Txt(Row(y, 26.75f), "판 붕어빵 없음", 0, 5.9f, CW, 15, TextAnchor.MiddleCenter, RcDim);
            y += 26.75f;
        }
        Cut(Row(y + 8, 2)); y += 18;
        Pair(Row(y, 28), "매출", "+" + Names.Won(d.Earned), 17, 5.5f, RcInk, RcInk); y += 28;
        if (d.Tips > 0)   // 팁 (docs/dev/2026-12-16-tip.md 4절): 금색 + 동전 18
        {
            var r = Row(y, 28);
            var tip = "+" + Names.Won(d.Tips);
            Pair(r, "팁", tip, 17, 5.5f, RcInk, Ui.TipGold);
            Ui.Img(r, "ui/icons/icon_coin", CW - Ui.Width(tip, 17) - 4 - 18, 5, 18, 18);
            y += 28;
        }
        Pair(Row(y, 28), "재료비", "-" + Names.Won(d.Spent), 17, 5.5f, RcInk, RcRed); y += 28;
        float lift = 4;   // 재료비 밑 작은 회색 줄(못 판 붕어빵)은 첫 줄만 4 위로
        RcTray = null;
        if (d.ToCase > 0)   // 노점 쟁반으로 간 붕어빵 (금액 없음, 손실 아님): 팥 붕어빵 그림(폭 26) + 진한 14pt + 오른쪽에 쟁반 가격표 n%. 진한 줄이라 안 올림
        {
            var r = RcTray = Row(y, 22);
            Ui.Bung(r, "flour", new[] { "redbean" }, 26, 12, 1);
            Ui.Txt(r, "쟁반으로 " + d.ToCase + "개", 12 + 26 + 5, 4, CW - 43, 14, TextAnchor.MiddleLeft, RcInk);
            var tag = Ui.Center(r, CW - 15, 11, 30, 17, -6, "tag");   // 메인 노점 가격표와 같은 그림 · 글자 (38 × 22를 30 × 17로)
            Ui.Img(tag, "ui/case/case_tag", 0, 0, 30, 17);
            Ui.Txt(tag, Mathf.RoundToInt(Config.CaseRate * 100) + "%", 1.6f, 7.7f, 27, 9, TextAnchor.MiddleCenter, Ui.Ink);
            y += 22; lift = 0;
        }
        if (d.WasteN > 0) { Pair(Row(y - lift, 22), "못 판 붕어빵 " + d.WasteN + "개", Names.Won(d.WasteCost), 14, 4, RcDim, RcDim, 12); y += 22 - lift; }
        Cut(Row(y + 8, 2)); y += 18;
        var net = Names.Won(d.Net);
        var total = Row(y, 40);
        Pair(total, "순이익", net, 26, 7, RcInk, d.Net < 0 ? RcRed : RcInk);
        Ui.Img(total, "ui/icons/icon_coin", CW - Ui.Width(net, 26) - 5 - 26, 7, 26, 26);
        y += 40;
        y += 50;   // 멘트는 뺐지만 자리는 남김: 오른쪽 아래 도장이 순이익 금액을 덮지 않게

        // 높이: 종이 = 위아래 테두리 22 + 줄 + 여백 4, 묶음 = 별 52 + 12 + 종이. 종이 아래 끝이 678 이하 (강화 바 688 위)가 되게 그 위 가운데,
        // 넘치면(시장에서 판 종류가 많은 날) 묶음을 위 가운데 기준으로 줄임 (scale = 670 / (64 + H))
        float H = y + 48, sH = 64 + H, scale = Mathf.Min(1, 670 / sH), top = Mathf.Max(4, Mathf.Round((678 - sH * scale) / 2));
        paper.sizeDelta = shadow.rectTransform.sizeDelta = sheet.rectTransform.sizeDelta = new Vector2(300, H);
        tap.sizeDelta = new Vector2(300, sH);
        stack.sizeDelta = new Vector2(390, sH);
        stack.pivot = new Vector2(.5f, 1);
        stack.anchoredPosition = new Vector2(195, -top);
        stack.localScale = Vector3.one * scale;

        // 평론가 합격 날은 도장 자리에 금별 배지 (위 끝을 도장과 맞춤: 순이익 금액을 덮지 않게)
        string sp = d.CriticPassed ? "ui/map/icon_critic" : "ui/result/ui_receipt_stamp";
        float sw = d.CriticPassed ? 84 : 80, sh = d.CriticPassed ? 84 : 78, sa = d.CriticPassed ? 1 : .88f, sy = H - 94 + sh / 2;
        var stamp = Ui.Center(paper, 249, sy, sw, sh, -14, "stamp");   // 오른쪽 아래 (right 4, bottom -6), 비스듬히
        (d.CriticPassed ? Ui.Contain(stamp, sp, 0, 0, sw, sh) : Ui.Img(stamp, sp, 0, 0, sw, sh)).color = new Color(1, 1, 1, sa);   // 평론가 금메달은 146 × 170
        // 도장 그림자: 프로토타입은 영수증 전체에 drop-shadow라 종이 밖으로 나온 도장 아래에도 그림자 (종이 그림자 바로 위, 진짜 종이 아래)
        var stampSh = Ui.Center(paper, 249, sy + 6, sw, sh, -14, "stamp-shadow");
        (d.CriticPassed ? Ui.Contain(stampSh, sp, 0, 0, sw, sh) : Ui.Img(stampSh, sp, 0, 0, sw, sh)).color = new Color(30 / 255f, 18 / 255f, 40 / 255f, .35f * sa);   // 그림자도 메달과 같은 비율
        stampSh.SetSiblingIndex(shadow.transform.GetSiblingIndex() + 1);

        var stars = new RectTransform[3];
        for (int i = 0; i < 3; i++)
        {
            stars[i] = Ui.Img(stack, i < d.StarCount ? "ui/baking/ui_star_full" : "ui/baking/ui_star_empty", 105 + 64 * i, 0, 52, 52).rectTransform;
            stars[i].pivot = new Vector2(.5f, .5f);   // 가운데에서 톡 커지게
            stars[i].anchoredPosition += new Vector2(26, -26);
        }

        // 아래 (메인 하단과 같은 자리 · 같은 부품): 다음 강화 바 · [메인](꾸미기 자리) · [다음 영업](붕어빵 만들기 자리)
        // [메인] · [다음 영업]: 영업 interstitialEvery판마다 가짜 전면 광고를 닫은 뒤 (영수증이 닫히면 끝이라 한 판에 한 번)
        var foot = Ui.Node(root, 0, 0, 390, 844, "foot");
        RcNextBar = MainScreen.NextUpgradeBar(foot, out _, out _);
        void Leave(System.Action go)
        {
            if (!IsOpen("result")) return;
            Close();
            if (Game.I.P.AdDue) Pay.ShowInterstitial(__ => go());
            else go();
        }
        var home = Home = (RectTransform)Ui.Btn(foot, 8, 762, 70, 70, () => Leave(Game.I.ShowMain)).transform;
        Ui.Img(home, "ui/common/ui_btn_square_small", 0, 0, 70, 70);
        HereMark(home, 17 + 18, 4 + 18);   // 지도 '지금 여기' (주황 고리 + 여우 얼굴) 36 × 36
        Ui.Txt(home, "메인", 0, 43, 70, 14, TextAnchor.MiddleCenter);
        MainScreen.BigOrange(foot, "다음 영업", () => Leave(Game.I.NextDay));
        if (instant) return;   // 연출 트랙을 안 걸면 모두 끝 모습

        // 연출: 마감 종 → 종이 출력(줄이 하나씩) → 도장 쾅 → 별 · 아래 바 · 버튼. 버튼은 처음부터 눌림
        Sound.Sfx("dayend");
        const float t0 = .45f;
        float tStamp = t0 + .35f + lines.Count * .08f + .15f, py = paper.anchoredPosition.y;
        anim.Track(t0, .8f, p => paper.anchoredPosition = new Vector2(45, py - 640 * Mathf.Pow(1 - p, 3)));   // 아래 640에서 감속하며 (cubic-bezier 대신)
        anim.Sfx(t0, "print");
        for (int i = 0; i < lines.Count; i++) Fade(anim, lines[i], t0 + .35f + i * .08f, .2f);
        var sg = stamp.gameObject.AddComponent<CanvasGroup>();
        var shg = stampSh.gameObject.AddComponent<CanvasGroup>();
        anim.Track(tStamp, .32f, p =>
        {
            sg.alpha = shg.alpha = ReceiptAnim.Key(p, .65f, 0, 1, 1);   // 그림이 이미 .88
            stamp.localScale = stampSh.localScale = Vector3.one * ReceiptAnim.Key(p, .65f, 1.9f, .9f, 1);
        });
        anim.Sfx(tStamp, "stamp", true);
        for (int i = 0; i < 3; i++)
        {
            var star = stars[i];
            anim.Track(tStamp + .3f + i * .22f, .35f, p => star.localScale = Vector3.one * ReceiptAnim.Key(p, .7f, 0, 1.15f, 1));
            if (i < d.StarCount) anim.Sfx(tStamp + .3f + i * .22f, "done");
        }
        Fade(anim, foot, tStamp + .3f, .3f);
    }

    static void Fade(ReceiptAnim anim, Component node, float at, float dur)
    {
        var g = node.gameObject.AddComponent<CanvasGroup>();
        anim.Track(at, dur, p => g.alpha = Mathf.SmoothStep(0, 1, p));
    }

    static Image Sheet(Transform paper, float y)
    {
        var im = Ui.Node(paper, 0, y, 300, 0, "paper").gameObject.AddComponent<Image>();
        im.sprite = Art.Border("ui/result/ui_receipt_paper", new Vector4(16, 64, 18, 63), 22);   // border-image 63 18 64 16 / 22 7 22 6
        im.type = Image.Type.Sliced;
        im.raycastTarget = false;
        im.enabled = im.sprite != null;
        return im;
    }

    // 2px 점선 (#c9a27a): 6px 선 · 6px 틈
    static void Cut(Transform row)
    {
        for (float x = 0; x + 6 <= CW; x += 12)
        {
            var im = Ui.Node(row, x, 0, 6, 2, "dash").gameObject.AddComponent<Image>();
            im.color = RcCut;
            im.raycastTarget = false;
        }
    }

    // 왼쪽 글자 · 오른쪽 글자 (.rc-line: space-between)
    static void Pair(Transform row, string left, string right, float size, float ty, Color lc, Color rc, float indent = 0)
    {
        Ui.Txt(row, left, indent, ty, CW - indent, size, TextAnchor.MiddleLeft, lc);
        Ui.Txt(row, right, 0, ty, CW, size, TextAnchor.MiddleRight, rc);
    }

    // text-overflow: ellipsis
    static string Fit(string s, int size, float w)
    {
        if (Ui.Width(s, size) <= w) return s;
        while (s.Length > 0 && Ui.Width(s + "…", size) > w) s = s.Substring(0, s.Length - 1);
        return s + "…";
    }
}
