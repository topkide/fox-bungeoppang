// 꾸미기 · 여우 옷 (docs/dev/2026-12-14-deco-outfit.md 0 ~ 4절): 시트 읽기 · 저장 · 판매 값 · 사기 · 입기
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

public class OutfitTests
{
    [TearDown]
    public void Restore() { Config.Reset(); GameRes.Current = null; }

    static GameData Read(Dictionary<string, string> numbers) { Config.Reset(); return GameData.Read(numbers, Fixtures.Resources()); }
    static Dictionary<string, string> Edit(string tab, string old, string @new) => Fixtures.Edit(Fixtures.Numbers(), tab, old, @new);

    static Progress With(int gems = 0, string wear = null, params string[] owned)
    {
        var s = SaveData.New();
        s.gems = gems;
        s.outfits.AddRange(owned);
        if (wear != null) s.outfit = wear;
        return new Progress(s);
    }

    // ── 시트 ──

    [Test]
    public void Read_RowsInOrder()
    {
        var g = Read(Fixtures.Numbers());
        Assert.That(g.Errors, Is.Empty);
        g.Apply();
        Assert.That(Config.Outfits.Select(o => o.Id), Is.EqualTo(new[] { "scarf", "apron", "knithat", "santahat", "snowman", "bungeomask" }));
        Assert.That(Config.Outfits.Select(o => o.PriceType), Is.EqualTo(new[] { "start", "pack", "gem", "gem", "gem", "cash" }));
        var hat = Config.Outfits[2];
        Assert.That((hat.Name, hat.Price), Is.EqualTo(("털모자", 30)));
        Assert.That(hat.Bonus, Is.EqualTo(0.08f).Within(1e-6));
        Assert.That(Config.StartOutfit, Is.EqualTo("scarf"));
        Assert.That(Config.OutfitKeepOnMove, Is.True);
    }

    [TestCase("O03,knithat,털모자,0.08,gem,30,", "O03,knithat,털모자,0.08,shop,30,", "PriceType")]
    [TestCase("O03,knithat,털모자,0.08,gem,30,", "O03,knithat,털모자,0.08,gem,-,", "Price")]
    [TestCase("O06,bungeomask,붕어빵 탈,0.15,cash,3300,", "O06,bungeomask,붕어빵 탈,0.15,cash,0,", "Price")]
    [TestCase("O03,knithat,털모자,0.08,gem,30,", "O03,knithat,털모자,-0.08,gem,30,", "Bonus")]
    [TestCase("O03,knithat,털모자,0.08,gem,30,", "O03,knithat,털모자,0.08,start,30,", "start")]
    [TestCase("O01,scarf,기본 목도리,0,start,-,", "O01,scarf,기본 목도리,0,gem,10,", "start")]
    public void Read_BadRow_Error(string old, string bad, string word)
    {
        var g = Read(Edit("Outfit", old, bad));
        Assert.That(g.Errors, Has.Some.Contains("Outfit").And.Contains(word));
    }

    [Test]
    public void OutfitStackTrue_WarningOnly()
    {
        var old = Read(Fixtures.Numbers());
        var g = Read(Edit("BaseConfig", "1,outfitStack,FALSE,", "1,outfitStack,TRUE,"));
        Assert.That(g.Errors, Is.Empty);
        Assert.That(g.Warnings, Has.Some.Contains("outfitStack"));
        g.Changes(old);
        Assert.That(g.Warnings, Has.None.Contains("지금 게임이 쓰지 않는 값"));
    }

    [Test]
    public void OutfitRowChanged_NotUnusedWarning()
    {
        var old = Read(Fixtures.Numbers());
        var g = Read(Edit("Outfit", "O03,knithat,털모자,0.08,gem,30,", "O03,knithat,털모자,0.08,gem,40,"));
        Assert.That(g.Changes(old), Does.Contain("Outfit / Outfit / knithat / Price : 30 → 40"));
        Assert.That(g.Warnings, Has.None.Contains("지금 게임이 쓰지 않는 값"));
    }

    [Test]
    public void Resources_OutfitIconFileMissing_Error()
    {
        Config.Reset();
        var g = GameData.Read(Fixtures.Numbers(), Fixtures.Resources(), f => !f.EndsWith("outfit_santahat.png"));
        Assert.That(g.Errors, Has.Some.Contains("santahat").And.Contains("art/ui/deco/outfit_santahat.png"));
    }

    // ── 저장 ──

    [Test]
    public void NewSave_StartOutfitOwnedAndWorn()
    {
        var s = SaveData.New();
        Assert.That(s.outfits, Is.EqualTo(new[] { "scarf" }));
        Assert.That(s.outfit, Is.EqualTo("scarf"));
    }

