// 저장 데이터: 프로토타입 localStorage 'fox-bung-proto-v1'과 같은 키. 2026-12-14부터 돈 · 강화는 지역마다 따로 (regions)
using System;
using System.Collections.Generic;
using System.Linq;

// 한 지역의 가게: 돈 · 산 강화 · 영업일 수(난이도) · 명성 별(지금은 안 씀) · 평론가 합격 · 지역 미션 (받은 수 = 지금 미션 번호 · 지금 미션 진행) · 진열장
[Serializable]
public class RegionSave
{
    public string id;
    public int money;
    public List<string> bought = new List<string>();
    public int days, stars;
    public bool critic;
    public int mission, missionN;
    public List<string> @case = new List<string>();   // 진열장 붕어빵의 메뉴 Key (먼저 들어온 것이 앞)
}

[Serializable]
public class SaveData
{
    public string region = Config.FirstRegion;               // 지금 지역 (앱을 켜면 이 지역으로)
    public List<RegionSave> regions = new List<RegionSave>();   // 가 본 지역
    public int gems;                                          // 보석: 모든 지역이 같이
    public List<string> outfits;                              // 가진 여우 옷 Key (모든 지역이 같이, 처음: start 옷)
    public string outfit;                                     // 입은 옷 Key
    public List<string> shop = new List<string>();            // 상점: 한 번만 사는 상품(once) 중 산 Key (모든 지역이 같이)
    public string freeDay;                                    // 무료 보석(광고)을 센 날 (내 폰 날짜 "yyyy-MM-dd")
    public int freeUsed;                                      // 그날 본 횟수
    public string reach;
    public bool bgm;
    public bool sfx;
    public int tutorial;   // 첫 튜토리얼: 0 안 함 · 10 첫 영업일 끝남(⑩만 남음) · 99 끝 (Tutorial.DayDone · Done)
    public long boostEnd;      // 광고 보상 ×2가 끝나는 시각 (UTC 유닉스 초). 0 = 없음
    public string boostDay;    // 광고 보상을 센 날 (내 폰 날짜 "yyyy-MM-dd")
    public int boostUsed;      // 그날 본 횟수
    public int adDays;         // 전면 광고: 첫 튜토리얼 영업 뒤 마친 영업 수 (모든 지역 합)
    public List<string> book = new List<string>();     // 도감에 기록된 붕어빵 Key (기록한 순서, 모든 지역이 같이)
    public List<string> bookGot = new List<string>();  // 그중 보석을 받은 Key
    public int terms;          // 동의한 약관 판 (0 = 아직)
    public string termsDate;   // 동의한 날 "yyyy-MM-dd"
    public bool push;          // 푸시 알림 받기 (선택)
    public string pushDate;    // 푸시 동의를 바꾼 날
    public string login = "";  // "" 아직 · "guest" · "google" · "apple"
    public string account = "";   // 로그인 계정 번호 (게스트는 빈 값)

    public static SaveData New() => new SaveData { reach = Config.Reach, bgm = true, sfx = true, outfits = new List<string> { Config.StartOutfit }, outfit = Config.StartOutfit };

    public RegionSave Find(string id) => regions?.Find(r => r.id == id);

    // 지금 지역 저장. 처음 가는 지역이면 startMoney로 만듦 → Config가 그 지역 값일 때 부를 것 (Game이 지역을 바꾸면 먼저 다시 읽음)
    public RegionSave Here
    {
        get
        {
            if (regions == null) regions = new List<RegionSave>();
            var r = Find(region);
            if (r == null) regions.Add(r = new RegionSave { id = region, money = Config.StartMoney });
            return r;
        }
    }

    // 지금 지역의 돈 · 산 강화 (예전 저장의 money · bought 자리. 속성이라 JSON에는 regions 안에만)
    public int money { get => Here.money; set => Here.money = value; }
    public List<string> bought { get => Here.bought; set => Here.bought = value; }

    // 예전 저장(지역 없이 money · bought만) → 골목으로
    public void Migrate(int oldMoney, List<string> oldBought)
    {
        region = Config.FirstRegion;
        regions = new List<RegionSave> { new RegionSave { id = region, money = oldMoney, bought = oldBought ?? new List<string>() } };
    }

    // 깨진 값 → 쓸 수 있게만 고침. 모르는 강화 id는 남김. 돈은 재료비로 음수가 될 수 있어 그대로
    public void Sanitize()
    {
        if (regions == null) regions = new List<RegionSave>();
        regions.RemoveAll(r => r == null || string.IsNullOrEmpty(r.id));
        foreach (var r in regions)
        {
            if (r.bought == null) r.bought = new List<string>();
            if (r.@case == null) r.@case = new List<string>();   // 사라진 메뉴 Key는 팔 때 건너뜀
            r.mission = Math.Max(0, r.mission);
            r.missionN = Math.Max(0, r.missionN);
        }
        if (string.IsNullOrEmpty(region)) region = Config.FirstRegion;
        if (reach != "front" && reach != "any") reach = "front";
        // 옷: start 옷은 늘 가짐. 입은 옷이 안 가졌거나 시트에 없으면 start 옷 (사라진 Key는 목록에 남김 — 강화 Key와 같은 규칙)
        if (outfits == null) outfits = new List<string>();
        if (shop == null) shop = new List<string>();   // 모르는 상품 Key는 남김
        freeUsed = Math.Max(0, freeUsed);
        boostUsed = Math.Max(0, boostUsed);
        if (book == null) book = new List<string>();        // 모르는 Key는 남김 (강화 Key와 같은 규칙)
        if (bookGot == null) bookGot = new List<string>();
        bookGot.RemoveAll(k => !book.Contains(k));
        terms = Math.Max(0, terms);
        login ??= "";
        account ??= "";
        adDays = Math.Max(0, adDays);
        long cap = DateTimeOffset.UtcNow.ToUnixTimeSeconds() + Config.BoostMaxMinutes * 60L;
        if (boostEnd > cap) boostEnd = cap;   // 폰 시계를 되돌렸으면 최대 시간까지만
        if (!outfits.Contains(Config.StartOutfit)) outfits.Insert(0, Config.StartOutfit);
        if (!outfits.Contains(outfit) || !Config.Outfits.Any(o => o.Id == outfit)) outfit = Config.StartOutfit;
        if (tutorial == 0 && regions.Any(r => r.bought.Count > 0)) tutorial = Tutorial.Done;   // 튜토리얼 전 저장(테스트하던 사람)에겐 띄우지 않음
    }
}
