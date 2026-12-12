# 유니티 이식 5단계(마무리) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** 메인 화면에 동네 주민이 지나가고 줄 서고 붕어빵을 받아 먹으며 떠난다. 굽기 화면에는 작은 연출 두 가지가 붙는다. 재료비 `-35`와 판매 `+130` 글자가 떠오르고, 봉투에 넣은 붕어빵이 곡선으로 날아와 쏙 떨어진다. 4단계에서 미룬 문제 2건을 고친다. 마지막으로 안드로이드 APK를 만들어 폰에서 켠다.

**Architecture:** 2~4단계처럼 규칙은 UnityEngine 없는 순수 C#에 두고 NUnit으로 테스트한다.
- **주민 규칙**: 새 파일 `Core/Town.cs`. 움직임 · 줄 · 표시(하트 · 주문)를 데이터로만 가진다.
- **주민 그리기**: `View/TownView.cs`. 매 프레임 `Town.Tick`을 부르고 그 데이터를 그림으로 옮긴다.
- **연출**: 떠오르는 글자는 `Ui.Float`, 봉투 곡선은 새 `Tween.Path` · `Tween.After`로 만든다.
- **안드로이드**: 빌드 모듈 설치에 Android SDK 약관 동의가 필요하다. 그래서 기획자 승인을 받은 뒤에 한다.

**Tech Stack:** Unity 6.7 LTS (6000.7.0f1) · uGUI · .NET 8 SDK + NUnit · Unity CLI(`unity recompile --strict`, Play 확인, `unity build`) · Python + cairo(`tools/gen_unity_ui.py`)

**Spec:** `docs/superpowers/specs/2026-12-12-unity-port-design.md` (2절 목표, 5절 5단계). 기준 코드는 프로토타입 `index.html`이다.
- 주민: 931~1021행 (`TOWN`, `npc` · `place` · `emote` · `spawnPasser` · `spawnStroller` · `serveFront` · `townStart` · `townLoop`), CSS 47~61행
- 떠오르는 글자: 671~680행 (`spend` · `floatTxt`), 849행(판매), CSS 25 · 37~39행
- 봉투 곡선: 561~579행 (`drawBag(b, from)`), 746~749행 (`put`)
- 4단계에서 미룬 것: PR #36의 Deferred items

## Global Constraints

- 2~4단계 계획의 Global Constraints를 그대로 따른다.
  - 좌표는 프로토타입 px다. `anchoredPosition = (x, -y)`, CSS rotate → `localEulerAngles.z = -각도`
  - static을 쓰는 새 타입에는 static 정리 표시(`NoAutoStaticsCleanup` 등)를 붙인다
  - `unity recompile --strict` 경고 0, 콘솔 오류 0
  - 디자이너 그림(`art/characters/fox/frames/idle_designer/`)은 AI 이미지 생성에 쓰지 않는다
  - 작업마다 브랜치 → PR → main 병합. 커밋 전에 `git restore unity/ProjectSettings`. 단, Task 5에서 일부러 바꾼 안드로이드 설정은 예외다
- **주민 수치는 시트 값(`Config.Town*`, BaseConfig / Town)**:
  - 줄 길이 `QueueCap = min(TownQueueMax, TownQueueStart + 산 강화 수 / TownQueueGrowEvery)` (3 → 4)
  - 한 번에 최대 `TownMax` 7명
  - 새 주민 간격 `TownSpawnMin ~ TownSpawnMax` 2.5~4.5초
  - 지나가는 주민일 확률 `TownPasserChance` 0.6
  - 냄새 맡고 줄 설 확률 `TownBuyChance` 0.5
  - 맨 앞 주민이 받는 간격 `TownServeMin ~ TownServeMax` 5~8초
- **주민 배치는 프로토타입 `TOWN` 그대로(코드 상수)**:
  - 줄 맨 앞 발 위치 `Qx 200, Qy 396`, 뒤로 `Gap 54`씩 오른쪽
  - 가게 앞 인도 `WalkY 366`
  - 아래 광장 `Plaza = (x 40~350, y 480~650)`
  - 냄새 맡는 곳 `Sniff = x 110~170`
  - 그림 폭(높이 70일 때) `bear 60 · cat 57 · rabbit 49`
  - 동물 `bear · cat · rabbit`
  - 처음 `SpawnIn 1`, `ServeIn 4`
  - 속도: 지나가기 26~38, 산책 20~30, 기본 30 (px/초)
  - 걷기 그림은 0.18초마다 바뀐다
  - 한 프레임 최대 0.1초
