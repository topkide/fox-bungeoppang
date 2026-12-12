# 유니티 이식 2단계(굽기 기본) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** 메인 화면에서 "붕어빵 만들기"를 누르면 굽기 화면이 뜨고, 원형 틀을 돌리고, 서랍에서 재료를 골라 붓고 · 넣고, 장갑으로 닫고 · 뒤집어 붕어빵이 다 구워진다 (꺼내서 파는 것은 3단계).

**Architecture:** 하루 영업 상태(틀 8칸 · 고른 재료 · 틀 각도 · 재료비)는 1단계처럼 UnityEngine 없는 순수 C# `Day`(`Assets/Game/Core`)에 두고 NUnit으로 테스트한다. 화면은 1단계 도구(`Ui` · `Art` · `Tween`)에 몇 가지를 더해 코드로 만든다: `BakeScreen`(위 바 · 서랍 · 장갑 · 아래 바)과 `MoldWheel`(원형 틀 그리기 · 돌리기 · 탭). 매 프레임 `Game.Update` → `Day.Advance(dt)` → 화면 `Tick`.

**Tech Stack:** Unity 6.7 LTS (6000.7.0f1) · uGUI · Input System UI 모듈 · .NET 8 SDK + NUnit(규칙 테스트) · Unity CLI 1.3.0(`unity recompile --strict`, Play 확인) · Python 3 + Pillow(빛남 그림 생성)

**Spec:** `docs/superpowers/specs/2026-12-12-unity-port-design.md` (5절 2단계). 기준 코드는 프로토타입 `index.html` 437~703행(굽기 화면) · 858~928행(한 프레임)

## Global Constraints

- 좌표 = 프로토타입 px(왼쪽 위 기준), `anchoredPosition = (x, -y)`. CSS `rotate`(시계 방향 +) → `localEulerAngles.z = -각도`
- 수치는 `CONFIG` 그대로. 굽기 화면 상수(`index.html` 438~442행): `K = 330/230`, `CX = 195`, `CY = 548`, `STEP = 360/8 = 45`, `RC = 64 × 1.15 = 73.6`(틀 안 좌표), `FRONT = {4,3,5,2,6,1,7,0}`
- 한 면 굽는 시간 = `Names.BakeTime(반죽, 부재료) / 2`. 타는 것 없음
- 재료비는 붓기 · 넣기 순간 돈에서 바로 빠지고 저장한다. 돈이 모자라도 부을 수 있고 돈은 음수가 될 수 있다 (프로토타입 `spend()`)
- 효과음: 서랍 손잡이 · 재료 · 장갑 · 일시정지 버튼 `tap`, 붓기 `pour`, 넣기 `plop`, 닫기 `lid`, 뒤집기 `flip`, 한 면 다 익음 `done`. 틀 칸 탭 · 서랍 닫는 어두운 막 · 잠긴 재료는 소리 없음
- 움직임 줄이기 설정은 따르지 않음(항상 움직임)
- Unity 6.7은 Play 때 static을 초기화하지 않음: static 필드가 있는 새 타입은 `[AutoStaticsCleanup]`(partial) 또는 `[NoAutoStaticsCleanup]`. Core 파일은 `Config.cs`처럼 `#if UNITY_5_3_OR_NEWER`로 감쌈. `unity recompile --strict`가 경고 0이어야 함
- 디자이너 그림(`art/characters/fox/frames/idle_designer/`)은 AI 이미지 생성 기준으로 쓰지 않음
- 저장소 규칙: 작업마다 브랜치 → PR → main 병합

**단계 나눔 조정 (설계 5절 기준):**
- 일시정지 팝업은 4단계 항목이지만 2단계로 당김. 메인으로 돌아갈 길이 필요해서. "영업 마치기"는 영수증이 생기는 4단계 전까지 메인으로 바로 감
- 남은 시간 시계는 꽉 찬 모양으로 그리기만 함 (줄어드는 것은 4단계)
- 재료비 `-20` 떠오르는 글자는 5단계(작은 연출). 돈은 위 바 숫자로 확인
- 손님 · 진열대 · 봉투 · 버리기 · 꺼내기(끌기)는 3단계. 2단계는 그 자리(빈 레이어)와 버리기 그림만 둠

## Review Focus

