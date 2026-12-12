# 유니티 이식 4단계(하루 끝) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** 하루 120초가 지나거나 일시정지에서 "영업 마치기"를 누르면 하루가 끝난다. 남은 붕어빵은 못 판 것으로 세고, 프로토타입과 같은 영수증 정산이 연출과 함께 뜬다. "메인으로"를 누르면 메인 화면으로 가서 강화를 살 수 있고, 산 강화는 다음 날에 반영된다.

**Architecture:** 2 · 3단계처럼 규칙은 UnityEngine 없는 순수 C# `Day`에 둔다. 하루 끝 규칙은 새 파일 `DayEnd.cs`(`partial class Day`)에 두고 NUnit으로 테스트한다. 화면 쪽 변경은 세 가지다.
- 위 바 시계가 남은 시간을 보여 준다.
- `Game.FinishDay()`가 끌던 것을 정리하고 `Day.Finish()`를 부른 뒤 영수증 팝업(`Popups.Result`)을 연다.
- 영수증 연출은 작은 시간표 컴포넌트(`ReceiptAnim`)가 맡는다.

강화 효과(해금 · 가격 · 진열대 · 칸)는 2 · 3단계에서 이미 `Progress` → `Day`로 적용되고 있다. 그래서 이번에는 Play로 확인만 한다.

**Tech Stack:** Unity 6.7 LTS (6000.7.0f1) · uGUI · Input System UI 모듈 · .NET 8 SDK + NUnit · Unity CLI(`unity recompile --strict`, Play 확인)

**Spec:** `docs/superpowers/specs/2026-12-12-unity-port-design.md` (5절 4단계). 기준 코드는 프로토타입 `index.html`이다.
- 영수증 CSS: 116~133행
- 일시정지 · 영수증: 369~429행
- `finishDay`: 456~461행
- 시계 · 시간 끝: 925~927행

## Global Constraints

- 2 · 3단계 계획의 Global Constraints를 그대로 따른다.
  - 좌표는 프로토타입 px다. `anchoredPosition = (x, -y)`, CSS rotate → `localEulerAngles.z = -각도`. `Ui.Center`의 rot에는 CSS 각도를 넘긴다.
  - static을 쓰는 새 타입에는 static 정리 표시를 붙인다.
  - `unity recompile --strict` 경고 0
  - 디자이너 그림(`art/characters/fox/frames/idle_designer/`)은 AI 이미지 생성에 쓰지 않는다.
  - 저장소 규칙: 작업마다 브랜치 → PR → main 병합
- 수치는 `Config` 그대로 쓴다: `DayLength 120`, `Stars {200, 500, 850}`.
- **하루 끝 규칙** (`finishDay`):
  - 한 번만 끝난다. 끝나면 `Over = Paused = true`가 되어 시간 · 굽기 · 손님이 멈춘다.
  - 진열대 · 봉투의 붕어빵과 반죽이 든 틀 칸(`Batter != null`: open · cookA · cookB)은 모두 못 판 것이다. 하나에 `WasteN +1`, `WasteCost += ItemCost`를 더한다.
  - 돈은 바뀌지 않는다. 화면 상태(진열대 · 봉투 · 틀)는 영수증 뒤에 그대로 둔다.
  - 끌던 것과 제자리로 돌아가던 것은 먼저 제자리에 돌려놓고 센다.
- **시계** (`.clock`, box-sizing border-box):
  - (300, 20)에 26 × 26 크기로, 테두리 3 `#6b3f2a`, 안쪽 바탕 `#fff1d6`
  - 남은 비율 `left = max(0, 1 − T / 120)`만큼 위에서 시계 방향으로 채운다
  - 색은 `left < 0.2`이면 `#e0525a`, 아니면 `#ffb347`
- **영수증 글자** (그대로):

  | 자리 | 글자 |
  |---|---|
  | 가게 이름 | `여우의 붕어빵 가게` |
  | 장소 · 날짜 | `동네 골목 · yyyy.MM.dd HH:mm` (기기 시각) |
  | 판 줄 | `<메뉴 이름>` · `×n` · `<금액>` |
  | 판 게 없을 때 | `판 붕어빵 없음` |
  | 매출 | `매출` · `+<금액>` |
  | 재료비 | `재료비` · `-<금액>` |
  | 못 판 것 (있을 때만) | `못 판 붕어빵 n개` · `<금액>` |
  | 순이익 | `순이익` · 동전 · `<금액>` (음수면 `-` 붙고 빨강) |
  | 맺음 | `감사합니다 · 또 오세요` |
  | 버튼 | `메인으로` |

  금액은 `Names.Won`, 메뉴 이름은 `Names.MenuName`을 쓴다. 판 줄은 `Day.Sold`를 도는 순서(처음 판 순서)대로 쓴다.
