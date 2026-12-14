# 지역 미션 · 초반 밸런스 — 유니티 요청서

기획자 요청 (2026-12-14): "각 스테이지에 따라 붕어빵이 열리는 구간을 잘 조절해야 할 것 같아. 초반 골목이 너무 어려운 기분. 재료랑 반죽이 반 이상 풀리다 보니까. 밸런스 다시 조정하고 초반 구간은 다음 구간까지 쉽게 갈 수 있게. 이제 미션도 이어서" → 미션 방식은 **지역 미션** [확정] (지역마다 정해진 과제 목록을 차례로 깨면 가게 레벨이 오르고 다음 지역 조건에 들어감, 강아지의 크레페 가게식)

기획서: 프로젝트 문서 `기획서/04-지역-미션-기획서.md` (규칙 · 미션 목록 · 화면), `기획서/03-지도-지역-이동-기획서.md` v0.5 (조건 · 시장 표). 배치도(디자인 캔버스): 「지역 미션」 보드

## 0. 먼저: 시트 다시 가져오기 (지금 코드로는 불러오기 오류가 남)

시트를 먼저 바꿔 둠 → 아래 1번 코드를 고치기 전에는 가져오기가 오류로 멈추고 게임은 기본값으로 돔

| 탭 | 바뀐 것 |
|---|---|
| **Mission (새 탭)** | `Sub:Alley` 8줄 · `Sub:Market` 10줄. 열 MissionId · Key · Name · Type · Target · Count · Reward · Lv · 비고. 맨 아래 `Sub:Type`은 설명용(읽지 않음) |
| Upgrade | **Lv 열 추가** (Cost 다음). 골목 17 → 13줄(U01~U13), 시장 24 → 21줄(U14~U34). 빠진 Key: `slot8` · `rack6` · `u_chocobana` · `u_berry` · `p_chocobana1`, 시장 피자 · 말차 · 딸기 크림치즈 · 초코헤이즐넛 · `mk_p_custard2` 등 |
| Menu | `Sub:Alley` 4가지(팥 · 슈크림 · 팥·슈크림 · 옥수수 팥), `Sub:Market` 7가지(+ 찹쌀떡 · 초코 바나나 · 팥·찹쌀떡) |
| BaseConfig | 골목 `moldMaxSlots` 8 → 7, `orderWeight` 55 · 30 · 12 · 3, `twoKindsChance` 0.25, `nextRegionGoal` 1500 / 시장 `nextRegionGoal` 5000. 지역 칸의 **`nextRegionStars` 줄 → `criticKinds`** (골목 2 · 시장 3), `Sub:Critic`에서 `criticKinds` 빠짐 |
| Ingredient | 비고만 |

- `GameData.NumberTabs`에 `"Mission"` 추가, 테스트 `fixtures/numbers`에 Mission CSV
- 빠진 강화 Key 경고(지난번에 있던 Key가 사라짐)는 이번엔 맞는 경고. 이미 산 저장은 그대로 둠(아래 5)

## 1. 시트 읽기 (`GameData`)

- 지역 칸: `nextRegionStars` 읽기 삭제, **`criticKinds` 읽기를 `Sub:Critic` → 지역 칸으로** (0보다 커야 함)
- Upgrade: `Lv` 열 → `UpgradeDef.Lv` (빈 칸 = 1, 1보다 작으면 오류)
- **Mission** (`Sec(tabs, "Mission", Region)`, 열 Key · Type · Target · Count · Reward · Lv) → `Config.Missions` (줄 순서 그대로)
  - Type은 `sell · rack · hot · bag · mix · star3 · profit` 중 하나, 아니면 오류
  - `sell`은 Target이 이 지역 Menu Key여야 함, 나머지는 `-`
  - Count > 0, Reward ≥ 0
  - Lv는 사람이 보는 값: 'n번째 줄 + 1'과 다르면 경고만
  - Mission 탭에 지역 칸이 없으면 미션 0개 (다음 지역 조건의 미션 줄은 바로 채워짐)

## 2. 저장

```
RegionSave
  … (그대로)
  mission   : 받은 미션 수 (= 지금 미션 번호, 0부터)
  missionN  : 지금 미션 진행 수
```
- 지역마다 따로 (돈처럼). 옛 저장은 0 · 0
- `stars`는 남겨 둠 (영수증 · 지난 지역 표시엔 안 씀)

