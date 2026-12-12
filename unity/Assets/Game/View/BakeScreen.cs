// 굽기 화면: 프로토타입 buildBake() · setDrawer() · drawPick() · 한 프레임의 위 바 (뒤에 놓은 것이 위)
using System.Collections.Generic;
using System.Linq;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.UI;

[NoAutoStaticsCleanup]   // 바뀌지 않는 색 값만 있음
public class BakeScreen
{
    const float K = 330f / 230, CX = 195, CY = 548;
    static readonly Color Dim = new Color(30 / 255f, 18 / 255f, 40 / 255f, .38f);
    static readonly Color ClockOrange = Ui.Hex("#ffb347"), ClockRed = Ui.Hex("#e0525a");

    readonly Day d;
    public RectTransform Arc, ArcGlow, Glove;
    public Transform Cust, Shelf, Bags;   // 손님 · 진열대 · 봉투 레이어 (SaleArea가 채움)
    public SaleArea Sale;
    public Drag Drag;
    public Transform Ghost;
    public RectTransform Fx;               // 끄는 그림 (맨 위)
    public MoldWheel Wheel => wheel;
    public Transform WheelArea;           // Task 4가 원형 틀을 넣음

    Text money;
    RawImage fill;
    RawImage[] stars;
    Image clock;
    RectTransform dim, drawerB, drawerF, tabB, tabF, arrowB, arrowF;
    Pickable tabPicB, tabPicF, glovePic;
    MoldWheel wheel;
    readonly List<(string kind, string id, Pickable pic)> items = new List<(string, string, Pickable)>();

    // 고르면 빛남을 뒤에 깔고 2px 위로 (lift), 두근은 그림과 빛남이 함께 (beat)
    class Pickable
    {
        public RectTransform Lift, Beat;
        public RawImage Glow, Pic;
        readonly float y0;

        public Pickable(Transform p, string path, float x, float y, float w, float h, bool contain)
        {
            Lift = Ui.Node(p, x, y, w, h, "lift");
            y0 = -y;
            Beat = Ui.Node(Lift, 0, 0, w, h, "beat");
            Pic = contain ? Ui.Contain(Beat, path, 0, 0, w, h) : Ui.Img(Beat, path, 0, 0, w, h);
            var r = Pic.rectTransform;
            Glow = Ui.Glow(Beat, path, r.anchoredPosition.x, -r.anchoredPosition.y, r.sizeDelta.x, r.sizeDelta.y);
            Glow.transform.SetAsFirstSibling();
            Glow.enabled = false;
        }

        public void Sel(bool on)
        {
            Glow.enabled = on && Glow.texture != null;
            Lift.anchoredPosition = new Vector2(Lift.anchoredPosition.x, y0 + (on ? 2 : 0));
        }

        public void Swap(string path)   // 손잡이 그림 바꾸기 (마지막 고른 재료)
        {
            Pic.texture = Art.Tex(path);
            Pic.enabled = Pic.texture != null;
            Glow.texture = Art.Tex("ui/gen/glow/" + path.Substring(path.LastIndexOf('/') + 1));
        }
    }

    public BakeScreen(Day d) { this.d = d; }

