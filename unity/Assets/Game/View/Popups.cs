// 팝업: 어둡게(#1e1228 62%) + 패널(폭 342, 위아래 가운데). 프로토타입 openPop · openUpgrades · openSettings
using System;
using System.Collections.Generic;
using System.Linq;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.UI;

[AutoStaticsCleanup]   // 열린 팝업 기억은 Play마다 비움
public static partial class Popups
{
    static string kind;
    static RectTransform root;
    const float W = 342, Pad = 20, Inner = 302, Gap = 12;   // Pad = 테두리 4 + 안쪽 여백 16

    public static bool IsOpen(string k) => kind == k && root != null;
    public static bool Printing => IsOpen("result") && root.GetComponent<ReceiptAnim>() is ReceiptAnim a && !a.Done;   // 영수증 출력 연출 중
    public static bool AnyOpen => root != null;

    // 강화 팝업: 강화 연출이 돈을 세면서 줄이고, 산 줄을 목록 창에서 자르고, 아래 줄을 올림
    public static Text UpMoney;
    public static RectTransform UpView;
    public static List<RectTransform> UpRows;

    public static void Close()
    {
        bool up = IsOpen("up");
        bool back = backToResult && (up || IsOpen("mission"));   // 영수증에서 연 강화 · 미션 창 → 영수증으로
        if (back) backToResult = false;
        Drop();
        if (up && Game.I.Tut.On("upclose")) Game.I.Persist();   // 튜토리얼 ⑩ 마무리 말 (나타날 때 tutorial = 99)
        if (back) Result(true);
    }

    static void Drop()   // 다시 그릴 때 (Show): 닫은 게 아님
    {
        if (root) UnityEngine.Object.Destroy(root.gameObject);
        root = null;
        kind = null;
    }

    // content(패널, 첫 줄 y) → 마지막 y. 내용 높이를 재서 패널을 가운데로
    static void Show(string k, Func<RectTransform, float> content, bool closable = true)
    {
        Open(k);
        var panel = Ui.Node(root, (390 - W) / 2, 0, W, 0, "panel");
        var bg = Ui.Sliced(panel, "panel", 0, 0, W, 0);
        float h = content(panel) + 16 + 4;
        bg.rectTransform.sizeDelta = new Vector2(W, h + 8);   // 그림자 8
        panel.sizeDelta = new Vector2(W, h);
        panel.anchoredPosition = new Vector2((390 - W) / 2, -Mathf.Round((844 - h) / 2));
        if (!closable) return;
        var x = Ui.Btn(panel, W - 4 - 12 - 44, 4 + 12, 44, 44, Close).transform;
        Ui.Sliced(x, "x_btn", 0, 0, 44, 47);
    }

    // 어둡게 깐 화면 전체 층 (뒤를 못 누르게 막음). 패널 팝업 · 지도 화면이 씀
    // 팝업 뒤 덮개: 검정. Linear 색 공간이라 알파 .96이 눈에는 검정 77% 정도 (0.62면 35%로 옅어 보임)
    public static readonly Color Dim = new Color(0, 0, 0, .96f);

    static RectTransform Open(string k)
    {
        Drop();
        kind = k;
        root = Ui.Node(Game.I.PopLayer, 0, 0, 390, 844, "pop-" + k);
        root.gameObject.AddComponent<Image>().color = Dim;
        return root;
    }

    static float H2(Transform panel, string s)   // h2: 26px, line-height 1.1, 왼쪽 여백 4
    {
        const float y = 4 + 18;
        Ui.Txt(panel, s, Pad + 4, y + 1.3f, Inner - 56, 26);
        return y + 28.6f;
    }

    public static void Upgrades()
    {
        float keep = IsOpen("up") && UpView ? ((RectTransform)UpView.GetChild(0)).anchoredPosition.y : 0;   // 사서 다시 그려도 보던 자리 그대로
        if (IsOpen("result")) backToResult = true;
        Show("up", panel => UpgradeList(panel, keep));
        Game.I.Tut.On("upopen");   // 튜토리얼 ⑩: 팝업 안에서는 안내 없음, 닫으면 마무리 말
    }

