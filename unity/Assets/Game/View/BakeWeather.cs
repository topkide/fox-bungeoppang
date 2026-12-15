// 굽기 화면 창밖 움직임 (docs/dev/2026-12-15-bake-bg-motion.md v2): 덤불 2(3칸 살랑 · 가끔 눈 털림) · 가로등 불빛 2 · 눈 두 겹 · 차양 덮개
// 입자 시스템 없이 RawImage를 Update에서 직접 옮김. 시간은 Time.deltaTime
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class BakeWeather : MonoBehaviour
{
    const float SX = 16, SY = 40, SW = 358, SH = 228;   // 눈 칸 = 창 안 (무대 pt)
    const string SnowS = "ui/baking/fx_snow_s", SnowM = "ui/baking/fx_snow_m", SnowL = "ui/baking/fx_snow_l";
    static readonly int[] ShakeOrder = { 2, 0, 2, 1 };

    class Flake { public RectTransform R; public float X, Y, Speed, Amp, Period, Phase; }
    class Bit { public RectTransform R; public RawImage Im; public Vector2 P, V; public float Age; }

    readonly List<Flake> flakes = new List<Flake>();
    readonly List<Bit> bits = new List<Bit>();
    readonly RawImage[] bush = new RawImage[2], glow = new RawImage[2];
    readonly StripAnim[] sway = new StripAnim[2];
    RectTransform snow;
    float t, nextShake, shakeT = -1;
    int shaking;

    // 배경 그림 바로 다음 (위 바 · 손님 · 진열대 · 틀은 모두 이 위)
    public static void Build(Transform layer)
    {
        var w = Ui.Node(layer, 0, 0, 390, 844, "weather");
        w.gameObject.AddComponent<Canvas>();   // 따로 묶어 그림: 눈이 매 프레임 움직여도 굽기 화면 전체를 다시 묶지 않게
        w.gameObject.AddComponent<BakeWeather>().Make(w);
    }

    void Make(RectTransform w)
    {
        // 덤불: 칸 1은 배경과 같은 그림. 평소 0.45초씩 엇박자
        bush[0] = Ui.Img(w, "backgrounds/baking/bake_bush_l", 89.12f, 83.79f, 67.79f, 37.71f);
        bush[1] = Ui.Img(w, "backgrounds/baking/bake_bush_r", 224.71f, 83.79f, 78.46f, 38.47f);
        var beat = new[] { .45f, .45f, .45f, .45f };
        sway[0] = StripAnim.Play(bush[0], 3, new[] { 1, 2, 1, 0 }, beat);
        sway[1] = StripAnim.Play(bush[1], 3, new[] { 1, 0, 1, 2 }, beat);

        // 가로등 불빛: 불 켜진 등 위 가운데
        glow[0] = Ui.Img(Ui.Center(w, 62.38f, 84.24f, 46, 46, 0, "lamp"), "ui/baking/fx_lamp_glow", 0, 0, 46, 46);
        glow[1] = Ui.Img(Ui.Center(w, 326.46f, 84.47f, 46, 46, 0, "lamp"), "ui/baking/fx_lamp_glow", 0, 0, 46, 46);

        // 눈 칸 = 창 안: 먼 눈 40 (뒤) → 가까운 눈 16 (앞) → 털린 눈 (나중에 생김)
        snow = Ui.Node(w, SX, SY, SW, SH, "snow");
        snow.gameObject.AddComponent<RectMask2D>();
        for (int i = 0; i < 40; i++) Add(SnowS, R(3, 5), R(16, 24), R(4, 8), R(6, 10), R(.7f, .9f));
        for (int i = 0; i < 16; i++) Add(i % 2 == 0 ? SnowM : SnowL, R(6, 9), R(30, 45), R(8, 12), R(5, 8), 1);

        Ui.Img(w, "backgrounds/baking/bake_awning", 0, 0, 390, 76.17f);   // 차양 덮개: 눈이 차양 앞으로 안 지나가게
        nextShake = R(6, 10);
    }

    static float R(float a, float b) => Random.Range(a, b);

    // 눈송이 하나: 크기 · 속도 · 흔들림 폭 · 주기 · 위상은 처음에 정함. 화면을 열 때 이미 내리고 있게 y도 무작위
    void Add(string path, float size, float speed, float amp, float period, float alpha)
    {
        var r = Ui.Center(snow, 0, 0, size, size, 0, "flake");
        Ui.Img(r, path, 0, 0, size, size).color = new Color(1, 1, 1, alpha);
        flakes.Add(new Flake { R = r, X = R(0, SW), Y = R(0, SH), Speed = speed, Amp = amp, Period = period, Phase = R(0, 2 * Mathf.PI) });
    }

    void Update()
    {
        float dt = Time.deltaTime;
        t += dt;
        for (int k = 0; k < 2; k++) glow[k].color = new Color(1, 1, 1, .55f + .25f * Mathf.Sin(2 * Mathf.PI * t / 2.4f + k * 1.7f));
        foreach (var f in flakes)
        {
            if ((f.Y += f.Speed * dt) > SH + 12) { f.Y = -12; f.X = R(0, SW); }   // 아래로 나가면 위에서 다시
            f.R.anchoredPosition = new Vector2(f.X + f.Amp * Mathf.Sin(2 * Mathf.PI * t / f.Period + f.Phase), -f.Y);
        }
        Shake(dt);
        for (int i = bits.Count - 1; i >= 0; i--)
        {
            var b = bits[i];
            b.Age += dt;
            if (b.Age >= 1.2f) { Destroy(b.R.gameObject); bits.RemoveAt(i); continue; }
            b.V.y += 60 * dt;   // 아래로 끌림
            b.P += b.V * dt;
            b.R.anchoredPosition = new Vector2(b.P.x, -b.P.y);
            b.Im.color = new Color(1, 1, 1, b.Age < .8f ? 1 : (1.2f - b.Age) / .4f);   // 마지막 0.4초에 사라짐
        }
    }

    // 6~10초마다 덤불 하나: 0.08초씩 {2, 0, 2, 1} 한 번 → 평소 순서로, 시작할 때 덤불 위 가운데에서 눈 4~5개가 톡
    void Shake(float dt)
    {
        if (shakeT < 0)
        {
            if ((nextShake -= dt) > 0) return;
            shaking = Random.Range(0, 2);
            shakeT = 0;
            sway[shaking].enabled = false;
            ShakeOff(shaking == 0 ? new Vector2(124, 90) : new Vector2(264, 90));
        }
        shakeT += dt;
        int f = (int)(shakeT / .08f);
        if (f < ShakeOrder.Length) { bush[shaking].uvRect = new Rect(ShakeOrder[f] / 3f, 0, 1 / 3f, 1); return; }
        sway[shaking].enabled = true;
        shakeT = -1;
        nextShake = R(6, 10);
    }

    void ShakeOff(Vector2 stage)
    {
        var at = stage - new Vector2(SX, SY);
        int n = Random.Range(4, 6);
        for (int i = 0; i < n; i++)
        {
            float size = R(4, 7);
            var r = Ui.Center(snow, at.x, at.y, size, size, 0, "shake");
            var im = Ui.Img(r, Random.value < .5f ? SnowS : SnowM, 0, 0, size, size);
            bits.Add(new Bit { R = r, Im = im, P = at, V = new Vector2(R(-15, 15), -R(10, 20)) });
        }
    }
}
