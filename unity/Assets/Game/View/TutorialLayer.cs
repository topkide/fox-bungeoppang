// 첫 튜토리얼 안내 층 (docs/dev/2026-12-13-tutorial.md 1절): 어둡게 + 구멍(노란 테두리) · 손가락(탭 · 끌기) · 여우 말
// 단계 표는 Core Tutorial. 매 프레임 지금 단계의 구멍 이름 → 지금 화면 노드 자리를 다시 재서 따라감 (사서 메인을 다시 그려도)
// 누름은 구멍 안만 지나감 (가볍게 = 안 보이는 구멍, 기다림 = 다 막음). 일시정지 버튼은 늘 지나감 (튜토리얼 날엔 흔들림)
// 마무리 말(⑩ 끝)은 누름을 안 막음: 아무 데나 누르거나 4초면 말풍선이 0.3초 동안 사라지며 끝 (누른 것은 그대로 됨)
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.UI;

[NoAutoStaticsCleanup]   // 색 값 · 만든 그림 보관뿐 (지워졌으면 다시 만듦)
public class TutorialLayer : MonoBehaviour, ICanvasRaycastFilter
{
    const int TW = 195, TH = 422;                 // 어둡게 그림 = 무대 반 크기 (늘려서 그리면 구멍 가장자리가 부드러움)
    const float Pad = 6, Radius = 14, Ring = 3;   // 구멍은 노드보다 6 넓게, 둥글기 14, 노란 테두리 3 (구멍 바깥에)
    const float TalkW = 276, TalkX = 20 + 64 + 12, FontSize = 17, LineH = 17 * 1.3f;
    static readonly Color Yellow = Ui.Hex("#ffe27a"), Brown = Ui.Hex("#6b3f2a"), Paper = Ui.Hex("#fff7e8"), Face = Ui.Hex("#ffe8c4");
    static Sprite ringSprite, talkSprite, tailSprite;

    RawImage dim;
    Texture2D tex;
    RectTransform rings, talk, hand, tip, ring, ghost;
    RawImage ringPic;
    CanvasGroup handAlpha;
    readonly List<Rect> holes = new List<Rect>();
    readonly List<Rect> drawn = new List<Rect>();
    bool blocking, dark, drawnDark;
    Rect? pass;            // 일시정지 버튼
    string talkKey, handKey;
    float t;               // 손가락 반복 시각
    Vector2 at;            // 손가락 끝 (무대 px)
    float finale, gone = -1;   // 마무리 말이 떠 있던 시간 · 사라지기 시작한 뒤 시간
    bool rushed;               // ⑩ 쟁반 첫 판매를 당겼음
    CanvasGroup talkAlpha;

    public static TutorialLayer Build(Transform stage)
    {
        var r = Ui.Node(stage, 0, 0, 390, 844, "tutorial");
        var l = r.gameObject.AddComponent<TutorialLayer>();
        l.dim = r.gameObject.AddComponent<RawImage>();   // 막기도 이것 (구멍 밖만, IsRaycastLocationValid)
        l.dim.color = Color.clear;
        l.rings = Ui.Node(r, 0, 0, 390, 844, "rings");
        var h = Ui.Node(r, 0, 0, 390, 844, "hand");
        l.handAlpha = h.gameObject.AddComponent<CanvasGroup>();
        l.handAlpha.blocksRaycasts = false;
        l.ghost = Ui.Node(h, 0, 0, 0, 0, "ghost");
        l.ghost.gameObject.AddComponent<CanvasGroup>().alpha = .6f;
        l.ring = Ui.Center(h, 0, 0, 48, 48, 0, "ring");
        l.ringPic = Ui.Img(l.ring, "ui/gen/fx_ring", 0, 0, 48, 48);
        // 손가락 그림 56 × 64, 손가락 끝 = 그림의 (18, 3): 피벗을 끝에 두면 자리 = 끝, 꾹 누르기도 끝 기준
        l.hand = Ui.Node(h, 0, 0, 56, 64, "finger");
        l.hand.pivot = new Vector2(18 / 56f, 1 - 3 / 64f);
        Ui.Img(l.hand, "ui/gen/tut_hand", 0, 0, 56, 64);
        h.gameObject.SetActive(false);
        return l;
    }

