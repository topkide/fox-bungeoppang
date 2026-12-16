// 판매 쪽 그리기: 손님 · 진열대 · 봉투 · 버리기 (프로토타입 drawCust · drawShelf · drawBag · bagTag · mini, step()의 김 · 말풍선 · 손님)
// 놓을 곳마다 바탕 노드(투명, 누름 · 놓기를 받음)는 그대로 두고 그 안의 Vis만 다시 그림: 끄는 중에 다시 그려도 끌기가 끊기지 않게
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.UI;

[NoAutoStaticsCleanup]   // 바뀌지 않는 색 · 숫자 값만 있음
public class SaleArea
{
    static readonly Color DotOn = Ui.Hex("#ffd08a"), DotRing = Ui.Hex("#8a4b16");
    static readonly Color DotOff = new Color(58 / 255f, 36 / 255f, 22 / 255f, .35f), DotGlow = new Color(1, 216 / 255f, 74 / 255f, .6f);
    const string Steam = "ui/baking/fx_steam", Bag = "ui/baking/ui_bag_open", Trash = "ui/baking/ui_btn_trash", Bubble = "ui/common/ui_bubble";

    readonly Day d;
    // 배열은 최대 자리 수(Day.CustX · ShelfX · BagX). 실제 자리 수는 d.Cust · Shelf · Bags 길이 (시트 값)
    readonly RectTransform[] custRoot = new RectTransform[3], custAway = new RectTransform[3], custVis = new RectTransform[3];
    readonly RectTransform[] custBody = new RectTransform[3];   // 얼굴 + 빛나는 테두리 (숨쉬기, 아래 가운데 기준)
    static readonly float[] BreathPhase = { 0, 1.9f, 3.7f };     // 세 손님이 같이 움직이지 않게
    readonly RectTransform[] laneRoot = new RectTransform[6], laneVis = new RectTransform[6];
    readonly RectTransform[] bagRoot = new RectTransform[3], bagVis = new RectTransform[3], bagBack = new RectTransform[3], bagFront = new RectTransform[3];
    RectTransform trashVis;
    readonly RectTransform[] bubble = new RectTransform[3];
    readonly RectTransform[] tipBar = new RectTransform[3];   // 말풍선 위 팁 막대 (빨리 건넬수록 꽉 참)
    readonly Image[] tipFill = new Image[3];
    readonly RawImage[] laneSteam = new RawImage[6], bagSteam = new RawImage[3];
    readonly Customer[] drawn = new Customer[3];
    readonly bool[] leaving = new bool[3];

    // 놓을 곳마다 빛남 그림들과 지금 빛나는지 (다시 그려도 상태를 이어 감)
    readonly List<Graphic>[] gCust = new List<Graphic>[3], gLane = new List<Graphic>[6], gBag = new List<Graphic>[3];
    readonly List<Graphic> gTrash = new List<Graphic>();
    readonly bool[] onCust = new bool[3], onLane = new bool[6], onBag = new bool[3];
    bool onTrash;
    RectTransform hot;

    public SaleArea(Day d) { this.d = d; }

