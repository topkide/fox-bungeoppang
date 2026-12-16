// 하루 영업 상태 (프로토타입 g): 원형 틀 N칸 · 고른 재료 · 틀 각도 · 재료비 · 그날 난이도. UnityEngine 없이 테스트
using System;
using System.Collections.Generic;
using System.Linq;

public class MoldSlot
{
    public string St = "locked";   // locked | empty | open | cookA | cookB
    public string Batter;
    public List<string> Fill = new List<string>();
    public float P, T;             // 이 면 익은 정도 0~1, 한 면 시간(초)
    public float FlipIn = -1;      // 광고 보상 자동 뒤집기까지 남은 초 (-1 = 안 셈)
    public bool Cooking => St == "cookA" || St == "cookB";
    public bool Done => Cooking && P >= 1;
}

public class Pick
{
    public string Kind;   // batter | fill | glove
    public string Id;     // glove면 null
    public Pick(string kind, string id) { Kind = kind; Id = id; }
}

public enum TapResult { Shake, NeedGlove, OutOfReach, Poured, Added, Closed, Flipped, Hop }

#if UNITY_5_3_OR_NEWER
[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]   // 읽기 전용 표뿐
#endif
public partial class Day   // 팔기 부분은 DaySale.cs
{
    public static int N => Config.MoldTotal;           // 지역마다 다름 (골목 8 · 시장 10)
    public static float Step => 360f / N;
    public static int[] Front => FrontOf(N);           // 열리는 순서: 앞(아래)부터

    // 맨 아래 칸(n / 2)부터 오른쪽 · 왼쪽 번갈아: 8칸 4,3,5,2,6,1,7,0 · 10칸 5,4,6,3,7,2,8,1,9,0
    public static int[] FrontOf(int n)
    {
        var list = new List<int> { n / 2 };
        for (int k = 1; list.Count < n; k++)
        {
            if (n / 2 - k >= 0) list.Add(n / 2 - k);
            if (n / 2 + k < n) list.Add(n / 2 + k);
        }
        return list.ToArray();
    }

    // 날이 갈수록 어려워짐: 단계 = min(최대, 영업일 / 며칠마다)
    public static int RampStep(int days) => Math.Min(Config.RampMaxSteps, days / Config.RampEveryDays);

    // 주문 개수 비율: 1개 쪽에서 단계 × n%p를 빼서(0 아래로 안 감) 마지막 두 칸(3 · 4개)에 반씩
    public static int[] RampOrder(int step)
    {
        var w = Config.OrderSize.ToArray();
        if (w.Length < 3) return w;
        int moved = Math.Min(w[0], Config.RampBigOrder * step);
        w[0] -= moved;
        w[w.Length - 2] += moved / 2;
        w[w.Length - 1] += moved - moved / 2;
        return w;
    }

    public readonly Progress P;
    public MoldSlot[] Slots;
    public Pick Pick;
    public string LastBatter, LastFill;
    public float Rot, RotTo;
    public int Earned, Tips, Spent;    // 오늘 번 돈(판매) · 받은 팁 · 쓴 재료비
    public int Net => Earned + Tips - Spent;   // 순이익 (별 · '하루 순이익' 미션)
    public bool Paused;
    public (HashSet<string> batters, HashSet<string> fills) Unlocked;
    public readonly Tutorial Tutor;    // 튜토리얼 날(첫 영업일)이면 있음: 대본 손님 · 시계 멈춤 · 놓을 곳 제한 (DaySale · DayEnd)
    public readonly float Interval, TwoKinds;   // 그날 손님 간격 · 두 맛 섞기 (난이도 반영)
    public readonly int[] Order;               // 그날 주문 개수 비율
    public readonly bool CriticDue;            // 오늘 평론가가 옴 (튜토리얼 날은 안 옴)
    public readonly List<int> AutoFlipped = new List<int>();   // 광고 보상으로 저절로 뒤집힌 칸 (화면이 읽고 비움)
    bool AutoFlip => P.Boosted && Tutor == null;               // 첫 튜토리얼 날은 손으로

    public Day(Progress p, Tutorial tutor = null)
    {
        P = p;
        Tutor = tutor;
        if (tutor != null) { p.Save.money = Config.StartMoney; p.Save.Here.missionN = 0; }   // 굽다가 끄고 다시 해도 돈이 줄지 · 미션이 두 번 세지 않게
        Unlocked = p.UnlockedIngredients();
        var first = Config.Menu[p.UnlockedMenus()[0]];   // StarterMenu는 늘 열림
        LastBatter = first.Batter;
        LastFill = first.Fill[0];
        int step = RampStep(p.Save.Here.days);
        Interval = Config.CustomerInterval * (float)Math.Pow(Config.RampIntervalMul, step);
        Order = RampOrder(step);
        TwoKinds = Math.Min(1, Config.TwoKinds + Config.RampTwoKinds * step);
        CriticDue = tutor == null && p.CriticDue;
        var open = new HashSet<int>(Front.Take(p.OpenCount()));
        Slots = Enumerable.Range(0, N).Select(i => new MoldSlot { St = open.Contains(i) ? "empty" : "locked" }).ToArray();
    }

    bool Glove => Pick != null && Pick.Kind == "glove";

    // 칸 i의 기본 각도: 칸 N/2가 정면(아래 90°). 짝수 칸이면 -90 + Step·i와 같고, 홀수(골목 7칸)도 한 칸이 정면에 옴
    public static float SlotBase(int i) => 90 + Step * (i - N / 2);
    public float SlotAngle(int i) => (((SlotBase(i) + Rot) % 360) + 360) % 360;
    public bool InFront(int i) => P.Save.reach == "any" || Math.Abs(((SlotAngle(i) - 90 + 540) % 360) - 180) <= Step * 1.5f - 1;
    public bool CanAdd(MoldSlot s) => s.St == "open" && Pick != null && Pick.Kind == "fill" && s.Fill.Count < 2 && !s.Fill.Contains(Pick.Id);

