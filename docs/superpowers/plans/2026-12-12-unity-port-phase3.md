# 유니티 이식 3단계(팔기) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** 다 구운 붕어빵을 장갑으로 틀에서 끌어내 진열대 · 봉투 · 손님 · 버리기로 옮기고, 주문과 똑같이 건네면 팔려서 돈이 들어온다. 따끈한 진열 붕어빵이 많을수록 손님이 자주 온다.

**Architecture:** 2단계처럼 규칙은 UnityEngine 없는 순수 C# `Day`에 둔다. 팔기 규칙은 새 파일 `DaySale.cs`(`partial class Day`)에 두고 NUnit으로 테스트한다. 화면은 두 부분이다. `SaleArea`는 상태를 보고 손님 · 진열대 · 봉투 · 버리기를 그린다. `Drag`는 누름 · 끌기 · 놓기를 받아 `Day.Lift` · `CanDrop` · `Put` · `Unlift`를 부르고, 손가락을 따라가는 그림(고스트)을 움직인다. 매 프레임 흐름은 그대로다: `Game.Update` → `Day.Advance(dt)` → `BakeScreen.Tick`.

**Tech Stack:** Unity 6.7 LTS (6000.7.0f1) · uGUI · Input System UI 모듈 · .NET 8 SDK + NUnit · Unity CLI(`unity recompile --strict`, Play 확인) · Python 3 + Pillow · pycairo(그림 생성)

**Spec:** `docs/superpowers/specs/2026-12-12-unity-port-design.md` (5절 3단계, 3절 "입력"). 기준 코드는 프로토타입 `index.html`이다.
- 손님 · 진열대 · 봉투 그리기: 547~609행
- 끌어다 놓기: 705~809행
- 주문 · 판매 · 떠나기: 820~858행
- 한 프레임의 냄새 · 손님: 900~920행

## Global Constraints

- 2단계 계획의 Global Constraints를 그대로 따른다:
  - 좌표 = 프로토타입 px, `anchoredPosition = (x, -y)`, CSS rotate → `localEulerAngles.z = -각도`
  - static을 쓰는 새 타입에는 static 정리 표시를 붙이고, Core 파일은 `#if UNITY_5_3_OR_NEWER`로 감싼다
  - `unity recompile --strict` 경고 0
  - 디자이너 그림(`art/characters/fox/frames/idle_designer/`)은 AI 이미지 생성에 쓰지 않는다
  - 저장소 규칙: 작업마다 브랜치 → PR → main 병합
- 자리 상수 (`index.html` 441 · 559 · 560 · 707행):
  - `CUST_X = {70, 195, 320}`, `SHELF_X = {40.5, 103, 165, 226, 288, 349}`, `BAG_X = {84, 160, 236}`
  - `BAGC = 35`, `BAG_Y = 767`
  - `PILE.dx = {0, −8, 7, −4, 9, −9}`, `PILE.rot = {−4, 10, −11, 5, −14, 13}`
  - 틀 칸 화면 반지름 `RCS = 73.6 × K = 105.6`
  - 코드 이름: `Day.CustX` · `ShelfX` · `BagX` · `BagC` · `BagY` · `PileDx` · `PileRot` (아래 Task들의 CUST_X 등은 이것을 뜻함)
  - 고스트는 손가락보다 `LIFT = 26` px 위에 있고, 놓을 곳도 그 점에서 찾는다
- 수치는 `Config` 그대로 쓴다:
  - 온기 `WarmCoolTime 45` · `WarmBonus 0.3` · `WarmSteamAt 0.5` · `WarmSmellAt 0.3`
  - 손님 `CustomerInterval 9` · `CustomerSmellBoost 0.35` · `CustomerMaxSmell 6` · `OrderSize {50,30,15,5}` · `TwoKinds 0.35`
  - `RackStart 3`(강화 `rack*`마다 +1, `Progress.RackCap()`), `BagMax 6`, `BagSlots 3`, `DayLength 120`
- 판매 가격(붕어빵 하나) = `floor(가격 × (1 + 0.1 × 가격강화) × (1 + 0.3 × 온기) / 10 + 0.5) × 10`이다. JS `Math.round`와 같게 반올림하고 double로 계산한다. 번 돈은 바로 저장한다.
- 손님은 참을성이 없다. 받을 때까지 기다린다. 주문과 **정확히** 같아야 팔린다: 1개 주문은 붕어빵 하나, 여러 개 주문은 봉투째 건넨다.
- 효과음:

  | 소리 | 언제 |
  |---|---|
  | `takeout` | 틀에서 꺼냄 |
  | `tap` | 진열대에서 집음 · 진열대에 놓음 |
  | `bag` | 봉투 맨 위를 집음 · 봉투에 넣음 · 봉투째 옮김 |
  | `fold` | 봉투째 듦 |
  | `trash` | 버림 |
  | `coin` | 팔림 |
  | `customer` | 손님이 옴 |

  진열대 · 봉투를 탭하기만 하면 소리 없이 톡 튄다.
- 끌기는 처음 누른 오브젝트(진열 줄 · 봉투 자리의 바탕 노드, 틀 영역)가 끝까지 받는다. 끄는 동안 이 노드는 지우지 않고 그 안쪽만 다시 그린다. 설계 3절 "끄는 동안 다른 그림이 다시 그려져도 끊기지 않게"를 지키기 위해서다.

