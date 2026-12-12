# 개발 요청: 구글 시트 → 유니티 불러오기 (수치 테이블 · 리소스 관리)

- 작성일: 2026-12-13
- 요청: 기획자 (땃쥐)
- 근거: 구글 시트 「붕어빵 가게 게임」(수치 테이블), 「붕어빵가게 리소스 관리」(리소스 테이블). 캣점프 때 쓰던 `Sub:` 칸 형식
- 대상: 유니티 이식 (`unity/`). 지금 `Config.cs`에 직접 적힌 수치를 시트에서 받아 오게 바꾼다

## 1. 하려는 것

```
기획자가 시트 수정
  → 유니티 메뉴 [붕어빵 > 구글 시트 불러오기]
  → 모든 탭을 받아서 검사 (7)
      ├ 오류 있음: 아무것도 저장하지 않고 오류 목록을 보여 줌
      └ 통과: unity/Assets/Resources/data/ 에 CSV로 저장 → 바로 적용 → 바뀐 값 목록을 보여 줌
  → 기획자가 git에 커밋 · PR (PR 화면에서 숫자가 어떻게 바뀌었는지 그대로 보임)
```

- **게임은 실행 중에 인터넷을 쓰지 않는다.** 빌드에는 마지막으로 불러와 저장한 CSV가 들어간다
- 저장된 CSV가 없거나 깨졌으면 지금 `Config.cs`에 적힌 값으로 돌아간다 (지금 값 = 기본값)
- Play 중에 불러오면 저장 후 바로 다시 읽는다. 이미 화면에 그려진 것은 다음 판(하루)부터 바뀌어도 된다

## 2. 시트

### 수치 테이블 「붕어빵 가게 게임」 `1MDroj3qi831mkn90anE8ISr_J4k3rIF0tWSe6n320ss`

| 탭 | gid | 들어 있는 칸 |
|---|---|---|
| BaseConfig | 100 | `Sub:Alley`(지역 값) · `Sub:UpgradeRule` · `Sub:Warm` · `Sub:Town` · `Sub:OutfitRule` |
| Menu | 300 | `Sub:Menu`(붕어빵 정의) · `Sub:Alley`(지역별 가격 · 굽는 시간 · 여는 강화) |
| Ingredient | 400 | `Sub:Batter` · `Sub:Fill` |
| Upgrade | 200 | `Sub:Alley`(강화 순서) |
| Customer | 500 | `Sub:Alley`(손님 동물) |
| Outfit | 600 | `Sub:Outfit` (여우 옷. 아직 게임에 없음 → 받아서 검사만) |

### 리소스 테이블 「붕어빵가게 리소스 관리」 `10OowuJ65u3dq3FtY9PCnfU23mbzjn6kvb2bCXCMX5bc`

| 탭 | gid | 들어 있는 칸 |
|---|---|---|
| Setting | 0 | `Sub:Setting` (Path 이름 → 유니티 경로 · 저장소 경로) |
| Bungeoppang | 10 | `Sub:Body` · `Sub:Stamp` · `Sub:Menu` |
| Ingredient | 20 | `Sub:Bowl` · `Sub:Tub` |
| Customer | 30 | `Sub:Customer` · `Sub:Resident` |
| Fox | 40 | `Sub:Animation` · `Sub:Outfit` |
| Background | 50 | `Sub:Background` |
| Sound | 60 | `Sub:Bgm` · `Sub:Sfx` |

시트 ID와 탭 · gid 목록은 에디터 코드(`SheetImport.cs`)에 표로 적는다. 탭이 새로 생기면 읽는 코드도 같이 생겨야 하므로 설정 파일로 따로 빼지 않는다.

## 3. 받는 방법

탭마다 아래 주소에서 CSV를 받는다.

```
https://docs.google.com/spreadsheets/d/{시트ID}/export?format=csv&gid={gid}
```

