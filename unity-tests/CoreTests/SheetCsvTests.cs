using NUnit.Framework;

public class SheetCsvTests
{
    [Test]
    public void Parse_QuotesCommasNewlinesAndEscapedQuotes()
    {
        var rows = SheetCsv.Parse("a, b ,\"c,d\",\"e\r\nf\",\"g\"\"h\"\r\nx,,y\r\n");
        Assert.That(rows.Count, Is.EqualTo(2));
        Assert.That(rows[0], Is.EqualTo(new[] { "a", "b", "c,d", "e\r\nf", "g\"h" }));
        Assert.That(rows[1], Is.EqualTo(new[] { "x", "", "y" }));
    }

    [Test]
    public void Sections_TitleHeaderRowsEndAtBlankRow()
    {
        var csv = "Sub:Alley,,\r\nNo,Key,Value\r\n1,dayLength,120\r\n2,startMoney,200\r\n,,\r\n,,\r\nSub:Warm,,\r\nNo,Key,Value\r\n1,warmBonus,0.3\r\n";
        var s = SheetCsv.Sections("BaseConfig", csv);
        Assert.That(s.Count, Is.EqualTo(2));
        Assert.That(s[0].Title, Is.EqualTo("Alley"));
        Assert.That(s[0].Header, Is.EqualTo(new[] { "No", "Key", "Value" }));
        Assert.That(s[0].Rows.Count, Is.EqualTo(2));
        Assert.That(s[0].Get(s[0].Rows[1], "Value"), Is.EqualTo("200"));
        Assert.That(s[1].Title, Is.EqualTo("Warm"));
        Assert.That(s[1].Get(s[1].Rows[0], "Key"), Is.EqualTo("warmBonus"));
        Assert.That(s[1].Get(s[1].Rows[0], "없는 열"), Is.EqualTo(""));
    }

    [Test]
    public void Values_NumbersPercentEmptyAndBool()
    {
        Assert.IsTrue(SheetCsv.TryNum("1,050", out var a)); Assert.That(a, Is.EqualTo(1050));
        Assert.IsTrue(SheetCsv.TryNum("10%", out var b)); Assert.That(b, Is.EqualTo(0.1).Within(1e-9));
        Assert.IsTrue(SheetCsv.TryNum("0.35", out var c)); Assert.That(c, Is.EqualTo(0.35).Within(1e-9));
        Assert.IsFalse(SheetCsv.TryNum("abc", out _));
        Assert.IsTrue(SheetCsv.None("-"));
        Assert.IsTrue(SheetCsv.None(""));
        Assert.IsFalse(SheetCsv.None("0"));
        Assert.IsTrue(SheetCsv.TryBool("TRUE", out var t) && t);
        Assert.IsTrue(SheetCsv.TryBool("FALSE", out var f) && !f);
        Assert.IsFalse(SheetCsv.TryBool("yes", out _));
    }
}