    public void Build(Transform layer)
    {
        Ui.Img(layer, "backgrounds/baking/bg_baking_phone", 0, 0, 390, 844);

        // 위 바: 돈 · 오늘 순이익 진행 · 별 3개 · 남은 시간 시계 · 일시정지
        Ui.Img(layer, "ui/common/ui_topbar_bg", 6, 6, 378, 52);
        Ui.Img(layer, "ui/icons/icon_coin", 14, 19, 26, 26);
        Ui.Img(layer, "ui/common/ui_counter_pill", 36, 18, 90, 28);
        money = Ui.Txt(layer, "", 42, 25, 80, 16, TextAnchor.MiddleCenter);
        Ui.Img(layer, "ui/common/ui_progress_frame", 136, 24, 156, 18);
        fill = Ui.Img(layer, "ui/common/ui_progress_fill", 138, 25, 2, 16);
        stars = Config.Stars.Select(s => Ui.Img(layer, "ui/baking/ui_star_empty", Mathf.Min(136 + 156f * s / Config.Stars[2] - 11, 276), 22, 22, 22)).ToArray();
        Ui.Disc(layer, 300, 20, 26, Ui.Hex("#6b3f2a"));
        Ui.Disc(layer, 303, 23, 20, Ui.Hex("#fff1d6"));
        clock = Ui.Disc(layer, 303, 23, 20, ClockOrange);
        var pause = Ui.Btn(layer, 338, 8, 44, 44, Popups.Pause).transform;
        Ui.Img(pause, "ui/baking/ui_btn_pause", 0, 0, 44, 44);

        Cust = Ui.Node(layer, 0, 0, 390, 844, "cust");
        Shelf = Ui.Node(layer, 0, 0, 390, 844, "shelf");
        WheelArea = Ui.Node(layer, 0, 0, 390, 844, "wheel");
        wheel = new MoldWheel(d, this);
        wheel.Build(WheelArea);

        // 앞 테두리 = 탭할 수 있는 앞쪽 3칸 표시. 주황 빛남은 그 뒤에 (못 닿는 칸을 탭하면 Task 4가 잠깐 켬)
        const string arc = "props/mold/prop_mold_front_arc";
        ArcGlow = Ui.Glow(layer, arc, CX - 115 * K, CY + 57 * K, 230 * K, 73 * K).rectTransform;
        Arc = Ui.Img(layer, arc, CX - 115 * K, CY + 57 * K, 230 * K, 73 * K).rectTransform;
        ArcGlow.gameObject.SetActive(false);
        Arc.gameObject.SetActive(d.P.Save.reach == "front");

        // 서랍: 어두운 막(누르면 닫힘, 소리 없음) · 반죽 1열 · 부재료 2열(열린 것 먼저)
        dim = (RectTransform)Ui.Btn(layer, 0, 326, 390, 434, () => SetDrawer(null), false, null).transform;
        dim.GetComponent<Image>().color = Dim;
        drawerB = Drawer(layer, 0, 100, "batter", GameRes.Bowl, 1, Config.Batters.Select(b => b.id), d.Unlocked.batters);
        drawerF = Drawer(layer, 228, 162, "fill", GameRes.Tub, 2, Config.Fills.Select(f => f.id).OrderBy(f => d.Unlocked.fills.Contains(f) ? 0 : 1), d.Unlocked.fills);
        tabB = Tab(layer, "B", 4, -90, out tabPicB, out arrowB);
        tabF = Tab(layer, "F", 320, 90, out tabPicF, out arrowF);

        // 아래 바: 버리기 · 봉투 자리 · 장갑(오른손 엄지 자리)
        Ui.Panel9(layer, "ui/common/ui_panel_next_upgrade", 40, 22, 6, 760, 378, 80);
        var trash = Ui.Node(layer, 14, 768, 64, 64, "trash");
        Bags = Ui.Node(layer, 0, 0, 390, 844, "bags");
        Sale = new SaleArea(d);
        Sale.Build(Cust, Shelf, trash, Bags);
        Glove = (RectTransform)Ui.Btn(layer, 312, 768, 64, 64, () => { d.Choose("glove", null); DrawPick(); }).transform;
        glovePic = new Pickable(Glove, "ui/baking/ui_btn_glove", 0, 0, 64, 64, false);
        Fx = Ui.Node(layer, 0, 0, 390, 844, "fx");         // 떠오르는 글자 (끄는 그림 아래, 나머지 위)
        Ghost = Ui.Node(layer, 0, 0, 390, 844, "ghost");
        Drag = new Drag(d, this);

        SetDrawer(null);
        DrawPick();
        Tick(null);
    }