- **움직임 줄이기(calm)는 없다** (설계 3절). 프로토타입 `calm` 분기는 따르지 않고 항상 움직인다.
- **안드로이드**:
  - `companyName` · `productName`은 바꾸지 않는다. 바꾸면 에디터 저장(PlayerPrefs) 위치가 바뀌어 저장이 사라진 것처럼 보인다.
  - 패키지 이름 `com.topkide.foxbungeoppang`, 세로 고정, IL2CPP · ARM64
  - 결과물은 `unity/Build/Android/FoxBungeoppang.apk`이다. `Build/`는 이미 git에서 빼 두었다.
- **이번에 안 하는 것**: 프리팹 · 씬 편집 구조, 움직임 줄이기 설정, iOS, 여우 옷 · 지역 이동(시트에만 있음), 영수증 테두리 1px 차이, 연출 중 "메인으로" 눌림(프로토타입과 같음)

## Review Focus

- **주민이 걷는 중에 강화를 사서 메인 화면이 다시 그려짐**: 주민 수 · 자리가 그대로 이어진다. 사라지거나 두 번 생기지 않는다. (Task 2 Step 4)
- **굽기 화면에 갔다가 돌아옴**: 주민은 굽는 동안 멈춰 있다가 그 자리에서 이어서 움직인다. 돌아온 첫 프레임에 순간이동하지 않는다. 한 프레임 최대 0.1초다. (Task 1 `Tick_CapsDtAt01` + Task 2 Step 4)
- **같은 틀 칸에 재료를 빠르게 두 번 넣음**: 그 칸의 떠오르는 글자는 마지막 것만 남는다. 글자가 겹치지 않는다. (Task 3 Step 4)
- **봉투 곡선 0.52초 사이에 다른 붕어빵을 넣거나 하루가 끝나거나 "메인으로"를 누름**: 오류가 없다. 봉투는 최종 모습이 된다. 소리가 메인 화면에서 늦게 울리지 않는다. (Task 3 Step 4)
- **"메인으로"를 누른 그 프레임에 진열대 끌기를 놓음**: 콘솔 예외가 없다. 메인 화면이 정상이다. (Task 4 Step 1~3)

---

### Task 1: 주민 규칙 + 시트 연결 (순수 C#) + 테스트

**Files:**
- Create: `unity/Assets/Game/Core/Town.cs`
- Modify:
  - `unity/Assets/Game/Core/GameRes.cs` (`Resident` 도우미)
  - `unity/Assets/Game/Core/GameData.cs` (주민 그림 검사, Town은 이제 쓰는 값)
- Test:
  - `unity-tests/CoreTests/TownTests.cs` (새로 만듦)
  - `GameResTests.cs`, `GameDataTests.cs` (고침)

