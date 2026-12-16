using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

// 첫 튜토리얼 (docs/dev/2026-12-13-tutorial.md 4절): 단계 표 · 튜토리얼 날 규칙 · 저장
public class TutorialTests
{
    static int A => Day.Front[0];   // 틀의 앞 3칸 (골목 7칸: 3 · 2 · 4)
    static int B => Day.Front[1];
    static int C => Day.Front[2];

    // ── 여우 목소리 (docs/dev/2026-12-15-tutorial-voice.md 2절) ──

    [Test]
    public void Voice_EveryLineHasKey_SameLineSameKey()
    {
        foreach (var st in Tutorial.Steps)
            Assert.That(st.Voice == null, Is.EqualTo(st.Line == null), st.Id + ": 대사가 있으면 목소리 키도 있어야 함");
        foreach (var g in Tutorial.Steps.Where(x => x.Line != null).GroupBy(x => x.Line))
            Assert.That(g.Select(x => x.Voice).Distinct().Count(), Is.EqualTo(1), g.Key);
        Assert.That(Tutorial.Steps.First(x => x.Id == "3b").Voice, Is.EqualTo("tut_3"));   // 같은 대사를 쓰는 단계는 같은 키
        Assert.That(Tutorial.Steps.First(x => x.Id == "10d").Voice, Is.EqualTo("tut_10d"));
    }

    [Test]
    public void Voice_All25Keys_HaveFiles()
    {
        var keys = Tutorial.Steps.Select(x => x.Voice).Where(v => v != null).Distinct().ToList();
        Assert.That(keys, Has.Count.EqualTo(25));
        Assert.That(keys, Is.SupersetOf(new[] { "tut_9d", "tut_10a", "tut_10t" }));   // docs/dev/2026-12-16-tutorial-tray.md 2절
        var dir = new System.IO.DirectoryInfo(TestContext.CurrentContext.TestDirectory);
        while (dir != null && !System.IO.Directory.Exists(System.IO.Path.Combine(dir.FullName, "unity", "Assets"))) dir = dir.Parent;
        Assert.That(dir, Is.Not.Null, "저장소 맨 위를 못 찾음");
        foreach (var k in keys)
            Assert.That(System.IO.File.Exists(System.IO.Path.Combine(dir.FullName, "unity", "Assets", "Resources", "audio", "voice", k + ".mp3")), k);
    }

    static (SaveData s, Progress p, Tutorial t) Fresh()
    {
        var s = SaveData.New();
        return (s, new Progress(s), new Tutorial(s));
    }

    // 화면이 하는 일을 흉내: Day에 행동 → 튜토리얼에 알림 (MoldWheel.Tap · BakeScreen 고르기 · Drag.Drop과 같은 알림)
    class Play
    {
        public Day D;
        public Tutorial T;
        public bool Pick(string kind, string id) => D.Choose(kind, id) && T.On(Tutorial.PickEv(kind, id));
        public bool Tap(int i) => T.On(Tutorial.TapEv(D.Tap(i), i));
        public bool Move(From f, int i, To to, int j)
        {
            var src = new Src { From = f, I = i };
            var tg = new Target { To = to, I = j };
            var its = D.Lift(src);
            if (!D.CanDrop(tg, src, its)) { D.Unlift(src, its); return false; }
            D.Put(tg, src, its);
            return T.On(Tutorial.DropEv(tg));
        }
        public void Run(float s) { for (float x = 0; x < s; x += .1f) D.Advance(.1f); }
        public void Until(string id, float max = 60)
        {
            for (float x = 0; x < max && T.Step?.Id != id; x += .1f) D.Advance(.1f);
            Assert.That(T.Step?.Id, Is.EqualTo(id));
        }
    }

    static Play Enter(Tutorial t, Progress p)
    {
        Assert.That(t.On("enter"));
        return new Play { D = new Day(p, t), T = t };
    }

    // ① ~ ⑥ (첫 붕어빵을 손님①에게 건넴)까지
    static void FirstBung(Play g)
    {
        g.Until("2a");
        Assert.That(g.Pick("batter", "flour"));
        Assert.That(g.Tap(A));
        Assert.That(g.Pick("fill", "redbean"));
        Assert.That(g.Tap(A));
        Assert.That(g.Pick("glove", null));
        Assert.That(g.Tap(A));
        Assert.That(g.T.Step.Id, Is.EqualTo("4c"));
        g.Until("5a");
        Assert.That(g.Tap(A));
        g.Until("6");
    }

