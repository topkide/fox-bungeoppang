# 이미지 위치표 (asset map)

- 좌표 기준: 배치도 캔버스의 화면 크기 **390 × 844** (세로). 왼쪽 위가 (0, 0)
- 원본 이미지는 화면에 들어갈 크기의 3배 이상으로 보관 (예: 화면에서 56×56이면 원본 168×168 이상)
- 기준점: 캐릭터는 발 가운데, UI는 왼쪽 위
- 글자 칸: 엔진에서 폰트로 얹을 글자. 이미지에는 글자 없음

## 메인 화면 (`Hub`) — v4 정면 노점

배치도 캔버스의 `Hub.dc.html`과 같은 값이다.

### 배경·캐릭터
| 파일 | 위치 (x, y) | 크기 (w × h) | 비고 |
|---|---|---|---|
| `backgrounds/region01_alley/bg_region01_alley_phone.png` | 0, 0 | 390 × 844 | 원본 `bg_region01_alley.png`(1024×1536)을 폭에 맞추고 위 60px·아래를 눈 색(#EFE1F8)으로 채운 폰 비율판 |
| `characters/fox/frames/char_fox_idle_01~04.png` | 발 기준 195, 318 | 80 × 80 | 노점 카운터 뒤. 카운터 윗선(y 287) 아래는 가림 |
| (손님·알바) | 인도 y 327~422 | — | 캐릭터 시트 정리 후 추가 |

### 상단 바
| 파일 | 위치 (x, y) | 크기 | 글자 칸 |
|---|---|---|---|
| `ui/common/ui_topbar_bg.png` | 6, 6 | 378 × 52 | |
| `ui/common/ui_level_badge.png` | 12, 12 | 58 × 34 | 레벨 "Lv.3" |
| `ui/common/ui_progress_frame.png` | 76, 34 | 92 × 16 | 위에 지역 이름 "동네 골목" (76, 12) |
| `ui/common/ui_progress_fill.png` | 78, 35 | 진행도 × 88 × 14 | 폭을 진행도에 맞춰 늘림 |
| `ui/icons/icon_coin.png` + `ui/common/ui_counter_pill.png` | 176, 17 / 194, 16 | 26 × 26 / 76 × 28 | 돈 "12,400" |
| `ui/icons/icon_gem.png` + `ui/common/ui_counter_pill.png` | 276, 18 / 292, 16 | 24 × 22 / 48 × 28 | 보석 "25" |
| `ui/common/ui_btn_square_small.png` + `ui/icons/icon_settings.png` | 344, 10 | 40 × 40 (아이콘 26) | |

### 빠른 버튼 (바탕 `ui/common/ui_btn_square_normal.png` 58 × 58, 아이콘 34)
| 아이콘 | 위치 | 글자 칸 | 연결 |
|---|---|---|---|
| `icon_goal.png` + `ui/common/ui_dot_red.png`(16, 오른쪽 위) | 8, 70 | "2/3" | 목표 팝업 |
| `icon_book.png` | 8, 134 | "12/275" | 도감 |
| `icon_ad.png` | 8, 198 | "×2" | 광고 보상 팝업 |
| `icon_map.png` | 324, 70 | | 지도 |
| `icon_shop.png` | 324, 134 | | 상점 |

### 하단
| 파일 | 위치 | 크기 | 글자 칸 / 연결 |
|---|---|---|---|
| `ui/common/ui_panel_next_upgrade.png` | 8, 688 | 374 × 66 | 다음 강화 바 |
| `ui/common/ui_btn_square_small.png` + `ui/icons/icon_bungeoppang_cream.png` + `ui/icons/icon_arrow_up.png` | 14, 694 | 54 × 54 | 누르면 강화 팝업 |
| (글자) | 76, 702 | | 강화 이름 "슈크림 붕어빵" |
| `ui/common/ui_ribbon_red.png` | 196, 700 | 58 × 24 | "NEW" |
| `ui/common/ui_btn_green_normal.png` (눌림 `_pressed`, 돈 부족 `ui_btn_gray_disabled`) | 272, 696 | 104 × 50 | "강화하기" + 동전 "800" |
| `ui/common/ui_btn_square_small.png` + `ui/icons/icon_deco.png` | 8, 762 | 70 × 70 | "꾸미기" / 꾸미기 화면 |
| `ui/common/ui_btn_orange_normal.png` (눌림 `_pressed`) + `ui/icons/icon_mold.png` | 86, 762 | 296 × 72 | "붕어빵 만들기" / 굽기 화면 |

## 굽기 화면 (`Main`)
| 파일 | 위치 (x, y) | 크기 (w × h) | 기준점 | 글자 칸 | 비고 |
|---|---|---|---|---|---|
| (정리 후 채움) | | | | | |
