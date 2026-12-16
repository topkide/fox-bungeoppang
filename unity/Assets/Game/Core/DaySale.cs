// 하루 영업의 팔기 부분 (프로토타입 lift · unlift · canDrop · put · fits · newOrder · sell, step()의 냄새 · 손님)
// 진열대 6줄 · 봉투 3개 · 손님 3자리 (줄 수 · 자리 수는 Config). UnityEngine 없이 테스트
using System;
using System.Collections.Generic;
using System.Linq;

public class Item
{
    public string Batter;
    public List<string> Fill;
    public float Made;   // 틀에서 꺼낸 순간의 Day.T (온기 계산)
    public bool Racked;  // 진열 줄에 한 번이라도 올랐음 (봉투로 옮겨도 남음, rack 미션)
}

public class OrderLine
{
    public string Menu;
    public int N;
}

public class Customer
{
    public string Animal;
    public List<OrderLine> Order;
    public bool Done;
    public float Leave = -1;   // 팔린 뒤 자리를 비울 때까지 남은 초
    public bool Heart;         // 냄새를 맡고 온 손님 (튜토리얼 ③): 머리 위 하트
    public bool Critic;        // 평론가: 따끈한 붕어빵만 받고 값 × criticPayMul, 받으면 이 지역 합격
    public float Wait;         // 자리에 선 뒤 받을 때까지 지난 초 (일시정지 중엔 안 셈) → 팁
}

public enum From { Slot, Lane, Top, Bag }
public struct Src { public From From; public int I; }   // I = 칸 · 줄 · 봉투 번호
public enum To { Trash, Bag, Lane, Cust }
public struct Target { public To To; public int I; }

public partial class Day
{
    public static readonly float[] CustX = { 70, 195, 320 }, ShelfX = { 40.5f, 103, 165, 226, 288, 349 }, BagX = { 84, 160, 236 };
    public static readonly float[] PileDx = { 0, -8, 7, -4, 9, -9 }, PileRot = { -4, 10, -11, 5, -14, 13 };   // 봉투 속 붕어빵이 엇갈려 쌓이는 자리
    public const float BagC = 35, BagY = 767;   // 봉투 자리 안 봉투 가운데, 봉투 바닥 y

    public float T;   // 오늘 지난 시간(초)
    public List<Item>[] Shelf = Enumerable.Range(0, Config.RackRows).Select(_ => new List<Item>()).ToArray();   // 앞 = 먼저 놓은 것
    public List<Item>[] Bags = Enumerable.Range(0, Config.BagSlots).Select(_ => new List<Item>()).ToArray();
    public Customer[] Cust = new Customer[Config.CustomerMax];
    public float SpawnIn = Config.FirstCustomerDelay;
    public Dictionary<string, int> Sold = new Dictionary<string, int>(), SoldAmt = new Dictionary<string, int>();
    public int WasteN, WasteCost;
    public Func<double> Rnd = new Random().NextDouble;
    MoldSlot kept;   // 틀에서 꺼낸 칸의 사본 (한 번에 하나만 끔)
    bool criticCame;
    public bool CriticPassed;   // 오늘 평론가 합격 (영수증 배지)
    public int LastTip;         // 마지막 Sell의 팁 (화면이 값 동전과 따로 띄움)

    public float Warmth(Item it) => Math.Max(0, 1 - (T - it.Made) / Config.WarmCoolTime);
    public int Smell() => Math.Min(Shelf.Sum(l => l.Count(it => Warmth(it) > Config.WarmSmellAt)), Config.CustomerMaxSmell);

    public static bool SameItem(Item a, Item b) => a.Batter == b.Batter && a.Fill.SequenceEqual(b.Fill);
    public static int ItemCost(Item it) => Config.BatterCost[it.Batter] + it.Fill.Sum(f => Config.FillCost[f]);

    // 봉투 바닥(BagY) 기준 j번째 붕어빵의 왼쪽 위 (폭 38)
    public static (float x, float y) PileXY(int j) => (BagC - 19 + PileDx[j % 6], -4 - 5 * j);

