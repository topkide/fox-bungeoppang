// 작은 움직임: 흔들기(.shake 0.32초 좌우 4px), 두근(.pulse 0.9초 1 → 1.08 → 1 반복)
using UnityEngine;

public static class Tween
{
    public static void Shake(RectTransform r) => Fx(r).shake = 0;
    public static void Pulse(RectTransform r) => Fx(r).pulse = true;

    static TweenFx Fx(RectTransform r) => r.TryGetComponent(out TweenFx f) ? f : r.gameObject.AddComponent<TweenFx>();
}

public class TweenFx : MonoBehaviour
{
    public float shake = -1;   // 흔드는 중이면 지난 시간(초)
    public bool pulse;
    Vector2 home;
    float pt;

    void Awake() => home = ((RectTransform)transform).anchoredPosition;

    void Update()
    {
        var r = (RectTransform)transform;
        if (shake >= 0)
        {
            shake += Time.deltaTime;
            var p = shake / 0.32f;
            var dx = p < .25f ? -4 * p / .25f : p < .75f ? -4 + 8 * (p - .25f) / .5f : 4 - 4 * (p - .75f) / .25f;
            if (p >= 1) { shake = -1; dx = 0; }
            r.anchoredPosition = home + new Vector2(dx, 0);
        }
        if (pulse)
        {
            pt = (pt + Time.deltaTime) % 0.9f;
            r.localScale = Vector3.one * (1 + 0.04f * (1 - Mathf.Cos(2 * Mathf.PI * pt / 0.9f)));
        }
    }
}
