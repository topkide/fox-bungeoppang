// 메인 화면 주민: 지나가기 → 냄새 맡고 멈춤 → 줄 서기 → 붕어빵 받아 먹으며 떠나기, 아래 광장은 산책 (프로토타입 townLoop, 순수 C#)
// 수치는 시트(Config.Town*), 배치는 프로토타입 TOWN 그대로. 그리기는 TownView
using System;
using System.Collections.Generic;
using System.Linq;

public class Npc
{
    public string Animal;
    public float X, Y, V = 30, Step;   // 발 위치, 속도(px/초), 걷기 그림 시간
    public int Dir;                    // 1 오른쪽, -1 왼쪽
    public string Pose = "stand";      // stand · walk1 · walk2 · eat (그림 이름 그대로)
    public int Slot = -1;              // 줄 자리 (-1 = 줄 아님)
    public bool Eat;
    public string Emo;                 // null · heart · want (머리 위 표시)
    public float EmoT;                 // 표시가 뜬 뒤 지난 초
    public int Seat = -1;              // 광장 자리 (걸어가는 동안에도 찜, -1 = 없음)
    public float SitT = -1;            // 앉은 뒤 지난 초 (-1 = 안 앉음)
    internal readonly List<(float x, float y, float wait, Action then)> Path = new List<(float, float, float, Action)>();   // wait < 0 = 걷기
    public bool Busy => Path.Count > 0;
}

#if UNITY_5_3_OR_NEWER
[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]   // 읽기 전용 배치 표뿐
#endif
public class Town
{
    public const float Qx = 200, Qy = 396, Gap = 54, WalkY = 366;   // 줄 맨 앞 발 위치(가게 가운데), 뒤로 오른쪽으로 54씩 / 가게 앞 인도
    public static readonly float[] Plaza = { 40, 350, 480, 650 }, Sniff = { 110, 170 };   // 광장 x1 x2 y1 y2 / 냄새 맡고 멈추는 x
    public static readonly string[] Animals = { "bear", "cat", "rabbit" };
    public static readonly Dictionary<string, float> W = new Dictionary<string, float> { ["bear"] = 60, ["cat"] = 57, ["rabbit"] = 49 };   // 높이 70일 때 폭

    // 광장 구조물 (docs/dev/2026-12-13-town-plaza.md): 강화 TownPropEvery개마다 이 순서로 하나씩. 바닥 가운데 x y · 그림 w h · 바닥 사각형 fw fh(위쪽으로) · 앉는 자리 2개 (dx, dy). 크기 · 거리는 모두 × Scale(y)
    public static readonly (string pic, float x, float y, float w, float h, float fw, float fh, float[] seats)[] Props =
    {
        ("prop_bench", 82, 648, 112, 73, 112, 20, new float[] { -23, -23, 23, -23 }),
        ("prop_bench_lamp", 300, 540, 115, 121, 112, 20, new float[] { -24, -23, 21, -23 }),
        ("prop_fountain", 205, 588, 133, 87, 133, 30, new float[] { -23, -13, 23, -13 }),
    };
    public readonly Npc[] Seats = new Npc[6];   // 자리 i = 구조물 i / 2의 왼쪽(짝수) · 오른쪽(홀수)

    public readonly List<Npc> Npcs = new List<Npc>();
    public Func<double> Rnd = new Random().NextDouble;
    public float SpawnIn = 1, ServeIn = 4, Baking;   // Baking > 0 = 여우가 굽는 모습
    public bool Started;
    int bought;
    public Progress P;                     // 있으면 맨 앞 주민에게 건넬 때 진열장 붕어빵을 팖 (TownView가 매 프레임 넣음)
    public Action<string, int> Sold;       // 진열장에서 팔림 (메뉴 Key, 값) → 화면 연출 · 저장

    public static int QueueCap(int bought) => Math.Min(Config.TownQueueMax, Config.TownQueueStart + bought / Config.TownQueueGrowEvery);   // 가게가 클수록 줄이 길어짐
    public static float Scale(float y) => 0.85f + (y - WalkY) * 0.0011f;   // 멀수록(y 작을수록) 작게
    public List<Npc> Queue() => Npcs.Where(n => n.Slot >= 0).OrderBy(n => n.Slot).ToList();
    public static int PropCount(int bought) => Math.Min(Props.Length, bought / Config.TownPropEvery);

    public static (float x, float y) SeatPos(int i)
    {
        var p = Props[i / 2];
        float s = Scale(p.y);
        return (p.x + p.seats[i % 2 * 2] * s, p.y + p.seats[i % 2 * 2 + 1] * s);
    }