    // 봉투 b(n개)에서 누른 곳이 맨 위 붕어빵이면 그것만, 아니면 봉투째
    public static bool GrabsTop(int b, int n, float px, float py)
    {
        var (x, y) = PileXY(n - 1);
        return py < BagY + y + 18 && Math.Abs(px - (BagX[b] + x + 19)) < 26;
    }

    public Action<int> Booked;   // 도감에 새로 기록된 틀 칸 번호

    public bool CanGrab(Src s)
    {
        switch (s.From)
        {
            case From.Slot: var m = Slots[s.I]; return Glove && m.St == "cookB" && m.P >= 1 && InFront(s.I);
            case From.Lane: return Shelf[s.I].Count > 0;
            default: return Bags[s.I].Count > 0;
        }
    }

    // 집은 곳에서 빼냄 → 놓을 곳이 아니면 Unlift로 되돌림
    public List<Item> Lift(Src s)
    {
        switch (s.From)
        {
            case From.Slot:
                var m = Slots[s.I];
                kept = new MoldSlot { St = m.St, Batter = m.Batter, Fill = m.Fill.ToList(), P = m.P, T = m.T };
                if (P.Record(kept.Batter, kept.Fill) != null) Booked?.Invoke(s.I);   // 도감: 처음 꺼낸 메뉴 → 기록 (제자리로 돌려도 남음) + 굽기 화면 '도감 톡'
                m.St = "empty"; m.Batter = null; m.Fill = new List<string>(); m.P = 0;
                return new List<Item> { new Item { Batter = kept.Batter, Fill = kept.Fill.ToList(), Made = T } };
            case From.Lane:
                var it = Shelf[s.I][0];
                Shelf[s.I].RemoveAt(0);
                return new List<Item> { it };
            case From.Top:
                var bag = Bags[s.I];
                var top = bag[bag.Count - 1];
                bag.RemoveAt(bag.Count - 1);
                return new List<Item> { top };
            default:
                var all = Bags[s.I];
                Bags[s.I] = new List<Item>();
                return all;
        }
    }

    public void Unlift(Src s, List<Item> items)
    {
        switch (s.From)
        {
            case From.Slot:
                var m = Slots[s.I];
                m.St = kept.St; m.Batter = kept.Batter; m.Fill = kept.Fill.ToList(); m.P = kept.P; m.T = kept.T;
                break;
            case From.Lane: Shelf[s.I].Insert(0, items[0]); break;
            default: Bags[s.I].AddRange(items); break;
        }
    }

    public bool CanDrop(Target t, Src s, List<Item> items)
    {
        if (Tutor != null && !Tutor.AllowsDrop(t)) return false;   // 튜토리얼 날: 그 단계가 정한 곳만 (버리기 없음)
        bool one = s.From != From.Bag;
        var it = items[0];
        switch (t.To)
        {
            case To.Trash: return true;
            case To.Bag:   // 붕어빵은 넣기, 봉투째는 빈 자리로 옮기기
                var bag = Bags[t.I];
                return one ? !(s.From == From.Top && s.I == t.I) && bag.Count < Config.BagMax : t.I != s.I && bag.Count == 0;
            case To.Lane:
                var lane = Shelf[t.I];
                return one && !(s.From == From.Lane && s.I == t.I) && lane.Count < P.RackCap() && (lane.Count == 0 || SameItem(lane[0], it));
            default:   // 손님: 주문과 똑같을 때만 (1개 주문은 붕어빵 하나, 여러 개는 봉투째)
                var c = Cust[t.I];
                return c != null && !c.Done && Takes(c, items);
        }
    }

    // 놓기. 손님이면 판매 금액을 돌려줌
    public int Put(Target t, Src s, List<Item> items)
    {
        switch (t.To)
        {
            case To.Trash: foreach (var it in items) Waste(it); return 0;
            case To.Bag: if (s.From == From.Bag) Bags[t.I] = items; else Bags[t.I].Add(items[0]); return 0;
            case To.Lane: items[0].Racked = true; Shelf[t.I].Add(items[0]); return 0;
            default: return Sell(t.I, items);
        }
    }