- 틀을 끌다가 왼쪽 아래(±180°)를 지나감 → 틀이 한 바퀴 튀지 않고 손가락을 따라감 (Task 1 `DeltaAngle` 테스트 + Task 5 끌기 확인)
- 앞쪽 3칸 밖의 칸을 탭함 → 아무것도 안 바뀌고 돈도 그대로, 앞 테두리만 흔들림. 설정 "모든 칸"이면 어느 칸이든 됨 (Task 1 `InFront` · `Tap_OutOfReach` 테스트 + Task 5)
- 돈이 재료비보다 적을 때 부음 → 프로토타입처럼 부어지고 돈이 음수. 다시 켜도 음수 그대로 (Task 1 `Money_CanGoNegative` · 고친 `Sanitize_FixesBrokenSave`)
- 같은 부재료를 또 넣기 · 세 번째 부재료 · 장갑 없이 닫기 → 흔들리기만 하고 돈이 안 빠짐 (Task 1 `Fill_SortedAndLimited` · `NeedGlove`)
- 굽는 중에 앱이 뒤로 감 · 한 프레임이 길어짐 → 일시정지 팝업이 뜨고, 한 번에 다 익지 않음(한 번에 최대 0.1초) (Task 1 `Advance_CapsLongFrames` + Task 3 `OnApplicationPause` + Task 5)

---

### Task 1: 하루 굽기 규칙 (순수 C#) + 테스트

**Files:**
- Create: `unity/Assets/Game/Core/Day.cs`
- Modify: `unity/Assets/Game/Core/SaveData.cs` (`Sanitize`가 음수 돈을 0으로 바꾸지 않음)
- Test: `unity-tests/CoreTests/DayTests.cs` (새로 만듦), `unity-tests/CoreTests/ProgressTests.cs` (`Sanitize_FixesBrokenSave`를 고침)

**Interfaces:**
- Consumes: `Progress`(`Save` · `OpenCount()` · `UnlockedMenus()` · `UnlockedIngredients()`), `Names.BakeTime`, `Config.BatterCost` · `FillCost` · `Fills` · `Menu`
- Produces:
  - `class MoldSlot { string St /* locked|empty|open|cookA|cookB */; string Batter; List<string> Fill; float P /* 이 면 익은 정도 0~1 */; float T /* 한 면 시간(초) */; bool Cooking; bool Done /* Cooking && P >= 1 */ }`
  - `class Pick { string Kind /* batter|fill|glove */; string Id /* glove면 null */ }`
  - `enum TapResult { Shake, NeedGlove, OutOfReach, Poured, Added, Closed, Flipped, Hop }`
  - `class Day` — `const int N = Config.MoldTotal; const float Step = 45; static readonly int[] Front;` `Day(Progress p)`; `MoldSlot[] Slots; Pick Pick; string LastBatter, LastFill; string Drawer /* "B"|"F"|null */; float Rot, RotTo; int Earned /* 3단계부터 */, Spent; int Net => Earned - Spent; bool Paused; (HashSet<string> batters, HashSet<string> fills) Unlocked;`
  - 메서드: `float SlotAngle(int i)`; `bool InFront(int i)`; `bool CanAdd(MoldSlot s)`; `TapResult Tap(int i)`; `List<int> Advance(float dt)` (이번에 한 면이 다 익은 칸 번호); `bool Choose(string kind, string id)` (잠긴 재료면 false); `void ToggleDrawer(string d)`; `void Turn(float deg)` (`Rot = RotTo = Rot + deg`); `void Snap()`; `static float DeltaAngle(float from, float to)`; `bool Glows(int i)`; `bool GlovePulse()`; `bool HandlePulse(int i)`; `bool TabPulse`