**Interfaces:**
- Consumes: `Config.TownQueueStart/Max/GrowEvery` · `TownMax` · `TownSpawnMin/Max` · `TownPasserChance` · `TownBuyChance` · `TownServeMin/Max`, `GameRes.Path`
- Produces:
  - `class Npc`
    - `string Animal`
    - `float X, Y, V = 30, Step`
    - `int Dir` (1 오른쪽, -1 왼쪽)
    - `string Pose` (`"stand" | "walk1" | "walk2" | "eat"`, 그림 이름 그대로)
    - `int Slot = -1` (줄 자리, -1이면 줄 아님)
    - `bool Eat`
    - `string Emo` (`null | "heart" | "want"`)
    - `float EmoT` (표시가 뜬 뒤 지난 초)
    - `bool Busy` (`path`가 남아 있으면 true)
  - `class Town`
    - 상수: `Qx · Qy · Gap · WalkY`, `Plaza`, `Sniff`, `W`, `Animals`
    - 필드: `List<Npc> Npcs`, `Func<double> Rnd`, `float SpawnIn = 1, ServeIn = 4, Baking`, `bool Started`
    - `static int QueueCap(int bought)`
    - `static float Scale(float y)` (= `0.85 + (y − WalkY) × 0.0011`)
    - `List<Npc> Queue()` (`Slot >= 0`을 `Slot` 순서로)
    - `Npc Add(string animal, float x, float y, int dir)`
    - `void Go(Npc n, float x, float y, Action then = null)`
    - `void Wait(Npc n, float s, Action then = null)`
    - `void WalkOff(Npc n, int side = 0)` (0이면 `X < 195 ? -1 : 1`. 끝에 닿으면 `Npcs`에서 뺌)
    - `void JoinQueue(Npc n)`
    - `Npc SpawnPasser(bool midway)`, `Npc SpawnStroller()`
    - `void ServeFront()`
    - `void Start(int bought)`
    - `void Tick(float dt, int bought)`
    - `void Poke(Npc n)` (`Emo = "heart"`, `EmoT = 0`)
  - `GameRes.Resident(string animal, string pose)` → `Path("Customer", animal, pose) ?? "characters/residents/char_res_" + animal + "_" + pose`

- [ ] **Step 1: 실패하는 테스트 작성** — `TownTests`
  - 공통:
    - `TearDown`에서 `Config.Reset()`
    - 움직임 테스트는 `Started = true`, `SpawnIn = ServeIn = 999`로 저절로 생기거나 받는 일을 막는다
    - `Rnd = () => 0.0`이면 고르기는 항상 첫 번째(`dir +1`, `bear`)이고 범위 값은 최솟값이다
  - `QueueCap_GrowsWithUpgrades`: bought 0 → 3, 7 → 3, 8 → 4, 30 → 4
  - `Start_TwoInQueuePlusPasserAndStroller`: `Rnd = () => 0.5`로 `Tick(0.016f, 0)`
    - `Started`
    - `Queue()` 2명이 (200, 396) · (254, 396)에 있고 `Dir -1`
    - `Npcs.Count == 4`
    - 1명은 `Y == 366`이다. 1명은 `480 <= Y <= 650`이다.
  - `Walk_MovesAtSpeedAndAlternatesPose`: `Add("cat", 0, 366, 1)`, `V = 30`, `Go(n, 100, 366)`
    - `Tick(0.1f)` 2번 → `X ≈ 6`, `Pose == "walk2"` (Step 0.2)
    - 3번 더 → `X ≈ 15`, `Pose == "walk1"` (Step 0.5)
  - `Tick_CapsDtAt01`: 같은 준비에 `Tick(1f)` → `X ≈ 3`
  - `Arrive_SnapsAndRunsThen`: (98, 366)에서 `Go(n, 100, 366, () => hit = true)`, `Tick(0.1f)` (한 번에 3px이라 닿음)
    - `X == 100`, `hit`
    - 다음 `Tick` 뒤 `Pose == "stand"`
  - `Serve_FrontEatsAndQueueShiftsUp`: 3명을 `Add` 후 `Slot` 0~2, (`Qx + i × Gap`, `Qy`)에 둔다. `ServeIn = 0.05f`로 `Tick(0.1f)`.
    - 맨 앞: `Eat`, `Slot == -1`, `Emo == null`, `Pose == "eat"`
    - `Baking ≈ 1.1`
    - 나머지 `Slot` 0 · 1
    - 0.1초씩 1.5초를 더 돌리면: 맨 앞 `Emo == "heart"` (1.1초 기다린 뒤 하트, 하트는 1.4초 뒤 사라짐)
    - 1.5초를 더 돌리면(합 3초): 나머지는 `X` 200 · 254, `Dir -1` (54px ÷ 30 = 1.8초)
    - 0.1초씩 10초를 더 돌리면: 맨 앞이 `Npcs`에 없다 (1.1 + 240 ÷ 30 = 9.1초)
  - `Passer_JoinsWhenRoom_WalksOffWhenFull`: `Rnd = () => 0`이면 지나가는 주민은 x −40에서 오른쪽으로, 속도 26, 사고 싶음, 멈출 곳 110이다.
    - 줄 2명이면 `SpawnPasser(false)` 뒤 0.1초씩 7초 → `Slot == 2` (150px ÷ 26 = 5.8초), 이어서 10초 더 → (308, 396)에 `Dir -1` (1.1 + 200px ÷ 26 = 8.8초)
    - 줄 3명이면 같은 7초 뒤 `Slot == -1`, `Queue().Count == 3`, 다음 `Tick`에서 `X`가 줄어든다(왼쪽으로 떠남)
  - `Spawn_RespectsTownMax`: `Add`로 7명, `SpawnIn = 0.01f`로 `Tick(0.05f)`
    - 여전히 7명
    - `2.5 <= SpawnIn <= 4.5`
  - `Want_FrontArrivedShowsOrder`: 맨 앞(`Slot 0`, (200, 396), 길 없음, `Emo "heart"`)으로 `Tick(0.1f)`
    - `Emo == "want"`
    - 하트인 다른 주민은 `EmoT >= 1.4`가 지난 `Tick`에서 `Emo == null`