    // 구조물 i에서 주민 발이 들어가면 안 되는 사각형: 바닥 사각형 + 몸 반 폭 · 발 여유. x0 x1 / y0 뒤 · y1 앞
    public static (float x0, float x1, float y0, float y1) Box(int i)
    {
        var p = Props[i];
        float s = Scale(p.y);
        return (p.x - p.fw * s / 2 - 22, p.x + p.fw * s / 2 + 22, p.y - p.fh * s - 6, p.y + 6);
    }
    static bool In((float x0, float x1, float y0, float y1) b, float x, float y) => x > b.x0 && x < b.x1 && y > b.y0 && y < b.y1;

    // 선분 a→c가 사각형 안(테두리 제외)을 지나는지 (Liang–Barsky)
    static bool Cross((float x0, float x1, float y0, float y1) b, float ax, float ay, float cx, float cy)
    {
        float t0 = 0, t1 = 1;
        bool Clip(float p, float d, float lo, float hi)
        {
            if (Math.Abs(d) < 1e-6f) return p > lo && p < hi;
            float u = (lo - p) / d, v = (hi - p) / d;
            t0 = Math.Max(t0, Math.Min(u, v));
            t1 = Math.Min(t1, Math.Max(u, v));
            return t0 < t1 - 1e-4f;
        }
        return Clip(ax, cx - ax, b.x0, b.x1) && Clip(ay, cy - ay, b.y0, b.y1);
    }

    static float Dist(float ax, float ay, float bx, float by) => (float)Math.Sqrt((ax - bx) * (ax - bx) + (ay - by) * (ay - by));

    // 사각형을 도는 가장 짧은 길(모서리 1 ~ 2개)의 첫 모서리
    static (float x, float y) Around((float x0, float x1, float y0, float y1) b, float px, float py, float tx, float ty)
    {
        var c = new[] { (x: b.x0, y: b.y0), (x: b.x1, y: b.y0), (x: b.x1, y: b.y1), (x: b.x0, y: b.y1) };   // 고리 순서
        var pick = c[0];
        float best = float.MaxValue;
        for (int k = 0; k < 4; k++)
        {
            if (Dist(px, py, c[k].x, c[k].y) < .01f || Cross(b, px, py, c[k].x, c[k].y)) continue;   // 서 있는 모서리는 건너뜀 (제자리 멈춤 방지)
            float d0 = Dist(px, py, c[k].x, c[k].y);
            if (!Cross(b, c[k].x, c[k].y, tx, ty) && d0 + Dist(c[k].x, c[k].y, tx, ty) < best) { best = d0 + Dist(c[k].x, c[k].y, tx, ty); pick = c[k]; }
            foreach (var j in new[] { (k + 1) % 4, (k + 3) % 4 })
            {
                float d = d0 + Dist(c[k].x, c[k].y, c[j].x, c[j].y) + Dist(c[j].x, c[j].y, tx, ty);
                if (!Cross(b, c[j].x, c[j].y, tx, ty) && d < best) { best = d; pick = c[k]; }
            }
        }
        return pick;
    }

    // 걷는 길이 보이는 구조물을 지나면 먼저 들를 곳. 앉는 자리처럼 사각형 안의 목표는 그 앞에서 똑바로 들어가고, 안에서 나갈 땐 앞으로
    (float x, float y)? Detour(float px, float py, float tx, float ty)
    {
        for (int i = 0; i < PropCount(bought); i++)
        {
            var b = Box(i);
            bool pin = In(b, px, py), tin = In(b, tx, ty);
            if (pin && tin) continue;
            if (pin) return (px, b.y1);
            if (tin)
            {
                if (Math.Abs(px - tx) < .01f && py >= b.y1) continue;   // 앞에서 들어가는 중
                ty = b.y1;
                if (!Cross(b, px, py, tx, ty)) return (tx, ty);
            }
            if (Cross(b, px, py, tx, ty)) return Around(b, px, py, tx, ty);
        }
        return null;
    }

    // 앉은 주민 · 자리로 들어가고 나오는 주민은 구조물 바닥 + 1로 겹침 순서 (구조물 앞에 그림)
    public float SortY(Npc n)
    {
        if (n.SitT >= 0) return Props[n.Seat / 2].y + 1;
        for (int i = 0; i < PropCount(bought); i++) if (In(Box(i), n.X, n.Y)) return Props[i].y + 1;
        return n.Y;
    }
    public float ScaleOf(Npc n) => Scale(n.SitT >= 0 ? Props[n.Seat / 2].y : n.Y);

    float R(float a, float b) => a + (float)Rnd() * (b - a);
    T Pick<T>(T[] a) => a[Math.Min(a.Length - 1, (int)Math.Floor(Rnd() * a.Length))];

    public Npc Add(string animal, float x, float y, int dir)
    {
        var n = new Npc { Animal = animal, X = x, Y = y, Dir = dir };
        Npcs.Add(n);
        return n;
    }