- [ ] **Step 1: 실패하는 테스트 작성** — `DayTests` (새 저장 = 돈 200, 강화 없음):
  - `Start_OpensFrontSlotsByOpenCount`: 칸 2 · 3 · 4 · 5는 `"empty"`, 나머지는 `"locked"`. `LastBatter=="flour"`, `LastFill=="redbean"`, `Pick==null`, `Drawer==null`, `Rot==0`. `slot5`를 산 저장이면 칸 6도 `"empty"`
  - `InFront_FrontThreeOnly`: Rot 0 → 앞쪽 칸 {3,4,5}. Rot 45 → {2,3,4}. Rot -405 → {4,5,6}. Rot 22 → {3,4} (기준: `|((SlotAngle-90+540)%360)-180| <= 66.5`). `reach="any"`면 8칸 모두 true
  - `Pour_SpendsBatterCost`: `Choose("batter","flour")` 뒤 `Tap(4)==Poured`. 칸 4가 `"open"`, 반죽 flour, 부재료 없음. 돈 180, `Spent==20`. 고른 재료는 그대로 남음
  - `Fill_SortedAndLimited`: 칸 4에 밀가루를 부은 뒤 차례로 확인
    - 슈크림 → `Added`, 돈 -20
    - 팥 → `Added`, 돈 -15. `Fill`이 `["redbean","custard"]`(`Config.Fills` 순서)로 정렬됨
    - 팥 또 → `Shake`, 돈 그대로 (부재료 2개 꽉 참)
    - 다른 칸에 부재료 하나를 넣은 뒤 같은 것을 또 넣음 → `Shake`, 돈 그대로
  - `Glove_CloseFlipDone`: 밀가루 + 팥을 넣은 칸 4에 차례로 확인
    - 장갑 `Tap(4)==Closed` → `"cookA"`, `T==3`
    - `Advance(0.1f)` 28번 → 아직 안 익음
    - 이어서 7번 더 → 칸 4가 돌려받은 목록에 정확히 한 번 나옴, `P==1`
    - `Tap(4)==Flipped` → `"cookB"`, `P==0`
    - `Advance(0.1f)` 35번 더 → 다 익음, `Tap(4)==Hop`, 상태 그대로
  - `NeedGlove`:
    - 부은 칸에 반죽을 든 채 탭 → `NeedGlove`
    - 장갑으로 굽는 중(덜 익은) 칸 탭 → `Shake`
    - 빈 칸에 부재료를 든 채 탭 → `Shake`
  - `Tap_Locked_OutOfReach`: 칸 0(잠김) → `Shake`. 반죽을 든 채 칸 2(Rot 0이라 앞쪽 아님) → `OutOfReach`, 돈 그대로, 칸은 `"empty"`
  - `Money_CanGoNegative`: 돈 10에서 밀가루를 부음 → 돈 -10
  - `DeltaAngle_WrapsAcrossSeam`: `(170,-170)==20`, `(-170,170)==-20`, `(10,20)==10`
  - `Snap_RoundsHalfUp`: Rot 30 → 45, 20 → 0, -30 → -45, 22.5 → 45, -22.5 → 0 (`Math.Floor(Rot/45 + 0.5) * 45`, JS `Math.round`과 같음)
  - `Advance_EasesRotation`: Rot 0 · RotTo 45에서 `Advance(0.05f)` → Rot 31.5 (`Rot += (RotTo-Rot) * min(1, dt*14)`)
  - `Advance_CapsLongFrames`: 닫은 팥 칸에서 `Advance(5)` → `P`가 `0.1/3`(±1e-4)
  - `Advance_PausedDoesNothing`: `Paused=true`면 목록이 비고, `P`와 `Rot`가 그대로
  - `Hints`:
    - 반죽을 들면 앞쪽 빈 칸 {3,4,5}만 `Glows`. 잠긴 칸 · 앞쪽이 아닌 칸은 아님
    - 다 익은 cookA가 앞쪽에 있을 때
      - 장갑이 아니면 `GlovePulse()==true`
      - 장갑이면 `GlovePulse()==false`, `HandlePulse(그 칸)==true`
    - `TabPulse`는 `Pick==null && Drawer==null`일 때만
  - `PickAndDrawer`:
    - `ToggleDrawer("B")` → `"B"`, 한 번 더 → null
    - 서랍이 열린 채 `Choose("fill","custard")` → `false`(잠김), 아무것도 안 바뀜
    - `Choose("fill","redbean")` → `true`, `LastFill=="redbean"`, `Drawer==null`
    - `Choose("glove", null)` → 서랍은 그대로
  - `ProgressTests.Sanitize_FixesBrokenSave`: money -5가 그대로 -5 (나머지 단언 유지). 이름은 그대로 두고 단언만 고침

- [ ] **Step 2: 실패 확인** — Run: `cd unity-tests/CoreTests && dotnet test` → Expected: 컴파일 실패(`Day` 없음)

- [ ] **Step 3: 구현** — `Day.cs`(프로토타입 `startDay` · `slotAngle` · `inFront` · `canAdd` · `tapSlot` · `closeLid` · `flip` · `spend` · `step`의 굽기 부분과 1:1). `SaveData.Sanitize`에서 `money < 0` 줄 삭제. `Tap`의 판정 순서는 프로토타입 그대로:
  1. 잠김 → `Shake`
  2. 앞쪽이 아님 → `OutOfReach`
  3. 빈 칸 + 반죽 → `Poured`
  4. `CanAdd` → `Added`
  5. 장갑 + open → `Closed`
  6. 장갑 + 다 익은 cookA → `Flipped`
  7. 장갑 + 다 익은 cookB → `Hop`
  8. 그 밖: 장갑이 아니고 (open이거나 `P >= 1`)이면 `NeedGlove`, 아니면 `Shake`

  `Advance`는 `dt = min(dt, 0.1)`. `Paused`면 아무것도 안 함

