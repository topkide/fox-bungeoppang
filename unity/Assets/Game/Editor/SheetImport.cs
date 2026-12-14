// 메뉴 붕어빵 > 구글 시트 불러오기 (docs/dev/2026-12-13-google-sheet-import.md)
// 모든 탭을 CSV로 받아 검사 → 오류가 있으면 아무것도 저장하지 않음 → 통과하면 Resources/data/에 저장 · 바로 적용 · 바뀐 값 목록
// 조건: 두 시트가 「링크가 있는 모든 사용자 · 뷰어」로 공유되어 있어야 함 (A안). 비공개로 두려면 B안(Sheets API + 서비스 계정)
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Networking;

[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]   // 읽기 전용 표뿐
public static class SheetImport
{
    // 시트 ID와 탭 · gid. 탭이 새로 생기면 읽는 코드(GameData · GameRes)도 같이 생겨야 하므로 여기 표로 둠
    static readonly (string dir, string name, string id, (string tab, int gid)[] tabs)[] Sheets =
    {
        (GameDataBoot.NumbersDir, "붕어빵 가게 게임", "1MDroj3qi831mkn90anE8ISr_J4k3rIF0tWSe6n320ss", new[]
            { ("BaseConfig", 100), ("Menu", 300), ("Ingredient", 400), ("Upgrade", 200), ("Mission", 700), ("Customer", 500), ("Outfit", 600), ("Shop", 800) }),
        (GameDataBoot.ResourcesDir, "붕어빵가게 리소스 관리", "10OowuJ65u3dq3FtY9PCnfU23mbzjn6kvb2bCXCMX5bc", new[]
            { ("Setting", 0), ("Bungeoppang", 10), ("Ingredient", 20), ("Customer", 30), ("Fox", 40), ("Background", 50), ("Sound", 60) }),
    };
    const float Timeout = 15;   // 탭 하나에 15초가 넘으면 실패
    static string Root => Path.GetDirectoryName(Application.dataPath);   // 유니티 프로젝트 폴더
    static string DataDir(string dir) => "Assets/Resources/" + dir;

    [MenuItem("붕어빵/구글 시트 불러오기")]
    static void Menu() => Run(true);

    // 결과 요약 한 줄 (창 없이도 부를 수 있게: interactive = false면 창을 띄우지 않음)
    public static string Run(bool interactive)
    {
        var got = new Dictionary<string, Dictionary<string, string>>();
        try
        {
            int n = Sheets.Sum(s => s.tabs.Length), i = 0;
            foreach (var s in Sheets)
            {
                var d = got[s.dir] = new Dictionary<string, string>();
                foreach (var (tab, gid) in s.tabs)
                {
                    if (interactive) EditorUtility.DisplayProgressBar("구글 시트 불러오기", $"{s.name} / {tab}", (float)i++ / n);
                    var (csv, err) = Download(s.id, gid);
                    if (err != null) return Fail(interactive, $"{s.name} / {tab}: {err}");
                    d[tab] = csv;
                }
            }
        }
        finally { if (interactive) EditorUtility.ClearProgressBar(); }
        return Save(got, interactive);
    }

    // 받은 CSV(폴더 → 탭 → 내용) 검사 → 통과하면 저장 · 적용. 시트 없이 확인할 때도 부름
    public static string Save(Dictionary<string, Dictionary<string, string>> got, bool interactive)
    {
        var numbers = got[GameDataBoot.NumbersDir];
        var resources = got[GameDataBoot.ResourcesDir];
        var g = GameData.Read(numbers, resources, f => File.Exists(Path.Combine(Root, f)));
        if (g.Errors.Count > 0)
        {
            Debug.LogError($"구글 시트 불러오기: 오류 {g.Errors.Count}개 → 아무 파일도 저장하지 않음\n" + string.Join("\n", g.Errors));
            return Fail(interactive, $"오류 {g.Errors.Count}개 (파일은 그대로):\n\n" + string.Join("\n", g.Errors.Take(15)) + (g.Errors.Count > 15 ? "\n…(콘솔에 전체)" : ""));
        }

        var old = ReadSaved();
        var changes = g.Changes(old);
        g.Warnings.AddRange(FolderWarnings(g.Res));
        g.Warnings.AddRange(GlowWarnings(old?.Res, g.Res));

        foreach (var (dir, tabs) in got)
        {
            Directory.CreateDirectory(Path.Combine(Root, DataDir(dir)));
            foreach (var (tab, csv) in tabs) File.WriteAllText(Path.Combine(Root, DataDir(dir), tab + ".csv"), csv, new UTF8Encoding(false));
        }
        AssetDatabase.Refresh();
        if (EditorApplication.isPlaying) g.Apply();   // 이미 그린 것은 다음 판(하루)부터 바뀜

        var head = old == null ? "처음 저장" : $"바뀐 값 {changes.Count}개";
        Debug.Log($"구글 시트 불러오기: {head}" + (changes.Count > 0 ? "\n" + string.Join("\n", changes) : ""));
        if (g.Warnings.Count > 0) Debug.LogWarning($"구글 시트 불러오기: 경고 {g.Warnings.Count}개\n" + string.Join("\n", g.Warnings));
        var msg = $"통과 · 저장함 ({DataDir("data/")})\n{head}" + (changes.Count > 0 ? ":\n" + string.Join("\n", changes.Take(10)) + (changes.Count > 10 ? "\n…" : "") : "")
            + (g.Warnings.Count > 0 ? $"\n\n경고 {g.Warnings.Count}개 (콘솔에 목록)" : "");
        if (interactive) EditorUtility.DisplayDialog("구글 시트 불러오기", msg, "확인");
        return msg;
    }

