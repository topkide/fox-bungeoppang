// 원형 틀: 프로토타입 buildBake()의 틀 부분 · drawSlot() · step()의 칸 부분 · bindWheel() · tapSlot()의 소리와 움직임
// 틀 안 좌표 = 230 × 230 (가운데 115,115). 틀 영역 256 × 256을 K배로 키워 화면 (195, 596)에 둠 (원판 290, 재료 쟁반 아래)
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[NoAutoStaticsCleanup]   // 바뀌지 않는 색 값만 있음
public class MoldWheel
{
    public const float K = 290f / 230, CX = 195, CY = 596;   // 굽기 화면 앞 테두리도 이 값을 씀
    // 칸 중심 반지름 · 칸 크기: 칸 수에 따라 (docs/design-spec.md 원형 틀 조각 표: 6 · 8칸 73.6 · 10칸 75.9 · 12칸 80.5에 88%)
    static float RC => Day.N <= 8 ? 73.6f : Day.N <= 10 ? 75.9f : 80.5f;
    static float SlotScale => Day.N <= 10 ? 1 : .88f;
    static readonly Color GaugeBg = Ui.Hex("#5b4a52"), Cooking = Ui.Hex("#ffb347"), Ready = Ui.Hex("#7bd36b");

    readonly Day d;
    readonly BakeScreen s;
    RectTransform wheel;
    readonly RectTransform[] slot = new RectTransform[Day.N], stamps = new RectTransform[Day.N], gauge = new RectTransform[Day.N], handle = new RectTransform[Day.N];
    readonly RawImage[] pic = new RawImage[Day.N], glow = new RawImage[Day.N], handlePic = new RawImage[Day.N];
    readonly Image[] gaugeFill = new Image[Day.N];
    readonly RectTransform[] cost = new RectTransform[Day.N];
    float arcGlow;   // 앞 테두리 주황 빛남이 남은 시간(초)

    public MoldWheel(Day d, BakeScreen s) { this.d = d; this.s = s; }

    public void Build(Transform area)
    {
        var a0 = Ui.Center(area, CX, CY, 256, 256, 0, "wheelArea");
        a0.localScale = new Vector3(K, K, 1);
        var hit = Ui.Node(a0, 0, 0, 256, 256, "hit");   // 투명 원판: 칸 사이 빈 곳을 눌러도 돌림
        hit.gameObject.AddComponent<Image>().color = Color.clear;
        hit.gameObject.AddComponent<CircleHit>();
        a0.gameObject.AddComponent<WheelInput>().Init(d, this);

        wheel = Ui.Center(a0, 128, 128, 230, 230, 0, "wheel");
        Ui.Img(wheel, "props/mold/prop_mold_disc", 0, 0, 230, 230);
        for (int i = 0; i < Day.N; i++)
        {
            float a = Day.SlotBase(i), r = a * Mathf.Deg2Rad, dv = (a + Day.Step / 2) * Mathf.Deg2Rad;
            var div = Ui.Center(wheel, 115 + 66.7f * Mathf.Cos(dv), 115 + 66.7f * Mathf.Sin(dv), 6, 59, a + Day.Step / 2 + 90, "divider");
            Ui.Img(div, "props/mold/prop_mold_divider", 0, 0, 6, 59);

            slot[i] = Ui.Center(wheel, 115 + RC * Mathf.Cos(r), 115 + RC * Mathf.Sin(r), 56, 39, a, "slot" + i);
            slot[i].localScale = Vector3.one * SlotScale;
            Target(slot[i], i, false);
            glow[i] = Ui.Glow(slot[i], "props/mold/prop_mold_slot_empty", 0, 0, 56, 39);
            pic[i] = Ui.Img(slot[i], "props/mold/prop_mold_slot_empty", 0, 0, 56, 39);
            stamps[i] = Ui.Center(slot[i], 28, 19.5f, 56, 39, 0, "stamps");

            gauge[i] = Ui.Center(wheel, 115 + 42.5f * Mathf.Cos(r), 115 + 42.5f * Mathf.Sin(r), 18, 18, 0, "gauge");
            Ui.Disc(gauge[i], 0, 0, 18, GaugeBg);
            gaugeFill[i] = Ui.Disc(gauge[i], 0, 0, 18, Cooking, 0);
            Ui.Img(gauge[i], "props/mold/prop_mold_gauge_ring", 0, 0, 18, 18);

            handle[i] = Ui.Center(wheel, 115 + 117.3f * Mathf.Cos(r), 115 + 117.3f * Mathf.Sin(r), 34, 40, a + 90, "handle" + i);
            Target(handle[i], i, true);
            handlePic[i] = Ui.Img(handle[i], "props/mold/prop_mold_handle", 11, 9.5f, 12, 21);
        }
        Ui.Img(wheel, "props/mold/prop_mold_hub", 92, 92, 46, 46);
        for (int i = 0; i < Day.N; i++) DrawSlot(i);
    }