- [ ] **Step 4: 통과 확인** — Run: `dotnet test` → Expected: 1단계 14개 + 새 테스트 모두 PASS

- [ ] **Step 5: 커밋** — `git add unity/Assets/Game/Core unity-tests/CoreTests && git commit -m "유니티 이식 2단계: 하루 굽기 규칙 + 테스트"`

### Task 2: 굽기 화면용 그림과 그리기 도구

**Files:**
- Modify: `tools/gen_unity_ui.py` (빛남 그림 · 원), `unity/Assets/Game/View/Ui.cs`, `unity/Assets/Game/View/Art.cs`, `unity/Assets/Game/View/Tween.cs`
- Generated (커밋함): `unity/Assets/Resources/art/ui/gen/glow/*.png`, `unity/Assets/Resources/art/ui/gen/circle.png` (+ `borders.json`에 `circle: [0,0,0,0]`)

**Interfaces:**
- Consumes: 1단계 `Art.Tex` · `Art.Sliced` · `Ui.Node` · `Ui.Img`
- Produces:
  - 빛남 그림 `ui/gen/glow/<원본 파일 이름>`: 원본 알파를 흐려 색을 입힌 것. 캔버스는 원본보다 가로 · 세로로 각 15%씩 더 큼(`GlowPad = 0.15`). 원본 흐림 크기 σ = (화면 px σ) × 원본 폭 / 화면 폭

    | 대상 | 화면 폭 | 색 | σ(화면 px) | 진하기 |
    |---|---|---|---|---|
    | `props/mold/prop_mold_slot_{empty, closed, batter_*, done_*}` | 56 | `#ffd84a` | 2 | ×2 |
    | `ui/baking/ui_btn_glove` | 64 | `#ffd84a` | 2 | ×2 |
    | `ui/baking/ui_bowl_*` · `ui_tub_*` (`_locked` 빼고) | 56 | `#ffd84a` | 2 | ×2 |
    | `props/mold/prop_mold_front_arc` | 330 | `#ffb347` | 3 | ×1.5 |

    (프로토타입 `.glow` · `.sel` = `drop-shadow(0 0 3px #ffd84a) drop-shadow(0 0 4px #ffd84a)`, `#arc.nudge` = `drop-shadow(0 0 6px #ffb347)`)
  - `ui/gen/circle`: 흰 원(가장자리 부드럽게), 96 × 96
  - `Ui.Center(Transform p, float cx, float cy, float w, float h, float rot = 0, string name = null) → RectTransform` — 가운데 피벗, (cx, cy)가 가운데, CSS 회전 `rot`
  - `Ui.Glow(Transform p, string path, float x, float y, float w, float h) → RawImage` — `path`의 빛남 그림을 (x,y,w,h)보다 15%씩 넓게
  - `Ui.Contain(Transform p, string path, float x, float y, float w, float h) → RawImage` — CSS `object-fit: contain` (그림 비율 유지, 가운데)
  - `Ui.Panel9(Transform p, string path, int slice, float border, float x, float y, float w, float h) → Image` — CSS `border-image: url(path) slice fill / border stretch`. `Art.Border(path, slice, border)`로 `Sprite.Create`(테두리 = slice 네 변, `pixelsPerUnit = 100 × slice / border`), 캐시
  - `Ui.Disc(Transform p, float x, float y, float d, Color c, float fill = 1) → Image` — `circle`을 `Filled` · `Radial360` · 위에서 시계 방향, `fillAmount = fill` (CSS `conic-gradient`)
  - `Tween.Pulse(RectTransform r, bool on = true)` — 피벗이 어디든 가운데 기준으로 커짐: `anchoredPosition = home + Scale(pivot - (.5,.5), size) × (s - 1)`. `on=false`면 크기 1 · 원래 자리. 같은 값으로 매 프레임 불러도 됨
  - `Tween.Keys(RectTransform r, float dur, params Vector2[] scales)` — 크기를 같은 간격 키로 선형 보간, 끝은 마지막 키 (뒤집기 `(1,1)→(1,.1)→(1,1)` 0.26초, 톡 `(1,1)→(1.1,1.1)→(1,1)` 0.22초)
  - 1단계에서 미룬 것 두 개를 함께 고침:
    - `Ui.Sliced` · `Ui.Panel9`는 그림이 없으면 `enabled = false` (흰 네모 대신 안 보임)
    - `Tween.Pulse`가 가운데 기준으로 커짐

