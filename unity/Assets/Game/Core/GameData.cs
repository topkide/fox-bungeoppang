// 구글 시트 탭 CSV 묶음 → 검사 → Config (docs/dev/2026-12-13-google-sheet-import.md 5 · 7절). UnityEngine 없이 테스트
// 오류가 하나라도 있으면 Apply하지 않음 (불러오기는 아무 파일도 저장하지 않고, 게임은 기본값으로)
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

#if UNITY_5_3_OR_NEWER
[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]   // 읽기 전용 표뿐
#endif
public class GameData
{
    public static readonly string[] NumberTabs = { "BaseConfig", "Menu", "Ingredient", "Upgrade", "Mission", "Customer", "Outfit", "Shop" };
    public static readonly string[] ResourceTabs = { "Setting", "Bungeoppang", "Ingredient", "Customer", "Fox", "Background", "Sound" };
    public static readonly string[] SfxKeys = { "tap", "pour", "plop", "lid", "flip", "done", "takeout", "coin", "trash", "customer", "print", "stamp", "dayend", "bag", "fold" };
    static readonly string[] UpgradeKinds = { "price", "unlock", "rack", "slot" };
    public static readonly string[] MissionKinds = { "sell", "rack", "hot", "bag", "mix", "star3", "profit" };
    static readonly string[] SkipCols = { "No", "설명", "비고", "Image" };   // 바뀐 값 목록에서 빼는 열

    public readonly List<string> Errors = new List<string>(), Warnings = new List<string>();
    public GameRes Res;
    public string Region;   // 지금 지역 칸 제목 (Alley)

    readonly List<SheetSection> sections = new List<SheetSection>();
    readonly List<Action> sets = new List<Action>();   // 검사를 통과하면 Apply가 차례로 Config에 넣음
    readonly List<string> upgradeKeys = new List<string>(), batters = new List<string>(), fills = new List<string>(), animals = new List<string>();
    string regionId;

    // exists(유니티 프로젝트 기준 파일 경로): 에디터 불러오기에서만 (게임 안에서는 null = 파일 검사 안 함)
    public static GameData Read(IDictionary<string, string> numbers, IDictionary<string, string> resources, Func<string, bool> exists = null)
    {
        var g = new GameData();
        var tabs = new Dictionary<string, List<SheetSection>>();
        foreach (var t in NumberTabs)
        {
            if (numbers == null || !numbers.TryGetValue(t, out var csv) || csv == null) { g.Errors.Add($"수치 테이블: {t} 탭 없음"); continue; }
            var ss = SheetCsv.Sections(t, csv);
            foreach (var dup in ss.GroupBy(s => s.Title).Where(x => x.Count() > 1)) g.Errors.Add($"{t} / {dup.Key}: 같은 칸 제목(Sub:{dup.Key})이 두 번");
            tabs[t] = ss;
            g.sections.AddRange(ss);
        }
        if (g.Errors.Count == 0) g.ReadNumbers(tabs);
        g.Res = GameRes.Read(resources ?? new Dictionary<string, string>());
        g.Errors.AddRange(g.Res.Errors);
        g.sections.AddRange(g.Res.Sections);
        if (g.Errors.Count == 0) g.CheckResources(exists);
        return g;
    }

    public void Apply()
    {
        if (Errors.Count > 0) throw new InvalidOperationException("오류가 있는 시트는 적용하지 않음: " + Errors[0]);
        Config.Reset();
        foreach (var s in sets) s();
        GameRes.Current = Res;
    }

    // ── 수치 테이블 ──────────────────────────────────────────────

