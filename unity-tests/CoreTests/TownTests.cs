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
        t.ServeIn = 0.05f;
        t.Tick(0.1f, 0);
        var f = q[0];
        Assert.That(f.Eat);
        Assert.That(f.Slot, Is.EqualTo(-1));
        Assert.That(f.Emo, Is.Null);
        Assert.That(f.Pose, Is.EqualTo("eat"));
        Assert.That(t.Baking, Is.EqualTo(1.1f).Within(1e-3));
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
}
