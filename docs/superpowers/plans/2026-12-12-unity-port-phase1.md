# 유니티 이식 1단계(뼈대 · 메인 화면) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** 유니티에서 Play를 누르면 프로토타입과 같은 메인 화면이 뜨고, 강화를 사고, 강화 목록 · 설정 팝업을 쓸 수 있다.

**Architecture:** 게임 규칙(수치 · 저장 데이터 · 강화 계산 · 이름)은 UnityEngine을 쓰지 않는 순수 C#(`Assets/Game/Core`)으로 두고 클라우드에서 NUnit으로 테스트한다. 화면(`Assets/Game/View`)은 uGUI를 코드로 만들고, Unity 참조 어셈블리로 클라우드에서 컴파일만 확인한 뒤 기획자 PC에서 Play로 확인한다. 시작은 `[RuntimeInitializeOnLoadMethod]`라서 씬에 아무것도 놓지 않아도 된다.

**Tech Stack:** Unity 6.7 LTS (6000.7) · Universal 2D 템플릿 · uGUI(`RawImage`, `Image`, 기본 `Text`) · C# 9 · 클라우드 확인용 .NET 8 SDK + NUnit, NuGet `UnityEngine.Modules 2021.3.33` · `Unity3D.UnityEngine.UI 2018.3.5.1`(컴파일 확인 전용 참조)

**Spec:** `docs/superpowers/specs/2026-12-12-unity-port-design.md`

## Global Constraints

- 기준 화면 390 × 844, 좌표는 프로토타입 px 그대로(왼쪽 위 기준) → `anchoredPosition = (x, -y)`
- 화면 비율이 다르면 작은 쪽에 맞춤(`CanvasScaler` Expand), 남는 곳은 `#e9dcf4`
- 수치는 프로토타입 `CONFIG` 값 그대로 (`index.html` 143~189행)
- 저장 키 `fox-bung-proto-v1`, 항목 `money · bought · reach · bgm · sfx`
- 그림은 `Resources/art/<프로토타입과 같은 경로>`, 소리는 `Resources/audio/sfx/sfx_<키>`, `Resources/audio/bgm/bgm_stall_loop`
- 글꼴 Jua(OFL) 하나. 그림에 글자를 넣지 않음 (글자는 전부 `Text`)
- 유니티가 만드는 `Library/ Temp/ Logs/ UserSettings/ obj/ *.csproj *.sln`은 저장소에 올리지 않음
- 디자이너 그림(`art/characters/fox/frames/idle_designer/`)은 AI 이미지 생성 기준으로 쓰지 않음
- 저장소 규칙: 작업마다 브랜치 → PR → main 병합

## Review Focus

- 예전 형식이거나 깨진 저장 데이터 → 처음부터 시작하거나 빠진 항목만 기본값, 멈추지 않음 (Task 1 `Sanitize` 테스트)
- 강화하기를 빠르게 두 번 탭 → 한 번만 사지고 돈이 음수가 되지 않음 (Task 1 `Buy` 테스트)
- 강화를 전부 산 뒤 → 바에 "동네 골목 강화 완료", 목록에 "동네 골목 강화를 모두 마쳤어요" (Task 1 `NextUpgrade` 테스트 + Task 4 Play 확인)
- 그림 파일이 빠짐 → 콘솔에 경로 한 번 경고, 게임은 계속 (Task 3 `Art.Tex`)
- 태블릿 · 긴 폰 비율 → 390 × 844 무대 전체가 보이고 잘리지 않음 (Task 5 Play 확인: Game 뷰 비율 2가지)

---

### Task 1: 게임 규칙 (순수 C#) + 테스트

**Files:**
- Create: `unity/Assets/Game/Core/Config.cs`, `unity/Assets/Game/Core/SaveData.cs`, `unity/Assets/Game/Core/Progress.cs`, `unity/Assets/Game/Core/Names.cs`
- Test: `unity-tests/CoreTests/CoreTests.csproj` (net8.0, NUnit; `<Compile Include="../../unity/Assets/Game/Core/**/*.cs" />`), `unity-tests/CoreTests/ProgressTests.cs`, `unity-tests/CoreTests/NamesTests.cs`

