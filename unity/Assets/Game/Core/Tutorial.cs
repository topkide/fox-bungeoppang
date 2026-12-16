// 첫 튜토리얼 (docs/dev/2026-12-13-tutorial.md): 단계 표 + 지금 단계. 화면이 알린 일(On)이나 하루 상태(Check)가 맞으면 다음 단계로
// 대사 · 구멍 · 손가락은 모두 이 표 한 곳에 (나중에 시트로 옮기기 쉽게). UnityEngine 없이 테스트
using System.Collections.Generic;
using System.Linq;

public enum Guide { Strong, Light, Wait, Finale }   // 어둡게 + 구멍 / 손가락만 (안 보이는 구멍) / 여우 말만 (누름은 다 막음) / 마무리 말 (누름을 안 막음)

public class TutStep
{
    public string Id, Screen;   // Screen = main · bake · receipt, null = 어느 화면과도 안 맞음 (안 보이고 안 막음)
    public Guide Kind;
    public string[] Holes;      // make · bowl:flour · tub:redbean · glove · slot:4 · cust:0 · bubble:0 · bag:0 · lane:0 · home · buy · upArrow
    public string Hand;         // 탭 "slot:4" · 끌기 "slot:4>cust:0" · 없음 null
    public string Line;         // 여우 말 ('\n' = 줄바꿈), 없음 null
    public string Voice;        // 그 말을 읽는 목소리 Resources/audio/voice/<키>, 말이 없으면 null (Tutorial.Voices)
    public float Y;             // 말풍선 위 y
    public string Next;         // 일(On) "pick:batter:flour" 또는 상태(Check) "side:4" · "done:4 done:3" · "arrive:1"
    public string Drop;         // 끌어서 놓을 수 있는 곳 "Cust:0" (없으면 아무 데도)
}

#if UNITY_5_3_OR_NEWER
[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]   // 읽기 전용 표뿐
#endif
public class Tutorial
{
    public const int DayDone = 10, Done = 99;   // SaveData.tutorial: 0 안 함 · 10 첫 영업일 끝남(⑩만 남음) · 99 끝

    // 단계표는 틀 칸 수에 따라 다름 (앞 3칸) → 칸 수가 바뀌면 다시 만듦
    static TutStep[] steps;
    static int stepsN;
    public static TutStep[] Steps { get { if (steps == null || stepsN != Day.N) { stepsN = Day.N; steps = Build(); } return steps; } }

    public readonly SaveData Save;
    int i;

    public Tutorial(SaveData s)
    {
        Save = s;
        // 영업 중 상태는 저장하지 않음 → 굽다가 끄면 ①부터. 영수증 뒤(10)면 메인 ⑩부터 (U01을 이미 샀으면 화살표)
        i = s.tutorial >= Done ? Steps.Length
          : s.tutorial >= DayDone ? Index(s.bought.Count > 0 ? "10c" : "10b")
          : 0;
    }

    public bool Active => i < Steps.Length;
    public bool Locks => Active && Steps[i].Kind != Guide.Finale;   // 지도 · 이사를 막음 (마무리 말은 안 막음)
    public TutStep Step => Active ? Steps[i] : null;

    // 화면이 알린 일이 지금 단계의 다음 일이면 넘어감
    public bool On(string e)
    {
        if (!Active || Steps[i].Next != e) return false;
        Go();
        return true;
    }

    // 매 프레임 (Day.Advance): 손님이 왔는지 · 칸이 익었는지
    public void Check(Day d)
    {
        while (Active && Ready(d, Steps[i].Next)) Go();
    }

    public bool AllowsDrop(Target t) => Step?.Drop == t.To + ":" + t.I;

    public static string PickEv(string kind, string id) => kind == "glove" ? "pick:glove" : "pick:" + kind + ":" + id;
    public static string TapEv(TapResult r, int slot) => "tap:" + r + ":" + slot;
    public static string DropEv(Target t) => "drop:" + t.To + ":" + t.I;

    void Go()
    {
        if (Steps[i].Next == "close") Save.tutorial = DayDone;
        i++;
        if (!Active || Steps[i].Kind == Guide.Finale) Save.tutorial = Done;   // 마무리 말은 한 번만: 나타날 때 끝으로 저장
    }

