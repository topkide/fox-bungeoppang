// 수치는 전부 여기. 프로토타입 index.html의 CONFIG를 이름 · 값 그대로 옮김 → 지금은 구글 시트 값으로 덮어씀 (UnityEngine 없이 테스트하려고 순수 C#)
using System.Collections.Generic;
using System.Linq;

public class MenuDef
{
    public string Batter;
    public string[] Fill;   // 부재료 최대 2개, 순서도 의미 있음 (프로토타입 sameSet)
    public int Price;
    public float Time;      // 굽는 시간(초, 앞면 + 뒷면)
    public MenuDef(string batter, string[] fill, int price, float time) { Batter = batter; Fill = fill; Price = price; Time = time; }
}

public class UpgradeDef
{
    public string Id;
    public string Kind;     // price | unlock | rack | slot
    public string Menu;     // price · unlock만
    public int Cost;
    public int Lv;          // 이 가게 레벨부터 살 수 있음 (1 = 처음부터)
    public UpgradeDef(string id, string kind, string menu, int cost, int lv = 1) { Id = id; Kind = kind; Menu = menu; Cost = cost; Lv = lv; }
}

// 지역 미션 한 줄 (Mission 탭, 위에서부터 차례로). 받으면 가게 레벨 +1 · 이 지역 돈 + Reward
public class MissionDef
{
    public string Id, Name;
    public string Type;     // sell · rack · hot · bag · mix · star3 · profit
    public string Target;   // sell만: 붕어빵 Key
    public int Count, Reward;
    public MissionDef(string id, string name, string type, string target, int count, int reward) { Id = id; Name = name; Type = type; Target = target; Count = count; Reward = reward; }
}

// 여우 옷 한 줄 (Outfit 탭, 줄 순서 = 꾸미기 칸 순서). 입은 옷 하나의 Bonus만큼 붕어빵 값 +%
public class OutfitDef
{
    public string Id, Name;
    public float Bonus;
    public string PriceType;   // start 처음부터 · gem 보석 · cash 현금(상점) · pack 상점 패키지
    public int Price;          // gem · cash만 (나머지 0)
    public OutfitDef(string id, string name, float bonus, string priceType, int price) { Id = id; Name = name; Bonus = bonus; PriceType = priceType; Price = price; }
}

// 도감 한 칸 (Menu 탭 Sub:Menu 한 줄, 지역과 상관없이 12가지 모두)
public class BookDef
{
    public string Id, Name, Batter;
    public string[] Fill;
    public BookDef(string id, string name, string batter, params string[] fill) { Id = id; Name = name; Batter = batter; Fill = fill; }
}

// 상점 상품 한 줄 (Shop 탭, 줄 순서 = 상점 목록 순서). docs/dev/2026-12-14-shop.md
public class ShopDef
{
    public string Id, Name;
    public string Type;      // pack 옷 + 보석 · gems 보석 · outfit 옷 · noads 광고 제거 (현금) · ad 보상형 광고 (돈 안 냄)
    public int Price, Gems;  // Price = 원 (ad는 0)
    public string Outfit;    // 받는 옷 Key (없으면 null)
    public bool Once;        // Limit once: 한 번만
    public int PerDay;       // Limit day:n: 하루 n번 (0 = 제한 없음)
    public int Tag;          // 할인 딱지 % (0 = 없음)
    public string StoreId;   // 구글 플레이 상품 ID (진짜 결제를 붙일 때)
    public ShopDef(string id, string name, string type, int price, int gems, string outfit, bool once, int perDay, int tag, string storeId)
    { Id = id; Name = name; Type = type; Price = price; Gems = gems; Outfit = outfit; Once = once; PerDay = perDay; Tag = tag; StoreId = storeId; }
}