- 에디터 전용 (`Assets/Game/Editor/`). `UnityWebRequest.Get`으로 받고, 탭마다 진행 막대(`EditorUtility.DisplayProgressBar`)를 보여 준다. 탭 하나에 15초가 넘으면 실패로 본다
- 응답이 CSV가 아니라 HTML(로그인 화면)이면 "시트 공유 설정을 확인하세요"라고 알려 주고 멈춘다
- **조건: 두 시트 모두 「링크가 있는 모든 사용자 · 뷰어」로 공유되어 있어야 한다** (11. 기획자 할 일)
- 시트를 비공개로 두려면 나중에 B안: Google Sheets API + 서비스 계정. 서비스 계정 키(json)는 **저장소에 넣지 않고** 기획자 PC의 사용자 폴더에 두고 경로만 읽는다. 지금은 A안(링크 보기)으로 만든다

## 4. 시트 읽는 규칙 (모든 탭 공통)

시트 모양은 캣점프 형식 그대로다.

```
Sub:Alley                         ← A열이 "Sub:"로 시작하면 칸 제목 (병합되어 있어도 CSV에서는 A열에만 글자가 있음)
No | Key | Value | 설명 | 비고    ← 바로 다음 줄이 머리줄
1  | dayLength | 120 | ...        ← 데이터
...
(빈 줄)                            ← A열과 B열이 둘 다 비면 칸 끝
```

- **열은 머리줄 이름으로 찾는다** (순서가 바뀌거나 열이 늘어도 괜찮게). 코드가 쓰는 열만 읽고 나머지(설명 · 비고 · Image · TotalCost · Margin 등)는 무시한다
- CSV 해석: 따옴표 안의 쉼표 · 줄바꿈 · `""`(따옴표 글자)를 처리한다. 앞뒤 공백은 지운다
- 값 해석 (`CultureInfo.InvariantCulture`)
  - `-` 또는 빈 칸 = 값 없음
  - 숫자: 천 단위 쉼표를 지우고 읽는다 (`1,050` → 1050). 끝이 `%`면 100으로 나눈다 (`10%` → 0.1). CSV는 화면에 보이는 모양 그대로 오기 때문
  - `TRUE` / `FALSE` = 참 · 거짓
- **지역 칸 찾기**: BaseConfig에서 `regionId` 값이 `Config.Region`(지금 `region01_alley`)인 칸의 제목(`Alley`)을 지역 이름으로 쓴다. Menu · Upgrade · Customer에서는 같은 제목(`Sub:Alley`)의 칸을 읽는다. 시장 칸(`Sub:Market`)이 생겨도 지금 지역 칸만 쓴다

## 5. 수치 테이블 → `Config` 연결표

`Config`의 `const` / `static readonly`를 **`static` 필드로 바꾸고 지금 값을 기본값으로 둔다.** 불러온 값으로 덮어쓴다.
`const`를 다른 `const`에서 쓰는 곳(`Day.N = Config.MoldTotal`, `Day.Step`)은 `static readonly`로 바꾼다.

### BaseConfig `Sub:Alley` (Key / Value)

| 시트 Key | Config | 비고 |
|---|---|---|
| regionId | `Region` | |
| regionName | `RegionName` (새로) | 화면에 보이는 지역 이름 |
| dayLength | `DayLength` | |
| startMoney | `StartMoney` | |
| starterMenu | `StarterMenu` (새로) | 처음부터 열린 붕어빵 |
| moldStartSlots / moldMaxSlots | `MoldStartOpen` / `MoldTotal` | |
| moldReach | `Reach` | |
| rackRows | `RackRows` (새로) | `DaySale.Shelf`의 `6` 대신. 진열대 줄 자리(`ShelfX`)가 6개라 6 넘으면 오류 |
| rackStartPerRow | `RackStart` | |
| bagSlots / bagMax | `BagSlots` / `BagMax` | |
| customerMax | `CustomerMax` | |
| firstCustomerDelay | `FirstCustomerDelay` (새로) | `DaySale.SpawnIn = 0.8f` 대신 |
| customerInterval | `CustomerInterval` | |
| customerIntervalRandom | `CustomerIntervalRandom` (새로) | `DaySale` 221줄 `(0.7 + Rnd() * 0.6)` → `(1 - r + Rnd() * 2 * r)` |
| smellBoost / smellMax | `CustomerSmellBoost` / `CustomerMaxSmell` | |
| orderMin · orderMax · orderWeight1~N | `OrderSize` | orderWeight를 1번부터 순서대로 배열로. 지금 코드는 1개부터 세므로 orderMin은 1이어야 함 |
| twoKindsChance | `TwoKinds` | |
| star1Profit · star2Profit · star3Profit | `Stars` | |
| cookDefaultTime | `CookDefaultTime` | |
| nextRegionGoal · moveRewardGem | (아직 없음) | 값이 `-`라 건너뜀. 지역 이동을 만들 때 연결 |

