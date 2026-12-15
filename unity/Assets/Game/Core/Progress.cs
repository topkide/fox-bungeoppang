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

    // 테스트용 (설정): 위 조건(붕어빵 모두 열기 · 지역 미션 · 돈 · 평론가 합격)을 바로 채움. 돈은 모자랄 때만 목표까지
    public void OpenNextForTest()
    {
        Save.bought.AddRange(Config.Upgrades.Where(u => u.Kind == "unlock" && !Has(u.Id)).Select(u => u.Id));
        Save.Here.mission = Config.Missions.Length;
        Save.Here.missionN = 0;
        Save.money = System.Math.Max(Save.money, Config.NextRegionGoal);
        Save.Here.critic = true;
    }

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

    // 진열장 값: 식은 값(기본 × 가격 강화 × 옷, 따끈함 없음) × CaseRate (× 광고 보상), 반올림은 맨 끝 한 번 (DaySale.Sell과 같은 10원 반올림)
    public int CasePrice(string id)
    {
        double v = Config.Menu[id].Price * (1 + Config.PriceStep * (double)PriceLevel(id)) * (1 + (double)OutfitBonus) * Config.CaseRate * BoostPriceMul;
        return (int)Math.Floor(v / Config.PriceRound + 0.5) * Config.PriceRound;
    }

    // 진열장 맨 앞 하나를 팔아 이 지역 돈에 더함 (영수증 · 미션 · 별엔 안 들어감). 시트에서 사라진 메뉴 Key는 건너뛰고 지움. 비었으면 null
    public (string key, int price)? SellCase()
    {
        var box = Save.Here.@case;
        while (box.Count > 0)
        {
            var k = box[0];
            box.RemoveAt(0);
            if (!Config.Menu.ContainsKey(k)) continue;
            int p = CasePrice(k);
            Save.money += p;
            return (k, p);
        }
        return null;
    }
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

    // 상점 (docs/dev/2026-12-14-shop.md 2 · 4절). today = 내 폰 날짜 "yyyy-MM-dd" (테스트가 날짜를 넣을 수 있게 밖에서 받음)
    public bool NoAds => Config.Shop.Any(s => s.Type == "noads" && Save.shop.Contains(s.Id));   // 전면 · 배너 광고를 끔 (광고 보상 ×2는 볼 수 있음)

    // 광고 보상 ×2 (docs/dev/2026-12-15-ads.md 2절): 실제 시각이라 앱을 꺼도 흐름. Clock은 테스트가 바꿈
    public Func<long> Clock = () => DateTimeOffset.UtcNow.ToUnixTimeSeconds();
    public bool Boosted => Save.boostEnd > Clock();
    public int BoostLeftSec => (int)Math.Max(0, Save.boostEnd - Clock());
    public double BoostPriceMul => Boosted ? 1 + (double)Config.BoostPriceAdd : 1;   // 판매 · 진열장 값에 곱함 (반올림 전)
    public float BoostSpeed => Boosted ? Config.BoostCustomerMul : 1;                 // 손님 · 줄 간격을 나눔
    public int BoostLeftToday(string today) => Config.BoostPerDay - (Save.boostDay == today ? Save.boostUsed : 0);
    public bool CanBoost(string today) => BoostLeftToday(today) > 0 && BoostLeftSec < Config.BoostMaxMinutes * 60;

    // 광고를 끝까지 본 뒤에만: 남은 시간 + boostMinutes (최대 boostMaxMinutes), 오늘 횟수 +1. 볼 수 없으면 아무것도 안 바꿈
    public bool Boost(string today)
    {
        if (!CanBoost(today)) return false;
        long now = Clock();
        if (Save.boostDay != today) { Save.boostDay = today; Save.boostUsed = 0; }
        Save.boostUsed++;
        Save.boostEnd = Math.Min(Math.Max(now, Save.boostEnd) + Config.BoostMinutes * 60L, now + Config.BoostMaxMinutes * 60L);
        return true;
    }

    // 전면 광고: 영수증 [메인으로] 뒤, interstitialEvery판마다 (광고 제거를 사면 안 뜸)
    public bool AdDue => Save.adDays > 0 && Save.adDays % Config.InterstitialEvery == 0 && !NoAds;

    // 날짜가 바뀌면 무료 보석 횟수를 0으로 (열 때 · 보기 전에)
    public bool NewDay(string today)
    {
        if (Save.freeDay == today) return false;
        Save.freeDay = today;
        Save.freeUsed = 0;
        return true;
    }

    // shortcut: 하루 n번 상품은 횟수 하나(freeUsed)를 같이 씀 — 지금은 무료 보석 하나뿐, 늘면 상품마다 따로
    public int DayLeft(ShopDef s, string today) => s.PerDay - (Save.freeDay == today ? Save.freeUsed : 0);
    // 다시 못 삼: once를 샀거나, 옷 상품인데 그 옷을 이미 가짐 ('가진 옷')
    public bool Bought(ShopDef s) => s.Once && Save.shop.Contains(s.Id) || s.Type == "outfit" && Owns(s.Outfit);
    // 목록에 보임: 패키지는 첫 영수증 뒤부터, 사면 빠짐
    public bool ShopShows(ShopDef s) => s.Type != "pack" || Save.tutorial >= Tutorial.DayDone && !Bought(s);
    public bool CanGet(ShopDef s, string today) => ShopShows(s) && !Bought(s) && (s.PerDay == 0 || DayLeft(s, today) > 0);
    // 메인 상점 버튼 빨간 점: 오늘 무료 보석이 남음, 또는 첫 영수증 뒤 초보자 패키지를 안 삼
    public bool ShopDot(string today) => Config.Shop.Any(s => s.PerDay > 0 && DayLeft(s, today) > 0 || s.Type == "pack" && ShopShows(s));

    // 결제 · 광고가 끝난 뒤: 보석 + 옷(바로 입음) + once 기록 + 하루 횟수. 받을 수 없으면 아무것도 안 바꿈
    public bool Grant(ShopDef s, string today)
    {
        if (!CanGet(s, today)) return false;
        NewDay(today);
        Save.gems += s.Gems;
        if (s.Outfit != null)
        {
            if (!Owns(s.Outfit)) Save.outfits.Add(s.Outfit);
            Wear(s.Outfit);
        }
        if (s.Once) Save.shop.Add(s.Id);
        if (s.PerDay > 0) Save.freeUsed++;
        return true;
    }

    // 도감 (docs/dev/2026-12-15-book.md 2절): 틀에서 처음 꺼낸 메뉴 붕어빵을 기록, 기록 하나마다 BookGem (보상 받기로 한 번에)
    public static BookDef BookOf(string batter, IList<string> fill) => Config.Book.FirstOrDefault(b => b.Batter == batter && b.Fill.SequenceEqual(fill));   // 부재료 순서까지 같아야 함
    static bool InBook(string id) => Config.Book.Any(b => b.Id == id);
    public int BookCount => Save.book.Count(InBook);
    public int BookAll => Config.Book.Length;
    public bool BookReady => Save.book.Any(k => InBook(k) && !Save.bookGot.Contains(k));
    public bool BookNew(string id) => InBook(id) && Save.book.Contains(id) && !Save.bookGot.Contains(id);   // 보석을 안 받은 칸 (빨간 점)

    // 새로 기록했으면 그 붕어빵, 메뉴가 아니거나 이미 있으면 null
    public BookDef Record(string batter, IList<string> fill)
    {
        var b = BookOf(batter, fill);
        if (b == null || Save.book.Contains(b.Id)) return null;
        Save.book.Add(b.Id);
        return b;
    }

    // 안 받은 칸 수 × BookGem만큼 보석 → 받은 Key 목록 (없으면 빈 목록, 아무것도 안 바꿈)
    public List<string> ClaimBook()
    {
        var got = Save.book.Where(BookNew).ToList();
        Save.gems += got.Count * Config.BookGem;
        Save.bookGot.AddRange(got);
        return got;
    }

    // 첫 실행 (docs/dev/2026-12-15-first-run.md 2절): 약관 판이 낮으면 약관, 로그인이 비었으면 로그인
    public bool NeedTerms => Save.terms < Config.TermsVersion;
    public bool NeedLogin => string.IsNullOrEmpty(Save.login);

    public void Agree(bool push, string today)
    {
        if (push != Save.push || (push && Save.pushDate == null)) Save.pushDate = today;   // 바꾼 날만 (처음 끄면 null 그대로)
        Save.terms = Config.TermsVersion;
        Save.termsDate = today;
        Save.push = push;
    }

    public void SignIn(string kind, string account)
    {
        Save.login = kind;
        Save.account = account ?? "";
    }

    public (HashSet<string> batters, HashSet<string> fills) UnlockedIngredients()
    {
        var b = new HashSet<string>();
        var f = new HashSet<string>();
        foreach (var m in UnlockedMenus()) { b.Add(Config.Menu[m].Batter); f.UnionWith(Config.Menu[m].Fill); }
        return (b, f);
    }
}