#if UNITY_5_3_OR_NEWER
[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]   // Play마다 GameDataBoot가 Reset 후 시트 값을 다시 넣음 (테스트는 유니티 없이 컴파일)
#endif
public static class Config
{
    // 아래 값은 기본값 (Reset). 게임은 시작할 때 Resources/data/ CSV(구글 시트에서 불러온 것)로 덮어씀 → GameData
    // docs/dev/2026-12-13-google-sheet-import.md 5절 연결표
    public const string FirstRegion = "region01_alley";   // 처음 지역 (새 저장 · 예전 저장 옮기기)
    public static string Region, RegionName;           // 지금 지역 (저장의 region. 바꾸면 GameData를 다시 읽음)
    public static int DayLength;                       // 하루 영업 시간(초)
    public static int StartMoney;                      // 처음 시작 돈(창업 자금). 첫날 재료비를 낼 수 있게
    public static string StarterMenu;                  // 처음부터 열린 붕어빵
    public static int MoldTotal, MoldStartOpen;        // 틀 칸 수 · 처음 연 칸 수
    public static string Reach;                        // front = 앞쪽 3칸만 탭 / any = 아무 칸 (설정에서 바꿈)
    public static int RackRows, RackStart;             // 진열대 줄 수 · 한 줄에 놓을 수 있는 개수('진열대' 강화마다 +1)
    public static int BagSlots, BagMax;                // 하단 바 봉투 자리 수 · 봉투 하나에 넣을 수 있는 개수

    // 손님: 인내심 없음(받을 때까지 기다림). 따끈한 진열 붕어빵 1개마다 35% 더 자주(최대 6개분)
    public static int CustomerMax, CustomerMaxSmell;
    public static float FirstCustomerDelay, CustomerInterval, CustomerIntervalRandom, CustomerSmellBoost;
    public static int[] OrderSize;                     // 한 손님 주문 개수 1 · 2 · 3 · 4개 비율
    public static float TwoKinds;                      // 2개 이상 주문할 때 두 종류로 나눠 주문할 확률
    public static int[] Stars;                         // 하루 순이익(매출 - 재료비) 별 기준
    public static float CookDefaultTime;               // 메뉴에 없는 조합의 굽는 시간(초, 앞면+뒷면). 타는 것 없음

    // 다음 지역 조건 (지금 지역 값): 가진 돈 · 지역 미션 다 받기 + 붕어빵 모두 열기 → 평론가 합격 → 이사. 처음 이사할 때 보석 선물
    public static int NextRegionGoal, MoveRewardGem;
    public static MissionDef[] Missions;                   // 지금 지역 미션 (줄 순서)
    public static (string id, string name)[] Map;          // 지도 순서 (BaseConfig Sub:Map)
    public static Dictionary<string, int> RegionUpgrades;  // 수치 칸이 있는 지역 → 강화 수. 없는 지역 = 지도에서 '준비 중'

    // 여우 옷: 모든 지역이 같이. 이사해도 옷 그대로 (FALSE면 이사할 때 처음 옷으로 갈아입음)
    public static OutfitDef[] Outfits;
    public static bool OutfitKeepOnMove;
    public static ShopDef[] Shop;
    public static string StartOutfit => Outfits.First(o => o.PriceType == "start").Id;

    // 날이 갈수록 어려워짐 (지역마다 영업일 수로): 단계 = min(최대, 영업일 / 며칠마다)
    public static int RampEveryDays, RampMaxSteps, RampBigOrder;   // RampBigOrder: 단계마다 1개 주문 비율에서 빼서 3 · 4개 쪽으로(%p)
    public static float RampIntervalMul, RampTwoKinds;

    // 평론가 손님: 조건 셋을 채우면 영업 시작 n초 뒤 옴, 비싼 붕어빵 n가지 1개씩, 따끈한 것만, 값 × n
    public static int CriticKinds;
    public static float CriticWarmAt, CriticArriveAfter, CriticPayMul;

    public static float PriceStep;                     // 가격 강화 1단계 +10%
    public static int PriceRound;                      // 팔 때 이 단위(원)로 반올림
    public static bool BuyAnyOrder;                    // 강화 창에서 순서와 상관없이 사기 (강화 팝업을 만들 때 씀)

    // 온기: 다 식는 시간(초), 온기 보너스 최대 +30%, 김이 나는 온기, 냄새가 나는 온기
    public static float WarmCoolTime, WarmBonus, WarmSteamAt, WarmSmellAt;

