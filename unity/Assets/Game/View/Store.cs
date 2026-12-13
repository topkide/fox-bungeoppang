// 저장: 프로토타입 localStorage와 같은 키 · 같은 JSON을 PlayerPrefs에
using System;
using System.Collections.Generic;
using UnityEngine;

public static class Store
{
    const string Key = "fox-bung-proto-v1";

    [Serializable] class Old { public int money = int.MinValue; public List<string> bought; }   // 지역 전 저장 (money · bought가 맨 위에)

    // 없음 → 처음부터. 깨진 JSON → 처음부터. 빠진 항목 → 기본값 (멈추지 않음)
    public static SaveData Load()
    {
        var json = PlayerPrefs.GetString(Key, "");
        if (json.Length == 0) return SaveData.New();
        var s = SaveData.New();
        try
        {
            JsonUtility.FromJsonOverwrite(json, s);
            var old = new Old();
            JsonUtility.FromJsonOverwrite(json, old);
            if (old.money != int.MinValue) s.Migrate(old.money, old.bought);   // 예전 저장 → 골목으로 (새 저장엔 맨 위 money가 없음)
        }
        catch (Exception e) { Debug.LogWarning("저장 데이터가 깨져서 처음부터 시작: " + e.Message); return SaveData.New(); }
        s.Sanitize();
        return s;
    }

    public static void Save(SaveData s)
    {
        PlayerPrefs.SetString(Key, JsonUtility.ToJson(s));
        PlayerPrefs.Save();
    }
}