    public void Go(Npc n, float x, float y, Action then = null) => n.Path.Add((x, y, -1, then));
    public void Wait(Npc n, float s, Action then = null) => n.Path.Add((0, 0, s, then));
    public void Poke(Npc n) { n.Emo = "heart"; n.EmoT = 0; }
    void Show(Npc n, string kind) { n.Emo = kind; n.EmoT = 0; }

    public void WalkOff(Npc n, int side = 0)
    {
        if (side == 0) side = n.X < 195 ? -1 : 1;
        Go(n, side < 0 ? -40 : 430, n.Y, () => Npcs.Remove(n));
    }

    public void JoinQueue(Npc n)
    {
        n.Slot = Queue().Count;
        Show(n, "heart");
        Wait(n, 1.1f, () => Go(n, Qx + n.Slot * Gap, Qy, () => n.Dir = -1));
    }

    // 인도를 지나가는 주민. 가게 앞에서 TownBuyChance만큼 냄새를 맡고 줄을 섬 (줄이 꽉 차면 그냥 감)
    public Npc SpawnPasser(bool midway)
    {
        int dir = Pick(new[] { 1, -1 });
        var a = Pick(Animals);
        var n = Add(a, midway ? R(40, 350) : dir > 0 ? -40 : 430, WalkY, dir);
        n.V = R(26, 38);
        bool buy = Rnd() < Config.TownBuyChance;
        float sx = R(Sniff[0], Sniff[1]);
        if (buy && (dir > 0 ? n.X < sx : n.X > sx)) Go(n, sx, WalkY, () => { if (Queue().Count < QueueCap(bought)) JoinQueue(n); else WalkOff(n); });
        else WalkOff(n);
        return n;
    }

    // 아래 광장 산책: 아무 데나(구조물 바닥은 피해서) 걸어가 잠깐 멈추기 2~3번 → 떠남. 분수대가 있으면 30%는 분수대 앞에서 2초 구경
    public Npc SpawnStroller()
    {
        int dir = Pick(new[] { 1, -1 });
        var a = Pick(Animals);
        var n = Add(a, dir > 0 ? -40 : 430, R(Plaza[2], Plaza[3]), dir);
        n.V = R(20, 30);
        int hops = 2 + (int)Math.Floor(Rnd() * 2);
        void Next()
        {
            if (hops-- <= 0) { WalkOff(n); return; }
            void Rest() { if (Rnd() < .3) Show(n, "heart"); Next(); }
            if (PropCount(bought) >= 3 && Rnd() < .3)
            {
                var f = Props[2];
                Go(n, R(f.x - 40, f.x + 40), f.y + 18, () => Wait(n, 2, Rest));
                return;
            }
            var (x, y) = FreeSpot();
            Go(n, x, y, () => Wait(n, R(1.2f, 2.6f), Rest));
        }
        Next();
        return n;
    }

    // 광장 아무 데나: 보이는 구조물 사각형(Box) 안이면 다시 고름 (10번까지)
    (float x, float y) FreeSpot()
    {
        float x = 0, y = 0;
        for (int k = 0; k < 10; k++)
        {
            x = R(Plaza[0], Plaza[1]);
            y = R(Plaza[2], Plaza[3]);
            if (!Enumerable.Range(0, PropCount(bought)).Any(i => In(Box(i), x, y))) break;
        }
        return (x, y);
    }

    // 받은 주민: TownSitChance만큼 보이는 구조물의 가장 가까운 빈자리로 가서 앉음. 빈자리가 없으면 false (바로 떠남)
    public bool TrySit(Npc n)
    {
        if (Rnd() >= Config.TownSitChance) return false;
        int best = -1;
        float bd = float.MaxValue;
        for (int i = 0; i < PropCount(bought) * 2; i++)
        {
            if (Seats[i] != null) continue;
            var (x, y) = SeatPos(i);
            float d = (x - n.X) * (x - n.X) + (y - n.Y) * (y - n.Y);
            if (d < bd) { bd = d; best = i; }
        }
        if (best < 0) return false;
        Seats[best] = n;
        n.Seat = best;
        var (sx, sy) = SeatPos(best);
        Go(n, sx, sy, () => Sit(n));
        return true;
    }

