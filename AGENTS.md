# AGENTS.md — 여우의 붕어빵 가게 저장소 안내

사람과 AI(Claude Code · Codex) 모두 작업 전에 읽는 지도. **무엇을 만들지**는 기획서 · 요청서가 정하고, 이 문서는 **어디에 무엇이 있는지**만 알려 준다. 코드를 크게 옮기거나 새 파일을 만들면 이 문서도 같이 고친다.

## 1. 이 저장소

- 세로 화면 모바일 캐주얼 타이쿤. 붕어빵을 직접 굽고, 미리 진열해 냄새로 손님을 끌어 가게를 키운다
- 엔진: **Unity 6.7 (6000.7.0f1)**. 무대 390 × 844 pt, 왼쪽 위 기준 좌표
- **기획서**: claude.ai 프로젝트 「붕어빵 타이쿤 게임」의 `기획서/01 ~ 12` (저장소 밖). 기획자가 정한 것 = [확정], Claude 제안 = [제안]
- **개발 요청서**: `docs/dev/YYYY-MM-DD-주제.md`. 기획서를 유니티 작업 단위로 옮긴 것 (자리 · 수치 · 확인 항목). 코드는 요청서를 따르고, 요청서와 코드가 다르면 마음대로 정하지 말고 보고
- `index.html` = 예전 HTML 프로토타입. **더 이상 고치지 않음** (코드 주석의 '프로토타입 …'은 이 파일의 함수 이름)

## 2. 폴더

| 폴더 | 내용 |
|---|---|
| `unity/Assets/Game/` | 게임 코드 (3절) |
| `unity/Assets/Resources/` | 게임이 읽는 파일: `art/`(그림) · `audio/`(bgm · sfx · voice) · `data/numbers/`(수치 CSV) · `data/resources/`(리소스 표 CSV) · `fonts/` |
| `unity-tests/CoreTests/` | Core 테스트 (유니티 없이 `dotnet test`). `fixtures/` = 테스트용 시트 CSV 사본 |
| `art/` | 그림 원본 · 정리본 (`source/` 원본, `reference/` 시안, `backgrounds/` · `characters/` · `props/` · `ui/`) |
| `audio/` | 소리 원본 정리본 (`sfx/` · `bgm/` · `voice/`) |
| `docs/dev/` | 유니티 요청서 (날짜순 기록) |
| `docs/asset-map.md` · `docs/design-spec.md` | 그림 위치표 · 디자이너 전달용 크기표 |
| `docs/superpowers/specs/` | 큰 설계 (유니티 이식 등) |
| `tools/` | 그림 · 소리 정리 스크립트 (6절) |

## 3. 코드 지도 (`unity/Assets/Game/`)

- **Core** = UnityEngine 없는 순수 C#: 규칙 · 계산 · 저장 데이터. `unity-tests`가 이 폴더만 컴파일해서 테스트
- **View** = 화면 그리기 · 누르기 · 움직임 · 소리. 규칙은 Core에 두고 View는 그리기만
- **Editor** = 유니티 에디터 메뉴 · 가져오기 설정

