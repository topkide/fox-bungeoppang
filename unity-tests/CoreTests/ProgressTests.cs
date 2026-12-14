using System.Linq;
using NUnit.Framework;

public class ProgressTests
{
    static UpgradeDef U(string id) => Config.Upgrades.First(u => u.Id == id);

    [Test]
    public void NewSave_StartsWithRedbeanOnly()
    {
        var p = new Progress(SaveData.New());
        Assert.That(p.UnlockedMenus(), Is.EqualTo(new[] { "redbean" }));
        Assert.That(p.RackCap(), Is.EqualTo(3));
        Assert.That(p.OpenCount(), Is.EqualTo(4));
        Assert.That(p.Save.money, Is.EqualTo(200));
        Assert.That(p.NextUpgrade().Id, Is.EqualTo("p_redbean1"));
        Assert.That(p.Level, Is.EqualTo(1));
    }

    [Test]
    public void Buy_WhenAffordable_SpendsAndRecords()
    {
        var p = new Progress(SaveData.New());
        Assert.That(p.Buy(U("p_redbean1")), Is.True);
        Assert.That(p.Save.money, Is.EqualTo(0));
        Assert.That(p.Has("p_redbean1"), Is.True);
        Assert.That(p.PriceLevel("redbean"), Is.EqualTo(1));
        Assert.That(p.Level, Is.EqualTo(1));   // 가게 레벨은 강화가 아니라 지역 미션으로 오름
    }

    [Test]
    public void Buy_Twice_OrWithoutMoney_ChangesNothing()
    {
        var p = new Progress(SaveData.New());
        p.Save.money = 1000;
        Assert.That(p.Buy(U("p_redbean1")), Is.True);
        Assert.That(p.Buy(U("p_redbean1")), Is.False);
        Assert.That(p.Save.money, Is.EqualTo(800));
        Assert.That(p.Save.bought.Count, Is.EqualTo(1));

        p.Save.money = 100;
        Assert.That(p.Buy(U("u_custard")), Is.False);
        Assert.That(p.Save.money, Is.EqualTo(100));
    }

    [Test]
    public void PriceUpgrade_NeedsUnlockFirst()
    {
        var p = new Progress(SaveData.New());
        p.Save.money = 9999;
        p.Save.Here.mission = 99;   // 레벨은 넉넉히 (레벨 잠금은 MissionTests)
        Assert.That(p.CanBuy(U("p_custard1")), Is.False);
        Assert.That(p.Buy(U("u_custard")), Is.True);
        Assert.That(p.CanBuy(U("p_custard1")), Is.True);
    }

    [Test]
    public void SlotAndRack_CapAtConfig()
    {
        var s = SaveData.New();
        s.bought.AddRange(Config.Upgrades.Select(u => u.Id));
        var p = new Progress(s);
        Assert.That(p.OpenCount(), Is.EqualTo(7));
        Assert.That(p.RackCap(), Is.EqualTo(5));
        Assert.That(p.NextUpgrade(), Is.Null);
        Assert.That(p.UnlockedMenus().Count, Is.EqualTo(4));
        var ing = p.UnlockedIngredients();
        Assert.That(ing.batters, Is.EquivalentTo(new[] { "flour", "corn" }));
        Assert.That(ing.fills, Is.EquivalentTo(new[] { "redbean", "custard" }));
    }

    [Test]
    public void Sanitize_FixesBrokenSave()
    {
        var s = new SaveData { money = -5, bought = null, reach = "x", bgm = true, sfx = false };
        s.Sanitize();
        Assert.That(s.bought, Is.Not.Null.And.Empty);
        Assert.That(s.reach, Is.EqualTo("front"));
        Assert.That(s.money, Is.EqualTo(-5));   // 재료비로 돈이 음수가 될 수 있음 (프로토타입 spend())
        Assert.That(s.sfx, Is.False);

        var t = SaveData.New();
        t.bought.Add("u_region2_future");
        t.Sanitize();
        Assert.That(t.bought, Does.Contain("u_region2_future"));
    }
}
