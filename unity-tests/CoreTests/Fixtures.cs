using System.Collections.Generic;
using System.IO;
using NUnit.Framework;

// 시트에서 받은 CSV 그대로 (fixtures/numbers · fixtures/resources). 고친 사본을 만들 때는 Edit
// 줄 끝은 \n으로 맞춤: git이 CRLF · LF 어느 쪽으로 꺼내도 찾을 글자가 같게
public static class Fixtures
{
    static string Dir(string kind) => Path.Combine(TestContext.CurrentContext.TestDirectory, "fixtures", kind);

    public static Dictionary<string, string> Numbers() => Load("numbers", GameData.NumberTabs);
    public static Dictionary<string, string> Resources() => Load("resources", GameData.ResourceTabs);

    static Dictionary<string, string> Load(string kind, string[] tabs)
    {
        var d = new Dictionary<string, string>();
        foreach (var t in tabs) d[t] = File.ReadAllText(Path.Combine(Dir(kind), t + ".csv")).Replace("\r\n", "\n");
        return d;
    }

    // tabs[tab]의 old를 new로 (한 번만 있어야 함)
    public static Dictionary<string, string> Edit(Dictionary<string, string> tabs, string tab, string old, string @new)
    {
        var s = tabs[tab];
        Assert.That(s.Split(old).Length, Is.EqualTo(2), "고칠 글자가 한 번만 있어야 함: " + old);
        var d = new Dictionary<string, string>(tabs) { [tab] = s.Replace(old, @new) };
        return d;
    }
}