    static float UpgradeList(RectTransform panel, float keep)
    {
        var p = Game.I.P;
        float y = H2(panel, "강화") + Gap;
        Ui.Img(panel, "ui/icons/icon_coin", Pad + 4, y, 30, 30);
        UpMoney = Ui.Txt(panel, Names.Won(p.Save.money), Pad + 4 + 30 + 8, y + 4, 200, 22);
        y += 30 + Gap;

        var left = Config.Upgrades.Where(u => !p.Has(u.Id)).ToList();
        int n = Math.Max(1, left.Count);
        float listH = n * 72 + (n - 1) * 8 + 4, viewH = Mathf.Min(listH, 470);
        var list = Well(panel, y, viewH, listH);
        UpView = (RectTransform)list.parent;
        list.anchoredPosition = new Vector2(0, Mathf.Clamp(keep, 0, Mathf.Max(0, listH - viewH)));

        if (left.Count == 0)
        {
            var row = Ui.Sliced(list, "row", 2, 2, Inner - 4, 72).transform;
            Ui.Txt(row, Config.RegionName + " 강화를 모두 마쳤어요", 13, (72 - 17) / 2f, Inner - 30, 17);
        }
        UpRows = new List<RectTransform>();
        for (int i = 0; i < left.Count; i++) UpRows.Add(Row(list, 2 + i * 80, left[i], i));
        return y + viewH + 6;
    }

    // 목록 틀(우물) + 위아래로 미는 창 + 그늘 → 줄을 넣을 list (강화 · 상점). 우물은 줄 뒤에 6 크게 깔아 줄이 틀 안에서 잘려 보이게
    static RectTransform Well(RectTransform panel, float y, float viewH, float listH)
    {
        Ui.Sliced(panel, "well", Pad - 6, y - 6, Inner + 12, viewH + 12);
        var view = Ui.Node(panel, Pad, y, Inner, viewH, "scroll");
        view.gameObject.AddComponent<Image>().color = Color.clear;   // 줄 사이를 끌어도 스크롤
        view.gameObject.AddComponent<RectMask2D>();
        var list = Ui.Node(view, 0, 0, Inner, listH, "list");
        var sr = view.gameObject.AddComponent<ScrollRect>();
        sr.content = list; sr.viewport = view; sr.horizontal = false;
        sr.movementType = ScrollRect.MovementType.Clamped; sr.scrollSensitivity = 30;

        // 위 · 아래 그늘: 위로 가려진 줄 · 아래에 더 있는 줄이 있을 때만 (창보다 나중에 그려 줄 위에)
        var ws = view.gameObject.AddComponent<WellShade>();
        ws.Top = Ui.Img(panel, "ui/gen/well_shade", Pad, y, Inner, 14);
        ws.Bottom = Ui.Img(panel, "ui/gen/well_shade", Pad, y + viewH - 14, Inner, 14);
        ws.Bottom.uvRect = new Rect(0, 1, 1, -1);   // 위아래 뒤집기
        ws.Top.color = ws.Bottom.color = new Color(1, 1, 1, 0);   // 첫 Update가 바로 맞춤
        return list;
    }