### BaseConfig 나머지 칸

| 칸 | 시트 Key | Config |
|---|---|---|
| `Sub:UpgradeRule` | priceStep | `PriceStep` |
| | priceRound | `PriceRound` (새로) — `DaySale` 186줄 `/ 10 … * 10` 대신 |
| | buyAnyOrder | `BuyAnyOrder` (새로) — 지금은 받아 두기만. 강화 팝업을 만들 때 씀 |
| `Sub:Warm` | warmCoolTime · warmBonus · warmSteamAt · warmSmellAt | `WarmCoolTime` · `WarmBonus` · `WarmSteamAt` · `WarmSmellAt` |
| `Sub:Town` | town* 10개 | `Town*` (새로) — 메인 화면 주민을 유니티로 옮길 때 씀. 지금은 받아 두기만 |
| `Sub:OutfitRule` | outfitStack · outfitKeepOnMove | (아직 없음) 검사만 |

### 표로 된 칸

| 시트 | 읽는 열 | Config |
|---|---|---|
| Menu `Sub:Menu` | Key · Batter · Fill1 · Fill2 | `MenuIds`(줄 순서) · `Menu[key].Batter / Fill` (Fill2가 `-`면 부재료 1개) |
| Menu `Sub:Alley` | Key · Price · Time · UnlockBy | `Menu[key].Price / Time`. UnlockBy는 검사용 (`start`면 StarterMenu와 같아야 함) |
| Ingredient `Sub:Batter` / `Sub:Fill` | Key · Name · Cost | `Batters` / `Fills`(이름, 줄 순서) · `BatterCost` / `FillCost` |
| Upgrade `Sub:Alley` | Key · Type · Target · Cost | `Upgrades` (**줄 순서 = 다음 강화 바 순서**). Key → Id, Type → Kind, Target(`-`면 null) → Menu |
| Customer `Sub:Alley` | Key · Name · Weight | `Animals` · `AnimalKo`. Weight는 지금 모두 1이라 받아 두기만 (나중에 뽑기 확률) |
| Outfit `Sub:Outfit` | Key · Bonus · PriceType · Price | (아직 없음) 검사만 |

## 6. 리소스 테이블

- 받은 CSV를 `Resources/data/resources/`에 저장하고, 탭 · Key · State로 유니티 경로를 찾는 `GameRes.Path(탭, key, state)`를 만든다
  - 예: `GameRes.Path("Customer", "rabbit", "happy")` → `characters/customers/char_cust_rabbit_happy` (`Art.Tex`에 그대로 넣는 경로, 확장자 없음)
  - 경로 = Setting 탭에서 Path 이름으로 찾은 localPath에서 `Assets/Resources/art/`(소리는 `Assets/Resources/`)를 뗀 것 + FileName에서 확장자를 뗀 것
  - 찾는 단위는 **탭 + Key + State** (한 탭에 같은 Key가 State만 다르게 여러 줄 있음: 토끼 손님 normal · happy, 딸기 몸통 · 딸기 도장)
  - localPath가 `-`인 Path(`bungCombo` 완성 붕어빵 275장, `bgSource` 배경 원본, `fox` 설정화)는 저장소 참고용이라 유니티에 없다 → `Path()`는 null
- 지금 문자열을 이어 붙여 만드는 그림 경로 중 **Key가 있는 것부터** `GameRes.Path`로 바꾼다: 손님 얼굴, 반죽 그릇 · 부재료 통(`BakeScreen.Drawer`), 붕어빵 몸통 · 도장, 배경음악 · 효과음. 버튼 · 틀 같은 UI는 리소스 시트에 아직 없으므로 그대로 둔다
- `ui/gen/glow/…`처럼 그림 이름으로 만들어 둔 파일이 있는 그림은, 시트에서 FileName을 바꾸면 그 생성 파일도 다시 만들어야 한다. 없으면 경고 (7)
- Image 열(미리보기 수식)은 CSV에서 `#REF!` 같은 글자로 오므로 무시