**단계 나눔 조정 (설계 5절 기준):**
- 하루 끝(120초 시계 · 영수증 · 남은 붕어빵을 못 판 것으로 셈)은 4단계다. 3단계에서도 규칙대로 120초가 지나면 손님이 더 오지 않는다. 확인은 2분 안에 하거나 메인에 갔다 다시 들어와서 한다.
- `+130` 같은 떠오르는 글자, 봉투에 쏙 떨어지는 곡선 · 봉투가 눌리는 연출은 5단계(작은 연출)다. 3단계에서는 붕어빵이 바로 봉투에 쌓이고 `bag` 소리가 바로 난다(프로토타입의 움직임 줄이기 모드와 같다).
- 고스트가 제자리로 돌아가는 움직임(0.18초), 손님에게 날아가며 작아지는 움직임(0.22초), 손님이 오고 가는 움직임(0.35초)은 3단계에서 만든다. 어디로 갔는지 보여 주는 끌어다 놓기의 손맛이기 때문이다.
- 키보드로 집고 놓기(`keyDrop`)는 설계에서 빠졌다.

## Review Focus

- **놓으면 안 되는 곳에 놓음**: 배경, 틀, 꽉 찬 줄, 다른 종류 줄, 집은 그 줄, 집은 그 봉투, 주문과 다른 손님. → 그림이 집은 자리로 돌아가고 상태와 돈이 그대로다. 틀에서 꺼낸 것이면 다 익은 뒷면 상태로 돌아간다. (Task 1 `CanDrop_*` · `Lift_*_Unlift*` + Task 5 Step 6)
- **끄는 중에 앱이 뒤로 가서 일시정지됨**: 들고 있던 것은 바로 제자리로 돌아간다. 팝업 뒤에서 팔리거나 버려지지 않는다. (Task 4 `Tick` 취소 + Task 5 Step 7)
- **끄는 중에 두 번째 손가락이 다른 줄 · 봉투 · 틀을 누름**: 무시한다. 첫 손가락의 끌기가 그대로 이어진다. (Task 4 pointerId + Task 5 Step 7)
- **한 프레임 안에 6px 넘게 움직이고 바로 뗌(빠른 튕김)**: 탭이 아니라 끌기로 보고, 뗀 곳에 놓는다. (Task 4 `Up` + Task 5 Step 7)
- **다 받고 떠나는 중(약 1초)인 손님에게 또 놓음**: 다시 팔리지 않고 제자리로 돌아간다. 떠난 자리에는 그 뒤에 새 손님이 온다. (Task 1 `CanDrop_Customer` · `Customer_LeavesAfterSale` + Task 5 Step 7)

---

### Task 1: 팔기 규칙 (순수 C#) + 테스트

**Files:**
- Create: `unity/Assets/Game/Core/DaySale.cs` (`Item` · `OrderLine` · `Customer` · `From` · `Src` · `To` · `Target`, `partial class Day`의 팔기 부분)
- Modify: `unity/Assets/Game/Core/Day.cs` (`public partial class Day`. `Advance`가 `T`를 늘리고 `AdvanceSale(dt)`를 부름)
- Test: `unity-tests/CoreTests/SaleTests.cs` (새로 만듦)

**Interfaces:**
- Consumes: 2단계 `Day`(`Slots` · `Pick` · `InFront` · `Paused` · `Earned` · `P`), `Progress.RackCap()` · `PriceLevel(menu)` · `UnlockedMenus()`, `Names.MenuOf`, `Config` 값
- Produces:
  - 붕어빵 · 주문 · 손님:
    - `class Item { string Batter; List<string> Fill; float Made; }` (`Made` = 꺼낸 순간의 `Day.T`)
    - `class OrderLine { string Menu; int N; }`
    - `class Customer { string Animal; List<OrderLine> Order; bool Done; float Leave = -1; }` (`Leave` = 팔린 뒤 자리를 비울 때까지 남은 초)
  - 끌기 출발지 · 도착지:
    - `enum From { Slot, Lane, Top, Bag }`
    - `struct Src { From From; int I; }` (I = 칸 · 줄 · 봉투 번호)
    - `enum To { Trash, Bag, Lane, Cust }`
    - `struct Target { To To; int I; }`
  - `Day` 필드:
    - `float T`
    - `List<Item>[] Shelf` (6줄, 앞 = 먼저 놓은 것), `List<Item>[] Bags` (3)
    - `Customer[] Cust` (3, null = 빈 자리), `float SpawnIn = 0.8f`
    - `Dictionary<string,int> Sold, SoldAmt; int WasteN, WasteCost` (4단계 영수증이 읽음)
    - `Func<double> Rnd = new Random().NextDouble` (테스트가 바꿔 끼움)
  - `Day` 메서드:
    - `float Warmth(Item it)`, `int Smell()`, `bool CanGrab(Src s)`
    - `List<Item> Lift(Src s)`, `void Unlift(Src s, List<Item> items)`
    - `bool CanDrop(Target t, Src s, List<Item> items)`
    - `int Put(Target t, Src s, List<Item> items)` (손님이면 판매 금액, 아니면 0)
    - `int Sell(int k, List<Item> items)`, `List<OrderLine> NewOrder()`, `bool BagFits(int k)`
  - `Day` static:
    - `bool SameItem(Item a, Item b)`, `bool Fits(Customer c, List<Item> items)`, `int ItemCost(Item it)`
    - `(float x, float y) PileXY(int j)`, `bool GrabsTop(int b, int n, float px, float py)`
    - `readonly float[] CustX, ShelfX, BagX, PileDx, PileRot; const float BagC = 35, BagY = 767`