    // .row: 높이 72, 테두리 3, 안쪽 여백 10, 아이콘 52 · '이름 값'(값만 색, 줄바꿈) · 구매 88 × 46
    static RectTransform Row(Transform list, float y, UpgradeDef u, int index)
    {
        var p = Game.I.P;
        var (name, tag) = Names.UpInfo(u);
        bool ok = p.CanBuy(u);
        var row = Ui.Sliced(list, "row", 2, y, Inner - 4, 72).rectTransform;

        var ic = Ui.Sliced(row, "ic", 13, 10, 52, 52).rectTransform;
        Ui.UpIcon(ic, u);

        const float nx = 13 + 52 + 10, nw = 116, lh = 17 * 1.15f;   // 구매 버튼 앞 6pt까지
        var lines = Ui.Wrap(name + " " + tag, 17, nw);
        float top = (72 - lines.Count * lh) / 2;
        Ui.UpTag(Ui.Lines(row, lines, nx, top, nw, 17, lh), tag);

        // 못 사는 버튼은 눌러도 아무 일 없음 (HTML disabled), 사면 탭 소리 없이 강화 연출
        Button b = null;
        b = Ui.Btn(row, Inner - 4 - 3 - 10 - 88, 13, 88, 46, () => UpgradeFx.Buy(u, (RectTransform)b.transform, ic, row, index), false, null);
        b.interactable = ok;
        Ui.Sliced(b.transform, ok ? "btn_green" : "btn_gray", 0, 0, 88, 50);
        if (!p.LevelOk(u)) { MainScreen.LockLv(b.transform, u.Lv, 88, 13, 18); return row; }   // 레벨이 모자람: 회색 + 자물쇠 + 'Lv4'
        var cost = Names.Won(u.Cost);
        float cx = (88 - (18 + 5 + Ui.Width(cost, 17))) / 2;
        Ui.Img(b.transform, "ui/icons/icon_coin", cx, 14, 18, 18);
        Ui.Txt(b.transform, cost, cx + 23, 14.5f, 60, 17, TextAnchor.MiddleLeft, Ui.Cream);
        return row;
    }

    public static void Settings() => Show("set", panel =>
    {
        var s = Game.I.P.Save;
        float y = H2(panel, "설정");
        y = Seg(panel, y, "틀에서 탭할 수 있는 칸", ("앞쪽 3칸만", s.reach == "front", () => s.reach = "front"), ("모든 칸", s.reach == "any", () => s.reach = "any"));
        y = Seg(panel, y, "배경음악", ("켜기", s.bgm, () => s.bgm = true), ("끄기", !s.bgm, () => s.bgm = false));
        y = Seg(panel, y, "효과음", ("켜기", s.sfx, () => s.sfx = true), ("끄기", !s.sfx, () => s.sfx = false));

        y += Gap;
        Big(panel, y, "테스트용 +1,000", true, _ => { Game.I.P.Save.money += 1000; Game.I.Refresh(); });
        y += 60 + Gap;
        Big(panel, y, "테스트용 다음 지역 열기", false, _ =>
        {
            var p = Game.I.P;
            if (!p.NextReady) { Toast("다음 지역이 아직 준비 중이에요"); return; }
            p.OpenNextForTest();
            Game.I.Persist();
            Game.I.Refresh();
            Close();
            Map();   // 조건이 다 채워진 지도에서 [이사하기]
        });
        y += 60 + Gap;
        bool sure = false;
        Big(panel, y, "처음부터 다시", false, label =>
        {
            if (!sure) { sure = true; label.text = "한 번 더 누르면 초기화"; return; }
            var old = Game.I.P.Save;
            var fresh = SaveData.New();
            fresh.bgm = old.bgm; fresh.sfx = old.sfx;
            Game.I.P = new Progress(fresh);
            Game.I.LoadSaveRegion();   // 처음 지역으로
            Close();
            Game.I.ShowRegion();
        });
        return y + 60;
    });