- [ ] **Step 2: 시트 연결 테스트 작성**
  - `GameResTests`
    - `Path_FindsResidentPose`: `r.Get("Customer", "bear", "walk2") == "characters/residents/char_res_bear_walk2"`
    - `Helpers_FallBackToNamingRuleWithoutTable`에 추가: `GameRes.Resident("cat", "eat") == "characters/residents/char_res_cat_eat"`
  - `GameDataTests`
    - `Error_ResidentFileMissing`: `fileExists`가 `char_res_cat_eat.png`에만 false → 오류에 `Customer` · `cat` · `eat`
    - `Warning_UnusedSectionChanged`를 바꾼다. `townMax` 대신 `"1,outfitStack,FALSE,"` → `"1,outfitStack,TRUE,"`로 고치고, 경고에 `OutfitRule` · `outfitStack`이 있는지 본다.
    - `Town_ValuesApplied_NoUnusedWarning`: `townMax` 7 → 9로 고치고 `Apply()`
      - `Config.TownMax == 9`
      - `Changes(old)`에 `BaseConfig / Town / townMax : 7 → 9`
      - 경고에 `Town`이 없다
- [ ] **Step 3: 실패 확인** — Run: `dotnet test unity-tests/CoreTests` → Expected: 컴파일 실패(`Town` · `GameRes.Resident`가 없음)
- [ ] **Step 4: 구현**
  - `Town.cs`: 프로토타입 931~1021행을 위 Interfaces 이름으로 옮긴다.
    - `path`는 `List<(float x, float y, float wait, Action then)>`이다. `wait`가 음수면 걷기다.
    - `Tick` 순서:
      1. `dt = min(.1, dt)`, 처음이면 `Start`
      2. `Baking -= dt`, 모든 `EmoT += dt`, 하트가 1.4초 넘으면 지움
      3. 새 주민, 받기, 맨 앞 주문
      4. `Npcs` 복사본을 돌며 움직임
    - `ServeFront`는 `Baking = 1.1`을 넣는다
    - `Tick`이 받은 `bought`를 필드에 두고, 나중에 도착해서 부르는 `then`(줄 서기 판단)이 그 값으로 `QueueCap`을 구한다
  - `GameRes.Resident` 추가
  - `GameData`:
    - `CheckResources`의 필요한 줄에 `Town.Animals` × `walk1 · walk2 · stand · eat`를 더한다
    - `UnusedSections`에서 `"BaseConfig / Town"`을 뺀다
- [ ] **Step 5: 통과 확인** — Run: `dotnet test unity-tests/CoreTests` → Expected: 모두 PASS (89 + Town 9 + GameRes 1 + GameData 2 = 101개)
- [ ] **Step 6: 커밋** — `git commit -m "유니티 이식 5단계: 주민 규칙 + 시트 연결 + 테스트"`

### Task 2: 메인 화면 주민 그리기 · 여우 굽기 · 주민 탭

**Files:**
- Create: `unity/Assets/Game/View/TownView.cs`
- Modify:
  - `unity/Assets/Game/View/MainScreen.cs` (주민 층 유지, `Fox` · `FoxBake`)
  - `unity/Assets/Game/Game.cs` (`Town` · `TownView` 한 번 만들기)
  - `tools/gen_unity_ui.py` · `unity/Assets/Resources/art/ui/gen/` (주문 말풍선 `want`)