## 3. 미션 세기 (`Day` · `DayEnd`)

지금 미션(`Config.Missions[mission]`) 하나만 셈. `missionN`은 Count에서 멈춤

| Type | 언제 +1 |
|---|---|
| sell | 손님이 받은 붕어빵 중 Target 맛 하나마다 (봉투 안 것도) |
| rack | 손님이 받은 붕어빵 중 **진열 줄에 한 번이라도 올랐던 것** 하나마다 → `Item.Racked` 표시 (진열 줄에 놓을 때 켬, 봉투로 옮겨도 유지) |
| hot | 손님이 받은 붕어빵 중 `Warmth ≥ warmSteamAt`(김이 나는 것) 하나마다 |
| bag | 봉투째 건넸고 주문 개수 2개 이상인 손님 한 명마다 |
| mix | 두 가지 맛 주문(`Order.Count == 2`)을 다 건넨 손님 한 명마다 |
| star3 | 영업을 마칠 때(`Finish`) 그날 별 3개면 +1 |
| profit | 영업을 마칠 때 그날 순이익 ≥ Count면 Count로 (한 번에 끝) |

- 평론가 손님도 셈. 튜토리얼 날 판 붕어빵도 셈 (골목 첫 미션 '팥 8개'에 4개가 들어감)
- 세기는 순수 C# (`Progress` 또는 새 `Missions` 정적 클래스), 테스트 추가

## 4. 받기 · 가게 레벨

- `Progress.Level` = **1 + mission** (지금은 산 강화 수 + 1 → 바꿈). 메인 왼쪽 위 'Lv.n' 배지도 이 값
- `MissionReady` = 지금 미션이 있고 `missionN ≥ Count`
- `Claim()`: 이 지역 돈 + Reward, `mission + 1`, `missionN = 0`. 빠른 두 번 탭에도 한 번만
- **강화 잠금**: `CanBuy`에 `Level ≥ u.Lv` 추가. `Prereq`는 그대로

## 5. 화면

### 5.1 메인 [목표] 빠른 버튼 → [미션]
- `Quick(root, "goal", …, "0/3", true)` → 아이콘 `ui/mission/icon_mission`, 글자 '받은 수/전체'(예 2/8), 받을 미션이 있으면 빨간 점(`ui_dot_red`) + 1.6초마다 톡. 누르면 미션 팝업
- 미션을 다 받은 지역이면 체크 아이콘 작게 + '8/8', 빨간 점 없음

### 5.2 미션 팝업 (`Popups.Open("mission")`)
- 패널 342 × 560, 빨간 리본 제목 '미션', 닫기 오른쪽 위 (`ui/common/ui_btn_close`)
- 위: 레벨 배지(`ui_level_badge` + 'Lv.4') + 막대(받은 수 / 전체)
- 가운데 **지금 미션 카드** (`ui_row_card`, 높이 132): 왼쪽 미션 아이콘 72(아래 표), 미션 이름(시트 Name, 18pt), 막대 + '3/8'. 아래 보상 줄 — 동전(`icon_coin`) + 초록 '+200' (버튼 밖, 보상은 버튼 안에 넣지 않음)
- 다 채우면 막대 초록 + 카드 오른쪽에 초록 [받기] 버튼 (체크 + '받기', 숫자 없음), 카드가 살짝 두근
- 그 아래 다음 미션 2개는 흐린 작은 줄(아이콘 · 이름만), 그 뒤는 안 보임
- 모두 받았으면 카드 자리에 체크 + 쪽지(`ui_note_card`) '이 지역 미션을 다 했어요'

| 미션 아이콘 | Type |
|---|---|
| 그 맛 붕어빵 그림 (몸통 + 도장, 진열대와 같은 그림) | sell |
| `ui/mission/icon_rack` | rack |
| `ui/mission/icon_hot` | hot |
| `ui/baking/ui_bag_closed` | bag |
| `ui/mission/icon_mix` | mix |
| `ui/map/icon_star` | star3 |
| `ui/mission/icon_coins` | profit |

### 5.3 받기 연출
- [받기] 누름 → 동전 3개가 위 돈 칸으로 날아가며 돈 숫자가 세며 늘어남 (`sfx_coin`) → 레벨 배지가 1.25배로 톡 + 숫자 +1 (`sfx_upgrade`) → 다음 미션 카드가 오른쪽에서 밀려 들어옴
- 이번 레벨로 새로 열린 강화가 있으면 메인 다음 강화 바가 한 번 반짝

