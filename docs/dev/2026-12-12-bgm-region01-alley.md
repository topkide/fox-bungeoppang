# 개발 요청: 동네 골목 배경음악 교체 (지역별 배경음악)

- 작성일: 2026-12-12
- 요청: 기획자 (땃쥐)
- 근거: 기획서 v0.8.18 `9-1. 사운드` — 배경음악 형식 [확정], 지역마다 배경음악을 다르게 [확정]
- 대상: 유니티 이식 (`docs/superpowers/plans/2026-12-12-unity-port-phase1.md`). 계획의 `bgm_stall_loop` 줄은 이 문서로 바뀜

## 1. 바뀌는 것

| 항목 | 지금 | 바뀐 뒤 |
|---|---|---|
| 동네 골목 배경음악 | `audio/bgm/bgm_stall_loop.mp3` (ElevenLabs, 86초) | `audio/bgm/bgm_region01_alley` (Suno "Cozy Winter Lullaby", 26.17초 반복) |
| 배경음악 고르는 방법 | 곡 하나 고정 | **지금 지역**에 맞는 곡 (지역 → 곡 표) |

`bgm_stall_loop.mp3`는 HTML 프로토타입이 계속 쓰므로 지우지 않는다. 유니티로는 가져가지 않는다.

## 2. 파일

| 파일 | 형식 | 쓰는 곳 |
|---|---|---|
| `audio/bgm/bgm_region01_alley.ogg` | **Vorbis, 32,000 Hz, 모노, 42 kbps (품질 0.0)**, 26.173초 | 확정 형식 기준본 · 미리 듣기 |
| `audio/bgm/bgm_region01_alley.wav` | PCM 16비트, 32,000 Hz, 모노, 같은 구간 | **유니티에 넣는 원본** (유니티가 가져올 때 Vorbis로 압축하므로, 이미 압축된 ogg를 넣으면 두 번 압축됨) |

- 곡: 80 BPM 요청(실제 약 82.6 BPM), G장조, 4/4, 악기만. 9마디가 한 바퀴
- 반복: 처음과 끝이 이어지게 잘라 둠. 끝 → 처음으로 넘어갈 때 0.15초 동안 울림이 자연스럽게 넘어감 (`tools/make_bgm_loop.py`)
- 크기: 가장 큰 소리 -1 dBFS로 맞춤
- 출처: 기획자가 Suno 재생 화면을 녹화한 것에서 뽑음. **출시 전에 Suno에서 정식으로 내려받은 파일로 다시 만든다** (아래 5)

## 3. 유니티 작업

1. **파일 넣기**: `audio/bgm/bgm_region01_alley.wav` → `unity/Assets/Resources/audio/bgm/bgm_region01_alley.wav`. 같은 이름의 `.ogg`는 Resources에 넣지 않는다 (`Resources.Load` 이름이 겹침)
2. **가져오기 설정을 코드로 고정**: 사람이 인스펙터를 만지지 않아도 되게 `unity/Assets/Game/Editor/AudioImportRules.cs` (`AssetPostprocessor.OnPreprocessAudio`)에서 경로에 `/Resources/audio/bgm/`가 들어간 파일은
   - Force To Mono: 켬
   - Load Type: **Streaming** (배경음악은 길어서 메모리에 다 풀지 않음)
   - Compression Format: **Vorbis**
   - Quality: 인스펙터에 보이는 압축 크기가 **약 42 kbps**가 되는 값으로 정하고 그 값을 코드에 고정
   - Sample Rate Setting: Preserve Sample Rate (원본이 이미 32,000 Hz)
   - 기본 설정과 Android 설정에 똑같이
3. **지역 → 곡 표**: `Config`에
   - `const string Region = "region01_alley";` (지금 지역. 지역 이동이 생기면 저장 데이터로 옮김)
   - `Dictionary<string, string> RegionBgm = { ["region01_alley"] = "audio/bgm/bgm_region01_alley" }` (시장 · 역 앞 · 스키장은 곡이 정해지면 추가)
4. **재생**: `Sound.UpdateBgm()`이 `RegionBgm[Config.Region]`을 불러 재생
   - `AudioSource.loop = true`, 볼륨 0.32 (프로토타입 `BGM_VOL`)
   - 메인 화면 ↔ 굽기 화면을 오갈 때 **다시 처음부터 틀지 않음** (소스 하나를 계속 씀)
   - 설정의 배경음악 끄기 → 멈춤, 켜기 → 다시 재생. 표에 없는 지역이면 조용히 재생 안 함 (콘솔 경고 한 번)

## 4. 확인

- [ ] 인스펙터: `bgm_region01_alley` = Vorbis · 32,000 Hz · Mono · Streaming · 약 42 kbps
- [ ] Play: 메인 화면에서 곡이 나옴. 26초쯤에서 처음으로 넘어갈 때 끊김 · 딸깍 소리 없음 (두 바퀴 이상 들어 보기)
- [ ] 메인 → 굽기 → 메인으로 가도 곡이 처음으로 돌아가지 않음
- [ ] 설정에서 배경음악 끄기/켜기, 다시 Play해도 설정 유지
- [ ] 안드로이드 빌드(5단계)에서도 같은 확인

## 5. 정식 파일로 바꿀 때

Suno에서 노래를 내려받은 뒤 (Pro · Premier 구독 중에 내려받아야 상업적 이용 가능):

```
python3 tools/make_bgm_loop.py "내려받은 파일.wav" audio/bgm/bgm_region01_alley --length 26.1731
```

정식 파일은 소리가 바로 시작하므로 시작점은 자동으로 잡힌다. 길이가 다르게 들리면 `--length`만 바꾼다. 같은 이름으로 덮어쓰면 유니티 쪽 코드는 그대로.