## 7. 검사

**오류** (하나라도 있으면 아무 파일도 저장하지 않음)

- 받기 실패, CSV가 아님, 탭에 있어야 할 칸(`Sub:…`)이나 머리줄 열이 없음
- 숫자 자리에 숫자가 아님, 수치 테이블 같은 칸에 Key가 두 번, 리소스 테이블 같은 탭에 Key + State가 두 번
- 연결표(5)에 있는 Key가 시트에 없음 (지우거나 이름을 바꿈)
- Menu: Batter · Fill이 Ingredient에 없음, `Sub:Menu`에 있는데 지역 칸에 가격이 없음 (지역에서 안 파는 붕어빵이면 지역 칸에서 줄을 빼고 Upgrade에서도 빼야 함)
- Upgrade: Type이 price · unlock · rack · slot이 아님, price · unlock인데 Target이 Menu에 없음
- Menu UnlockBy가 `start`도 아니고 Upgrade Key도 아님
- BaseConfig: orderMin이 1이 아님, orderWeight 개수 ≠ orderMax − orderMin + 1, star1 < star2 < star3가 아님, moldStartSlots > moldMaxSlots, rackRows > 6
- 리소스: Path 이름이 Setting에 없음, **게임이 `GameRes.Path`로 찾는 그림**(지금 지역에서 쓰는 손님 · 재료 · 몸통 · 도장 · 배경음악)의 파일이 `Assets/Resources/…`에 없음

**경고** (저장은 하고 목록만 보여 줌)

- **Upgrade Key가 지난번 파일에 있었는데 사라짐** → 저장 데이터에 산 강화가 Key로 남아 있어서, 이름을 바꾸면 이미 산 강화가 풀린다
- 리소스: Status가 `없음` · `안 씀`이 아니고 localPath가 `-`도 아닌데 유니티에 파일이 없음 (예: 시장 · 역 앞 · 스키장 배경은 아직 안 넣음), 유니티 폴더에 있는데 시트에 없는 파일, 생성 파일(`ui/gen/glow`)이 없는 그림
- 지금 게임이 쓰지 않는 칸에서 값이 바뀜 (Town · Outfit 등)

**바뀐 값 목록**: 저장 전 파일과 새 파일을 칸 · Key · 열로 비교해서 `BaseConfig / Alley / dayLength : 120 → 100`처럼 콘솔에 남기고, 개수를 창으로 보여 준다

## 8. 파일

| 파일 | 할 일 |
|---|---|
| `Assets/Game/Core/SheetCsv.cs` (새로) | CSV 해석 → 줄 목록. 칸 나누기(4) → `탭 → 칸 제목 → (머리줄, 줄들)`. 값 해석 도우미. 순수 C# |
| `Assets/Game/Core/GameData.cs` (새로) | 탭 CSV 묶음 → 검사(7) → 결과(오류 · 경고 · 값). `Apply()`가 `Config`에 넣음. 순수 C# |
| `Assets/Game/Core/GameRes.cs` (새로) | 리소스 CSV → `Path(탭, key, state)`. 순수 C# |
| `Assets/Game/Core/Config.cs` | 5의 표대로 필드를 바꾸고 새 필드 추가. 지금 값은 기본값으로 남김 |
| `Assets/Game/Core/Day.cs` · `DaySale.cs` | `Day.N` · `Day.Step` → `static readonly`. 0.8 · 0.7/0.6 · 10 · 6을 Config 값으로 |
| `Assets/Game/View/GameDataBoot.cs` (새로) | `[RuntimeInitializeOnLoadMethod(BeforeSceneLoad)]`에서 `Resources/data/` CSV를 읽어 `GameData` → `Apply()`. 오류면 기본값 그대로 쓰고 콘솔 오류 |
| `Assets/Game/Editor/SheetImport.cs` (새로) | 메뉴 `붕어빵/구글 시트 불러오기`. 시트 · 탭 표(2), 받기(3), `GameData`로 검사, 통과하면 저장 · `AssetDatabase.Refresh()` · Play 중이면 다시 읽기, 결과 창 |
| `Assets/Resources/data/numbers/*.csv`, `data/resources/*.csv` (새로) | 불러오기가 만드는 파일. 탭 하나에 파일 하나 (`BaseConfig.csv` …). **git에 올린다** |

