// 도감 (docs/dev/2026-12-15-book.md 0 · 1 · 2절): 시트 Sub:Menu 12가지 · Sub:Book · 저장 · 틀에서 처음 꺼낼 때 기록 · 보상 받기
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

public class BookTests
{
    [TearDown]
    public void Restore() { Config.Reset(); GameRes.Current = null; }

    static GameData Read(Dictionary<string, string> numbers) { Config.Reset(); return GameData.Read(numbers, Fixtures.Resources()); }
    const string AdsRow2 = "2,bannerPosition,top,배너 광고 위치,top = 화면 위쪽. [미정] 굽기 화면에도 띄울지";
    static Dictionary<string, string> WithBook(string value) =>
        Fixtures.Edit(Fixtures.Numbers(), "BaseConfig", AdsRow2, AdsRow2 + "\n,,,,\nSub:Book,,,,\nNo,Key,Value,설명,비고\n1,bookGem," + value + ",,");

    static Day Baked(Progress p, int slot, string batter, params string[] fills)
    {
        var d = new Day(p);
        d.Slots[slot] = new MoldSlot { St = "cookB", Batter = batter, Fill = fills.ToList(), P = 1, T = 3 };
        return d;
    }

    static Src Slot(int i) => new Src { From = From.Slot, I = i };

    [Test]
    public void Read_AllTwelveInSheetOrder()
    {
        var g = Read(Fixtures.Numbers());
        Assert.That(g.Errors, Is.Empty);
        g.Apply();
        Assert.That(Config.Book.Select(b => b.Id), Is.EqualTo(new[] { "redbean", "custard", "cornbean", "chocobana", "beancream", "berry", "mochi", "pizza", "beanmochi", "matcha", "berrycheese", "chocohazel" }));
        var bc = Config.Book[4];
        Assert.That((bc.Name, bc.Batter, bc.Fill), Is.EqualTo(("팥·슈크림 붕어빵", "flour", new[] { "redbean", "custard" })));
        Assert.That(Config.Menu.Count, Is.EqualTo(4));   // 지역 붕어빵은 따로
        Assert.That(Config.BookGem, Is.EqualTo(5));      // Sub:Book이 없으면 기본값
    }

    [Test]
    public void Read_BookGem()
    {
        var g = Read(WithBook("7"));
        Assert.That(g.Errors, Is.Empty);
        g.Apply();
        Assert.That(Config.BookGem, Is.EqualTo(7));
        Assert.That(Read(WithBook("-1")).Errors, Has.Some.Contains("bookGem"));
    }

    [Test]
    public void Sanitize_Lists()
    {
        var s = SaveData.New();
        s.book = null; s.bookGot = null;
        s.Sanitize();
        Assert.That((s.book, s.bookGot), Is.EqualTo((new List<string>(), new List<string>())));
        s.book = new List<string> { "redbean", "gone" };
        s.bookGot = new List<string> { "redbean", "custard" };
        s.Sanitize();
        Assert.That(s.book, Is.EqualTo(new[] { "redbean", "gone" }));   // 모르는 Key는 남김
        Assert.That(s.bookGot, Is.EqualTo(new[] { "redbean" }));        // book에 없는 Key는 뺌
    }

    [Test]
    public void Lift_FromSlot_RecordsOnce_EvenIfPutBack()
    {
        var p = new Progress(SaveData.New());
        var d = Baked(p, 2, "flour", "redbean");
        var got = new List<int>();
        d.Booked = got.Add;
        var items = d.Lift(Slot(2));
        Assert.That(p.Save.book, Is.EqualTo(new[] { "redbean" }));
        Assert.That(got, Is.EqualTo(new[] { 2 }));
        d.Unlift(Slot(2), items);
        d.Lift(Slot(2));
        Assert.That(p.Save.book, Is.EqualTo(new[] { "redbean" }));
        Assert.That(got, Is.EqualTo(new[] { 2 }));   // 같은 붕어빵은 톡 없음
    }

    [TestCase("corn", new[] { "custard" })]              // 메뉴가 아닌 조합
    [TestCase("flour", new[] { "custard", "redbean" })]  // 부재료 순서가 다름
    public void Lift_NotAMenu_NotRecorded(string batter, string[] fills)
    {
        var p = new Progress(SaveData.New());
        var d = Baked(p, 0, batter, fills);
        d.Lift(Slot(0));
        Assert.That(p.Save.book, Is.Empty);
    }

    [Test]
    public void Lift_OtherRegionMenu_Recorded()
    {
        var p = new Progress(SaveData.New());
        Baked(p, 0, "choco", "banana").Lift(Slot(0));   // 골목 메뉴가 아니어도 도감에는 있음
        Assert.That(p.Save.book, Is.EqualTo(new[] { "chocobana" }));
    }

    [Test]
    public void TutorialDay_Records()
    {
        var s = SaveData.New();
        var tut = new Tutorial(s);
        tut.On("enter");
        var d = new Day(new Progress(s), tut);
        d.Slots[0] = new MoldSlot { St = "cookB", Batter = "flour", Fill = new List<string> { "redbean" }, P = 1, T = 3 };
        d.Lift(Slot(0));
        Assert.That(s.book, Is.EqualTo(new[] { "redbean" }));
    }

    [Test]
    public void Claim_GemsPerNew_Once()
    {
        var p = new Progress(SaveData.New());
        Assert.That((p.BookCount, p.BookAll, p.BookReady), Is.EqualTo((0, 12, false)));
        p.Record("flour", new[] { "redbean" });
        p.Record("corn", new[] { "redbean" });
        p.Save.book.Add("gone");   // 시트에서 사라진 Key: 세지도 받지도 않음
        Assert.That((p.BookCount, p.BookReady, p.BookNew("redbean")), Is.EqualTo((2, true, true)));
        int gems = p.Save.gems;
        Assert.That(p.ClaimBook(), Is.EqualTo(new[] { "redbean", "cornbean" }));
        Assert.That(p.Save.gems, Is.EqualTo(gems + 10));
        Assert.That((p.BookReady, p.BookNew("redbean")), Is.EqualTo((false, false)));
        Assert.That(p.ClaimBook(), Is.Empty);
        Assert.That(p.Save.gems, Is.EqualTo(gems + 10));
    }

    [Test]
    public void Book_SharedAcrossRegions()
    {
        var p = new Progress(SaveData.New());
        p.Record("flour", new[] { "redbean" });
        p.ClaimBook();
        p.Save.region = "region02_market";
        _ = p.Save.Here;
        Assert.That((p.BookCount, p.BookReady), Is.EqualTo((1, false)));
    }
}