- [ ] **Step 1: 실패하는 테스트 작성** — `SaleTests`
  - 공통 준비: 새 저장(돈 200, 강화 없음), 도우미 `It(batter, params fills)` = `Made = d.T`인 `Item`
  - 시작과 시간:
    - `Start_EmptyShop`: 줄 6개 · 봉투 3개가 비어 있고, 손님 3자리가 null이다. `SpawnIn == 0.8`, `T == 0`.
    - `Advance_CountsDayTime`: `Advance(0.05)`를 4번 → `T ≈ 0.2`. `Paused`면 그대로. `Advance(1)` → `+0.1`만 늘어남.
  - 온기와 냄새:
    - `Warmth_CoolsOver45s`: `Made 0`일 때 T 0 → 1, T 22.5 → 0.5, T 60 → 0.
    - `Smell_CountsWarmShelfItems`: 진열대에 따끈한 것 3개 → 3. T를 40 늘리면(온기 0.11) → 0. 따끈한 것 8개 → 6. 봉투에 든 것은 세지 않는다.
  - 집기와 되돌리기:
    - `CanGrab_Sources`:
      - 빈 줄 → false, 든 줄 → true. 빈 봉투 → `Top` · `Bag` 모두 false.
      - 칸 4: cookB에 다 익었고 앞쪽이고 장갑을 들었을 때만 true. 장갑이 없거나, 다 익은 cookA이거나, 앞쪽이 아니면 false.
    - `Lift_FromSlot_EmptiesSlotAndStampsTime`: 칸 4가 다 익은 cookB(flour, [redbean])이고 T 5일 때 `Lift`.
      - 돌려받음: `[flour/redbean, Made 5]`
      - 칸 4: `"empty"`, Batter null, Fill 없음, P 0
      - `Unlift`하면 cookB · P 1 · flour · [redbean]으로 돌아온다
    - `Lift_Lane_TakesFront_UnliftPutsBack`: 줄 [A, B] → `[A]`를 돌려받고 줄은 [B]. `Unlift` → [A, B].
    - `Lift_TopAndBag`: 봉투 [A, B]
      - `Top` → `[B]`, 봉투 [A]. `Unlift` → [A, B].
      - `Bag` → `[A, B]`, 봉투 []. `Unlift` → [A, B].
  - 놓을 수 있는 곳:
    - `CanDrop_Lane` (모두 하나씩 놓는 경우):
      - 빈 줄 → true. 같은 종류 2개 든 줄 → true.
      - 다른 종류 → false. 3개 찬 줄 → false. 집은 그 줄 → false. 봉투째 → false.
      - `rack4`를 사면 4번째도 true.
    - `CanDrop_Bag`:
      - 하나를 5개 든 봉투에 → true, 6개 든 봉투에 → false.
      - `Top`을 같은 봉투에 → false, 다른 봉투에 → true.
      - 봉투째를 빈 다른 봉투에 → true. 든 봉투나 같은 봉투에 → false.
    - `CanDrop_TrashAlways`: 하나든 봉투째든 true.
    - `CanDrop_Customer`:
      - 주문 [redbean×1]: 팥 하나 → true. 슈크림 → false. 팔린 손님(`Done`) → false. 빈 자리 → false.
      - 주문 [redbean×2, custard×1]: [팥, 슈, 팥] → true(순서 상관없음). [팥, 슈] → false. [팥, 팥, 슈, 슈] → false.
      - 메뉴에 없는 조합(flour + pizza) → false.
  - 판매와 손님:
    - `Sell_PricesWithWarmthAndUpgrades`: 주문 [redbean×1]에 따끈한 팥을 `Put`한다.
      - 반환값 130, 돈 330, `Earned 130`, `Sold["redbean"] == 1`, `SoldAmt["redbean"] == 130`, 손님 `Done`, `Leave ≈ 1.08`
      - `p_redbean1`을 샀으면 140
      - 45초 지난 것이면 100
      - 봉투째 [팥, 팥]을 주문 [redbean×2]에 → 260
    - `Customer_LeavesAfterSale`:
      - 손님 0에게 판 뒤 `SpawnIn = 100`으로 두고 `Advance(0.1)`를 10번 → 자리 0에 그대로 있다. 한 번 더 → 자리 0이 null.
      - 다시 손님 0에게 판 직후 `SpawnIn = 0`, `Advance(0.01)` → 새 손님은 자리 1 · 2 중 하나에 오고 자리 0은 팔린 손님 그대로다.
    - `Put_TrashCountsWaste`: [flour/redbean]을 버림 → `WasteN 1`, `WasteCost 35`, 돈 그대로.
    - `Put_LaneAndBag`: 줄에는 뒤에 붙는다. 봉투에 하나를 넣으면 뒤에 붙는다. 봉투째 옮기면 대상 봉투가 그 내용이 된다.
  - 주문과 손님 오기:
    - `NewOrder_WeightsAndTwoKinds`: `Rnd`가 정해진 순서로 값을 낸다.
      - 메뉴가 팥뿐이고 `[0, 0]` → `[redbean×1]`
      - 메뉴가 팥뿐이고 `[0.85, 0]` → `[redbean×3]`
      - `u_custard`를 샀고 `[0.85, 0, 0.1, 0.9, 0.6]` → `[redbean×2, custard×1]`
    - `Spawn_UsesSmellAndRandom`: `Rnd = () => 0.5`, `SpawnIn = 0`, `Advance(0.01)`.
      - `Cust[1]`에 곰 손님이 오고, 주문은 `[redbean×2]`, `SpawnIn ≈ 9`
      - 따끈한 진열 붕어빵이 2개면 `SpawnIn ≈ 9 / 1.7`
    - `Spawn_NoneWhenFullOrDayOver`: 3자리가 다 차면 오지 않고 `SpawnIn`이 음수로 계속 줄어든다. `T = 120`이면 오지 않는다.
    - `BagFits_MatchingBagExists`: 주문 [redbean×2]일 때 봉투 [팥, 팥] → true, [팥] → false. 팔린 손님이면 false.
  - 봉투 속 자리:
    - `PileXY_Offsets`: `PileXY(0) == (16, −4)`, `PileXY(7) == (8, −39)`.
    - `GrabsTop_PileGeometry`:
      - 봉투 0에 1개: (119, 770) → true, (119, 800) → false, (150, 770) → false
      - 봉투 0에 3개: (126, 760) → true