    [Test]
    public void FullRun_GoesTo10ThenTo99()
    {
        var (s, p, t) = Fresh();
        s.money = 50;   // 튜토리얼 날을 시작하면 200으로
        Assert.That(t.Step.Id, Is.EqualTo("1"));
        var g = Enter(t, p);
        Assert.That(s.money, Is.EqualTo(200));
        FirstBung(g);
        Assert.That(g.Move(From.Slot, A, To.Cust, 0));

        // ⑦ 2개 주문 → 3칸 굽기 → 봉투에 2개 → 봉투째
        g.Until("7a");
        Assert.That(g.D.Cust[1].Animal, Is.EqualTo("bear"));
        Assert.That(g.D.Cust[1].Order.Single().N, Is.EqualTo(2));
        Assert.That(g.Pick("batter", "flour"));
        foreach (var k in new[] { A, B, C }) Assert.That(g.Tap(k), "부음 " + k);
        Assert.That(g.Pick("fill", "redbean"));
        foreach (var k in new[] { A, B, C }) Assert.That(g.Tap(k), "팥 " + k);
        Assert.That(g.Pick("glove", null));
        foreach (var k in new[] { A, B, C }) Assert.That(g.Tap(k), "덮음 " + k);
        foreach (var k in new[] { A, B, C })
        {
            g.Until("7e" + k);
            Assert.That(g.Tap(k), "뒤집음 " + k);
        }
        g.Until("7f" + A);
        Assert.That(g.Move(From.Slot, A, To.Bag, 0));
        Assert.That(g.Move(From.Slot, B, To.Bag, 0));
        Assert.That(g.Move(From.Bag, 0, To.Cust, 1));

        // ⑧ 남은 1개 진열 → ⑨ 하트 손님에게 진열대에서
        Assert.That(t.Step.Id, Is.EqualTo("8a"));
        Assert.That(g.Move(From.Slot, C, To.Lane, 0));
        g.Until("9b");
        Assert.That(g.D.Cust[2].Heart);
        Assert.That(g.Move(From.Lane, 0, To.Cust, 2));

        // ⑨ 뒤: 같은 3칸에 3개 더 → 진열 줄 0 → 시계가 빠르게 0 → 마감 (docs/dev/2026-12-16-tutorial-tray.md)
        Assert.That(t.Step.Id, Is.EqualTo("9d"));
        g.Run(3);
        Assert.That(g.D.Cust.All(c => c == null), "손님③이 떠남");
        Assert.That(g.D.Closed, Is.False, "손님이 다 떠나도 바로 마감하지 않음");
        Assert.That(g.D.TimeLeft, Is.EqualTo(1));
        int before = s.money;
        Assert.That(g.Pick("batter", "flour"));
        foreach (var k in new[] { A, B, C }) Assert.That(g.Tap(k), "부음 " + k);
        Assert.That(g.Pick("fill", "redbean"));
        foreach (var k in new[] { A, B, C }) Assert.That(g.Tap(k), "팥 " + k);
        Assert.That(g.Pick("glove", null));
        foreach (var k in new[] { A, B, C }) Assert.That(g.Tap(k), "덮음 " + k);
        foreach (var k in new[] { A, B, C })
        {
            g.Until("9h" + k);
            Assert.That(g.Tap(k), "뒤집음 " + k);
        }
        g.Until("9i" + A);
        Assert.That(s.money, Is.EqualTo(before - 3 * 35), "재료비 35 × 3");
        foreach (var k in new[] { A, B, C }) Assert.That(g.Move(From.Slot, k, To.Lane, 0), "진열 " + k);
        Assert.That(t.Step.Id, Is.EqualTo("9j"));
        Assert.That(g.D.Closed, Is.False);
        g.Run(.75f);
        Assert.That(g.D.TimeLeft, Is.InRange(.3f, .7f), "1.5초 동안 0까지");
        Assert.That(g.D.Closed, Is.False);
        g.Run(1);
        Assert.That(g.D.TimeLeft, Is.Zero);
        Assert.That(g.D.Closed);
        Assert.That(g.D.Finish());
        Assert.That(g.D.ToCase, Is.EqualTo(3), "남은 3개는 노점 쟁반으로");
        Assert.That(g.D.WasteN, Is.Zero);
        Assert.That(t.On("close"));
        Assert.That(s.tutorial, Is.EqualTo(Tutorial.DayDone));
        Assert.That(s.money, Is.GreaterThanOrEqualTo(Config.Upgrades[0].Cost), "U01을 살 수 있음");

        // ⑩ 영수증('쟁반으로 3개' · [메인]) → 메인 쟁반 (첫 판매) → 강화하기 → 화살표 → 강화 팝업
        Assert.That(t.Step.Id, Is.EqualTo("10a"));
        Assert.That(t.Step.Screen, Is.EqualTo("receipt"));
        Assert.That(t.Step.Holes, Is.EqualTo(new[] { "rcTray", "home" }));
        Assert.That(t.On("home"));
        Assert.That(t.Step.Id, Is.EqualTo("10t"));
        Assert.That(t.Step.Holes, Is.EqualTo(new[] { "tray" }));
        Assert.That(s.Here.@case, Has.Count.EqualTo(3));
        Assert.That(p.SellCase(), Is.Not.Null);
        Assert.That(t.On("caseSold"));
        Assert.That(t.Step.Id, Is.EqualTo("10b"));
        Assert.That(p.Buy(p.NextUpgrade()));
        Assert.That(t.On("bought"));
        Assert.That(t.On("fx"));
        Assert.That(t.Step.Id, Is.EqualTo("10c"));
        Assert.That(t.On("upopen"));
        Assert.That(t.Active, "강화 팝업을 열어도 아직 튜토리얼 중");
        Assert.That(s.tutorial, Is.Not.EqualTo(Tutorial.Done));

        // 강화 팝업을 닫으면 ⑩ 마무리 말 (나타날 때 99 저장) → 누르거나 4초 → 끝
        Assert.That(t.On("upclose"));
        Assert.That(t.Step.Id, Is.EqualTo("10d"));
        Assert.That(t.Step.Kind, Is.EqualTo(Guide.Finale));
        Assert.That(s.tutorial, Is.EqualTo(Tutorial.Done));
        Assert.That(t.On("end"));
        Assert.That(t.Active, Is.False);
        Assert.That(s.tutorial, Is.EqualTo(Tutorial.Done));
    }