## 9. 테스트 (`unity-tests/CoreTests`, 먼저 실패하는 테스트부터)

- 테스트 자료: 시트에서 받은 CSV를 그대로 `unity-tests/CoreTests/fixtures/`에 둔다 (수치 6탭 + 리소스 7탭)
- `SheetCsvTests`
  - 따옴표 안 쉼표 · 줄바꿈 · `""` 처리
  - `Sub:` 제목 → 머리줄 → 빈 줄에서 칸이 끝남, 한 탭에 칸 여러 개
  - 값 해석: `1,050` → 1050, `10%` → 0.1, `-` · 빈 칸 = 없음, `TRUE`
- `GameDataTests`
  - fixture 전부를 읽으면 오류 0개이고, `Apply()` 뒤 `Config`가 지금 기본값과 똑같다 (지금 시트 = 지금 코드 값이므로)
  - dayLength를 100으로 바꾼 CSV → `Config.DayLength == 100`
  - 오류 하나씩: 없는 Target, orderWeight 개수 틀림, star 순서 틀림, 숫자 아닌 Value, 중복 Key, 연결표 Key 빠짐 → 각각 오류 메시지에 탭 · 칸 · Key가 들어 있음
  - 지난번에 있던 Upgrade Key가 빠지면 경고
  - 열 순서를 바꾼 CSV도 똑같이 읽힘
- `GameResTests`
  - `Path("Customer", "rabbit", "happy")` == `characters/customers/char_cust_rabbit_happy`
  - `Path("Bungeoppang", "strawberry", "stamp")`와 `("Bungeoppang", "strawberry", "body")`가 서로 다른 파일
  - localPath가 `-`인 줄(`bungCombo`, `bgSource`)은 null
  - Setting에 없는 Path 이름이면 오류
- 기존 `ConfigTests` 등은 그대로 통과해야 한다

## 10. 확인

- [ ] 메뉴 `붕어빵 > 구글 시트 불러오기` → 오류 0개 → `Resources/data/numbers/` 6개, `data/resources/` 7개 파일 생김
- [ ] 시트에서 dayLength를 100으로 바꾸고 불러오기 → "바뀐 값 1개: BaseConfig / Alley / dayLength : 120 → 100" → Play하면 하루가 100초
- [ ] 시트에서 Upgrade Target을 없는 이름으로 바꾸고 불러오기 → 오류 창, 파일은 그대로
- [ ] 시트 공유를 끄고 불러오기 → "공유 설정 확인" 안내
- [ ] Play 중에 불러오기 → 다음 판부터 새 값
- [ ] `Resources/data/` 폴더를 지우고 Play → 기본값으로 정상 동작, 콘솔 경고
- [ ] 안드로이드 빌드에서 인터넷을 끈 채로 정상 동작 (CSV가 빌드에 들어감)

## 11. 기획자 할 일

- 두 시트 공유를 **「링크가 있는 모든 사용자 · 뷰어」**로 바꾸기 (시트 오른쪽 위 [공유] → 일반 액세스). 숫자가 링크를 아는 사람에게 보이는 게 싫으면 B안(서비스 계정)으로 바꿔 달라고 하기
- 시트를 고칠 때 지킬 것
  - `Sub:` 제목, 머리줄 열 이름, Key 이름은 바꾸지 않기 (바꾸면 코드도 같이 바꿔야 함). 열 추가 · 순서 바꾸기 · 비고 수정은 자유
  - 칸 사이에는 빈 줄 두기, 칸 안에는 빈 줄 넣지 않기
  - 강화 Key는 출시 뒤에는 절대 바꾸지 않기 (산 강화가 풀림)
- 불러온 뒤 생긴 `Resources/data/*.csv` 변경을 커밋 · PR