- [ ] **Step 2: 실패 확인** — Run: `dotnet test unity-tests/CoreTests` → Expected: 컴파일 실패(`Item` · `Src` 등이 없음)
- [ ] **Step 3: 구현** — `DaySale.cs`
  - 집기와 놓기 규칙은 프로토타입 `lift` · `unlift` · `canDrop` · `put`(717~751행)과 같은 순서로 쓴다. 틀에서 꺼낼 때 남겨 둘 칸 사본은 필드 하나에 둔다(한 번에 하나만 끈다).
  - 판매 규칙은 `fits` · `newOrder` · `sell`(821~851행)과 같게 쓴다.
  - `AdvanceSale(dt)`:
    1. 팔린 손님의 `Leave`를 줄이고, 0 이하가 되면 자리를 null로 비운다.
    2. `T < DayLength`이면 `SpawnIn -= dt`. 0 이하이고 빈 자리가 있으면 손님을 만든다.
       - 자리 = `빈자리[floor(Rnd × 빈자리 수)]`
       - 동물 = `Animals[floor(Rnd × 3)]`
       - 주문 = `NewOrder()`
       - `SpawnIn = 9 / (1 + 0.35 × Smell()) × (0.7 + Rnd × 0.6)`
  - `Sell`은 `Done = true`, `Leave = 1.08f`로 둔다. 0.7초 뒤 떠나기 시작하고, 0.38초 동안 사라진다.
- [ ] **Step 4: 통과 확인** — Run: `dotnet test unity-tests/CoreTests` → Expected: 모두 PASS (2단계 34개 + 새 테스트)
- [ ] **Step 5: 커밋** — `git commit -m "유니티 이식 3단계: 팔기 규칙 + 테스트"`

### Task 2: 빛남 그림 · 쪽지 상자 · 옮기기 움직임

**Files:**
- Modify: `tools/gen_unity_ui.py` (GLOWS · BOXES에 추가), `unity/Assets/Game/View/Tween.cs`, `unity/Assets/Game/Game.cs`
- Create: `unity/Assets/Resources/art/ui/gen/glow/*.png`(새 빛남 그림), `unity/Assets/Resources/art/ui/gen/note.png`

**Interfaces:**
- Consumes: 2단계 `write_glows()` · `Ui.Glow` · `Ui.Sliced` · `TweenFx`
- Produces:
  - `static void Tween.Move(RectTransform r, Vector2 to, float dur, float scaleTo = 1, float alphaTo = 1, bool easeIn = false, Action done = null)`
    - `to` = 부모 안 px(x, 아래로 +)
    - 현재 자리 · 크기 · 투명도에서 `to` · `scaleTo` · `alphaTo`로 옮긴다
    - 곡선: `easeIn`이면 t², 아니면 smoothstep(CSS `ease` 대신)
    - 투명도는 `CanvasGroup`으로 바꾼다
    - `TweenFx`와 섞이지 않게 따로 `MoveFx` 컴포넌트로 만든다. 끝나면 `done`을 부른다
  - `static Vector2 Game.ToScreen(Vector2 stage)` — `ToStage`의 반대(무대 px → 화면 좌표)
  - 빛남 그림 경로 `ui/gen/glow/<파일 이름>`, 쪽지 상자 `Ui.Sliced("note", …)`

