// 저장 데이터: 프로토타입 localStorage 'fox-bung-proto-v1'과 같은 항목 · 같은 이름 (JSON이 그대로 맞음)
using System;
using System.Collections.Generic;

[Serializable]
public class SaveData
{
    public int money;
    public List<string> bought;
    public string reach;
    public bool bgm;
    public bool sfx;

    public static SaveData New() => new SaveData
        { money = Config.StartMoney, bought = new List<string>(), reach = Config.Reach, bgm = true, sfx = true };

    // 예전 형식이거나 깨진 값 → 쓸 수 있게만 고침. 모르는 강화 id는 다음 지역을 위해 남김
    public void Sanitize()
    {
        if (bought == null) bought = new List<string>();
        if (reach != "front" && reach != "any") reach = "front";
        if (money < 0) money = 0;
    }
}