    [Test]
    public void Sanitize_FixesOutfits_KeepsUnknownKeys()
    {
        var s = SaveData.New();
        s.outfits = null; s.outfit = null;
        s.Sanitize();
        Assert.That((s.outfits, s.outfit), Is.EqualTo((new List<string> { "scarf" }, "scarf")));

        s.outfits = new List<string> { "knithat" }; s.outfit = "santahat";   // 안 가진 옷
        s.Sanitize();
        Assert.That(s.outfit, Is.EqualTo("scarf"));
        Assert.That(s.outfits, Is.EquivalentTo(new[] { "scarf", "knithat" }));

        s.outfits = new List<string> { "scarf", "oldhat" }; s.outfit = "oldhat";   // 시트에서 사라진 옷
        s.Sanitize();
        Assert.That(s.outfit, Is.EqualTo("scarf"));
        Assert.That(s.outfits, Does.Contain("oldhat"));
    }

    // ── 값 ──

    [Test]
    public void OutfitBonus_WornOutfit()
    {
        Assert.That(With().OutfitBonus, Is.EqualTo(0));
        Assert.That(With(0, "knithat", "knithat").OutfitBonus, Is.EqualTo(0.08f).Within(1e-6));
    }

    [Test]
    public void Sell_KnitHat_Redbean100Cold_110()
    {
        var d = new Day(With(0, "knithat", "knithat"));
        var it = new Item { Batter = "flour", Fill = new List<string> { "redbean" }, Made = d.T };
        d.T = 45;   // 다 식음 → 온기 0
        d.Cust[0] = new Customer { Animal = "cat", Order = new List<OrderLine> { new OrderLine { Menu = "redbean", N = 1 } } };
        Assert.That(d.Put(new Target { To = To.Cust, I = 0 }, new Src { From = From.Lane, I = 0 }, new List<Item> { it }), Is.EqualTo(110));   // 108 → 10원 반올림
    }

    [Test]
    public void Sell_KnitHat_CriticPaysTwiceRounded()
    {
        var d = new Day(With(0, "knithat", "knithat"));
        var it = new Item { Batter = "flour", Fill = new List<string> { "redbean" }, Made = d.T };   // 따끈 1 → 100 × 1.3 × 1.08 = 140.4 → 140
        d.Cust[0] = new Customer { Animal = "fox", Critic = true, Order = new List<OrderLine> { new OrderLine { Menu = "redbean", N = 1 } } };
        Assert.That(d.Sell(0, new List<Item> { it }), Is.EqualTo(280));
    }

    // ── 사기 · 입기 ──

    [Test]
    public void BuyOutfit_GemEnough_PaysOwnsWears_OnlyOnce()
    {
        var p = With(30);
        Assert.That(p.BuyOutfit("knithat"), Is.True);
        Assert.That((p.Save.gems, p.Owns("knithat"), p.Save.outfit), Is.EqualTo((0, true, "knithat")));
        Assert.That(p.BuyOutfit("knithat"), Is.False);   // 빠른 두 번 탭
        Assert.That(p.Save.gems, Is.EqualTo(0));
        Assert.That(p.Save.outfits.Count(o => o == "knithat"), Is.EqualTo(1));
    }

    [TestCase("santahat", 30)]     // 보석 모자람
    [TestCase("bungeomask", 9999)] // cash: 여기서 안 삼
    [TestCase("apron", 9999)]      // pack
    [TestCase("scarf", 9999)]      // start: 이미 가짐
    [TestCase("nohat", 9999)]      // 시트에 없음
    public void BuyOutfit_NotAllowed_NothingChanges(string key, int gems)
    {
        var p = With(gems);
        Assert.That(p.BuyOutfit(key), Is.False);
        Assert.That((p.Save.gems, p.Save.outfit, p.Save.outfits.Count), Is.EqualTo((gems, "scarf", 1)));
    }

    [Test]
    public void Wear_OnlyOwned()
    {
        var p = With(0, null, "knithat");
        Assert.That(p.Wear("santahat"), Is.False);
        Assert.That(p.Save.outfit, Is.EqualTo("scarf"));
        Assert.That(p.Wear("knithat"), Is.True);
        Assert.That(p.Save.outfit, Is.EqualTo("knithat"));
        Assert.That(p.Wear("scarf"), Is.True);
        Assert.That(p.Save.outfit, Is.EqualTo("scarf"));
    }

    // ── 지역 옮기기 ──

    [Test]
    public void Move_KeepsOutfits()
    {
        var p = With(30);
        p.BuyOutfit("knithat");
        p.Arrive(p.Gift("region02_market"));
        Assert.That((p.Save.outfit, p.Save.outfits.Count), Is.EqualTo(("knithat", 2)));
    }

    [Test]
    public void Move_KeepOnMoveFalse_BackToStartOutfit()
    {
        Config.OutfitKeepOnMove = false;
        var p = With(30);
        p.BuyOutfit("knithat");
        p.Arrive(0);
        Assert.That(p.Save.outfit, Is.EqualTo("scarf"));
        Assert.That(p.Owns("knithat"), Is.True);   // 가진 옷은 그대로
    }
}