    void ReadNumbers(Dictionary<string, List<SheetSection>> tabs)
    {
        // 지역 칸: regionId 값이 지금 지역인 BaseConfig 칸의 제목 (Menu · Upgrade · Customer도 같은 제목 칸을 읽음)
        var region = tabs["BaseConfig"].FirstOrDefault(s => s.Has("Key") && s.Has("Value") && s.Rows.Any(r => s.Get(r, "Key") == "regionId" && s.Get(r, "Value") == Config.Region));
        if (region == null) { Errors.Add($"BaseConfig: regionId가 {Config.Region}인 칸이 없음"); return; }
        Region = region.Title;

        ReadRegion(region);
        var rule = Sec(tabs, "BaseConfig", "UpgradeRule");
        if (Values(rule) is var ur && ur != null)
        {
            Flt(rule, ur, "priceStep", v => Config.PriceStep = v);
            var round = Int(rule, ur, "priceRound", v => Config.PriceRound = v);
            if (round <= 0) Errors.Add($"{rule.Name} / priceRound: 0보다 커야 함");
            Bool(rule, ur, "buyAnyOrder", v => Config.BuyAnyOrder = v);
        }
        var warm = Sec(tabs, "BaseConfig", "Warm");
        if (Values(warm) is var w && w != null)
        {
            Flt(warm, w, "warmCoolTime", v => Config.WarmCoolTime = v);
            Flt(warm, w, "warmBonus", v => Config.WarmBonus = v);
            Flt(warm, w, "warmSteamAt", v => Config.WarmSteamAt = v);
            Flt(warm, w, "warmSmellAt", v => Config.WarmSmellAt = v);
        }
        var town = Sec(tabs, "BaseConfig", "Town");
        if (Values(town) is var tw && tw != null)
        {
            Int(town, tw, "townQueueStart", v => Config.TownQueueStart = v);
            Int(town, tw, "townQueueMax", v => Config.TownQueueMax = v);
            if (Int(town, tw, "townQueueGrowEvery", v => Config.TownQueueGrowEvery = v) <= 0) Errors.Add($"{town.Name} / townQueueGrowEvery: 0보다 커야 함");   // 줄 길이 계산에서 나눔
            Int(town, tw, "townMax", v => Config.TownMax = v);
            Flt(town, tw, "townSpawnMin", v => Config.TownSpawnMin = v);
            Flt(town, tw, "townSpawnMax", v => Config.TownSpawnMax = v);
            Flt(town, tw, "townPasserChance", v => Config.TownPasserChance = v);
            Flt(town, tw, "townBuyChance", v => Config.TownBuyChance = v);
            Flt(town, tw, "townServeMin", v => Config.TownServeMin = v);
            Flt(town, tw, "townServeMax", v => Config.TownServeMax = v);
            if (Int(town, tw, "townPropEvery", v => Config.TownPropEvery = v) <= 0) Errors.Add($"{town.Name} / townPropEvery: 0보다 커야 함");   // 구조물 수 계산에서 나눔
            Flt(town, tw, "townSitChance", v => Config.TownSitChance = v);
            Flt(town, tw, "townSitMin", v => Config.TownSitMin = v);
            Flt(town, tw, "townSitMax", v => Config.TownSitMax = v);
        }
        var cs = Sec(tabs, "BaseConfig", "Case");
        if (Values(cs) is var cv && cv != null)
        {
            if (Int(cs, cv, "caseMax", v => Config.CaseMax = v) < 0) Errors.Add($"{cs.Name} / caseMax: 0 이상이어야 함");
            if (Flt(cs, cv, "caseRate", v => Config.CaseRate = v) is float rate && (rate <= 0 || rate > 1)) Errors.Add($"{cs.Name} / caseRate: 0보다 크고 1 이하여야 함 ({rate})");
        }
        ReadAds(tabs);
        var bk = tabs["BaseConfig"].FirstOrDefault(x => x.Title == "Book");   // 없으면 기본값 5
        if (Values(bk) is Dictionary<string, string> bv && bv.ContainsKey("bookGem") && Int(bk, bv, "bookGem", x => Config.BookGem = x) < 0) Errors.Add($"{bk.Name} / bookGem: 0 이상이어야 함");
        var tp = tabs["BaseConfig"].FirstOrDefault(x => x.Title == "Tip");   // 없으면 기본값 (0.2 · 3 · 25)
        if (Values(tp) is Dictionary<string, string> tv)
        {
            if (tv.ContainsKey("tipMax") && Flt(tp, tv, "tipMax", x => Config.TipMax = x) < 0) Errors.Add($"{tp.Name} / tipMax: 0 이상이어야 함");
            float full = tv.ContainsKey("tipFullSec") ? Flt(tp, tv, "tipFullSec", x => Config.TipFullSec = x) ?? Config.TipFullSec : Config.TipFullSec;
            float zero = tv.ContainsKey("tipZeroSec") ? Flt(tp, tv, "tipZeroSec", x => Config.TipZeroSec = x) ?? Config.TipZeroSec : Config.TipZeroSec;
            if (full < 0 || full >= zero) Errors.Add($"{tp.Name} / tipFullSec · tipZeroSec: 0 ≤ tipFullSec < tipZeroSec 이어야 함 ({full} · {zero})");   // 사이 길이로 나눔
        }
        var lg = tabs["BaseConfig"].FirstOrDefault(x => x.Title == "Legal");   // 없으면 주소 없음 · 판 1
        if (Values(lg) is Dictionary<string, string> lv)
        {
            if (lv.TryGetValue("termsUrl", out var tu)) sets.Add(() => Config.TermsUrl = SheetCsv.None(tu) ? "" : tu);   // '-' = 아직 없음
            if (lv.TryGetValue("privacyUrl", out var pu)) sets.Add(() => Config.PrivacyUrl = SheetCsv.None(pu) ? "" : pu);
            if (lv.ContainsKey("termsVersion") && Int(lg, lv, "termsVersion", x => Config.TermsVersion = x) < 1) Errors.Add($"{lg.Name} / termsVersion: 1 이상이어야 함");
        }
        var ramp = Sec(tabs, "BaseConfig", "Ramp");
        if (Values(ramp) is var rp && rp != null)
        {
            if (Int(ramp, rp, "rampEveryDays", v => Config.RampEveryDays = v) <= 0) Errors.Add($"{ramp.Name} / rampEveryDays: 0보다 커야 함");   // 영업일 수를 나눔
            Int(ramp, rp, "rampMaxSteps", v => Config.RampMaxSteps = v);
            Flt(ramp, rp, "rampIntervalMul", v => Config.RampIntervalMul = v);
            Int(ramp, rp, "rampBigOrder", v => Config.RampBigOrder = v);
            Flt(ramp, rp, "rampTwoKinds", v => Config.RampTwoKinds = v);
        }
        var critic = Sec(tabs, "BaseConfig", "Critic");
        if (Values(critic) is var cr && cr != null)
        {
            Flt(critic, cr, "criticWarmAt", v => Config.CriticWarmAt = v);
            Flt(critic, cr, "criticArriveAfter", v => Config.CriticArriveAfter = v);
            Flt(critic, cr, "criticPayMul", v => Config.CriticPayMul = v);
        }
        ReadMap(tabs);
        var outfitRule = Sec(tabs, "BaseConfig", "OutfitRule");
        if (Values(outfitRule) is var orl && orl != null)
        {
            if (Bool(outfitRule, orl, "outfitStack", null) == true) Warnings.Add($"{outfitRule.Name} / outfitStack: TRUE지만 겹쳐 입기는 아직 없음 → 한 벌만 입음");
            Bool(outfitRule, orl, "outfitKeepOnMove", v => Config.OutfitKeepOnMove = v);
        }

        ReadIngredients(tabs);
        var menus = ReadMenus(tabs, out var unlockBy);
        ReadUpgrades(tabs, menus);
        ReadMissions(tabs, menus);
        foreach (var (key, by) in unlockBy)
        {
            if (by == "start") { if (key != starter) Errors.Add($"Menu / {Region} / {key}: UnlockBy가 start인데 starterMenu({starter})가 아님"); }
            else if (!upgrades.Any(u => u.Id == by)) Errors.Add($"Menu / {Region} / {key}: UnlockBy {by}이(가) start도 아니고 Upgrade Key도 아님");
            else if (!upgrades.Any(u => u.Id == by && u.Kind == "unlock" && u.Menu == key)) Errors.Add($"Menu / {Region} / {key}: UnlockBy {by}이(가) 이 붕어빵을 여는(unlock) 강화가 아님");
        }
        if (starter != null && !menus.Contains(starter)) Errors.Add($"BaseConfig / {Region} / starterMenu: {starter}이(가) Menu / {Region}에 없음");
        ReadCustomers(tabs);
        ReadOutfits(tabs);
        ReadShop(tabs);
    }

