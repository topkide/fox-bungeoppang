// 작은 움직임: 흔들기(.shake 0.32초 좌우 4px), 두근(.pulse 0.9초 1 → 1.08 → 1 반복), 크기 키(뒤집기 · 톡)
// 크기는 CSS transform-origin처럼 가운데 기준: 피벗이 어디든 자리를 옮겨 가운데를 고정
using UnityEngine;

public static class Tween
{
    public static void Shake(RectTransform r) => Fx(r).shake = 0;

    // 매 프레임 같은 값으로 불러도 됨 (켜진 채면 이어서 두근). 끄면 크기 1 · 원래 자리
    public static void Pulse(RectTransform r, bool on = true)
    {
        if (on) { Fx(r).pulse = true; return; }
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

    static TweenFx Fx(RectTransform r) => r.TryGetComponent(out TweenFx f) ? f : r.gameObject.AddComponent<TweenFx>();
}

public class TweenFx : MonoBehaviour
{
    public float shake = -1;   // 흔드는 중이면 지난 시간(초)
    public bool pulse;
    public float pt, kt, kdur;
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
            pt = (pt + Time.deltaTime) % 0.9f;
            s *= 1 + 0.04f * (1 - Mathf.Cos(2 * Mathf.PI * pt / 0.9f));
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