    // 받는지: 주문과 똑같고, 평론가면 모두 따끈해야 함
    public bool Takes(Customer c, List<Item> items) => Fits(c, items) && (!c.Critic || items.All(it => Warmth(it) >= Config.CriticWarmAt));

    // 봉투 내용이 주문과 정확히 같은지
    public static bool Fits(Customer c, List<Item> items)
    {
        var need = c.Order.ToDictionary(r => r.Menu, r => r.N);
        foreach (var it in items)
        {
            var id = Names.MenuOf(it.Batter, it.Fill);
            if (id == null || !need.TryGetValue(id, out var n) || n == 0) return false;
            need[id] = n - 1;
        }
        return need.Values.All(v => v == 0);
    }

    public List<OrderLine> NewOrder()
    {
        var menus = P.UnlockedMenus();
        var w = Order;
        string Pick() => menus[(int)Math.Floor(Rnd() * menus.Count)];
        double r = Rnd() * w.Sum();
        int n = 1;
        while (n < w.Length && r >= w[n - 1]) { r -= w[n - 1]; n++; }
        var a = Pick();
        if (n > 1 && menus.Count > 1 && Rnd() < TwoKinds)
        {
            var b2 = a;
            while (b2 == a) b2 = Pick();
            int na = 1 + (int)Math.Floor(Rnd() * (n - 1));
            return new List<OrderLine> { new OrderLine { Menu = a, N = na }, new OrderLine { Menu = b2, N = n - na } };
        }
        return new List<OrderLine> { new OrderLine { Menu = a, N = n } };
    }

    // 평론가 주문: 이 지역에서 연 붕어빵 중 비싼 것부터 n가지를 1개씩
    public List<OrderLine> CriticOrder() => P.UnlockedMenus().OrderByDescending(m => Config.Menu[m].Price).Take(Config.CriticKinds)
        .Select(m => new OrderLine { Menu = m, N = 1 }).ToList();

    // 팁 비율: TipFullSec초 안이면 1, TipZeroSec초 넘으면 0, 사이는 곧게 (말풍선 위 막대도 이 값)
    public static float TipRatio(float wait) => Math.Max(0, Math.Min(1, (Config.TipZeroSec - wait) / (Config.TipZeroSec - Config.TipFullSec)));

    // 붕어빵마다 기본 가격 × 가격 강화 × 온기 보너스 × 입은 옷 (× 광고 보상), 10원 단위 (JS Math.round). 평론가는 그 값 × criticPayMul
    // 값(매출)을 돌려주고, 팁(값 × TipMax × 빠름, 10원 반올림, 튜토리얼 날 0)은 LastTip · Tips로
    public int Sell(int k, List<Item> items)
    {
        var c = Cust[k];
        int total = 0;
        foreach (var it in items)
        {
            var id = Names.MenuOf(it.Batter, it.Fill);
            double price = Config.Menu[id].Price * (1 + Config.PriceStep * (double)P.PriceLevel(id)) * (1 + Config.WarmBonus * (double)Warmth(it)) * (1 + (double)P.OutfitBonus) * P.BoostPriceMul;
            int p = (int)Math.Floor(price / Config.PriceRound + 0.5) * Config.PriceRound;
            if (c.Critic) p = (int)Math.Round(p * (double)Config.CriticPayMul);
            total += p;
            Sold[id] = (Sold.TryGetValue(id, out var sn) ? sn : 0) + 1;
            SoldAmt[id] = (SoldAmt.TryGetValue(id, out var sa) ? sa : 0) + p;
            P.Count("sell", 1, id);
            if (it.Racked) P.Count("rack");
            if (Warmth(it) >= Config.WarmSteamAt) P.Count("hot");
        }
        if (c.Order.Sum(o => o.N) >= 2) P.Count("bag");   // 2개 이상 주문은 봉투째로만 건넴
        if (c.Order.Count == 2) P.Count("mix");
        Earned += total;
        LastTip = Tutor != null ? 0 : (int)Math.Floor(total * (double)Config.TipMax * TipRatio(c.Wait) / Config.PriceRound + 0.5) * Config.PriceRound;
        Tips += LastTip;
        P.Save.money += total + LastTip;
        c.Done = true;
        if (c.Critic) CriticPassed = P.Save.Here.critic = true;
        c.Leave = 1.08f;   // 0.7초 뒤 떠나기 시작, 0.38초 동안 사라짐
        return total;
    }