    static string Fail(bool interactive, string msg)
    {
        if (interactive) EditorUtility.DisplayDialog("구글 시트 불러오기 실패", msg, "확인");
        return "실패: " + msg;
    }

    static (string csv, string err) Download(string id, int gid)
    {
        using (var req = UnityWebRequest.Get($"https://docs.google.com/spreadsheets/d/{id}/export?format=csv&gid={gid}"))
        {
            req.timeout = (int)Timeout;
            var op = req.SendWebRequest();
            var t = System.Diagnostics.Stopwatch.StartNew();
            while (!op.isDone)
            {
                if (t.Elapsed.TotalSeconds > Timeout) { req.Abort(); return (null, $"{Timeout}초 안에 받지 못함"); }
                System.Threading.Thread.Sleep(20);
            }
            var type = req.GetResponseHeader("Content-Type") ?? "";
            var text = req.downloadHandler?.text ?? "";
            // 공유가 안 된 시트는 로그인 화면(HTML)이나 401 · 403이 옴
            if (req.responseCode == 401 || req.responseCode == 403 || type.Contains("text/html") || text.TrimStart().StartsWith("<"))
                return (null, "CSV가 아니라 로그인 화면이 옴 → 시트 공유 설정을 확인하세요 (「링크가 있는 모든 사용자 · 뷰어」)");
            if (req.result != UnityWebRequest.Result.Success) return (null, $"받기 실패 ({req.responseCode} {req.error})");
            return (text, null);
        }
    }

    // 저장되어 있던 파일 (바뀐 값 · 사라진 강화 Key 비교용). 없으면 null
    static GameData ReadSaved()
    {
        Dictionary<string, string> Load(string dir, string[] tabs)
        {
            var d = new Dictionary<string, string>();
            foreach (var t in tabs)
            {
                var f = Path.Combine(Root, DataDir(dir), t + ".csv");
                if (File.Exists(f)) d[t] = File.ReadAllText(f);
            }
            return d;
        }
        var n = Load(GameDataBoot.NumbersDir, GameData.NumberTabs);
        return n.Count == 0 ? null : GameData.Read(n, Load(GameDataBoot.ResourcesDir, GameData.ResourceTabs));
    }

    // 유니티 폴더에 있는데 시트에 없는 파일 (폴더마다 한 줄)
    static IEnumerable<string> FolderWarnings(GameRes res)
    {
        foreach (var (pathName, dir) in res.Folders.Where(f => f.Value != null))
        {
            var full = Path.Combine(Root, dir);
            if (!Directory.Exists(full)) { yield return $"리소스 Setting / {pathName}: 폴더가 없음 ({dir})"; continue; }
            var listed = new HashSet<string>(res.Rows.Where(r => r.PathName == pathName && r.File != null).Select(r => r.File));
            var extra = Directory.GetFiles(full, "*", SearchOption.AllDirectories).Where(f => !f.EndsWith(".meta"))
                .Select(f => dir + "/" + f.Substring(full.Length + 1).Replace('\\', '/')).Where(f => !listed.Contains(f)).ToList();
            if (extra.Count > 0)
                yield return $"리소스 {dir}: 시트에 없는 파일 {extra.Count}개 ({string.Join(", ", extra.Take(5).Select(Path.GetFileName))}{(extra.Count > 5 ? ", …" : "")})";
        }
    }

    // 그림 이름으로 만들어 둔 빛남(ui/gen/glow)이 있던 그림의 FileName이 바뀌었는데 새 이름의 빛남이 없음
    static IEnumerable<string> GlowWarnings(GameRes old, GameRes res)
    {
        if (old == null) yield break;
        string Glow(string file) => Path.Combine(Root, "Assets/Resources/art/ui/gen/glow", Path.GetFileName(file));
        foreach (var r in res.Rows.Where(r => r.File != null))
        {
            var was = old.Row(r.Tab, r.Key, r.State);
            if (was?.File == null || was.FileName == r.FileName || !File.Exists(Glow(was.File)) || File.Exists(Glow(r.File))) continue;
            yield return $"리소스 {r.Name}: FileName이 바뀌어 빛남 그림을 다시 만들어야 함 (python tools/gen_unity_ui.py)";
        }
    }
}