    string starter;
    readonly List<UpgradeDef> upgrades = new List<UpgradeDef>();
    const int MaxMold = 12;   // docs/design-spec.md 원형 틀 조각: 13칸부터는 원판을 키워야 함

    // 지도 (Sub:Map 순서) + 수치 칸이 있는 지역 (BaseConfig에 그 regionId 칸) → 강화 수. 칸이 없는 지역은 '준비 중'
    void ReadMap(Dictionary<string, List<SheetSection>> tabs)
    {
        var s = Sec(tabs, "BaseConfig", "Map");
        if (s == null || !Cols(s, "Key", "Value")) return;
        var map = ByKey(s).Select(x => (x.key, s.Get(x.row, "Value"))).ToArray();
        var ready = new Dictionary<string, int>();
        foreach (var sec in tabs["BaseConfig"].Where(x => x.Has("Key") && x.Has("Value")))
        {
            var id = sec.Rows.Where(r => sec.Get(r, "Key") == "regionId").Select(r => sec.Get(r, "Value")).FirstOrDefault();
            if (id == null) continue;
            if (!map.Any(m => m.Item1 == id)) Errors.Add($"{sec.Name} / regionId: {id}이(가) BaseConfig / Map에 없음 (지도로 갈 수 없음)");
            var up = tabs["Upgrade"].FirstOrDefault(x => x.Title == sec.Title);
            ready[id] = up == null || !up.Has("Key") ? 0 : up.Rows.Count(r => up.Get(r, "Key") != "");
        }
        sets.Add(() => { Config.Map = map; Config.RegionUpgrades = ready; });
    }

    void ReadRegion(SheetSection s)
    {
        var v = Values(s);
        if (v == null) return;
        regionId = Txt(s, v, "regionId", x => Config.Region = x);
        Txt(s, v, "regionName", x => Config.RegionName = x);
        Int(s, v, "dayLength", x => Config.DayLength = x);
        Int(s, v, "startMoney", x => Config.StartMoney = x);
        starter = Txt(s, v, "starterMenu", x => Config.StarterMenu = x);
        var open = Int(s, v, "moldStartSlots", x => Config.MoldStartOpen = x);
        var max = Int(s, v, "moldMaxSlots", x => Config.MoldTotal = x);
        var reach = Txt(s, v, "moldReach", x => Config.Reach = x);
        var rows = Int(s, v, "rackRows", x => Config.RackRows = x);
        Int(s, v, "rackStartPerRow", x => Config.RackStart = x);
        var bags = Int(s, v, "bagSlots", x => Config.BagSlots = x);
        Int(s, v, "bagMax", x => Config.BagMax = x);
        var cust = Int(s, v, "customerMax", x => Config.CustomerMax = x);
        Flt(s, v, "firstCustomerDelay", x => Config.FirstCustomerDelay = x);
        Flt(s, v, "customerInterval", x => Config.CustomerInterval = x);
        Flt(s, v, "customerIntervalRandom", x => Config.CustomerIntervalRandom = x);
        Flt(s, v, "smellBoost", x => Config.CustomerSmellBoost = x);
        Int(s, v, "smellMax", x => Config.CustomerMaxSmell = x);
        var oMin = Int(s, v, "orderMin", null);
        var oMax = Int(s, v, "orderMax", null);
        Flt(s, v, "twoKindsChance", x => Config.TwoKinds = x);
        var st = new[] { Int(s, v, "star1Profit", null), Int(s, v, "star2Profit", null), Int(s, v, "star3Profit", null) };
        Int(s, v, "nextRegionGoal", x => Config.NextRegionGoal = x);
        if (Int(s, v, "criticKinds", x => Config.CriticKinds = x) <= 0) Errors.Add($"{s.Name} / criticKinds: 0보다 커야 함");
        Int(s, v, "moveRewardGem", x => Config.MoveRewardGem = x);
        Flt(s, v, "cookDefaultTime", x => Config.CookDefaultTime = x);

        // orderWeight1~N → OrderSize (1개부터 차례로)
        var weights = v.Keys.Select(k => Regex.Match(k, @"^orderWeight(\d+)$")).Where(m => m.Success)
            .OrderBy(m => int.Parse(m.Groups[1].Value)).Select(m => Int(s, v, m.Value, null)).ToList();
        if (oMin != null && oMin != 1) Errors.Add($"{s.Name} / orderMin: 1이어야 함 (지금 {oMin})");
        if (oMin != null && oMax != null && weights.Count != oMax - oMin + 1)
            Errors.Add($"{s.Name} / orderWeight: 개수({weights.Count})가 orderMax − orderMin + 1({oMax - oMin + 1})과 다름");
        else if (weights.All(x => x != null)) { var ws = weights.Select(x => x.Value).ToArray(); sets.Add(() => Config.OrderSize = ws); }

        if (st.All(x => x != null))
        {
            if (!(st[0] < st[1] && st[1] < st[2])) Errors.Add($"{s.Name} / star1Profit · star2Profit · star3Profit: star1 < star2 < star3이어야 함 ({st[0]} · {st[1]} · {st[2]})");
            var stars = st.Select(x => x.Value).ToArray();
            sets.Add(() => Config.Stars = stars);
        }
        if (open > max) Errors.Add($"{s.Name} / moldStartSlots: moldMaxSlots({max})보다 큼 ({open})");
        if (max > MaxMold) Errors.Add($"{s.Name} / moldMaxSlots: {MaxMold}보다 큼 ({max}). 원판 그림이 {MaxMold}칸까지 (더 많으면 큰 원판이 필요)");
        if (rows > Day.ShelfX.Length) Errors.Add($"{s.Name} / rackRows: {Day.ShelfX.Length}보다 큼 ({rows}). 진열대 줄 자리가 {Day.ShelfX.Length}개");
        if (bags > Day.BagX.Length) Errors.Add($"{s.Name} / bagSlots: {Day.BagX.Length}보다 큼 ({bags}). 봉투 자리가 {Day.BagX.Length}개");
        if (cust > Day.CustX.Length) Errors.Add($"{s.Name} / customerMax: {Day.CustX.Length}보다 큼 ({cust}). 손님 자리가 {Day.CustX.Length}개");
        if (reach != null && reach != "front" && reach != "any") Errors.Add($"{s.Name} / moldReach: front 또는 any여야 함 ({reach})");
    }