    // 봉투째 건네면 되는 손님 (말풍선 두근)
    public bool BagFits(int k)
    {
        var c = Cust[k];
        return c != null && !c.Done && Bags.Any(b => b.Count > 0 && Takes(c, b));
    }

    // 한 프레임: 팔린 손님은 떠나고, 냄새(따끈한 진열 붕어빵)가 많을수록 새 손님이 자주 옴
    void AdvanceSale(float dt)
    {
        for (int k = 0; k < Cust.Length; k++)
        {
            var c = Cust[k];
            if (c == null) continue;
            if (!c.Done) { c.Wait += dt; continue; }
            c.Leave -= dt;
            if (c.Leave <= 0) Cust[k] = null;
        }
        if (Tutor != null) { Script(); return; }
        if (T >= Config.DayLength) return;
        var free = Enumerable.Range(0, Cust.Length).Where(k => Cust[k] == null).ToList();
        if (CriticDue && !criticCame && T >= Config.CriticArriveAfter)   // 평론가: 빈 자리에 (자리가 날 때까지 보통 손님도 안 옴)
        {
            if (free.Count == 0) return;
            Cust[free[0]] = new Customer { Animal = Config.Animals[(int)Math.Floor(Rnd() * Config.Animals.Length)], Order = CriticOrder(), Critic = true };
            criticCame = true;
            return;
        }
        SpawnIn -= dt;
        if (SpawnIn > 0 || free.Count == 0) return;
        int at = free[(int)Math.Floor(Rnd() * free.Count)];
        Cust[at] = new Customer { Animal = Config.Animals[(int)Math.Floor(Rnd() * Config.Animals.Length)], Order = NewOrder() };
        SpawnIn = (float)(Interval / (1 + Config.CustomerSmellBoost * Smell()) * (1 - Config.CustomerIntervalRandom + Rnd() * 2 * Config.CustomerIntervalRandom));
    }

    // 튜토리얼 날 대본 손님 (자리, 동물, 팥 붕어빵 개수, 하트): ① 들어오고 firstCustomerDelay 뒤 · ② ①이 떠나면 · ③ 진열하고 1.5초 뒤
    public static readonly (int seat, string animal, int n, bool heart)[] TutCust = { (0, "rabbit", 1, false), (1, "bear", 2, false), (2, "cat", 1, true) };
    public const float TutSmellWait = 1.5f;
    public int TutNext;        // 다음에 올 대본 손님
    float shelvedAt = -1;      // 처음 진열한 Day.T

    void Script()
    {
        if (tutEndAt < 0 && Tutor.Step?.Next == "close") tutEndAt = T;   // 9j: 시계를 빠르게 흘리기 시작
        if (TutNext >= TutCust.Length) return;
        if (shelvedAt < 0 && Shelf.Any(l => l.Count > 0)) shelvedAt = T;
        bool go = TutNext == 0 ? T >= Config.FirstCustomerDelay
                : TutNext == 1 ? Cust[0] == null
                : shelvedAt >= 0 && T - shelvedAt >= TutSmellWait - 1e-4f;
        if (!go) return;
        var (seat, animal, n, heart) = TutCust[TutNext++];
        Cust[seat] = new Customer { Animal = animal, Order = new List<OrderLine> { new OrderLine { Menu = Config.StarterMenu, N = n } }, Heart = heart };
    }
}