    public void Build(Transform cust, Transform shelf, Transform trash, Transform bags)
    {
        for (int k = 0; k < d.Cust.Length; k++)
        {
            custRoot[k] = Base(cust, Day.CustX[k] - 48, 82, 96, 190, new Target { To = To.Cust, I = k });
            custAway[k] = Ui.Node(custRoot[k], 0, 0, 96, 190, "away");
            var g = custAway[k].gameObject.AddComponent<CanvasGroup>();
            g.alpha = 0;                  // 빈 자리 = 40px 아래에 투명 (.cust.away)
            g.blocksRaycasts = false;
            custAway[k].anchoredPosition = new Vector2(0, -40);
            custVis[k] = Ui.Center(custAway[k], 48, 95, 96, 190, 0, "vis");
            DrawCust(k);
        }
        for (int k = 0; k < d.Shelf.Length; k++)
        {
            laneRoot[k] = Base(shelf, Day.ShelfX[k] - 28, 249, 56, 76, new Target { To = To.Lane, I = k });
            laneVis[k] = Ui.Center(laneRoot[k], 28, 38, 56, 76, 0, "vis");
            var ls = laneRoot[k].gameObject.AddComponent<DragSource>();
            ls.from = From.Lane; ls.i = k;
            DrawLane(k);
        }
        Hit((RectTransform)trash, new Target { To = To.Trash });
        trashVis = Ui.Center(trash, 32, 32, 64, 64, 0, "vis");
        gTrash.Add(Ui.Glow(trashVis, Trash, 0, 0, 64, 64));
        Ui.Img(trashVis, Trash, 0, 0, 64, 64);
        Apply(gTrash, false);
        for (int b = 0; b < d.Bags.Length; b++)
        {
            bagRoot[b] = Base(bags, Day.BagX[b], 731, 70, 102, new Target { To = To.Bag, I = b });   // 위 36은 쌓인 붕어빵 그림 자리
            bagRoot[b].GetComponent<Image>().raycastPadding = new Vector4(0, 0, 0, MoldWheel.CY + 128 * MoldWheel.K - 731);   // 누름은 원형 틀 영역 아래부터 (틀 앞 손잡이를 가리지 않게)
            bagVis[b] = Ui.Center(bagRoot[b], 35, 51, 70, 102, 0, "vis");
            var bs = bagRoot[b].gameObject.AddComponent<DragSource>();
            bs.from = From.Bag; bs.i = b;
            DrawBag(b);
        }
    }

    static RectTransform Base(Transform p, float x, float y, float w, float h, Target t)
    {
        var r = Ui.Node(p, x, y, w, h, t.To + "-" + t.I);
        Hit(r, t);
        return r;
    }

    static void Hit(RectTransform r, Target t)
    {
        var im = r.gameObject.AddComponent<Image>();
        im.color = Color.clear;
        r.gameObject.AddComponent<DropTarget>().t = t;
    }

    static void Clear(Transform v)
    {
        foreach (Transform c in v) Object.Destroy(c.gameObject);
    }

    static void Apply(List<Graphic> gs, bool on)
    {
        foreach (var g in gs) g.enabled = on && (!(g is RawImage ri) || ri.texture != null);
    }

    static string Body(Item it) => GameRes.Body(it.Batter);

    // 줄마다 같은 붕어빵이 뒤로 일렬 (뒤로 갈수록 작고 위로) + 김 + 개수 점
    public void DrawLane(int k)
    {
        var v = laneVis[k];
        Clear(v);
        var g = gLane[k] = new List<Graphic>();
        var lane = d.Shelf[k];
        float W(int j) => 44 * (1 - 0.06f * j);
        for (int j = lane.Count - 1; j >= 0; j--) g.Add(Ui.Glow(v, Body(lane[j]), 28 - W(j) / 2 + 2 * j, 34 - 8 * j, W(j), W(j) * 111 / 170));   // 빛남은 모두 뒤에 (CSS는 묶음의 바깥만 빛남)
        for (int j = lane.Count - 1; j >= 0; j--) Ui.Bung(v, lane[j].Batter, lane[j].Fill, W(j), 28 - W(j) / 2 + 2 * j, 34 - 8 * j);
        laneSteam[k] = lane.Count > 0 ? Ui.Img(v, Steam, 26, 26, 12, 21) : null;
        int cap = d.P.RackCap();
        float x0 = (56 - (cap * 5 + (cap - 1) * 3)) / 2f;
        for (int j = 0; j < cap; j++)
        {
            float x = x0 + 8 * j;
            g.Add(Ui.Disc(v, x - 3, 68, 11, DotGlow));
            if (j < lane.Count) { Ui.Disc(v, x - 1, 70, 7, DotRing); Ui.Disc(v, x, 71, 5, DotOn); }
            else Ui.Disc(v, x, 71, 5, DotOff);
        }
        Apply(g, onLane[k]);
    }