    void ReadIngredients(Dictionary<string, List<SheetSection>> tabs)
    {
        (string, string)[] Load(SheetSection s, List<string> ids, Dictionary<string, int> cost)
        {
            if (s == null || !Cols(s, "Key", "Name", "Cost")) return null;
            var list = new List<(string, string)>();
            foreach (var (key, r) in ByKey(s))
            {
                var c = Num(s, key, "Cost", s.Get(r, "Cost"), true);
                if (c != null) cost[key] = (int)c;
                ids.Add(key);
                list.Add((key, s.Get(r, "Name")));
            }
            return list.ToArray();
        }
        var bc = new Dictionary<string, int>();
        var fc = new Dictionary<string, int>();
        var b = Load(Sec(tabs, "Ingredient", "Batter"), batters, bc);
        var f = Load(Sec(tabs, "Ingredient", "Fill"), fills, fc);
        if (b != null) sets.Add(() => { Config.Batters = b; Config.BatterCost = bc; });
        if (f != null) sets.Add(() => { Config.Fills = f; Config.FillCost = fc; });
    }

    // Sub:Menu (붕어빵 정의) + 지역 칸 (가격 · 굽는 시간). 지역 칸에 없는 붕어빵은 이 지역에서 안 팖
    List<string> ReadMenus(Dictionary<string, List<SheetSection>> tabs, out List<(string key, string by)> unlockBy)
    {
        unlockBy = new List<(string, string)>();
        var ids = new List<string>();
        var def = Sec(tabs, "Menu", "Menu");
        var reg = Sec(tabs, "Menu", Region);
        if (def == null || reg == null || !Cols(def, "Key", "Name", "Batter", "Fill1", "Fill2") || !Cols(reg, "Key", "Price", "Time", "UnlockBy")) return ids;
        var rows = ByKey(def);
        var defs = rows.ToDictionary(x => x.key, x => x.row);
        var book = rows.Select(x => new BookDef(x.key, def.Get(x.row, "Name"), def.Get(x.row, "Batter"),
            new[] { def.Get(x.row, "Fill1"), def.Get(x.row, "Fill2") }.Where(f => !SheetCsv.None(f)).ToArray())).ToArray();
        sets.Add(() => Config.Book = book);
        var menu = new Dictionary<string, MenuDef>();
        foreach (var (key, d) in defs)
        {
            var bt = def.Get(d, "Batter");
            if (!batters.Contains(bt)) Errors.Add($"{def.Name} / {key}: Batter {bt}이(가) Ingredient / Batter에 없음");
            var fl = new[] { def.Get(d, "Fill1"), def.Get(d, "Fill2") }.Where(x => !SheetCsv.None(x)).ToArray();
            if (SheetCsv.None(def.Get(d, "Fill1"))) Errors.Add($"{def.Name} / {key}: Fill1이 비어 있음");
            foreach (var x in fl.Where(x => !fills.Contains(x))) Errors.Add($"{def.Name} / {key}: Fill {x}이(가) Ingredient / Fill에 없음");
        }
        foreach (var (key, r) in ByKey(reg))
        {
            if (!defs.TryGetValue(key, out var d)) { Errors.Add($"{reg.Name} / {key}: Menu / Menu에 없는 붕어빵"); continue; }
            var price = Num(reg, key, "Price", reg.Get(r, "Price"), true);
            var time = Num(reg, key, "Time", reg.Get(r, "Time"), false);
            unlockBy.Add((key, reg.Get(r, "UnlockBy")));
            ids.Add(key);
            if (price == null || time == null) continue;
            var fl = new[] { def.Get(d, "Fill1"), def.Get(d, "Fill2") }.Where(x => !SheetCsv.None(x)).ToArray();
            menu[key] = new MenuDef(def.Get(d, "Batter"), fl, (int)price, (float)time);
        }
        var order = ids.ToArray();
        sets.Add(() => { Config.MenuIds = order; Config.Menu = menu; });
        return ids;
    }

