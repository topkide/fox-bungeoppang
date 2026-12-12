// 저장: 프로토타입 localStorage와 같은 키 · 같은 JSON을 PlayerPrefs에
using System;
using UnityEngine;

public static class Store
{
    const string Key = "fox-bung-proto-v1";

    // 없음 → 처음부터. 깨진 JSON → 처음부터. 빠진 항목 → 기본값 (멈추지 않음)
    public static SaveData Load()
    {
        var json = PlayerPrefs.GetString(Key, "");
        if (json.Length == 0) return SaveData.New();
        var s = SaveData.New();
        try { JsonUtility.FromJsonOverwrite(json, s); }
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