**Interfaces:**
- Consumes: Task 1의 `Town` · `Npc` · `GameRes.Resident`, `Ui.Bung` · `Ui.Panel9` · `StripAnim.Play` · `Sound.Sfx`
- Produces:
  - `Game.Town`, `Game.TownView`
  - `TownView.Build(RectTransform mainLayer, Town town)` → `TownView` (이름 `"npcs"`, 390 × 844 노드)
  - `MainScreen.Fox` (`RawImage`), `MainScreen.FoxBake(bool on)`

- [ ] **Step 1: 말풍선 그림** — `gen_unity_ui.py`의 9칸 상자 표에 `"want": ("#fff7e8", "#8a4b16", 2, 14, 0, None)`을 넣는다. 그다음 `python tools/gen_unity_ui.py`로 `ui/gen/want.png`와 `borders.json`을 만든다.
  - Expected: `want.png`가 생기고, 다른 gen 그림의 바이트는 그대로다(`git status`로 `want.*` · `borders.json`만 바뀜)
- [ ] **Step 2: 그리기 구현**
  - **층**:
    - `Game`이 처음 메인 층을 만들 때 `Town`과 `TownView`를 한 번 만든다
    - `MainScreen.Render`의 지우기 반복에서 `Game.I.TownView`는 건너뛴다
    - `smell_paths`를 그린 바로 뒤에 `SetAsLastSibling()`으로 올린다. 그러면 냄새 길 위, 상단 바 아래에 놓인다
  - **주민 하나** (프로토타입 `.npc` · `place`):
    - 노드 크기 `W[a] × 70`, 피벗 (0.5, 0)
    - 자리: `anchoredPosition = (X, −(Y + bob))`. `bob`은 `walk2`일 때 −2
    - 크기: `localScale = Town.Scale(Y)`
    - 형제 순서는 `Y` 작은 것부터(매 프레임 정렬)
    - 몸 노드는 `Dir < 0`이면 x 크기 −1이다. 표시는 뒤집지 않는다
    - 몸에는 자세 그림 하나(`GameRes.Resident(a, Pose)`로 텍스처만 바꿈)와 김(`ui/baking/fx_steam`, 왼쪽 62% · 위 8% · 12 × 20)을 둔다. 김은 `eat`일 때만 보인다
  - **표시**:
    - 하트: `ui/common/ui_heart` 26 × 26, (W/2 − 13, −26)
      - 1.4초 키: 0% 크기 0 · 투명 → 15% 1.15 · 보임 → 30% 1 → 80% 위로 8 → 100% 위로 14 · 투명
      - 칸 사이는 선형이다
    - 주문: `ui/gen/want` 9칸 34 × 28, (W/2 − 17, −32), 움직임 없음
      - 안에 `Ui.Bung(e, "flour", new[] { "redbean" }, 26, 3, 2)`
  - **주민 탭** (`IPointerDownHandler`, 몸 그림만 `raycastTarget`): `Town.Poke`, 0.26초 동안 위로 10 갔다 오기, `Sound.Sfx("tap")`
  - **여우**:
    - `TownView`가 `Baking > 0`의 시작과 끝에서 `MainScreen.FoxBake(true/false)`를 부른다
    - 굽기는 `characters/fox/frames/char_fox_bake_strip` 4칸, 0.225초씩 반복이다
    - 끄면 지금 숨쉬기(순서 0 1 2 3 1 0, 4 · 4 · 2 · 2 · 4 · 8 / 24초)로 돌아간다
  - **시간**: `TownView.Update`에서 `town.Tick(Time.deltaTime, Game.I.P.Save.bought.Count)`를 부른다. 메인 층이 꺼져 있으면 `Update`가 돌지 않으므로 굽는 동안 저절로 멈춘다.
