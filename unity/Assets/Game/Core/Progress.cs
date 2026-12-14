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
    public bool LevelOk(UpgradeDef u) => Level >= u.Lv;   // 가게 레벨이 모자라면 잠김 (돈이 있어도)
    public bool CanBuy(UpgradeDef u) => !Has(u.Id) && Prereq(u) && LevelOk(u) && Save.money >= u.Cost;
    public UpgradeDef NextUpgrade() => Config.Upgrades.FirstOrDefault(u => !Has(u.Id));

    // 지역 미션: 위에서부터 하나씩. 지금 미션만 셈(Count에서 멈춤) → 받으면 가게 레벨 +1 · 이 지역 돈 + Reward
    public int Level => 1 + Save.Here.mission;
    public MissionDef Mission => Save.Here.mission < Config.Missions.Length ? Config.Missions[Save.Here.mission] : null;
    public bool MissionReady => Mission is MissionDef m && Save.Here.missionN >= m.Count;
    public bool MissionsOk => Save.Here.mission >= Config.Missions.Length;

    // type의 n만큼 셈 (sell은 그 맛일 때만)
    public void Count(string type, int n = 1, string menu = null)
    {
        var m = Mission;
        if (m == null || m.Type != type || (type == "sell" && m.Target != menu)) return;
        Save.Here.missionN = Math.Min(m.Count, Save.Here.missionN + n);
    }

    // 받기: 다 채웠을 때만 → 빠른 두 번 탭에도 한 번만
    public bool Claim()
    {
        if (!MissionReady) return false;
        Save.money += Mission.Reward;
        Save.Here.mission++;
        Save.Here.missionN = 0;
        return true;
    }

    // 다음 지역 (지금 지역 값): 붕어빵 모두 열기 · 지역 미션 다 받기 · 가진 돈 → 셋 다면 평론가가 옴 → 합격하면 이사
    public bool AllMenus => UnlockedMenus().Count == Config.MenuIds.Length;
    public bool MoneyOk => Save.money >= Config.NextRegionGoal;
    public string NextRegion => Config.Map.SkipWhile(m => m.id != Config.Region).Skip(1).Select(m => m.id).FirstOrDefault();
    public bool NextReady => NextRegion != null && Config.RegionUpgrades.ContainsKey(NextRegion);   // 수치 칸이 없으면 '준비 중'
    public bool CriticDue => AllMenus && MissionsOk && MoneyOk && !Save.Here.critic && NextReady;
    public bool CanMove => AllMenus && MissionsOk && MoneyOk && Save.Here.critic && NextReady && Save.Find(NextRegion) == null;

    // 지역 바꾸기 ① Config를 다시 읽기 전에: 처음 가는 지역이면 지금 지역의 moveRewardGem
    public int Gift(string id) => Save.Find(id) == null ? Config.MoveRewardGem : 0;

    // ② 그 지역으로 Config를 다시 읽은 뒤: 보석을 받고 그 지역 저장으로 (처음이면 startMoney로 만듦)
    public void Arrive(int gift)
    {
        Save.gems += gift;
        Save.region = Config.Region;
        if (!Config.OutfitKeepOnMove) Save.outfit = Config.StartOutfit;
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

    // 여우 옷 (모든 지역이 같이): 입은 옷 Bonus만큼 붕어빵 값 +%
    public float OutfitBonus => Config.Outfits.FirstOrDefault(o => o.Id == Save.outfit)?.Bonus ?? 0;
    public bool Owns(string key) => Save.outfits.Contains(key);
    public bool Wear(string key)
    {
        if (!Owns(key)) return false;
        Save.outfit = key;
        return true;
    }

    // 보석 옷만 여기서 삼 (cash · pack은 상점). 살 수 없으면 아무것도 안 바꿈 → 빠른 두 번 탭에도 한 번만
    public bool CanBuyOutfit(OutfitDef o) => o.PriceType == "gem" && !Owns(o.Id) && Save.gems >= o.Price;
    public bool BuyOutfit(string key)
    {
        var o = Config.Outfits.FirstOrDefault(x => x.Id == key);
        if (o == null || !CanBuyOutfit(o)) return false;
        Save.gems -= o.Price;
        Save.outfits.Add(key);
        Save.outfit = key;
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
