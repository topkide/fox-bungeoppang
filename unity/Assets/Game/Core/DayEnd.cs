// 하루 영업의 끝 부분 (프로토타입 finishDay · step()의 시계 · 별). UnityEngine 없이 테스트
using System;
using System.Linq;

public partial class Day
{
    public bool Over;   // 끝난 날 (영수증이 뜸)

    public float TimeLeft => Math.Max(0, 1 - T / Config.DayLength);   // 시계: 남은 비율
    public bool TimeUp => T >= Config.DayLength;
    public bool Closed => TimeUp && Cust.All(c => c == null);   // 시간이 끝나도 기다리던 손님이 다 받고 떠나야 마감 (새 손님은 안 옴)
    public int StarCount => Config.Stars.Count(s => Net >= s);

    // 한 번만: 멈추고, 진열대 · 봉투 · 반죽이 든 틀 칸을 못 판 것으로 셈. 끌던 것은 부르기 전에 제자리로 돌려놓을 것
    public bool Finish()
    {
        if (Over) return false;
        Over = Paused = true;
        foreach (var it in Shelf.SelectMany(l => l).Concat(Bags.SelectMany(b => b)))
            Waste(it);
        foreach (var s in Slots.Where(s => s.Batter != null))
            Waste(new Item { Batter = s.Batter, Fill = s.Fill });
        return true;
    }

    void Waste(Item it) { WasteN++; WasteCost += ItemCost(it); }
}
