using System.Linq;
using NUnit.Framework;

public class TownTests
{
    [TearDown]
    public void Reset() => Config.Reset();

    // 저절로 새 주민이 나오거나 맨 앞이 받는 일 없이 움직임만
    static Town Still(double rnd = 0.5) => new Town { Started = true, SpawnIn = 999, ServeIn = 999, Rnd = () => rnd };

    static void Run(Town t, float seconds, int bought = 0)
    {
        for (int i = 0; i < (int)System.Math.Round(seconds / 0.1f); i++) t.Tick(0.1f, bought);
    }

    static Npc[] Line(Town t, int n)
    {
        return Enumerable.Range(0, n).Select(i =>
        {
            var p = t.Add("cat", Town.Qx + i * Town.Gap, Town.Qy, -1);
            p.Slot = i;
            return p;
        }).ToArray();
    }

    [Test]
    public void QueueCap_GrowsWithUpgrades()
    {
        Assert.That(Town.QueueCap(0), Is.EqualTo(3));
        Assert.That(Town.QueueCap(7), Is.EqualTo(3));
        Assert.That(Town.QueueCap(8), Is.EqualTo(4));
        Assert.That(Town.QueueCap(30), Is.EqualTo(4));
    }

    [Test]
    public void Start_TwoInQueuePlusPasserAndStroller()
    {
        var t = new Town { Rnd = () => 0.5 };
        t.Tick(0.016f, 0);
        Assert.That(t.Started);
        var q = t.Queue();
        Assert.That(q.Count, Is.EqualTo(2));
        Assert.That(q.Select(n => (n.X, n.Y, n.Dir)), Is.EqualTo(new[] { (200f, 396f, -1), (254f, 396f, -1) }));
        Assert.That(t.Npcs.Count, Is.EqualTo(4));
        Assert.That(t.Npcs.Count(n => n.Slot < 0 && n.Y == Town.WalkY), Is.EqualTo(1));
        Assert.That(t.Npcs.Count(n => n.Slot < 0 && n.Y >= 480 && n.Y <= 650), Is.EqualTo(1));
    }

    [Test]
    public void Walk_MovesAtSpeedAndAlternatesPose()
    {
        var t = Still();
        var n = t.Add("cat", 0, Town.WalkY, 1);
        n.V = 30;
        t.Go(n, 100, Town.WalkY);
        Run(t, 0.2f);
        Assert.That(n.X, Is.EqualTo(6).Within(1e-3));
        Assert.That(n.Pose, Is.EqualTo("walk2"));
        Run(t, 0.3f);
        Assert.That(n.X, Is.EqualTo(15).Within(1e-3));
        Assert.That(n.Pose, Is.EqualTo("walk1"));
    }

    [Test]
    public void Tick_CapsDtAt01()
    {
        var t = Still();
        var n = t.Add("cat", 0, Town.WalkY, 1);
        n.V = 30;
        t.Go(n, 100, Town.WalkY);
        t.Tick(1f, 0);
        Assert.That(n.X, Is.EqualTo(3).Within(1e-3));
    }

    [Test]
    public void Arrive_SnapsAndRunsThen()
    {
        var t = Still();
        var n = t.Add("cat", 98, Town.WalkY, 1);
        bool hit = false;
        t.Go(n, 100, Town.WalkY, () => hit = true);
        t.Tick(0.1f, 0);
        Assert.That(n.X, Is.EqualTo(100));
        Assert.That(hit);
        t.Tick(0.1f, 0);
        Assert.That(n.Pose, Is.EqualTo("stand"));
    }

    [Test]
    public void Serve_FrontEatsAndQueueShiftsUp()
    {
        var t = Still();
        var q = Line(t, 3);
        Assert.That(t.FrontReady);
        t.ServeIn = 0.05f;
        t.Tick(0.1f, 0);
        var f = q[0];
        Assert.That(f.Eat);
        Assert.That(f.Slot, Is.EqualTo(-1));
        Assert.That(f.Emo, Is.Null);
        Assert.That(f.Pose, Is.EqualTo("eat"));
        Assert.That(t.FrontReady, Is.False);   // 다음 주민은 한 칸 걸어오는 중 → 여우는 기다렸다 굽기
        Assert.That(q[1].Slot, Is.EqualTo(0));
        Assert.That(q[2].Slot, Is.EqualTo(1));

        Run(t, 1.5f);
        Assert.That(f.Emo, Is.EqualTo("heart"));
        Run(t, 1.5f);
        Assert.That((q[1].X, q[1].Dir), Is.EqualTo((200f, -1)));
        Assert.That((q[2].X, q[2].Dir), Is.EqualTo((254f, -1)));
        Run(t, 10f);
        Assert.That(t.Npcs, Does.Not.Contain(f));
    }