- [ ] **Step 1: 빛남 대상 추가** — `GLOWS`에 추가한다. 모두 `#ffd84a`, σ 2, ×2 (프로토타입 `.glow`):
  - `ui/baking/ui_btn_trash`, 폭 64
  - `ui/baking/ui_bag_open`, 66
  - `props/bungeoppang/prop_bung_body_*`, 44
  - `characters/customers/char_cust_*_normal`, 96
  - `ui/common/ui_bubble`, 84
- [ ] **Step 2: 쪽지 상자 추가** — `BOXES["note"] = ("#fff7e8", "#8a4b16", 1.5, 5, 1, "#d9c3ae")`. 봉투 쪽지 `.tag`이고, 그림자 `rgba(90,45,30,.25)`는 크림 위에 섞인 색으로 바꿨다.
- [ ] **Step 3: 생성과 확인** — Run: `python tools/gen_unity_ui.py && python tools/gen_unity_ui.py --check` → Expected: `ok <29 + 새 개수> glow images + circle`. 새 PNG가 `Resources/art/ui/gen/`에 생긴다.
- [ ] **Step 4: `Tween.Move` · `Game.ToScreen` 구현**
- [ ] **Step 5: 확인** — Run: `unity recompile --strict` → Expected: 오류 0 · 경고 0
- [ ] **Step 6: 커밋** — `git commit -m "유니티 이식 3단계: 빛남 그림 · 쪽지 상자 · 옮기기 움직임"`

### Task 3: 손님 · 진열대 · 봉투 · 버리기 그리기

**Files:**
- Create: `unity/Assets/Game/View/SaleArea.cs`
- Modify: `unity/Assets/Game/View/BakeScreen.cs` (버리기 그림 자리에 `Trash` 노드, `SaleArea`를 만들고 `Tick`에서 부름)

**Interfaces:**
- Consumes: Task 1 `Day`(`Shelf` · `Bags` · `Cust` · `Warmth` · `BagFits` · `PileXY` · 자리 상수 · `SameItem` · `RackCap`), Task 2 빛남 그림 · `note` · `Tween.Move`, `Ui.Bung` · `Ui.Glow` · `Ui.Panel9` · `Ui.Disc` · `Tween.Pulse`
- Produces:
  - `class SaleArea` — `SaleArea(Day d)`
  - `void Build(Transform cust, Transform shelf, Transform trash, Transform bags)`
  - 다시 그리기: `void DrawLane(int k); void DrawBag(int b); void DrawCust(int k);`
  - `void Tick()`
  - 빛남과 확대: `void SetGlow(Target t, bool on); void SetHot(Target? t);`
  - 노드:
    - `RectTransform Vis(Target t)` — 확대 · 톡이 걸리는 가운데 피벗 노드
    - `RectTransform LaneRoot(int k), BagRoot(int b)` — Task 4가 `DragSource`를 붙일 바탕 노드
  - `class DropTarget : MonoBehaviour { public Target t; }` (`SaleArea.cs`에 둠). 놓을 곳의 바탕 노드마다 붙인다. 바탕은 투명 Image(raycastTarget true)이고 안쪽 그림은 모두 raycastTarget false
  - `BakeScreen` — `public SaleArea Sale;`

- [ ] **Step 1: 자리 만들기** (`buildBake()` 494~501행)
  - 손님 자리 k: 바탕 (CUST_X[k] − 48, 82, 96, 190)
    - 그 안에 `Away` 노드(오고 가는 움직임), 그 안에 `Vis` 노드
    - 시작은 빈 자리: `Away` (0, 40), 투명도 0
  - 진열 줄 k: 바탕 (SHELF_X[k] − 28, 249, 56, 76), 안에 `Vis`
  - 봉투 자리 b: 바탕 (BAG_X[b], 731, 70, 102), 안에 `Vis`. 바탕이 위 36px를 포함하는 것은 쌓인 붕어빵까지 잡히게 하려는 것이다.
  - 버리기: 바탕 (14, 768, 64, 64), 안에 `Vis`와 `ui/baking/ui_btn_trash`. 그림 뒤에 빛남을 깐다.