    void LateUpdate()
    {
        var tut = Game.I.Tut;
        if (!tut.Active) { if (!Fade()) Destroy(gameObject); return; }
        var here = Here();
        if (tut.Step.Next == "fx" && here == "main" && !UpgradeFx.Busy) tut.On("fx");   // 강화 연출이 끝남
        if (tut.Step.Next == "caseSold" && here == "main" && !rushed) { rushed = true; Game.I.Town.ServeIn = 1; }   // ⑩ 쟁반: 뜨고 1초 뒤 첫 판매 (TownView.Sold → caseSold)
        var step = tut.Step;
        Place();

        bool show = step.Screen == here;   // 다른 화면이면 아무것도 안 보이고 막지 않음 (끼임 방지)
        blocking = show && step.Kind != Guide.Finale;
        holes.Clear();
        if (blocking) foreach (var n in step.Holes) if (Hole(n) is Rect r) holes.Add(Grow(r, Pad));
        pass = blocking && Game.I.Bake != null ? Bounds(Game.I.Bake.Pause) : null;
        dark = blocking && step.Kind == Guide.Strong;
        Dim();
        Talk(show ? step : null);
        Hand(show ? step.Hand : null);
        if (step.Kind == Guide.Finale) Finale(show);
    }

    // ── 마무리 말: [붕어빵 만들기]가 천천히 두근 (1 → 1.06배, 1초마다). 누름(뗄 때 눌리는 버튼보다 먼저) 또는 4초 → 끝, 메인을 떠나면(굽기 · 팝업) 바로 끝 ──

    void Finale(bool show)
    {
        var make = Game.I.Main.Make;
        finale += Time.unscaledDeltaTime;
        var p = UnityEngine.InputSystem.Pointer.current;
        if (show && finale < 4 && !(p != null && p.press.wasPressedThisFrame)) { if (make) Tween.Pulse(make, true, 1.06f, 1); return; }
        if (make) Tween.Pulse(make, false);
        if (show) gone = 0;   // 메인에서 끝나면 말풍선이 사라지는 동안 층을 남김
        Game.I.Tut.On("end");
    }

    // 끝난 뒤 말풍선이 0.3초 동안 사라짐 (그동안 층을 남겨 둠, 누름은 안 막음). 다 사라졌으면 false
    bool Fade()
    {
        if (gone < 0 || !talk) return false;
        gone += Time.unscaledDeltaTime;
        if (!talkAlpha) talkAlpha = talk.gameObject.AddComponent<CanvasGroup>();
        talkAlpha.alpha = 1 - gone / .3f;
        return gone < .3f;
    }

    // 지금 보이는 화면: 영수증(출력 연출 중이면 안내 없음 · 안 막음, 탭하면 건너뜀) · 굽기 · 다른 팝업 · 메인
    static string Here() => Popups.IsOpen("result") ? (Popups.Printing ? "printing" : "receipt") : Game.I.Bake != null ? "bake" : Popups.AnyOpen ? "popup" : "main";

    // 굽기 화면에선 끄는 그림 · 떠오르는 글자 아래 (어둡게 위로 보이게), 나머지는 무대 맨 위 (팝업 · 강화 연출 위)
    void Place()
    {
        var b = Game.I.Bake;
        bool inBake = b != null && !Popups.AnyOpen;
        var p = inBake ? b.Fx.parent : Game.I.Stage;
        if (transform.parent != p) transform.SetParent(p, false);
        int me = transform.GetSiblingIndex();
        if (!inBake) { if (me != p.childCount - 1) transform.SetAsLastSibling(); }
        else if (me + 1 != b.Fx.GetSiblingIndex()) transform.SetSiblingIndex(b.Fx.GetSiblingIndex() - (me < b.Fx.GetSiblingIndex() ? 1 : 0));
    }

    public bool IsRaycastLocationValid(Vector2 sp, Camera cam)
    {
        if (!blocking) return false;
        var p = Game.ToStage(sp);
        foreach (var h in holes) if (h.Contains(p)) return false;
        return !(pass is Rect pr && pr.Contains(p));
    }

    // ── 구멍 이름 → 지금 화면 자리 (무대 px) ──

    static (string kind, int k) Split(string name)
    {
        int c = name.IndexOf(':');
        return c < 0 ? (name, 0) : (name.Substring(0, c), int.TryParse(name.Substring(c + 1), out var k) ? k : 0);
    }