    public TapResult Tap(int i)
    {
        var s = Slots[i];
        if (s.St == "locked") return TapResult.Shake;
        if (!InFront(i)) return TapResult.OutOfReach;
        if (s.St == "empty" && Pick != null && Pick.Kind == "batter")
        {
            s.St = "open"; s.Batter = Pick.Id; s.Fill = new List<string>();
            Spend(Config.BatterCost[Pick.Id]);
            return TapResult.Poured;   // 고른 재료는 그대로 남음
        }
        if (CanAdd(s))
        {
            s.Fill.Add(Pick.Id);
            s.Fill.Sort((a, b) => FillOrder(a) - FillOrder(b));
            Spend(Config.FillCost[Pick.Id]);
            return TapResult.Added;
        }
        // 뚜껑 닫기 · 뒤집기 · 꺼내기는 장갑으로만 (재료를 든 채 탭해서 실수로 더 넣지 않게)
        if (Glove && s.St == "open")
        {
            s.St = "cookA"; s.P = 0; s.FlipIn = -1; s.T = Names.BakeTime(s.Batter, s.Fill) / 2;   // 한 면 = 굽는 시간의 절반
            return TapResult.Closed;
        }
        if (Glove && s.St == "cookA" && s.P >= 1) { s.St = "cookB"; s.P = 0; return TapResult.Flipped; }
        if (Glove && s.St == "cookB" && s.P >= 1) return TapResult.Hop;   // 다 구운 건 끌어서 꺼냄: 탭하면 톡
        return !Glove && (s.St == "open" || s.P >= 1) ? TapResult.NeedGlove : TapResult.Shake;
    }

    static int FillOrder(string f) => Array.FindIndex(Config.Fills, x => x.id == f);

    void Spend(int n) { Spent += n; P.Save.money -= n; }   // 재료를 쓰는 순간 돈이 빠짐 (진짜 가게처럼)

    // 한 프레임: 시간 · 손님(DaySale), 틀 각도를 맞춰 가고, 굽는 칸을 익힘. 이번에 한 면이 다 익은 칸 번호를 돌려줌
    public List<int> Advance(float dt)
    {
        var done = new List<int>();
        if (Paused) return done;
        dt = Math.Min(dt, 0.1f);   // 멈췄다 돌아온 긴 프레임에 한 번에 다 익지 않게
        T += dt;
        AdvanceSale(dt);
        Rot += (RotTo - Rot) * Math.Min(1, dt * 14);
        for (int i = 0; i < N; i++)
        {
            var s = Slots[i];
            if (s.St == "cookA" && s.P >= 1)   // 한 면이 다 익어 기다림: 광고 보상이면 FlipIn초 뒤 저절로 (앞쪽이 아니어도 · 장갑 없이)
            {
                if (!AutoFlip) continue;   // 보상이 끝나면 손으로 (남은 타이머는 무시)
                if (s.FlipIn < 0) s.FlipIn = Config.BoostFlipDelay;   // 이미 기다리던 칸에 보상이 켜짐
                else if ((s.FlipIn -= dt) <= 0) { s.St = "cookB"; s.P = 0; s.FlipIn = -1; AutoFlipped.Add(i); }
                continue;
            }
            if (!s.Cooking || s.P >= 1) continue;
            s.P = Math.Min(1, s.P + dt / s.T);
            if (s.P < 1) continue;
            done.Add(i);
            if (s.St == "cookA" && AutoFlip) s.FlipIn = Config.BoostFlipDelay;
        }
        Tutor?.Check(this);
        return done;
    }

    public bool Choose(string kind, string id)
    {
        if (kind == "glove") { Pick = new Pick("glove", null); return true; }
        if (!(kind == "batter" ? Unlocked.batters : Unlocked.fills).Contains(id)) return false;
        Pick = new Pick(kind, id);
        if (kind == "batter") LastBatter = id; else LastFill = id;
        return true;
    }

    public void Turn(float deg) => Rot = RotTo = Rot + deg;
    public void Snap() => RotTo = (float)Math.Floor(Rot / Step + 0.5) * Step;   // 칸 하나가 정면에 오게 (JS Math.round)
    public static float DeltaAngle(float from, float to) => ((to - from + 540) % 360) - 180;
    // 재료 쟁반 부재료 줄을 놓으면: 민 거리 x를 가장 가까운 칸(cell 배수)이나 끝(max) 중 가까운 곳으로
    public static float TraySnap(float x, float max, float cell)
    {
        var c = Math.Max(0, Math.Min(max, (float)Math.Floor(x / cell + 0.5) * cell));
        return Math.Abs(x - max) < Math.Abs(x - c) ? max : c;
    }

    // 다음에 할 일 안내 (글씨 대신 빛남 · 두근)
    bool GloveJob(MoldSlot s) => s.Done;
    public bool Glows(int i)
    {
        var s = Slots[i];
        return InFront(i) && ((s.St == "empty" && Pick != null && Pick.Kind == "batter") || CanAdd(s) || (Glove && (s.St == "open" || GloveJob(s))));
    }
    public bool GlovePulse() => !Glove && Enumerable.Range(0, N).Any(i => InFront(i) && GloveJob(Slots[i]));
    public bool HandlePulse(int i) => Glove && Slots[i].St == "cookA" && Slots[i].Done && InFront(i) && !AutoFlip;   // 광고 보상 중엔 저절로 뒤집혀서 안 깜빡
    public bool BatterPulse => Pick == null;   // 처음엔 반죽 그릇(마지막에 쓴 반죽)부터
}
