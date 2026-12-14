using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using NUnit.Framework;

public class GameDataTests
{
    [TearDown]
    public void Restore() { Config.Reset(); GameRes.Current = null; }

    static GameData Read(Dictionary<string, string> numbers = null) => GameData.Read(numbers ?? Fixtures.Numbers(), Fixtures.Resources());

    // Config의 모든 public static 필드를 글자로 (배열 · 사전 · MenuDef · UpgradeDef 안까지)
    static string Snap() => string.Join("\n", typeof(Config).GetFields(BindingFlags.Public | BindingFlags.Static).Select(f => f.Name + "=" + Show(f.GetValue(null))));

    static string Show(object v)
    {
        switch (v)
        {
            case null: return "null";
            case string s: return s;
            case float f: return f.ToString("R", CultureInfo.InvariantCulture);
            case double d: return d.ToString("R", CultureInfo.InvariantCulture);
            case IDictionary m: return "{" + string.Join(",", m.Keys.Cast<object>().Select(k => k + ":" + Show(m[k])).OrderBy(x => x)) + "}";
            case IEnumerable e: return "[" + string.Join(",", e.Cast<object>().Select(Show)) + "]";
        }
        var t = v.GetType();
        if (t.IsPrimitive || t.IsEnum) return v.ToString();
        if (t.FullName.StartsWith("System.ValueTuple")) return v.ToString();
        return t.Name + "(" + string.Join(",", t.GetFields().Select(f => f.Name + ":" + Show(f.GetValue(v)))) + ")";
    }

    [Test]
    public void AllFixtures_NoErrors_ApplyKeepsCurrentValues()
    {
        var before = Snap();
        var g = Read();
        Assert.That(g.Errors, Is.Empty);
        g.Apply();
        Assert.That(Snap(), Is.EqualTo(before));
        Assert.That(GameRes.Current, Is.Not.Null);
    }

    [Test]
    public void DayLength100_Applied()
    {
        var g = Read(Fixtures.Edit(Fixtures.Numbers(), "BaseConfig", "3,dayLength,120,하루 장사 시간(초),120초", "3,dayLength,100,하루 장사 시간(초),120초"));
        Assert.That(g.Errors, Is.Empty);
        g.Apply();
        Assert.That(Config.DayLength, Is.EqualTo(100));
    }

    [Test]
    public void Changes_ListsChangedValue()
    {
        var old = Read();
        var g = Read(Fixtures.Edit(Fixtures.Numbers(), "BaseConfig", "3,dayLength,120,하루 장사 시간(초),120초", "3,dayLength,100,하루 장사 시간(초),120초"));
        Assert.That(g.Changes(old), Is.EqualTo(new[] { "BaseConfig / Alley / dayLength : 120 → 100" }));
    }

    static void ErrorHas(GameData g, params string[] parts)
    {
        Assert.That(g.Errors, Is.Not.Empty);
        Assert.That(g.Errors.Any(e => parts.All(e.Contains)), "오류에 " + string.Join(" · ", parts) + "이(가) 없음: " + string.Join(" | ", g.Errors));
    }

    [Test]
    public void Error_UnknownUpgradeTarget() =>
        ErrorHas(Read(Fixtures.Edit(Fixtures.Numbers(), "Upgrade", "U02,u_custard,슈크림 붕어빵,unlock,custard,", "U02,u_custard,슈크림 붕어빵,unlock,custardd,")), "Upgrade", "Alley", "u_custard", "custardd");

    [Test]
    public void Error_OrderWeightCount() =>
        ErrorHas(Read(Fixtures.Edit(Fixtures.Numbers(), "BaseConfig", "24,orderWeight4,3,4개 사는 손님 비율,3% [제안: 5 → 3]\n", "")), "BaseConfig", "Alley", "orderWeight");

    [Test]
    public void Error_StarOrder() =>
        ErrorHas(Read(Fixtures.Edit(Fixtures.Numbers(), "BaseConfig", "27,star2Profit,500,", "27,star2Profit,900,")), "BaseConfig", "Alley", "star");

    [Test]
    public void Error_NotANumber() =>
        ErrorHas(Read(Fixtures.Edit(Fixtures.Numbers(), "BaseConfig", "3,dayLength,120,하루 장사 시간(초),120초", "3,dayLength,abc,하루 장사 시간(초),120초")), "BaseConfig", "Alley", "dayLength", "abc");

