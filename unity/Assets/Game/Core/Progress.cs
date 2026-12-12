// 강화 진행: 프로토타입 has · unlockedMenus · priceLevel · rackCap · openCount · prereq · canBuy · buy와 1:1 (순수 C#)
using System;
using System.Collections.Generic;
using System.Linq;

public class Progress
{
    public SaveData Save;
    public Progress(SaveData s) { Save = s; }

    public bool Has(string id) => Save.bought.Contains(id);
    public List<string> UnlockedMenus() => Config.MenuIds.Where(m => m == "redbean" || Has("u_" + m)).ToList();
    public int PriceLevel(string menu) => Config.Upgrades.Count(u => u.Kind == "price" && u.Menu == menu && Has(u.Id));
    public int RackCap() => Config.RackStart + Config.Upgrades.Count(u => u.Kind == "rack" && Has(u.Id));
    public int OpenCount() => Math.Min(Config.MoldTotal, Config.MoldStartOpen + Config.Upgrades.Count(u => u.Kind == "slot" && Has(u.Id)));
    public bool Prereq(UpgradeDef u) => u.Kind != "price" || u.Menu == "redbean" || Has("u_" + u.Menu);
    public bool CanBuy(UpgradeDef u) => !Has(u.Id) && Prereq(u) && Save.money >= u.Cost;
    public UpgradeDef NextUpgrade() => Config.Upgrades.FirstOrDefault(u => !Has(u.Id));
    public int Level => Save.bought.Count + 1;

    // 살 수 없으면 아무것도 안 바꿈 → 빠른 두 번 탭에도 한 번만 사지고 돈이 음수가 안 됨
    public bool Buy(UpgradeDef u)
    {
        if (!CanBuy(u)) return false;
        Save.money -= u.Cost;
        Save.bought.Add(u.Id);
        return true;
    }

    public (HashSet<string> batters, HashSet<string> fills) UnlockedIngredients()
    {
        var b = new HashSet<string>();
        var f = new HashSet<string>();
        foreach (var m in UnlockedMenus()) { b.Add(Config.Menu[m].Batter); f.UnionWith(Config.Menu[m].Fill); }
        return (b, f);
    }
}