    // 앉아서 TownSitMin ~ Max초 먹음 (30% 하트). 같은 구조물에 둘이면 서로 보며 하트. 다 먹으면 가까운 화면 끝으로
    void Sit(Npc n)
    {
        n.SitT = 0;
        var mate = Seats[n.Seat ^ 1];
        if (mate != null && mate.SitT >= 0)
        {
            var left = n.Seat % 2 == 0 ? n : mate;
            left.Dir = 1;
            (left == n ? mate : n).Dir = -1;
            Show(n, "heart");
            Show(mate, "heart");
        }
        else if (Rnd() < .3) Show(n, "heart");
        Wait(n, R(Config.TownSitMin, Config.TownSitMax), () =>
        {
            Seats[n.Seat] = null;
            n.Seat = -1;
            n.SitT = -1;
            n.Eat = false;
            WalkOff(n);
        });
    }

    string Rest(Npc n) => n.SitT >= 0 ? ((int)Math.Floor(n.SitT / 1.5f) % 2 == 0 ? "sit_eat" : "sit_happy") : n.Eat ? "eat" : "stand";   // 앉아서는 1.5초마다 번갈아

    // 맨 앞 손님이 붕어빵을 받아 먹으며 떠나고, 뒤가 한 칸씩 당김. 진열장에 붕어빵이 있으면 하나 팔림 (없으면 연출만)
    public void ServeFront()
    {
        var q = Queue();
        var f = q.FirstOrDefault();
        if (f == null || f.Busy || f.X != Qx) return;
        Baking = 1.1f;
        if (P?.SellCase() is (string k, int price)) Sold?.Invoke(k, price);
        f.Emo = null;
        f.Slot = -1;
        f.Eat = true;
        f.Dir = -1;
        Wait(f, 1.1f, () => { Show(f, "heart"); if (!TrySit(f)) WalkOff(f, -1); });   // 앉지 않으면 줄 반대쪽(왼쪽)으로 떠남
        foreach (var n in q.Skip(1))
        {
            n.Slot--;
            n.Path.Clear();
            var m = n;
            Go(m, Qx + m.Slot * Gap, Qy, () => m.Dir = -1);
        }
    }

    // 처음 볼 때 비어 보이지 않게: 줄 2명 + 지나가는 1명 + 산책 1명
    public void Start(int bought)
    {
        Started = true;
        this.bought = bought;
        for (int i = 0; i < Math.Min(2, QueueCap(bought)); i++) Add(Pick(Animals), Qx + i * Gap, Qy, -1).Slot = i;
        SpawnPasser(true);
        SpawnStroller();
    }

    public void Tick(float dt, int bought)
    {
        dt = Math.Min(0.1f, dt);   // 굽기 화면에서 돌아온 첫 프레임에 순간이동하지 않게
        this.bought = bought;
        if (!Started) Start(bought);
        Baking = Math.Max(0, Baking - dt);
        foreach (var n in Npcs)
        {
            n.EmoT += dt;
            if (n.SitT >= 0) n.SitT += dt;
            if (n.Emo == "heart" && n.EmoT >= 1.4f) n.Emo = null;
        }
        if ((SpawnIn -= dt) <= 0)
        {
            SpawnIn = R(Config.TownSpawnMin, Config.TownSpawnMax);
            if (Npcs.Count < Config.TownMax) { if (Rnd() < Config.TownPasserChance) SpawnPasser(false); else SpawnStroller(); }
        }
        if ((ServeIn -= dt) <= 0)
        {
            ServeIn = R(Config.TownServeMin, Config.TownServeMax) / (P?.BoostSpeed ?? 1);   // 광고 보상이면 줄도 빨리 (진열장도 빨리 팔림)
            ServeFront();
        }
        var q0 = Queue().FirstOrDefault();
        if (q0 != null && !q0.Busy && q0.X == Qx && q0.Emo != "want") Show(q0, "want");   // 맨 앞: 주문 중

        foreach (var n in Npcs.ToList())
        {
            if (!n.Busy) { n.Pose = Rest(n); continue; }
            var s = n.Path[0];
            if (s.wait >= 0)
            {
                n.Pose = Rest(n);
                s.wait -= dt;
                n.Path[0] = s;
                if (s.wait <= 0) { n.Path.RemoveAt(0); s.then?.Invoke(); }
                continue;
            }
            if (Detour(n.X, n.Y, s.x, s.y) is (float, float) w) n.Path.Insert(0, s = (w.x, w.y, -1, null));   // 구조물을 돌아감
            float dx = s.x - n.X, dy = s.y - n.Y, d = (float)Math.Sqrt(dx * dx + dy * dy);
            if (d <= n.V * dt) { n.X = s.x; n.Y = s.y; n.Path.RemoveAt(0); s.then?.Invoke(); }
            else { n.X += dx / d * n.V * dt; n.Y += dy / d * n.V * dt; if (Math.Abs(dx) > 1) n.Dir = Math.Sign(dx); }
            n.Step += dt;
            n.Pose = n.Eat ? "eat" : (int)Math.Floor(n.Step / 0.18f) % 2 == 1 ? "walk2" : "walk1";
        }
    }
}
