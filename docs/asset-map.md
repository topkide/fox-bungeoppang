# 이미지 위치표 (asset map)

- 좌표 기준: 배치도 캔버스의 화면 크기 **390 × 844** (세로). 왼쪽 위가 (0, 0)
- 원본 이미지는 화면에 들어갈 크기의 3배 이상으로 보관 (예: 화면에서 56×56이면 원본 168×168 이상)
- 기준점: 캐릭터는 발 가운데, UI는 왼쪽 위
- 글자 칸: 엔진에서 폰트로 얹을 글자. 이미지에는 글자 없음
- UI 부품 v2 (2026-12-13): 상단 바 · 숫자 칸 · 진행 바 · 다음 강화 패널 · 초록/주황/회색 버튼은 모서리만 둥근 박스라 **9칸 늘이기**로 그린다. 자르기 값은 `docs/dev/2026-12-13-ui-parts-v2.md`

## 메인 화면 (`Hub`) — v4 정면 노점

배치도 캔버스의 `Hub.dc.html`과 같은 값이다. 지역마다 배경만 바뀌고 노점·카운터·인도 위치는 같아서, 아래 좌표는 네 지역 모두 공용이다 (배치도의 '지역별 메인 화면' 보드).

### 배경·캐릭터
| 파일 | 위치 (x, y) | 크기 (w × h) | 비고 |
|---|---|---|---|
| `backgrounds/region01_alley/bg_region01_alley_phone.png` | 0, 0 | 390 × 844 | 원본 `bg_region01_alley.png`(1024×1536)을 폭에 맞추고 위 60px·아래를 눈 색(#EFE1F8)으로 채운 폰 비율판 |
| `backgrounds/region02_market/bg_region02_market_phone.png` | 0, 0 | 390 × 844 | 시장. 원본을 같은 자리(위 60px)에 두고 위·아래는 가장자리를 거울처럼 이어 붙임 (`tools/make_phone_bg.py`) |
| `backgrounds/region03_station/bg_region03_station_phone.png` | 0, 0 | 390 × 844 | 역 앞. 만드는 법 같음 |
| `backgrounds/region04_ski/bg_region04_ski_phone.png` | 0, 0 | 390 × 844 | 스키장. 만드는 법 같음 |
| `characters/fox/frames/char_fox_idle_strip.png` (원본 `idle_designer/fox_idle_0001~0024.png`, 512 × 512) | 발 기준 195, 304 (2026-12-20 굽기 손동작이 보이게 14 뒤로) | 80 × 80 | 노점 카운터 뒤. 카운터 윗선(y 283) 아래는 가림. **디자이너 숨쉬기**: 24장(24fps, 1초 반복) 중 서로 다른 자세 4개(기본 · 들이쉼 · 반 감음 · 감음)만 240 × 240으로 줄여 한 줄로 이음, 순서는 `index.html`의 `foxidle` |
| `characters/residents/char_res_{bear,cat,rabbit}_{walk1,walk2,stand,eat}.png` | 발 기준. 줄: 맨 앞 200, 396 → 오른쪽으로 54씩 (처음 3명, 최대 4) · 지나가는 길 y 366 · 냄새 맡는 곳 x 110~170 · 광장 x 40~350, y 480~650 | 높이 70 × 폭 곰 60 · 고양이 57 · 토끼 49, 배율 = 0.85 + (발 y − 366) × 0.0011 (멀수록 작게) | **메인 화면 주민**. 모두 오른쪽 보기, 왼쪽은 뒤집기. 걷기 2장을 0.18초마다 바꿈(걷기 2에서 2 위로). 먹기 = 붕어빵 들고 웃음 + 손 위 김(`ui/baking/fx_steam`). 겹침 순서 = 발 y. 원본 시트 `art/reference/ref_residents_sheet.png` |
| `ui/common/ui_heart.png` (머리 위) / 붕어빵 말풍선 | 주민 머리 위 26 / 34 × 28 | 26 × 26 | 하트 = 냄새 맡음·탭·받고 기뻐함(1.4초 떠오르며 사라짐), 붕어빵 말풍선 = 줄 맨 앞 주문 중(크림색 둥근 칸 + 팥 붕어빵 26) |
| `characters/fox/frames/char_fox_bake_sheet.png` (원본 `bake_designer/fox_bake_0001~0100.png`, 600 × 512 흰 바탕) | 여우와 같은 자리, 오른쪽으로 27 × 80/512 · 위로 2 × 80/512 옮김 | 93.75 × 80 (원본 비율) | **디자이너 굽기**: 100장(24fps) 중 서로 다른 자세 28개 가운데 앞 25개(끝의 웃기 빼고)를 투명 바탕 300 × 256 칸 6 × 5 (1800 × 1280)로 (`tools/make_fox_bake.py`). 붓기 → 뒤집기 → 김 → 꺼내기 → 건네기, 3.21초 한 번. 끝나는 순간 맨 앞 주민이 받아 감. 시간표 `MainScreen.BakeHold`. AI 이미지 생성의 기준으로 쓰지 않음 |
| `characters/fox/frames/char_fox_walk_strip.png` (원본 `walk_designer/fox_walk_0001~0026.png`, 512 × 512) | 지역 이동 로딩 105, 604 | 180 × 180 | **디자이너 걷기**(오른쪽 보고 제자리 걸음): 26장(24fps) 중 서로 다른 자세 8개를 448 × 448 한 줄(3584 × 448, 유니티 최대 크기 4096)로. 칸 길이 4 · 3 · 3 · 3 · 4 · 3 · 3 · 3 (1.08초 반복). AI 이미지 생성의 기준으로 쓰지 않음 |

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
| (글자) | 76, 712 | 너비 186 | 강화 이름 + 값 "슈크림 붕어빵 NEW" (값만 #c8381f, 리본 안 씀: `docs/dev/2026-12-13-upgrade-label.md`) |
| `ui/common/ui_btn_green_normal.png` (눌림 `_pressed`, 돈 부족 `ui_btn_gray_disabled`) | 272, 696 | 104 × 50 | "강화하기" + 동전 "800" |
| `ui/common/ui_btn_square_small.png` + `ui/icons/icon_deco.png` | 8, 762 | 70 × 70 | "꾸미기" / 꾸미기 화면 |
| `ui/common/ui_btn_orange_normal.png` (눌림 `_pressed`) + `ui/icons/icon_mold.png` | 86, 762 | 296 × 72 | "붕어빵 만들기" / 굽기 화면 |

## 굽기 화면 (`Main`)

배치도 캔버스의 `Main.dc.html`과 같은 값이다. 배치(위→아래): 상단 바 0~56 · 손님 창 61~266 · 진열대 266~330 · 작업대 330~756 · 하단 바 756~844

### 배경
| 파일 | 위치 (x, y) | 크기 | 비고 |
|---|---|---|---|
| `backgrounds/baking/bg_baking_phone.png` | 0, 0 | 390 × 844 | 원본 `bg_baking.png`(1024×1536)에서 창 안 풍경만 1.6배 키우고(양옆 잘림) 작업대 아래를 이어 붙인 폰 비율판 (`tools/make_baking_bg.py`). 천막 0~61 · 카운터 윗선 266 · 진열 칸 6개 y 288~317 |

### ① 상단 바
| 파일 | 위치 | 크기 | 글자 칸 / 연결 |
|---|---|---|---|
| `ui/common/ui_topbar_bg.png` | 6, 6 | 378 × 52 | |
| `ui/icons/icon_coin.png` + `ui/common/ui_counter_pill.png` | 14, 19 / 36, 18 | 26 × 26 / 90 × 28 | 번 돈 "12,400" |
| `ui/common/ui_progress_frame.png` / `_fill` | 136, 24 / 138, 25 | 168 × 18 / 진행도 × 164 × 16 | 오늘 목표 진행 |
| `ui/baking/ui_star_full.png` / `ui_star_empty.png` | 180, 22 · 236, 22 · 290, 22 | 22 × 22 | 진행 바 위 별 3개 |
| `ui/baking/ui_btn_pause.png` | 338, 8 | 44 × 44 | 일시정지 팝업 |

### ② 손님 (손님 1명 기준, 가운데 x = 70 · 195 · 320)
| 파일 | 위치 | 크기 | 비고 |
|---|---|---|---|
| `ui/common/ui_bubble.png` (9-slice, 가장자리 60 px) | x−36, 아래 끝 164 | 84 × 70 (주문 1종) / 84 × 96 (2종) | 주문 말풍선 = 레시피. 1개 주문은 붕어빵 58 그대로, 여러 개면 줄마다 붕어빵 40 + "×개수"(엔진 글자 17pt) |
| `props/bungeoppang/combos/prop_bung_{반죽}_{부재료}[_{부재료}].png` | x−21, 107 | 58 × 41 | 말풍선 안 주문 = 완성 붕어빵 그림 (엔진은 몸통 + 도장 합성) |
| `characters/customers/char_cust_{rabbit,bear,cat}_{normal,happy,angry}.png` | x−48, 161 | 96 × 111 | 아래 끝이 카운터 윗선 +6 (272). 9장 모두 같은 크기·같은 기준선 |

### ③ 진열대
| 파일 | 위치 | 크기 | 비고 |
|---|---|---|---|
| `props/bungeoppang/combos/prop_bung_*.png` | 줄 가운데 x 40.5 · 103 · 165 · 226 · 288 · 349. 맨 앞 위 283.5, 뒤로 한 개마다 위로 8 · 오른쪽 2 · 크기 −6% | 44 × 35 (맨 앞, 도장 포함) | **줄 = 같은 붕어빵 한 종류**. 처음 놓은 붕어빵이 그 줄 종류가 되고 뒤로 일렬. 맨 앞(먼저 놓은 것)부터 봉투에 들어감 |
| `ui/baking/fx_steam.png` | 맨 앞 붕어빵 가운데 +4, 275 | 12 × 21 | 맨 앞 붕어빵이 따끈하면 |
| 줄 칸 수 점 (엔진 그림) | 줄 가운데, 320 | 지름 5, 간격 3 | 한 줄 최대 개수만큼 점, 채운 만큼 노란 점. 최대 개수 = 진열대 강화 (처음 3, 강화마다 +1) |

### ④ 재료 쟁반 (늘 펼침, 부재료 줄은 옆으로 밀기) — 2026-12-13 서랍에서 바뀜
배치도 `BakeTray.dc.html` 기준 (그림: `art/reference/layout_bake_tray.png`, 유니티 요청서 `docs/dev/2026-12-13-bake-tray.md`). 프로토타입 `index.html`은 이전 서랍 그대로
| 파일 | 위치 | 크기 | 비고 |
|---|---|---|---|
| `ui/common/ui_panel_next_upgrade.png` (쟁반 바탕) | 6, 326 | 378 × 122 | 9-slice (59 · 71 · 59 · 59), 화면 테두리 22 · 22 · 26(아래) · 22. 하단 바와 같은 패널 |
| `ui/baking/ui_bowl_{flour,corn,choco,strawberry,matcha,locked}.png` | 32 + 60 × i, 332 | 56 × 48 | 윗줄 5개 고정. 고른 반죽은 노란 빛 |
| 부재료 줄 (보이는 창) | 28, 382 | 334 × 56 | 가로로만 밀림, 안쪽 여백 왼 4 · 오른 48, 오른쪽 48은 흐려짐 |
| `ui/baking/ui_tub_{…,locked}.png` | 32 + 60 × i − 민 거리, 386 | 56 × 48 | 연 것 먼저. 한 번에 5개 + 6번째 반쯤. 놓으면 통 왼쪽 끝이 x 32에 맞게 멈춤 |

### ⑤ 원형 틀 (가운데 195, 596 · 원판 지름 290 = 아래 230 기준 값 × 1.261)
아래 표는 원판 230 기준 위치·크기. 화면에는 틀 전체를 가운데 기준으로 ×1.261 해서 놓는다 (2026-12-13 재료 쟁반이 들어오며 330 → 290, 가운데 548 → 596)
| 파일 | 위치 | 크기 | 비고 |
|---|---|---|---|
| `props/mold/prop_mold_disc.png` | 80, 420 | 230 × 230 | |
| `props/mold/prop_mold_slot_{empty,closed,burnt,locked}.png`, `prop_mold_slot_batter_{반죽}.png`, `prop_mold_slot_done_{반죽}.png` | 각도 −90° + i × 36°, 반지름 75.9 | 56 × 39 | 10칸 기준. 칸 머리가 바깥을 보게 그 각도로 회전 |
| `props/bungeoppang/prop_bung_stamp_{부재료}.png` | 칸 가운데 (회전 없이 똑바로) | 14 × 14 (2개면 13 × 13, 간격 2) | 칸에 넣은 부재료. 닫힌 칸에도 표시 |
| `props/mold/prop_mold_divider.png` | 칸 사이 각도, 반지름 66.7 | 6 × 59 | |
| `props/mold/prop_mold_handle.png` / `_glow` | 칸 각도, 반지름 117 | 12 × 21 | 열린 칸만. 뒤집을 때 빛남 |
| `props/mold/prop_mold_gauge_ring.png` | 칸 각도, 반지름 42.5 | 18 × 18 | 닫힌 칸만. 굽는 시간 표시, 채움은 엔진 |
| `props/mold/prop_mold_hub.png` | 172, 512 | 46 × 46 | |
| `props/mold/prop_mold_front_arc.png` | 50, 668 (화면 기준) | 290 × 92 (화면 기준) | 손 닿는 자리 (맨 아래 칸 3개) |

### ⑦ 하단 바
| 파일 | 위치 | 크기 | 글자 칸 |
|---|---|---|---|
| `ui/common/ui_panel_next_upgrade.png` | 6, 760 | 378 × 80 | 9-slice |
| `ui/baking/ui_btn_trash.png` | 14, 768 | 64 × 64 | 버리기 |
| `ui/baking/ui_btn_glove.png` | 312, 768 (하단 바 오른쪽 끝, 오른손 엄지 자리) | 64 × 64 | 장갑 (고르면 노란 빛, 뒤집거나 꺼낼 칸이 있으면 두근) |
| `ui/baking/ui_hand_slot.png` (9-slice) + `ui/baking/ui_bag_open.png` (뒤판) + `ui/baking/ui_bag_open_front.png` (앞판) | 봉투 자리 3개: x 84 · 160 · 236, 바닥 767 (버튼은 위로 36 더 커서 쌓인 붕어빵까지 잡힘) / 봉투 = 자리 x + 2, 763 | 70 × 66 (버튼 70 × 102) / 66 × 64 | **포장 봉투 3개** (손에 든 것 칸은 없앰: 붕어빵은 끌어다 놓음). 봉투 앞 쪽지(엔진이 그림): 크림색 둥근 네모 46 × (15 × 줄 + 3), 줄마다 작은 붕어빵(몸통 22 + 도장을 9로 크게) + "×개수", 3종류가 넘으면 2줄 + "+n". 뒤판 → 넣은 붕어빵(38, 아래부터 엇갈려 쌓임, 최대 6개) → 앞판 순서로 겹침. 넣으면 입구 위까지 날아와 쏙 떨어지고 봉투가 꾹 눌렸다 펴짐. 따끈한 게 있으면 맨 위에 김. 맨 위 붕어빵을 잡으면 그것만, 봉투를 잡으면 봉투째 끌림 |
| `ui/baking/ui_bag_closed.png` | 봉투째 끌 때 손가락을 따라다님 (들 때 입구를 꾹 접는 연출) | 66 × 62 | 손님에게 놓으면 말풍선 쪽으로 작아지며 사라짐 |
| 끄는 붕어빵 (조합 그림) | 손가락보다 26 위, 그림자 | 56 × 39 | 끄는 동안 놓을 수 있는 곳(손님 · 진열 줄 · 봉투 · 버리기)이 빛나고, 손가락 아래 놓을 곳은 7% 커짐. 놓을 곳이 아니면 집은 자리로 돌아감 |

## 하루 정산 영수증 (`Receipt`, 화면 위 어둡게 + 가운데 정렬)
| 파일 | 위치 | 크기 | 글자 칸 |
|---|---|---|---|
| `ui/baking/ui_star_full.png` / `ui_star_empty.png` ×3 | 영수증 위 가운데, 간격 12 | 52 × 52 | |
| `ui/result/ui_receipt_paper.png` | 가운데, 가로 45 ~ 345 | 300 × 내용 높이 | 9-slice, 안쪽 여백 좌우 21 |
| `ui/result/ui_receipt_logo.png` | 영수증 위쪽 가운데 | 58 × 59 | 아래에 가게 이름 20pt (지역 · 날짜 줄은 12-13에 뺌) |
| 판 붕어빵 줄 (붕어빵 그림 조합) | 줄 높이 34 | 40 × 31 | 이름 16pt · ×개수 · 금액 |
| `ui/result/ui_receipt_stamp.png` | 영수증 오른쪽 아래 (오른쪽 4, 아래 −6), −14° | 80 × 78 | 멘트는 12-13에 뺌 (도장 자리만 남김) |
| `ui/common/ui_btn_orange_normal.png` | 영수증 아래 12 | 300 × 60 | 메인으로 |

### 메인 광장 소품 · 앉은 주민 (2026-12-13)
요청서 `docs/dev/2026-12-13-town-plaza.md`, 배치 그림 `art/reference/layout_town_plaza.png`. 위치는 바닥 가운데, 크기는 `Town.Scale(y)` 곱하기 전. 그 지역 강화 5 · 10 · 15개에 벤치 → 가로등 벤치 → 분수대 순서로 생김
| 파일 | 위치 | 크기 | 비고 |
|---|---|---|---|
| `props/town/prop_fountain.png` | 205, 588 | 133 × 87 | 앞 테두리 앉는 자리 2 |
| `props/town/prop_bench.png` | 82, 648 | 112 × 73 | 앉는 자리 2 |
| `props/town/prop_bench_lamp.png` | 300, 540 | 115 × 121 | 앉는 자리 2, 가로등 오른쪽 위 |
| `characters/residents/char_res_{bear,cat,rabbit}_sit_{eat,happy}.png` | 앉는 자리 | 높이 58 | 피벗 아래 가운데 |

## 지도 · 지역 이동 로딩 (2026-12-14, ChatGPT 그림)

자리 · 크기는 `docs/dev/2026-12-14-map-classic.md` · `docs/dev/2026-12-14-region-loading.md`에 있다. 모두 ChatGPT(Work 모드) 시안이라 디자이너가 같은 이름으로 다시 그린다.

| 파일 (`Resources/art/…`) | 쓰는 곳 |
|---|---|
| `ui/map/map_postcard.png` (1700 × 1000) · `map_stamp.png` | 지도 엽서 · 우표 |
| `ui/map/map_here` · `map_next` · `map_visited` · `map_locked` | 지도 표시 4종 (로딩 길 카드의 여우 표시도 `map_here`) |
| `ui/map/icon_gift` · `icon_lock` · `icon_check` · `icon_star` · `icon_critic` | 지도 아이콘, 평론가 배지 (영수증 · 손님 머리 위) |
| `ui/common/ui_map_title_bar` · `ui_tab_on` · `ui_tab_off` · `ui_row_card` · `ui_note_card` | 9칸 판 (`Ui.Part`) |
| `backgrounds/loading/bg_loading_road.png` (2172 × 724, 가로 타일) | 지역 이동 로딩 배경 (왼쪽으로 흘림) |

## 지역 미션 (2026-12-14, ChatGPT 그림)

자리 · 크기는 `docs/dev/2026-12-14-region-missions.md`. ChatGPT(Work 모드) 시안이라 디자이너가 같은 이름으로 다시 그린다. 원본 시트 `art/source/src_mission_icons_v1.png`

| 파일 (`Resources/art/…`) | 쓰는 곳 |
|---|---|
| `ui/mission/icon_mission` | 메인 [미션] 버튼, 지도 조건 '지역 미션' 줄, 굽기 화면 미션 완료 알림 |
| `ui/mission/icon_rack` · `icon_mix` · `icon_hot` · `icon_coins` | 미션 종류 아이콘 (진열대 · 두 맛 주문 · 김 나는 붕어빵 · 하루 순이익) |
| `ui/common/ui_btn_close` | 팝업 닫기 버튼 (오른쪽 위) |

## 꾸미기 · 여우 옷 (2026-12-14, ChatGPT 그림)

자리 · 크기는 `docs/dev/2026-12-14-deco-outfit.md`. ChatGPT(Work 모드) 시안이라 디자이너가 같은 이름으로 다시 그린다. 원본 시트 `art/source/src_deco_parts_v1.png`. 여우가 옷을 입은 그림은 디자이너 작업(아직 없음)

| 파일 (`Resources/art/…`) | 쓰는 곳 |
|---|---|
| `ui/deco/outfit_<Key>` (scarf · apron · knithat · santahat · snowman · bungeomask) | 옷 아이콘: 꾸미기 칸 · 미리보기 · 메인 [꾸미기] 버튼 (시트 Outfit Key와 같은 이름) |
| `ui/deco/deco_stand` | 꾸미기 미리보기 받침대 |
| `ui/deco/ui_item_tile` · `ui_item_tile_on` | 옷 칸 보통 · 고름 |

## 상점 (2026-12-14, ChatGPT 그림)

자리 · 크기는 `docs/dev/2026-12-14-shop.md`. ChatGPT(Work 모드) 시안이라 디자이너가 같은 이름으로 다시 그린다. 원본 시트 `art/source/src_shop_parts_v1.png`

| 파일 (`Resources/art/…`) | 쓰는 곳 |
|---|---|
| `ui/shop/shop_gem_s` · `shop_gem_m` · `shop_gem_l` | 보석 조금 · 주머니 · 상자 |
| `ui/shop/shop_starter` | 초보자 패키지 상자 |
| `ui/shop/shop_freegem` · `shop_noads` | 광고 보고 보석 · 광고 제거 |
| `ui/shop/shop_tag` | 할인 딱지 (가운데 엔진 글자) |
| `ui/shop/shop_card_pack` · `shop_card` | 패키지 카드 · 보석 상품 카드 (9칸) |

## 진열장 판매 (2026-12-15, ChatGPT 그림)

자리 · 크기는 `docs/dev/2026-12-15-display-case.md`. ChatGPT(Work 모드) 시안이라 디자이너가 같은 이름으로 다시 그린다. 원본 시트 `art/source/src_case_parts_v1.png`

| 파일 (`Resources/art/…`) | 쓰는 곳 |
|---|---|
| `ui/case/case_tag` | 노점 쟁반 가격표 (카운터 앞면, 가운데 엔진 글자 '80%'). 남은 붕어빵은 배경 노점 쟁반 위에 엔진이 그림 (`docs/dev/2026-12-15-case-to-tray.md`) |

## 광고 보상 · 첫 실행 부품 (2026-12-15, ChatGPT 그림)

자리 · 크기는 `docs/dev/2026-12-15-ads.md` · `2026-12-15-first-run.md`. ChatGPT(Work 모드) 시안이라 디자이너가 같은 이름으로 다시 그린다. 원본 시트 `art/source/src_first_run_parts_v1.png`. 도감(`2026-12-15-book.md`)은 새 그림 없음

| 파일 (`Resources/art/…`) | 크기(px) | 쓰는 곳 |
|---|---|---|
| `ui/ad/boost_customers` | 378 × 349 | (안 씀, 12-15 자동 뒤집기로 바뀜) 광고 보상 팝업 '손님 ×2' (얼굴 없는 손님 실루엣 둘) |
| `ui/ad/boost_autoflip` | 368 × 457 | 광고 보상 = 자동 뒤집기 아이콘 (붕어빵 + 도는 화살표 둘). 메인 광고 보상 버튼 · 광고 보상 팝업 왼쪽 · 굽기 화면 남은 시간 칸. 기획자가 Codex로 만든 그림 (원본 `art/source/src_boost_autoflip_codex_v1.png` 512 × 512) |
| `ui/ad/boost_price` | 391 × 378 | 광고 보상 팝업 '가격 +50%' (동전 + 화살표) |
| `ui/first/checkbox_off` · `checkbox_on` | 355 × 358 · 356 × 359 | 약관 동의 체크 칸 (외곽 같음) |
| `ui/first/loading_mold3` | 640 × 218 | 로딩 3칸 틀 판. 홈 가운데 (167, 96) · (318, 96) · (471, 96), 홈 138 × 104 |
| `ui/first/loading_batter` | 301 × 218 | 로딩 홈에 부은 반죽 |
| `ui/first/logo_google_g` | 200 × 204 | 로그인 [Google로 계속하기] 공식 'G' 로고. Google 「Sign in with Google 브랜드 가이드」(developers.google.com/identity/branding-guidelines)가 링크한 `g-logo.png` 그대로 (바꾸지 않음) |
| `ui/first/logo_apple_black` | 93 × 132 | 로그인 [Apple로 계속하기] 공식 로고. Apple Design Resources 「Sign in with Apple Logo」(`Logo-Sign-in-with-Apple.dmg`)의 `Logo - SIWA - Left-aligned - Black - Medium@3x.png` 그대로 (검은 버튼 왼쪽, 버튼 높이에 맞춤) |

## 굽기 화면 창밖 (2026-12-15 v2, 기획자가 고른 Codex 풍경)

자리 · 움직임은 `docs/dev/2026-12-15-bake-bg-motion.md` (v2). 풍경 원본 `art/source/src_bake_window_scene_v1.png` (1536 × 1024 「겨울 저녁의 눈 덮인 돌담길」), 만드는 도구 `tools/make_bake_window.py`. 눈이 그려져 있던 옛 배경은 `art/source/src_bg_baking_phone_with_snow_v1.png`

| 파일 (`Resources/art/…`) | 크기(px) | 쓰는 곳 |
|---|---|---|
| `backgrounds/baking/bg_baking_phone` | 1024 × 2216 | 굽기 화면 배경 (창 안 x 42~982 · y 89~699에 새 풍경, 눈 없음) |
| `backgrounds/baking/bake_awning` | 1024 × 200 | 차양만 (창 안 하늘 투명). 눈 위에 덮음 |
| `backgrounds/baking/bake_bush_l` | 534 × 99 (3칸) | 왼쪽 덤불 흔들림 (칸 0 왼쪽 · 1 원래 · 2 오른쪽). 무대 (89.12, 83.79), 67.79 × 37.71 |
| `backgrounds/baking/bake_bush_r` | 618 × 101 (3칸) | 오른쪽 덤불. 무대 (224.71, 83.79), 78.46 × 38.47 |
| `ui/baking/fx_lamp_glow` | 128 × 128 | 가로등 불빛 (46pt, 가운데 (62.38, 84.24) · (326.46, 84.47)) |
| `ui/baking/fx_snow_s` · `m` · `l` | 15 · 21 · 29 | 엔진이 내리는 눈송이 |

디자이너가 창밖을 다시 그리면: 눈 없는 판 + 차양 덮개 + 덤불 3칸 + 불빛을 같은 이름 · 같은 자리로.

## 튜토리얼 여우 목소리 (2026-12-15, ElevenLabs)

말하는 때 · 규칙은 `docs/dev/2026-12-15-tutorial-voice.md`. ElevenLabs 목소리 설계(eleven_ttv_v4)로 만든 '여우 튜토리얼 (붕어빵 가게)' 목소리(voice_id `2CEkHaszgc69FZ5H91jU`, 밝고 높은 만화 캐릭터 톤, 성인 여성 성우 스타일) + eleven_v4 말하기. `tools/prep_audio.py --voice`로 앞뒤 무음 자르기 · 피크 맞춤, 모노 96k mp3

| 파일 (`Resources/audio/voice/…`) | 길이(초) | 대사 |
|---|---|---|
| `tut_1` … `tut_10d` (22개) | 1.0 ~ 4.2 | 튜토리얼 여우 말 22줄 (표는 요청서 1절) |
