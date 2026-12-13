// 굽기 화면: 프로토타입 buildBake() · drawPick() · 한 프레임의 위 바 + 재료 쟁반 (뒤에 놓은 것이 위)
using System.Collections.Generic;
using System.Linq;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[NoAutoStaticsCleanup]   // 바뀌지 않는 색 값만 있음
public class BakeScreen
{
    const float K = MoldWheel.K, CX = MoldWheel.CX, CY = MoldWheel.CY, Cell = 60;   // Cell = 쟁반 그릇 · 통 간격
    static readonly Color TrayCream = Ui.Hex("#fde4b1");   // 쟁반 패널 안쪽 색 (부재료 줄 오른쪽 흐림)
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
    Image fill;
    RawImage[] stars;
    Image clock;
    Pickable glovePic;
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
    }

    public BakeScreen(Day d) { this.d = d; }

    public void Build(Transform layer)
    {
        Ui.Img(layer, "backgrounds/baking/bg_baking_phone", 0, 0, 390, 844);

        // 위 바: 돈 · 오늘 순이익 진행 · 별 3개 · 남은 시간 시계 · 일시정지
        Ui.Part(layer, "ui_topbar_bg", 6, 6, 378, 52);
        Ui.Img(layer, "ui/icons/icon_coin", 14, 19, 26, 26);
        Ui.Part(layer, "ui_counter_pill", 36, 18, 90, 28);
        money = Ui.Txt(layer, "", 42, 25, 80, 16, TextAnchor.MiddleCenter);
        Ui.Part(layer, "ui_progress_frame", 136, 24, 156, 18);
        fill = Ui.Part(layer, "ui_progress_fill", 138, 25, 152, 16);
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

        Tray(layer);

        // 아래 바: 버리기 · 봉투 자리 · 장갑(오른손 엄지 자리)
        Ui.Part(layer, "ui_panel_next_upgrade", 6, 760, 378, 80, 22);
        var trash = Ui.Node(layer, 14, 768, 64, 64, "trash");
        Bags = Ui.Node(layer, 0, 0, 390, 844, "bags");
        Sale = new SaleArea(d);
        Sale.Build(Cust, Shelf, trash, Bags);
        Glove = (RectTransform)Ui.Btn(layer, 312, 768, 64, 64, () => { d.Choose("glove", null); DrawPick(); }).transform;
        glovePic = new Pickable(Glove, "ui/baking/ui_btn_glove", 0, 0, 64, 64, false);
        Fx = Ui.Node(layer, 0, 0, 390, 844, "fx");         // 떠오르는 글자 (끄는 그림 아래, 나머지 위)
        Ghost = Ui.Node(layer, 0, 0, 390, 844, "ghost");
        Drag = new Drag(d, this);

        DrawPick();
        Tick(null);
    }

    // 재료 쟁반 (docs/dev/2026-12-13-bake-tray.md): 윗줄 반죽 5개 고정, 아랫줄 부재료(연 것 먼저)는 옆으로 밀어서 더 봄
    void Tray(Transform layer)
    {
        Ui.Part(layer, "ui_panel_next_upgrade", 6, 326, 378, 122, 22);
        var batters = Config.Batters.Select(b => b.id).ToArray();
        for (int i = 0; i < batters.Length; i++) Ingredient(layer, "batter", batters[i], 32 + Cell * i, 332);

        // 부재료 줄: 자르는 창은 빛남(한쪽 15%)이 위아래로 안 잘리게 y 376~444, 통은 창 안 (4 + 60i, 10) → 화면 y 386
        var fills = Config.Fills.Select(f => f.id).OrderBy(f => d.Unlocked.fills.Contains(f) ? 0 : 1).ToArray();
        var view = Ui.Node(layer, 28, 376, 334, 68, "fills");
        view.gameObject.AddComponent<Image>().color = Color.clear;   // 통 사이 빈 곳을 밀어도 밀림
        view.gameObject.AddComponent<RectMask2D>();
        var row = Ui.Node(view, 0, 0, Cell * fills.Length + 48, 68, "row");   // 오른쪽 48 = 흐림 자리 (끝까지 밀면 마지막 통이 흐림 밖에 다 보임)
        for (int i = 0; i < fills.Length; i++) Ingredient(row, "fill", fills[i], 4 + Cell * i, 10);
        var sr = view.gameObject.AddComponent<ScrollRect>();
        sr.viewport = view;
        sr.content = row;
        sr.horizontal = true;
        sr.vertical = false;
        sr.movementType = ScrollRect.MovementType.Clamped;
        view.gameObject.AddComponent<TraySnap>().cell = Cell;

        // 오른쪽 48: 쟁반 안쪽 색을 투명 → 불투명으로 얹어 끝 통이 흐려짐 (y 434 아래는 패널 테두리라 덮지 않음, 왼쪽은 그냥 자름)
        var fo = Ui.Node(layer, 314, 376, 48, 58, "fade").gameObject;
        fo.AddComponent<CanvasRenderer>();   // HFade가 파일 이름과 달라 RequireComponent가 안 붙여 줌
        var fade = fo.AddComponent<HFade>();
        fade.color = TrayCream;
        fade.raycastTarget = false;
    }

    // 쟁반의 그릇 · 통 하나: 연 것은 고르기(빛남 · 들림은 DrawPick), 잠긴 것은 자물쇠 그림 + 누르면 흔들림
    void Ingredient(Transform p, string kind, string id, float x, float y)
    {
        bool ok = (kind == "batter" ? d.Unlocked.batters : d.Unlocked.fills).Contains(id);
        System.Func<string, string> pic = kind == "batter" ? GameRes.Bowl : GameRes.Tub;
        var b = Ui.Btn(p, x, y, 56, 48, () => { if (d.Choose(kind, id)) DrawPick(); }, !ok).transform;
        if (ok) items.Add((kind, id, new Pickable(b, pic(id), 0, 0, 56, 48, true)));
        else Ui.Contain(b, pic("locked"), 0, 0, 56, 48);   // 잠긴 것은 빛나지 않음
    }

    public void DrawPick()
    {
        var p = d.Pick;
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
        Ui.Fill9(fill, 152, Mathf.Max(0, d.Net) / (float)Config.Stars[2]);
        for (int i = 0; i < stars.Length; i++)
        {
            var t = Art.Tex(d.Net >= Config.Stars[i] ? "ui/baking/ui_star_full" : "ui/baking/ui_star_empty");
            if (stars[i].texture != t) stars[i].texture = t;
        }
        clock.fillAmount = d.TimeLeft;
        clock.color = d.TimeLeft < .2f ? ClockRed : ClockOrange;
        foreach (var (kind, id, pic) in items) if (kind == "batter") Tween.Pulse(pic.Beat, d.BatterPulse && id == d.LastBatter);   // 처음엔 마지막에 쓴 반죽 그릇
        Tween.Pulse(glovePic.Beat, d.GlovePulse());
    }
}

// 부재료 줄 멈춤: 손을 떼고 관성이 거의 멈추면(끝에 닿으면 바로) 가장 가까운 칸 · 끝으로 짧게 이동
public class TraySnap : MonoBehaviour, IBeginDragHandler, IEndDragHandler
{
    public float cell;
    ScrollRect sr;
    bool settle;

    void Awake() => sr = GetComponent<ScrollRect>();
    public void OnBeginDrag(PointerEventData e) => settle = false;
    public void OnEndDrag(PointerEventData e) => settle = true;

    void Update()
    {
        if (!settle) return;
        var c = sr.content;
        float max = Mathf.Max(0, c.rect.width - sr.viewport.rect.width), x = -c.anchoredPosition.x;
        if (Mathf.Abs(sr.velocity.x) > 120 && x > .5f && x < max - .5f) return;   // 아직 관성으로 미끄러지는 중
        sr.StopMovement();
        float to = Day.TraySnap(x, max, cell);
        x += (to - x) * Mathf.Min(1, Time.unscaledDeltaTime * 14);
        if (Mathf.Abs(to - x) < .5f) { x = to; settle = false; }
        c.anchoredPosition = new Vector2(-x, c.anchoredPosition.y);
    }
}