    [Test]
    public void Passer_JoinsWhenRoom_WalksOffWhenFull()
    {
        var t = Still(0);
        Line(t, 2);
        var n = t.SpawnPasser(false);
        Assert.That((n.Animal, n.X, n.Dir, n.V), Is.EqualTo(("bear", -40f, 1, 26f)));
        Run(t, 7f);
        Assert.That(n.Slot, Is.EqualTo(2));
        Run(t, 10f);
        Assert.That((n.X, n.Y, n.Dir), Is.EqualTo((308f, 396f, -1)));

        var full = Still(0);
        Line(full, 3);
        var m = full.SpawnPasser(false);
        Run(full, 7f);
        Assert.That(m.Slot, Is.EqualTo(-1));
        Assert.That(full.Queue().Count, Is.EqualTo(3));
        float x = m.X;
        full.Tick(0.1f, 0);
        Assert.That(m.X, Is.LessThan(x));
    }

    [Test]
    public void Spawn_RespectsTownMax()
    {
        var t = Still();
        for (int i = 0; i < 7; i++) t.Add("bear", 40 + i * 40, 500, 1);
        t.SpawnIn = 0.01f;
        t.Tick(0.05f, 0);
        Assert.That(t.Npcs.Count, Is.EqualTo(7));
        Assert.That(t.SpawnIn, Is.InRange(2.5f, 4.5f));
    }

    [Test]
    public void Want_FrontArrivedShowsOrder()
    {
        var t = Still();
        var q = Line(t, 2);
        q[0].Emo = "heart";
        q[1].Emo = "heart";
        t.Tick(0.1f, 0);
        Assert.That(q[0].Emo, Is.EqualTo("want"));
        Assert.That(q[1].Emo, Is.EqualTo("heart"));
        Run(t, 1.4f);
        Assert.That(q[1].Emo, Is.Null);
        Assert.That(q[0].Emo, Is.EqualTo("want"));
    }

    [Test]
    public void PropCount_OnePerFiveUpgrades_UpToThree() =>
        Assert.That(new[] { 0, 4, 5, 10, 15, 17 }.Select(Town.PropCount), Is.EqualTo(new[] { 0, 0, 1, 2, 3, 3 }));

    [Test]
    public void SeatPos_PropFloorPlusOffsetTimesScale()
    {
        var s = Town.Scale(648);   // 벤치 바닥
        Assert.That(Town.SeatPos(0).x, Is.EqualTo(82 - 23 * s).Within(1e-3));
        Assert.That(Town.SeatPos(1).y, Is.EqualTo(648 - 23 * s).Within(1e-3));
        Assert.That(Town.SeatPos(5).x, Is.EqualTo(205 + 23 * Town.Scale(588)).Within(1e-3));   // 분수대 오른쪽
    }

    [Test]
    public void TrySit_NearestFreeVisibleSeat_NoSharing_FullOrNoPropsFails()
    {
        Config.TownSitChance = 1;
        var t = Still();
        var a = t.Add("cat", 200, 396, -1);
        Assert.That(t.TrySit(a), Is.False);   // 강화 0: 구조물 없음
        t.Tick(0.01f, 5);                       // 벤치만
        Assert.That(t.TrySit(a), Is.True);
        Assert.That(a.Seat, Is.EqualTo(1));     // 오른쪽 자리가 더 가까움
        var b = t.Add("bear", 200, 396, -1);
        Assert.That(t.TrySit(b), Is.True);
        Assert.That(b.Seat, Is.EqualTo(0));
        Assert.That(t.TrySit(t.Add("rabbit", 200, 396, -1)), Is.False);   // 다 참
    }

    [Test]
    public void TrySit_ChanceMissWalksOn()
    {
        Config.TownSitChance = 0.5f;
        var t = Still(0.5);
        t.Tick(0.01f, 15);
        Assert.That(t.TrySit(t.Add("cat", 200, 396, -1)), Is.False);
    }