    void ReadUpgrades(Dictionary<string, List<SheetSection>> tabs, List<string> menus)
    {
        var s = Sec(tabs, "Upgrade", Region);
        if (s == null || !Cols(s, "Key", "Type", "Target", "Cost")) return;
        foreach (var (key, r) in ByKey(s))   // 줄 순서 = 다음 강화 바 순서
        {
            upgradeKeys.Add(key);
            var kind = s.Get(r, "Type");
            var target = SheetCsv.None(s.Get(r, "Target")) ? null : s.Get(r, "Target");
            var cost = Num(s, key, "Cost", s.Get(r, "Cost"), true);
            var lv = !s.Has("Lv") || SheetCsv.None(s.Get(r, "Lv")) ? 1 : Num(s, key, "Lv", s.Get(r, "Lv"), true);   // 빈 칸 = 처음부터
            if (lv < 1) Errors.Add($"{s.Name} / {key} / Lv: 1보다 작음 ({lv})");
            if (!UpgradeKinds.Contains(kind)) Errors.Add($"{s.Name} / {key}: Type {kind}이(가) price · unlock · rack · slot이 아님");
            else if ((kind == "price" || kind == "unlock") && !menus.Contains(target)) Errors.Add($"{s.Name} / {key}: Target {target ?? "-"}이(가) Menu / {Region}에 없음");
            if (cost != null && lv != null) upgrades.Add(new UpgradeDef(key, kind, kind == "price" || kind == "unlock" ? target : null, (int)cost, (int)lv));
        }
        var arr = upgrades.ToArray();
        sets.Add(() => Config.Upgrades = arr);
    }

    // Mission 지역 칸 (줄 순서 = 미션 순서). 칸이 없으면 미션 0개 (다음 지역 조건의 미션 줄은 바로 채워짐)
    void ReadMissions(Dictionary<string, List<SheetSection>> tabs, List<string> menus)
    {
        var list = new List<MissionDef>();
        var s = tabs["Mission"].FirstOrDefault(x => x.Title == Region);
        if (s != null && Cols(s, "Key", "Name", "Type", "Target", "Count", "Reward"))
            foreach (var (key, r) in ByKey(s))
            {
                var type = s.Get(r, "Type");
                var target = SheetCsv.None(s.Get(r, "Target")) ? null : s.Get(r, "Target");
                var count = Num(s, key, "Count", s.Get(r, "Count"), true);
                var reward = Num(s, key, "Reward", s.Get(r, "Reward"), true);
                if (!MissionKinds.Contains(type)) Errors.Add($"{s.Name} / {key}: Type {type}이(가) {string.Join(" · ", MissionKinds)} 중 하나가 아님");
                else if (type == "sell" && !menus.Contains(target)) Errors.Add($"{s.Name} / {key}: Target {target ?? "-"}이(가) Menu / {Region}에 없음");
                else if (type != "sell" && target != null) Errors.Add($"{s.Name} / {key}: Target은 sell만 씀, {type}은 - ({target})");
                if (count != null && count <= 0) Errors.Add($"{s.Name} / {key} / Count: 0보다 커야 함 ({count})");
                if (reward != null && reward < 0) Errors.Add($"{s.Name} / {key} / Reward: 0보다 작음 ({reward})");
                if (s.Has("Lv") && SheetCsv.TryNum(s.Get(r, "Lv"), out var lv) && lv != list.Count + 2)   // 사람이 보는 값: 받으면 오르는 레벨
                    Warnings.Add($"{s.Name} / {key} / Lv: {list.Count + 1}번째 미션이라 {list.Count + 2}이어야 함 ({lv})");
                if (count != null && reward != null) list.Add(new MissionDef(key, s.Get(r, "Name"), type, target, (int)count, (int)reward));
            }
        var arr = list.ToArray();
        sets.Add(() => Config.Missions = arr);
    }

    void ReadCustomers(Dictionary<string, List<SheetSection>> tabs)
    {
        var s = Sec(tabs, "Customer", Region);
        if (s == null || !Cols(s, "Key", "Name", "Weight")) return;
        var ko = new Dictionary<string, string>();
        var weight = new Dictionary<string, float>();
        foreach (var (key, r) in ByKey(s))
        {
            animals.Add(key);
            ko[key] = s.Get(r, "Name");
            var wv = Num(s, key, "Weight", s.Get(r, "Weight"), false);
            if (wv != null) weight[key] = (float)wv;
        }
        var arr = animals.ToArray();
        sets.Add(() => { Config.Animals = arr; Config.AnimalKo = ko; Config.AnimalWeight = weight; });
    }