**Interfaces:**
- Produces:
  - `static class Config` — `int DayLength=120; int MoldTotal=8, MoldStartOpen=4; string Reach="front"; float CookDefaultTime=8; ... int StartMoney=200; int[] Stars={200,500,850}; float PriceStep=0.1f;` `IReadOnlyDictionary<string, MenuDef> Menu` (삽입 순서 유지: `MenuIds` 배열), `UpgradeDef[] Upgrades`, `(string id, string ko)[] Batters`, `(string id, string ko)[] Fills` (프로토타입 순서), `Dictionary<string,int> BatterCost, FillCost`, 손님 · 온기 · 봉투 · 진열대 수치도 같은 이름으로 (`CustomerMax=3` 등) — 2단계 이후가 쓴다
  - `class MenuDef { string Batter; string[] Fill; int Price; float Time; }`, `class UpgradeDef { string Id; string Kind /* price|unlock|rack|slot */; string Menu; int Cost; }`
  - `[Serializable] class SaveData { public int money; public List<string> bought; public string reach; public bool bgm; public bool sfx; static SaveData New(); void Sanitize(); }`
  - `class Progress { Progress(SaveData s); SaveData Save; bool Has(string id); List<string> UnlockedMenus(); int PriceLevel(string menu); int RackCap(); int OpenCount(); bool Prereq(UpgradeDef u); bool CanBuy(UpgradeDef u); UpgradeDef NextUpgrade() /* 없으면 null */; bool Buy(UpgradeDef u) /* CanBuy가 아니면 false, 아무것도 안 바꿈 */; int Level /* bought+1 */; (HashSet<string> batters, HashSet<string> fills) UnlockedIngredients(); }`
  - `static class Names { string Won(double n) /* 반올림 + 천 단위 쉼표 */; string MenuName(string id); string MenuOf(string batter, IList<string> fills) /* 없으면 null */; float BakeTime(string batter, IList<string> fills); string ItemName(string batter, IList<string> fills); (string name, string tag) UpInfo(UpgradeDef u); }`

- [ ] **Step 1: 실패하는 테스트 작성** — `ProgressTests`:
  - `NewSave_StartsWithRedbeanOnly`: `UnlockedMenus()` == `["redbean"]`, `RackCap()==3`, `OpenCount()==4`, `Save.money==200`, `NextUpgrade().Id=="p_redbean1"`
  - `Buy_WhenAffordable_SpendsAndRecords`: money 200 → `Buy(p_redbean1)` true, money 0, `Has("p_redbean1")`, `PriceLevel("redbean")==1`
  - `Buy_Twice_OrWithoutMoney_ChangesNothing`: 두 번째 `Buy(p_redbean1)` false · money 그대로, money 100에서 `Buy(u_custard)`(400) false
  - `PriceUpgrade_NeedsUnlockFirst`: money 9999, `CanBuy(p_custard1)` false → `Buy(u_custard)` 뒤 true
  - `SlotAndRack_CapAtConfig`: 모든 강화 id를 bought에 → `OpenCount()==8`, `RackCap()==6`, `NextUpgrade()==null`, `UnlockedMenus().Count==6`
  - `Sanitize_FixesBrokenSave`: `bought=null, reach="x", money=-5` → `bought` 빈 목록, `reach=="front"`, `money==0`; 모르는 강화 id는 지우지 않음(다음 지역 대비)
  - `NamesTests`: `MenuName("cornbean")=="옥수수 팥 붕어빵"`, `MenuName("beancream")=="팥·슈크림 붕어빵"`, `MenuName("berry")=="딸기 붕어빵"`, `MenuName("chocobana")=="초코 바나나 붕어빵"`, `ItemName("flour", ["pizza"])=="밀가루 피자 붕어빵"`, `BakeTime("matcha", ["yogurt"])==8`, `BakeTime("flour",["redbean"])==6`, `Won(1234)=="1,234"`, `Won(-55.4)=="-55"`, `UpInfo(slot5)==("붕어빵 틀","+1칸")`, `UpInfo(rack4)==("진열대 한 줄","+1개")`, `UpInfo(p_redbean1)==("팥 붕어빵 가격","+10%")`, `UpInfo(u_custard)==("슈크림 붕어빵","NEW")`

- [ ] **Step 2: 실패 확인** — Run: `cd unity-tests/CoreTests && dotnet test` → Expected: 컴파일 실패(타입 없음)