    static bool Ready(Day d, string next) => next.Split(' ').All(c =>
    {
        int k = c.IndexOf(':');
        if (k < 0 || !int.TryParse(c.Substring(k + 1), out var n)) return false;
        var kind = c.Substring(0, k);
        if (kind == "arrive") return d.Cust[n] != null && !d.Cust[n].Done;
        var s = d.Slots[n];
        return kind == "side" ? s.St == "cookA" && s.P >= 1 : kind == "done" && s.St == "cookB" && s.P >= 1;
    });

    static int Index(string id) => System.Array.FindIndex(Steps, x => x.Id == id);

    // 여우 목소리 (docs/dev/2026-12-15-tutorial-voice.md 1절): 대사 → 키 (키 = 그 대사가 처음 나오는 단계). 대사를 바꾸면 여기도 (테스트가 빠진 키를 잡음)
    static readonly Dictionary<string, string> Voices = new Dictionary<string, string>
    {
        ["손님이 기다려요!\n붕어빵을 구워 볼까요?"] = "tut_1",
        ["팥 붕어빵 주문이에요!\n먼저 반죽을 골라요"] = "tut_2a",
        ["틀에 부어요"] = "tut_2b",
        ["속에 팥을 넣어요"] = "tut_3",
        ["장갑을 끼고\n뚜껑을 덮어요"] = "tut_4",
        ["한쪽이 익을 때까지\n기다려요"] = "tut_4c",
        ["한쪽이 다 익었어요!\n뒤집어요"] = "tut_5a",
        ["조금만 더!"] = "tut_5b",
        ["다 구웠어요!\n손님에게 끌어다 줘요"] = "tut_6",
        ["이번엔 2개 주문이에요!\n반죽을 골라요"] = "tut_7a",
        ["고른 재료는 계속 쓸 수 있어요\n칸 3개에 부어요"] = "tut_7b",
        ["팥도 3칸에 넣어요"] = "tut_7c",
        ["장갑으로 다 덮어요"] = "tut_7d",
        ["익으면 뒤집어요"] = "tut_7e",
        ["봉투에 2개 담아요"] = "tut_7f",
        ["봉투째 건네요"] = "tut_7g",
        ["앗, 하나 더 구웠네요!\n진열대에 올려 둬요"] = "tut_8a",
        ["따끈한 냄새가\n손님을 불러요"] = "tut_8b",
        ["냄새를 맡고 손님이 왔어요!\n진열대에서 바로 건네요"] = "tut_9b",
        ["남는 시간엔\n미리 구워 진열대에 올려 둬요"] = "tut_9d",
        ["남은 붕어빵은\n노점 쟁반으로 가요"] = "tut_10a",
        ["쟁반에 둔 붕어빵은\n여기서 손님에게 팔려요!"] = "tut_10t",
        ["번 돈으로 강화해요!\n팥 붕어빵이 더 비싸져요"] = "tut_10b",
        ["다른 강화도\n여기서 볼 수 있어요"] = "tut_10c",
        ["이제 본격적으로 붕어빵을 팔아\n성공해 보세요!"] = "tut_10d",
    };

    static TutStep S(string id, string screen, Guide kind, string holes, string hand, string line, float y, string next, string drop = null) =>
        new TutStep { Id = id, Screen = screen, Kind = kind, Holes = holes.Length == 0 ? new string[0] : holes.Split(' '), Hand = hand, Line = line, Y = y, Next = next, Drop = drop };