    [Test]
    public void Error_DuplicateKey() =>
        ErrorHas(Read(Fixtures.Edit(Fixtures.Numbers(), "Ingredient", "B02,corn,", "B02,flour,")), "Ingredient", "Batter", "flour", "두 번");

    [Test]
    public void Error_MissingMappedKey() =>
        ErrorHas(Read(Fixtures.Edit(Fixtures.Numbers(), "BaseConfig", "늘어남\n11,bagSlots,", "늘어남\n11,bagSlotz,")), "BaseConfig", "Alley", "bagSlots");

    [Test]
    public void Error_MenuWithoutRegionPrice() =>
        ErrorHas(Read(Fixtures.Edit(Fixtures.Numbers(), "Menu", "M03,cornbean,160,8,", "M03,cornbean,-,8,")), "Menu", "Alley", "cornbean", "Price");

    [Test]
    public void Error_ResourceFileMissingForUsedPicture()
    {
        var g = GameData.Read(Fixtures.Numbers(), Fixtures.Resources(), path => !path.EndsWith("char_cust_cat_happy.png"));
        ErrorHas(g, "Customer", "cat", "happy");
    }

    [Test]
    public void Warning_UpgradeKeyRemoved()
    {
        var old = Read();
        var g = Read(Fixtures.Edit(Fixtures.Numbers(), "Upgrade", "U03,rack4,", "U03,rack4b,"));
        Assert.That(g.Errors, Is.Empty);
        g.Changes(old);
        Assert.That(g.Warnings, Has.Some.Contains("rack4").And.Contains("Upgrade"));
    }

    [Test]
    public void Warning_UnusedValueChanged()
    {
        var old = Read();
        var g = Read(Fixtures.Edit(Fixtures.Numbers(), "BaseConfig", "3,buyAnyOrder,TRUE,", "3,buyAnyOrder,FALSE,"));
        g.Changes(old);
        Assert.That(g.Warnings, Has.Some.Contains("지금 게임이 쓰지 않는 값").And.Contains("buyAnyOrder"));
    }

    [Test]
    public void Town_ValuesApplied_NoUnusedWarning()
    {
        var old = Read();
        var g = Read(Fixtures.Edit(Fixtures.Numbers(), "BaseConfig", "4,townMax,7,", "4,townMax,9,"));
        g.Apply();
        Assert.That(Config.TownMax, Is.EqualTo(9));
        Assert.That(g.Changes(old), Does.Contain("BaseConfig / Town / townMax : 7 → 9"));
        Assert.That(g.Warnings, Has.None.Contains("Town"));
    }

    [Test]
    public void Error_TownPropEveryZero() =>
        ErrorHas(Read(Fixtures.Edit(Fixtures.Numbers(), "BaseConfig", "11,townPropEvery,5,", "11,townPropEvery,0,")), "Town", "townPropEvery");

    [Test]
    public void Error_TownQueueGrowEveryZero() =>
        ErrorHas(Read(Fixtures.Edit(Fixtures.Numbers(), "BaseConfig", "3,townQueueGrowEvery,8,", "3,townQueueGrowEvery,0,")), "Town", "townQueueGrowEvery");

    [Test]
    public void Error_ResidentFileMissing()
    {
        var g = GameData.Read(Fixtures.Numbers(), Fixtures.Resources(), path => !path.EndsWith("char_res_cat_eat.png"));
        ErrorHas(g, "Customer", "cat", "eat");
    }

    [Test]
    public void ColumnOrderChanged_ReadsTheSame()
    {
        // Customer 탭의 Key · Name 열을 서로 바꿈 (머리줄 이름으로 찾으므로 결과가 같아야 함)
        var tabs = Fixtures.Numbers();
        var lines = tabs["Customer"].Split("\n").Select(l =>
        {
            var c = l.Split(',');
            if (c.Length >= 3 && !c[0].StartsWith("Sub:")) (c[1], c[2]) = (c[2], c[1]);
            return string.Join(",", c);
        });
        tabs["Customer"] = string.Join("\n", lines);
        var before = Snap();
        var g = Read(tabs);
        Assert.That(g.Errors, Is.Empty);
        g.Apply();
        Assert.That(Snap(), Is.EqualTo(before));
    }
}