- [ ] **Step 3: 컴파일** — Run: `cd unity && unity recompile --strict --timeout 400 --format json` → Expected: errors 0, warnings 0
- [ ] **Step 4: Play 확인** (Game 뷰 phone 크기, 콘솔 오류 0)
  - 처음 10초 캡처: 줄 2명(앞 사람 위에 붕어빵 말풍선), 지나가는 주민, 광장 주민
  - 5~8초 안에 맨 앞이 먹는 그림(김)이 되고, 여우가 굽기 그림으로 1.1초 바뀐다
  - 주민을 탭(eval로 `Poke` + 톡 + 소리 경로 실행): 하트와 톡
  - **다시 그려짐**: 주민 3명 이상일 때 `Game.I.Refresh()` → 주민 수 · `X` · `Y`가 그대로다
  - **굽기 다녀옴**: `StartDay` → 3초 → `ShowMain`. 돌아온 직후 위치가 떠나기 직전과 같고, 다음 프레임 이동이 3px 이하다
- [ ] **Step 5: 커밋** — `git commit -m "유니티 이식 5단계: 메인 화면 주민 · 여우 굽기"`

### Task 3: 떠오르는 글자 · 봉투 곡선

**Files:**
- Modify:
  - `unity/Assets/Game/View/Ui.cs` (`Float`)
  - `unity/Assets/Game/View/Tween.cs` (`Path` · `After`)
  - `unity/Assets/Game/View/BakeScreen.cs` (`Fx` 층)
  - `unity/Assets/Game/View/MoldWheel.cs` (재료비 글자)
  - `unity/Assets/Game/View/Drag.cs` (판매 글자, 봉투 소리)
  - `unity/Assets/Game/View/SaleArea.cs` (`DrawBag(b, from)`)

**Interfaces:**
- Consumes: `Day.Spent` · `Earned`, `Day.CustX` · `BagX` · `BagC` · `BagY` · `PileXY`, `Ui.Outline`, `Tween.Move`
- Produces:
  - `Ui.Float(Transform layer, string s, float x, float y, bool cost = false)` → `RectTransform`
  - `BakeScreen.Fx` (`Ghost` 바로 앞에 만든 390 × 844 층)
  - `struct PathKey { float At; Vector2 Pos; Vector2 Scale; bool EaseIn; }`
    - `Pos`는 원래 자리에서 px, 아래가 +
    - `EaseIn`은 이 키부터 다음 키까지의 구간에 쓴다
  - `Tween.Path(RectTransform r, float dur, Vector2 origin, params PathKey[] keys)`
    - `origin`은 CSS transform-origin처럼 크기 기준점이다 (0.5, 0.5)=가운데, (0.5, 0)=바닥 가운데
    - 끝나면 원래 자리 · 크기
  - `Tween.After(RectTransform r, float s, Action a)` (r에 붙은 타이머. r이 지워지면 안 불림)
  - `SaleArea.DrawBag(int b, Vector2? from = null)` (`from` = 날아올 무대 좌표)

- [ ] **Step 1: 떠오르는 글자 구현** (`.float` · `up`)
  - 글자: 20px `#fff7e8`, `Ui.Outline` `#8a4b16`
  - `cost`면 18px, 테두리 `#9e2f2a`
  - (x, y)에서 0.9초 동안 위로 36 올라가며 투명해진다(`Tween.Move`). 0.95초에 지운다
  - `Fx` 층은 `BakeScreen.Build`에서 `Ghost` 바로 앞에 만든다(끄는 그림 아래, 나머지 위)
  - **재료비** (`spend`):
    - `MoldWheel.Tap`에서 붓기 · 넣기 전후 `Spent` 차이 n으로 `"-" + Names.Won(n)`을 띄운다
    - 자리: `a = (−90 + Day.Step × i + d.Rot)°`, `RCS = RC × K`에서 `(CX + RCS·cos a − 18, CY + RCS·sin a − 40)`
    - 칸마다 마지막 글자만 남긴다(앞 것은 바로 지움)
  - **판매**: `Drag.Drop`의 손님 경우에 `Earned` 차이로 `"+" + Names.Won(n)`을 `(Day.CustX[k] − 30, 130)`에 띄운다