- [ ] **Step 1: 생성 확인부터** — `gen_unity_ui.py --check`(새 옵션): 위 표의 원본마다 `ui/gen/glow/<이름>.png`가 있고, 크기가 원본의 1.3배(±1px)인지 확인. `circle`도 확인. 하나라도 틀리면 목록을 출력하고 exit 1
- [ ] **Step 2: 실패 확인** — Run: `python tools/gen_unity_ui.py --check` → Expected: 빠진 빛남 그림 목록, exit 1
- [ ] **Step 3: 구현** — 생성(Pillow: 알파 → 캔버스 15% 늘림 → `GaussianBlur(σ)` → ×진하기 → 색) + C# 도구
- [ ] **Step 4: 확인** — Run: `python tools/gen_unity_ui.py && python tools/gen_unity_ui.py --check` → Expected: `ok`, exit 0. `python tools/sync_unity_assets.py --check` → `ok`. 빛남 그림 3개(칸 · 장갑 · 앞 테두리)를 눈으로 확인. `unity recompile --strict` → 오류 0 · 경고 0. `dotnet test` → PASS
- [ ] **Step 5: 커밋** — `git commit -m "유니티 이식 2단계: 빛남 그림 · 9칸 패널 · 원 · 두근/뒤집기 움직임"`

### Task 3: 굽기 화면 (위 바 · 서랍 · 장갑 · 아래 바 · 일시정지)

**Files:**
- Create: `unity/Assets/Game/View/BakeScreen.cs`
- Modify: `unity/Assets/Game/Game.cs`, `unity/Assets/Game/View/MainScreen.cs` (붕어빵 만들기 → `Game.I.StartDay()`), `unity/Assets/Game/View/Popups.cs`

**Interfaces:**
- Consumes: Task 1 `Day`, Task 2 `Ui.Panel9` · `Ui.Contain` · `Ui.Glow` · `Ui.Center` · `Ui.Disc` · `Tween.Pulse`
- Produces:
  - `Game` — `[NonSerialized] public Day Today; public RectTransform BakeLayer; [NonSerialized] public BakeScreen Bake; void StartDay(); void ShowMain();`
    - `Update()`: `Today != null`이면 `var done = Today.Advance(Time.deltaTime); Bake.Tick(done);`
    - `OnApplicationPause(true)`: 굽는 중이고 멈춰 있지 않으면 `Popups.Pause()`
    - `StartDay`: `Today = new Day(P)`, 메인 레이어 숨김, `BakeLayer` 만들고 `PopLayer.SetAsLastSibling()`
    - `ShowMain`: 굽기 레이어를 지우고 `Today = null`, 메인 다시 그림
  - `class BakeScreen` — `BakeScreen(Day d); void Build(Transform layer); void Tick(List<int> done); void DrawPick(); void SetDrawer(string d) /* Today.Drawer = d 후 막 · 서랍 · 손잡이 위치 · 화살표를 맞춤 */;`
    - 노드: `RectTransform Arc, ArcGlow, Glove;`
    - 3단계가 채울 빈 레이어: `Transform Cust, Shelf, Bags;`
    - Task 4가 채울 자리: `Transform WheelArea;`
  - `Popups.Pause()`. `Show(string k, Func<RectTransform,float> content, bool closable = true)`. `Big(…, bool orange = false)` (주황 = `btn_orange`, 글자 `Ui.Cream`)