- [ ] **Step 2: 그리기** — 바탕은 그대로 두고 `Vis` 안쪽만 지우고 다시 그린다. 빛남 그림은 늘 만들고, 지금 그 자리가 빛나는 중일 때만 켠다.
  - `DrawLane(k)` (`drawShelf()` 547~558행)
    - 붕어빵: j = 뒤 → 앞 순서로 그린다. 폭 `w = 44 × (1 − 0.06j)`, 자리 (28 − w/2 + 2j, 34 − 8j). 몸통마다 그 뒤에 빛남을 깐다.
    - 김: 붕어빵이 있으면 `ui/baking/fx_steam` (26, 26, 12, 21)
    - 개수 점: 위 71에서 가운데 정렬, 5 × 5, 간격 3, `RackCap()`개
      - 찬 칸: `#8a4b16` 7px 원 위에 `#ffd08a` 5px
      - 빈 칸: `rgba(58,36,22,.35)` 5px
      - 빛남: 점마다 `#ffd84a` α .6 11px 원
  - `DrawBag(b)` (`drawBag()` · `bagTag()` · `mini()` 561~594행). 봉투 안쪽 기준은 (0, 36), 곧 화면 y `BAG_Y`다.
    - 손 자리: `Panel9("ui/baking/ui_hand_slot", 48, 33)` (0, 36, 70, 66)
    - 봉투 뒤판: `ui_bag_open`. 불룩함 sc = 1 + 0.03n은 가로로만, 가운데 기준이다: (35 − 33sc, 32, 66sc, 64). 빛남은 그 뒤에.
    - 쌓인 붕어빵 j: 폭 38 붕어빵, `PileXY(j)` + (0, 36) 자리, 38 × 27 가운데 기준 `PILE.rot[j % 6]` 회전
    - 김: (29, 36 + PileXY(n−1).y − 18, 12, 21)
    - 봉투 앞판: `ui_bag_open_front`, 뒤판과 같은 자리
    - 쪽지:
      - 같은 붕어빵끼리 묶는다(`SameItem`). 3종류가 넘으면 앞 2줄 + "+n"
      - 상자 `note` (12, 36 + (줄 > 2 ? 9 : 14), 46, 줄 × 17 + 3)
      - 줄 j: 작은 붕어빵 (1, 1 + 17j)과 "×n" (29, 5 + 17j, 11px, `Ui.Ink`)
      - "+n" 줄은 (6, 5 + 17j)
      - 작은 붕어빵(`mini`): 26 × 21. 몸통 (0, 0, 26, 17). 도장 크기 d = 부재료 2개면 12, 아니면 15. x = [1, 13] 또는 [4.2], y = 17 − 0.75d
  - `DrawCust(k)` (`drawCust()` 596~608행). 손님이 없으면 비운다.
    - 말풍선: 높이 H = 주문 줄 > 1 ? 104 : 72. 자리 (12, 82 − H, 84, H). 바탕 `Panel9("ui/common/ui_bubble", 60, 29)`, 빛남은 그 뒤에 늘여서.
      - 주문이 1개 1줄: 붕어빵 58 (13, 13)
      - 아니면 줄 j: y = 줄 > 1 ? 12 + 34j : 20. 붕어빵 40 (10, y), "×n" (52, y + 5, 17px, `Ui.Ink`)
    - 얼굴: `characters/customers/char_cust_<동물>_<Done ? happy : normal>` (0, 79, 96, 111). 빛남은 그 뒤에.
- [ ] **Step 3: 매 프레임 `Tick`** (`step()` 900~920행)
  - 진열 줄 김: 맨 앞 것의 `Warmth > 0.5`면 보이고, 아니면 안 보인다
  - 봉투 김: 가장 따끈한 것의 `Warmth > 0.5`면 보인다
  - 손님 자리마다 지금 그린 손님과 `Cust[k]`가 다른지 본다:
    - 새 손님이면 `DrawCust` + `customer` 소리 + `Away`를 (0, 0) · 투명도 1로 0.35초에 옮긴다
    - null이 되었으면 `DrawCust`(비움)
  - 팔린 손님이 `Leave ≤ 0.38`이 되면 한 번만 `Away`를 (0, 40) · 투명도 0으로 0.35초에 옮긴다
  - 말풍선 두근 = `BagFits(k)`
  - `SetGlow`는 빛남 그림을 켜고 끈다. `SetHot`은 그 `Vis`를 1.07배로 키우고, 이전 자리는 1로 되돌린다.
- [ ] **Step 4: 확인**
  - Run: `unity recompile --strict` → Expected: 오류 0 · 경고 0
  - Play → 굽기 화면 → 0.8초 뒤 손님 한 명이 아래에서 떠오르고 말풍선에 주문이 보인다
  - `script eval`로 줄 0에 팥 3개, 봉투 0에 [팥, 팥, 슈크림]을 넣고 `DrawLane(0)` · `DrawBag(0)`을 부른다 → 겹친 붕어빵 · 김 · 점 3개가 다 찬다. 봉투에는 쌓인 붕어빵과 쪽지 "×2 / ×1"이 보인다. 캡처 `sale_draw`
  - 콘솔 빨간 오류 0
  - Run: `dotnet test` → Expected: PASS
- [ ] **Step 5: 커밋** — `git commit -m "유니티 이식 3단계: 손님 · 진열대 · 봉투 · 버리기 그리기"`

### Task 4: 끌어다 놓기

**Files:**
- Create: `unity/Assets/Game/View/Drag.cs` (`Drag`, `DragSource`)
- Modify:
  - `unity/Assets/Game/View/MoldWheel.cs`
    - `WheelInput`: 다 익은 칸을 누르면 끌기로 넘긴다. pointerId를 기억한다
    - `MoldWheel.SlotCenter(int i)`
  - `unity/Assets/Game/View/BakeScreen.cs` (맨 위 `Ghost` 레이어, `Drag` 만들기, `Tick`에서 일시정지 취소)
  - `unity/Assets/Game/View/SaleArea.cs` (`DragSource` 붙이기)

**Interfaces:**
- Consumes:
  - Task 1 `Day.CanGrab` · `Lift` · `Unlift` · `CanDrop` · `Put` · `GrabsTop` · `PileXY` · 자리 상수
  - Task 2 `Tween.Move` · `Game.ToScreen`
  - Task 3 `SaleArea.Draw*` · `SetGlow` · `SetHot` · `Vis` · `LaneRoot` · `BagRoot` · `DropTarget`
  - 2단계 `MoldWheel.DrawSlot` · `Tap`, `BakeScreen.SetDrawer`, `Game.ToStage` · `Persist`