    // 손가락이 닿는 투명 면 + 어느 칸인지 (그림은 누름을 받지 않음: 다시 그려도 손가락을 놓치지 않게)
    static void Target(RectTransform r, int i, bool isHandle)
    {
        r.gameObject.AddComponent<Image>().color = Color.clear;
        var h = r.gameObject.AddComponent<WheelHit>();
        h.i = i;
        h.handle = isHandle;
    }

    public void DrawSlot(int i)
    {
        var sl = d.Slots[i];
        var name = sl.St == "open" ? "prop_mold_slot_batter_" + sl.Batter
            : sl.St == "cookB" && sl.P >= 1 ? "prop_mold_slot_done_" + sl.Batter   // 다 구워지면 뚜껑이 열려 노릇한 붕어빵이 보임
            : sl.St == "locked" ? "prop_mold_slot_locked" : sl.St == "empty" ? "prop_mold_slot_empty" : "prop_mold_slot_closed";
        pic[i].texture = Art.Tex("props/mold/" + name);
        pic[i].enabled = pic[i].texture != null;
        glow[i].texture = sl.St == "locked" ? null : Art.Tex("ui/gen/glow/" + name);   // 잠긴 칸은 빛나지 않음

        foreach (Transform c in stamps[i]) Object.Destroy(c.gameObject);
        if (sl.St != "locked" && sl.St != "empty" && sl.Fill.Count > 0)
        {
            int n = sl.Fill.Count;
            float x = (56 - (n * 22 + (n - 1) * 2)) / 2f;
            for (int k = 0; k < n; k++) Ui.Img(stamps[i], GameRes.Stamp(sl.Fill[k]), x + k * 24, (39 - 22) / 2f, 22, 22);
        }
        gauge[i].gameObject.SetActive(sl.Cooking);
        handle[i].gameObject.SetActive(sl.St != "locked");
    }

    // 매 프레임: 틀 회전 · 도장 똑바로 · 게이지 · 손잡이 · 빛남 · 다 익은 칸
    public void Tick(List<int> done)
    {
        wheel.localEulerAngles = new Vector3(0, 0, -d.Rot);
        for (int i = 0; i < Day.N; i++)
        {
            var sl = d.Slots[i];
            stamps[i].rotation = Quaternion.identity;
            if (sl.Cooking)
            {
                gaugeFill[i].fillAmount = sl.P;
                gaugeFill[i].color = sl.P >= 1 ? Ready : Cooking;
            }
            var hp = Art.Tex(sl.St == "cookA" && sl.Done ? "props/mold/prop_mold_handle_glow" : "props/mold/prop_mold_handle");
            if (handlePic[i].texture != hp) handlePic[i].texture = hp;
            Tween.Pulse(handlePic[i].rectTransform, d.HandlePulse(i));
            glow[i].enabled = d.Glows(i) && glow[i].texture != null;
        }
        if (done != null)
            foreach (var i in done) { DrawSlot(i); Sound.Sfx("done"); }   // 앞면: 뒤집을 차례 / 뒷면: 뚜껑이 열림
        foreach (var i in d.AutoFlipped) { Flip(i); AutoSparkle(i); }   // 광고 보상 자동 뒤집기: 손으로 뒤집을 때와 같음 + 작은 반짝
        d.AutoFlipped.Clear();
        if (arcGlow > 0 && (arcGlow -= Time.deltaTime) <= 0) s.ArcGlow.gameObject.SetActive(false);
    }