    [Test]
    public void UpgradePopup_NoGuideInside_ClosingShowsFinale()
    {
        var s = SaveData.New();
        s.tutorial = Tutorial.DayDone;
        s.bought.Add(Config.Upgrades[0].Id);
        var t = new Tutorial(s);
        Assert.That(t.Locks, "⑩ 화살표까지는 지도 · 이사를 막음");
        Assert.That(t.On("upopen"));
        Assert.That(t.Step.Holes, Is.Empty, "강화 팝업 안에서는 구멍 없음");
        Assert.That(t.Step.Line, Is.Null);
        Assert.That(t.Step.Screen, Is.Null, "어느 화면과도 안 맞음 (안 보이고 안 막음)");
        Assert.That(t.On("end"), Is.False, "팝업을 닫기 전엔 끝나지 않음");
        Assert.That(t.On("upclose"));
        Assert.That(t.Step.Screen, Is.EqualTo("main"));
        Assert.That(t.Step.Hand, Is.Null, "손가락 없음");
        Assert.That(t.Step.Holes, Is.Empty);
        Assert.That(t.Step.Line, Is.EqualTo("이제 본격적으로 붕어빵을 팔아\n성공해 보세요!"));
        Assert.That(t.Step.Y, Is.EqualTo(560));
        Assert.That(t.Locks, Is.False, "마무리 말은 누름을 안 막음");
        Assert.That(new Tutorial(s).Active, Is.False, "마무리 말이 뜬 뒤 끄면 다시 안 나옴");
    }

