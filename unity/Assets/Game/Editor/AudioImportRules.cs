// 배경음악 가져오기 설정을 코드로 고정: 사람이 인스펙터를 만지지 않아도 됨 (docs/dev/2026-12-12-bgm-region01-alley.md 3-2)
using UnityEditor;
using UnityEngine;

public class AudioImportRules : AssetPostprocessor
{
    // Vorbis 품질 = 가장 낮은 값(인스펙터 1). 요청은 약 42 kbps지만 유니티 Vorbis는 32,000 Hz 모노에서
    // 품질 0~0.3이 모두 약 50.6 kbps(26.17초 = 165,696 B)로 같아 그 아래로 안 내려감 (2026-12-12 Unity 6000.7.0f1에서 잼)
    const float BgmQuality = 0.01f;

    public override uint GetVersion() => 1;   // 아래 값을 바꾸면 올림 → 배경음악을 다시 가져옴

    void OnPreprocessAudio()
    {
        if (!assetPath.Replace('\\', '/').Contains("/Resources/audio/bgm/")) return;
        var imp = (AudioImporter)assetImporter;
        imp.forceToMono = true;
        var s = imp.defaultSampleSettings;
        s.loadType = AudioClipLoadType.Streaming;   // 길어서 메모리에 다 풀지 않음
        s.compressionFormat = AudioCompressionFormat.Vorbis;
        s.quality = BgmQuality;
        s.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;   // 원본이 이미 32,000 Hz
        imp.defaultSampleSettings = s;
        imp.SetOverrideSampleSettings("Android", s);
    }
}