- Produces:
  - `class Drag`
    - `Drag(Day d, BakeScreen s)`, `bool Active`
    - `void Down(Src src, PointerEventData e); void Move(PointerEventData e); void Up(PointerEventData e); void Cancel();`
  - `class DragSource : MonoBehaviour, IInitializePotentialDragHandler, IPointerDownHandler, IDragHandler, IPointerUpHandler { public From from; public int i; }`
    - 줄과 봉투 바탕에 붙인다
    - 봉투는 누른 순간 `GrabsTop(i, 개수, 무대 x, y)`로 `Top`인지 `Bag`인지 정한다
  - `BakeScreen` — `public Drag Drag; public Transform Ghost;`
  - `Vector2 MoldWheel.SlotCenter(int i)` — 칸 i의 화면 가운데. a = (−90 + 45i + Rot)°, (195 + 105.6 cos a, 548 + 105.6 sin a)

- [ ] **Step 1: 누름과 집기** (`grab` · `pointermove`, 763~793행)
  - `Down`이 무시하는 경우: `Paused`, 이미 끄는 중(`Active`), `!CanGrab(src)`
  - 기억할 것: pointerId, 시작 무대 좌표, 출발지
  - `IInitializePotentialDrag`에서 `useDragThreshold = false`
  - `WheelInput.OnPointerDown`: 칸(손잡이 아님)이 `CanGrab(Slot, i)`이면 돌리지 않고 `Game.I.Bake.Drag.Down`을 부른다. 이후 그 손가락의 끌기 · 뗌은 `Drag`로 넘긴다.
  - 손가락 구분: `WheelInput`도 처음 누른 pointerId만 받는다. `Drag.Active` 중에는 새 누름을 무시한다.
  - `Move`: 다른 pointerId는 무시한다. 아직 안 집었고 시작점에서 6px 이상 움직였으면 집는다:
    1. `SetDrawer(null)`
    2. `items = Lift(src)`
    3. 소리(Global Constraints 표)
    4. 출발지를 다시 그린다(`DrawSlot` · `DrawLane` · `DrawBag`)
    5. 고스트를 만든다
    6. 모든 놓을 곳에 `SetGlow(t, CanDrop(t, src, items))`. 빛남은 이때 한 번만 정한다(프로토타입과 같다)
- [ ] **Step 2: 고스트**
  - `Ghost` 레이어 노드를 (p.x, p.y − 26)에 둔다
  - 붕어빵: `Ui.Bung(56, −28, −20)`. 그 앞(뒤에 깔림)에 같은 몸통을 (−28, −14)에 `rgba(60,30,10,.35)` 색으로 그려 그림자로 쓴다
  - 봉투째: `ui/baking/ui_bag_closed` 가운데 피벗 (0, 0, 66, 62) = 왼쪽 위 (−33, −31). 그림자도 같은 방식이다. 들면 `Tween.Keys(.22, (1.15,.8), (.95,1.05), (1,1))`
  - 끄는 동안 고스트를 손가락 위치로 옮기고, (p.x, p.y − 26)에서 찾은 놓을 곳이 빛나는 중이면 `SetHot`
  - 놓을 곳 찾기: `EventSystem.RaycastAll`을 `Game.ToScreen(new Vector2(p.x, p.y − 26))`에서 하고, 첫 결과에서 `GetComponentInParent<DropTarget>()`
- [ ] **Step 3: 뗌과 놓기** (`pointerup` · `drop`, 787~809행)
  - 다른 pointerId는 무시한다
  - 아직 안 집었을 때:
    - 시작점에서 6px 이상이면(빠른 튕김) 지금 집고 아래처럼 놓는다
    - 아니면 탭이다. 칸이면 `wheel.Tap(i)`(톡), 줄 · 봉투면 `Vis`에 `Tween.Keys(.22, (1,1), (1.1,1.1), (1,1))`
  - `Paused`면 `Cancel()`
  - 놓기: 모든 빛남 · 확대를 끈다
    - 놓을 곳이 `CanDrop`이면 `Put`
      - 팔렸으면 `Game.I.Persist()`. 손님 얼굴은 `DrawCust`로 기쁜 얼굴이 된다
      - 놓은 곳을 다시 그린다
      - 봉투면 고스트를 바로 지운다
      - 아니면 0.22초 ease-in으로 크기 .5 · 투명도 0이 되며 사라진다. 손님이면 (CUST_X[k], 150)으로 날아가고, 아니면 그 자리에서 사라진다
    - 아니면 0.18초 ease-in으로 출발지 가운데로 돌아간 뒤 고스트를 지우고, `Unlift` 후 출발지를 다시 그린다. 출발지 가운데는 이렇다:
      - 칸: `SlotCenter(i)`
      - 줄: (SHELF_X[i], 301)
      - 맨 위: `BAG_X[b] + PileXY(n).x + 19`, `BAG_Y + PileXY(n).y + 13` (n = 지금 개수)
      - 봉투째: (BAG_X[b] + 35, BAG_Y + 28)
  - `Cancel()`: 들고 있던 것이 있으면 고스트를 바로 지우고 `Unlift` · 다시 그린다. 빛남 · 확대를 끄고, 끄기 상태를 비운다
  - `BakeScreen.Tick` 첫 줄에 `if (d.Paused) Drag.Cancel();` (끄는 중이 아니면 아무것도 안 함)
