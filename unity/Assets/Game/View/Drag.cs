// 끌어다 놓기: 틀의 다 구운 붕어빵(장갑) · 진열 줄 맨 앞 · 봉투 맨 위 붕어빵 · 봉투째 → 손님 · 진열 줄 · 봉투 · 버리기
// 프로토타입 grab · pointermove · pointerup · drop (705~809행). 누름 · 끌기 · 뗌은 처음 누른 바탕 노드(DragSource, 틀은 WheelInput)가 받아 여기로 넘김
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.EventSystems;

[NoAutoStaticsCleanup]   // 바뀌지 않는 표 · 색 값만 있음
public class Drag
{
    const float Lift = 26, Threshold = 6;   // 끄는 그림은 손가락보다 26px 위 (손가락에 가리지 않게), 6px 넘게 움직이면 집음
    static readonly Color Shadow = new Color(60 / 255f, 30 / 255f, 10 / 255f, .35f);
    static readonly Target[] All =
    {
        new Target { To = To.Cust, I = 0 }, new Target { To = To.Cust, I = 1 }, new Target { To = To.Cust, I = 2 },
        new Target { To = To.Lane, I = 0 }, new Target { To = To.Lane, I = 1 }, new Target { To = To.Lane, I = 2 },
        new Target { To = To.Lane, I = 3 }, new Target { To = To.Lane, I = 4 }, new Target { To = To.Lane, I = 5 },
        new Target { To = To.Bag, I = 0 }, new Target { To = To.Bag, I = 1 }, new Target { To = To.Bag, I = 2 },
        new Target { To = To.Trash },
    };

    readonly Day d;
    readonly BakeScreen s;
    readonly List<RaycastResult> hits = new List<RaycastResult>();
    bool down, returning;   // returning: 제자리로 돌아가는 0.18초 (그동안 새로 집지 않음: Day가 틀 칸 사본을 하나만 기억)
    int id;
    Src src;
    Vector2 p0;
    List<Item> items;       // null = 아직 안 집음 (탭일 수도 있음)
    RectTransform ghost;
    RectTransform back;     // 제자리로 돌아가는 고스트 (하루가 끝나면 Cancel이 바로 마무리)
    Src backFrom;
    List<Item> backItems;

    public Drag(Day d, BakeScreen s) { this.d = d; this.s = s; }

    public bool Active => down;

    public void Down(Src from, PointerEventData e)
    {
        if (down && e.pointerId == id) Cancel();   // 같은 손가락이 또 누름 = 뗌을 못 받은 채 남은 끌기
        if (down || returning || d.Paused || !d.CanGrab(from)) return;
        down = true;
        src = from;
        id = e.pointerId;
        p0 = Game.ToStage(e.position);
        items = null;
    }

    public void Move(PointerEventData e)
    {
        if (!down || e.pointerId != id) return;   // 다른 손가락은 무시
        if (d.Paused) { Cancel(); return; }
        var p = Game.ToStage(e.position);
        if (items == null)
        {
            if (Vector2.Distance(p, p0) < Threshold) return;
            Pick();
        }
        Follow(p);
    }

    public void Up(PointerEventData e)
    {
        if (!down || e.pointerId != id) return;
        if (d.Paused) { Cancel(); return; }
        var p = Game.ToStage(e.position);
        if (items == null)
        {
            if (Vector2.Distance(p, p0) < Threshold) { down = false; Tap(); return; }
            Pick();   // 한 프레임에 멀리 움직이고 바로 뗌(빠른 튕김): 끌기로 봄
            Follow(p);
        }
        down = false;
        Drop(HitAt(p), p);
    }

    // 끌기가 끊김(일시정지 · 하루 끝): 들고 있던 것과 돌아가던 것을 바로 제자리로
    public void Cancel()
    {
        if (returning) { Object.Destroy(back.gameObject); Land(); }   // 고스트와 함께 귀환 tween도 사라짐
        if (!down) return;
        down = false;
        if (items == null) return;
        Unglow();
        Object.Destroy(ghost.gameObject);
        ghost = null;
        d.Unlift(src, items);
        items = null;
        Redraw(src);
    }

