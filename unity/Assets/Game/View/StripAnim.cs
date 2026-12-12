// 한 줄 그림(여우 · 주민) 칸 바꾸기: CSS background-position처럼 uvRect를 옮긴다
using UnityEngine;
using UnityEngine.UI;

public class StripAnim : MonoBehaviour
{
    public RawImage target;
    public int frames;
    public int[] order;
    public float[] durations;   // 초
    int i;
    float t;

    public static StripAnim Play(RawImage target, int frames, int[] order, float[] durations)
    {
        var a = target.gameObject.AddComponent<StripAnim>();
        a.target = target; a.frames = frames; a.order = order; a.durations = durations;
        a.Apply();
        return a;
    }

    void Update()
    {
        t += Time.deltaTime;
        while (t >= durations[i]) { t -= durations[i]; i = (i + 1) % order.Length; Apply(); }
    }

    void Apply() => target.uvRect = new Rect((float)order[i] / frames, 0, 1f / frames, 1);
}