    RectTransform Drawer(Transform layer, float x, float w, string kind, System.Func<string, string> pic, int cols, IEnumerable<string> ids, HashSet<string> open)
    {
        var dr = Ui.Node(layer, x, 330, w, 314, "drawer-" + kind);
        Ui.Panel9(dr, "ui/baking/ui_list_panel", 46, 24, 0, 0, w, 314).raycastTarget = true;   // 칸 사이 · 여백을 눌러도 뒤의 어두운 막이 서랍을 닫지 않게
        int k = 0;
        foreach (var id in ids)
        {
            bool ok = open.Contains(id);
            var b = Ui.Btn(dr, 22 + (k % cols) * 62, 18 + (k / cols) * 54, 56, 48, () => { if (d.Choose(kind, id)) { SetDrawer(null); DrawPick(); } }, !ok).transform;
            if (ok) items.Add((kind, id, new Pickable(b, pic(id), 0, 0, 56, 48, true)));
            else Ui.Contain(b, pic("locked"), 0, 0, 56, 48);   // 잠긴 것은 빛나지 않음
            k++;
        }
        return dr;
    }

    RectTransform Tab(Transform layer, string which, float x, float rot, out Pickable pic, out RectTransform arrow)
    {
        var t = (RectTransform)Ui.Btn(layer, x, 334, 66, 88, () => { d.ToggleDrawer(which); SetDrawer(d.Drawer); }).transform;
        Ui.Panel9(t, "ui/baking/ui_list_panel", 46, 24, 0, 0, 66, 88);
        pic = new Pickable(t, which == "B" ? GameRes.Bowl(d.LastBatter) : GameRes.Tub(d.LastFill), 9, 10, 48, 40, false);
        arrow = Ui.Center(t, 33, 68, 30, 18, rot, "arrow");
        var a = arrow.gameObject.AddComponent<RawImage>();
        a.texture = Art.Tex("ui/baking/ui_btn_scroll_down");
        a.raycastTarget = false;
        a.enabled = a.texture != null;
        return t;
    }

    // 열린 서랍만 보이고, 손잡이는 서랍 끝에 붙고 화살표가 반대로
    public void SetDrawer(string dr)
    {
        d.Drawer = dr;
        bool b = dr == "B", f = dr == "F";
        dim.gameObject.SetActive(dr != null);
        drawerB.gameObject.SetActive(b);
        drawerF.gameObject.SetActive(f);
        tabB.anchoredPosition = new Vector2(b ? 94 : 4, -334);
        tabF.anchoredPosition = new Vector2(f ? 168 : 320, -334);
        arrowB.localEulerAngles = new Vector3(0, 0, -(b ? 90 : -90));
        arrowF.localEulerAngles = new Vector3(0, 0, -(f ? -90 : 90));
    }

    public void DrawPick()
    {
        var p = d.Pick;
        tabPicB.Swap(GameRes.Bowl(d.LastBatter));
        tabPicF.Swap(GameRes.Tub(d.LastFill));
        tabPicB.Sel(p?.Kind == "batter");
        tabPicF.Sel(p?.Kind == "fill");
        foreach (var (kind, id, pic) in items) pic.Sel(p != null && p.Kind == kind && p.Id == id);
        glovePic.Sel(p?.Kind == "glove");
    }

    // 매 프레임: 원형 틀 · 위 바 숫자 · 두근 (done = 이번 프레임에 한 면이 다 익은 칸)
    public void Tick(List<int> done)
    {
        if (d.Paused) Drag.Cancel();   // 끄는 중 일시정지(앱이 뒤로 감 등): 들고 있던 것을 제자리로
        wheel.Tick(done);
        Sale.Tick();
        var mt = Names.Won(d.P.Save.money);
        if (money.text != mt) money.text = mt;
        fill.rectTransform.sizeDelta = new Vector2(Mathf.Max(2, 152f * Mathf.Min(1, Mathf.Max(0, d.Net) / (float)Config.Stars[2])), 16);
        for (int i = 0; i < stars.Length; i++)
        {
            var t = Art.Tex(d.Net >= Config.Stars[i] ? "ui/baking/ui_star_full" : "ui/baking/ui_star_empty");
            if (stars[i].texture != t) stars[i].texture = t;
        }
        clock.fillAmount = d.TimeLeft;
        clock.color = d.TimeLeft < .2f ? ClockRed : ClockOrange;
        Tween.Pulse(tabPicB.Beat, d.TabPulse);
        Tween.Pulse(glovePic.Beat, d.GlovePulse());
    }
}
