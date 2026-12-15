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
    public RectTransform Arc, ArcGlow, Glove, Pause;
    public readonly Dictionary<string, RectTransform> Picks = new Dictionary<string, RectTransform>();   // 튜토리얼 구멍: "bowl:flour" · "tub:redbean"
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
    RectTransform badge;   // 틀 가운데 '지금 든 것'
    RawImage badgePic;
    string badgeKey;
    MoldWheel wheel;
    bool missionWas;   // 지난 프레임에 지금 미션이 다 찼었는지 (영업 중 다 채운 순간 알림)
    readonly List<(string kind, string id, Pickable pic)> items = new List<(string, string, Pickable)>();

    // 고르면 빛남 + 주황 테두리(사방 5 크게)를 뒤에 깔고 들림 · 톡 · 둥실 (lift = PickLift), 두근은 셋이 함께 (beat)
    class Pickable
    {
        public RectTransform Beat;
        public RawImage Glow, Pic;
        readonly Image frame;
        readonly PickLift lift;

        public Pickable(Transform p, string path, float x, float y, float w, float h, bool contain)
        {
            var l = Ui.Center(p, x + w / 2, y + h / 2, w, h, 0, "lift");   // 가운데 피벗: 가운데 기준으로 커짐
            lift = l.gameObject.AddComponent<PickLift>();
            Beat = Ui.Node(l, 0, 0, w, h, "beat");
            Pic = contain ? Ui.Contain(Beat, path, 0, 0, w, h) : Ui.Img(Beat, path, 0, 0, w, h);
            var r = Pic.rectTransform;
            Glow = Ui.Glow(Beat, path, r.anchoredPosition.x, -r.anchoredPosition.y, r.sizeDelta.x, r.sizeDelta.y);
            Glow.transform.SetAsFirstSibling();
            Glow.enabled = false;
            frame = Ui.Sliced(Beat, "sel_frame", -5, -5, w + 10, h + 10);
            frame.transform.SetSiblingIndex(1);   // 빛남 위, 그림 아래
            frame.enabled = false;
        }

        public void Sel(bool on)
        {
            Glow.enabled = on && Glow.texture != null;
            frame.enabled = on && frame.sprite != null;
            lift.Sel(on);
        }
    }

    public BakeScreen(Day d) { this.d = d; }

    RectTransform boostPill;
    Text boostTxt;
    int boostShown = -1;

    // 도감 톡 (도감 보드 ⑤): 처음 기록된 붕어빵을 틀에서 집은 칸 위로 도감 아이콘이 30 떠오르며 0 → 1.1 → 1 커졌다 사라짐 + 작은 반짝 + unlock(작게). 끌기는 안 막음
    void BookPop(int slot)
    {
        var c = wheel.SlotCenter(slot);
        var fx = Ui.Node(Game.I.BakeLayer, 0, 0, 390, 844, "book-pop");
        fx.gameObject.AddComponent<CanvasGroup>().blocksRaycasts = false;   // 끌기 · 탭을 안 막음
        var anim = fx.gameObject.AddComponent<ReceiptAnim>();
        var icon = Ui.Center(fx, c.x, c.y, 40, 40, 0, "book");
        var im = Ui.Img(icon, "ui/icons/icon_book", 0, 0, 40, 40);
        anim.Track(0, .8f, q =>
        {
            icon.anchoredPosition = new Vector2(c.x, -(c.y - 30 * (1 - (1 - q) * (1 - q))));
            icon.localScale = Vector3.one * (q < .3f ? Mathf.Lerp(0, 1.1f, q / .3f) : q < .45f ? Mathf.Lerp(1.1f, 1, (q - .3f) / .15f) : 1);
            im.color = new Color(1, 1, 1, q < .7f ? 1 : 1 - (q - .7f) / .3f);
        });
        UpgradeFx.Sparkles(fx, anim, c - new Vector2(0, 20), .1f);
        Sound.Sfx("unlock", .5f);
        Tween.After(fx, .9f, () => Object.Destroy(fx.gameObject));
    }

    void TickBoost()   // 초가 바뀔 때만, 0이 되면 숨김
    {
        int left = d.P.BoostLeftSec;
        if (left == boostShown || !boostPill) return;
        boostShown = left;
        boostPill.gameObject.SetActive(left > 0);
        boostTxt.text = Names.Clock(left);
    }

    public void Build(Transform layer)
    {
        missionWas = d.P.MissionReady;
        Ui.Img(layer, "backgrounds/baking/bg_baking_phone", 0, 0, 390, 844);
        BakeWeather.Build(layer);   // 창밖: 덤불 · 가로등 불빛 · 눈 두 겹 · 차양 덮개 (docs/dev/2026-12-15-bake-bg-motion.md)

        // 위 바: 돈 · 오늘 순이익 진행 · 별 3개 · 남은 시간 시계 · 일시정지
        Ui.Part(layer, "ui_topbar_bg", 6, 6, 378, 52);
        Ui.Part(layer, "ui_counter_pill", 36, 18, 90, 28);
        money = Ui.Txt(layer, "", 42, 25, 80, 16, TextAnchor.MiddleCenter);
        Ui.Img(layer, "ui/icons/icon_coin", 14, 19, 26, 26);   // 칸 다음에 그려서 칸 앞
        Ui.Part(layer, "ui_progress_frame", 136, 24, 156, 18);
        fill = Ui.Part(layer, "ui_progress_fill", 138, 25, 152, 16);
        stars = Config.Stars.Select(s => Ui.Img(layer, "ui/baking/ui_star_empty", Mathf.Min(136 + 156f * s / Config.Stars[2] - 11, 276), 22, 22, 22)).ToArray();
        Ui.Disc(layer, 300, 20, 26, Ui.Hex("#6b3f2a"));
        Ui.Disc(layer, 303, 23, 20, Ui.Hex("#fff1d6"));
        clock = Ui.Disc(layer, 303, 23, 20, ClockOrange);
        var pause = Pause = (RectTransform)Ui.Btn(layer, 338, 8, 44, 44, () => { if (d.Tutor != null) Tween.Shake(Pause); else Popups.Pause(); }).transform;   // 튜토리얼 날은 멈추지 않음
        Ui.Img(pause, "ui/baking/ui_btn_pause", 0, 0, 44, 44);

        // 광고 보상(자동 뒤집기)이 켜져 있을 때만: 돈 칸 아래 남은 시간 (「광고 보상 ×2」 보드 ⑤)
        boostPill = Ui.Node(layer, 10, 60, 96, 30, "boost");
        Ui.Part(boostPill, "ui_counter_pill", 0, 0, 96, 30);
        Ui.Contain(boostPill, "ui/ad/boost_autoflip", 7, 3, 24, 24);   // 세로로 긴 그림: 비율 유지
        boostTxt = Ui.Txt(boostPill, "", 32, 7.5f, 58, 15, TextAnchor.MiddleCenter);
        boostShown = -1;
        TickBoost();

        Cust = Ui.Node(layer, 0, 0, 390, 844, "cust");
        Shelf = Ui.Node(layer, 0, 0, 390, 844, "shelf");
        WheelArea = Ui.Node(layer, 0, 0, 390, 844, "wheel");
        wheel = new MoldWheel(d, this);
        d.Booked = BookPop;
        wheel.Build(WheelArea);

        // 앞 테두리 = 탭할 수 있는 앞쪽 3칸 표시. 주황 빛남은 그 뒤에 (못 닿는 칸을 탭하면 Task 4가 잠깐 켬)
        ArcGlow = FrontArc(layer, true);
        Arc = FrontArc(layer, false);
        ArcGlow.gameObject.SetActive(false);
        Arc.gameObject.SetActive(d.P.Save.reach == "front");

        // 지금 든 것 배지 (틀 가운데 손잡이 오른쪽 위): 틀 밖 층이라 틀과 같이 돌지 않음
        badge = Ui.Center(layer, 219, 572, 32, 32, 0, "pick-badge");
        Ui.Disc(badge, 0, 0, 32, Ui.Hex("#6b3f2a"));
        Ui.Disc(badge, 2, 2, 28, Ui.Cream);
        badge.gameObject.SetActive(false);

        Tray(layer);

        // 아래 바: 버리기 · 봉투 자리 · 장갑(오른손 엄지 자리)
        Ui.Part(layer, "ui_panel_next_upgrade", 6, 760, 378, 80, 22);
        var trash = Ui.Node(layer, 14, 768, 64, 64, "trash");
        Bags = Ui.Node(layer, 0, 0, 390, 844, "bags");
        Sale = new SaleArea(d);
        Sale.Build(Cust, Shelf, trash, Bags);
        Glove = (RectTransform)Ui.Btn(layer, 312, 768, 64, 64, () => { d.Choose("glove", null); DrawPick(); d.Tutor?.On(Tutorial.PickEv("glove", null)); }).transform;
        glovePic = new Pickable(Glove, "ui/baking/ui_btn_glove", 0, 0, 64, 64, false);
        Fx = Ui.Node(layer, 0, 0, 390, 844, "fx");         // 떠오르는 글자 (끄는 그림 아래, 나머지 위)
        Ghost = Ui.Node(layer, 0, 0, 390, 844, "ghost");
        Drag = new Drag(d, this);

        DrawPick();
        Tick(null);
    }

    // 재료 쟁반 (docs/dev/2026-12-13-bake-tray.md): 윗줄 반죽 5개 고정, 아랫줄 부재료(연 것 먼저)는 옆으로 밀어서 더 봄
    // 앞 테두리 그림은 8칸용(칸 3개 = 135°) → 칸 수가 다르면 왼쪽 · 오른쪽 반을 틀 가운데로 돌려 칸 3개 폭(3 × 360° / N)에 맞춤
    static RectTransform FrontArc(Transform layer, bool glow)
    {
        const string arc = "props/mold/prop_mold_front_arc";
        var r = Ui.Node(layer, 0, 0, 390, 844, glow ? "arc-glow" : "arc");
        float turn = 67.5f - 540f / Day.N;
        for (int s = 0; s < 2; s++)
        {
            var pivot = Ui.Center(r, CX, CY, 0, 0, s == 0 ? -turn : turn, "half");   // 틀 가운데
            var im = glow ? Ui.Glow(pivot, arc, -115 * K, 57 * K, 230 * K, 73 * K) : Ui.Img(pivot, arc, -115 * K, 57 * K, 230 * K, 73 * K);
            var t = im.rectTransform;
            t.sizeDelta = new Vector2(t.sizeDelta.x / 2, t.sizeDelta.y);   // 반쪽만
            t.anchoredPosition += new Vector2(s * t.sizeDelta.x, 0);
            im.uvRect = new Rect(s * .5f, 0, .5f, 1);
        }
        return r;
    }

    void Tray(Transform layer)
    {
        Ui.Part(layer, "ui_panel_next_upgrade", 6, 326, 378, 122, 22);
        // 이 지역 붕어빵에 들어가는 반죽 · 부재료만 (다른 지역 재료는 잠긴 통으로도 안 보임)
        var menus = Config.MenuIds.Select(m => Config.Menu[m]).ToArray();
        var batters = Config.Batters.Select(b => b.id).Where(b => menus.Any(m => m.Batter == b)).ToArray();
        for (int i = 0; i < batters.Length; i++) Ingredient(layer, "batter", batters[i], 32 + Cell * i, 332);

        // 부재료 줄: 자르는 창은 빛남(한쪽 15%)이 위아래로 안 잘리게 y 376~444, 통은 창 안 (4 + 60i, 10) → 화면 y 386
        var fills = Config.Fills.Select(f => f.id).Where(f => menus.Any(m => m.Fill.Contains(f))).OrderBy(f => d.Unlocked.fills.Contains(f) ? 0 : 1).ToArray();
        bool scroll = fills.Length > 5;   // 5개까지는 한 줄에 다 보임: 밀기 · 오른쪽 흐림 없음
        var view = Ui.Node(layer, 28, 376, 334, 68, "fills");
        view.gameObject.AddComponent<Image>().color = Color.clear;   // 통 사이 빈 곳을 밀어도 밀림
        view.gameObject.AddComponent<RectMask2D>().padding = new Vector4(-8, -4, 0, -8);   // 고른 통(6 들림 · 1.1배 · 둥실 + 테두리)이 안 잘리게 자르는 곳만 넓힘 (누름 영역은 그대로)
        var row = Ui.Node(view, 0, 0, Cell * fills.Length + 48, 68, "row");   // 오른쪽 48 = 흐림 자리 (끝까지 밀면 마지막 통이 흐림 밖에 다 보임)
        for (int i = 0; i < fills.Length; i++) Ingredient(row, "fill", fills[i], 4 + Cell * i, 10);
        if (!scroll) return;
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
        var b = Ui.Btn(p, x, y, 56, 48, () => { if (d.Choose(kind, id)) { DrawPick(); d.Tutor?.On(Tutorial.PickEv(kind, id)); } }, !ok).transform;
        Picks[(kind == "batter" ? "bowl:" : "tub:") + id] = (RectTransform)b;
        if (ok) items.Add((kind, id, new Pickable(b, pic(id), 0, 0, 56, 48, true)));
        else Ui.Contain(b, pic("locked"), 0, 0, 56, 48);   // 잠긴 것은 빛나지 않음
    }

    // 영업 중 미션을 다 채움: 위쪽 가운데에 미션 아이콘 + 초록 체크가 톡, 1초 뒤 사라짐 (글자 없음)
    void MissionToast()
    {
        Sound.Sfx("done");
        var t = Ui.Center(Fx, 195, 100, 64, 64, 0, "mission-done");
        Ui.Contain(t, "ui/mission/icon_mission", 4, 4, 56, 56);
        Ui.Img(t, "ui/map/icon_check", 38, 38, 26, 26);
        Tween.Keys(t, .3f, Vector2.zero, Vector2.one * 1.2f, Vector2.one);
        Tween.After(t, 1f, () => Object.Destroy(t.gameObject));
    }

    public void DrawPick()
    {
        var p = d.Pick;
        foreach (var (kind, id, pic) in items) pic.Sel(p != null && p.Kind == kind && p.Id == id);
        glovePic.Sel(p?.Kind == "glove");

        var key = p == null ? null : p.Kind + ":" + p.Id;
        if (key == badgeKey) return;
        badgeKey = key;
        if (badgePic) Object.Destroy(badgePic.gameObject);
        badge.gameObject.SetActive(p != null);
        if (p == null) return;
        badgePic = Ui.Contain(badge, p.Kind == "glove" ? "ui/baking/ui_btn_glove" : p.Kind == "batter" ? GameRes.Bowl(p.Id) : GameRes.Tub(p.Id), 3, 5, 26, 22);
        BadgePop(.8f);
    }

    // 배지 톡: 바뀔 때 0.8 → 1.15 → 1, 칸에 붓거나 넣을 때 1 → 1.15 → 1 (0.15초)
    public void BadgePop(float from = 1) => Tween.Keys(badge, .15f, Vector2.one * from, Vector2.one * 1.15f, Vector2.one);

    // 매 프레임: 원형 틀 · 위 바 숫자 · 두근 (done = 이번 프레임에 한 면이 다 익은 칸)
    public void Tick(List<int> done)
    {
        TickBoost();
        if (d.Paused) Drag.Cancel();   // 끄는 중 일시정지(앱이 뒤로 감 등): 들고 있던 것을 제자리로
        wheel.Tick(done);
        if (d.P.MissionReady && !missionWas) MissionToast();
        missionWas = d.P.MissionReady;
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

// 고른 그릇 · 통 · 장갑 (docs/dev/2026-12-13-pick-clear.md): 6 위로 + 1.1배, 고르는 순간 1 → 1.2 → 1.1 (0.15초), 고른 동안 1.2초에 한 번 2 둥실. 풀면 바로 제자리
public class PickLift : MonoBehaviour
{
    Vector2 home;
    float t = -1;   // 고른 뒤 지난 시간 (-1 = 안 고름)

    void Awake() => home = ((RectTransform)transform).anchoredPosition;

    public void Sel(bool on)
    {
        if (on == t >= 0) return;
        t = on ? 0 : -1;
        if (!on) Set(0, 1);
    }

    void Update()
    {
        if (t < 0) return;
        t += Time.deltaTime;
        float k = t / .15f, s = k < .5f ? Mathf.Lerp(1, 1.2f, k * 2) : Mathf.Lerp(1.2f, 1.1f, k * 2 - 1);   // Lerp가 1.1에서 멈춤
        Set(6 + 1 - Mathf.Cos(2 * Mathf.PI * t / 1.2f), s);
    }

    void Set(float up, float s)
    {
        var r = (RectTransform)transform;
        r.anchoredPosition = home + new Vector2(0, up);
        r.localScale = new Vector3(s, s, 1);
    }
}