- [ ] **Step 3: 구현** — 4개 파일, 프로토타입 함수와 1:1 (`has` · `unlockedMenus` · `priceLevel` · `rackCap` · `openCount` · `prereq` · `canBuy` · `buy` · `menuName` · `menuOf` · `bakeTime` · `itemName` · `upInfo`의 이름/태그 부분 · `won`). `using UnityEngine` 금지. `Won`은 `CultureInfo.InvariantCulture`의 `N0`

- [ ] **Step 4: 통과 확인** — Run: `dotnet test` → Expected: 모두 PASS

- [ ] **Step 5: 커밋** — `git add unity/Assets/Game/Core unity-tests/CoreTests && git commit -m "유니티 이식: 게임 규칙(순수 C#) + 테스트"`

### Task 2: 그림 · 소리 · 글꼴을 유니티 폴더로

**Files:**
- Create: `tools/sync_unity_assets.py`, `tools/gen_unity_ui.py`, `unity/.gitignore`, `unity/Assets/Resources/fonts/Jua-Regular.ttf` + `OFL.txt`
- Generated (커밋함): `unity/Assets/Resources/art/**`, `unity/Assets/Resources/audio/**`, `unity/Assets/Resources/art/ui/gen/*.png`

**Interfaces:**
- Produces: `Resources.Load` 경로 = 프로토타입 `A(p)`의 `p` (확장자 없이). 팝업용 9칸 늘이기 그림 `ui/gen/` 이름과 테두리(px, 3배 그림 기준):
  - `panel` (#fff1d6 · 테두리 #6b3f2a 4 · 둥글기 22 · 아래 그림자 8 #3a2416), `row` (#fff9ea · #c9a27a 3 · 16), `x_btn` (#e0525a · #6b3f2a 3 · 12 · 그림자 3, X 표시 포함), `btn_green` / `btn_gray` / `btn_orange` / `btn_plain` (`.buy` · `.big` 색, 테두리 3 · 둥글기 14 · 그림자 4), `seg_on` (#ffd08a · #6b3f2a) / `seg_off` (#fff9ea · #c9a27a) (테두리 3 · 둥글기 12), `dim` (1 × 1 흰색), `smell_paths` (메인 화면 냄새 점선 두 줄, 390 × 140, 프로토타입 SVG 그대로)
  - 각 그림의 9칸 테두리 값은 `unity/Assets/Resources/art/ui/gen/borders.json` (`{"panel":[l,b,r,t], ...}` px)

- [ ] **Step 1: 확인 스크립트부터** — `tools/sync_unity_assets.py --check`: `index.html`의 `A('…')` 접두어 목록(앞에서 뽑은 20여 개 + 정적 `img('…')` 경로)과 실제 복사된 파일을 비교해 빠진 경로를 출력하고 하나라도 빠지면 종료 코드 1

- [ ] **Step 2: 실패 확인** — Run: `python3 tools/sync_unity_assets.py --check` → Expected: 빠진 경로 목록, exit 1

- [ ] **Step 3: 복사 · 생성** — `sync_unity_assets.py`: 프로토타입이 쓰는 `art/` 파일(참고용 `art/reference`, 디자이너 원본 `idle_designer/`, 합성본 `combos/` 제외)과 `audio/`를 `unity/Assets/Resources/`로 복사. `gen_unity_ui.py`: cairo로 위 그림을 3배 크기로 그림. 글꼴은 `github.com/google/fonts` `ofl/jua`에서 받음. `unity/.gitignore`는 Global Constraints의 목록

- [ ] **Step 4: 통과 확인** — Run: `python3 tools/sync_unity_assets.py --check` → Expected: `ok N files`, exit 0. 생성 그림 3개를 눈으로 확인(패널 · X 버튼 · 냄새 점선)

- [ ] **Step 5: 커밋** — `git add tools unity/.gitignore unity/Assets/Resources && git commit -m "유니티 이식: 그림 · 소리 · 글꼴 · 팝업용 그림"`

### Task 3: 화면 바탕 (시작 · 캔버스 · 그림/글자 도구 · 소리 · 저장 · 여우)

**Files:**
- Create: `unity/Assets/Game/Game.cs`, `unity/Assets/Game/View/Ui.cs`, `unity/Assets/Game/View/Art.cs`, `unity/Assets/Game/View/Sound.cs`, `unity/Assets/Game/View/Store.cs`, `unity/Assets/Game/View/StripAnim.cs`, `unity/Assets/Game/View/Tween.cs`
- Test: `unity-tests/CompileCheck/CompileCheck.csproj` (net48, 위 NuGet 참조 2개 + `Microsoft.NETFramework.ReferenceAssemblies`, `<Compile Include="../../unity/Assets/Game/**/*.cs" />`, `LangVersion 9.0`)

**Interfaces:**
- Consumes: Task 1 `SaveData`, `Progress`, `Config`; Task 2 리소스 경로 · `borders.json`
- Produces:
  - `class Game : MonoBehaviour` — `static Game I; Progress P; RectTransform Stage /* 390×844 */; RectTransform MainLayer, PopLayer; void Persist();` 부트: `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Boot()` (이미 있으면 안 만듦), `EventSystem` 없으면 만들기(`#if ENABLE_INPUT_SYSTEM` → `InputSystemUIInputModule`, 아니면 `StandaloneInputModule`), 카메라 배경 `#e9dcf4`, `Application.targetFrameRate=60`
  - `static class Ui` — `RectTransform Node(Transform p, float x, float y, float w, float h, string name=null)`; `RawImage Img(Transform p, string path, float x, float y, float w, float h)`; `Image Sliced(Transform p, string genName, float x, float y, float w, float h)`; `Text Txt(Transform p, string s, float x, float y, float w, float size, TextAnchor a=UpperLeft, Color? c=null)`; `void Outline(Text t, Color c)` (`.sh` 갈색 #8a4b16 / `.shg` 초록 #3f7a22: 아래 2 · 좌우위 1); `Button Btn(Transform p, float x, float y, float w, float h, Action onClick, bool disabled=false)` (투명 히트 영역, 눌렀을 때 `Sound.Sfx("tap")`, 비활성이면 소리 없이 `Tween.Shake`); `static Color Hex(string)`
  - `static class Art` — `Texture2D Tex(string path)` (캐시, 없으면 경로를 한 번만 경고하고 null), `Sprite Sliced(string genName)` (`Sprite.Create` + borders.json 테두리, 3배 그림이라 `pixelsPerUnit` 보정)
  - `static class Sound` — `void Sfx(string key)` (프로토타입 `SFX_VOL` 그대로, 설정 꺼짐이면 무시, AudioSource 4개 돌려 쓰기); `void UpdateBgm()` (`BGM_VOL=0.32`, 반복)
  - `static class Store` — `SaveData Load()` (키 없음 · JSON 깨짐 → `SaveData.New()`, 있으면 `JsonUtility.FromJsonOverwrite` 후 `Sanitize`); `void Save(SaveData s)`
  - `class StripAnim : MonoBehaviour` — `RawImage target; int frames; int[] order; float[] durations;` `uvRect`로 칸 바꿈. 여우 숨쉬기 = `order {0,1,2,3,1,0}`, `durations {4,4,2,2,4,8}/24초`; 굽기 = `{0,1,2,3}`, 각 0.225초
  - `static class Tween` — `void Shake(RectTransform r)` (0.32초 좌우 4px), `void Pulse(RectTransform r)` (0.9초 1→1.08→1 반복)

- [ ] **Step 1: 컴파일 확인 프로젝트 먼저** — `CompileCheck.csproj`만 만들고 빈 `Game.cs`(클래스 선언만)로
- [ ] **Step 2: 확인** — Run: `cd unity-tests/CompileCheck && dotnet build -nologo -v q` → Expected: `Build succeeded`
- [ ] **Step 3: 구현** — 위 7개 파일. 화면 맞춤은 `CanvasScaler.ScaleMode.ScaleWithScreenSize`, 기준 390 × 844, `ScreenMatchMode.Expand`, 무대는 가운데 고정 390 × 844 + `RectMask2D`. 여우는 80 × 49 `RectMask2D` 안에 80 × 80 `RawImage`(프로토타입 `clip-path: inset(0 0 31px 0)`)
- [ ] **Step 4: 확인** — Run: `dotnet build` (CompileCheck) → Expected: 오류 0, 그리고 `cd ../CoreTests && dotnet test` → 여전히 PASS
- [ ] **Step 5: 커밋** — `git commit -m "유니티 이식: 시작 · 캔버스 · 그림/글자/소리/저장 도구 · 여우 애니메이션"`

### Task 4: 메인 화면 + 강화 · 설정 팝업

**Files:**
- Create: `unity/Assets/Game/View/MainScreen.cs`, `unity/Assets/Game/View/Popups.cs`

**Interfaces:**
- Consumes: Task 3 `Ui`, `Art`, `Sound`, `Tween`, `Game.I`; Task 1 `Progress`, `Names`
- Produces: `class MainScreen { void Render(); }` (`Game`이 시작할 때와 돈 · 강화가 바뀔 때 부름), `static class Popups { void Upgrades(); void Settings(); void Close(); bool IsOpen(string kind); }` — 2 · 4단계가 `Pause()` · `Result()`를 같은 틀에 더함

- [ ] **Step 1: 메인 화면** — `renderMain()`의 요소를 같은 좌표로 (배경 · 여우 · 냄새 점선 · 상단 바(Lv · 지역 이름 · 진행 바 너비 `max(2, 88*done/total)` · 돈 · 보석 0 · 설정) · 빠른 버튼 5개(비활성, 목표 버튼 빨간 점) · 다음 강화 바(아이콘 · 이름 · 리본 태그 · 강화하기 초록/회색 + 가격) · 꾸미기(비활성) · 붕어빵 만들기). 강화 아이콘은 `upInfo` 그림 부분(틀 아이콘 / 붕어빵 2개 / 붕어빵 1개)을 `Ui`로. 붕어빵 그리기는 `bung()` 규칙 그대로 `Ui.Bung(Transform p, string batter, IList<string> fills, float w, float x, float y)`를 `Ui`에 더함. 붕어빵 만들기는 이번 단계에선 `Tween.Shake`(2단계에서 연결)
- [ ] **Step 2: 팝업** — 어둡게(#1e1228, 62%) + 패널(폭 342, 위아래 가운데). 강화: 제목 · 돈 · 스크롤 목록(줄 높이 72, 간격 8, 최대 470) · 줄마다 아이콘 · 빨간 태그 · 이름 · 구매 버튼(초록/회색). 설정: 틀 탭 범위(앞쪽 3칸만 / 모든 칸) · 배경음악 · 효과음 켜기/끄기 · 테스트용 +1,000 · 처음부터 다시. 닫기 X는 오른쪽 위. 사면 `Game.I.Persist()` → `MainScreen.Render()` → 강화 팝업이 열려 있으면 다시 그림
- [ ] **Step 3: 확인** — Run: `dotnet build` (CompileCheck) → 오류 0; `dotnet test` (CoreTests) → PASS
- [ ] **Step 4: 커밋** — `git commit -m "유니티 이식: 메인 화면 · 강화/설정 팝업"`

### Task 5: 기획자 PC 프로젝트에 넣고 Play로 확인

**Files:**
- Bring in: 기획자 PC 프로젝트의 `Packages/manifest.json`, `Packages/packages-lock.json`, `ProjectSettings/*` → 저장소 `unity/`
- Deliver: 저장소 `unity/Assets/Game/**`, `unity/Assets/Resources/**` → 기획자 PC 프로젝트 `Assets/`

- [ ] **Step 1:** 기획자에게 연결된 프로젝트 폴더를 확인하고(`get_device_info.connectedFolders`), `Packages/` · `ProjectSettings/`를 가져와 저장소 `unity/`에 넣음
- [ ] **Step 2:** `Assets/Game`, `Assets/Resources`를 PC 프로젝트에 넣음 (`device_commit_files`, 50개씩)
- [ ] **Step 3: Play 확인 (기획자)** — Game 뷰 해상도를 1170 × 2532(또는 390 × 844)로 두고 Play. Expected: 콘솔 빨간 오류 0, 메인 화면이 프로토타입과 같은 배치, 여우 숨쉬기, 강화하기로 돈이 빠지고 바가 다음 강화로 바뀜, 강화 목록 · 설정 팝업 열고 닫힘, 다시 Play해도 돈 · 강화 유지. Game 뷰를 iPad(4:3)로 바꿔도 무대 전체가 보임
- [ ] **Step 4:** 받은 캡처로 어긋난 곳(글자 위치 · 크기 등)을 고치고 2 → 3 반복
- [ ] **Step 5: PR → main 병합** (`unity/` 전체 + `unity-tests/` + `tools/`)
