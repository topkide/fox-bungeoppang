// 소리: 효과음은 겹쳐 재생(PlayOneShot), 배경음악은 지금 지역 곡을 반복. 음량은 프로토타입 SFX_VOL · BGM_VOL 그대로
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

[NoAutoStaticsCleanup]   // Init이 Play마다 소리 재생기를 다시 넣음
public static class Sound
{
    static readonly Dictionary<string, float> Vol = new Dictionary<string, float>
    {
        ["tap"] = .45f, ["pour"] = .8f, ["plop"] = .9f, ["lid"] = .6f, ["flip"] = .7f, ["done"] = .35f, ["takeout"] = .7f, ["coin"] = .6f,
        ["trash"] = .7f, ["customer"] = .45f, ["print"] = .6f, ["stamp"] = .9f, ["dayend"] = .55f, ["bag"] = .8f, ["fold"] = .7f,
        ["upgrade"] = .7f, ["unlock"] = .75f,
    };
    const float BgmVol = .32f;
    static readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
    static AudioSource sfx, sfxHi, bgm, voice;   // sfxHi: 높은 소리 (팁 동전). voice: 튜토리얼 여우 목소리 (하나만, 다음 대사에서 끊음)
    static string bgmPath;   // 지금 걸린 곡. 같은 곡이면 화면을 오가도 처음부터 다시 틀지 않음
    static bool bgmWarned;

    public static void Init(GameObject host)
    {
        clips.Clear();   // Play 사이에 넣은 소리 파일도 새로 읽음 (Vol 표는 지우면 안 돼서 클래스 전체 정리는 안 씀)
        sfx = host.AddComponent<AudioSource>();
        sfxHi = host.AddComponent<AudioSource>();
        sfxHi.pitch = 1.25f;   // 팁 동전 (같은 소리를 높게)
        bgm = host.AddComponent<AudioSource>();
        voice = host.AddComponent<AudioSource>();
        sfx.playOnAwake = sfxHi.playOnAwake = bgm.playOnAwake = voice.playOnAwake = false;
        bgmPath = null;
        bgmWarned = false;
        bgm.loop = true;
        bgm.volume = BgmVol;
    }

    public static void Sfx(string key, float mul = 1, bool high = false)
    {
        if (sfx == null || !Game.I.P.Save.sfx) return;
        if (!clips.TryGetValue(key, out var c)) clips[key] = c = Resources.Load<AudioClip>(GameRes.Sfx(key));
        if (c) (high ? sfxHi : sfx).PlayOneShot(c, (Vol.TryGetValue(key, out var v) ? v : 1) * mul);
    }

    // 튜토리얼 여우 목소리 (docs/dev/2026-12-15-tutorial-voice.md 2절): 지금 목소리를 끊고 Resources/audio/voice/<key> (음량 1). null이면 끊기만, 효과음을 끄면 안 틂
    public static bool Speaking => voice != null && voice.isPlaying;   // 여우 목소리가 아직 나오는 중

    public static void Voice(string key)
    {
        if (voice == null) return;
        voice.Stop();
        if (key == null || !Game.I.P.Save.sfx) return;
        var path = "audio/voice/" + key;
        if (!clips.TryGetValue(path, out var c)) clips[path] = c = Resources.Load<AudioClip>(path);
        if (!c) { Debug.LogWarning("목소리 파일 없음: Resources/" + path); return; }
        voice.clip = c;
        voice.Play();
    }

    // 전면 광고 동안 배경음악을 작게 (닫으면 원래대로)
    public static void Duck(bool on)
    {
        if (bgm != null) bgm.volume = BgmVol * (on ? .25f : 1);
    }

    // 리소스 테이블(Sound / Bgm)에서 지금 지역 곡을 골라 설정대로 재생 · 멈춤. 파일이 없으면 조용히 (경고 한 번)
    public static void UpdateBgm()
    {
        if (bgm == null) return;
        var path = GameRes.Bgm(Config.Region);
        if (path != bgmPath)
        {
            bgmPath = path;
            bgm.clip = path == null ? null : Resources.Load<AudioClip>(path);   // 곡을 바꾸면 소스가 멈춤 → 아래에서 새 곡을 틂
        }
        if (bgm.clip == null)
        {
            if (!bgmWarned) Debug.LogWarning(path == null ? "배경음악 없음: 지역 " + Config.Region : "배경음악 파일 없음: Resources/" + path);
            bgmWarned = true;
            return;
        }
        var on = Game.I.P.Save.bgm;
        if (on && !bgm.isPlaying) bgm.Play();
        else if (!on && bgm.isPlaying) bgm.Stop();
    }
}