    // 단계표 (요청서 2절). 손님 대본은 Day.TutCust, 칸은 틀의 앞 3칸 A · B · C (Day.Front 순서: 8칸 4 · 3 · 5, 골목 7칸 3 · 2 · 4)
    static TutStep[] Build()
    {
        const string M = "main", B = "bake";
        const float Y = 470;
        var three = Day.Front.Take(3).ToArray();
        int A = three[0], B3 = three[1], C = three[2];
        const string pour = "고른 재료는 계속 쓸 수 있어요\n칸 3개에 부어요", flip = "익으면 뒤집어요";
        var l = new List<TutStep>
        {
            S("1", M, Guide.Strong, "make", "make", "손님이 기다려요!\n붕어빵을 구워 볼까요?", 560, "enter"),
            S("2", B, Guide.Wait, "", null, null, 0, "arrive:0"),   // 손님①이 나타날 때까지 (안내 없음)
            S("2a", B, Guide.Strong, "bubble:0 bowl:flour", "bowl:flour", "팥 붕어빵 주문이에요!\n먼저 반죽을 골라요", 560, "pick:batter:flour"),
            S("2b", B, Guide.Strong, "slot:" + A, "slot:" + A, "틀에 부어요", Y, "tap:Poured:" + A),
            S("3a", B, Guide.Strong, "tub:redbean slot:" + A, "tub:redbean", "속에 팥을 넣어요", Y, "pick:fill:redbean"),
            S("3b", B, Guide.Strong, "slot:" + A, "slot:" + A, "속에 팥을 넣어요", Y, "tap:Added:" + A),
            S("4a", B, Guide.Strong, "glove slot:" + A, "glove", "장갑을 끼고\n뚜껑을 덮어요", Y, "pick:glove"),
            S("4b", B, Guide.Strong, "slot:" + A, "slot:" + A, "장갑을 끼고\n뚜껑을 덮어요", Y, "tap:Closed:" + A),
            S("4c", B, Guide.Wait, "", null, "한쪽이 익을 때까지\n기다려요", Y, "side:" + A),
            S("5a", B, Guide.Strong, "slot:" + A, "slot:" + A, "한쪽이 다 익었어요!\n뒤집어요", Y, "tap:Flipped:" + A),
            S("5b", B, Guide.Wait, "", null, "조금만 더!", Y, "done:" + A),
            S("6", B, Guide.Strong, "slot:" + A + " cust:0", "slot:" + A + ">cust:0", "다 구웠어요!\n손님에게 끌어다 줘요", Y, "drop:Cust:0", "Cust:0"),
            S("6w", B, Guide.Wait, "", null, null, 0, "arrive:1"),  // 손님①이 떠나고 ②가 올 때까지
            S("7a", B, Guide.Strong, "bubble:1 bowl:flour", "bowl:flour", "이번엔 2개 주문이에요!\n반죽을 골라요", Y, "pick:batter:flour"),
        };
        foreach (var k in three) l.Add(S("7b" + k, B, Guide.Light, "slot:" + k, "slot:" + k, pour, Y, "tap:Poured:" + k));
        l.Add(S("7c", B, Guide.Light, "tub:redbean", "tub:redbean", "팥도 3칸에 넣어요", Y, "pick:fill:redbean"));
        foreach (var k in three) l.Add(S("7c" + k, B, Guide.Light, "slot:" + k, "slot:" + k, "팥도 3칸에 넣어요", Y, "tap:Added:" + k));
        l.Add(S("7d", B, Guide.Light, "glove", "glove", "장갑으로 다 덮어요", Y, "pick:glove"));
        foreach (var k in three) l.Add(S("7d" + k, B, Guide.Light, "slot:" + k, "slot:" + k, "장갑으로 다 덮어요", Y, "tap:Closed:" + k));
        foreach (var k in three)   // 다 익은 칸부터: 기다림 → 가볍게 → 기다림
        {
            l.Add(S("7e" + k + "w", B, Guide.Wait, "", null, flip, Y, "side:" + k));
            l.Add(S("7e" + k, B, Guide.Light, "slot:" + k, "slot:" + k, flip, Y, "tap:Flipped:" + k));
        }
        l.Add(S("7ew", B, Guide.Wait, "", null, flip, Y, $"done:{A} done:{B3} done:{C}"));
        foreach (var k in new[] { A, B3 }) l.Add(S("7f" + k, B, Guide.Strong, "slot:" + k + " bag:0", "slot:" + k + ">bag:0", "봉투에 2개 담아요", Y, "drop:Bag:0", "Bag:0"));
        l.AddRange(new[]
        {
            S("7g", B, Guide.Strong, "bag:0 cust:1", "bag:0>cust:1", "봉투째 건네요", Y, "drop:Cust:1", "Cust:1"),
            S("8a", B, Guide.Strong, "slot:" + C + " lane:0", "slot:" + C + ">lane:0", "앗, 하나 더 구웠네요!\n진열대에 올려 둬요", Y, "drop:Lane:0", "Lane:0"),
            S("8b", B, Guide.Wait, "", null, "따끈한 냄새가\n손님을 불러요", Y, "arrive:2"),
            S("9b", B, Guide.Strong, "lane:0 cust:2", "lane:0>cust:2", "냄새를 맡고 손님이 왔어요!\n진열대에서 바로 건네요", Y, "drop:Cust:2", "Cust:2"),
        });
        // ⑨ 뒤 (docs/dev/2026-12-16-tutorial-tray.md): 같은 3칸에 3개 더 굽기 → 진열 줄 0에 → 마감 → 노점 쟁반. 7절 흐름을 손가락만으로, 말은 하나
        const string more = "남는 시간엔\n미리 구워 진열대에 올려 둬요";
        l.Add(S("9d", B, Guide.Strong, "bowl:flour", "bowl:flour", more, Y, "pick:batter:flour"));
        foreach (var k in three) l.Add(S("9e" + k, B, Guide.Light, "slot:" + k, "slot:" + k, more, Y, "tap:Poured:" + k));
        l.Add(S("9f", B, Guide.Light, "tub:redbean", "tub:redbean", more, Y, "pick:fill:redbean"));
        foreach (var k in three) l.Add(S("9f" + k, B, Guide.Light, "slot:" + k, "slot:" + k, more, Y, "tap:Added:" + k));
        l.Add(S("9g", B, Guide.Light, "glove", "glove", more, Y, "pick:glove"));
        foreach (var k in three) l.Add(S("9g" + k, B, Guide.Light, "slot:" + k, "slot:" + k, more, Y, "tap:Closed:" + k));
        foreach (var k in three)
        {
            l.Add(S("9h" + k + "w", B, Guide.Wait, "", null, more, Y, "side:" + k));
            l.Add(S("9h" + k, B, Guide.Light, "slot:" + k, "slot:" + k, more, Y, "tap:Flipped:" + k));
        }
        l.Add(S("9hw", B, Guide.Wait, "", null, more, Y, $"done:{A} done:{B3} done:{C}"));
        foreach (var k in three) l.Add(S("9i" + k, B, Guide.Light, "slot:" + k + " lane:0", "slot:" + k + ">lane:0", more, Y, "drop:Lane:0", "Lane:0"));
        l.AddRange(new[]
        {
            S("9j", B, Guide.Wait, "", null, null, 0, "close"),      // 멈춰 있던 시계가 Day.TutCloseSec 동안 0까지 → 마감 → 영수증 (tutorial = 10 저장)
            S("10a", "receipt", Guide.Strong, "rcTray home", "home", "남은 붕어빵은\n노점 쟁반으로 가요", 686, "home"),   // 말풍선 = 종이 아래 · [메인] 위 (강화 바 자리)
            S("10t", M, Guide.Strong, "tray", "tray", "쟁반에 둔 붕어빵은\n여기서 손님에게 팔려요!", 560, "caseSold"),   // 뜨고 1초 뒤 첫 판매 (TutorialLayer)
            S("10b", M, Guide.Strong, "buy", "buy", "번 돈으로 강화해요!\n팥 붕어빵이 더 비싸져요", 560, "bought"),
            S("10bw", M, Guide.Wait, "", null, null, 0, "fx"),        // U01 강화 연출이 끝날 때까지
            S("10c", M, Guide.Light, "upArrow", "upArrow", "다른 강화도\n여기서 볼 수 있어요", 560, "upopen"),
            S("10cw", null, Guide.Wait, "", null, null, 0, "upclose"),   // 강화 팝업 안에서는 자유롭게 (안내 없음)
            S("10d", M, Guide.Finale, "", null, "이제 본격적으로 붕어빵을 팔아\n성공해 보세요!", 560, "end"),   // 아무 데나 누르거나 4초 (요청서 2026-12-14-tutorial-ending)
        });
        foreach (var st in l) st.Voice = st.Line != null && Voices.TryGetValue(st.Line, out var v) ? v : null;
        return l.ToArray();
    }
}