    // Outfit (줄 순서 = 꾸미기 칸 순서). start 옷이 정확히 하나, gem · cash는 값이 있어야 함
    static readonly string[] PriceTypes = { "start", "gem", "cash", "pack" };
    readonly List<string> outfitKeys = new List<string>(), shopGems = new List<string>();

    void ReadOutfits(Dictionary<string, List<SheetSection>> tabs)
    {
        var s = Sec(tabs, "Outfit", "Outfit");
        if (s == null || !Cols(s, "Key", "Name", "Bonus", "PriceType", "Price")) return;
        var list = new List<OutfitDef>();
        foreach (var (key, r) in ByKey(s))
        {
            outfitKeys.Add(key);
            var type = s.Get(r, "PriceType");
            var bonus = Num(s, key, "Bonus", s.Get(r, "Bonus"), false);
            if (bonus < 0) Errors.Add($"{s.Name} / {key} / Bonus: 0보다 작음 ({bonus})");
            double? price = 0;
            if (!PriceTypes.Contains(type)) Errors.Add($"{s.Name} / {key} / PriceType: {string.Join(" · ", PriceTypes)} 중 하나가 아님 ({type})");
            else if (type == "gem" || type == "cash")
            {
                price = Num(s, key, "Price", s.Get(r, "Price"), true);
                if (price <= 0) Errors.Add($"{s.Name} / {key} / Price: {type}은 0보다 커야 함 ({price})");
            }
            if (bonus != null && price != null) list.Add(new OutfitDef(key, s.Get(r, "Name"), (float)bonus, type, (int)price));
        }
        var starts = list.Count(o => o.PriceType == "start");
        if (starts != 1) Errors.Add($"{s.Name}: PriceType start인 옷(처음 입는 옷)이 정확히 하나여야 함 ({starts}개)");
        var arr = list.ToArray();
        sets.Add(() => Config.Outfits = arr);
    }

    // Shop (줄 순서 = 상점 목록 순서). ad는 Price 0, 나머지는 원 > 0. Outfit은 Outfit 탭 Key (outfit 상품은 꼭). noads는 한 줄만
    static readonly string[] ShopTypes = { "pack", "gems", "outfit", "noads", "ad" };

    void ReadShop(Dictionary<string, List<SheetSection>> tabs)
    {
        var s = Sec(tabs, "Shop", "Shop");
        if (s == null || !Cols(s, "Key", "Name", "Type", "Price", "Gems", "Outfit", "Limit", "Tag", "StoreId")) return;
        var list = new List<ShopDef>();
        foreach (var (key, r) in ByKey(s))
        {
            string type = s.Get(r, "Type"), outfit = s.Get(r, "Outfit"), limit = s.Get(r, "Limit"), tag = s.Get(r, "Tag"), at = $"{s.Name} / {key}";
            bool ok = true;
            if (!ShopTypes.Contains(type)) { Errors.Add($"{at} / Type: {string.Join(" · ", ShopTypes)} 중 하나가 아님 ({type})"); ok = false; }
            var price = Num(s, key, "Price", s.Get(r, "Price"), true);
            if (price != null && type == "ad" && price != 0) Errors.Add($"{at} / Price: ad는 0이어야 함 ({price})");
            if (price != null && type != "ad" && price <= 0) Errors.Add($"{at} / Price: 0보다 큰 원이어야 함 ({price})");
            var gems = Num(s, key, "Gems", s.Get(r, "Gems"), true);
            if (gems < 0) Errors.Add($"{at} / Gems: 0보다 작음 ({gems})");
            if (SheetCsv.None(outfit)) { outfit = null; if (type == "outfit") Errors.Add($"{at} / Outfit: outfit 상품인데 옷 Key가 없음"); }
            else if (!outfitKeys.Contains(outfit)) Errors.Add($"{at} / Outfit: Outfit 탭에 없는 Key ({outfit})");
            int perDay = 0;
            var day = Regex.Match(limit, @"^day:(\d+)$");
            if (day.Success) { perDay = int.Parse(day.Groups[1].Value); if (perDay <= 0) Errors.Add($"{at} / Limit: day:n은 0보다 커야 함 ({limit})"); }
            else if (limit != "once" && !SheetCsv.None(limit)) Errors.Add($"{at} / Limit: once · day:n · - 중 하나가 아님 ({limit})");
            double tg = 0;
            if (!SheetCsv.None(tag) && (!SheetCsv.TryNum(tag, out tg) || tg != Math.Floor(tg))) Errors.Add($"{at} / Tag: - 또는 정수가 아님 ({tag})");
            var store = s.Get(r, "StoreId");
            if (type == "gems") shopGems.Add(key);
            if (ok && price != null && gems != null)
                list.Add(new ShopDef(key, s.Get(r, "Name"), type, (int)price, (int)gems, outfit, limit == "once", perDay, (int)tg, SheetCsv.None(store) ? null : store));
        }
        var noads = list.Count(x => x.Type == "noads");
        if (noads > 1) Errors.Add($"{s.Name}: Type noads(광고 제거)는 한 줄만 ({noads}줄)");
        var arr = list.ToArray();
        sets.Add(() => Config.Shop = arr);
    }

    // ── 리소스 테이블: 게임이 GameRes로 찾는 그림 · 소리는 줄과 파일이 있어야 함 ──

