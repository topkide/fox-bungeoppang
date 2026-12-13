# 게임 리소스 리터칭 v1 (2026-12-13)

ChatGPT로 실제 게임 리소스를 리터칭해 **같은 이름·같은 픽셀 크기**로 교체함. 코드 변경 없음 (Unity도 파일만 바뀜).

| 묶음 | 파일 수 | 입력 시트 → 결과 시트 |
|---|---|---|
| 굽기 화면 UI (`art/ui/baking`) | 28 | `src_retouch_in_baking.png` → `src_retouch_out_baking.png` |
| 아이콘·작은 UI (`art/ui/icons`, `art/ui/common` 5개) | 17 | `…_in_small` → `…_out_small` |
| 붕어빵 틀 (`art/props/mold`) | 21 | `…_in_mold` → `…_out_mold` |
| 붕어빵 몸통·도장 (`art/props/bungeoppang`) | 16 (+ 조합 275장 재합성) | `…_in_bung` → `…_out_bung` |
| 배경 5장 (`art/backgrounds/*`) | 5 (+ `_phone` 5장 재생성) | 원본 배경을 그대로 입력 |

- 자르기: `python3 tools/retouch_sheet.py cut SHEET.json OUT.png` — 부품마다 원본 파일의 내용 영역에 맞춰 넣음.
- 배경: 리터칭본을 원본 구도에 맞춰 정렬(어긋남 최대 약 6px → 0)한 뒤 `make_phone_bg.py` / `make_baking_bg.py`로 폰판 재생성. 굽기 배경 카운터 윗선 266pt 유지.
- 조합: `compose_bungeoppang.py`로 275장과 `art/reference/ref_bungeoppang_all.png` 재합성.
- Unity: `tools/sync_unity_assets.py` 실행 완료 (`--check` ok).
- 빛남 그림 38장(`unity/Assets/Resources/art/ui/gen/glow/`)을 새 그림 모양으로 다시 만듦 (`tools/gen_unity_ui.py`, `--check` ok, 2026-12-13 인계 PR). 9칸 상자 그림(`ui/gen/*.png`)은 그림과 상관없어서 그대로
- 제외: 캐릭터(손님·주민·여우 — 디자이너 작업), `fx_steam`, `btn_recipe`, UI 부품 v2(PR #43에서 이미 교체).
- AI 리터칭은 참고용 품질. 디자이너가 다시 그리면 같은 파일 이름으로 덮어쓰면 됨.

## 유니티 확인 (코드 변경 없음, pull 후 다시 가져오기만)

- [x] 굽기 화면: 반죽 그릇 · 부재료 통 · 장갑 · 봉투 · 휴지통 · 틀 칸 · 손잡이 · 별이 새 그림으로 보이고 위치 · 크기가 그대로
- [x] 고르거나 끌 때 빛남이 새 그림 모양과 맞음 (그릇 · 통 · 장갑 · 틀 칸 · 봉투 · 휴지통 · 붕어빵 · 말풍선)
- [x] 손님 말풍선: 모서리 둥근 박스 + 꼬리로 바뀜. 9칸 자르기 60 그대로 84 × 70 / 84 × 96에서 꼬리 · 모서리가 찌그러지지 않는지
- [x] 메인 화면: 레벨 배지(알약 → 둥근 박스, `Ui.Img` 58 × 34 그대로) · 아이콘 12개 · 리본 · 알림 점이 새 그림
- [x] 배경: 동네 골목 메인 · 굽기 화면 배경의 노점 · 카운터 · 진열 칸 위치가 UI와 맞음 (카운터 윗선 266)
- [x] 진열 줄 · 봉투 · 주문 말풍선의 붕어빵(몸통 + 도장)이 새 그림