    [Test]
    public void Served_WalksToSeat_EatsAlternating_ThenLeaves()
    {
        Config.TownSitChance = 1;
        var t = Still();
        var f = Line(t, 1)[0];
        t.ServeIn = 0.05f;
        Run(t, 1.3f, 5);
        Assert.That(f.Seat, Is.EqualTo(1));
        Assert.That(t.Seats[1], Is.SameAs(f));
        Run(t, 12.5f, 5);   // 벤치를 돌아 앞에서 들어가 (약 12초) 앉음
        Assert.That((f.X, f.Y), Is.EqualTo(Town.SeatPos(1)));
        Assert.That(f.Pose, Does.StartWith("sit_"));
        Assert.That(t.SortY(f), Is.EqualTo(649));   // 벤치 바닥 + 1: 벤치 앞에 그림
        var p0 = f.Pose;
        Run(t, 1.5f, 5);
        Assert.That(f.Pose, Does.StartWith("sit_").And.Not.EqualTo(p0));
        Run(t, 8f, 5);   // 6 ~ 10초 (Rnd 0.5 → 8초) 먹고 일어남
        Assert.That(f.Seat, Is.EqualTo(-1));
        Assert.That(t.Seats[1], Is.Null);
        Assert.That(f.Pose, Does.Not.StartWith("sit_"));
        Run(t, 20f, 5);
        Assert.That(t.Npcs, Does.Not.Contain(f));
    }

    [Test]
    public void TwoOnOneProp_FaceEachOtherWithHearts()
    {
        Config.TownSitChance = 1;
        var t = Still();
        t.Tick(0.01f, 5);
        var (x1, y1) = Town.SeatPos(1);
        var a = t.Add("cat", x1, y1, -1);
        t.TrySit(a);
        t.Tick(0.1f, 5);
        Assert.That(a.Emo, Is.Null);   // 혼자 앉으면 하트 없음 (Rnd 0.5 ≥ 30%)
        var (x0, y0) = Town.SeatPos(0);
        var b = t.Add("bear", x0, y0, -1);
        t.TrySit(b);
        t.Tick(0.1f, 5);
        Assert.That((a.Emo, a.Dir), Is.EqualTo(("heart", -1)));
        Assert.That((b.Emo, b.Dir), Is.EqualTo(("heart", 1)));
    }

    // 구조물 i의 바닥 사각형(그림 아래) 안에 발이 있는지
    static bool OnProp(float x, float y, int i)
    {
        var p = Town.Props[i];
        float s = Town.Scale(p.y);
        return System.Math.Abs(x - p.x) < p.fw * s / 2 && y < p.y && y > p.y - p.fh * s;
    }

    [TestCase(-40, 640, 430, 640)]   // 벤치 가로지르기
    [TestCase(-40, 575, 430, 530)]   // 분수대 · 가로등 벤치를 비스듬히
    [TestCase(205, 520, 205, 640)]   // 분수대 뒤에서 앞으로
    public void Walk_GoesAroundProps_NotThrough(float x0, float y0, float x1, float y1)
    {
        var t = Still();
        var n = t.Add("cat", x0, y0, 1);
        t.Go(n, x1, y1);
        for (int k = 0; k < 400 && n.Busy; k++)
        {
            t.Tick(0.1f, 15);
            Assert.That(Enumerable.Range(0, 3).Any(i => OnProp(n.X, n.Y, i)), Is.False, $"({n.X}, {n.Y})");
        }
        Assert.That((n.X, n.Y), Is.EqualTo((x1, y1)));
    }

    [Test]
    public void Sit_EntersFromFront_DrawnInFront_LeavesForward()
    {
        Config.TownSitChance = 1;
        var t = Still();
        t.Tick(0.01f, 5);
        var n = t.Add("cat", 82, 600, 1);   // 벤치 뒤
        n.Eat = true;
        Assert.That(t.TrySit(n));
        var (sx, _) = Town.SeatPos(n.Seat);
        bool sat = false;
        for (int k = 0; k < 600 && t.Npcs.Contains(n); k++)
        {
            t.Tick(0.1f, 5);
            sat |= n.SitT >= 0;
            if (!OnProp(n.X, n.Y, 0)) continue;
            Assert.That(n.X, Is.EqualTo(sx).Within(1e-3), $"벤치 안에서는 자리 앞에서 똑바로만 ({n.X}, {n.Y})");
            Assert.That(t.SortY(n), Is.EqualTo(649), "벤치 앞에 그림");
        }
        Assert.That(sat);
        Assert.That(t.Npcs, Does.Not.Contain(n));
    }
}
