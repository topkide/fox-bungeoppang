# fox-bungeoppang
여우의 붕어빵 가게 (Fox's Bungeoppang: Fish Bread Stand) 모바일 게임 제작 프로젝트

## HTML 프로토타입 (재미 검증용)
`index.html` 하나로 돌아가는 굽기 화면 + 메인 화면 프로토타입. 그림은 이 저장소의 `art/`를 그대로 쓴다.
- 실행: 저장소를 받아 `index.html`을 브라우저로 열기 (휴대폰 세로 화면 기준 390×844를 화면에 맞춰 키움)
- 수치: 파일 맨 위 `CONFIG` 한 곳에 모음 (붕어빵별 굽는 시간·가격, 손님 오는 간격, 강화 순서·비용). 엔진으로 옮길 때 이 표를 그대로 가져간다
- 범위: 동네 골목 한 지역, 원형 틀(돌리기·붓기·부재료 / 장갑을 고르고 닫기·뒤집기·꺼내기), 재료 서랍(위쪽 두 모서리 탭으로 열고 닫기), 손님 주문(인내심 없음), 붕어빵마다 정해진 굽는 시간(타는 것 없음), 진열·온기·냄새, 재료비(재료를 쓰는 순간 돈이 빠짐), 하루 영업 → 영수증 정산표(판 붕어빵 목록·매출·재료비·못 판 붕어빵·순이익, 출력 → 도장 연출), 효과음 13개 + 배경음악, 메인 화면 다음 강화 바·강화 팝업·설정
- 아직 없음: 목표·도감·광고·지도·상점·꾸미기(버튼 자리만), 알바, 지역 이동
- 소리: 첫 터치 뒤에 나기 시작함 (브라우저 규칙). `index.html`을 파일로 바로 열면 브라우저가 mp3를 못 읽어서 소리가 안 나고, 웹 주소(플레이 링크·로컬 서버)로 열어야 남. 설정에서 배경음악·효과음 따로, 일시정지에서 한 번에 끌 수 있음
- 설정에서 "앞쪽 3칸만 / 모든 칸" 탭 규칙을 바꿔 비교할 수 있고, 테스트용 돈 +1,000과 초기화가 있다

## 이미지 올리는 법
ChatGPT 등에서 받은 원본 이미지는 이름 상관없이 `art/source/`에 그대로 올린다.
자르기·바탕 투명 처리·이름 붙이기·폴더 정리는 Claude가 하고, 위치와 크기는 `docs/asset-map.md`에 적는다.

## 폴더
| 폴더 | 내용 |
|---|---|
| `art/source/` | 원본 그대로 (자르기 전) |
| `art/reference/` | 기준 시안 (메인 화면 등, 그림체 기준) |
| `art/backgrounds/region01_alley/` ~ `region04_ski/` | 지역별 메인 배경 (골목·시장·역 앞·스키장, UI·캐릭터 없음). `_phone`은 390×844 비율판 |
| `art/backgrounds/baking/` | 굽기 화면 배경 |
| `art/characters/fox/` | 주인공 여우: 설정화, 동작 시트, 프레임 |
| `art/characters/staff/` | 알바 (너구리 …) |
| `art/characters/customers/` | 손님 동물 |
| `art/props/mold/` | 원형 붕어빵 틀, 칸 상태별 |
| `art/props/bungeoppang/` | 붕어빵 몸통(반죽 5색 + 탄 것), 부재료 도장 10개, `combos/` 275종 전체 |
| `art/ui/common/` | 버튼(보통·눌림·비활성), 패널, 알림 점, 숫자 칸 |
| `art/ui/icons/` | 아이콘 |
| `art/ui/main/` | 메인 화면 전용 UI |
| `art/ui/baking/` | 굽기 화면 전용 UI |
| `art/ui/result/` | 하루 정산 영수증: 종이(9-slice), 여우 로고(잉크 인쇄 느낌), 붕어빵 도장 |
| `audio/sfx/` | 효과음 13개 (`sfx_*.mp3`, 앞 무음 자르고 피크 -1 dB로 맞춤) |
| `audio/bgm/` | 배경음악 (`bgm_stall_loop.mp3`, 끝과 처음을 3초 겹쳐 이음새 없이 반복) |
| `docs/asset-map.md` | 화면별 이미지 위치표 |
| `docs/design-spec.md` | 디자이너 전달용 이미지 크기표 (pt·납품 px) |
| `tools/` | 자르기·폰 비율판 만들기 스크립트 (`slice_ui_sheet.py`, `make_phone_bg.py`, `make_baking_bg.py`, `compose_bungeoppang.py`, `make_anim.py`, `prep_audio.py`) |

## 규칙
- 이미지에는 글자·숫자를 넣지 않는다. 글자는 다국어 지원을 위해 엔진에서 폰트로 얹는다.
- 파일 이름은 영어 소문자 + 밑줄: `종류_대상_상태_번호.png`
  - 예: `bg_region01_alley.png`, `char_fox_idle_01.png`, `ui_btn_green_normal.png`, `icon_goal.png`
- 그림체: 자줏빛 고동색 손그림 선, 채도 낮은 파스텔, 둥글둥글한 형태, 옅은 종이 질감, 쿼터뷰
