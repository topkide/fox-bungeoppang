// 작은 움직임: 흔들기(.shake 0.32초 좌우 4px), 두근(.pulse 0.9초 1 → 1.08 → 1 반복), 크기 키(뒤집기 · 톡)
// 크기는 CSS transform-origin처럼 가운데 기준: 피벗이 어디든 자리를 옮겨 가운데를 고정
// 옮기기(Move): 자리 · 크기 · 투명도를 함께 바꿈 (끄는 그림이 돌아가거나 날아감, 손님이 오고 감)
using System;
using UnityEngine;

public static class Tween
{
    public static void Shake(RectTransform r) => Fx(r).shake = 0;

    // 매 프레임 같은 값으로 불러도 됨 (켜진 채면 이어서 두근). 끄면 크기 1 · 원래 자리. peak · period = 가장 큰 크기 · 한 번 걸리는 초
    public static void Pulse(RectTransform r, bool on = true, float peak = 1.08f, float period = .9f)
    {
        if (on) { var x = Fx(r); x.pulse = true; x.pAmp = (peak - 1) / 2; x.pDur = period; return; }
        if (!r.TryGetComponent(out TweenFx f) || !f.pulse) return;
        f.pulse = false;
        f.pt = 0;
        f.Apply(Vector2.zero, Vector2.one);
    }

    // 크기를 같은 간격 키로 선형 보간, 끝나면 마지막 키 (뒤집기 (1,1)→(1,.1)→(1,1) 0.26초)
    public static void Keys(RectTransform r, float dur, params Vector2[] scales)
    {
        var f = Fx(r);
        f.keys = scales;
        f.kt = 0;
        f.kdur = dur;
    }

    // 지금 자리 · 크기 · 투명도에서 to(부모 안 px, 아래로 +) · scaleTo · alphaTo로. easeIn = t², 아니면 smoothstep(CSS ease 대신)
    public static void Move(RectTransform r, Vector2 to, float dur, float scaleTo = 1, float alphaTo = 1, bool easeIn = false, Action done = null)
    {
        var m = r.TryGetComponent(out MoveFx f) ? f : r.gameObject.AddComponent<MoveFx>();
        var g = r.TryGetComponent(out CanvasGroup cg) ? cg : r.gameObject.AddComponent<CanvasGroup>();
        g.blocksRaycasts = false;   // 투명도만 바꿈 (누름은 바탕 노드가 받음)
        m.Go(new Vector2(to.x, -to.y), dur, scaleTo, alphaTo, easeIn, done);
    }

    // 키 여러 개로 자리 · 크기 (CSS 키프레임처럼). 칸 사이는 선형, EaseIn 키는 다음 키까지 t². origin = 크기 기준점(피벗 좌표, (.5, 0) = 바닥 가운데). 끝나면 원래 자리 · 크기
    public static void Path(RectTransform r, float dur, Vector2 origin, params PathKey[] keys)
    {
        var f = r.TryGetComponent(out PathFx p) ? p : r.gameObject.AddComponent<PathFx>();
        f.Go(dur, origin, keys);
    }

    // s초 뒤에 a (r에 붙은 타이머: r이 지워지면 안 불림)
    public static void After(RectTransform r, float s, Action a)
    {
        var f = r.gameObject.AddComponent<AfterFx>();
        f.t = s;
        f.a = a;
    }

    static TweenFx Fx(RectTransform r) => r.TryGetComponent(out TweenFx f) ? f : r.gameObject.AddComponent<TweenFx>();
}

public struct PathKey
{
    public float At;          // 0~1
    public Vector2 Pos;       // 원래 자리에서 px, 아래가 +
    public Vector2 Scale;
    public bool EaseIn;       // 이 키부터 다음 키까지 t²
    public PathKey(float at, float x, float y, float sx, float sy, bool easeIn = false) { At = at; Pos = new Vector2(x, y); Scale = new Vector2(sx, sy); EaseIn = easeIn; }
}

public class PathFx : MonoBehaviour
{
    PathKey[] keys;
    Vector2 home, homeScale, origin;
    float t = -1, dur;

    public void Go(float d, Vector2 o, PathKey[] k)
    {
        var r = (RectTransform)transform;
        if (t >= 0) Set(Vector2.zero, Vector2.one);   // 하던 것은 원래 자리에서 다시
        else { home = r.anchoredPosition; homeScale = r.localScale; }
        dur = d; origin = o; keys = k; t = 0;
        Set(k[0].Pos, k[0].Scale);
    }