    // 메인 화면 주민 (유니티로 옮길 때 씀)
    public static int TownQueueStart, TownQueueMax, TownQueueGrowEvery, TownMax;
    public static float TownSpawnMin, TownSpawnMax, TownPasserChance, TownBuyChance, TownServeMin, TownServeMax;
    public static int TownPropEvery;                       // 광장 구조물이 하나 생기는 강화 개수
    public static float TownSitChance, TownSitMin, TownSitMax;   // 받은 주민이 앉아서 먹을 확률 · 앉아 있는 시간(초)

    // 진열장: 영업이 끝날 때 진열대에 남은 붕어빵이 가는 곳 (지역마다 따로), 메인 화면에서 줄 선 주민에게 식은 값 × CaseRate로 팖
    public static int CaseMax;
    public static float CaseRate;

    // 광고 (Sub:Ads, docs/dev/2026-12-15-ads.md · boost-autoflip.md): 전면 광고는 n판마다, 광고 보상은 n분 동안 자동 뒤집기(한 면이 익고 n초 뒤) · 값 +, 하루 n번, 남은 시간 최대 n분
    public static int InterstitialEvery, BoostMinutes, BoostPerDay, BoostMaxMinutes;
    public static float BoostFlipDelay, BoostPriceAdd;

    // 팁 (Sub:Tip, docs/dev/2026-12-16-tip.md): 받은 값 × TipMax × 빠름(TipFullSec초 안이면 1, TipZeroSec초면 0, 사이는 곧게). 첫 튜토리얼 날은 없음
    public static float TipMax, TipFullSec, TipZeroSec;

    // 재료비: 반죽을 붓거나 부재료를 넣는 순간 바로 빠짐. 메뉴 가격의 약 30%
    public static Dictionary<string, int> BatterCost, FillCost;

    // 반죽 + 부재료(최대 2) + 기본 가격 + 굽는 시간. 높은 붕어빵일수록 오래
    public static string[] MenuIds;
    public static Dictionary<string, MenuDef> Menu;
    public static UpgradeDef[] Upgrades;               // 이 순서대로 메인 화면 다음 강화 바에 뜬다

    public static (string id, string ko)[] Batters, Fills;

    // 도감 (docs/dev/2026-12-15-book.md): 줄 순서대로 모든 붕어빵 (Config.Menu는 지금 지역 것만이라 따로) · 새로 기록한 붕어빵 하나마다 보석
    public static BookDef[] Book;
    public static int BookGem;

    // 첫 실행 약관 (BaseConfig Sub:Legal): 주소가 ""면 '›'를 안 그림 · 판이 저장보다 높으면 약관을 다시 물음
    public static string TermsUrl, PrivacyUrl;
    public static int TermsVersion;
    public static string[] Animals;
    public static Dictionary<string, string> AnimalKo;
    public static Dictionary<string, float> AnimalWeight;   // 나중에 뽑기 확률 (지금은 모두 1)

    static Config() => Reset();