    // 제목(17px, 여백 2 4 -4) + 둘 중 하나 고르는 버튼 (높이 48). 고르면 저장하고 다시 그림
    static float Seg(Transform panel, float y, string label, params (string text, bool on, Action pick)[] opts)
    {
        y += Gap + 2;
        Ui.Txt(panel, label, Pad + 4, y + 2.1f, Inner - 8, 17);
        y += 21.25f - 4 + Gap;
        float bw = (Inner - 8) / 2;
        for (int i = 0; i < opts.Length; i++)
        {
            var o = opts[i];
            var b = Ui.Btn(panel, Pad + i * (bw + 8), y, bw, 48, () => { o.pick(); Game.I.Persist(); Sound.UpdateBgm(); Settings(); }).transform;
            Ui.Sliced(b, o.on ? "seg_on" : "seg_off", 0, 0, bw, 48);
            Ui.Txt(b, o.text, 0, 15.5f, bw, 17, TextAnchor.MiddleCenter);
        }
        return y + 48;
    }

    // .big (주황, 글자 크림) · .big.plain (흰): 302 × 60 (영수증은 300), 22px, (동전 18 + 간격 5) + 글자를 가운데
    static RectTransform Big(Transform panel, float y, string text, bool coin, Action<Text> act, bool orange = false, float x = Pad, float w = Inner)
    {
        Text label = null;
        var b = (RectTransform)Ui.Btn(panel, x, y, w, 60, () => act(label)).transform;
        Ui.Sliced(b, orange ? "btn_orange" : "btn_plain", 0, 0, w, 64);
        float lx = 0;
        if (coin)
        {
            lx = (w - (18 + 5 + Ui.Width(text, 22))) / 2;
            Ui.Img(b, "ui/icons/icon_coin", lx, 21, 18, 18);
            lx += 23;
        }
        label = Ui.Txt(b, text, lx, 19, coin ? w - lx : w, 22, coin ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter, orange ? Ui.Cream : Ui.Ink);
        return b;
    }

    // 굽는 중 일시정지 (X 없음): 계속하기 · 소리 끄기/켜기(배경음악 · 효과음 함께) · 영업 마치기(영수증)
    public static void Pause()
    {
        var day = Game.I.Today;
        if (day == null || day.Over || day.Tutor != null) return;   // 끝난 날: 영수증을 덮지 않음 (시간 끝과 같은 프레임에 눌려도). 튜토리얼 날은 멈추지 않음
        day.Paused = true;
        Show("pause", panel =>
        {
            var s = Game.I.P.Save;
            float y = H2(panel, "잠시 멈춤") + Gap;
            Big(panel, y, "계속하기", false, _ => { if (!IsOpen("pause")) return; Close(); day.Paused = false; }, true);
            y += 60 + Gap;
            Big(panel, y, s.bgm || s.sfx ? "소리 끄기" : "소리 켜기", false, label =>
            {
                var on = !(s.bgm || s.sfx);
                s.bgm = s.sfx = on;
                Game.I.Persist();
                Sound.UpdateBgm();
                label.text = on ? "소리 끄기" : "소리 켜기";
            });
            y += 60 + Gap;
            Big(panel, y, "영업 마치기", false, _ => { if (!IsOpen("pause")) return; Close(); Game.I.FinishDay(); });   // 한 프레임에 두 번 눌려도 두 번째가 방금 뜬 영수증을 닫지 않게
            return y + 60;
        }, false);
    }
}

// 강화 목록 틀 그늘: 위로 가려진 줄이 있으면 위 그늘, 아래에 더 있으면 아래 그늘 (0.15초에 켜고 끔, 처음은 바로)
public class WellShade : MonoBehaviour
{
    public RawImage Top, Bottom;
    ScrollRect sr;
    bool first = true;

    void Awake() => sr = GetComponent<ScrollRect>();

    void Update()
    {
        float y = sr.content.anchoredPosition.y, max = sr.content.rect.height - sr.viewport.rect.height;
        Fade(Top, y > .5f);
        Fade(Bottom, y < max - .5f);
        first = false;
    }

    void Fade(RawImage im, bool on)
    {
        var c = im.color;
        c.a = first ? (on ? 1 : 0) : Mathf.MoveTowards(c.a, on ? 1 : 0, Time.unscaledDeltaTime / .15f);
        im.color = c;
    }
}