- [ ] **Step 1: 화면 순서대로 그리기** (`buildBake()` 483~502행, 뒤에 그린 것이 위)
  1. 배경 `backgrounds/baking/bg_baking_phone` (0,0,390,844)
  2. 위 바
     - `ui/common/ui_topbar_bg` (6,6,378,52)
     - 동전 (14,19,26,26), 알약 (36,18,90,28), 돈 글자 (42,25,80, 16px 가운데)
     - 진행 틀 `ui_progress_frame` (136,24,156,18), 채움 `ui_progress_fill` (138,25,w,16). w = `max(2, 152 × min(1, max(0, Net) / 850))`
     - 별 3개 `ui/baking/ui_star_empty|full` 22 × 22, y 22. x = `min(136 + 156 × s/850 − 11, 276)`, s = 200 · 500 · 850. `Net >= s`면 full
     - 시계 (300,20,26,26): `Ui.Disc` `#6b3f2a` 26 → `#fff1d6` 20 → `#ffb347` 20 (꽉 참)
     - 일시정지 버튼 (338,8,44,44) `ui/baking/ui_btn_pause`
  3. 빈 레이어 `Cust`, 그다음 `Shelf`
  4. 빈 노드 `WheelArea` (0,0,390,844). 그리는 순서만 잡아 두고 Task 4가 틀을 넣음
  5. 앞 테두리 `props/mold/prop_mold_front_arc` (30, 629.78, 330, 104.74) = (CX−115K, CY+57K, 230K, 73K). 그 뒤에 주황 빛남(평소 숨김). `reach != "front"`면 둘 다 숨김
  6. 어두운 막: 버튼 (0,326,390,434), 색 `rgba(30,18,40,.38)`, 소리 없음, 누르면 `SetDrawer(null)`
  7. 반죽 서랍 (0,330,100,314), 부재료 서랍 (228,330,162,314)
     - 배경: 각각 `Panel9("ui/baking/ui_list_panel", 46, 24)`
     - 칸: 56 × 48, 위치 (22 + (k%열)×62, 18 + (k/열)×54). 반죽은 1열(`Config.Batters` 순서), 부재료는 2열(`Config.Fills`를 열린 것 먼저, 순서 유지)
     - 그림: `Ui.Contain` `ui_bowl_<id>` · `ui_tub_<id>`. 잠긴 것은 `ui_bowl_locked` · `ui_tub_locked`이고 소리 없이 흔들림
     - 누르면 `Choose("batter"|"fill", id)` → `SetDrawer(null)` + `DrawPick()`
  8. 서랍 손잡이 2개
     - 버튼 66 × 88, y 334. x는 반죽 4 → 열리면 94, 부재료 320 → 열리면 168
     - 그 안: `Panel9` 패널 (0,0,66,88), 마지막 고른 재료 그림 (9,10,48,40)
     - 화살표 `ui/baking/ui_btn_scroll_down`: `Ui.Center(33,68,30,18, 회전)`. 반죽 −90 → 열리면 90, 부재료 90 → 열리면 −90
     - 누르면 `Today.ToggleDrawer("B"|"F")` → `SetDrawer(Today.Drawer)`
  9. 아래 바 `Panel9("ui/common/ui_panel_next_upgrade", 40, 22)` (6,760,378,80)
  10. 버리기 그림 `ui/baking/ui_btn_trash` (14,768,64,64). 3단계 전까지는 누를 수 없음
  11. 빈 레이어 `Bags`
  12. 장갑 버튼 (312,768,64,64) `ui/baking/ui_btn_glove`. 누르면 `Choose("glove", null)` → `DrawPick()` (서랍은 그대로)
- [ ] **Step 2: 고르기 표시와 매 프레임**
  - `DrawPick()`: 장갑 · 손잡이 재료 그림 · 서랍 칸은 고른 것이면 빛남 그림을 뒤에 깔고 2px 위로
  - `Tick`:
    - 돈 글자 · 진행 채움 · 별을 다시 씀
    - 손잡이 재료 그림 두근 = `TabPulse` (반죽 손잡이만)
    - 장갑 그림 두근 = `GlovePulse()`
- [ ] **Step 3: 일시정지와 메인 연결**
  - `Popups.Pause()`: X 없음. `Today.Paused = true`
    - 제목 "잠시 멈춤"
    - 주황 "계속하기": 닫고 `Paused = false`
    - 흰 "소리 끄기"/"소리 켜기": 둘 중 하나라도 켜져 있으면 둘 다 끄고, 아니면 둘 다 켬. 저장, `UpdateBgm`, 글자를 바꿈
    - 흰 "영업 마치기": 닫고 `Game.I.ShowMain()`
  - 메인의 붕어빵 만들기 → `Game.I.StartDay()`
- [ ] **Step 4: 확인** — Run: `unity recompile --strict` → Expected: 오류 0 · 경고 0. Play에서 콘솔을 읽음 → 붕어빵 만들기 → 굽기 화면, 콘솔 빨간 오류 0. `dotnet test` → PASS
- [ ] **Step 5: 커밋** — `git commit -m "유니티 이식 2단계: 굽기 화면 · 서랍 · 장갑 · 일시정지"`

### Task 4: 원형 틀 (그리기 · 돌리기 · 탭 · 굽기)