    static Rect? Hole(string name)
    {
        var (kind, k) = Split(name);
        var m = Game.I.Main;
        switch (kind)
        {
            case "make": return Bounds(m.Make);
            case "buy": return Bounds(m.Buy);
            case "upArrow": return Bounds(m.Arrow);
            case "home": return Bounds(Popups.Home);
            case "rcTray": return Bounds(Popups.RcTray) is Rect t ? new Rect(t.x, t.y + 4, t.width, t.height - 8) : (Rect?)null;   // 위아래 4 안으로: 밝힌 테두리가 위 '재료비' 글자를 덮지 않게
            case "tray": return new Rect(124, 266, 72, 40);   // 노점 쟁반 (배경 그림 안, 진열장 보드의 주황 점선 자리)
        }
        var b = Game.I.Bake;
        if (b == null) return null;
        switch (kind)
        {
            case "bowl": case "tub": return b.Picks.TryGetValue(name, out var tr) ? Bounds(tr) : null;
            case "glove": return Bounds(b.Glove);
            case "slot": return Bounds(b.Wheel.Slot(k));
            case "cust": return Bounds(b.Sale.CustRoot(k));
            case "bubble":   // 손님 말풍선 (SaleArea.DrawCust: 바탕 노드 안 (12, 10) 84 × 72)
                var c = Bounds(b.Sale.CustRoot(k));
                return c is Rect cr ? new Rect(cr.x + 12, cr.y + 10, 84, 72) : (Rect?)null;
            case "bag": return Bounds(b.Sale.BagRoot(k));
            case "lane": return Bounds(b.Sale.LaneRoot(k));
        }
        return null;
    }

    // 노드의 네 모서리를 감싸는 무대 사각형 (돌아간 틀 칸도)
    static Rect? Bounds(RectTransform r)
    {
        if (!r) return null;
        var w = new Vector3[4];
        r.GetWorldCorners(w);
        float x0 = 1e9f, y0 = 1e9f, x1 = -1e9f, y1 = -1e9f;
        foreach (var c in w)
        {
            var p = Game.ToStage(RectTransformUtility.WorldToScreenPoint(null, c));
            x0 = Mathf.Min(x0, p.x); y0 = Mathf.Min(y0, p.y); x1 = Mathf.Max(x1, p.x); y1 = Mathf.Max(y1, p.y);
        }
        return Rect.MinMaxRect(x0, y0, x1, y1);
    }

    static Rect Grow(Rect r, float d) => new Rect(r.x - d, r.y - d, r.width + 2 * d, r.height + 2 * d);

    // 손가락이 가리키는 점: 끌기는 Drag와 같은 집는 곳 · 놓는 곳, 나머지는 노드 가운데
    static Vector2 Point(string name)
    {
        var (kind, k) = Split(name);
        switch (kind)
        {
            case "slot": return Game.I.Bake.Wheel.SlotCenter(k);
            case "cust": return new Vector2(Day.CustX[k], 150);
            case "bag": return new Vector2(Day.BagX[k] + Day.BagC, Day.BagY + 28);   // 봉투 아래쪽: 집으면 봉투째, 놓으면 끄는 그림(26 위)이 봉투에 닿음
            case "lane": return new Vector2(Day.ShelfX[k], 301);
        }
        return Hole(name) is Rect r ? r.center : Vector2.zero;
    }

    // ── 어둡게 + 노란 테두리: 구멍이 바뀔 때만 다시 칠함 ──

    void Dim()
    {
        if (dark == drawnDark && Same()) return;
        drawn.Clear();
        drawn.AddRange(holes);
        drawnDark = dark;
        foreach (Transform c in rings) Destroy(c.gameObject);
        if (!dark) { dim.texture = null; dim.color = Color.clear; return; }

        if (!tex) tex = new Texture2D(TW, TH, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        var px = new Color32[TW * TH];
        for (int y = 0; y < TH; y++)
            for (int x = 0; x < TW; x++)
            {
                var p = new Vector2(x * 2 + 1, 844 - (y * 2 + 1));   // 그림 아래 줄 = 무대 아래
                float d = 1e9f;
                foreach (var h in holes) d = Mathf.Min(d, Sdf(p, h, Radius));
                px[y * TW + x] = new Color32(0, 0, 0, (byte)(158 * Mathf.Clamp01((d + 1) / 2)));   // 62%
            }
        tex.SetPixels32(px);
        tex.Apply();
        dim.texture = tex;
        dim.color = Color.white;

        ringSprite = ringSprite ? ringSprite : Round(Color.clear, Yellow, Radius + Ring, Ring);
        foreach (var h in holes)
        {
            var g = Grow(h, Ring);
            var im = Ui.Node(rings, g.x, g.y, g.width, g.height, "ring").gameObject.AddComponent<Image>();
            im.sprite = ringSprite;
            im.type = Image.Type.Sliced;
            im.raycastTarget = false;
        }
    }

    bool Same()
    {
        if (drawn.Count != holes.Count) return false;
        for (int i = 0; i < holes.Count; i++)
            if (Vector2.Distance(drawn[i].min, holes[i].min) > .5f || Vector2.Distance(drawn[i].max, holes[i].max) > .5f) return false;
        return true;
    }

    // 둥근 네모까지 거리 (안 = 음수)
    static float Sdf(Vector2 p, Rect r, float rad)
    {
        var q = new Vector2(Mathf.Abs(p.x - r.center.x) - (r.width / 2 - rad), Mathf.Abs(p.y - r.center.y) - (r.height / 2 - rad));
        return Vector2.Max(q, Vector2.zero).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0) - rad;
    }

