# 꾸미기 · 여우 옷 — 유니티 요청서

기획자 요청 (2026-12-14): "밸런스 수치는 나중에 잡고 우선 시스템부터 만들어 가자" → 먼저 할 시스템 = **꾸미기 · 여우 옷** [확정]

이미 정해진 것 (기획서 01 8.3) [확정]: 옷마다 붕어빵 판매 가격 +%, 보석이나 현금으로 삼, 지역을 옮겨도 옷 능력은 그대로

기획서: 프로젝트 문서 `기획서/05-꾸미기-여우옷-기획서.md`. 배치도(디자인 캔버스): 「꾸미기 · 여우 옷」 보드 (옛 「꾸미기」 보드는 이전안)

## 0. 시트

- Outfit 탭: 파란 앞치마 `PriceType` `-` → **`pack`** (상점 패키지). 나머지는 그대로. PriceType = `start` · `gem` · `cash` · `pack`
- BaseConfig `Sub:OutfitRule` (`outfitStack` FALSE · `outfitKeepOnMove` TRUE): 지금까지 읽기만 하던 값 → 게임이 씀. `UnusedSections`에서 `BaseConfig / OutfitRule` · `Outfit / ` 빼기

## 1. 시트 읽기 (`GameData.ReadOutfits`)

- 열 Key · Name · Bonus · PriceType · Price → `Config.Outfits` (줄 순서 그대로 = 꾸미기 칸 순서)
- 검사: PriceType이 네 값 중 하나, `gem` · `cash`는 Price가 0보다 큰 수, `start`가 정확히 하나, Bonus ≥ 0
- `outfitStack`이 TRUE면 경고만 (겹쳐 입기는 아직 없음)
- 리소스: 옷마다 `art/ui/deco/outfit_<Key>.png`가 있어야 함 (에디터 가져오기의 파일 검사에 추가)

## 2. 저장 (모든 지역이 같이, 보석처럼)

```
SaveData
  outfits : 가진 옷 Key 목록 (처음: start 옷 하나)
  outfit  : 입은 옷 Key (처음: start 옷)
```
- `Sanitize`: 목록이 없거나 비면 start 옷, 입은 옷이 가진 옷에 없거나 시트에 없으면 start 옷 (시트에서 사라진 Key는 목록에 남겨 둠 — 강화 Key와 같은 규칙)

## 3. 값에 붙이기

- `DaySale.Sell` 붕어빵 한 개 값: 지금 식 × **(1 + 입은 옷 Bonus)**, 그다음 10원 반올림 (반올림 앞에 곱하기 하나). 평론가 × criticPayMul은 그 뒤 그대로
- `Progress.OutfitBonus` (입은 옷 Bonus, 없으면 0) 하나만 두고 Sell에서 씀. 테스트: 털모자(+8%) 입으면 팥 100원 따끈 0 → 110원 (108 → 10원 반올림)

## 4. 사기 · 입기 (`Progress`)

- `Owns(key)`, `Wear(key)`: 가진 옷만. 입은 옷 바꾸고 저장
- `BuyOutfit(key)`: `gem`이고 안 가졌고 보석 ≥ Price일 때만 → 보석 − Price, 가진 옷에 추가, 바로 입음. 빠른 두 번 탭에도 한 번만 (Buy와 같은 방식)
- `cash` · `pack`은 여기서 안 삼 → 상점 (지금은 '준비 중' 토스트)

## 5. 화면

### 5.1 메인 [꾸미기] 버튼
- `MainScreen` 꾸미기 버튼(지금 '준비 중'): 아이콘 `ui/icons/icon_deco` → **입은 옷 아이콘** `ui/deco/outfit_<입은 옷>` (46 × 46 안에 비율 유지), 누르면 꾸미기 팝업
- 튜토리얼 중엔 막힘 (지도 버튼과 같게)