    void Pick()
    {
        items = d.Lift(src);
        Sound.Sfx(src.From == From.Slot ? "takeout" : src.From == From.Lane ? "tap" : src.From == From.Top ? "bag" : "fold");   // 봉투째: 입구를 접어서 듦
        Redraw(src);
        ghost = Ghost();
        foreach (var t in All) s.Sale.SetGlow(t, d.CanDrop(t, src, items));   // 놓을 수 있는 곳이 빛남 (집을 때 한 번 정함)
    }

    // 손가락을 따라다니는 그림 + 그림자 (#ghost drop-shadow 0 6px 4px)
    RectTransform Ghost()
    {
        var g = Ui.Node(s.Ghost, 0, 0, 0, 0, "ghost");
        if (src.From == From.Bag)
        {
            const string closed = "ui/baking/ui_bag_closed";
            Ui.Img(g, closed, -33, -25, 66, 62).color = Shadow;
            var bag = Ui.Center(g, 0, 0, 66, 62, 0, "bag");
            Ui.Img(bag, closed, 0, 0, 66, 62);
            Tween.Keys(bag, .22f, new Vector2(1.15f, .8f), new Vector2(.95f, 1.05f), Vector2.one);   // 들면 입구를 꾹 접음
        }
        else
        {
            var it = items[0];
            Ui.Img(g, GameRes.Body(it.Batter), -28, -14, 56, 56 * 111 / 170f).color = Shadow;
            Ui.Bung(g, it.Batter, it.Fill, 56, -28, -20);
        }
        return g;
    }

    void Follow(Vector2 p)
    {
        ghost.anchoredPosition = new Vector2(p.x, -(p.y - Lift));
        var t = HitAt(p);
        s.Sale.SetHot(t.HasValue && s.Sale.Glowing(t.Value) ? t : null);
    }

    // 끄는 그림 아래(손가락보다 26px 위)의 놓을 곳: 맨 위에 맞은 것의 바탕 노드
    Target? HitAt(Vector2 p)
    {
        var es = EventSystem.current;
        hits.Clear();
        es.RaycastAll(new PointerEventData(es) { position = Game.ToScreen(new Vector2(p.x, p.y - Lift)) }, hits);
        if (hits.Count == 0) return null;
        var dt = hits[0].gameObject.GetComponentInParent<DropTarget>();
        return dt ? dt.t : (Target?)null;
    }

    // 그냥 탭: 틀 칸은 탭 규칙(다 구운 건 톡), 진열 줄 · 봉투는 끌 수 있다고 톡
    void Tap()
    {
        if (src.From == From.Slot) { s.Wheel.Tap(src.I); return; }
        var t = src.From == From.Lane ? new Target { To = To.Lane, I = src.I } : new Target { To = To.Bag, I = src.I };
        Tween.Keys(s.Sale.Vis(t), .22f, Vector2.one, Vector2.one * 1.1f, Vector2.one);
    }