- [ ] **Step 2: 봉투 곡선 구현** (`drawBag(b, from)`)
  - `Drag.Drop`의 봉투 경우:
    - 봉투째 옮김(`From.Bag`)이면 지금처럼 바로 `bag` 소리 + `DrawBag(b)`
    - 붕어빵 하나면 소리 없이 `DrawBag(b, (p.x, p.y − Lift))`
  - `DrawBag`에서 `from`이 있으면 맨 위(`n − 1`) 붕어빵을 움직인다
    - 그 붕어빵 가운데의 무대 좌표에서 `from`까지 차이를 `(dx, dy)`라 한다
    - `Tween.Path(holder, .52f, (.5, .5), …)` 키:
      - 0: `(dx, dy)` 1.3
      - .55: `(dx × .25, −54)` 1.1
      - .72: `(0, −30)` 1, **EaseIn**
      - .9: `(0, 2)` (1.12, .82)
      - 1: `(0, 0)` 1
    - `Tween.After(v, .28f, () => Sound.Sfx("bag"))` (바스락 → 착지 소리에 맞춤)
    - `Tween.After(v, .47f, …)`: **그때** `v`에 있는 봉투 뒤판 · 앞판을 `Tween.Path(…, .22f, (.5, 0), …)`로 꾹 눌렀다 편다. 그사이 다시 그려졌으면 새 그림이 대상이다. `v = bagVis[b]`는 다시 그려도 남고, 굽기 화면이 없어지면 같이 없어진다
      - 크기 키: 0 (1, 1) → .5 ((sc + .08) / sc, .9) → 1 (1, 1)
- [ ] **Step 3: 컴파일** — Expected: errors 0, warnings 0
- [ ] **Step 4: Play 확인** (콘솔 오류 0)
  - 붓기 → 틀 칸 위에 빨간 테두리 `-20`이 떠오른다. 같은 칸에 0.1초 안에 부재료 → 글자는 하나만 남는다
  - 팔기 → 손님 위에 `+140` 같은 글자
  - 진열대 → 봉투로 끌어 놓기 → 0.2초 · 0.4초 · 0.5초 캡처에서 곡선 · 눌림. 소리는 0.28초에 한 번
  - **겹침**: 곡선 0.52초 안에 같은 봉투에 하나 더 → 오류 없음, 봉투 2개 모습. 곡선 중에 `FinishDay` → 영수증 정상. 곡선 중에 `ShowMain` → 오류 없음, 메인에서 `bag` 소리 없음
- [ ] **Step 5: 커밋** — `git commit -m "유니티 이식 5단계: 떠오르는 글자 · 봉투 곡선"`

### Task 4: 4단계에서 미룬 것 2건

**Files:**
- Modify:
  - `unity/Assets/Game/View/Drag.cs` (버려진 굽기 화면의 입력 무시)
  - `unity/Assets/Game/View/Receipt.cs` (그림자 도장)

**Interfaces:**
- Consumes: `Game.I.Bake` · `BakeScreen.Drag`, `Receipt`의 `stamp` · `shadow` · `anim.Track`
- Produces: 없음

- [ ] **Step 1: 예외 재현** (superpowers:systematic-debugging)
  - Play에서 진열 줄 0에 붕어빵을 놓는다
  - eval로 그 줄의 `OnPointerDown` → `OnDrag`(10px) → `Game.I.ShowMain()` → `OnPointerUp`을 한 프레임에 부른다
  - Expected: 콘솔에 예외가 난다. 메시지와 줄을 장부에 적는다
- [ ] **Step 2: 고침** — `Drag.Down` · `Move` · `Up` · `Cancel` 맨 앞에서 `Game.I.Bake?.Drag != this`이면 아무것도 하지 않는다
  - 재현된 예외가 이 경로가 아니면 원인을 따로 찾아 고치고 Ruling으로 남긴다
- [ ] **Step 3: 재현 다시** — Expected: 예외 없음, 메인 화면 정상, 저장된 돈 그대로
- [ ] **Step 4: 그림자 도장**
  - 프로토타입은 영수증 전체에 `drop-shadow(0 6px 0 rgba(30,18,40,.35))`를 준다. 그래서 종이 밖으로 나온 도장 아래에도 그림자가 보인다
  - `shadow` 바로 뒤(진짜 종이 앞)에 도장과 같은 그림 · 크기 · 각도의 그림자 도장을 6px 아래에 둔다
  - 색은 (30, 18, 40, .35 × .88)이다
  - 도장 연출(`anim.Track`)에서 도장과 같은 크기 · 투명도를 그림자 도장에도 넣는다. 건너뛰기 때도 같다