    // 손 자리 → 봉투 뒤판 → 쌓인 붕어빵 → 김 → 봉투 앞판(아래쪽을 가림) → 쪽지. 봉투 안쪽 기준 (0, 36) = 화면 y BagY
    // from = 붕어빵 하나를 놓은 무대 좌표: 맨 위 붕어빵이 거기서 포물선으로 봉투에 쏙 → 바스락 → 봉투가 꾹 (프로토타입 drawBag)
    public void DrawBag(int b, Vector2? from = null)
    {
        var v = bagVis[b];
        Clear(v);
        var g = gBag[b] = new List<Graphic>();
        var bag = d.Bags[b];
        int n = bag.Count;
        float sc = 1 + 0.03f * n, bx = 35 - 33 * sc, bw = 66 * sc;   // 많이 담을수록 가로로 불룩 (가운데 기준)
        Ui.Panel9(v, "ui/baking/ui_hand_slot", 48, 33, 0, 36, 70, 66);
        g.Add(Ui.Glow(v, Bag, bx, 32, bw, 64));
        bagBack[b] = Ui.Img(v, Bag, bx, 32, bw, 64).rectTransform;
        for (int j = 0; j < n; j++)
        {
            var (x, y) = Day.PileXY(j);
            var holder = Ui.Center(v, x + 19, 36 + y + 13.5f, 38, 27, Day.PileRot[j % 6], "pile");
            Ui.Bung(holder, bag[j].Batter, bag[j].Fill, 38);
            if (j == n - 1 && from.HasValue)
            {
                var at = Game.ToStage(RectTransformUtility.WorldToScreenPoint(null, holder.position));
                float dx = from.Value.x - at.x, dy = from.Value.y - at.y;
                Tween.Path(holder, .52f, new Vector2(.5f, .5f),
                    new PathKey(0, dx, dy, 1.3f, 1.3f), new PathKey(.55f, dx * .25f, -54, 1.1f, 1.1f),
                    new PathKey(.72f, 0, -30, 1, 1, true), new PathKey(.9f, 0, 2, 1.12f, .82f), new PathKey(1, 0, 0, 1, 1));
                Tween.After(v, .28f, () => Sound.Sfx("bag"));
                Tween.After(v, .47f, () =>   // 그때 있는 봉투 그림(사이에 다시 그렸으면 새 그림)
                {
                    float k = 1 + 0.03f * d.Bags[b].Count, sx = (k + .08f) / k;
                    foreach (var part in new[] { bagBack[b], bagFront[b] })
                        if (part) Tween.Path(part, .22f, new Vector2(.5f, 0), new PathKey(0, 0, 0, 1, 1), new PathKey(.5f, 0, 0, sx, .9f), new PathKey(1, 0, 0, 1, 1));
                });
            }
        }
        bagSteam[b] = n > 0 ? Ui.Img(v, Steam, 29, 36 + Day.PileXY(n - 1).y - 18, 12, 21) : null;
        bagFront[b] = Ui.Img(v, Bag + "_front", bx, 32, bw, 64).rectTransform;
        Tag(v, bag);
        Apply(g, onBag[b]);
    }

    // 봉투 앞에 붙인 쪽지: 담은 붕어빵 종류 × 개수 (3종류 넘으면 2줄 + "+n")
    static void Tag(Transform v, List<Item> bag)
    {
        var kinds = new List<(Item it, int n)>();
        foreach (var it in bag)
        {
            int i = kinds.FindIndex(r => Day.SameItem(r.it, it));
            if (i >= 0) kinds[i] = (kinds[i].it, kinds[i].n + 1); else kinds.Add((it, 1));
        }
        if (kinds.Count == 0) return;
        int rows = Mathf.Min(kinds.Count, 3), more = kinds.Count > 3 ? kinds.Count - 2 : 0;
        var tag = Ui.Node(v, 12, 36 + (rows > 2 ? 9 : 14), 46, rows * 17 + 3, "tag");
        Ui.Sliced(tag, "note", 0, 0, 46, rows * 17 + 3 + 1);   // + 그림자 1
        for (int j = 0; j < rows; j++)
        {
            if (more > 0 && j == 2) { Ui.Txt(tag, "+" + more, 6, 5 + 17 * j, 36, 11, TextAnchor.MiddleLeft, Ui.Ink); continue; }
            Mini(tag, kinds[j].it, 1, 1 + 17 * j);
            Ui.Txt(tag, "×" + kinds[j].n, 29, 5 + 17 * j, 17, 11, TextAnchor.MiddleLeft, Ui.Ink);
        }
    }

