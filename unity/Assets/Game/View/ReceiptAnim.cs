// 영수증 연출 시간표 (프로토타입 openResult의 animation-delay · setTimeout). 트랙 = (시작, 길이, 모습 바꾸기 p 0~1), 소리 = (시각, 열쇠). 탭하면 Skip
using System;
using System.Collections.Generic;
using UnityEngine;

public class ReceiptAnim : MonoBehaviour
{
    readonly List<(float at, float dur, Action<float> apply)> tracks = new List<(float, float, Action<float>)>();
    readonly List<(float at, string key, bool onSkip)> sounds = new List<(float, string, bool)>();
    float t;
    bool skipped;

    // 등록하자마자 처음 모습 (CSS animation-fill-mode: both)
    public void Track(float at, float dur, Action<float> apply)
    {
        tracks.Add((at, dur, apply));
        apply(0);
    }

    public bool Done => skipped || tracks.Count == 0;   // 모습이 다 끝 모습

    // onSkip: 건너뛸 때 아직 안 났으면 한 번 냄 (도장 소리)
    public void Sfx(float at, string key, bool onSkip = false) => sounds.Add((at, key, onSkip));

    void Update()
    {
        if (skipped) return;
        t += Time.deltaTime;
        for (int i = tracks.Count - 1; i >= 0; i--)
        {
            var k = tracks[i];
            if (t < k.at) continue;
            var p = Mathf.Clamp01((t - k.at) / k.dur);
            k.apply(p);
            if (p >= 1) tracks.RemoveAt(i);
        }
        for (int i = sounds.Count - 1; i >= 0; i--)
            if (t >= sounds[i].at) { Sound.Sfx(sounds[i].key); sounds.RemoveAt(i); }
    }

    // 모두 끝 모습으로, 남은 소리는 버림 (onSkip만 냄). 한 번만
    public void Skip()
    {
        if (skipped) return;
        skipped = true;
        foreach (var k in tracks) k.apply(1);
        foreach (var s in sounds) if (s.onSkip) Sound.Sfx(s.key);
        tracks.Clear();
        sounds.Clear();
    }

    // CSS 두 구간 keyframes (from a → mid% b → to c), 구간마다 smoothstep (CSS ease 대신)
    public static float Key(float p, float mid, float a, float b, float c) =>
        p <= mid ? Mathf.Lerp(a, b, Mathf.SmoothStep(0, 1, p / mid)) : Mathf.Lerp(b, c, Mathf.SmoothStep(0, 1, (p - mid) / (1 - mid)));
}