    void CheckResources(Func<string, bool> exists)
    {
        var need = new List<(string tab, string key, string state)>();
        foreach (var b in batters) { need.Add(("Bungeoppang", b, "body")); need.Add(("Ingredient", b, "bowl")); }
        foreach (var f in fills) { need.Add(("Bungeoppang", f, "stamp")); need.Add(("Ingredient", f, "tub")); }
        need.Add(("Ingredient", "locked", "bowl"));
        need.Add(("Ingredient", "locked", "tub"));
        foreach (var a in animals) { need.Add(("Customer", a, "normal")); need.Add(("Customer", a, "happy")); }
        foreach (var a in Town.Animals) foreach (var p in new[] { "walk1", "walk2", "stand", "eat" }) need.Add(("Customer", a, p));   // 메인 화면 주민
        need.Add(("Sound", regionId, "-"));
        foreach (var k in outfitKeys)   // 옷 아이콘: 리소스 표 줄 없이 이름으로 찾음 (꾸미기 칸 · 미리보기 · 메인 꾸미기 버튼)
            if (exists != null && !exists($"Assets/Resources/art/ui/deco/outfit_{k}.png")) Errors.Add($"Outfit / {k}: 옷 아이콘 파일이 없음 (Assets/Resources/art/ui/deco/outfit_{k}.png)");
        foreach (var s in shopGems)   // 보석 상품 그림: 이름으로 찾음 (상점 보석 카드)
            if (exists != null && !exists($"Assets/Resources/art/ui/shop/shop_{s}.png")) Errors.Add($"Shop / {s}: 보석 상품 그림 파일이 없음 (Assets/Resources/art/ui/shop/shop_{s}.png)");
        need.Add(("Background", regionId, "phone"));
        foreach (var k in SfxKeys) need.Add(("Sound", k, "-"));

        var bad = new HashSet<ResRow>();
        foreach (var (tab, key, state) in need)
        {
            var row = Res.Row(tab, key, state);
            var name = $"리소스 {tab} / {key}" + (state == "-" ? "" : " " + state);
            if (row == null) Errors.Add($"{name}: 게임이 쓰는 줄이 없음");
            else if (row.Res == null) Errors.Add($"{row.Name}: 게임이 쓰는데 유니티 경로가 없음 (Path · FileName이 - 이거나 Resources 밖)");
            else if (exists != null && !exists(row.File)) { Errors.Add($"리소스 {row.Name}: 게임이 쓰는 파일이 없음 ({row.File})"); bad.Add(row); }
        }
        if (exists == null) return;
        foreach (var row in Res.Rows.Where(r => r.File != null && r.Status != "없음" && r.Status != "안 씀" && !bad.Contains(r) && !exists(r.File)))
            Warnings.Add($"리소스 {row.Name}: 유니티에 파일이 없음 ({row.File})");
    }

    // ── 바뀐 값 목록 (저장 전 파일과 비교) ──────────────────────────

    static readonly string[] UnusedSections = { };
    static readonly string[] UnusedKeys = { "buyAnyOrder" };

    // "BaseConfig / Alley / dayLength : 120 → 100". 지난번에 있던 강화 Key가 사라졌거나, 게임이 아직 안 쓰는 값이 바뀌면 경고도 남김
    public List<string> Changes(GameData old)
    {
        var list = new List<string>();
        if (old == null) return list;
        var o = Index(old.sections);
        var n = Index(sections);
        foreach (var (id, (s, row)) in n)
        {
            if (!o.TryGetValue(id, out var was)) { list.Add($"{id} : 새 줄"); continue; }
            foreach (var col in s.Header.Union(was.s.Header).Where(c => c != "" && !SkipCols.Contains(c)))
            {
                string a = was.s.Get(was.row, col), b = s.Get(row, col);
                if (a != b) list.Add($"{id}{(col == "Value" ? "" : " / " + col)} : {(a == "" ? "(빈 칸)" : a)} → {(b == "" ? "(빈 칸)" : b)}");
            }
        }
        foreach (var id in o.Keys.Where(k => !n.ContainsKey(k))) list.Add($"{id} : 줄이 지워짐");

        foreach (var k in old.upgradeKeys.Where(k => !upgradeKeys.Contains(k)))
            Warnings.Add($"Upgrade / {Region} / {k}: 지난번에 있던 강화 Key가 사라짐 — 저장 데이터에 이 Key로 산 강화가 남아 있어서, 이름을 바꾸면 이미 산 강화가 풀림");
        foreach (var c in list.Where(c => UnusedSections.Any(c.StartsWith) || UnusedKeys.Any(k => c.Contains(" / " + k + " "))))
            Warnings.Add("지금 게임이 쓰지 않는 값이 바뀜: " + c);
        return list;
    }

    // 칸 · Key(+ State)로 줄 찾기. Key 열이 없는 칸은 건너뜀
    static List<(string id, (SheetSection s, string[] row) v)> IndexList(List<SheetSection> ss)
    {
        var list = new List<(string, (SheetSection, string[]))>();
        foreach (var s in ss.Where(s => s.Has("Key")))
            foreach (var r in s.Rows)
            {
                var state = s.Has("State") && !SheetCsv.None(s.Get(r, "State")) ? " " + s.Get(r, "State") : "";
                list.Add(($"{s.Name} / {s.Get(r, "Key")}{state}", (s, r)));
            }
        return list;
    }

    static Dictionary<string, (SheetSection s, string[] row)> Index(List<SheetSection> ss)
    {
        var d = new Dictionary<string, (SheetSection, string[])>();
        foreach (var (id, v) in IndexList(ss)) if (!d.ContainsKey(id)) d[id] = v;
        return d;
    }