| 파일 | 하는 일 |
|---|---|
| `Game.cs` | 시작점. 씬 없이 코드로 캔버스 · 무대 · 화면을 만들고 화면을 바꿈 (`StartDay` · `FinishDay` · `NextDay` · `ShowMain` · `Refresh` · `Persist` · 지역 이사 `MoveTo`) |
| **Core** | |
| `Config.cs` | 모든 수치 (기본값 + 시트 값으로 덮어씀). 메뉴 · 강화 · 손님 · 미션 · 옷 · 상점 정의 |
| `GameData.cs` · `SheetCsv.cs` | 시트 CSV 읽기 → 검사 → `Config`에 넣기 (오류가 하나라도 있으면 안 넣음) |
| `GameRes.cs` | 리소스 표 → `Resources` 경로 찾기 |
| `Day.cs` | 하루 영업 상태: 원형 틀 칸 · 고른 재료 · 틀 각도 · 재료비 · 난이도 · 광고 자동 뒤집기 |
| `DaySale.cs` | 팔기: 진열대 · 봉투 · 손님 · 주문 · 냄새 · 판매 값 · 팁 · 놓을 수 있는 곳 |
| `DayEnd.cs` | 하루 끝: 시계 · 마감 · 별 · 남은 진열대 붕어빵 → 노점 쟁반 |
| `Progress.cs` | 진행: 강화 사기 · 가격 단계 · 가게 레벨 · 지역 미션 세기 · 쟁반 판매 값 · 이사 조건 · 광고 보상 · 전면 광고 차례 · 옷 · 상점 · 약관 동의 · 로그인 기록 |
| `SaveData.cs` | 저장 데이터 모양 (지역마다 따로: 돈 · 강화 · 미션 · 쟁반 / 같이: 보석 · 옷 · 도감) |
| `Town.cs` | 메인 화면 주민: 지나가기 · 줄 서기 · 받아 가기 · 광장 산책 · 앉아 먹기 |
| `Tutorial.cs` | 첫 튜토리얼 단계표 (구멍 · 손가락 · 여우 말 · 목소리 키 · 넘어가는 조건) |
| `Names.cs` | 이름 · 돈 표시 (1원 반올림 + 쉼표. 10원 반올림은 판매 값 계산 쪽 `Config.PriceRound`) · 굽는 시간 · 강화 이름 |
| **View** | |
| `Ui.cs` · `Tween.cs` · `StripAnim.cs` · `Art.cs` | 화면 도구: 놓기(px 좌표) · 작은 움직임 · 한 줄 그림 넘기기 · 그림 · 글꼴 불러오기 |
| `MainScreen.cs` | 메인 화면: 위 바 · 빠른 버튼 · 노점 쟁반 · 다음 강화 바(`NextUpgradeBar`, 영수증도 씀) · 꾸미기 · 붕어빵 만들기 |
| `TownView.cs` | 메인 주민 그리기 + 쟁반 판매 |
| `BakeScreen.cs` · `MoldWheel.cs` | 굽기 화면: 위 바 · 재료 쟁반 / 원형 틀 |
| `SaleArea.cs` · `Drag.cs` | 손님 · 진열대 · 봉투 · 버리기 그리기 (팁 막대 포함) / 끌어다 놓기 |
| `BakeWeather.cs` | 굽기 화면 창밖 움직임 (덤불 · 가로등 · 눈 · 차양) |
| `Receipt.cs` · `ReceiptAnim.cs` | 영수증 (다음 강화 바 · [메인] · [다음 영업]) / 영수증 연출 시간표 |
| `Popups.cs` | 팝업 공통 + 강화 팝업 · 설정 · 일시정지 |
| `MissionPopup.cs` · `MapPopup.cs` · `DecoPopup.cs` · `ShopPopup.cs` · `BookPopup.cs` · `BoostPopup.cs` | 팝업 하나씩: 미션 · 지도 · 꾸미기 · 상점 · 도감 · 광고 보상 (모두 `partial class Popups`) |
| `UpgradeFx.cs` | 강화하기 연출 · 효과음 |
| `RegionLoading.cs` | 지역 이동 로딩 (걷는 여우) |
| `TutorialLayer.cs` | 튜토리얼 안내 층: 어둡게 + 구멍 · 손가락 · 여우 말풍선 · 목소리 |
| `FirstRun.cs` | 첫 실행: 로딩 → 약관 → 로그인 → 메인 |
| `Pay.cs` · `Auth.cs` | 광고 · 결제 · 로그인 자리. **지금은 가짜** (에디터 · 개발 빌드만 성공, 출시 빌드는 실패). 진짜 SDK는 이 함수들 안만 바꿈 |
| `Sound.cs` | 효과음 · 지역 배경음악 · 튜토리얼 목소리 |
| `Store.cs` | 저장 (PlayerPrefs에 JSON, 깨지면 처음부터) |
| `GameDataBoot.cs` | 게임 시작 때 `Resources/data/` CSV → `Config` · `GameRes` |
| **Editor** | |
| `SheetImport.cs` | 메뉴 **붕어빵 > 구글 시트 불러오기** → 검사 → `Resources/data/`에 저장 |
| `AudioImportRules.cs` | 배경음악 가져오기 설정 고정 (모노 · 스트리밍 · Vorbis). 효과음 · 목소리는 기본 설정 |