- **영수증 색**:
  - 글자 `#5a3a28`
  - 흐린 글자(장소 · 개수 · 판 게 없음 · 못 판 것 · 맺음) `#9a7a5e`
  - 빼는 금액 `#c8423f`
  - 자르는 선 `#c9a27a` 2px 점선. 점선 하나는 6 × 2이고 6마다 하나씩 놓는다(대략 Chrome 점선).
- **영수증 소리와 시간표** (초, 프로토타입 `openResult`, 움직임 줄이기 없음):
  - 영수증이 뜨면 바로 `dayend` 소리
  - `t0 = 0.45`: 영수증 종이가 아래 640px에서 0.8초 동안 올라온다. `print` 소리
  - 종이 안 줄(도장 빼고, 위에서부터 i번째): `t0 + 0.35 + i × 0.08`에 0.2초 동안 나타난다
  - 도장: `tStamp = t0 + 0.35 + 줄 수 × 0.08 + 0.15`에 0.32초 동안 찍힌다. `stamp` 소리
  - 별 i: `tStamp + 0.3 + i × 0.22`에 0.35초 동안 톡 커진다. 받은 별(`i < 별 수`)만 `done` 소리
  - "메인으로" 버튼: `tStamp + 0.3`에 0.3초 동안 나타난다
  - 시작 전에는 모두 처음 모습이다: 종이는 아래, 줄 · 도장 · 버튼은 투명, 별은 크기 0
  - 영수증 묶음(버튼 빼고)을 탭하면 연출을 건너뛰고 모두 끝 모습이 된다. 남은 소리는 내지 않는다. 다만 도장 소리가 아직 안 났으면 한 번 낸다.
  - "메인으로"는 언제든 눌린다(프로토타입과 같다)
- 이번에 안 하는 것:
  - 떠오르는 `+130` 글자 · 봉투 곡선은 5단계
  - 메인 화면 주민은 5단계
  - 움직임 줄이기 설정은 설계 3절에서 뺐다

## Review Focus

- **끄는 중이나 제자리로 돌아가는 0.18초 사이에 하루가 끝남**: 들고 있던 붕어빵은 제자리로 돌아가 못 판 것으로 세어진다. 영수증 뒤에서 팔리거나 버려지거나 사라지지 않는다. (Task 2 `Drag.Cancel` 정리 + Task 4 Step 5)
- **"영업 마치기"를 빠르게 두 번 누르거나, 시간 끝과 겹침**: 영수증은 하나만 뜨고 못 판 것도 한 번만 센다. (Task 1 `Finish_OnlyOnce` + Task 2 `FinishDay` + Task 4 Step 5)
- **영수증이 찍히는 중에 탭함**: 바로 끝 모습이 되고 도장 소리는 한 번만 난다. "메인으로"는 연출 중에도 눌린다. (Task 3 `Skip` + Task 4 Step 3)
- **하나도 못 팔았거나 순이익이 음수**: `판 붕어빵 없음`이 나오고 별 0, 순이익은 빨간 `-n`이다. (Task 1 `StarCount_FromNet` + Task 4 Step 5)
- **영수증이 떠 있는 동안 앱이 뒤로 감**: 일시정지 팝업이 영수증을 덮지 않는다. 돌아오면 영수증이 그대로다. (`Game.OnApplicationPause`는 `Paused`면 열지 않음 + Task 4 Step 5)

---

### Task 1: 하루 끝 규칙 (순수 C#) + 테스트

**Files:**
- Create: `unity/Assets/Game/Core/DayEnd.cs` (`partial class Day`의 하루 끝 부분)
- Test: `unity-tests/CoreTests/DayEndTests.cs` (새로 만듦)

**Interfaces:**
- Consumes: `Day.T` · `Paused` · `Earned` · `Spent` · `Net` · `Slots` · `Shelf` · `Bags` · `WasteN` · `WasteCost` · `Advance(dt)`, `Day.ItemCost(Item)`, `Config.DayLength` · `Stars`
- Produces:
  - `bool Over` (끝난 날)
  - `bool Finish()` (처음이면 true. 두 번째부터는 아무것도 안 바꾸고 false)
  - `float TimeLeft` (= `max(0, 1 − T / DayLength)`)
  - `bool TimeUp` (= `T >= DayLength`)
  - `int StarCount` (= `Stars` 중 `Net` 이상인 개수)

