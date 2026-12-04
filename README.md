# fox-bungeoppang
여우의 붕어빵 가게 (Fox's Bungeoppang: Fish Bread Stand) 모바일 게임 제작 프로젝트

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
| `docs/asset-map.md` | 화면별 이미지 위치표 |
| `docs/design-spec.md` | 디자이너 전달용 이미지 크기표 (pt·납품 px) |
| `tools/` | 자르기·폰 비율판 만들기 스크립트 (`slice_ui_sheet.py`, `make_phone_bg.py`, `make_baking_bg.py`, `compose_bungeoppang.py`, `make_anim.py`) |

## 규칙
- 이미지에는 글자·숫자를 넣지 않는다. 글자는 다국어 지원을 위해 엔진에서 폰트로 얹는다.
- 파일 이름은 영어 소문자 + 밑줄: `종류_대상_상태_번호.png`
  - 예: `bg_region01_alley.png`, `char_fox_idle_01.png`, `ui_btn_green_normal.png`, `icon_goal.png`
- 그림체: 자줏빛 고동색 손그림 선, 채도 낮은 파스텔, 둥글둥글한 형태, 옅은 종이 질감, 쿼터뷰