### 기능 → 파일

| 기능 | 규칙 (Core) | 화면 (View) |
|---|---|---|
| 굽기 · 틀 · 재료 · 뒤집기 | `Day` | `MoldWheel` · `BakeScreen` |
| 끌어다 놓기 · 봉투 · 진열대 | `DaySale` | `Drag` · `SaleArea` |
| 손님 · 주문 · 값 · 냄새 · 팁 · 평론가 | `DaySale` | `SaleArea` |
| 마감 · 별 · 영수증 · 다음 영업 | `DayEnd` | `Receipt` · `ReceiptAnim` · `Game.FinishDay` · `Game.NextDay` |
| 노점 쟁반 판매 (메인을 볼 때만) | `DayEnd` (쟁반으로) · `Progress.SellCase` · `Town.ServeFront` | `MainScreen.DrawCase` · `TownView` |
| 강화 · 다음 강화 바 | `Progress` | `MainScreen.NextUpgradeBar` · `Popups`(강화 팝업) · `UpgradeFx` |
| 지역 미션 · 가게 레벨 | `Progress.Count` | `MissionPopup` |
| 지역 · 지도 · 이사 · 평론가 합격 | `SaveData` · `Progress` | `MapPopup` · `RegionLoading` · `Game.MoveTo` |
| 메인 주민 · 광장 | `Town` | `TownView` |
| 튜토리얼 · 목소리 | `Tutorial` | `TutorialLayer` · `Sound.Voice` |
| 광고 보상 · 자동 뒤집기 | `Progress` · `Day` | `BoostPopup` · `Pay` |
| 전면 광고 · 배너 | `Progress.AdDue` | `Pay` · `Game.AdsTick` |
| 꾸미기 · 상점 · 도감 | `Progress` · `Config` | `DecoPopup` · `ShopPopup` · `BookPopup` |
| 첫 실행 · 약관 · 로그인 | `Progress` (`NeedTerms` · `Agree` · `SignIn`) | `FirstRun` · `Auth` |
| 설정 · 일시정지 | — | `Popups.Settings` · `Popups.Pause` |
| 효과음 · 배경음악 | `GameRes.Bgm` | `Sound` |
| 저장 | `SaveData` | `Store` |
| 수치 · 리소스 표 | `Config` · `GameData` · `GameRes` | `GameDataBoot` · `SheetImport` |

## 4. 수치 흐름 (구글 시트)

- 시트 2개: 수치 「붕어빵 가게 게임」(`1MDroj3qi831mkn90anE8ISr_J4k3rIF0tWSe6n320ss`) · 리소스 「붕어빵가게 리소스 관리」(`10OowuJ65u3dq3FtY9PCnfU23mbzjn6kvb2bCXCMX5bc`)
- 시트 탭 → `unity/Assets/Resources/data/numbers/*.csv` · `data/resources/*.csv` → 게임 시작 때 `GameDataBoot` → `GameData` 검사 → `Config`
- **지금 두 시트는 비공개라 에디터 '구글 시트 불러오기'는 실패한다.** 시트를 고치면 저장소의 CSV도 같은 내용으로 맞춘다 (Claude가 시트와 CSV를 같이 고침)
- 탭 안 칸은 `Sub:이름` 줄 → 바로 다음 줄이 머리줄 → 빈 줄에서 끝 (`SheetCsv`). 새 칸을 만들면 `Config`의 읽기와 기본값도 같이
- 수치를 바꾸면 테스트 `fixtures/`의 CSV도 같이 볼 것 (끼워 넣는 테스트가 있어서 그대로 두는 경우도 있음)

## 5. 작업 규칙