- [ ] **Step 5: 컴파일 · Play 확인** — 영수증 끝 모습 캡처에서 도장 오른쪽 아래, 종이 밖에 흐린 그림자가 보인다. 연출 중 도장보다 먼저 보이지 않는다
- [ ] **Step 6: 커밋** — `git commit -m "유니티 이식 5단계: 메인으로 · 끌기 겹침 예외, 영수증 그림자 도장"`

### Task 5: 안드로이드 빌드

**Files:**
- Modify: `unity/ProjectSettings/ProjectSettings.asset` (안드로이드 항목만)

**Interfaces:**
- Consumes: 지금 게임 전체
- Produces: `unity/Build/Android/FoxBungeoppang.apk` (git에 안 올림)

- [ ] **Step 1: 모듈 확인** — Run: `unity install-modules --editor-version 6000.7.0f1 --list` → 안드로이드 모듈 ID(Android Build Support · SDK & NDK · OpenJDK)를 찾는다
- [ ] **Step 2: 기획자 승인 (멈춤)**
  - 모듈 설치는 Android SDK 약관 동의가 들어 있어 기획자가 정한다
  - 둘 중 하나로 한다:
    - (a) 기획자가 Unity Hub → Installs → 6000.7.0f1 → Add modules에서 직접 설치
    - (b) 기획자가 승인하면 `unity install-modules -m <ID들>` 실행
  - 승인 전에는 다음 단계로 가지 않는다
- [ ] **Step 3: 설정** (에디터 eval, `PlayerSettings`)
  - 패키지 이름 `com.topkide.foxbungeoppang`
  - `defaultInterfaceOrientation = Portrait`
  - IL2CPP, `AndroidArchitecture.ARM64`
  - `companyName` · `productName`은 그대로 둔다
  - Expected: `git diff unity/ProjectSettings`가 위 항목만 바뀐다
- [ ] **Step 4: 빌드**
  - 에디터를 닫고 `unity build --target Android -o Build/Android/FoxBungeoppang.apk`를 백그라운드로 돌린다
  - Expected: 종료 코드 0, APK가 있고 수십 MB
  - 실패하면 로그의 첫 오류로 원인을 찾는다
- [ ] **Step 5: 폰 확인 (기획자)**
  - APK를 폰에 옮겨 설치한다. 폰이 USB로 연결되어 있고 기획자가 원하면 `adb install`로 해도 된다
  - 비행기 모드로 켠다 → 메인 화면 · 주민 → 하루 영업 → 영수증까지
  - 기획자가 캡처나 결과를 알려 준다
- [ ] **Step 6: 커밋** — `git add unity/ProjectSettings/ProjectSettings.asset` 후 `git commit -m "유니티 이식 5단계: 안드로이드 빌드 설정"`

### Task 6: 마지막 확인 (프로토타입과 비교)

**Files:** 없음 (확인만)

- [ ] **Step 1: 소리 표 확인** — 프로토타입 `sfx(...)` 15종과 유니티 호출 자리가 1:1인지 본다
  - tap · pour · plop · lid · flip · done · takeout · fold · bag · trash · coin · customer · dayend · print · stamp
  - Run: `git grep -n 'Sfx("' unity/Assets/Game`
  - 배경음악은 메인과 굽기에서 모두 나오고, 설정 스위치로 꺼진다
- [ ] **Step 2: 전체 검사**
  - `dotnet test unity-tests/CoreTests` → 101개 PASS
  - `unity recompile --strict` → 0 / 0
- [ ] **Step 3: 비교 캡처**
  - 메인(주민), 굽기(글자 · 곡선 중간), 영수증 끝 모습을 phone · iPad 크기로 캡처해 기획자에게 보낸다
  - 기획자가 브라우저의 `index.html`과 나란히 보고 다른 점을 알려 준다
- [ ] **Step 4: 정리** — PR에 Ruling · Deferred items를 적고 main에 병합한다
