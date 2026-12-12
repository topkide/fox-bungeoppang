using System.Linq;
using NUnit.Framework;

public class NamesTests
{
    static UpgradeDef U(string id) => Config.Upgrades.First(u => u.Id == id);

    [TestCase("redbean", "팥 붕어빵")]
    [TestCase("cornbean", "옥수수 팥 붕어빵")]
    [TestCase("beancream", "팥·슈크림 붕어빵")]
    [TestCase("berry", "딸기 붕어빵")]
    [TestCase("chocobana", "초코 바나나 붕어빵")]
    public void MenuName(string id, string expected) => Assert.That(Names.MenuName(id), Is.EqualTo(expected));

    [Test]
    public void ItemName_And_BakeTime()
    {
        Assert.That(Names.ItemName("flour", new[] { "pizza" }), Is.EqualTo("밀가루 피자 붕어빵"));
        Assert.That(Names.ItemName("flour", new[] { "redbean", "custard" }), Is.EqualTo("팥·슈크림 붕어빵"));
        Assert.That(Names.MenuOf("flour", new[] { "custard", "redbean" }), Is.Null);   // 순서도 같아야 같은 메뉴 (프로토타입 sameSet)
        Assert.That(Names.BakeTime("matcha", new[] { "yogurt" }), Is.EqualTo(8f));
        Assert.That(Names.BakeTime("flour", new[] { "redbean" }), Is.EqualTo(6f));
    }

    [Test]
    public void Won()
    {
        Assert.That(Names.Won(1234), Is.EqualTo("1,234"));
        Assert.That(Names.Won(-55.4), Is.EqualTo("-55"));
        Assert.That(Names.Won(0), Is.EqualTo("0"));
    }

    [Test]
    public void UpInfo()
    {
        Assert.That(Names.UpInfo(U("slot5")), Is.EqualTo(("붕어빵 틀", "+1칸")));
        Assert.That(Names.UpInfo(U("rack4")), Is.EqualTo(("진열대 한 줄", "+1개")));
        Assert.That(Names.UpInfo(U("p_redbean1")), Is.EqualTo(("팥 붕어빵 가격", "+10%")));
        Assert.That(Names.UpInfo(U("u_custard")), Is.EqualTo(("슈크림 붕어빵", "NEW")));
    }
}