    // 9칸 둥근 네모 그림 (1pt = 4px): 안 fill, 테두리 line 두께 w, 둥글기 rad
    static Sprite Round(Color fill, Color line, float rad, float w)
    {
        int b = Mathf.CeilToInt(rad * 4) + 2, n = b * 2 + 4;
        var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        var px = new Color[n * n];
        var box = new Rect(0, 0, n / 4f, n / 4f);
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float d = Sdf(new Vector2((x + .5f) / 4, (y + .5f) / 4), box, rad) * 4;   // px
                var c = Color.Lerp(line, fill, Mathf.Clamp01(-(d + w * 4) + .5f));
                c.a *= Mathf.Clamp01(.5f - d);
                px[y * n + x] = c;
            }
        t.SetPixels(px);
        t.Apply();
        return Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(.5f, .5f), 400, 0, SpriteMeshType.FullRect, new Vector4(b, b, b, b));
    }

    // ── 여우 말: x 20, 말풍선 위 = 단계표 y. 얼굴 동그라미 64 + 꼬리 + 말풍선 276 (Jua 17, 두 줄까지). 나타날 때 0.2초 톡 ──

    void Talk(TutStep s)
    {
        var key = s?.Line == null ? null : s.Line + "@" + s.Y;
        if (key == talkKey) return;   // 같은 말풍선이 이어지면 다시 안 읽음 (3a → 3b)
        talkKey = key;
        Sound.Voice(s?.Line == null ? null : s.Voice);   // 새 말풍선이면 앞 목소리를 끊고 읽음, 없어지면 끊기만
        if (talk) Destroy(talk.gameObject);
        talk = null;
        if (key == null) return;

        var lines = new List<string>();
        foreach (var part in s.Line.Split('\n')) lines.AddRange(Ui.Wrap(part, (int)FontSize, TalkW - 28));
        float h = 20 + lines.Count * LineH, cy = h / 2;
        talk = Ui.Center(transform, 195, s.Y + cy, 390, h, 0, "talk");   // 가운데 피벗: 톡 커지게
        talk.SetSiblingIndex(rings.GetSiblingIndex() + 1);   // 손가락 아래

        tailSprite = tailSprite ? tailSprite : Round(Paper, Brown, 3, 3);
        talkSprite = talkSprite ? talkSprite : Round(Paper, Brown, 16, 3);
        var tail = Ui.Center(talk, TalkX, cy, 16, 16, 45, "tail").gameObject.AddComponent<Image>();
        tail.sprite = tailSprite;
        tail.type = Image.Type.Sliced;   // 테두리 두께 3 그대로
        tail.raycastTarget = false;
        var box = Ui.Node(talk, TalkX, 0, TalkW, h, "bubble").gameObject.AddComponent<Image>();
        box.sprite = talkSprite;
        box.type = Image.Type.Sliced;
        box.raycastTarget = false;
        var join = Ui.Node(talk, TalkX - .5f, cy - 7, 5, 14, "join").gameObject.AddComponent<Image>();   // 꼬리와 만나는 곳의 말풍선 테두리를 지움
        join.color = Paper;
        join.raycastTarget = false;
        Ui.Lines(talk, lines, TalkX + 14, 10, TalkW - 28, FontSize, LineH);

        // 얼굴: 임시로 여우 숨쉬기 첫 장면의 머리 (디자이너 얼굴 그림 128 × 128이 오면 교체)
        Ui.Disc(talk, 20, cy - 32, 64, Brown);
        var face = Ui.Disc(talk, 23, cy - 29, 58, Face);
        face.gameObject.AddComponent<Mask>();
        Ui.Img(face.transform, "characters/fox/frames/char_fox_idle_strip", -11, 5, 80, 80).uvRect = new Rect(0, 0, .25f, 1);

        Tween.Keys(talk, .2f, Vector2.one * .6f, Vector2.one * 1.06f, Vector2.one);
        if (s.Kind == Guide.Finale) Cheer(h);
    }

    // 마무리 말: 말풍선 둘레에 반짝이 7개가 0.6초 동안 차례로 톡 + 짧은 팡파레 (왼쪽 가운데는 꼬리 자리라 뺌)
    void Cheer(float h)
    {
        var anim = talk.gameObject.AddComponent<ReceiptAnim>();
        anim.Sfx(0, "unlock");
        var at = new[] { (0f, 0f), (.5f, 0f), (1f, 0f), (1f, .5f), (1f, 1f), (.5f, 1f), (0f, 1f) };
        for (int i = 0; i < at.Length; i++)
        {
            var (fx, fy) = at[i];
            var sp = Ui.Center(talk, TalkX + fx * TalkW + (fx - .5f) * 8, fy * h + (fy - .5f) * 8, 22, 22, 0, "sparkle");   // 테두리에서 4 바깥
            Ui.Img(sp, "ui/gen/fx_sparkle", 0, 0, 22, 22);
            anim.Track(i * .05f, .3f, q =>
            {
                sp.localScale = Vector3.one * ReceiptAnim.Key(q, .4f, 0, 1.15f, 0);
                sp.localEulerAngles = new Vector3(0, 0, -90 * q);
            });
        }
    }

    // ── 손가락: 탭 = 1.2초마다 꾹(0.9배) + 끝에서 빛 고리, 끌기 = 1.6초마다 꾹 → 0.9초 동안 옮김(반투명 그림이 붙어 감) → 떼고 사라짐 ──

    void Hand(string h)
    {
        var root = handAlpha.gameObject;
        if (h == null) { root.SetActive(false); handKey = null; return; }
        int k = h.IndexOf('>');
        var a = Point(k < 0 ? h : h.Substring(0, k));
        if (h != handKey)
        {
            if (handKey == null || k >= 0) at = a;   // 처음 · 끌기는 그 자리에서, 탭 대상만 바뀌면 미끄러져 감
            handKey = h;
            t = 0;
            foreach (Transform c in ghost) Destroy(c.gameObject);
            if (k >= 0) Ghost(Split(h.Substring(0, k)).kind);
            root.SetActive(true);
        }
        t += Time.unscaledDeltaTime;
        if (k < 0) TapAnim(a); else DragAnim(a, Point(h.Substring(k + 1)));
    }

    void Ghost(string from)
    {
        if (from == "bag")
        {
            Ui.Img(ghost, "ui/baking/ui_bag_closed", -33, -31, 66, 62);
            return;
        }
        var m = Config.Menu[Config.StarterMenu];
        Ui.Bung(ghost, m.Batter, m.Fill, 56, -28, -18);
    }

    void TapAnim(Vector2 p)
    {
        float u = t % 1.2f;
        at = Vector2.Lerp(at, p, Mathf.Min(1, Time.unscaledDeltaTime * 12));
        float s = u < .15f ? Mathf.Lerp(1, .9f, u / .15f) : u < .3f ? Mathf.Lerp(.9f, 1, (u - .15f) / .15f) : 1;
        Set(at, s, 1);
        ghost.gameObject.SetActive(false);
        float q = (u - .12f) / .45f;
        ring.gameObject.SetActive(q >= 0 && q <= 1);
        ring.anchoredPosition = new Vector2(at.x, -at.y);
        ring.localScale = Vector3.one * Mathf.Lerp(.3f, 1.4f, q);
        ringPic.color = new Color(1, 1, 1, 1 - q);
    }

    void DragAnim(Vector2 a, Vector2 b)
    {
        float u = t % 1.6f, s = .9f, alpha = 1;
        Vector2 p;
        if (u < .15f) { p = a; s = Mathf.Lerp(1, .9f, u / .15f); }
        else if (u < 1.05f) p = Vector2.Lerp(a, b, Mathf.SmoothStep(0, 1, (u - .15f) / .9f));
        else if (u < 1.25f) { p = b; float q = (u - 1.05f) / .2f; s = Mathf.Lerp(.9f, 1, q); alpha = 1 - q; }
        else { p = a; alpha = 0; }
        Set(p, s, alpha);
        ghost.gameObject.SetActive(u < 1.25f);
        ring.gameObject.SetActive(false);
    }

    void Set(Vector2 p, float s, float alpha)
    {
        hand.anchoredPosition = ghost.anchoredPosition = new Vector2(p.x, -p.y);
        hand.localScale = new Vector3(s, s, 1);
        handAlpha.alpha = alpha;
    }

    void OnDestroy()
    {
        Sound.Voice(null);   // 튜토리얼 층이 닫힘
        if (tex) Destroy(tex);
    }
}
