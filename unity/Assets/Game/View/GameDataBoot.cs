// 게임 시작 때: Resources/data/의 시트 CSV(메뉴 붕어빵 > 구글 시트 불러오기가 저장한 것)를 읽어 Config · GameRes에 넣음
// 게임은 실행 중에 인터넷을 쓰지 않음. CSV가 없거나 깨졌으면 Config 기본값 그대로
using System.Collections.Generic;
using UnityEngine;

public static class GameDataBoot
{
    public const string NumbersDir = "data/numbers/", ResourcesDir = "data/resources/";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Boot() => Load(null);

    // region 지역 칸으로 다시 읽음 (null = 처음 지역). 못 읽으면 false + Config 기본값 (처음 지역)
    public static bool Load(string region)
    {
        Config.Reset();
        if (region != null) Config.Region = region;
        GameRes.Current = null;
        var missing = new List<string>();
        var numbers = Read(NumbersDir, GameData.NumberTabs, missing);
        var resources = Read(ResourcesDir, GameData.ResourceTabs, missing);
        if (missing.Count > 0)
        {
            Debug.LogWarning("시트 데이터가 없어서 Config 기본값으로 동작: Resources/" + string.Join(", Resources/", missing) + " (메뉴 붕어빵 > 구글 시트 불러오기)");
            Config.Reset();
            return region == null;
        }
        var g = GameData.Read(numbers, resources);
        if (g.Errors.Count > 0)
        {
            Debug.LogError($"시트 데이터 오류 {g.Errors.Count}개 → Config 기본값으로 동작\n" + string.Join("\n", g.Errors));
            Config.Reset();
            return false;
        }
        g.Apply();
        return true;
    }

    static Dictionary<string, string> Read(string dir, string[] tabs, List<string> missing)
    {
        var d = new Dictionary<string, string>();
        foreach (var t in tabs)
        {
            var a = Resources.Load<TextAsset>(dir + t);
            if (a == null) missing.Add(dir + t + ".csv");
            else d[t] = a.text;
        }
        return d;
    }
}