    // 쪽지용 작은 붕어빵: 도장을 크게 그려 작은 크기에서도 부재료가 보이게
    static void Mini(Transform p, Item it, float x, float y)
    {
        var r = Ui.Node(p, x, y, 26, 21, "mini");
        Ui.Img(r, Body(it), 0, 0, 26, 17);
        float dd = it.Fill.Count > 1 ? 12 : 15;
        var xs = it.Fill.Count > 1 ? new[] { 1f, 13f } : new[] { 4.2f };
        for (int k = 0; k < it.Fill.Count && k < xs.Length; k++)
            Ui.Img(r, GameRes.Stamp(it.Fill[k]), xs[k], 17 - dd * .75f, dd, dd);
    }

    // 말풍선 = 주문 (그림 + 개수), 얼굴은 팔리면 기쁜 얼굴
    public void DrawCust(int k)
    {
        var v = custVis[k];
        Clear(v);
        var g = gCust[k] = new List<Graphic>();
        bubble[k] = null;
        tipBar[k] = null;
        var c = d.Cust[k];
        if (c == null) return;
        var o = c.Order;
        bool one = o.Count == 1 && o[0].N == 1;
        float H = c.Critic ? 112 : o.Count > 1 ? 104 : 72;
        var bub = Ui.Node(v, 12, 82 - H, 84, H, "bubble");
        g.Add(Ui.Glow(bub, Bubble, 0, 0, 84, H));
        Ui.Panel9(bub, Bubble, 60, 29, 0, 0, 84, H);
        if (c.Critic)   // 평론가 (임시 모습): 말풍선 금테 + 붕어빵마다 김(따끈한 것만 받음) + 머리 위 금별 배지
        {
            Ui.Sliced(bub, "critic_frame", 2, 2, 80, H - 19);
            for (int j = 0; j < o.Count; j++)
            {
                var m = Config.Menu[o[j].Menu];
                Ui.Bung(bub, m.Batter, m.Fill, 40, 16, 12 + 26 * j);
                Ui.Img(bub, Steam, 58, 7 + 26 * j, 12, 21);
            }
        }
        else if (one) { var m = Config.Menu[o[0].Menu]; Ui.Bung(bub, m.Batter, m.Fill, 58, 13, 13); }
        else
            for (int j = 0; j < o.Count; j++)
            {
                var m = Config.Menu[o[j].Menu];
                float y = o.Count > 1 ? 12 + 34 * j : 20;
                Ui.Bung(bub, m.Batter, m.Fill, 40, 10, y);
                Ui.Txt(bub, "×" + o[j].N, 52, y + 5, 30, 17, TextAnchor.MiddleLeft, Ui.Ink);
            }
        bubble[k] = bub;
        if (d.Tutor == null && !c.Done)   // 팁 막대 (docs/dev/2026-12-16-tip.md 3절 ①안): 말풍선 위 가운데, 위 끝보다 16 위. 첫 튜토리얼 날은 없음
        {
            var bar = tipBar[k] = Ui.Node(v, 12 + 42 - 32, 82 - H - 16, 64, 13, "tipBar");
            Ui.Part(bar, "ui_progress_frame", 0, 0, 64, 13);
            tipFill[k] = Ui.Part(bar, "ui_progress_fill", 2, 1, 60, 11);
            TipBar(k, c);
        }
        var body = custBody[k] = Ui.Node(v, 0, 79, 96, 111, "body");   // 말풍선 · 배지 · 하트는 밖 (숨쉬지 않음)
        body.pivot = new Vector2(.5f, 0);
        body.anchoredPosition = new Vector2(48, -(79 + 111));   // 피벗을 아래 가운데로 옮겨도 자리는 그대로
        g.Add(Ui.Glow(body, GameRes.Face(c.Animal, "normal"), 0, 0, 96, 111));
        Ui.Img(body, GameRes.Face(c.Animal, c.Done ? "happy" : "normal"), 0, 0, 96, 111);
        if (c.Critic) Ui.Contain(v, "ui/map/icon_critic", -2, 70, 30, 30);
        if (c.Heart && !c.Done)   // 냄새를 맡고 온 손님: 말풍선 오른쪽 위 하트가 톡
        {
            var heart = Ui.Center(v, 88, 14, 26, 24, 0, "heart");
            Ui.Img(heart, "ui/common/ui_heart", 0, 0, 26, 24);
            Tween.Keys(heart, .4f, Vector2.zero, Vector2.one * 1.3f, Vector2.one);
        }
        Apply(g, onCust[k]);
    }