    [Test]
    public void WrongActions_DoNotAdvance()
    {
        var (s, p, t) = Fresh();
        Assert.That(t.On("pick:batter:flour"), Is.False);   // ① 굽기 화면부터
        var g = Enter(t, p);
        g.Until("2a");
        Assert.That(g.Pick("glove", null), Is.False);       // 장갑을 먼저 고름
        Assert.That(t.Step.Id, Is.EqualTo("2a"));
        Assert.That(g.Pick("batter", "flour"));
        Assert.That(g.Tap(B), Is.False);                     // 구멍 밖 칸
        Assert.That(t.Step.Id, Is.EqualTo("2b"));
        Assert.That(g.Tap(A));
        Assert.That(g.Pick("glove", null), Is.False);        // 팥보다 장갑 먼저
        Assert.That(t.On("enter"), Is.False);
        Assert.That(t.Step.Id, Is.EqualTo("3a"));
    }

    [Test]
    public void TutDay_NoRandomCustomers_ClockStops()
    {
        var (s, p, t) = Fresh();
        var d = Enter(t, p).D;
        for (int k = 0; k < 2000; k++) d.Advance(.1f);   // 200초 > dayLength
        Assert.That(d.T, Is.GreaterThan(Config.DayLength));
        Assert.That(d.TimeUp, Is.False);
        Assert.That(d.TimeLeft, Is.EqualTo(1));
        Assert.That(d.Closed, Is.False);
        Assert.That(d.Cust[0].Animal, Is.EqualTo("rabbit"));
        Assert.That(d.Cust[0].Order.Single().Menu, Is.EqualTo(Config.StarterMenu));
        Assert.That(d.Cust[0].Order.Single().N, Is.EqualTo(1));
        Assert.That(d.Cust[1], Is.Null);
        Assert.That(d.Cust[2], Is.Null);
    }

    [Test]
    public void TutDay_FirstCustomerAfterDelay()
    {
        var (s, p, t) = Fresh();
        var d = Enter(t, p).D;
        while (d.T < Config.FirstCustomerDelay - .06f) d.Advance(.05f);   // Advance는 한 번에 0.1초까지
        Assert.That(d.Cust[0], Is.Null);
        Assert.That(t.Step.Id, Is.EqualTo("2"));
        d.Advance(.1f);
        Assert.That(t.Step.Id, Is.EqualTo("2a"));
        Assert.That(d.Cust[0], Is.Not.Null);
        Assert.That(d.Cust[0].Heart, Is.False);
    }

    [Test]
    public void TutDay_ThreeScriptedCustomers_NoCloseUntilCloseStep()
    {
        var (s, p, t) = Fresh();
        var d = new Day(p, t);
        Item Bung() => new Item { Batter = "flour", Fill = new List<string> { "redbean" }, Made = d.T };
        void Run(float sec) { for (float x = 0; x < sec; x += .1f) d.Advance(.1f); }

        Run(1);
        d.Sell(0, new List<Item> { Bung() });
        Run(1.2f);
        Assert.That(d.Cust[0], Is.Null);
        Assert.That(d.Cust[1].Animal, Is.EqualTo("bear"));
        d.Sell(1, new List<Item> { Bung(), Bung() });
        Run(5);
        Assert.That(d.Cust[2], Is.Null, "③은 진열한 뒤에");
        Assert.That(d.Closed, Is.False);
        d.Shelf[0].Add(Bung());
        Run(1.4f);
        Assert.That(d.Cust[2], Is.Null);
        Run(.2f);
        Assert.That(d.Cust[2].Animal, Is.EqualTo("cat"));
        Assert.That(d.Cust[2].Heart);
        d.Sell(2, d.Lift(new Src { From = From.Lane, I = 0 }));
        Run(5);
        Assert.That(d.Cust.All(c => c == null));
        Assert.That(d.Closed, Is.False, "마감은 9j(close)에서만");
        Assert.That(d.TimeLeft, Is.EqualTo(1));
        Assert.That(s.Here.missionN, Is.EqualTo(4), "골목 첫 미션 '팥 8개'에 튜토리얼 날 4개가 들어감");
        Assert.That(new Day(p, new Tutorial(s)).P.Save.Here.missionN, Is.Zero, "튜토리얼 날을 다시 하면 처음부터 (돈처럼)");
    }

    [Test]
    public void TutDay_DropOnlyWhereStepSays()
    {
        var (s, p, t) = Fresh();
        var g = Enter(t, p);
        FirstBung(g);
        var src = new Src { From = From.Slot, I = A };
        var its = g.D.Lift(src);
        Assert.That(g.D.CanDrop(new Target { To = To.Trash }, src, its), Is.False, "버리기 없음");
        Assert.That(g.D.CanDrop(new Target { To = To.Bag, I = 0 }, src, its), Is.False);
        Assert.That(g.D.CanDrop(new Target { To = To.Lane, I = 0 }, src, its), Is.False);
        Assert.That(g.D.CanDrop(new Target { To = To.Cust, I = 0 }, src, its));
    }

