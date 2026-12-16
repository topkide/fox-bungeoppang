// 하루 영업의 끝 부분 (프로토타입 finishDay · step()의 시계 · 별). UnityEngine 없이 테스트
using System;
using System.Linq;

public partial class Day
{
    public bool Over;   // 끝난 날 (영수증이 뜸)
    public int ToCase;  // 영업이 끝날 때 진열대에서 진열장으로 간 개수 (영수증)

    // 시계: 남은 비율. 튜토리얼 날은 가득 찬 채 멈춤 → 마감 단계(9j)가 되면 TutCloseSec 동안 0까지
    public float TimeLeft => Tutor != null ? (tutEndAt < 0 ? 1 : Math.Max(0, 1 - (T - tutEndAt) / TutCloseSec)) : Math.Max(0, 1 - T / Config.DayLength);
    public bool TimeUp => Tutor == null && T >= Config.DayLength;
    // 시간이 끝나도 기다리던 손님이 다 받고 떠나야 마감 (새 손님은 안 옴). 튜토리얼 날은 마감 단계에서 시계가 0이 되면 (대본 손님이 떠나도 바로는 아님)
    public bool Closed => (Tutor != null ? tutEndAt >= 0 && T - tutEndAt >= TutCloseSec - 1e-4f : TimeUp) && Cust.All(c => c == null);
    public const float TutCloseSec = 1.5f;
    float tutEndAt = -1;   // 튜토리얼 마감 단계가 된 Day.T
    public int StarCount => Config.Stars.Count(s => Net >= s);

    // 한 번만: 멈추고, 진열대에 남은 이 지역 메뉴는 진열장으로(CaseMax까지, 진열 줄 순서), 나머지 진열대 · 봉투 · 반죽이 든 틀 칸을 못 판 것으로 셈, 이 지역 영업일 +1 · 명성 별 + 오늘 별 · 미션(star3 · profit). 끌던 것은 부르기 전에 제자리로 돌려놓을 것
    public bool Finish()
    {
        if (Over) return false;
        Over = Paused = true;
        P.Save.Here.days++;
        if (Tutor == null) P.Save.adDays++;   // 전면 광고 판 수 (튜토리얼 날은 안 셈)
        P.Save.Here.stars += StarCount;
        if (StarCount == Config.Stars.Length) P.Count("star3");
        if (P.Mission is MissionDef m && m.Type == "profit" && Net >= m.Count) P.Count("profit", m.Count);
        var box = P.Save.Here.@case;
        foreach (var it in Shelf.SelectMany(l => l))
        {
            var id = Names.MenuOf(it.Batter, it.Fill);
            if (id != null && box.Count < Config.CaseMax) { box.Add(id); ToCase++; }
            else Waste(it);
        }
        foreach (var it in Bags.SelectMany(b => b))
            Waste(it);
        foreach (var s in Slots.Where(s => s.Batter != null))
            Waste(new Item { Batter = s.Batter, Fill = s.Fill });
        return true;
    }

    void Waste(Item it) { WasteN++; WasteCost += ItemCost(it); }
}
