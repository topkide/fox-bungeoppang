// 이름 · 돈 표시: 프로토타입 won · menuName · menuOf · bakeTime · itemName · upInfo(이름/태그)와 1:1 (순수 C#)
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

public static class Names
{
    public static string Clock(int sec) => $"{sec / 60:00}:{sec % 60:00}";   // 남은 시간 'mm:ss' (광고 보상)

    // JS Math.round(반은 +쪽으로 올림) + 천 단위 쉼표
    public static string Won(double n) => ((long)Math.Floor(n + 0.5)).ToString("N0", CultureInfo.InvariantCulture);

    public static string MenuName(string id)
    {
        var m = Config.Menu[id];
        var fs = m.Fill.Select(Config.FillKo).ToArray();
        var b = Config.BatterKo(m.Batter);
        if (fs.Length == 1 && fs[0] == b) return b + " 붕어빵";
        return (m.Batter == "flour" ? "" : b + " ") + string.Join("·", fs) + " 붕어빵";
    }

    // 부재료는 순서까지 같아야 같은 메뉴 (프로토타입 sameSet)
    public static string MenuOf(string batter, IList<string> fills) =>
        Config.MenuIds.FirstOrDefault(k => Config.Menu[k].Batter == batter && Config.Menu[k].Fill.SequenceEqual(fills));

    public static float BakeTime(string batter, IList<string> fills)
    {
        var id = MenuOf(batter, fills);
        return id != null ? Config.Menu[id].Time : Config.CookDefaultTime;
    }

    public static string ItemName(string batter, IList<string> fills)
    {
        var id = MenuOf(batter, fills);
        if (id != null) return MenuName(id);
        return Config.BatterKo(batter) + (fills.Count > 0 ? " " + string.Join("·", fills.Select(Config.FillKo)) : "") + " 붕어빵";
    }

    public static (string name, string tag) UpInfo(UpgradeDef u)
    {
        if (u.Kind == "slot") return ("붕어빵 틀", "+1칸");
        if (u.Kind == "rack") return ("진열대 한 줄", "+1개");
        return (MenuName(u.Menu) + (u.Kind == "price" ? " 가격" : ""), u.Kind == "unlock" ? "NEW" : "+10%");
    }
}