- [ ] **Step 4: 확인**
  - Run: `unity recompile --strict` → Expected: 오류 0 · 경고 0
  - Run: `dotnet test` → Expected: PASS
  - Play에서 장갑으로 다 익은 칸을 끌어 진열 줄에 놓는다 → 줄에 붕어빵이 생기고 칸은 비고, 콘솔 오류 0
- [ ] **Step 5: 커밋** — `git commit -m "유니티 이식 3단계: 끌어다 놓기 (틀 · 진열대 · 봉투 → 손님 · 진열대 · 봉투 · 버리기)"`

### Task 5: Unity CLI로 Play 확인 · 캡처 · PR

2단계처럼 Game 뷰 1170 × 2532로 Play한다.
- 끌기는 `PointerEventData`로 흉내 낸다: 눌림 → 끌기 여러 번 → 뗌. 두 번째 손가락은 다른 `pointerId`로 흉내 낸다.
- 손님 주문은 `Day.Rnd`를 바꾸거나 `script eval`로 `Cust[k]`를 넣어 정한다.
- 상태는 `script eval`로 읽는다.

- [ ] **Step 1: 손님이 옴** — Expected: 굽기 화면 0.8초 뒤 손님이 떠오르며 `customer` 소리가 나고, 말풍선에 주문이 보인다. 캡처 `sale_start`
- [ ] **Step 2: 틀에서 꺼내기** — 다 익은 칸 4를 장갑으로 끈다. Expected:
  - 6px 전에는 아무 일 없다
  - 6px 넘게 끌면 `takeout` 소리, 칸 4가 비고, 고스트가 손가락보다 26px 위에 있다
  - 놓을 수 있는 곳(빈 줄 · 봉투 · 버리기 · 주문이 맞는 손님)만 빛난다. 위에 오면 1.07배. 캡처 `sale_drag`
  - 줄 0에 놓음 → 줄에 붕어빵, 김, 점 1개
- [ ] **Step 3: 팔기** — Expected:
  - 줄 0의 팥을 팥 1개 주문 손님에게 → 돈 +130(따끈함), `coin` 소리, 기쁜 얼굴. 약 1초 뒤 사라진다. 저장된 돈도 같다.
  - 장갑 없이 다 익은 칸을 끌면 틀이 돈다(꺼내지 않음)
- [ ] **Step 4: 봉투** — Expected:
  - 팥 2개를 봉투 0에 → 쌓이고 쪽지 "×2". 팥 2개 주문 손님의 말풍선이 두근거린다.
  - 봉투 0의 맨 위를 집으면 하나만 나오고, 봉투 몸통을 집으면 봉투째(`fold` 소리, 접힌 봉투 고스트) 나온다
  - 봉투째를 빈 봉투 1로 옮기기 → 옮겨짐
  - 봉투째를 그 손님에게 → 260
- [ ] **Step 5: 버리기와 냄새** — Expected:
  - 버리기에 놓음 → 사라지고 `trash` 소리, `WasteN` +1, 돈 그대로
  - 진열대에 따끈한 것 3개 → 다음 `SpawnIn`이 9 / 2.05 × (0.7~1.3) 범위
- [ ] **Step 6: 안 되는 곳** — 아래 곳에 놓는다:
  - 배경, 틀, 꽉 찬 줄, 다른 종류 줄, 집은 그 줄, 집은 봉투, 주문과 다른 손님

  Expected: 0.18초 뒤 제자리로 돌아오고 상태 · 돈이 그대로다. 틀에서 꺼낸 것은 다 익은 칸으로 돌아온다.
- [ ] **Step 7: Review Focus** — Expected:
  - 끄는 중 `OnApplicationPause` → 일시정지 팝업이 뜨고, 들고 있던 것이 제자리로 돌아온다. 팔림 · 버림이 없다.
  - 끄는 중 다른 pointerId로 줄 · 봉투 · 틀을 누름 → 무시하고, 첫 끌기는 그대로 놓인다
  - 눌림 직후 끌기 없이 멀리서 뗌 → 끌기로 보고 뗀 곳에 놓는다
  - 팔린 뒤 떠나는 손님에게 또 놓음 → 제자리로 돌아온다. 떠난 뒤 그 자리에 새 손님이 올 수 있다.
  - 서랍이 열린 채 줄을 끌면 서랍이 닫히고 끌기가 된다
- [ ] **Step 8: 화면 비율 · 마무리**
  - iPad 비율 캡처 `sale_ipad`
  - 콘솔 빨간 오류 0 · 경고 0
  - `dotnet test` PASS, `unity recompile --strict` 0/0
  - 확인 뒤 저장은 확인 전 상태로 되돌린다
  - 최종 리뷰를 반영한 뒤 PR → main 병합 (`unity/` · `unity-tests/` · `tools/`)
