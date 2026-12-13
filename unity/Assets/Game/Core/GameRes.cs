// 리소스 테이블 (구글 시트 「붕어빵가게 리소스 관리」) → 탭 · Key · State로 Resources 경로 찾기 (docs/dev/2026-12-13-google-sheet-import.md 6절)
using System;
using System.Collections.Generic;
using System.Linq;

public class ResRow
{
    public string Tab, Section, Key, State, PathName, FileName, Status;
    public string File;   // 유니티 프로젝트 기준 파일 (Assets/Resources/…/x.png). 유니티에 없는 그림이면 null
    public string Res;    // Resources.Load 경로 (확장자 없음). Resources 밖이면 null
    public string Name => Tab + " / " + Section + " / " + Key + (State == "-" ? "" : " " + State);
}

#if UNITY_5_3_OR_NEWER
[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]   // Current는 Play마다 GameDataBoot가 다시 넣음
#endif
public class GameRes
{
    public static GameRes Current;   // 게임이 쓰는 표 (없으면 아래 도우미가 지금까지 쓰던 이름 규칙으로)

    public readonly List<string> Errors = new List<string>();
    public readonly List<ResRow> Rows = new List<ResRow>();
    public readonly List<SheetSection> Sections = new List<SheetSection>();
    public readonly Dictionary<string, string> Folders = new Dictionary<string, string>();   // Path 이름 → localPath (유니티에 없으면 null)
    readonly Dictionary<string, ResRow> map = new Dictionary<string, ResRow>();

    static string K(string tab, string key, string state) => tab + "|" + key + "|" + (SheetCsv.None(state) ? "-" : state);

    public ResRow Row(string tab, string key, string state = "-") => map.TryGetValue(K(tab, key, state), out var r) ? r : null;
    public string Get(string tab, string key, string state = "-") => Row(tab, key, state)?.Res;

    public static string Path(string tab, string key, string state = "-") => Current?.Get(tab, key, state);

    // 게임이 쓰는 그림 · 소리. 표가 없거나 줄이 없으면 지금까지 쓰던 이름 규칙
    public static string Body(string batter) => Path("Bungeoppang", batter, "body") ?? "props/bungeoppang/prop_bung_body_" + batter;
    public static string Stamp(string fill) => Path("Bungeoppang", fill, "stamp") ?? "props/bungeoppang/prop_bung_stamp_" + fill;
    public static string Bowl(string batter) => Path("Ingredient", batter, "bowl") ?? "ui/baking/ui_bowl_" + batter;
    public static string Tub(string fill) => Path("Ingredient", fill, "tub") ?? "ui/baking/ui_tub_" + fill;
    public static string Face(string animal, string state) => Path("Customer", animal, state) ?? "characters/customers/char_cust_" + animal + "_" + state;
    public static string Sfx(string key) => Path("Sound", key) ?? "audio/sfx/sfx_" + key;
    public static string Bgm(string region) => Path("Sound", region) ?? "audio/bgm/bgm_" + region;
    public static string Background(string region) => Path("Background", region, "phone") ?? "backgrounds/" + region + "/bg_" + region + "_phone";
    public static string Resident(string animal, string pose) => Path("Customer", animal, pose) ?? "characters/residents/char_res_" + animal + "_" + pose;   // 메인 화면 주민 (리소스 Customer / Resident)

    public static GameRes Read(IDictionary<string, string> tabs)
    {
        var g = new GameRes();
        if (!tabs.TryGetValue("Setting", out var setting)) { g.Errors.Add("리소스 테이블: Setting 탭 없음"); return g; }
        foreach (var s in g.Add("Setting", setting))
        {
            if (!g.Cols(s, "Key", "localPath")) continue;
            foreach (var r in s.Rows)
            {
                var key = s.Get(r, "Key");
                if (g.Folders.ContainsKey(key)) g.Errors.Add($"{s.Name} / {key}: Path 이름이 두 번");
                else g.Folders[key] = SheetCsv.None(s.Get(r, "localPath")) ? null : s.Get(r, "localPath").TrimEnd('/');
            }
        }
        foreach (var tab in GameData.ResourceTabs.Where(t => t != "Setting"))
        {
            if (!tabs.TryGetValue(tab, out var csv)) { g.Errors.Add($"리소스 테이블: {tab} 탭 없음"); continue; }
            foreach (var s in g.Add(tab, csv))
            {
                if (!g.Cols(s, "Key", "State", "Path", "FileName", "Status")) continue;
                foreach (var r in s.Rows) g.AddRow(s, r);
            }
        }
        return g;
    }

    List<SheetSection> Add(string tab, string csv)
    {
        var ss = SheetCsv.Sections(tab, csv, "리소스");
        if (ss.Count == 0) Errors.Add($"리소스 {tab}: Sub: 칸이 없음");
        Sections.AddRange(ss);
        return ss;
    }

    bool Cols(SheetSection s, params string[] cols)
    {
        var miss = cols.Where(c => !s.Has(c)).ToList();
        foreach (var c in miss) Errors.Add($"{s.Name}: 머리줄에 {c} 열이 없음");
        return miss.Count == 0;
    }

    void AddRow(SheetSection s, string[] r)
    {
        var row = new ResRow
        {
            Tab = s.Tab, Section = s.Title, Key = s.Get(r, "Key"), State = SheetCsv.None(s.Get(r, "State")) ? "-" : s.Get(r, "State"),
            PathName = s.Get(r, "Path"), FileName = s.Get(r, "FileName"), Status = s.Get(r, "Status"),
        };
        if (row.Key == "") { Errors.Add($"{s.Name}: Key가 빈 줄"); return; }
        var k = K(row.Tab, row.Key, row.State);
        if (map.ContainsKey(k)) { Errors.Add($"{row.Name}: 같은 탭에 Key + State가 두 번"); return; }
        if (!SheetCsv.None(row.PathName) && !Folders.ContainsKey(row.PathName))
            Errors.Add($"{row.Name}: Path 이름 {row.PathName}이(가) Setting에 없음");
        else if (!SheetCsv.None(row.PathName) && Folders[row.PathName] != null && !SheetCsv.None(row.FileName))
        {
            var dir = Folders[row.PathName];
            row.File = dir + "/" + row.FileName;
            var res = dir.StartsWith("Assets/Resources/art/") || dir == "Assets/Resources/art" ? dir.Substring(Math.Min(dir.Length, "Assets/Resources/art/".Length))
                : dir.StartsWith("Assets/Resources/") ? dir.Substring("Assets/Resources/".Length) : null;
            if (res != null)
            {
                int dot = row.FileName.LastIndexOf('.');
                row.Res = (res == "" ? "" : res + "/") + (dot > 0 ? row.FileName.Substring(0, dot) : row.FileName);
            }
        }
        map[k] = row;
        Rows.Add(row);
    }
}