    // 매 프레임: 김 = 따끈함, 손님이 오고 감, 봉투째 건네면 되는 손님의 말풍선이 두근
    public void Tick()
    {
        for (int k = 0; k < d.Shelf.Length; k++)
            if (laneSteam[k] && d.Shelf[k].Count > 0) laneSteam[k].enabled = laneSteam[k].texture && d.Warmth(d.Shelf[k][0]) > Config.WarmSteamAt;   // 맨 앞 것의 따끈함
        for (int b = 0; b < d.Bags.Length; b++)
        {
            if (!bagSteam[b]) continue;
            float w = 0;
            foreach (var it in d.Bags[b]) w = Mathf.Max(w, d.Warmth(it));   // 제일 따끈한 것
            bagSteam[b].enabled = bagSteam[b].texture && w > Config.WarmSteamAt;
        }
        for (int k = 0; k < d.Cust.Length; k++)
        {
            var c = d.Cust[k];
            if (c != drawn[k])
            {
                drawn[k] = c;
                leaving[k] = false;
                DrawCust(k);
                if (c != null)
                {
                    Sound.Sfx("customer");
                    custAway[k].anchoredPosition = new Vector2(0, -40);
                    Tween.Move(custAway[k], Vector2.zero, .35f);   // 아래에서 떠오르며 나타남 (.cust transition)
                }
            }
            else if (c != null && c.Done && c.Leave <= 0.38f && !leaving[k])
            {
                leaving[k] = true;
                Tween.Move(custAway[k], new Vector2(0, 40), .35f, 1, 0);
            }
            if (bubble[k]) Tween.Pulse(bubble[k], d.BagFits(k));
            if (tipBar[k]) TipBar(k, c);
            if (custBody[k]) custBody[k].localScale = c != null && !c.Done ? Breath(k) : Vector3.one;   // 받고 기뻐하면 멈춤
        }
    }

    // 3초까지 꽉 찼다가 25초까지 줄어듦, 0이면 숨김
    void TipBar(int k, Customer c)
    {
        float r = Day.TipRatio(c.Wait);
        tipBar[k].gameObject.SetActive(!c.Done && r > 0);
        Ui.Fill9(tipFill[k], 60, r);
    }

    // 숨쉬기 시안 ② 말랑 (docs/dev/2026-12-15-customer-breath.md 2절): 세로로 늘면 가로로 살짝 줄어듦, 2.6초 한 번
    static Vector3 Breath(int k)
    {
        float s = .025f * (Mathf.Sin(2 * Mathf.PI * Time.time / 2.6f + BreathPhase[k]) + 1) / 2;
        return new Vector3(1 - s / 2, 1 + s, 1);
    }

    public void SetGlow(Target t, bool on)
    {
        switch (t.To)
        {
            case To.Cust: onCust[t.I] = on; Apply(gCust[t.I], on); break;
            case To.Lane: onLane[t.I] = on; Apply(gLane[t.I], on); break;
            case To.Bag: onBag[t.I] = on; Apply(gBag[t.I], on); break;
            default: onTrash = on; Apply(gTrash, on); break;
        }
    }

    public bool Glowing(Target t) => t.To == To.Cust ? onCust[t.I] : t.To == To.Lane ? onLane[t.I] : t.To == To.Bag ? onBag[t.I] : onTrash;

    // 끄는 그림 아래의 빛나는 놓을 곳을 1.07배로 (.hot). null이면 모두 1
    public void SetHot(Target? t)
    {
        var v = t.HasValue ? Vis(t.Value) : null;
        if (v == hot) return;
        if (hot) hot.localScale = Vector3.one;
        hot = v;
        if (hot) hot.localScale = new Vector3(1.07f, 1.07f, 1);
    }

    public RectTransform Vis(Target t) => t.To == To.Cust ? custVis[t.I] : t.To == To.Lane ? laneVis[t.I] : t.To == To.Bag ? bagVis[t.I] : trashVis;
    public RectTransform LaneRoot(int k) => laneRoot[k];
    public RectTransform CustRoot(int k) => custRoot[k];
    public RectTransform BagRoot(int b) => bagRoot[b];
}

// 놓을 곳 표시: 끄는 그림 아래에서 이것을 찾음
public class DropTarget : MonoBehaviour
{
    [System.NonSerialized] public Target t;   // 코드가 만들 때 정함 (씬에 저장하지 않음)
}
