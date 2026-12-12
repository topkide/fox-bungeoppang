// 수치는 전부 여기. 프로토타입 index.html의 CONFIG를 이름 · 값 그대로 옮김 (UnityEngine 없이 테스트하려고 순수 C#)
using System.Collections.Generic;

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
    public UpgradeDef(string id, string kind, string menu, int cost) { Id = id; Kind = kind; Menu = menu; Cost = cost; }
}

#if UNITY_5_3_OR_NEWER
[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]   // 읽기 전용 수치라 Play마다 비울 것 없음 (테스트는 유니티 없이 컴파일)
#endif
public static class Config
{
    public const int DayLength = 120;                  // 하루 영업 시간(초)
    public const int MoldTotal = 8, MoldStartOpen = 4; // 동네 골목: 8칸 중 4칸 열고 시작
    public const string Reach = "front";               // front = 앞쪽 3칸만 탭 / any = 아무 칸 (설정에서 바꿈)

    // 지금 지역과 지역별 배경음악 (docs/dev/2026-12-12-bgm-region01-alley.md). 지역 이동이 생기면 Region은 저장 데이터로 옮김
    public const string Region = "region01_alley";
    public static readonly Dictionary<string, string> RegionBgm = new Dictionary<string, string>
    {
        ["region01_alley"] = "audio/bgm/bgm_region01_alley",   // 시장 · 역 앞 · 스키장은 곡이 정해지면 추가
    };
    public const float CookDefaultTime = 8;            // 메뉴에 없는 조합의 굽는 시간(초, 앞면+뒷면). 타는 것 없음

    // 온기: 다 식는 시간(초), 온기 보너스 최대 +30%, 김이 나는 온기, 냄새가 나는 온기
    public const float WarmCoolTime = 45, WarmBonus = 0.3f, WarmSteamAt = 0.5f, WarmSmellAt = 0.3f;

    // 손님: 인내심 없음(받을 때까지 기다림). 따끈한 진열 붕어빵 1개마다 35% 더 자주(최대 6개분)
    public const int CustomerMax = 3;
    public const float CustomerInterval = 9, CustomerSmellBoost = 0.35f;
    public const int CustomerMaxSmell = 6;
    public static readonly int[] OrderSize = { 50, 30, 15, 5 };   // 한 손님 주문 개수 1·2·3·4개 확률(%)
    public const float TwoKinds = 0.35f;                           // 2개 이상 주문할 때 두 종류로 나눠 주문할 확률

    public const int RackStart = 3;                    // 진열대 한 줄(같은 붕어빵)에 놓을 수 있는 개수, '진열대' 강화마다 +1
    public const int BagMax = 6, BagSlots = 3;         // 봉투 하나에 넣을 수 있는 개수, 하단 바 봉투 자리 수
    public const int StartMoney = 200;                 // 처음 시작 돈(창업 자금). 첫날 재료비를 낼 수 있게

    // 재료비: 반죽을 붓거나 부재료를 넣는 순간 바로 빠짐. 메뉴 가격의 약 30%
    public static readonly Dictionary<string, int> BatterCost = new Dictionary<string, int>
        { ["flour"] = 20, ["corn"] = 30, ["choco"] = 40, ["strawberry"] = 50, ["matcha"] = 50 };
    public static readonly Dictionary<string, int> FillCost = new Dictionary<string, int>
    {
        ["redbean"] = 15, ["custard"] = 20, ["pizza"] = 30, ["chocohazelnut"] = 30, ["banana"] = 25,
        ["strawberry"] = 30, ["matchacream"] = 30, ["yogurt"] = 25, ["creamcheese"] = 30, ["mochi"] = 25,
    };

    public static readonly int[] Stars = { 200, 500, 850 };   // 하루 순이익(매출 - 재료비) 별 기준
    public const float PriceStep = 0.1f;                      // 가격 강화 1단계 +10%

    // 반죽 + 부재료(최대 2) + 기본 가격 + 굽는 시간. 높은 붕어빵일수록 오래. redbean은 처음부터 열림
    public static readonly string[] MenuIds = { "redbean", "custard", "cornbean", "chocobana", "beancream", "berry" };
    public static readonly Dictionary<string, MenuDef> Menu = new Dictionary<string, MenuDef>
    {
        ["redbean"] = new MenuDef("flour", new[] { "redbean" }, 100, 6),
        ["custard"] = new MenuDef("flour", new[] { "custard" }, 130, 7),
        ["cornbean"] = new MenuDef("corn", new[] { "redbean" }, 150, 8),
        ["chocobana"] = new MenuDef("choco", new[] { "banana" }, 180, 10),
        ["beancream"] = new MenuDef("flour", new[] { "redbean", "custard" }, 220, 12),
        ["berry"] = new MenuDef("strawberry", new[] { "strawberry" }, 240, 14),
    };

    // 이 순서대로 메인 화면 다음 강화 바에 뜬다
    public static readonly UpgradeDef[] Upgrades =
    {
        new UpgradeDef("p_redbean1", "price", "redbean", 200),
        new UpgradeDef("u_custard", "unlock", "custard", 400),
        new UpgradeDef("rack4", "rack", null, 450),
        new UpgradeDef("slot5", "slot", null, 600),
        new UpgradeDef("p_custard1", "price", "custard", 500),
        new UpgradeDef("u_cornbean", "unlock", "cornbean", 800),
        new UpgradeDef("p_redbean2", "price", "redbean", 700),
        new UpgradeDef("slot6", "slot", null, 1200),
        new UpgradeDef("rack5", "rack", null, 1300),
        new UpgradeDef("u_chocobana", "unlock", "chocobana", 1500),
        new UpgradeDef("p_cornbean1", "price", "cornbean", 1100),
        new UpgradeDef("u_beancream", "unlock", "beancream", 2000),
        new UpgradeDef("slot7", "slot", null, 2500),
        new UpgradeDef("rack6", "rack", null, 2800),
        new UpgradeDef("u_berry", "unlock", "berry", 3000),
        new UpgradeDef("p_chocobana1", "price", "chocobana", 2600),
        new UpgradeDef("slot8", "slot", null, 4000),
    };

    public static readonly (string id, string ko)[] Batters =
        { ("flour", "밀가루"), ("corn", "옥수수"), ("choco", "초코"), ("strawberry", "딸기"), ("matcha", "말차") };
    public static readonly (string id, string ko)[] Fills =
    {
        ("redbean", "팥"), ("custard", "슈크림"), ("pizza", "피자"), ("chocohazelnut", "초코헤이즐넛"), ("banana", "바나나"),
        ("strawberry", "딸기"), ("matchacream", "말차크림"), ("yogurt", "요거트 크림"), ("creamcheese", "크림치즈"), ("mochi", "찹쌀떡"),
    };
    public static readonly string[] Animals = { "rabbit", "bear", "cat" };
    public static readonly Dictionary<string, string> AnimalKo = new Dictionary<string, string>
        { ["rabbit"] = "토끼", ["bear"] = "곰", ["cat"] = "고양이" };

    public static string BatterKo(string id) { foreach (var b in Batters) if (b.id == id) return b.ko; return id; }
    public static string FillKo(string id) { foreach (var f in Fills) if (f.id == id) return f.ko; return id; }
}