**Files:**
- Create: `unity/Assets/Game/View/MoldWheel.cs` (`MoldWheel`, `WheelInput`, `WheelHit`, `CircleHit`)
- Modify: `unity/Assets/Game/View/BakeScreen.cs` (`WheelArea`에 틀을 넣고 `Tick`에서 부름)

**Interfaces:**
- Consumes: Task 1 `Day` · `TapResult`, Task 2 `Ui.Center` · `Ui.Glow` · `Ui.Disc` · `Tween.Keys` · `Tween.Pulse`, Task 3 `BakeScreen.WheelArea` · `Arc` · `ArcGlow` · `Glove`
- Produces:
  - `class MoldWheel` — `MoldWheel(Day d, BakeScreen s); void Build(Transform area); void DrawSlot(int i); void Tick(List<int> done);`
  - `WheelInput : MonoBehaviour, IInitializePotentialDragHandler, IPointerDownHandler, IDragHandler, IPointerUpHandler`
  - `WheelHit : MonoBehaviour { public int i; public bool handle; }`
  - `CircleHit : MonoBehaviour, ICanvasRaycastFilter` — 반지름 128(틀 영역 안 좌표) 안에서만 맞음
  - `static Vector2 Game.ToStage(Vector2 screen)` — 화면 좌표 → 무대 px (왼쪽 위 0,0, 아래로 +)

- [ ] **Step 1: 그리기** (`buildBake()` 474~482행, 틀 안 좌표 230 × 230, 가운데 115,115)
  - 틀 영역: `Ui.Center(195, 548, 256, 256)`, 크기 ×K. 그 안에 투명 원판(`CircleHit` + 투명 Image)과 틀 노드 `Ui.Center(128,128,230,230)`을 둠
  - 틀 노드 안:
    - 원판 `props/mold/prop_mold_disc` (0,0,230,230)
    - 칸 i = 0~7마다 (a = −90 + 45i, d = a + 22.5, 라디안으로 계산)
      - 칸막이 `prop_mold_divider`: 가운데 (115 + 66.7 cos d, 115 + 66.7 sin d), 6 × 59, 회전 a + 112.5
      - 칸: 가운데 (115 + 73.6 cos a, 115 + 73.6 sin a), 56 × 39, 회전 a. 투명 Image + `WheelHit`
      - 게이지: 가운데 (115 + 42.5 cos a, …), 18 × 18, 굽는 중에만 보임. `Disc` `#5b4a52` → `Disc` 채움(`#ffb347`, 다 익으면 `#7bd36b`) → `prop_mold_gauge_ring`
      - 손잡이: 가운데 (115 + 117.3 cos a, …), 34 × 40, 회전 a + 90. 투명 Image + `WheelHit{handle}`. 그림 (11, 9.5, 12, 21). 잠긴 칸이면 숨김
    - 가운데 축 `prop_mold_hub` (92,92,46,46)
  - `DrawSlot(i)` (`drawSlot()` 516~527행)
    - 칸 그림: open → `prop_mold_slot_batter_<반죽>`, 다 익은 cookB → `prop_mold_slot_done_<반죽>`, 나머지는 `locked` · `empty` · `closed`
    - 맨 뒤에 그 그림의 빛남(평소 숨김)
    - open · cookA · cookB이고 부재료가 있으면 도장 `prop_bung_stamp_<f>` 22 × 22, 간격 2, 칸 가운데
- [ ] **Step 2: 매 프레임 `Tick`** (`step()` 868~895행)
  - 틀 노드 회전 = `−Rot`
  - 도장 묶음은 `rotation = identity` (늘 똑바로)
  - 게이지 채움 = `P`, 색 바꿈
  - 손잡이 그림: 다 익은 cookA면 `prop_mold_handle_glow`, 아니면 `prop_mold_handle`. 두근 = `HandlePulse(i)`
  - 칸 빛남 = `Glows(i)`
  - `done`에 든 칸은 `DrawSlot` + `done` 소리
- [ ] **Step 3: 입력** (`bindWheel()` 612~639행)
  - 눌림: `Paused`면 무시. 무대 좌표와 각도 `atan2(y − 548, x − 195)`, 시작 `Rot`, 눌린 대상(`pointerPressRaycast`의 `WheelHit`)을 기억
  - `IInitializePotentialDrag`에서 `useDragThreshold = false`
  - 끌기: 무대 px로 7을 넘게 움직이면 돌리기 시작 → `Turn(Day.DeltaAngle(이전 각도, 지금 각도))`
  - 뗌: 돌렸으면 `Snap()`. 아니면 맞은 `WheelHit`의 칸으로 `Tap(i)` → 결과마다 아래처럼 함
    - `Shake`: 칸 흔들기
    - `NeedGlove`: 장갑 버튼과 칸을 흔들기
    - `OutOfReach`: 앞 테두리 흔들기 + 주황 빛남 0.32초
    - `Poured`: `pour` 소리 + `Persist()` + `DrawSlot`
    - `Added`: `plop` 소리 + `Persist()` + `DrawSlot`
    - `Closed`: `lid` 소리 + `DrawSlot`
    - `Flipped`: `flip` 소리 + 0.26초 납작 + `DrawSlot`
    - `Hop`: 0.22초 톡