    [Test]
    public void NormalDay_Unchanged()
    {
        var (s, p, t) = Fresh();
        s.money = 50;
        var d = new Day(p);
        Assert.That(s.money, Is.EqualTo(50));
        Assert.That(d.CanDrop(new Target { To = To.Trash }, new Src { From = From.Lane }, new List<Item> { new Item { Batter = "flour", Fill = new List<string>() } }));
        d.T = Config.DayLength;
        Assert.That(d.TimeUp);
    }

    [Test]
    public void KilledMidDay_StartsAgainFrom1_With200()
    {
        var (s, p, t) = Fresh();
        var g = Enter(t, p);
        g.Until("2a");
        g.Pick("batter", "flour");
        g.Tap(A);
        Assert.That(s.money, Is.LessThan(200));
        Assert.That(s.tutorial, Is.EqualTo(0), "영업 중엔 저장하지 않음");
        var again = new Tutorial(s);
        Assert.That(again.Step.Id, Is.EqualTo("1"));
        Assert.That(again.On("enter"));
        new Day(p, again);
        Assert.That(s.money, Is.EqualTo(200));
    }

    [Test]
    public void AfterReceipt_StartsAt10_EndedStaysOff()
    {
        var s = SaveData.New();
        s.tutorial = Tutorial.DayDone;
        Assert.That(new Tutorial(s).Step.Id, Is.EqualTo("10b"));
        s.bought.Add(Config.Upgrades[0].Id);   // U01을 사고 강화 팝업을 열기 전에 끔
        Assert.That(new Tutorial(s).Step.Id, Is.EqualTo("10c"));
        s.tutorial = Tutorial.Done;
        Assert.That(new Tutorial(s).Active, Is.False);
        Assert.That(new Tutorial(s).Step, Is.Null);
        Assert.That(new Tutorial(s).On("enter"), Is.False);
    }

    [Test]
    public void Sanitize_OldSaveWithBought_Skips()
    {
        var old = SaveData.New();
        old.bought.Add("p_redbean1");
        old.Sanitize();
        Assert.That(old.tutorial, Is.EqualTo(Tutorial.Done));
        var fresh = SaveData.New();
        fresh.Sanitize();
        Assert.That(fresh.tutorial, Is.EqualTo(0));
        var mid = SaveData.New();
        mid.tutorial = Tutorial.DayDone;
        mid.bought.Add("p_redbean1");
        mid.Sanitize();
        Assert.That(mid.tutorial, Is.EqualTo(Tutorial.DayDone));
    }

    [Test]
    public void Steps_AreWellFormed()
    {
        var ids = Tutorial.Steps.Select(x => x.Id).ToList();
        Assert.That(ids, Is.Unique);
        foreach (var x in Tutorial.Steps)
        {
            Assert.That(new[] { "main", "bake", "receipt", null }, Does.Contain(x.Screen), x.Id);   // null = 강화 팝업 안 (안내 없음)
            Assert.That(x.Next, Is.Not.Empty, x.Id);
            if (x.Kind != Guide.Wait && x.Kind != Guide.Finale) Assert.That(x.Holes, Is.Not.Empty, x.Id);
            if (x.Line != null) Assert.That(x.Line.Split('\n').Length, Is.LessThanOrEqualTo(2), x.Id);
        }
        // 순서: 9b → 9d … 9i → 9j(close) → 10a → 10t(caseSold) → 10b
        Assert.That(ids.IndexOf("9d"), Is.EqualTo(ids.IndexOf("9b") + 1));
        Assert.That(ids.GetRange(ids.IndexOf("9j"), 4), Is.EqualTo(new[] { "9j", "10a", "10t", "10b" }));
        Assert.That(Tutorial.Steps.Where(x => x.Next == "close").Select(x => x.Id), Is.EqualTo(new[] { "9j" }));
        Assert.That(Tutorial.Steps.First(x => x.Id == "10t").Next, Is.EqualTo("caseSold"));
        Assert.That(ids, Has.No.Member("9c"));
    }
}