### 5.2 꾸미기 팝업 (`Popups.Deco()`, 미션 팝업과 같은 패널 · 리본 · 닫기)
- 패널 342 × 620, 빨간 리본 '꾸미기', 닫기 `ui/common/ui_btn_close` 오른쪽 위
- 팝업 위(패널 밖) 왼쪽에 보석 칸: `ui_counter_pill` + `icon_gem` + 보석 수 (지도 팝업 보석 칸과 같게)
- **미리보기** (패널 안 위, 높이 200): 안쪽 칸 `ui_note_card` 위에
  - 왼쪽: 여우 대기 그림 (메인 여우와 같은 디자이너 숨쉬기, 150 × 150)
  - 오른쪽: 받침대 `ui/deco/deco_stand` (120 폭) 위에 고른 옷 아이콘 96 (살짝 둥실 2초)
  - 아래 줄: '붕어빵 값' + 빨간 갈색(#c8381f) '+8%' (고른 옷의 Bonus, 0이면 '+0%')
- **옷 칸 3 × 2** (칸 96 × 96, 가로 간격 10, 줄 간격 26): `ui/deco/ui_item_tile` (고른 칸은 `ui_item_tile_on`), 칸 안 위에 옷 아이콘(긴 쪽 52), 칸 안 아래 '+8%' (빨간 갈색 15pt). 칸 바로 아래 줄(높이 17)에:
  - 입는 중: 오른쪽 위 `ui/map/icon_check` 24
  - 가진 옷: 없음
  - `gem` 안 가짐: `icon_gem` 16 + Price (진갈색 14pt)
  - `cash` · `pack`: `ui/icons/icon_shop` 18
- 처음 열면 입은 옷이 골라져 있음. 칸을 누르면 고름 (`sfx_tap`), 미리보기 옷이 톡 바뀜
- **큰 버튼** (패널 아래, 폭 Inner × 56):

| 고른 옷 | 버튼 |
|---|---|
| 입는 중 | 회색 `ui_btn_gray_disabled` + 체크 + '입는 중' |
| 가진 옷 | 초록 [입기] |
| `gem`, 보석 충분 | 초록 [`icon_gem` 30 사기] |
| `gem`, 보석 모자람 | 회색 + `icon_lock` + `icon_gem` 80. 버튼 위에 쪽지 줄 '보석은 처음 가는 지역으로 이사하면 받아요' |
| `cash` · `pack` | 주황 [`icon_shop` 상점에서] → 지금은 '준비 중' 토스트 (상점을 만들면 그 상품으로) |

### 5.3 사기 · 입기 연출
- 사기: 보석 칸 숫자가 세면서 줄고 '-30'이 떠오름 (`sfx_upgrade`) → 이어서 입기 연출
- 입기: 받침대의 옷 아이콘이 여우 쪽으로 톡 날아가 반짝이(`fx_sparkle`) + `sfx_done`, '+%' 숫자 1.25배 톡, 칸의 체크가 새 칸으로. 메인 꾸미기 버튼 아이콘도 바뀜

## 6. 여우 그림

- 여우가 옷을 입은 그림은 **디자이너가 그림** (AI 그림 X). 그림이 오기 전엔 메인 · 굽기 · 로딩 여우는 그대로
- 나중에 `characters/fox/<옷 Key>/…` 같은 이름으로 오면 입은 옷에 따라 바꿔 끼우게 (지금은 할 것 없음)

## 7. 그림 (이번 PR)

ChatGPT(같은 대화, 지도 · 미션 부품과 같은 그림체, Work 모드) 시안. 디자이너가 같은 이름으로 다시 그림

| 파일 | 크기 | 쓰는 곳 |
|---|---|---|
| `art/ui/deco/outfit_scarf.png` · `outfit_apron` · `outfit_knithat` · `outfit_santahat` · `outfit_snowman` · `outfit_bungeomask` | 366~418 × 300~392 (긴 쪽 기준 칸 안에 비율 유지) | 옷 아이콘 (칸 · 미리보기 · 메인 꾸미기 버튼) |
| `art/ui/deco/deco_stand.png` | 428 × 236 | 미리보기 받침대 |
| `art/ui/deco/ui_item_tile.png` · `ui_item_tile_on.png` | 408 × 408 (둘이 겉 크기 같음) | 옷 칸 보통 · 고름 (정사각 그대로 96 × 96) |

- 유니티 복사본은 `unity/Assets/Resources/art/ui/deco/` (meta 포함), 원본 시트 `art/source/src_deco_parts_v1.png`

## 8. 확인

- 새 저장: 꾸미기 버튼 = 목도리, 팝업에 목도리 '입는 중', 털모자 칸 보석 30
- 골목 → 시장 이사(보석 30) → 털모자 사기 → 보석 0, 바로 입음, 메인 버튼 아이콘 털모자, 팥 붕어빵 값 +8%
- 산타 모자: 보석 모자람 버튼 + 쪽지, 눌러도 아무 일 없음
- 앞치마 · 붕어빵 탈: [상점에서] → '준비 중'
- 지역을 옮겨도 입은 옷 · 가진 옷 그대로, 옛 저장은 목도리로 시작