- [ ] **Step 4: 확인** — Run: `unity recompile --strict` → Expected: 오류 0 · 경고 0. `dotnet test` → PASS
- [ ] **Step 5: 커밋** — `git commit -m "유니티 이식 2단계: 원형 틀 그리기 · 돌리기 · 붓기/넣기/닫기/뒤집기"`

### Task 5: Unity CLI로 Play 확인 · 캡처 · PR

1단계처럼 Game 뷰 1170 × 2532로 Play한다. 탭은 `EventSystem` 레이캐스트로 흉내 내고, 끌기는 `PointerEventData`로 흉내 낸다(눌림 → 끌기 여러 번 → 뗌). 상태는 `script eval`로 읽는다.

- [ ] **Step 1: 시작** — 메인 → 붕어빵 만들기 → Expected:
  - 굽기 화면, 콘솔 빨간 오류 0
  - 위 바 돈 200, 별 3개 빈 것, 시계 꽉 참
  - 칸 4개 열림, 반죽 손잡이가 두근, 앞 테두리 보임
  - 캡처 `bake_start`
- [ ] **Step 2: 재료** — Expected:
  - 반죽 손잡이 탭 → 어두운 막 · 서랍, 손잡이가 94로 이동하고 화살표가 뒤집힘
  - 잠긴 그릇 탭 → 흔들리기만 함
  - 밀가루 → 서랍이 닫히고 손잡이에 밀가루 그림이 빛남, 앞쪽 빈 칸 3개가 빛남 (캡처 `bake_pick`)
  - 서랍이 열린 채 틀을 탭 → 서랍만 닫히고 틀은 그대로
- [ ] **Step 3: 굽기 한 바퀴** — Expected:
  - 앞 칸 4 탭 → 돈 180 (저장된 JSON도 180)
  - 앞쪽이 아닌 칸 2 탭 → 앞 테두리 흔들림, 돈 그대로
  - 팥 넣기 → 돈 165, 팥 도장 보임. 같은 칸에 팥 또 → 흔들림
  - 장갑 → 닫힘, 게이지가 3초에 다 참, `done` → 손잡이 빛남 · 두근, 장갑을 안 들었을 때는 장갑이 두근
  - 뒤집기 → 3초 뒤 노릇한 붕어빵 + 도장 (캡처 `bake_done`) → 탭하면 톡
- [ ] **Step 4: 돌리기** — Expected:
  - 틀을 끌면 따라 돌고, 놓으면 45° 단위로 맞음
  - 왼쪽 아래를 지나 끌어도 튀지 않음
  - 돌린 뒤 앞쪽 칸이 바뀌고(Rot 45 → {2,3,4}), 도장은 똑바로 (캡처 `bake_turn`)
- [ ] **Step 5: 멈춤과 돌아가기** — Expected:
  - 일시정지 → 게이지가 멈춤 → 계속하기 → 다시 감
  - 소리 끄기 → bgm · sfx 꺼짐, 글자가 "소리 켜기"로 바뀜 → 다시 켬
  - 영업 마치기 → 메인, 돈 = 200 − 쓴 재료비
  - 에디터 Play 일시정지(OnApplicationPause) → 일시정지 팝업이 뜸
- [ ] **Step 6: 경계** — Expected:
  - 설정 "모든 칸" → 앞 테두리 없음, 뒤 칸에도 부어짐
  - 돈 0에서 붓기 → −20. Play를 껐다 켜도 −20
  - `slot5`를 산 저장 → 열린 칸 5개
  - iPad 비율에서 굽기 화면 전체가 보임 (캡처 `bake_ipad`)
  - 확인 뒤 저장은 새 게임으로 돌려놓음
- [ ] **Step 7: 마무리** — `dotnet test` PASS, `unity recompile --strict` 0/0. 최종 리뷰 반영 후 PR → main 병합 (`unity/` · `unity-tests/` · `tools/`)