- **브랜치 → PR → main 병합.** 요청서 하나에 커밋 하나 이상. main에 바로 넣지 않음
- **테스트**: `cd unity-tests/CoreTests && dotnet test` (.NET 8 SDK, Core 규칙을 바꾸면 테스트도). 끝나면 요청서의 '확인' 항목을 에디터 Play로 보고 O/X로 보고
  - 작업 PC는 SDK가 사용자 폴더 `%USERPROFILE%\.dotnet`에만 있음 (`C:\Program Files\dotnet`은 SDK 없음 → 'SDK not found'). PowerShell에서 먼저 `$env:DOTNET_ROOT="$env:USERPROFILE\.dotnet"; $env:PATH="$env:DOTNET_ROOT;$env:PATH"`
- **그림**
  - 이미지에는 글자 · 숫자를 넣지 않음 (글자는 엔진 폰트로)
  - 파일 이름은 영어 소문자 + 밑줄 (`종류_대상_상태`)
  - **디자이너 그림(`art/characters/`의 여우 · 손님 · 주민)은 AI 그림 생성의 참고 · 학습에 쓰지 않음.** 화면에 쓰는 것은 괜찮음
  - 원본은 `art/` · `audio/`에, 게임이 쓰는 사본은 `unity/Assets/Resources/`에 (같은 이름). 새 파일의 `.meta`는 유니티가 만들게 두거나, 다른 meta를 복사하면 스프라이트 이름 · 크기 · guid를 그 파일에 맞게 고칠 것
- **화면**
  - 닫기 · 일시정지 버튼은 늘 오른쪽 위
  - 받는 보상은 버튼 밖에 (버튼 안 아이콘 + 숫자 = 내는 값)
  - 글씨 설명 대신 그림 · 움직임으로
  - 배치는 지금 화면을 지키고, 디자인은 최신 UI 부품으로
- **수치**: 코드에 숫자를 새로 박지 말고 `Config`(시트)로. 밸런스 값은 [제안]이 많음 → 나중에 바뀜

## 6. 도구 (`tools/`)

| 스크립트 | 하는 일 |
|---|---|
| `prep_audio.py` | 효과음 · 배경음악 · 목소리 정리 (앞뒤 무음 자르기 · 피크 맞춤, `--loop` · `--voice`) |
| `make_bgm_loop.py` | 배경음악 이음새 없는 반복 구간 → 게임 형식 |
| `make_bake_window.py` | 굽기 화면 창밖 풍경 + 덤불 · 가로등 · 차양 부품 |
| `make_baking_bg.py` · `make_phone_bg.py` | 배경을 폰 비율(1024 × 2216)로 |
| `compose_bungeoppang.py` | 붕어빵 275종을 몸통 + 도장으로 합성 |
| `slice_ui_sheet.py` · `retouch_sheet.py` · `make_anim.py` | AI 그림 시트 자르기 · 리터칭 시트 · 프레임 자르기 |
| `make_fox_bake.py` | 디자이너 여우 굽기 원본 → 투명 격자 시트 (6 × 5) + 미리보기 GIF |
| `gen_unity_ui.py` | 유니티 팝업용 9칸 늘이기 그림 |
| `sync_unity_assets.py` | (예전) 프로토타입이 쓰던 그림 · 소리를 유니티로 복사 |

## 7. 아직 가짜이거나 없는 것 (출시 전)

- 광고(AdMob) · 결제 · 로그인: `Pay.cs` · `Auth.cs` 안만 바꾸면 됨
- 저장은 폰 안에만 (계정 연동 · 서버 저장 없음)
- 설정 팝업의 '테스트용 +1,000' · '테스트용 다음 지역 열기'는 출시 빌드에서 숨겨야 함
- 약관 · 개인정보 주소 없음 (시트 `Sub:Legal`)
- 푸시 알림: 약관 화면의 동의만 저장 (`SaveData.push`), 실제 알림은 없음
- 배경음악: 시장 곡이 없어 골목 곡을 같이 씀 (리소스 표 `Sound`), 골목 곡도 임시 녹음 → 출시 전 다시 받음
- 역 앞 · 스키장 수치 없음 ('준비 중')