    void Update()
    {
        if (t < 0) return;
        t += Time.deltaTime;
        float p = dur > 0 ? Mathf.Clamp01(t / dur) : 1;
        int i = 0;
        while (i < keys.Length - 2 && p > keys[i + 1].At) i++;
        var a = keys[i]; var b = keys[i + 1];
        float u = b.At > a.At ? Mathf.Clamp01((p - a.At) / (b.At - a.At)) : 1;
        if (a.EaseIn) u *= u;
        Set(Vector2.Lerp(a.Pos, b.Pos, u), Vector2.Lerp(a.Scale, b.Scale, u));
        if (p < 1) return;
        t = -1;
        Set(Vector2.zero, Vector2.one);
    }

    void Set(Vector2 pos, Vector2 s)
    {
        var r = (RectTransform)transform;
        var sc = Vector2.Scale(homeScale, s);
        r.localScale = new Vector3(sc.x, sc.y, 1);
        r.anchoredPosition = home + new Vector2(pos.x, -pos.y) + Vector2.Scale(Vector2.Scale(r.pivot - origin, r.rect.size), s - Vector2.one);
    }
}

public class AfterFx : MonoBehaviour
{
    public float t;
    public Action a;

    void Update()
    {
        if ((t -= Time.deltaTime) > 0) return;
        Destroy(this);
        a?.Invoke();
    }
}

public class TweenFx : MonoBehaviour
{
    public float shake = -1;   // 흔드는 중이면 지난 시간(초)
    public bool pulse;
    public float pt, kt, kdur, pAmp = .04f, pDur = .9f;
    public Vector2[] keys;
    Vector2 home, last = Vector2.one;

    void Awake() => home = ((RectTransform)transform).anchoredPosition;

    void Update()
    {
        if (shake < 0 && !pulse && keys == null) return;
        float dx = 0;
        if (shake >= 0)
        {
            shake += Time.deltaTime;
            var p = shake / 0.32f;
            dx = p < .25f ? -4 * p / .25f : p < .75f ? -4 + 8 * (p - .25f) / .5f : 4 - 4 * (p - .75f) / .25f;
            if (p >= 1) { shake = -1; dx = 0; }
        }
        var s = Vector2.one;
        if (pulse)
        {
            pt = (pt + Time.deltaTime) % pDur;
            s *= 1 + pAmp * (1 - Mathf.Cos(2 * Mathf.PI * pt / pDur));
        }
        if (keys != null)
        {
            kt += Time.deltaTime;
            var k = Mathf.Clamp01(kdur > 0 ? kt / kdur : 1) * (keys.Length - 1);
            var i = Mathf.Min((int)k, keys.Length - 2);
            var ks = keys.Length == 1 ? keys[0] : Vector2.Lerp(keys[i], keys[i + 1], k - i);
            if (kt >= kdur) { ks = keys[keys.Length - 1]; keys = null; }
            s = Vector2.Scale(s, ks);
            last = ks;
        }
        else s = Vector2.Scale(s, last);
        Apply(new Vector2(dx, 0), s);
    }

    public void Apply(Vector2 off, Vector2 s)
    {
        var r = (RectTransform)transform;
        r.localScale = new Vector3(s.x, s.y, 1);
        r.anchoredPosition = home + off + Vector2.Scale(Vector2.Scale(r.pivot - new Vector2(.5f, .5f), r.rect.size), s - Vector2.one);
    }
}

// TweenFx와 따로: TweenFx는 Awake 때 자리를 기준으로 삼아서, 자리를 옮기는 움직임과 섞으면 서로 덮어씀
public class MoveFx : MonoBehaviour
{
    Vector2 p0, p1;
    float s0, s1, a0, a1, t = -1, dur;
    bool easeIn;
    Action done;

    public void Go(Vector2 to, float d, float scaleTo, float alphaTo, bool ein, Action onDone)
    {
        var r = (RectTransform)transform;
        p0 = r.anchoredPosition; p1 = to;
        s0 = r.localScale.x; s1 = scaleTo;
        a0 = GetComponent<CanvasGroup>().alpha; a1 = alphaTo;
        dur = d; easeIn = ein; done = onDone; t = 0;
    }

    void Update()
    {
        if (t < 0) return;
        t += Time.deltaTime;
        var k = dur > 0 ? Mathf.Clamp01(t / dur) : 1;
        var e = easeIn ? k * k : k * k * (3 - 2 * k);
        var r = (RectTransform)transform;
        r.anchoredPosition = Vector2.LerpUnclamped(p0, p1, e);
        var s = Mathf.LerpUnclamped(s0, s1, e);
        r.localScale = new Vector3(s, s, 1);
        GetComponent<CanvasGroup>().alpha = Mathf.LerpUnclamped(a0, a1, e);
        if (k < 1) return;
        t = -1;
        var cb = done;
        done = null;
        cb?.Invoke();
    }
}