    // Sub:Ads: 칸 · 줄이 없으면 기본값 (시트에 새 줄이 생기기 전에도 돌게). bannerPosition은 top 하나뿐이라 안 읽음
    void ReadAds(Dictionary<string, List<SheetSection>> tabs)
    {
        var s = tabs["BaseConfig"].FirstOrDefault(x => x.Title == "Ads");
        var v = Values(s);
        if (v == null) return;
        bool Has(string k) => v.ContainsKey(k);
        if (Has("interstitialEvery") && Int(s, v, "interstitialEvery", x => Config.InterstitialEvery = x) <= 0) Errors.Add($"{s.Name} / interstitialEvery: 0보다 커야 함");   // 판 수를 나눔
        if (Has("boostMinutes") && Int(s, v, "boostMinutes", x => Config.BoostMinutes = x) <= 0) Errors.Add($"{s.Name} / boostMinutes: 0보다 커야 함");
        if (Has("boostFlipDelay") && Flt(s, v, "boostFlipDelay", x => Config.BoostFlipDelay = x) < 0) Errors.Add($"{s.Name} / boostFlipDelay: 0 이상이어야 함");   // 자동 뒤집기까지 초
        if (Has("boostPriceAdd") && Flt(s, v, "boostPriceAdd", x => Config.BoostPriceAdd = x) < 0) Errors.Add($"{s.Name} / boostPriceAdd: 0 이상이어야 함");
        if (Has("boostPerDay") && Int(s, v, "boostPerDay", x => Config.BoostPerDay = x) < 0) Errors.Add($"{s.Name} / boostPerDay: 0 이상이어야 함");
        if (Has("boostMaxMinutes") && Int(s, v, "boostMaxMinutes", x => Config.BoostMaxMinutes = x) <= 0) Errors.Add($"{s.Name} / boostMaxMinutes: 0보다 커야 함");
    }

    // ── 읽기 도우미 (오류는 "탭 / 칸 / Key: 무엇이 틀렸는지") ──────────

    SheetSection Sec(Dictionary<string, List<SheetSection>> tabs, string tab, string title)
    {
        var s = tabs[tab].FirstOrDefault(x => x.Title == title);
        if (s == null) Errors.Add($"{tab}: Sub:{title} 칸이 없음");
        return s;
    }

    bool Cols(SheetSection s, params string[] cols)
    {
        var miss = cols.Where(c => !s.Has(c)).ToList();
        foreach (var c in miss) Errors.Add($"{s.Name}: 머리줄에 {c} 열이 없음");
        return miss.Count == 0;
    }

    // Key 순서대로 (같은 칸에 Key가 두 번이면 오류, 뒤의 것은 버림)
    List<(string key, string[] row)> ByKey(SheetSection s)
    {
        var list = new List<(string, string[])>();
        var seen = new HashSet<string>();
        foreach (var r in s.Rows)
        {
            var k = s.Get(r, "Key");
            if (k == "") Errors.Add($"{s.Name}: Key가 빈 줄");
            else if (!seen.Add(k)) Errors.Add($"{s.Name} / {k}: Key가 두 번");
            else list.Add((k, r));
        }
        return list;
    }

    Dictionary<string, string> Values(SheetSection s)
    {
        if (s == null || !Cols(s, "Key", "Value")) return null;
        return ByKey(s).ToDictionary(x => x.key, x => s.Get(x.row, "Value"));
    }

    double? Num(SheetSection s, string key, string col, string v, bool integer)
    {
        var at = $"{s.Name} / {key}" + (col == "Value" ? "" : " / " + col);
        if (SheetCsv.None(v)) { Errors.Add($"{at}: 값이 비어 있음"); return null; }
        if (!SheetCsv.TryNum(v, out var d)) { Errors.Add($"{at}: 숫자가 아님 ({v})"); return null; }
        if (integer && d != Math.Floor(d)) { Errors.Add($"{at}: 정수가 아님 ({v})"); return null; }
        return d;
    }

    string Raw(SheetSection s, Dictionary<string, string> v, string key)
    {
        if (v.TryGetValue(key, out var x)) return x;
        Errors.Add($"{s.Name} / {key}: Key가 시트에 없음 (지웠거나 이름이 바뀜)");
        return null;
    }

    int? Int(SheetSection s, Dictionary<string, string> v, string key, Action<int> set)
    {
        var x = Raw(s, v, key);
        var d = x == null ? null : Num(s, key, "Value", x, true);
        if (d == null) return null;
        int n = (int)d.Value;
        if (set != null) sets.Add(() => set(n));
        return n;
    }

    float? Flt(SheetSection s, Dictionary<string, string> v, string key, Action<float> set)
    {
        var x = Raw(s, v, key);
        var d = x == null ? null : Num(s, key, "Value", x, false);
        if (d == null) return null;
        float f = (float)d.Value;
        sets.Add(() => set(f));
        return f;
    }

    string Txt(SheetSection s, Dictionary<string, string> v, string key, Action<string> set)
    {
        var x = Raw(s, v, key);
        if (x != null && SheetCsv.None(x)) { Errors.Add($"{s.Name} / {key}: 값이 비어 있음"); return null; }
        if (x != null) sets.Add(() => set(x));
        return x;
    }

    bool? Bool(SheetSection s, Dictionary<string, string> v, string key, Action<bool> set)
    {
        var x = Raw(s, v, key);
        if (x == null) return null;
        if (!SheetCsv.TryBool(x, out var b)) { Errors.Add($"{s.Name} / {key}: TRUE · FALSE가 아님 ({x})"); return null; }
        if (set != null) sets.Add(() => set(b));
        return b;
    }
}
