// 소리: 효과음은 겹쳐 재생(PlayOneShot), 배경음악은 반복. 음량은 프로토타입 SFX_VOL · BGM_VOL 그대로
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
    };
    const float BgmVol = .32f;
    static readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
    static AudioSource sfx, bgm;

    public static void Init(GameObject host)
    {
        clips.Clear();   // Play 사이에 넣은 소리 파일도 새로 읽음 (Vol 표는 지우면 안 돼서 클래스 전체 정리는 안 씀)
        sfx = host.AddComponent<AudioSource>();
        bgm = host.AddComponent<AudioSource>();
        sfx.playOnAwake = bgm.playOnAwake = false;
        bgm.clip = Resources.Load<AudioClip>("audio/bgm/bgm_stall_loop");
        bgm.loop = true;
        bgm.volume = BgmVol;
    }

    public static void Sfx(string key)
    {
        if (sfx == null || !Game.I.P.Save.sfx) return;
        if (!clips.TryGetValue(key, out var c)) clips[key] = c = Resources.Load<AudioClip>("audio/sfx/sfx_" + key);
        if (c) sfx.PlayOneShot(c, Vol.TryGetValue(key, out var v) ? v : 1);
    }

    public static void UpdateBgm()
    {
        if (bgm == null || bgm.clip == null) return;
        var on = Game.I.P.Save.bgm;
        if (on && !bgm.isPlaying) bgm.Play();
        else if (!on && bgm.isPlaying) bgm.Stop();
    }
}
