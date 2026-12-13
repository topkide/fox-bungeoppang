// 강화 진행: 프로토타입 has · unlockedMenus · priceLevel · rackCap · openCount · prereq · canBuy · buy와 1:1 (순수 C#)
using System;
using System.Collections.Generic;
using System.Linq;

public class Progress
{
    public SaveData Save;
    public Progress(SaveData s) { Save = s; }

    public bool Has(string id) => Save.bought.Contains(id);
    public List<string> UnlockedMenus() => Config.MenuIds.Where(Unlocked).ToList();
    // 시작 붕어빵이거나, 이 붕어빵을 여는(unlock) 강화를 샀음 (강화 Key는 시트에서 정함)
    public bool Unlocked(string menu) => menu == Config.StarterMenu || Config.Upgrades.Any(u => u.Kind == "unlock" && u.Menu == menu && Has(u.Id));
    public int PriceLevel(string menu) => Config.Upgrades.Count(u => u.Kind == "price" && u.Menu == menu && Has(u.Id));
    public int RackCap() => Config.RackStart + Config.Upgrades.Count(u => u.Kind == "rack" && Has(u.Id));
    public int OpenCount() => Math.Min(Config.MoldTotal, Config.MoldStartOpen + Config.Upgrades.Count(u => u.Kind == "slot" && Has(u.Id)));
    public bool Prereq(UpgradeDef u) => u.Kind != "price" || Unlocked(u.Menu);
    public bool CanBuy(UpgradeDef u) => !Has(u.Id) && Prereq(u) && Save.money >= u.Cost;
    public UpgradeDef NextUpgrade() => Config.Upgrades.FirstOrDefault(u => !Has(u.Id));
    public int Level => Save.bought.Count + 1;

    // 다음 지역 (지금 지역 값): 붕어빵 모두 열기 · 명성 별 · 가진 돈 → 셋 다면 평론가가 옴 → 합격하면 이사
    public bool AllMenus => UnlockedMenus().Count == Config.MenuIds.Length;
    public bool StarsOk => Save.Here.stars >= Config.NextRegionStars;
    public bool MoneyOk => Save.money >= Config.NextRegionGoal;
    public string NextRegion => Config.Map.SkipWhile(m => m.id != Config.Region).Skip(1).Select(m => m.id).FirstOrDefault();
    public bool NextReady => NextRegion != null && Config.RegionUpgrades.ContainsKey(NextRegion);   // 수치 칸이 없으면 '준비 중'
    public bool CriticDue => AllMenus && StarsOk && MoneyOk && !Save.Here.critic && NextReady;
    public bool CanMove => AllMenus && StarsOk && MoneyOk && Save.Here.critic && NextReady && Save.Find(NextRegion) == null;

    // 지역 바꾸기 ① Config를 다시 읽기 전에: 처음 가는 지역이면 지금 지역의 moveRewardGem
    public int Gift(string id) => Save.Find(id) == null ? Config.MoveRewardGem : 0;

    // ② 그 지역으로 Config를 다시 읽은 뒤: 보석을 받고 그 지역 저장으로 (처음이면 startMoney로 만듦)
    public void Arrive(int gift)
    {
        Save.gems += gift;
        Save.region = Config.Region;
        _ = Save.Here;
    }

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