- [ ] **Step 1: 실패하는 테스트 작성** — `DayEndTests`
  - 공통 준비: 3단계 `SaleTests`와 같은 `NewDay` · `It` 도우미를 이 파일에도 둔다.
  - `Finish_CountsLeftoversAsWaste`:
    - 준비: `Put`으로 [flour/redbean] 하나를 버린다(`WasteN 1`, `WasteCost 35`). 그다음:
      - 줄 0 = [flour/redbean]
      - 봉투 0 = [flour/custard, flour/redbean]
      - 칸 4 = cookA, flour, [redbean], P 0.3
      - 칸 3 = open, corn, []
      - 칸 5 = empty
    - `Finish()` → true
    - `Over`, `Paused`가 true다
    - `WasteN == 6`, `WasteCost == 35 + 35 + 40 + 35 + 35 + 30 == 210`
    - 돈은 그대로다. 줄 0 · 봉투 0 · 칸 4의 내용도 그대로다.
  - `Finish_OnlyOnce`: 줄 0 = [flour/redbean]이고 `Finish()` 뒤 `Finish()` → false. `WasteN == 1` 그대로.
  - `Finish_StopsTheDay`: 칸 4가 cookA(P 0.3)이고 `SpawnIn = 0.01`인 날을 `Finish()`한 뒤 `Advance(0.05)`.
    - `T`가 그대로다
    - 칸 4의 P가 0.3 그대로다
    - 손님 3자리가 모두 null이다
  - `TimeLeft_AndTimeUp` (오차 1e-4):
    - T 0 → 1, false
    - T 60 → 0.5
    - T 96 → 0.2
    - T 119.9 → false
    - T 120 → 0, true
    - T 130 → 0
  - `StarCount_FromNet` (`Earned`, `Spent`):
    - (199, 0) → 0
    - (200, 0) → 1
    - (700, 200) → 2
    - (849, 0) → 2
    - (850, 0) → 3
    - (100, 300) → 0
- [ ] **Step 2: 실패 확인** — Run: `dotnet test unity-tests/CoreTests` → Expected: 컴파일 실패(`Finish` · `Over` 등이 없음)
- [ ] **Step 3: 구현** — `DayEnd.cs`. 틀 칸은 `new Item { Batter = s.Batter, Fill = s.Fill }`로 `ItemCost`를 구한다.
- [ ] **Step 4: 통과 확인** — Run: `dotnet test unity-tests/CoreTests` → Expected: 모두 PASS (3단계 56개 + 새 5개 = 61개)
- [ ] **Step 5: 커밋** — `git commit -m "유니티 이식 4단계: 하루 끝 규칙 + 테스트"`

### Task 2: 시계 · 하루 끝 흐름 · 영수증 그리기

**Files:**
- Modify: `unity/Assets/Game/View/BakeScreen.cs`
  - 시계의 세 번째 `Ui.Disc`(지금은 꽉 찬 모양)를 필드 `clock`에 둔다
  - `Tick`에서 `fillAmount = d.TimeLeft`로 채우고 색을 바꾼다
  - 위 바 주석의 "2단계는 꽉 찬 모양"을 지운다
- Modify: `unity/Assets/Game/View/Drag.cs`: 제자리로 돌아가던 고스트도 `Cancel()`이 마무리한다
- Modify: `unity/Assets/Game/Game.cs`
  - `FinishDay()`를 추가한다
  - `Update`에서 `Bake.Tick` 뒤에 `if (Today.TimeUp && !Today.Over) FinishDay();`
- Modify: `unity/Assets/Game/View/Popups.cs`: "영업 마치기"가 `Close()` 뒤 `Game.I.FinishDay()`를 부른다. 주석의 "4단계 전까지는 메인으로"를 지운다.
- Modify: `unity/Assets/Game/View/Art.cs`: 네 변의 자르기 값이 다른 border-image용 `Border` 겹지정을 추가한다
- Create: `unity/Assets/Game/View/Receipt.cs` (`public static partial class Popups`의 `Result()`)