    void Drop(Target? hit, Vector2 p)
    {
        Unglow();
        var g = ghost;
        var from = src;
        var its = items;
        ghost = null;
        items = null;
        if (hit.HasValue && d.CanDrop(hit.Value, from, its))
        {
            var t = hit.Value;
            int earned = d.Earned;
            d.Put(t, from, its);
            d.Tutor?.On(Tutorial.DropEv(t));
            switch (t.To)
            {
                case To.Trash: Sound.Sfx("trash"); break;
                case To.Bag:
                    if (from.From == From.Bag) { Sound.Sfx("bag"); s.Sale.DrawBag(t.I); }   // 봉투째: 바로
                    else s.Sale.DrawBag(t.I, new Vector2(p.x, p.y - Lift));                // 하나: 놓은 자리에서 봉투로 쏙 (소리는 착지에 맞춰)
                    break;
                case To.Lane: Sound.Sfx("tap"); s.Sale.DrawLane(t.I); break;
                case To.Cust:
                    Sound.Sfx("coin"); Game.I.Persist(); s.Sale.DrawCust(t.I);
                    Ui.Float(s.Fx, "+" + Names.Won(d.Earned - earned), Day.CustX[t.I] - 30, 130);
                    if (d.LastTip > 0)   // 팁: 값 동전 0.15초 뒤 오른쪽 아래에 따로 (동전 소리를 높게 한 번 더)
                    {
                        int tip = d.LastTip, x = (int)Day.CustX[t.I] - 6;
                        Tween.After(s.Fx, .15f, () => { Ui.TipFloat(s.Fx, tip, x, 152); Sound.Sfx("coin", 1, true); });
                    }
                    break;
            }
            if (t.To == To.Bag) { Object.Destroy(g.gameObject); return; }   // 봉투가 받음
            var to = t.To == To.Cust ? new Vector2(Day.CustX[t.I], 150) : new Vector2(p.x, p.y - Lift);
            Tween.Move(g, to, .22f, .5f, 0, true, () => Object.Destroy(g.gameObject));
            return;
        }
        if (hit.HasValue && hit.Value.To == To.Cust && d.Cust[hit.Value.I] is Customer cr && cr.Critic && !cr.Done) Tween.Shake(s.Sale.Vis(hit.Value));   // 평론가가 안 받음 (식었거나 주문과 다름)
        returning = true;   // 놓을 곳이 아니면 제자리로
        back = g; backFrom = from; backItems = its;
        Tween.Move(g, Home(from), .18f, 1, 1, true, () => { Object.Destroy(g.gameObject); if (back == g) Land(); });   // Cancel이 먼저 마무리했으면 (Destroy는 프레임 끝이라 이번 프레임엔 아직 불릴 수 있음) 건너뜀
    }

    void Land()
    {
        d.Unlift(backFrom, backItems);
        Redraw(backFrom);
        back = null; backItems = null;
        returning = false;
    }

    // 집은 곳의 가운데 (제자리로 돌아갈 때)
    Vector2 Home(Src f)
    {
        switch (f.From)
        {
            case From.Slot: return s.Wheel.SlotCenter(f.I);
            case From.Lane: return new Vector2(Day.ShelfX[f.I], 301);
            case From.Top:
                var (x, y) = Day.PileXY(d.Bags[f.I].Count);
                return new Vector2(Day.BagX[f.I] + x + 19, Day.BagY + y + 13);
            default: return new Vector2(Day.BagX[f.I] + Day.BagC, Day.BagY + 28);
        }
    }

    void Redraw(Src f)
    {
        if (f.From == From.Slot) s.Wheel.DrawSlot(f.I);
        else if (f.From == From.Lane) s.Sale.DrawLane(f.I);
        else s.Sale.DrawBag(f.I);
    }

    void Unglow()
    {
        foreach (var t in All) s.Sale.SetGlow(t, false);
        s.Sale.SetHot(null);
    }
}

// 진열 줄 · 봉투 자리의 바탕 노드: 누르면 끌기 시작. 봉투는 누른 곳이 맨 위 붕어빵이면 그것만, 아니면 봉투째
public class DragSource : MonoBehaviour, IInitializePotentialDragHandler, IPointerDownHandler, IDragHandler, IPointerUpHandler
{
    public From from;
    public int i;

    static Drag D => Game.I.Bake?.Drag;   // 메인으로 간 직후(굽기 화면이 없음)에 남은 입력은 무시

    public void OnInitializePotentialDrag(PointerEventData e) => e.useDragThreshold = false;

    public void OnPointerDown(PointerEventData e)
    {
        if (D == null) return;
        var f = from;
        if (from != From.Lane)
        {
            var p = Game.ToStage(e.position);
            int n = Game.I.Today.Bags[i].Count;
            f = n > 0 && Day.GrabsTop(i, n, p.x, p.y) ? From.Top : From.Bag;
        }
        D.Down(new Src { From = f, I = i }, e);
    }

    public void OnDrag(PointerEventData e) => D?.Move(e);
    public void OnPointerUp(PointerEventData e) => D?.Up(e);
}