### 5.4 강화 팝업 · 다음 강화 바
- 레벨이 모자란 줄: 아이콘 · 이름은 그대로, 구매 버튼 자리에 회색 버튼 + 자물쇠(`icon_lock`) + 'Lv4'
- 다음 강화 바: 다음 강화가 잠겼으면 [강화하기] 대신 회색 자물쇠 + 'Lv4', 누르면 미션 팝업

### 5.5 지도 다음 지역 조건
- '명성 별' 줄 → '지역 미션' 줄: 아이콘 `ui/mission/icon_mission`, 막대 = 받은 수 / 전체, 숫자 '2/8'
- `Progress`: `StarsOk` → `MissionsOk` (= mission ≥ Missions.Length). `CriticDue` · `CanMove`도 바꿈
- 지난 지역 탭 줄 카드의 별 → 'Lv.n'

### 5.6 굽기 화면
- **재료 쟁반: 이 지역 붕어빵에 들어가는 반죽 · 부재료만** (`Config.MenuIds`의 Batter · Fill). 다른 지역 재료는 잠긴 통으로도 안 보임 → 골목은 반죽 2 · 부재료 2. 반죽 줄 · 부재료 줄 첫 칸은 지금처럼 같은 세로선, 왼쪽부터
- 부재료가 5개 이하면 밀기 · 오른쪽 흐림 없음
- 영업 중 미션을 다 채우면 위쪽 가운데에 미션 아이콘 + 초록 체크가 톡 떴다가 1초 뒤 사라짐 (글자 없음, `sfx_done`)

## 6. 그림 (이번 PR)

ChatGPT(같은 대화, 지도 부품과 같은 그림체) 시안. 디자이너가 같은 이름으로 다시 그림

| 파일 | 크기 | 쓰는 곳 |
|---|---|---|
| `art/ui/mission/icon_mission.png` | 372 × 386 | 메인 [미션] 버튼, 지도 조건 줄, 굽기 화면 완료 알림 |
| `art/ui/mission/icon_rack.png` | 440 × 200 | rack 미션 |
| `art/ui/mission/icon_mix.png` | 408 × 362 | mix 미션 |
| `art/ui/mission/icon_hot.png` | 374 × 404 | hot 미션 |
| `art/ui/mission/icon_coins.png` | 352 × 388 | profit 미션 |
| `art/ui/common/ui_btn_close.png` | 352 × 352 | 미션 팝업 닫기 (지도 · 강화 팝업 닫기도 이걸로 바꿔도 됨) |

- 유니티 복사본은 `unity/Assets/Resources/art/ui/...` 같은 경로 (가져오기 설정은 `art/ui/map` 아이콘과 같게)
- 원본 시트 `art/source/src_mission_icons_v1.png` (1536 × 1024, 512 칸 3 × 2)
- 표시 크기 기준: 아이콘은 긴 쪽 72(미션 카드) · 34(빠른 버튼) · 24(조건 줄), 닫기 버튼 44 × 44
- 같이 고침: 12-14 지도 부품 meta 17개가 회색 버튼 meta를 복사해 만들어져 sprite 이름 · 칸(159 × 94)이 틀려 있었음 → 각 그림 이름 · 전체 크기로 (guid는 그대로, 게임은 `Texture2D`로 읽어서 화면은 안 바뀜, 가져오기 경고만 없어짐)

## 7. 확인

- 새 저장으로 골목: 튜토리얼 → 첫 미션 4/8 → 다음 날 팥 4개 더 → 빨간 점 → 받기 → Lv2, 슈크림 강화가 열림
- Lv가 모자란 강화는 돈이 있어도 못 삼 (강화 팝업 · 다음 강화 바 둘 다)
- 골목 쟁반에 그릇 2 · 통 2만
- 미션 8개 + 돈 1,500 + 붕어빵 4가지 → 평론가(2가지 주문) → 이사
- 옛 저장(골목에서 강화를 많이 산 저장): 산 강화는 그대로, 미션은 1번부터
- 골목을 끝내는 데 며칠 걸리는지 적어 주기 (기획서 어림 8~12일)