**Interfaces:**
- Consumes: Task 1의 `Over` · `Finish()` · `TimeLeft` · `TimeUp` · `StarCount`. 2단계 `Popups.Close()` · `Show`의 어두운 바탕(#1e1228 62%). `Ui.Btn` · `Ui.Sliced("btn_orange")`, `Ui.Bung`, `Ui.Width`
- Produces:
  - `void Game.FinishDay()`
    - `Today == null`이거나 `Over`면 아무것도 안 한다
    - 그 밖에는 `Bake.Drag.Cancel()` → `Today.Finish()` → `Persist()` → `Popups.Result()` 순서로 부른다
  - `void Drag.Cancel()`
    - 끄는 중이면 지금처럼 제자리로 돌린다
    - 돌아가는 중이면(`returning`) 그 고스트를 지우고, 바로 `Unlift` · 다시 그리기를 한 뒤 `returning = false`
    - 고스트를 지우면 그 위의 `MoveFx`도 사라지므로 귀환 콜백은 불리지 않는다
    - 그래서 돌아갈 고스트와 그 출발지 · 붕어빵을 필드에 둔다
  - `Sprite Art.Border(string path, Vector4 slice, float top)`
    - `slice`는 (왼, 아래, 오른, 위) 그림 px
    - `pixelsPerUnit = 100 × slice.w / top`. 위 변이 화면에서 `top` px이 되고, 나머지 변은 같은 비율로 그려진다
  - `void Popups.Result()`
    - 영수증을 끝 모습으로 그린다(연출은 Task 3)
    - Task 3을 위해 다음을 남긴다: 별 3개 `RectTransform[]`, 종이(그림자 포함) 노드, 종이 안 줄 노드 목록 `List<RectTransform>`(위에서부터, 도장 빼고), 도장 노드, 버튼 노드, 묶음 탭 노드

- [ ] **Step 1: 시계 · 마치기 흐름 · Drag 정리 구현** — 위 Files 내용대로 구현한다.
- [ ] **Step 2: 영수증 그리기 구현** — `Receipt.cs`
  - 바탕: 먼저 `Close()`하고, `Show`처럼 PopLayer에 어두운 root를 둔다. kind는 `"result"`이고 패널은 없다.
  - 높이 계산:
    - 영수증 높이 `H = Y + 48` (Y = 아래 표의 마지막 y)
    - 묶음 높이 `H + 136` (별 52 + 12 + 영수증 + 12 + 버튼 60)
    - 묶음 위 `top = round((844 − (H + 136)) / 2)`
  - 별: `ui/baking/ui_star_full | empty`, 52 × 52, (105 + 64i, top). `i < StarCount`이면 full이다.
  - 종이: (45, top + 64)에 300 × H
    - 그림 `ui/result/ui_receipt_paper`, `Art.Border(path, (16, 64, 18, 63), 22)`, Sliced
    - 그림자: 같은 그림을 (30, 18, 40, 0.35)로 물들여 6px 아래에 먼저 그린다
  - 종이 안: 글자 기본 17px `#5a3a28`. 안쪽 왼쪽 위는 종이 기준 (21, 22)이고 안쪽 폭 CW는 258이다. 줄마다 노드 하나를 둔다.

    | # | 줄 | 안쪽 y (높이) | 내용 |
    |---|---|---|---|
    | 0 | 로고 | 0 (59) | `ui/result/ui_receipt_logo` 58 × 59, x 100 |
    | 1 | 가게 이름 | 61 (24) | 20px, 가운데, 글자 y +2 |
    | 2 | 장소 · 날짜 | 87 (16.25) | 13px 흐린 글자, 가운데, 글자 y +1.6 |
    | 3 | 선 | 111.25 (2) | 점선 |
    | 4… | 판 줄 j | 121.25 + 34j (34) | 아이콘 40 × 31 at (0, 1.5) 안에 `Ui.Bung(batter, fill, 40)`. 이름 16px x 46 폭 104, 글자 y +9 (넘치면 `…`로 자름). `×n` 15px 흐린 글자, 오른쪽 맞춤, x 156 폭 34, y +9.5. 금액 17px, 오른쪽 맞춤, x 196 폭 62, y +8.5 |
    | 〃 | 판 게 없음 | 121.25 (26.75) | 15px 흐린 글자, 가운데, 글자 y +5.9 |
    | | 이후 Y | | Y = 121.25 + 판 줄 높이 합 |
    | +1 | 선 | Y + 8 (2) | 점선. Y += 18 |
    | +2 | 매출 | Y (28) | 왼쪽 `매출`, 오른쪽 `+금액`, 글자 y +5.5. Y += 28 |
    | +3 | 재료비 | Y (28) | 왼쪽 `재료비`, 오른쪽 `-금액`(빨강), 글자 y +5.5. Y += 28 |
    | (+4) | 못 판 것 | Y − 4 (22) | `WasteN > 0`일 때만. 14px 흐린 글자: 왼쪽 x 12 `못 판 붕어빵 n개`, 오른쪽 `금액`, 글자 y +4. Y += 18 |
    | +5 | 선 | Y + 8 (2) | 점선. Y += 18 |
    | +6 | 순이익 | Y (40) | 26px. 왼쪽 `순이익`, 오른쪽 [동전 26][5][금액]. 글자 · 동전 y +7. Y += 40 |
    | +7 | 맺음 | Y (62) | 15px 흐린 글자, 왼쪽, 글자 y +23.5. Y += 62 |

  - 도장: `Ui.Center(종이, 249, H − 55, 80, 78, −14)`, `ui/result/ui_receipt_stamp`, 불투명도 0.88. 줄 목록에 넣지 않는다.
  - 버튼: (45, top + 64 + H + 12)에 300 × 60. `Big`과 같은 주황 그림(`btn_orange` 300 × 64)과 크림색 22px 글자 `메인으로`. 누르면 `Close()` → `Game.I.ShowMain()`.
  - 묶음 탭 노드: (45, top, 300, H + 136)의 투명 Image 버튼(소리 없음). 버튼보다 먼저 만들어 버튼이 위에 오게 한다. Task 2에서는 누르면 아무 일도 없다.
- [ ] **Step 3: 컴파일** — Run: `cd unity && unity recompile --strict` → Expected: errors 0, warnings 0
- [ ] **Step 4: Play로 빠른 확인** — 굽기 화면에서 `Today.T = 117`로 둔다. Expected:
  - 시계가 빨갛고 거의 비어 있다
  - 약 3초 뒤 영수증이 끝 모습으로 뜬다. 판 게 없으면 `판 붕어빵 없음`
  - "메인으로"를 누르면 메인 화면으로 간다
  - 콘솔 오류 0
- [ ] **Step 5: 커밋** — `git commit -m "유니티 이식 4단계: 시계 · 하루 끝 흐름 · 영수증 그리기"`

### Task 3: 영수증 연출

**Files:**
- Create: `unity/Assets/Game/View/ReceiptAnim.cs`
- Modify: `unity/Assets/Game/View/Receipt.cs` (`Result()`가 `ReceiptAnim`을 붙이고 시간표를 등록한다. 묶음 탭 → `Skip()`)

**Interfaces:**
- Consumes: Task 2 `Result()`가 남긴 노드들, `Sound.Sfx`
- Produces: `class ReceiptAnim : MonoBehaviour`
  - `void Track(float at, float dur, Action<float> apply)`
    - `apply(p)`의 p는 0~1로 자른 진행률이다
    - 등록할 때 바로 `apply(0)`을 부른다
    - 매 프레임 `Time.deltaTime`으로 진행한다
  - `void Sfx(float at, string key, bool onSkip = false)`: `at`에 한 번 낸다. `onSkip`이면 건너뛸 때 아직 안 났을 경우 한 번 낸다.
  - `void Skip()`: 모든 트랙을 `apply(1)`로 만들고 남은 소리는 버린다(`onSkip`만 낸다). 두 번째부터는 아무 일도 없다.

- [ ] **Step 1: 구현** — Global Constraints의 시간표대로 등록한다.
  - 종이: y 오프셋 `640 × (1 − e)`, `e = 1 − (1 − p)³`
    - CSS `cubic-bezier(.2, .7, .3, 1)`을 쉬운 감속 곡선으로 대신한다
  - 줄 · 버튼: CanvasGroup alpha = smoothstep(p)
  - 도장: 두 구간이고, 구간마다 smoothstep을 쓴다
    - p ≤ 0.65: 크기 1.9 → 0.9, 불투명도 0 → 0.88
    - p > 0.65: 크기 0.9 → 1, 불투명도 0.88
  - 별: 두 구간이고, 구간마다 smoothstep을 쓴다
    - p ≤ 0.7: 크기 0 → 1.15
    - p > 0.7: 크기 1.15 → 1
  - 소리: `dayend`는 0에, `print`는 t0에, `stamp`는 tStamp에(`onSkip`), `done`은 받은 별마다 낸다.
- [ ] **Step 2: 컴파일** — Run: `cd unity && unity recompile --strict` → Expected: errors 0, warnings 0
- [ ] **Step 3: Play로 빠른 확인** — Expected:
  - 시간을 끝내면 종이가 아래에서 올라오고, 줄이 하나씩 나타난다
  - 도장이 쾅 찍히고, 별이 톡 커지고, 버튼이 나타난다
  - 중간에 영수증을 탭하면 바로 끝 모습이 된다
  - 콘솔 오류 0
- [ ] **Step 4: 커밋** — `git commit -m "유니티 이식 4단계: 영수증 연출 (출력 · 도장 · 별 · 건너뛰기)"`

### Task 4: Unity CLI로 Play 확인 · 캡처 · PR

3단계처럼 Game 뷰 1170 × 2532로 Play한다.
- 끌기는 `PointerEventData`로 흉내 낸다.
- 소리는 `Sound` 캐시를 비웠다가 다시 읽어 확인한다.
- 시간은 `Today.T`를 바꿔 앞당긴다.

- [ ] **Step 1: 시계** — 새 하루. Expected:
  - T 0이면 꽉 찬 주황
  - T 60이면 반
  - T 97이면 빨강(남은 비율 0.19)
  - 캡처 `day_clock`
- [ ] **Step 2: 시간이 끝나 영수증** — 다음을 만든 뒤 T 118로 둔다:
  - 따끈한 팥 2개를 판다(+260)
  - 1개를 버린다
  - 진열대에 1개, 봉투에 1개, 굽는 칸 1개를 남긴다

  Expected:
  - T 120에서 영수증이 뜬다
  - 줄은 `팥 붕어빵 ×2 260`
  - 매출 `+260`, 재료비 = 그날 `Spent`
  - `못 판 붕어빵 4개`와 그 금액
  - 순이익 = 260 − Spent, 별은 `StarCount`
  - 소리는 dayend → print → stamp → done(별 수만큼)
  - 캡처: 출력 중 `result_print`, 끝 `result_final`
- [ ] **Step 3: 건너뛰기** — 다시 하루를 끝내고 0.8초쯤 뒤 영수증을 탭한다. Expected:
  - 바로 끝 모습이 된다
  - `stamp` 소리가 한 번 난다
  - 이후 `done`은 안 난다
  - 연출 중 "메인으로"를 누르면 메인 화면으로 간다
- [ ] **Step 4: 메인과 강화 효과** — "메인으로" 뒤 Expected:
  - 메인의 돈 = 저장된 돈 = 시작 돈 + 매출 − 재료비
  - `u_custard` · `rack4` · `slot5` · `p_redbean1`을 사고 새 하루를 연다:
    - 슈크림 통이 열려 있다
    - 열린 칸이 5개다
    - 진열 줄 점이 4개다
    - 따끈한 팥이 140에 팔린다
    - `Rnd`를 정하면 슈크림 주문이 온다
- [ ] **Step 5: Review Focus** — Expected:
  - 끄는 중에 T를 120으로 → 붕어빵이 제자리로 돌아오고, 못 판 것에 세어진다
  - 안 되는 곳에 놓은 직후(0.18초 안) T를 120으로 → 같다(사라지지 않음)
  - 일시정지 → "영업 마치기"를 연달아 두 번, 그리고 `FinishDay()`를 한 번 더 → 영수증 하나(PopLayer 자식 1), `WasteN`은 한 번만 셈
  - 아무것도 안 팔고 반죽만 부은 날 끝내기 → `판 붕어빵 없음`, 별 0, 순이익이 빨간 `-n`
  - 영수증이 뜬 채 `OnApplicationPause(true)` → 일시정지 팝업이 안 뜨고 영수증이 그대로다
- [ ] **Step 6: 화면 비율 · 마무리**
  - iPad 비율 캡처 `result_ipad`. 판 종류가 6가지인 영수증도 화면 안에 들어오는지 본다(묶음 높이 ≤ 844)
  - 콘솔 빨간 오류 0 · 경고 0
  - `dotnet test` PASS, `unity recompile --strict` 0/0
  - 확인 뒤 저장은 확인 전 상태로 되돌린다
  - 최종 리뷰를 반영한 뒤 PR → main 병합 (`unity/` · `unity-tests/`)