    void Flip(int i)
    {
        Sound.Sfx("flip");
        Tween.Keys(slot[i], 0.26f, Vector2.one, new Vector2(1, .1f), Vector2.one);
        DrawSlot(i);
    }

    // 저절로 뒤집혔다는 표시: 칸 가운데 반짝이 0 → 1.2 → 0 (0.4초)
    void AutoSparkle(int i)
    {
        var c = SlotCenter(i);
        var sp = Ui.Center(s.Fx, c.x, c.y, 30, 30, 0, "auto-flip");
        Ui.Img(sp, "ui/gen/fx_sparkle", 0, 0, 30, 30).raycastTarget = false;
        Tween.Keys(sp, .4f, Vector2.zero, Vector2.one * 1.2f, Vector2.zero);
        Tween.After(sp, .4f, () => Object.Destroy(sp.gameObject));
    }

    public RectTransform Slot(int i) => slot[i];

    // 칸 i의 화면 가운데 (끌어낸 붕어빵이 돌아갈 곳)
    public Vector2 SlotCenter(int i)
    {
        float a = (Day.SlotBase(i) + d.Rot) * Mathf.Deg2Rad;
        return new Vector2(CX + RC * K * Mathf.Cos(a), CY + RC * K * Mathf.Sin(a));
    }

    public void Tap(int i)
    {
        int spent = d.Spent;
        var r = d.Tap(i);
        d.Tutor?.On(Tutorial.TapEv(r, i));
        if (d.Spent > spent)   // 재료비: 칸 위에 빨간 '-n', 칸마다 마지막 것만
        {
            if (cost[i]) Object.Destroy(cost[i].gameObject);
            var c = SlotCenter(i);
            cost[i] = Ui.Float(s.Fx, "-" + Names.Won(d.Spent - spent), c.x - 18, c.y - 40, true);
        }
        switch (r)
        {
            case TapResult.Shake: Tween.Shake(slot[i]); break;
            case TapResult.NeedGlove: Tween.Shake(s.Glove); Tween.Shake(slot[i]); break;   // 장갑이 필요한 칸이면 장갑 버튼도 흔들림
            case TapResult.OutOfReach:
                s.ArcGlow.gameObject.SetActive(true);   // 켠 다음에 흔듦: 꺼진 채 붙이면 제자리를 못 잼
                Tween.Shake(s.Arc); Tween.Shake(s.ArcGlow);
                arcGlow = 0.32f;
                break;
            case TapResult.Poured: Sound.Sfx("pour"); Game.I.Persist(); DrawSlot(i); s.BadgePop(); break;
            case TapResult.Added: Sound.Sfx("plop"); Game.I.Persist(); DrawSlot(i); s.BadgePop(); break;
            case TapResult.Closed: Sound.Sfx("lid"); DrawSlot(i); break;
            case TapResult.Flipped: Flip(i); break;
            case TapResult.Hop: Tween.Keys(slot[i], 0.22f, Vector2.one, Vector2.one * 1.1f, Vector2.one); break;   // 다 구운 건 끌어서 꺼냄 (Drag)
        }
    }
}