    // 기본값 = 시트를 처음 만들 때의 값 (CSV가 없거나 깨졌을 때 이 값으로 동작)
    public static void Reset()
    {
        Region = FirstRegion; RegionName = "동네 골목";
        DayLength = 120;
        StartMoney = 200;
        StarterMenu = "redbean";
        MoldTotal = 7; MoldStartOpen = 4;
        Reach = "front";
        RackRows = 6; RackStart = 3;
        BagSlots = 3; BagMax = 6;
        CustomerMax = 3; CustomerMaxSmell = 6;
        FirstCustomerDelay = 0.8f; CustomerInterval = 9; CustomerIntervalRandom = 0.3f; CustomerSmellBoost = 0.35f;
        OrderSize = new[] { 55, 30, 12, 3 };
        TwoKinds = 0.25f;
        Stars = new[] { 200, 500, 850 };
        CookDefaultTime = 8;
        NextRegionGoal = 1500; MoveRewardGem = 30;
        Missions = new[]
        {
            new MissionDef("a_redbean", "팥 붕어빵 8개 팔기", "sell", "redbean", 8, 100),
            new MissionDef("a_rack", "진열대에서 3개 팔기", "rack", null, 3, 150),
            new MissionDef("a_custard", "슈크림 붕어빵 8개 팔기", "sell", "custard", 8, 200),
            new MissionDef("a_bag", "봉투로 손님 5명 받기", "bag", null, 5, 250),
            new MissionDef("a_hot", "김 나는 붕어빵 15개 팔기", "hot", null, 15, 300),
            new MissionDef("a_beancream", "팥·슈크림 붕어빵 6개 팔기", "sell", "beancream", 6, 300),
            new MissionDef("a_star3", "별 3개 받은 날 1번", "star3", null, 1, 400),
            new MissionDef("a_cornbean", "옥수수 팥 붕어빵 6개 팔기", "sell", "cornbean", 6, 500),
        };
        Map = new[] { (FirstRegion, "동네 골목"), ("region02_market", "시장"), ("region03_station", "역 앞"), ("region04_ski", "스키장") };
        RegionUpgrades = new Dictionary<string, int> { [FirstRegion] = 13, ["region02_market"] = 34 };
        Outfits = new[]
        {
            new OutfitDef("scarf", "기본 목도리", 0, "start", 0),
            new OutfitDef("apron", "파란 앞치마", 0.05f, "pack", 0),
            new OutfitDef("knithat", "털모자", 0.08f, "gem", 30),
            new OutfitDef("santahat", "산타 모자", 0.12f, "gem", 80),
            new OutfitDef("snowman", "눈사람 옷", 0.2f, "gem", 200),
            new OutfitDef("bungeomask", "붕어빵 탈", 0.15f, "cash", 3300),
        };
        OutfitKeepOnMove = true;
        Shop = new[]
        {
            new ShopDef("starter", "초보자 패키지", "pack", 1500, 300, "apron", true, 0, 600, "fox_starter_pack"),
            new ShopDef("freegem", "광고 보고 보석", "ad", 0, 5, null, false, 3, 0, null),
            new ShopDef("gem_s", "보석 조금", "gems", 1200, 60, null, false, 0, 0, "fox_gem_60"),
            new ShopDef("gem_m", "보석 주머니", "gems", 5900, 330, null, false, 0, 0, "fox_gem_330"),
            new ShopDef("gem_l", "보석 상자", "gems", 11000, 700, null, false, 0, 0, "fox_gem_700"),
            new ShopDef("bungeomask", "붕어빵 탈", "outfit", 3300, 0, "bungeomask", true, 0, 0, "fox_outfit_bungeomask"),
            new ShopDef("noads", "광고 제거", "noads", 4400, 0, null, true, 0, 0, "fox_no_ads"),
        };
        RampEveryDays = 3; RampMaxSteps = 5; RampBigOrder = 4; RampIntervalMul = 0.94f; RampTwoKinds = 0.04f;
        CriticKinds = 2; CriticWarmAt = 0.5f; CriticArriveAfter = 20; CriticPayMul = 2;
        PriceStep = 0.1f; PriceRound = 10; BuyAnyOrder = true;
        WarmCoolTime = 45; WarmBonus = 0.3f; WarmSteamAt = 0.5f; WarmSmellAt = 0.3f;
        TownQueueStart = 3; TownQueueMax = 4; TownQueueGrowEvery = 8; TownMax = 7;
        TownSpawnMin = 2.5f; TownSpawnMax = 4.5f; TownPasserChance = 0.6f; TownBuyChance = 0.5f; TownServeMin = 5; TownServeMax = 8;
        TownPropEvery = 5; TownSitChance = 0.5f; TownSitMin = 6; TownSitMax = 10;
        CaseMax = 12; CaseRate = 0.8f;
        InterstitialEvery = 5; BoostMinutes = 30; BoostFlipDelay = 0.4f; BoostPriceAdd = 0.5f; BoostPerDay = 5; BoostMaxMinutes = 60;
        TipMax = 0.2f; TipFullSec = 3; TipZeroSec = 25;

        BatterCost = new Dictionary<string, int> { ["flour"] = 20, ["corn"] = 30, ["choco"] = 40, ["strawberry"] = 50, ["matcha"] = 50 };
        FillCost = new Dictionary<string, int>
        {
            ["redbean"] = 15, ["custard"] = 20, ["pizza"] = 30, ["chocohazelnut"] = 30, ["banana"] = 25,
            ["strawberry"] = 30, ["matchacream"] = 30, ["yogurt"] = 25, ["creamcheese"] = 30, ["mochi"] = 25,
        };

        MenuIds = new[] { "redbean", "custard", "beancream", "cornbean" };
        Menu = new Dictionary<string, MenuDef>
        {
            ["redbean"] = new MenuDef("flour", new[] { "redbean" }, 100, 6),
            ["custard"] = new MenuDef("flour", new[] { "custard" }, 130, 7),
            ["beancream"] = new MenuDef("flour", new[] { "redbean", "custard" }, 180, 9),
            ["cornbean"] = new MenuDef("corn", new[] { "redbean" }, 160, 8),
        };
        Upgrades = new[]
        {
            new UpgradeDef("p_redbean1", "price", "redbean", 200, 1),
            new UpgradeDef("u_custard", "unlock", "custard", 300, 2),
            new UpgradeDef("rack4", "rack", null, 400, 2),
            new UpgradeDef("slot5", "slot", null, 500, 3),
            new UpgradeDef("p_custard1", "price", "custard", 400, 3),
            new UpgradeDef("u_beancream", "unlock", "beancream", 700, 4),
            new UpgradeDef("p_redbean2", "price", "redbean", 500, 4),
            new UpgradeDef("slot6", "slot", null, 800, 5),
            new UpgradeDef("p_beancream1", "price", "beancream", 700, 5),
            new UpgradeDef("u_cornbean", "unlock", "cornbean", 900, 6),
            new UpgradeDef("rack5", "rack", null, 800, 7),
            new UpgradeDef("p_cornbean1", "price", "cornbean", 800, 7),
            new UpgradeDef("slot7", "slot", null, 1000, 8),
        };

        Book = new[]
        {
            new BookDef("redbean", "팥 붕어빵", "flour", "redbean"), new BookDef("custard", "슈크림 붕어빵", "flour", "custard"),
            new BookDef("cornbean", "옥수수 팥 붕어빵", "corn", "redbean"), new BookDef("chocobana", "초코 바나나 붕어빵", "choco", "banana"),
            new BookDef("beancream", "팥·슈크림 붕어빵", "flour", "redbean", "custard"), new BookDef("berry", "딸기 붕어빵", "strawberry", "strawberry"),
            new BookDef("mochi", "찹쌀떡 붕어빵", "flour", "mochi"), new BookDef("pizza", "피자 붕어빵", "flour", "pizza"),
            new BookDef("beanmochi", "팥·찹쌀떡 붕어빵", "flour", "redbean", "mochi"), new BookDef("matcha", "말차 붕어빵", "matcha", "matchacream"),
            new BookDef("berrycheese", "딸기 크림치즈 붕어빵", "strawberry", "creamcheese"), new BookDef("chocohazel", "초코헤이즐넛 붕어빵", "choco", "chocohazelnut"),
        };
        BookGem = 5;
        TermsUrl = PrivacyUrl = "";
        TermsVersion = 1;

        Batters = new[] { ("flour", "밀가루"), ("corn", "옥수수"), ("choco", "초코"), ("strawberry", "딸기"), ("matcha", "말차") };
        Fills = new[]
        {
            ("redbean", "팥"), ("custard", "슈크림"), ("pizza", "피자"), ("chocohazelnut", "초코헤이즐넛"), ("banana", "바나나"),
            ("strawberry", "딸기"), ("matchacream", "말차크림"), ("yogurt", "요거트 크림"), ("creamcheese", "크림치즈"), ("mochi", "찹쌀떡"),
        };
        Animals = new[] { "rabbit", "bear", "cat" };
        AnimalKo = new Dictionary<string, string> { ["rabbit"] = "토끼", ["bear"] = "곰", ["cat"] = "고양이" };
        AnimalWeight = new Dictionary<string, float> { ["rabbit"] = 1, ["bear"] = 1, ["cat"] = 1 };
    }

    public static string BatterKo(string id) { foreach (var b in Batters) if (b.id == id) return b.ko; return id; }
    public static string FillKo(string id) { foreach (var f in Fills) if (f.id == id) return f.ko; return id; }
}