// 틀 영역 하나가 누름 · 끌기 · 뗌을 받음: 7px 넘게 움직이면 돌리기, 아니면 뗀 칸을 탭 (프로토타입 bindWheel)
public class WheelInput : MonoBehaviour, IInitializePotentialDragHandler, IPointerDownHandler, IDragHandler, IPointerUpHandler
{
    Day d;
    MoldWheel w;
    bool active, drag, grabbing;   // grabbing: 장갑으로 다 구운 칸을 눌러 끌기(Drag)로 넘김
    int id;                        // 누른 손가락 (다른 손가락은 무시)
    Vector2 downP;
    float a;
    WheelHit target;

    public void Init(Day day, MoldWheel wheel) { d = day; w = wheel; }

    // 일시정지되면 누름을 잊음: 뗌을 못 받고 남은 누름(다른 손가락 번호로 오는 다음 누름을 계속 막음)이 여기서 풀림
    void Update() { if (d != null && d.Paused) active = grabbing = false; }

    static float Ang(Vector2 p) => Mathf.Atan2(p.y - MoldWheel.CY, p.x - MoldWheel.CX) * Mathf.Rad2Deg;

    public void OnInitializePotentialDrag(PointerEventData e) => e.useDragThreshold = false;

    bool Gone => Game.I.Bake?.Wheel != w;   // 메인으로 간 직후 남은 입력: 지난 화면의 틀을 건드리지 않음

    public void OnPointerDown(PointerEventData e)
    {
        if (Gone) return;
        var dr = Game.I.Bake.Drag;
        if ((active && e.pointerId != id) || dr.Active || d.Paused) return;   // 다른 손가락이 돌리거나 끄는 중 (같은 손가락이면 뗌을 못 받고 남은 것이라 새로 시작)
        var go = e.pointerPressRaycast.gameObject;
        target = go ? go.GetComponentInParent<WheelHit>() : null;
        active = true;
        id = e.pointerId;
        var src = new Src { From = From.Slot, I = target ? target.i : 0 };
        grabbing = target && !target.handle && d.CanGrab(src);   // 돌리지 않고 붕어빵을 집음
        if (grabbing) { dr.Down(src, e); return; }
        downP = Game.ToStage(e.position);
        a = Ang(downP);
        drag = false;
    }

    public void OnDrag(PointerEventData e)
    {
        if (!active || e.pointerId != id || Gone) return;
        if (grabbing) { Game.I.Bake.Drag.Move(e); return; }
        if (d.Paused) return;   // 누른 채 일시정지되면 돌리지 않음
        var p = Game.ToStage(e.position);
        if (!drag && Vector2.Distance(p, downP) > 7) drag = true;
        if (!drag || d.Tutor != null) return;   // 튜토리얼 날은 틀을 돌리지 않음 (앞 3칸만 씀)
        var now = Ang(p);
        d.Turn(Day.DeltaAngle(a, now));   // 왼쪽 아래(±180°)를 지나도 한 바퀴 튀지 않음
        a = now;
    }

    public void OnPointerUp(PointerEventData e)
    {
        if (!active || e.pointerId != id || Gone) return;
        active = false;
        if (grabbing) { grabbing = false; Game.I.Bake.Drag.Up(e); return; }
        if (drag) d.Snap();               // 칸 하나가 정면에 오게 맞춤 (멈춘 동안 뗐어도 자리는 맞춤)
        else if (target && !d.Paused) w.Tap(target.i);   // 손잡이 = 그 칸. 일시정지 팝업 뒤에서 붓지 않게
    }
}

public class WheelHit : MonoBehaviour
{
    public int i;
    public bool handle;
}

// 틀 영역(256 × 256) 안의 원 안쪽만 누름을 받음 (CSS border-radius: 50%)
public class CircleHit : MonoBehaviour, ICanvasRaycastFilter
{
    public bool IsRaycastLocationValid(Vector2 sp, Camera cam)
    {
        var r = (RectTransform)transform;
        return RectTransformUtility.ScreenPointToLocalPointInRectangle(r, sp, cam, out var p) && (p - r.rect.center).magnitude <= 128;
    }
}
